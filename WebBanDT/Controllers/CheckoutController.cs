using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System.Security.Claims;
using WebBanDT.Areas.Admin.Repository;
using WebBanDT.Models;
using WebBanDT.Models.Repository;

namespace WebBanDT.Controllers
{
    public class CheckoutController : Controller
    {
        private readonly DataContext _dataContext;
        private readonly IEmailSender _emailSender;
        public CheckoutController(DataContext context,IEmailSender emailSender)
        {
            _dataContext = context;
            _emailSender = emailSender;
        }

        public async Task<IActionResult> Checkout()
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
                var message = "Đặt hàng thành công trải nghiệm dịch vụ nhé";
                await _emailSender.SendEmailAsync(receiver, subject, message);
                TempData["success"] = "Đơn hàng đã được tạo, vui lòng chờ duyệt đơn hàng";
                return RedirectToAction("History", "Account");
            }
            return View();
        }
    }
}
