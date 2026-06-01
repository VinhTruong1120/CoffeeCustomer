using Ban_Caffee.Models;
using Ban_Caffee.Models.ViewModel;
using Ban_Caffee.Sevvice.HashPassword;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Ban_Caffee.Controllers
{
    public class UserController : Controller
    {
        private readonly IPasswordService passwordService;
        // 1. Chỉ giữ lại biến _context được Inject vào
        private readonly MyDbContext _context;

        public UserController(MyDbContext context, IPasswordService passwordService)
        {
            _context = context;
            this.passwordService = passwordService;
        }

        // --- LOGIN ---
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public IActionResult LoginSubmit(string UserName, string Password)
        {
            // 2. Sử dụng _context thay vì db
            var customer = _context.Customers.FirstOrDefault(x => x.UserName == UserName);

            if (customer != null)
            {
                System.Console.WriteLine("KT pass word:");
                if (passwordService.VerifyPassword(Password, customer.Password))
                {

                    HttpContext.Session.SetString("UserId", customer.CustomerId);

                    return RedirectToAction("Index", "Home");
                }

            }
            ViewBag.Error = "Tên đăng nhập hoặc mật khẩu không chính xác";
            return View("Login");
        }

        // --- REGISTER ---

        // 3. Thêm hàm này để hiển thị trang đăng ký
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        // [ValidateAntiForgeryToken] -> Tạm bỏ dòng này nếu bạn dùng Form HTML thường để tránh lỗi 400
        public async Task<IActionResult> Register(string email, string password, string fullname, string address, string phone, string cccd)
        {
            // Lưu ý: Đổi tên tham số 'addr' thành 'address' để khớp với View HTML
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ViewBag.Error = "Vui lòng nhập đầy đủ thông tin!";
                return View();
            }

            // Logic tạo ID
            string newId = "US";
            if (!string.IsNullOrEmpty(phone) && phone.Length >= 4 && !string.IsNullOrEmpty(cccd) && cccd.Length >= 4)
            {
                string last4phone = phone.Substring(phone.Length - 4);
                string last4cccd = cccd.Substring(cccd.Length - 4);
                newId += last4phone + last4cccd;
            }
            else
            {
                Random rnd = new Random();
                newId += rnd.Next(10000000, 99999999).ToString();
            }
            //Bâm mật khẩu 
            System.Console.WriteLine("password: " + password);
            string Hashpassword = passwordService.HashPassword(password);
            // 4. Sửa lại các tham số SQL cho đúng tên và đúng biến
            var pEmail = new SqlParameter("@Email", email);
            var pName = new SqlParameter("@name", fullname ?? ""); // Xử lý null
            var pId = new SqlParameter("@Id", newId);

            // Sửa lỗi: Tham số @adrr lấy biến address
            var pAddr = new SqlParameter("@adrr", address ?? "");

            var pPhone = new SqlParameter("@PhoneNum", phone ?? "");
            var pPass = new SqlParameter("@PassWord", Hashpassword);

            try
            {
                // Thực thi Procedure
                await _context.Database.ExecuteSqlRawAsync(
                    "EXEC customers.usp_CreateNewCustomer @Email, @name, @Id, @adrr, @PhoneNum, @PassWord",
                    pEmail, pName, pId, pAddr, pPhone, pPass
                );

                TempData["RegisterSuccess"] = "Đăng ký thành công! ID của bạn là: " + newId;
                // Đăng ký xong chuyển sang trang Login
                return RedirectToAction("Login");
            }
            catch (SqlException ex)
            {
                // Đây là nơi bắt các lỗi từ SQL như RAISERROR hoặc vi phạm ràng buộc
                ViewBag.Error = "Lỗi từ Database: " + ex.Message;
                // In ra console để debug kỹ hơn
                System.Diagnostics.Debug.WriteLine("SQL Error Number: " + ex.Number);
                return View();
            }
            catch (Exception ex)
            {
                // Bắt lỗi SQL (ví dụ trùng Email)
                ViewBag.Error = "Lỗi đăng ký: " + ex.Message;
                return View();
            }
        }

        // Trong UserController.cs hoặc HomeController.cs (tùy nơi bạn đặt)
        public IActionResult Profile()
        {
            // 1. Lấy session
            var userId = HttpContext.Session.GetString("UserId");

            // DEBUG: Nếu Session null -> Chắc chắn về Login
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login", "User");
            }

            // 2. Tìm trong DB
            var user = _context.CustomerDetails
                            .FirstOrDefault(u => u.Email == userId || u.CustomerId == userId);

            // DEBUG: Nếu tìm DB không thấy -> Về Login
            if (user == null)
            {
                return RedirectToAction("Login", "User");
            }

            return View(user);
        }

        [HttpGet]
        public IActionResult EditProfile()
        {
            // Lấy ID từ Session (được set lúc Login)
            var userId = HttpContext.Session.GetString("UserId");

            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login");
            }

            // Lấy thông tin từ bảng tài khoản (Customers) để lấy Email, SĐT
            var customer = _context.Customers.FirstOrDefault(c => c.CustomerId == userId);

            // Lấy thông tin từ bảng chi tiết (CustomerDetails) để lấy Tên, Địa chỉ
            var detail = _context.CustomerDetails.FirstOrDefault(d => d.CustomerId == userId);

            if (customer == null || detail == null)
            {
                return NotFound("Không tìm thấy thông tin người dùng.");
            }

            // Đổ dữ liệu vào ViewModel để hiển thị lên View
            var model = new EditProfileViewModel
            {
                FullName = detail.FullName,
                Address = detail.Addr,
                Phone = detail.PhoneNum,
                Email = detail.Email
            };

            return View(model);
        }

        // 2. POST: Nhận dữ liệu và Lưu xuống DB
        [HttpPost]
        [ValidateAntiForgeryToken] // Nên bật lại cái này để bảo mật form
        public IActionResult EditProfile(EditProfileViewModel model)
        {
            // Kiểm tra tính hợp lệ (Rỗng, sai định dạng...)
            if (!ModelState.IsValid)
            {
                return View(model); // Trả về form để báo lỗi
            }

            var userId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userId)) return RedirectToAction("Login");

            // Truy vấn lại dữ liệu từ DB để cập nhật
            var customer = _context.Customers.FirstOrDefault(c => c.CustomerId == userId);
            var detail = _context.CustomerDetails.FirstOrDefault(d => d.CustomerId == userId);

            if (customer != null && detail != null)
            {
                try
                {
                    detail.FullName = model.FullName;
                    detail.Addr = model.Address;
                    detail.PhoneNum = model.Phone;

                    // Lưu thay đổi xuống Database
                    _context.SaveChanges();

                    TempData["SuccessMessage"] = "Cập nhật hồ sơ thành công!";

                    // Cập nhật xong quay về trang Profile
                    return RedirectToAction("Profile");
                }
                catch (Exception ex)
                {
                    ViewBag.Error = "Có lỗi xảy ra khi lưu: " + ex.Message;
                    return View(model);
                }
            }

            ModelState.AddModelError("", "Không tìm thấy người dùng trong cơ sở dữ liệu.");
            return View(model);
        }

        [HttpGet]
        public IActionResult ChangePassword()
        {
            var userId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login");
            }
            return View();
        }

        // 2. POST: Xử lý đổi mật khẩu
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userId = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userId)) return RedirectToAction("Login");

            // Tìm user trong bảng Customers (nơi chứa Password)
            var customer = _context.Customers.FirstOrDefault(c => c.CustomerId == userId);

            if (customer == null)
            {
                return RedirectToAction("Login");
            }

            // A. Kiểm tra mật khẩu cũ có đúng không
            bool isOldPasswordCorrect = passwordService.VerifyPassword(model.OldPassword, customer.Password);

            if (!isOldPasswordCorrect)
            {
                ModelState.AddModelError("OldPassword", "Mật khẩu hiện tại không chính xác.");
                return View(model);
            }

            // B. Mã hóa mật khẩu mới
            string newPasswordHash = passwordService.HashPassword(model.NewPassword);

            // C. Lưu vào Database
            try
            {
                customer.Password = newPasswordHash;
                _context.SaveChanges();

                TempData["SuccessMessage"] = "Đổi mật khẩu thành công!";
                return RedirectToAction("Profile");
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Lỗi khi cập nhật mật khẩu: " + ex.Message;
                return View(model);
            }
        }
    }
}