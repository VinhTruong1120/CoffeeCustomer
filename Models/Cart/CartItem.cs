using System;

namespace Ban_Caffee.Models // Đổi về namespace chung để dễ gọi
{
    public class CartItem
    {
        public string? ProductId { get; set; }
        public string? ProductName { get; set; }
        public string? Img { get; set; }
        public decimal Price { get; set; }
        public int Quantity { get; set; }
        
        // Tính tổng tiền cho dòng này
        public decimal Total => Price * Quantity;

        // BẮT BUỘC PHẢI CÓ: Constructor rỗng để Session (JsonSerializer) hoạt động
        public CartItem() 
        {
        }

        // Constructor dùng để tạo mới từ Controller
        public CartItem(Product product)
        {
            ProductId = product.ProductId;
            ProductName = product.ProductName;
            Img = product.Img;
            Price = product.Price;
            Quantity = 1;
        }
    }
}