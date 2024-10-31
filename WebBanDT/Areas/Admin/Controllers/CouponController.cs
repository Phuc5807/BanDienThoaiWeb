using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebBanDT.Models;
using WebBanDT.Models.Repository;

namespace WebBanDT.Areas.Admin.Controllers
{
	[Area("Admin")]

	[Authorize(Roles = "Admin")] // Chỉ cho phép người dùng có vai trò Admin
	public class CouponController : Controller
	{
		private readonly DataContext _dataContext;
		public CouponController(DataContext context)
		{
			_dataContext = context;
		}
		public async Task<IActionResult> Index()
		{
            var coupon_list=await _dataContext.Coupons.ToListAsync();
            ViewBag.Coupons=coupon_list;
			return View();
		}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CouponModel coupon)
        {

            if (ModelState.IsValid)//neu tinh trang cua cac model chuan 
            {
                _dataContext.Add(coupon);
                await _dataContext.SaveChangesAsync();
                TempData["success"] = "Thêm khuyến mãi thành công";
                return RedirectToAction("Index");
            }
            else
            {
                TempData["error"] = "Model có 1 vài thứ đang bị lỗi";
                List<string> errors = new List<string>();
                foreach (var value in ModelState.Values)
                {
                    foreach (var error in value.Errors)
                    {
                        errors.Add(error.ErrorMessage);
                    }
                }
                string errorMassage = string.Join("\n", errors);
                return BadRequest(errorMassage);
            }
            return View();
        }
    }
}
