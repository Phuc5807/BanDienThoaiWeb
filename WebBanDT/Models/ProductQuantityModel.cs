using System.ComponentModel.DataAnnotations;

namespace WebBanDT.Models
{
    public class ProductQuantityModel
    {
        [Key]
        public int Id { get; set; }
        [Required(ErrorMessage = "Yêu cầu không bỏ trống số lượng")]
        public int Quantity { get; set; }

        public int ProductId { get; set; }
        public DateTime DateCreated { get; set; }

    }
}
