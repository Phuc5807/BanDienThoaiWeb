using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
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
		//public async Task<IActionResult> Index(string sort_by = "")
		//{
		//    var products = _dataContext.Products.AsQueryable();

		//    // Thêm logic sắp xếp
		//    if (sort_by == "price_increase")
		//    {
		//        products = products.OrderBy(p => p.Price);
		//    }
		//    else if (sort_by == "price_decrease")
		//    {
		//        products = products.OrderByDescending(p => p.Price);
		//    }
		//    else if (sort_by == "price_newest")
		//    {
		//        products = products.OrderByDescending(p => p.Id);
		//    }
		//    else if (sort_by == "price_oldest")
		//    {
		//        products = products.OrderBy(p => p.Id);
		//    }
		//    else
		//    {
		//        products = products.OrderByDescending(p => p.Id);
		//    }

		//    return View(await products.ToListAsync());
		//}

		public async Task<IActionResult> Details(int Id)
		{
			//if(Id ==null) return RedirectToAction("Index");//vừa đổi Id==0 thành cái kia
			//var productsById = _dataContext.Products
			//	.Include(p=>p.Ratings).Where(p => p.Id == Id).FirstOrDefault();
			//         //
			//         if (productsById == null)
			//         {
			//             TempData["error"] = "Sản phẩm không tồn tại.";
			//             return RedirectToAction("Index","Home");
			//         }
			if (Id <= 0) return RedirectToAction("Index");
			var productsById = await _dataContext.Products
				.Include(p => p.Ratings)
				.FirstOrDefaultAsync(p => p.Id == Id);

			if (productsById == null)
			{
				TempData["error"] = "Sản phẩm không tồn tại.";
				return RedirectToAction("Index", "Home");
			}
			if (productsById != null)
            {
                var relatedProducts = await _dataContext.Products
                    .Where(p => p.CategoryId == productsById.CategoryId && p.Id != productsById.Id)
                    .Take(4)
                    .ToListAsync();
                ViewBag.RelatedProducts = relatedProducts;
            }


            var viewModel = new ProductDetailsViewModel
			{
				ProductDetals = productsById,
			//	RatingDetails=productsById.Ratings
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
        public async Task<IActionResult> CommentProduct(RatingModel rating)
		{
			if(ModelState.IsValid)
			{
				var ratingEntity = new RatingModel
				{
					ProductId = rating.ProductId,
					Name = rating.Name,
					Email = rating.Email,
					Comment = rating.Comment,
					Star = rating.Star
					//Cac trg khac neu can
				};
				_dataContext.Ratings.Add(ratingEntity);
				await _dataContext.SaveChangesAsync();
				TempData["success"] = "Thêm đánh giá thành công";
				return Redirect(Request.Headers["Referer"]);
			}
			else
			{
                TempData["error"] = "Model có vài thứ đang bị lỗi";
				List<string> errors = new List<string>();
				foreach (var value in ModelState.Values)
				{
					foreach (var error in value.Errors)
					{
						errors.Add(error.ErrorMessage);
					}
				}
				string errorMessage=string.Join("\n ", errors);
				return RedirectToAction("Details", new { id=rating.ProductId});
            }

            return Redirect(Request.Headers["Referer"]);
        }

    }
}
