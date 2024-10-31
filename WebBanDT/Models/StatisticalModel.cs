namespace WebBanDT.Models
{
    public class StatisticalModel
    {
        public int Id { get; set; }
        public int Quantity { get; set; }//so lượng bán
        public int Sold {  get; set; }//so lượng đơn hàng
        public int Revenue {  get; set; }//Doanh thu
        public int Profit { get; set; }//Lơi nhuận
        public DateTime DateCreated { get; set; }
    }
}
