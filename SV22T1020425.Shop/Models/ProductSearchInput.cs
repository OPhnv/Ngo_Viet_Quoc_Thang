namespace SV22T1020425.Shop.Models
{
    public class ProductSearchInput
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string SearchValue { get; set; } = ""; // Tên hàng cần tìm
        public int CategoryID { get; set; } = 0;      // Loại hàng (0 là tất cả)
        public decimal MinPrice { get; set; } = 0;    // Giá thấp nhất
        public decimal MaxPrice { get; set; } = 0;    // Giá cao nhất
    }
}