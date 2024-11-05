using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebBanDT.Models;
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
        //[HttpPost]
        //      public async Task<IActionResult> UpdateOrder(string orderCode,int status)
        //{
        //          var order = await _dataContext.Orders.FirstOrDefaultAsync(o=>o.OrderCode== orderCode);
        //	if (order == null)
        //	{
        //		return NotFound();
        //	}
        //	order.Status = status;
        //	_dataContext.Update(order);
        //		if (status == 0)
        //		{
        //			//lấy dữ liệu orderdetail dựa vào order.OrderCode
        //			var DetailsOrder = await _dataContext.OrderDetails
        //				.Include(od => od.Product)
        //				.Where(od => od.OrderCode == orderCode)
        //				.Select
        //				(od => new
        //				{
        //					od.Quantity,
        //					od.Product.Price,
        //					od.Product.CapitalPrice,
        //				}).ToListAsync();
        //			// Lấy data thống kê dựa vào ngày đặt hàng
        //			var statisticalModel = await _dataContext.Statisticals
        //			.FirstOrDefaultAsync(s => s.DateCreated.Date == order.CreatedDate.Date);

        //			if (statisticalModel != null)
        //			{
        //                      foreach (var orderDetail in DetailsOrder)
        //                      {

        //                          //tồn tại ngày thì cộng dồn
        //                          statisticalModel.Quantity += 1;
        //                          statisticalModel.Sold += orderDetail.Quantity;
        //                          statisticalModel.Revenue += (orderDetail.Quantity * orderDetail.Price);
        //                          statisticalModel.Profit += (orderDetail.Quantity * (orderDetail.Price - orderDetail.CapitalPrice));
        //                      }
        //                      _dataContext.Update(statisticalModel);
        //                  }	
        //                  else
        //			{
        //                      int new_quantity = 0;
        //                      int new_sold = 0;
        //                      double new_profit = 0;
        //                      foreach (var orderDetail in DetailsOrder)
        //				{
        //                          new_quantity += 1;
        //                          new_sold += orderDetail.Quantity;
        //                          new_profit += orderDetail.Price - orderDetail.CapitalPrice;
        //                          statisticalModel = new StatisticalModel
        //                          {
        //                              DateCreated = order.CreatedDate,
        //                              Quantity = new_quantity,
        //                              Sold = new_sold,
        //                              Revenue = orderDetail.Quantity * orderDetail.Price,
        //                              Profit = new_profit,
        //                          };
        //                      }


        //                  }		
        //			_dataContext.Add(statisticalModel);
        //		}
        //          try
        //          {
        //             await _dataContext.SaveChangesAsync();
        //              return Ok(new { success = true, message = "Trạng thái đơn hàng đã được cập nhật thành công" });
        //          }
        //          catch (Exception ex)
        //	{
        //		return StatusCode(500,"Xảy ra lỗi trong quá trình cập nhật đơn hàng");
        //	}

        //      }
        [HttpPost]
        public async Task<IActionResult> UpdateOrder(string orderCode, int status)
        {
            var order = await _dataContext.Orders.FirstOrDefaultAsync(o => o.OrderCode == orderCode);
            if (order == null)
            {
                return NotFound();
            }

            order.Status = status;
            _dataContext.Update(order);

            if (status == 0)
            {
                // Lấy chi tiết đơn hàng dựa vào mã đơn hàng
                var DetailsOrder = await _dataContext.OrderDetails
                    .Include(od => od.Product)
                    .Where(od => od.OrderCode == orderCode)
                    .Select(od => new
                    {
                        od.Quantity,
                        od.Product.Price,
                        od.Product.CapitalPrice,
                    }).ToListAsync();

                // Lấy dữ liệu thống kê dựa vào ngày tạo đơn hàng
                var statisticalModel = await _dataContext.Statisticals
                    .FirstOrDefaultAsync(s => s.DateCreated.Date == order.CreatedDate.Date);

                if (statisticalModel != null)
                {
                    // Nếu đã tồn tại bản ghi cho ngày này, cộng dồn các giá trị
                    foreach (var orderDetail in DetailsOrder)
                    {
                        statisticalModel.Quantity += 1;
                        statisticalModel.Sold += orderDetail.Quantity;
                        statisticalModel.Revenue += (orderDetail.Quantity * orderDetail.Price);
                        statisticalModel.Profit += (orderDetail.Quantity * (orderDetail.Price - orderDetail.CapitalPrice));
                    }
                    _dataContext.Update(statisticalModel);
                }
                else
                {
                    // Khởi tạo các biến tích lũy
                    int new_quantity = 0;
                    int new_sold = 0;
                    double new_revenue = 0;
                    double new_profit = 0;

                    // Tích lũy giá trị cho bản ghi mới
                    foreach (var orderDetail in DetailsOrder)
                    {
                        new_quantity += 1;
                        new_sold += orderDetail.Quantity;
                        new_revenue += orderDetail.Quantity * orderDetail.Price;
                        new_profit += orderDetail.Quantity * (orderDetail.Price - orderDetail.CapitalPrice);
                    }

                    // Tạo instance StatisticalModel mới sau khi tích lũy
                    statisticalModel = new StatisticalModel
                    {
                        DateCreated = order.CreatedDate,
                        Quantity = new_quantity,
                        Sold = new_sold,
                        Revenue = new_revenue,
                        Profit = new_profit,
                    };

                    _dataContext.Add(statisticalModel);
                }
            }

            try
            {
                await _dataContext.SaveChangesAsync();
                return Ok(new { success = true, message = "Trạng thái đơn hàng đã được cập nhật thành công" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Xảy ra lỗi trong quá trình cập nhật đơn hàng");
            }
        }

    }
}
