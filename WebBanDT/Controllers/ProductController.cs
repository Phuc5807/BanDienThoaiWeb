using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebBanDT.Models;
using WebBanDT.Models.Repository;
using WebBanDT.Models.ViewModels;

namespace WebBanDT.Controllers
{
	public class ProductController : Controller
	{
		private readonly DataContext _dataContext;
		public ProductController(DataContext context)
		{
			_dataContext = context;
		}
		public async Task<IActionResult> Index()
		{
			var products = await _dataContext.Products.ToListAsync();
			return View(products);
		}


        public async Task<IActionResult> Details(int Id)
        {
            if (Id <= 0) return RedirectToAction("Index");

            var productsById = await _dataContext.Products
                .Include(p => p.Ratings)  // Bao gồm cả Ratings để nạp đánh giá cùng với sản phẩm
                .FirstOrDefaultAsync(p => p.Id == Id);

            if (productsById == null)
            {
                TempData["error"] = "Sản phẩm không tồn tại.";
                return RedirectToAction("Index", "Home");
            }

            var relatedProducts = await _dataContext.Products
                .Where(p => p.CategoryId == productsById.CategoryId && p.Id != productsById.Id)
                .Take(4)
                .ToListAsync();

            ViewBag.RelatedProducts = relatedProducts;

            var viewModel = new ProductDetailsViewModel
            {
                ProductDetals = productsById,
                Ratings = productsById.Ratings  // Gán danh sách đánh giá vào ViewModel
            };

            return View(viewModel);
        }


        public async Task<IActionResult> Search(string searchTerm)
		{
			var products = await _dataContext.Products
				.Where(p => p.Name.Contains(searchTerm) || p.Description.Contains(searchTerm))
				.ToListAsync();
			ViewBag.Keyword=searchTerm;
			return View(products);
		}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CommentProduct(int productId, string name, string email, string comment, int star, AppUserModel user)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier); // Lấy userId của người dùng đã đăng nhập
            if (ModelState.IsValid)
            {
                // Kiểm tra các thông tin không được để trống
                if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(comment))
                {
                    TempData["error"] = "Thông tin không thể để trống.";
                    return RedirectToAction("Details", new { id = productId });
                }

                // Tạo một đối tượng RatingModel mới
                var rating = new RatingModel
                {
                    ProductId = productId,
                    Name = name,
                    Email = email,
                    Comment = comment,
                    Star = star.ToString(),
                    Time = DateTime.Now // Gán thời gian hiện tại cho đánh giá
                };

                // Lưu đánh giá vào cơ sở dữ liệu
                _dataContext.Ratings.Add(rating);
                await _dataContext.SaveChangesAsync();

                // Thông báo thành công
                TempData["success"] = "Đánh giá của bạn đã được ghi nhận.";
                return RedirectToAction("Details", new { id = productId });
            }

            // Thông báo lỗi nếu không hợp lệ
            TempData["error"] = "Có lỗi xảy ra. Vui lòng kiểm tra lại thông tin đánh giá.";
            return RedirectToAction("Details", new { id = productId });
        }
    }
}
