using System.ComponentModel.DataAnnotations;

namespace WebBanDT.Models.ViewModels
{
    public class ProductDetailsViewModel
    {
        public ProductModel ProductDetals { get; set; }
        // public RatingModel RatingDetails { get; set; }
        [Required(ErrorMessage = "Yêu cầu nhập bình luận sản phẩm")]
        public string Comment { get; set; }
        [Required(ErrorMessage = "Yêu cầu nhập tên")]
        public string Name { get; set; }
        [Required(ErrorMessage = "Yêu cầu nhập Email")]
        public string Email { get; set; }
    }
}
