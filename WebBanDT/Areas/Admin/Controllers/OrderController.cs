using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebBanDT.Models.Repository;

namespace WebBanDT.Areas.Admin.Controllers
{
	[Area("Admin")]
[Authorize(Roles = "Admin")] // Chỉ cho phép người dùng có vai trò Admin
	public class OrderController : Controller
	{
		private readonly DataContext _dataContext;
		public OrderController(DataContext context)
		{
			_dataContext = context;
		}
		public async Task<IActionResult> Index()
		{
			return View(await _dataContext.Orders.OrderByDescending(p=>p.Id).ToListAsync());
		}
        public async Task<IActionResult> ViewOrder(string orderCode)
        {
			var detailsOrder=await _dataContext.OrderDetails.Include(od=>od.Product).Where(od=>od.OrderCode==orderCode).ToListAsync();
			//lấy shippingCost
			var Order = _dataContext.Orders.Where(o => o.OrderCode == orderCode).First();
			ViewBag.ShippingCost= Order.ShippingCost;
            ViewBag.Status= Order.Status;
            return View(detailsOrder);
        }
		[HttpPost]
        public async Task<IActionResult> UpdateOrder(string orderCode,int status)
		{
            var order = await _dataContext.Orders.FirstOrDefaultAsync(o=>o.OrderCode== orderCode);
			if (order == null)
			{
				return NotFound();
			}
			order.Status = status;
			try
			{
				await _dataContext.SaveChangesAsync();
				return Ok(new { success = true, message = "Trạng thái đơn hàng đã được cập nhật thành công" });
				
			}catch (Exception ex)
			{
				return StatusCode(500,"Xảy ra lỗi trong quá trình cập nhật đơn hàng");
			}
           
        }
    }
}
