using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System.Security.Claims;
using WebBanDT.Areas.Admin.Repository;
using WebBanDT.Models;
using WebBanDT.Models.Repository;
using System.IO;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Routing.Template;
using WebBanDT.Service.Momo;
using WebBanDT.Service.Vnpay;

namespace WebBanDT.Controllers
{
    public class CheckoutController : Controller
    {
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly DataContext _dataContext;
        private readonly IEmailSender _emailSender;
        private readonly IMomoService _momoService; // Add this line
        private readonly IVnPayService _vnPayService;
        //   private static readonly HttpClient _httpClient = new HttpClient();

        public CheckoutController(
            IWebHostEnvironment webHostEnvironment,
            DataContext dataContext,
            IEmailSender emailSender,
            IMomoService momoService, IVnPayService vnPayService


        )
        {
            _webHostEnvironment = webHostEnvironment;
            _dataContext = dataContext;
            _emailSender = emailSender;
            _momoService = momoService;
            _vnPayService = vnPayService;
        }

        public async Task<IActionResult> Checkout(string OrderId)
        {
            var UserEmail = User.FindFirstValue(ClaimTypes.Email);
            var UserName = User.FindFirstValue(ClaimTypes.Name);
            if (UserEmail == null)
            {
                return RedirectToAction("Login", "Account");
            }
            else
            {
				var lastOrder = _dataContext.Orders.OrderByDescending(o => o.OrderCode).FirstOrDefault();

				// Tạo mã đơn hàng mới dựa trên đơn hàng cuối cùng
				string orderCode;
				if (lastOrder == null)
				{
					orderCode = "DH0001"; // Nếu không có đơn hàng nào, bắt đầu với DH0001
				}
				else
				{
					// Kiểm tra nếu mã đơn hàng có định dạng hợp lệ
					string lastOrderNumberString = lastOrder.OrderCode.Substring(2);
					if (int.TryParse(lastOrderNumberString, out int lastOrderNumber))
					{
						// Tăng số thứ tự và tạo mã mới
						orderCode = $"DH{(lastOrderNumber + 1).ToString("D4")}";
					}
					else
					{
						// Nếu không thể phân tích, bắt đầu lại từ 1
						orderCode = "DH0001";
					}
				}


				var orderItem = new OrderModel();
                orderItem.OrderCode = orderCode;  // Sử dụng mã đơn hàng mới tạo
                                                  // nhận shipping giá từ cookie
                var shippingPriceCookie = Request.Cookies["ShippingPrice"];
                decimal shippingPrice = 0;
                //Nhận Coupon Code từ cookie
                var coupon_code = Request.Cookies["CouponTitle"];
                if (shippingPriceCookie != null)
                {
                    var shippingPriceJson = shippingPriceCookie;
                    shippingPrice = JsonConvert.DeserializeObject<decimal>(shippingPriceJson);  // hàm dùng để giải cái object ra kiểu Json
                }
                orderItem.ShippingCost = shippingPrice;
                orderItem.CouponCode = coupon_code;
                orderItem.UserName = UserName;
                orderItem.UserEmail = UserEmail;
                //liên quan tới momo
                if(OrderId != null)
                {
                    orderItem.PaymentMethod=OrderId;
                }
                else
                {
                    orderItem.PaymentMethod = "COD";
                }

                orderItem.Status = 1;
                orderItem.CreatedDate = DateTime.Now;

                _dataContext.Add(orderItem);
                await _dataContext.SaveChangesAsync();

                List<CartItemModel> cartItems = HttpContext.Session.GetJson<List<CartItemModel>>("Cart") ?? new List<CartItemModel>();
                foreach (var cart in cartItems)
                {
                    var orderdetail = new OrderDetailModel();

                   orderdetail.UserName = UserEmail;
                    orderdetail.OrderCode = orderCode;  // Sử dụng mã đơn hàng mới tạo
                    orderdetail.ProductId = (int)cart.ProductId;
                    orderdetail.Price = cart.Price;
                    orderdetail.Quantity = cart.Quantity;
                    // orderDetails.Address = ... // Nếu có địa chỉ, hãy thêm vào đây
                    //update quantity:
                    var product = await _dataContext.Products.Where(p => p.Id == cart.ProductId).FirstAsync();
                    product.Quantity -= cart.Quantity;
                    product.Sold += cart.Quantity;
                    _dataContext.Update(product);
                    _dataContext.Add(orderdetail);
                    // Thêm chi tiết đơn hàng vào DataContext
                    _dataContext.OrderDetails.Add(orderdetail);
                    _dataContext.SaveChanges();

                }
               

                HttpContext.Session.Remove("Cart");
                //Send Email khi đặt hàng thành công
                var receiver = UserEmail;
                var subject = "Đặt hàng thành công";
                //var message = "Đặt hàng thành công trải nghiệm dịch vụ nhé";
                //var templateContent=System.IO.File.ReadAllText(Server.MapPath("~/template/htmlpage.html"));
                var templatePath = Path.Combine(_webHostEnvironment.ContentRootPath, "template", "FormMail.cshtml");
                var templateContent = await System.IO.File.ReadAllTextAsync(templatePath);

                // Replace placeholders with actual values
                templateContent = templateContent.Replace("{{UserName}}", UserName)
                                                 .Replace("{{OrderCode}}", orderCode)
                                                 .Replace("{{ShippingCost}}", shippingPrice.ToString("N0"))
                                                 .Replace("{{TotalPrice}}", cartItems.Sum(c => (decimal)c.Price * c.Quantity + shippingPrice).ToString("N0"));

                // Generate cart items HTML for the email
                var cartItemsHtml = string.Join("", cartItems.Select(cart =>
                    $"<tr><td>{cart.ProductName}</td><td>{cart.Quantity}</td><td>{cart.Price:N0} VND</td></tr>"));

                // Replace cart items placeholder with actual HTML rows
                templateContent = templateContent.Replace("{{CartItems}}", cartItemsHtml);

                await _emailSender.SendEmailAsync(receiver, subject, templateContent);
                TempData["success"] = "Đơn hàng đã được tạo, vui lòng chờ duyệt đơn hàng";
                return RedirectToAction("History", "Account");
            }
            return View();
        }
        [HttpGet]
         public async Task<IActionResult> PaymentCallBack(MomoInfoModel model)
        {
            var response = _momoService.PaymentExecuteAsync(HttpContext.Request.Query);
            var requestQuery = HttpContext.Request.Query;
            if (requestQuery["resultCode"] != 0)//nếu tải appp thì ==0
            {
                var newMomoInsert = new MomoInfoModel
                {
                    OrderId = requestQuery["orderId"],
                    FullName = User.FindFirstValue(ClaimTypes.Email),
                    Amount = double.Parse(requestQuery["Amount"]),
                    OrderInfo = requestQuery["orderInfo"],
                    DatePaid = DateTime.Now
                };
                _dataContext.Add(newMomoInsert);
                await _dataContext.SaveChangesAsync();
                //Tiến hành dặt đơn hàng khi thanh toán momo thành công
                await Checkout(requestQuery["orderId"]);
            }
            else
            {
                TempData["success"] = "Đã giao dịch Momo không thành công.";
                return RedirectToAction("Index", "Cart");
            }
            
            return View(response);
        }
        [HttpGet]
        public async Task<IActionResult> PaymentCallbackVnpay()
        {
            var response = _vnPayService.PaymentExecute(Request.Query);
            if (response.VnPayResponseCode == "0")//nếu tải appp thì ==0
            {
                var newVnpayInsert = new VnpayModel
                {
                    OrderId = response.OrderId,
                    PaymentMethod = response.PaymentMethod,
                    OrderDescription = response.OrderDescription,
                    TransactionId = response.TransactionId,
                    PaymentId = response.PaymentId,
                    DateCreated = DateTime.Now
                };

                _dataContext.Add(newVnpayInsert);
                await _dataContext.SaveChangesAsync();
                //Tiến hành dặt đơn hàng khi thanh toán momo thành công
                var PaymentMethod = response.PaymentMethod;
                var PaymentId = response.PaymentId;
              //  await Checkout(PaymentMethod, PaymentId);
            }
            else
            {
                TempData["success"] = "Đã giao dịch VNpay không thành công.";
                return RedirectToAction("Index", "Cart");
            }

            return View(response);
        }

    }
}
