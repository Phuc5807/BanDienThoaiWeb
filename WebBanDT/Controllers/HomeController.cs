using Microsoft.AspNetCore.Identity;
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

        private readonly UserManager<AppUserModel> _userManager;
        public HomeController(ILogger<HomeController> logger, DataContext context, UserManager<AppUserModel> userManager)
        {
            _logger = logger;
            _dataContext = context;
            _userManager = userManager;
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
        public IActionResult IndexAdmin(int pg = 1)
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
        public async Task<IActionResult> Compare()
        {
            var compare_product = await (from c in _dataContext.Compares
                                         join p in _dataContext.Products on c.ProductId equals p.Id
                                         join u in _dataContext.Users on c.UserId equals u.Id
                                         select new CompareModel
                                         {
                                             Id = c.Id,
                                             ProductId = p.Id,
                                             UserId = u.Id,
                                             Product = p // Thêm thuộc tính Product vào CompareModel
                                         }).ToListAsync();

            return View(compare_product); // Trả về IEnumerable<CompareModel>
        }


        public async Task<IActionResult> DeleteCompare(int Id)
        {
            CompareModel compare = await _dataContext.Compares.FindAsync(Id);

            _dataContext.Compares.Remove(compare);
            await _dataContext.SaveChangesAsync();
            TempData["success"] = "Đã xóa thành công";
            return RedirectToAction("Compare", "Home");
        }
        

        public async Task<IActionResult> WishList()
        {
            var wishlist_product = await (from c in _dataContext.WishLists
                                         join p in _dataContext.Products on c.ProductId equals p.Id
                                         join u in _dataContext.Users on c.UserId equals u.Id
                                         select new WishListModel
                                         {
                                             Id = c.Id,
                                             ProductId = p.Id,
                                             UserId = u.Id,
                                             Product = p 
                                         }).ToListAsync();

            return View(wishlist_product); 
        }



        public async Task<IActionResult> DeleteWishlist(int Id)
        {
            WishListModel wishlist = await _dataContext.WishLists.FindAsync(Id);

            _dataContext.WishLists.Remove(wishlist);
            await _dataContext.SaveChangesAsync();
            TempData["success"] = "Đã xóa thành công";
            return RedirectToAction("WishList", "Home"); // ql trang home
        }
        public async Task<IActionResult>Contact()
        {
                var contact=await _dataContext.Contacts.FirstAsync();	
                return View(contact);
        }

        // Phương thức AddWishList: Thêm sản phẩm vào danh sách yêu thích
        [HttpPost]
        public async Task<IActionResult> AddWishList(int Id, WishListModel wishlistModel)
        {
            var user = await _userManager.GetUserAsync(User);

            // Kiểm tra xem sản phẩm đã có trong danh sách yêu thích của người dùng chưa
            var existingWishList = await _dataContext.WishLists
                .FirstOrDefaultAsync(w => w.ProductId == Id && w.UserId == user.Id);

            if (existingWishList != null)
            {
                // Trả về thông báo rằng sản phẩm đã có trong danh sách yêu thích
                return BadRequest(new { success = false, message = "Sản phẩm này đã có trong danh sách yêu thích." });
            }

            var wishlistProduct = new WishListModel
            {
                ProductId = Id,
                UserId = user.Id
            };

            _dataContext.WishLists.Add(wishlistProduct);

            try
            {
                await _dataContext.SaveChangesAsync();
                return Ok(new { success = true, message = "Thêm vào yêu thích sản phẩm thành công." });
            }
            catch (Exception)
            {
                // Trả về thông báo lỗi chung cho các lỗi khác
                return StatusCode(500, "Lỗi xảy ra trong quá trình thêm vào mục yêu thích.");
            }
        }



        [HttpPost]
            public async Task<IActionResult> AddCompare(int Id, CompareModel compareModel)
            {
                var user = await _userManager.GetUserAsync(User);
                var compareProduct = new CompareModel
                {


                    ProductId = Id,

                    UserId = user.Id
                };
                _dataContext.Compares.Add(compareProduct);

                try
                {
                    await _dataContext.SaveChangesAsync();
                    return Ok(new { success = true, message = "Thêm vào so sánh sản phẩm thành công" });
                }
                catch (Exception)
                {
                    return StatusCode(500, "lỗi xảy ra trong quá trình thêm vào mục so sánh");
                }
            }
            public IActionResult Privacy()
            {
                return View();
            }

            [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
            public IActionResult Error(int statuscode)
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


