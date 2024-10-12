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
            return View(detailsOrder);
        }
    }
}
