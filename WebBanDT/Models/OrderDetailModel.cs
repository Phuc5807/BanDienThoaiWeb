using System.ComponentModel.DataAnnotations.Schema;

namespace WebBanDT.Models
{
	public class OrderDetailModel
	{
		public int Id { get; set; }
		public string UserName { get; set; }
		public string UserEmail {  get; set; }
		public string OrderCode { get; set; }
		public int ProductId { get; set; }
		public double Price { get; set; }
		public int Quantity { get; set; }
		public string Address { get; set; }
		//[ForeignKey("ProductId")]
		public ProductModel Product { get; set; }
	}
}
