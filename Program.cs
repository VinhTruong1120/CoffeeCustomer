using Ban_Caffee.Models;
using Ban_Caffee.Services;
using Ban_Caffee.Sevvice.HashPassword; // Kiểm tra lại namespace này xem chữ "Sevvice" có viết sai chính tả trong folder không nhé
//using DotNetEnv;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

// =========================================================
// PHẦN 1: CẤU HÌNH DỊCH VỤ (SERVICES)
// =========================================================

// 1. Cấu hình Database
//Env.Load();
//string connectionString = Env.GetString("constr");

// ASP.NET Core tự đọc Environment Variables
var connectionString = builder.Configuration.GetConnectionString("Default");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new Exception("❌ Không tìm thấy ConnectionStrings:Default trong environment variables");
}

// if (string.IsNullOrEmpty(connectionString))
// {
//     // Lưu ý: Password nên bảo mật, không nên để hardcode khi đưa lên production
//     connectionString = "Server=LAPTOP-1NE8K1LH\\SQLEXPRESS;Database=StoreManageMent;User Id=sa;Password=123456789;TrustServerCertificate=True;";
//     Console.WriteLine("⚠️ Cảnh báo: Không đọc được file .env, đang dùng chuỗi kết nối mặc định.");
// }

builder.Services.AddDbContext<MyDbContext>(options =>
    options.UseSqlServer(connectionString));

// 2. Cấu hình Session
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60); // Tăng lên 60 phút cho thoải mái
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

// 3. Đăng ký các Service cốt lõi
builder.Services.AddHttpContextAccessor(); // Cho phép truy cập Session ở View/Layout
builder.Services.AddScoped<IPasswordService, BCryptPasswordSevice>(option => new BCryptPasswordSevice(10));

// 4. Cấu hình HttpClient (Nếu sau này dùng API)
builder.Services.AddHttpClient<ICustomerAuthService, CustomerAuthService>(client =>
{
    client.BaseAddress = new Uri("https://your-api-domain.com");
});

// 5. Xử lý đọc JSON Danh mục ( QUAN TRỌNG CHO LAYOUT )
try
{
    // Lấy đường dẫn tới thư mục wwwroot một cách an toàn
    string webRootPath = builder.Environment.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
    string jsonFilePath = Path.Combine(webRootPath, "json", "danhmuc.json");

    if (File.Exists(jsonFilePath))
    {
        string jsonText = File.ReadAllText(jsonFilePath);

        // Cấu hình để map không phân biệt hoa thường (Ví dụ JSON: "maDm" -> C#: "MaDm")
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        var danhMucList = JsonSerializer.Deserialize<List<DanhMuc>>(jsonText, options);

        if (danhMucList != null && danhMucList.Count > 0)
        {
            builder.Services.AddSingleton(danhMucList);
            Console.WriteLine($"Đã tải thành công {danhMucList.Count} danh mục từ JSON.");
        }
        else
        {
            Console.WriteLine("File JSON rỗng hoặc lỗi định dạng.");
            builder.Services.AddSingleton(new List<DanhMuc>());
        }
    }
    else
    {
        Console.WriteLine($" Không tìm thấy file JSON tại: {jsonFilePath}");
        builder.Services.AddSingleton(new List<DanhMuc>());
    }
}
catch (Exception ex)
{
    Console.WriteLine($" Lỗi khi đọc JSON: {ex.Message}");
    builder.Services.AddSingleton(new List<DanhMuc>());
}

// 6. Đăng ký MVC
builder.Services.AddControllersWithViews();
builder.Services.AddHealthChecks()
    .AddSqlServer(
        connectionString: builder.Configuration.GetConnectionString("Default"),
        name: "sqlserver",
        timeout: TimeSpan.FromSeconds(5)
    );


// =========================================================
// PHẦN 2: BUILD APP
// =========================================================
var app = builder.Build();


// =========================================================
// PHẦN 3: MIDDLEWARE PIPELINE
// =========================================================

// Cấu hình hiển thị lỗi
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles(); // Để load CSS, JS, Ảnh từ wwwroot

app.UseRouting();

// Thứ tự quan trọng: Session -> Authentication (nếu có) -> Authorization
app.UseSession();
app.UseAuthorization();
app.MapHealthChecks("/health");

// Định tuyến URL
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
