using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebBanDT.Models;
using WebBanDT.Models.Repository;

namespace WebBanDT.Areas.Admin.Controllers
{
	[Area("Admin")]
	[Authorize(Roles = "Admin")] // Chỉ cho phép người dùng có vai trò Admin
	public class CommentController : Controller
	{
		private readonly DataContext _context;

		public CommentController(DataContext context)
		{
			_context = context;
		}

		// Xem tất cả bình luận
		public IActionResult Index()
		{
			var ratings = _context.Ratings.Include(r => r.Product).ToList();
			var sensitiveWords = new[] { "xấu", "thô tục", "vô duyên", "không đẹp" }; // Danh sách từ nhạy cảm
			int violationsCount = 0; // Biến để đếm số lượng bình luận vi phạm

			foreach (var rating in ratings)
			{
				foreach (var word in sensitiveWords)
				{
					if (rating.Comment.Contains(word, StringComparison.OrdinalIgnoreCase))
					{
						rating.Comment = $"<b style='color:red;'>{rating.Comment}</b>"; // In đậm và đổi màu chữ
						violationsCount++; // Tăng số lượng vi phạm
					}
				}
			}
			// Lưu số lượng vi phạm vào ViewData để hiển thị trên layout
			ViewData["ViolationsCount"] = violationsCount;

			return View(ratings);
		}



		// Xóa bình luận
		[HttpPost]
		public IActionResult Delete(int id)
		{
			var rating = _context.Ratings.Find(id);
			if (rating != null)
			{
				_context.Ratings.Remove(rating);
				_context.SaveChanges();
				TempData["success"] = "Đã xóa bình luận thành công.";
			}
			else
			{
				TempData["error"] = "Không tìm thấy bình luận để xóa.";
			}

			return RedirectToAction("Index");
		}
	}
}
