using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using WebBanDT.Models.Repository;

namespace WebBanDT.Areas.Admin.Controllers
{
    [Area("Admin")]

    [Authorize(Roles = "Admin")] // Chỉ cho phép người dùng có vai trò Admin
    public class DashboardController : Controller
    {
        private readonly DataContext _dataContext;
        private readonly IWebHostEnvironment _webHostEnvironment;
        public DashboardController(DataContext context, IWebHostEnvironment webHostEnvironment)
        {
            _dataContext = context;
            _webHostEnvironment = webHostEnvironment;
        }
        public IActionResult Index()
        {
            // Tính tổng giá trị sản phẩm từ OrderDetails
            var totalProductValue = (decimal)_dataContext.OrderDetails
                .Sum(od => (od.Price) * (od.Quantity));
            // Tính tổng giá trị sản phẩm nhập vào (tổng tiền nhập hàng)
            //var totalCapitalValue = (decimal)_dataContext.OrderDetails
            //    .Sum(od => (od.Product.CapitalPrice) * (od.Quantity));
            // Tính tổng phí vận chuyển từ Orders
            var totalShippingCost = _dataContext.Orders
                .Sum(o => o.ShippingCost);
            
            // Định dạng tổng giá trị sản phẩm mà không có hai chữ số thập phân
            ViewBag.TotalProductValue = Math.Floor(totalProductValue).ToString("N0", new CultureInfo("vi-VN")) + " VND";

            // Định dạng tổng phí vận chuyển mà không có hai chữ số thập phân
            ViewBag.TotalShippingCost = Math.Floor(totalShippingCost).ToString("N0", new CultureInfo("vi-VN")) + " VND";

            // Tổng doanh thu
            var totalRevenue = totalProductValue + totalShippingCost;
            //var tongDoanhThu=totalProductValue - totalCapitalValue;
            //ViewBag.TongDoanhThuSauTruGiaNhap = totalRevenue.ToString("N0", new CultureInfo("vi-VN")) + " VND";
         
            // Lưu vào ViewBag
            ViewBag.TotalRevenue = totalRevenue.ToString("N0") ;
            var count_product=_dataContext.Products.Count();
            var count_order=_dataContext.Orders.Count();    
            var count_category=_dataContext.Categories.Count();
            var count_brand = _dataContext.Brands.Count();
            var count_user= _dataContext.Users.Count();
            ViewBag.CountProduct = count_product;
            ViewBag.CountOrder = count_order;
            ViewBag.CountCategory = count_category;
            ViewBag.CountBrand = count_brand;
            ViewBag.CountUser = count_user;
            // Lấy doanh thu từ OrderDetails và tính tổng tiền từng đơn hàng
            var orderRevenue = _dataContext.OrderDetails
                .GroupBy(detail => detail.OrderCode)
                .Select(group => new
                {
                    OrderCode = group.Key,
                    TotalRevenue = group.Sum(d => d.Price * d.Quantity)
                });

            // Kết hợp với bảng Orders để nhóm theo ngày
            var doanhThuTheoNgay = _dataContext.Orders
                .Join(orderRevenue,
                    order => order.OrderCode,
                    revenue => revenue.OrderCode,
                    (order, revenue) => new
                    {
                        order.CreatedDate,
                        revenue.TotalRevenue
                    })
                .GroupBy(o => o.CreatedDate.Date)
                .Select(g => new
                {
                    Ngay = g.Key,
                    TongDoanhThu = g.Sum(x => x.TotalRevenue)
                })
                .OrderBy(g => g.Ngay)
                .ToList();

            // Chuyển đổi dữ liệu cho Chart.js
            var ngayList = doanhThuTheoNgay.Select(d => d.Ngay.ToString("dd-MM-yyyy")).ToList();
            var doanhThuList = doanhThuTheoNgay.Select(d => d.TongDoanhThu).ToList();

            // Gửi dữ liệu đến View
            ViewBag.NgayList = ngayList;
            ViewBag.DoanhThuList = doanhThuList;
            return View();
        }
        [HttpPost]
        [Route("GetChartData")]
        public async Task<IActionResult>  GetChartData()
        {
            var data = _dataContext.Statisticals
                .Select(s => new
                {
                    date = s.DateCreated.ToString("yyyy-MM-dd"),
                    sold = s.Sold,
                    quantity = s.Quantity,
                    revenue = s.Revenue,
                    profit = s.Profit
                }).ToList();
            return Json(data);
        }
        [HttpPost]
        [Route("GetChartDataBySelect")]
        public async Task<IActionResult> GetChartDataBySelect(DateTime startDate,DateTime endDate)
        {
            var data = _dataContext.Statisticals
                .Where(s=>s.DateCreated>=startDate&&s.DateCreated<=endDate)
                .Select(s => new
                {
                    date = s.DateCreated.ToString("yyyy-MM-dd"),
                    sold = s.Sold,
                    quantity = s.Quantity,
                    revenue = s.Revenue,
                    profit = s.Profit
                }).ToList();
            return Json(data);
        }

        [HttpPost]
        [Route("FilterData")]
        public async Task<IActionResult> FilterData(DateTime? formDate, DateTime? toDate)
        {
            var query = _dataContext.Statisticals.AsQueryable();
            if (formDate.HasValue)
            {
                query = query.Where(s => s.DateCreated >= formDate);
            }
            if (toDate.HasValue)
            {
                query = query.Where(s => s.DateCreated <= toDate);
            }
            var data = query.Select(s => new
            {
                date = s.DateCreated.ToString("yyyy-MM-dd"),
                sold = s.Sold,
                quantity = s.Quantity,
                revenue = s.Revenue,
                profit = s.Profit
            }).ToList();
            return Json(data);
        }

        //public IActionResult ThongKeDoanhThuTheoNgay()
        //{
        //    // Lấy doanh thu từ OrderDetails và tính tổng tiền từng đơn hàng
        //    var orderRevenue = _dataContext.OrderDetails
        //        .GroupBy(detail => detail.OrderCode)
        //        .Select(group => new
        //        {
        //            OrderCode = group.Key,
        //            TotalRevenue = group.Sum(d => d.Price * d.Quantity)
        //        });

        //    // Kết hợp với bảng Orders để nhóm theo ngày
        //    var doanhThuTheoNgay = _dataContext.Orders
        //        .Join(orderRevenue,
        //            order => order.OrderCode,
        //            revenue => revenue.OrderCode,
        //            (order, revenue) => new
        //            {
        //                order.CreatedDate,
        //                revenue.TotalRevenue
        //            })
        //        .GroupBy(o => o.CreatedDate.Date)
        //        .Select(g => new
        //        {
        //            Ngay = g.Key,
        //            TongDoanhThu = g.Sum(x => x.TotalRevenue)
        //        })
        //        .OrderBy(g => g.Ngay)
        //        .ToList();

        //    // Chuyển đổi dữ liệu cho Chart.js
        //    var ngayList = doanhThuTheoNgay.Select(d => d.Ngay.ToString("dd-MM-yyyy")).ToList();
        //    var doanhThuList = doanhThuTheoNgay.Select(d => d.TongDoanhThu).ToList();

        //    // Gửi dữ liệu đến View
        //    ViewBag.NgayList = ngayList;
        //    ViewBag.DoanhThuList = doanhThuList;

        //    return View();
        //}

    }
}
