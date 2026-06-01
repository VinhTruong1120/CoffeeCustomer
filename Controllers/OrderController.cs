using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Http;       
using Microsoft.EntityFrameworkCore;   
using Ban_Caffee.Models;               
using Ban_Caffee.Models.ViewModel;
using Ban_Caffee.OrderService; 

namespace Ban_Caffee.Controllers
{
    public class OrderController : Controller
    {
        private readonly ILogger<OrderController> _logger;
        private readonly MyDbContext _context; 
        private readonly ILoggerFactory _loggerFactory;

        public OrderController(ILogger<OrderController> logger, MyDbContext context, ILoggerFactory loggerFactory)
        {
            _logger = logger;
            _context = context;
            _loggerFactory = loggerFactory;
        }

        // ... (Giữ nguyên Index, History, Details) ...
        public IActionResult Index() { return View(); }

        public IActionResult History() 
        {
            var sessionUserId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(sessionUserId)) return RedirectToAction("Login", "User");
            var orders = _context.Orders.Where(o => o.CustomerId == sessionUserId).OrderByDescending(o => o.RecivingDate).ToList();
            return View(orders);
        }

        public IActionResult Details(string id)
        {
            if (string.IsNullOrEmpty(id)) return NotFound();
            var order = _context.Orders
                .Include(o => o.OrderDetails).ThenInclude(od => od.Product)
                .Include(o => o.Customer).ThenInclude(c => c.CustomerDetail)
                .FirstOrDefault(o => o.OrderId == id);
            return order == null ? NotFound() : View(order);
        }

        [HttpGet]
        public IActionResult Checkout()
        {
            var sessionUserId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(sessionUserId)) return RedirectToAction("Login", "User");

            var cartSession = HttpContext.Session.GetString("Cart");
            var cart = string.IsNullOrEmpty(cartSession) ? new Cart() : JsonSerializer.Deserialize<Cart>(cartSession);
            
            if (cart == null || !cart.Items.Any()) return RedirectToAction("Index", "Home");

            var customer = _context.CustomerDetails.FirstOrDefault(c => c.CustomerId == sessionUserId);
            var viewModel = new CheckoutViewModel
            {
                ReceiverName = customer?.FullName,
                ReceiverPhone = customer?.PhoneNum,
                ReceiverAddress = customer?.Addr,
                CartItems = cart.Items,
                GrandTotal = (decimal)cart.TotalMoney() 
            };
            return View(viewModel);
        }

        // POST: Checkout
        [HttpPost]
        public async Task<IActionResult> Checkout(CheckoutViewModel model)
        {
            var sessionUserId = HttpContext.Session.GetString("UserId");
            var cartSession = HttpContext.Session.GetString("Cart");
            
            Cart cart = null;
            if (!string.IsNullOrEmpty(cartSession)) cart = JsonSerializer.Deserialize<Cart>(cartSession);

            if (cart == null || !cart.Items.Any()) return RedirectToAction("Index", "Home");

            try 
            {
                // 1. Chuẩn bị danh sách sản phẩm
                List<ProductItem> listProducts = cart.Items.Select(item => new ProductItem 
                {
                    Masp = item.ProductId,
                    SoLuong = item.Quantity
                }).ToList();

                // 2. Gọi Service
                var productItemService = new ProductItem(_context, _loggerFactory.CreateLogger<ProductItem>());

                // Gọi hàm taoDon: Chỉ truyền list sản phẩm và user ID. 
                // Hàm này sẽ tự sinh OrderId (DH...) và truyền StaffId = 0 để Procedure xử lý.
                var newOrder = await productItemService.taoDon(listProducts, sessionUserId);

                if (newOrder != null)
                {
                    HttpContext.Session.Remove("Cart");
                    return View("OrderSuccess");
                }
                else
                {
                    throw new Exception("Không thể tạo đơn hàng (lỗi hệ thống).");
                }
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Lỗi đặt hàng: " + ex.Message;
                _logger.LogError(ex, "Checkout Failed");
                model.CartItems = cart.Items;
                model.GrandTotal = (decimal)cart.TotalMoney();
                return View(model);
            }
        }
    }
}