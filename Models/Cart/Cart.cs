using System;
using System.Collections.Generic;
using System.Linq;

namespace Ban_Caffee.Models // Đổi về namespace chung
{
    public class Cart
    {
        // Phải để dạng Property { get; set; } thì Json mới lưu được vào Session
        public List<CartItem> Items { get; set; } 

        public Cart()
        {
            Items = new List<CartItem>();
        }

        // Hàm này để Layout gọi hiển thị số lượng trên menu
        public int Quantity()
        {
            return Items.Sum(x => x.Quantity);
        }

        public decimal TotalMoney()
        {
            return Items.Sum(x => x.Total);
        }

        // Hàm thêm sản phẩm (Logic xử lý DB sẽ nằm ở Controller truyền vào đây)
        public void AddItem(CartItem item)
        {
            var existingItem = Items.FirstOrDefault(x => x.ProductId == item.ProductId);
            if (existingItem != null)
            {
                existingItem.Quantity += item.Quantity;
            }
            else
            {
                Items.Add(item);
            }
        }

        public void RemoveItem(string id)
        {
            var item = Items.FirstOrDefault(x => x.ProductId == id);
            if (item != null)
            {
                Items.Remove(item);
            }
        }
        
        // Cập nhật số lượng (Dùng cho trang giỏ hàng)
        public void UpdateQuantity(string id, int newQuantity)
        {
            var item = Items.FirstOrDefault(x => x.ProductId == id);
            if (item != null)
            {
                if (newQuantity > 0)
                    item.Quantity = newQuantity;
                else
                    Items.Remove(item);
            }
        }
    }
}