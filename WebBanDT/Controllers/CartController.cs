using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using WebBanDT.Models;
using WebBanDT.Models.Repository;
using WebBanDT.Models.ViewModels;

namespace WebBanDT.Controllers
{
	public class CartController : Controller
	{
		private readonly DataContext _dataContext;
		public CartController(DataContext _context)
		{
			_dataContext = _context;
		}
		public IActionResult Index()
		{
			List<CartItemModel> cartItems = HttpContext.Session.GetJson<List<CartItemModel>>("Cart")??new List<CartItemModel>();
			// nhận shipping giá từ cookie
			var shippingPriceCookie = Request.Cookies["ShippingPrice"];
			decimal shippingPrice = 0;
			//Nhận Coupon Code từ cookie
			var coupon_code = Request.Cookies["CouponTitle"];
			if (shippingPriceCookie != null )
			{
				var shippingPriceJson = shippingPriceCookie;
				shippingPrice = JsonConvert.DeserializeObject<decimal>(shippingPriceJson);	// hàm dùng để giải cái object ra kiểu Json
			}	
			CartItemViewModel cartVM = new()
			{
				CartItems = cartItems,
				GrandTotal = cartItems.Sum(x => x.Quantity * x.Price),
				ShippingCost = shippingPrice,
				CouponCode=coupon_code,
			};
			return View(cartVM);
		}
		//public IActionResult Checkout()
		//{
		//	return View("~/Views/Cart/Checkout/Index.cshtml");
		//}
		public async Task<IActionResult> Add(int Id)
		{ 
			ProductModel product=await _dataContext.Products.FindAsync(Id); // tìm sp theo id
            if (product == null)
            {
                // Nếu không tìm thấy sản phẩm, thông báo lỗi và chuyển hướng lại trang trước
                TempData["error"] = "Sản phẩm không đủ số lượng";
                return Redirect(Request.Headers["Referer"].ToString());
            }
            List<CartItemModel> cart = HttpContext.Session.GetJson<List<CartItemModel>>("Cart") ?? new List<CartItemModel>(); //Lấy giỏ hàng từ session (nếu chưa có giỏ hàng, khởi tạo danh sách mới)
            CartItemModel cartItems=cart.Where(c=>c.ProductId == Id).FirstOrDefault(); // Kiểm tra sản phẩm đã có trong giỏ hàng chưa
            if (cartItems == null)
			{
				cart.Add(new CartItemModel(product));
			}
			else
			{
				cartItems.Quantity += 1;
			}
			HttpContext.Session.SetJson("Cart", cart);
            // Thông báo thành công và chuyển hướng lại trang trước
            TempData["success"] = "Thêm sản phẩm vào giỏ hàng thành công" ;
			return Redirect(Request.Headers["Referer"].ToString());
		}
		public async Task<IActionResult> Decrease(int Id)
		{
			List<CartItemModel> cart = HttpContext.Session.GetJson<List<CartItemModel>>("Cart");
			CartItemModel cartItem=cart.Where(c=>c.ProductId==Id).FirstOrDefault();
			if (cartItem.Quantity > 1)
			{ 
				--cartItem.Quantity;
			}
			else
			{
				cart.RemoveAll(p=>p.ProductId == Id);
			}
			if(cart.Count==0)
			{
				HttpContext.Session.Remove("Cart");
			}
			else
			{
				HttpContext.Session.SetJson("Cart", cart);
			}
            TempData["success"] = "Giảm số lượng sản phẩm thành công";
            return RedirectToAction("Index");
		}
		public async Task<IActionResult> Increase(int Id)
		{
			ProductModel product = await _dataContext.Products.Where( P => P.Id == Id).FirstOrDefaultAsync();	
			List<CartItemModel> cart = HttpContext.Session.GetJson<List<CartItemModel>>("Cart");
			CartItemModel cartItem = cart.Where(c => c.ProductId == Id).FirstOrDefault();
			if (cartItem.Quantity >= 1	&& product.Quantity >  cartItem.Quantity)
			{
				++cartItem.Quantity;
                TempData["success"] = "Tăng số lượng thành công";
            }
			else
			{ 
				cartItem.Quantity = product.Quantity;
				TempData["success"] = "Số lượng sản phẩm đã bằng với số lượng sản phẩm trong kho";
			}
			if (cart.Count == 0)
			{
				HttpContext.Session.Remove("Cart");
			}
			else
			{
				HttpContext.Session.SetJson("Cart", cart);
			}
            TempData["success"] = "Tăng số lượng sản phẩm thành công";
            return RedirectToAction("Index");
		}
		public async Task<IActionResult> Remove(int Id)
		{
			List<CartItemModel> cart = HttpContext.Session.GetJson<List<CartItemModel>>("Cart");
			cart.RemoveAll(p=>p.ProductId == Id);
			if (cart.Count == 0) 
			{
				HttpContext.Session.Remove("Cart");
			}
			else
			{
				HttpContext.Session.SetJson("Cart",cart);
			}
            TempData["success"] = "Bỏ sản phẩm thành công";
            return RedirectToAction("Index");
        }
		public async Task<IActionResult> Clear()
		{
			HttpContext.Session.Remove("Cart");
            TempData["success"] = "Đã xóa toàn bộ giỏ hàng";
            return RedirectToAction("Index");
		}
		// tính shipping
		[HttpPost]
		[Route("Cart/GetShipping")]
        public async Task<IActionResult> GetShipping(ShippingModel shippingModel, string quan, string tinh, string phuong)
        {
            // Tìm shipping từ database dựa vào thành phố, quận và phường
            var existingShipping = await _dataContext.Shippings
                .FirstOrDefaultAsync(x => x.City == tinh && x.District == quan && x.Ward == phuong);
			decimal shippingPrice = 0;
			if (existingShipping != null) 
			{ 
				shippingPrice = existingShipping.Price;
			}
			else
			{
                // Thiết lập giá trị mặc định cho phí vận chuyển
                shippingPrice = 50000;

            }
            // Chuyển phí vận chuyển thành JSON và lưu vào cookie
            var shippingPriceJson = JsonConvert.SerializeObject(shippingPrice);
			try
			{
				var cookieOptions = new CookieOptions
				{
					HttpOnly = true,
					Expires = DateTimeOffset.UtcNow.AddMinutes(30),
					Secure = false
				};
				Response.Cookies.Append("ShippingPrice", shippingPriceJson, cookieOptions);
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error adding shipping price cookie: { ex.Message}");
			}
            // Trả về JSON chứa phí vận chuyển
            return Json(new { shippingPrice });
        }
		[HttpGet]
		[Route("Cart/DeleteShipping")]
		public IActionResult DeleteShipping()
		{
			Response.Cookies.Delete("ShippingPrice");
			return RedirectToAction("Index","Cart");
		}
        [HttpPost]
        [Route("Cart/GetCoupon")]
        public async Task<IActionResult> GetCoupon(CouponModel couponModel, string coupon_value)
        {
            // Tìm mã coupon
            var validCoupon = await _dataContext.Coupons
                .FirstOrDefaultAsync(x => x.Name == coupon_value);

            // Kiểm tra nếu mã coupon không tồn tại
            if (validCoupon == null)
            {
                return Ok(new { success = false, message = "Khuyến mãi không tồn tại" });
            }

            // Lấy tiêu đề coupon
            string couponTitle = validCoupon.Name + "|" + validCoupon?.Description;

            // Kiểm tra ngày hết hạn của coupon
            TimeSpan remainingTime = validCoupon.DateExpired - DateTime.Now;
            int daysRemaining = remainingTime.Days;

            if (daysRemaining >= 0)
            {
                try
                {
                    // Thiết lập cookie cho coupon
                    var cookieOptions = new CookieOptions
                    {
                        HttpOnly = true,
                        Expires = DateTimeOffset.UtcNow.AddMinutes(30),
                        Secure = true,
                        SameSite = SameSiteMode.Strict,
                    };
                    Response.Cookies.Append("CouponTitle", couponTitle, cookieOptions);
                    return Ok(new { success = true, message = "Đã áp khuyến mãi thành công" });
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Xảy ra lỗi trong quá trình áp khuyến mãi: {ex.Message}");
                    return Ok(new { success = false, message = "Áp khuyến mãi không thành công" });
                }
            }
            else
            {
                return Ok(new { success = false, message = "Khuyến mãi đã hết hạn" });
            }
        }

    }
}
