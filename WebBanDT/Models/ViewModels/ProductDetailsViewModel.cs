using System.ComponentModel.DataAnnotations;

namespace WebBanDT.Models.ViewModels
{
    public class ProductDetailsViewModel
    {
        public ProductModel ProductDetals { get; set; }
        public IEnumerable<RatingModel> Ratings { get; set; }  // Danh sách đánh giá
        public string Comment { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public int Star { get; set; }  // Thêm thuộc tính sao để gán trong form
        public DateTime Time { get; set; }

    }
}
