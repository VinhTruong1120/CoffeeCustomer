using Microsoft.AspNetCore.Mvc;
using Ban_Caffee.Models; // Namespace chứa class Cart, CartItem
using System.Text.Json;       // Để xử lý Session

namespace Ban_Caffee.Controllers
{
    public class CartController : Controller
    {
        private readonly MyDbContext _context; // Cần cái này để tra cứu sản phẩm

        // Inject DbContext vào Constructor
        public CartController(MyDbContext context)
        {
            _context = context;
        }

        // Helper: Lấy giỏ hàng từ Session
        private Cart GetCartFromSession()
        {
            var sessionCart = HttpContext.Session.GetString("Cart");
            if (sessionCart != null)
            {
                return JsonSerializer.Deserialize<Cart>(sessionCart);
            }
            return new Cart();
        }

        // Helper: Lưu giỏ hàng vào Session
        private void SaveCartToSession(Cart cart)
        {
            var sessionCart = JsonSerializer.Serialize(cart);
            HttpContext.Session.SetString("Cart", sessionCart);
        }

        // 1. Trang hiển thị giỏ hàng
        public IActionResult GioHang()
        {
            // 1. Lấy giỏ hàng (Code cũ)
            var cart = GetCartFromSession();

            // 2. --- LẤY SẢN PHẨM GỢI Ý ---
            if (_context.Products != null)
            {
                ViewBag.RelatedProducts = _context.Products
                                            .Take(4) // Lấy 4 món
                                            .ToList(); 
            }
            else 
            {
                ViewBag.RelatedProducts = new List<Product>();
            }
            // -------------------------------------------

            return View(cart);
        }

        // 2. Thêm sản phẩm vào giỏ
        public IActionResult AddToCart(string id)
        {
            // 1. KIỂM TRA ĐĂNG NHẬP
            var userId = HttpContext.Session.GetString("UserId");

            if (string.IsNullOrEmpty(userId))
            {
                // Nếu chưa đăng nhập (Session rỗng) -> Chuyển hướng sang trang Login
                return RedirectToAction("Login", "User"); 
                // Lưu ý: "Login" là tên hàm, "User" là tên UserController của bạn
            }

            // ==========================================
            // 2. NẾU ĐÃ ĐĂNG NHẬP THÌ CHẠY TIẾP LOGIC THÊM GIỎ HÀNG
            // ==========================================
            
            var cart = GetCartFromSession();
            var product = _context.Products.FirstOrDefault(p => p.ProductId == id);
            
            if (product != null)
            {
                var item = new CartItem(product);
                cart.AddItem(item);
                SaveCartToSession(cart);
            }

            // Thêm xong thì load lại trang hiện tại hoặc về trang chủ
            return Redirect(Request.Headers["Referer"].ToString());
        }

        [HttpPost]
        public IActionResult UpdateQuantity(string id, int quantity)
        {
            var cart = GetCartFromSession();
            
            // Gọi hàm cập nhật trong Model Cart
            cart.UpdateQuantity(id, quantity);
            
            SaveCartToSession(cart);
            
            return RedirectToAction("GioHang");
        }

        // 4. Xóa sản phẩm
        public IActionResult RemoveFromCart(string id)
        {
            var cart = GetCartFromSession();
            
            // Gọi hàm xóa trong Model Cart
            cart.RemoveItem(id);
            
            SaveCartToSession(cart);
            
            return RedirectToAction("GioHang");
        }
    }
}