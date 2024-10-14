using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using WebBanDT.Models;
using WebBanDT.Models.Repository;

namespace WebBanDT.Controllers
{
    public class HomeController : Controller
    {
        private readonly DataContext _dataContext;

        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger,DataContext context)
        {
            _logger = logger;
			_dataContext = context;
		}

		public IActionResult Index(int pg = 1)
		{
			const int pageSize = 6; // 6 sản phẩm mỗi trang

			// Đảm bảo số trang không nhỏ hơn 1
			if (pg < 1)
			{
				pg = 1;
			}

			// Truy vấn tổng số bản ghi trong cơ sở dữ liệu
			int recsCount = _dataContext.Products.Count();

			// Tạo một instance mới của Paginate dựa trên tổng số bản ghi và trang hiện tại
			var pager = new Paginate(recsCount, pg, pageSize);

			// Tính số bản ghi cần bỏ qua
			int recSkip = (pg - 1) * pageSize;

			// Lấy các sản phẩm cần thiết với phân trang và bao gồm các thực thể liên quan
			var data = _dataContext.Products
								   .Include(p => p.Category)
								   .Include(p => p.Brand)
								   .Skip(recSkip)
								   .Take(pager.PageSize)
								   .ToList();

			// Lấy các slider với trạng thái == 1
			var sliders = _dataContext.Sliders.Where(s => s.Status == 1).ToList();

			// Truyền pager và sliders đến view qua ViewBag
			ViewBag.Pager = pager;
			ViewBag.Sliders = sliders;

			// Truyền dữ liệu sản phẩm đã phân trang đến view
			return View(data);
		}

		public async Task<IActionResult>Contact()
        {
            var contact=await _dataContext.Contacts.FirstAsync();	
            return View(contact);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error(int statuscode )
        {
            if (statuscode == 404)
            {
                return View("NotFound");
            }
            else
            {  
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
}
