using Ban_Caffee.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using static System.Runtime.InteropServices.JavaScript.JSType;
using Microsoft.EntityFrameworkCore;
using Ban_Caffee.Sevvice.HashPassword;

namespace Ban_Caffee.Controllers;

public class HomeController : Controller
{

    private readonly ILogger<HomeController> _logger;
    private readonly MyDbContext _context;

    public HomeController(ILogger<HomeController> logger, MyDbContext context)
    {
        _logger = logger;
        _context = context;
    }
    MyDbContext db = new MyDbContext();

    public IActionResult Index(string maDm, string keyword, decimal? minPrice, decimal? maxPrice, string sortOrder, string[] selectedTypes)
    {
        // 1. DATA CHO SLIDER & KHỞI TẠO QUERY
        ViewBag.SliderProducts = _context.Products.OrderByDescending(p => p.Price).Take(3).ToList();

        var query = _context.Products
                            .Include(p => p.Subcategory).Where(p => p.SubcategoryId != "DM00000012")
                            .OrderByDescending(p => p.SubcategoryId)
                            //.ThenInclude(s => s.Category) //nếu muốn lọc sâu đến bảng Category cha
                            .AsQueryable();

        ViewBag.CurrentFilter = "Tất cả sản phẩm";

        // 2. XỬ LÝ LỌC (LOGIC CHÍNH)
        // A. Lọc theo DANH MỤC (Sidebar bên trái)
        if (!string.IsNullOrEmpty(maDm))
        {
            maDm = maDm.Trim();
            query = query.Where(p => p.SubcategoryId.Contains(maDm));

            // Lấy tên danh mục để hiển thị tiêu đề
            var tenDanhMuc = _context.SubCategories
                                     .Where(s => s.SubCategoryId.Contains(maDm))
                                     .Select(s => s.SubCategoryName)
                                     .FirstOrDefault();

            ViewBag.CurrentFilter = tenDanhMuc ?? maDm;
        }

        // B. Lọc theo TỪ KHÓA (Search Bar)
        if (!string.IsNullOrEmpty(keyword))
        {
            keyword = keyword.Trim();
            // chuyển về chữ thường không dấu để tìm kiếm
            string keywordUnsigned = Sevvice.HashPassword.VietnameseHelper.RemoveSign4VietnameseString(keyword).ToLower();

            ViewBag.CurrentFilter = $"Kết quả tìm kiếm cho '{keyword}'";
            //lấy dữ liệu và lọc
            var allProduct = _context.Products.ToList();
            var results = allProduct
                                  .Where(p => VietnameseHelper.RemoveSign4VietnameseString(p.ProductName)
                                      .ToLower()
                                      .Contains(keywordUnsigned)
                                  )
                                  .ToList();

            ViewBag.CurrentFilter = $"Kết quả tìm kiếm: '{keywordUnsigned}'";
        }

        // C. Lọc theo KHOẢNG GIÁ (Filter Form)
        if (minPrice.HasValue)
        {
            query = query.Where(p => p.Price >= minPrice.Value);
        }
        if (maxPrice.HasValue)
        {
            query = query.Where(p => p.Price <= maxPrice.Value);
        }

        // D. Lọc theo LOẠI SẢN PHẨM (Filter Form - Checkbox)
        if (selectedTypes != null && selectedTypes.Length > 0)
        {
            query = query.Where(p => selectedTypes.Any(type =>
                p.Subcategory.SubCategoryName.Contains(type) ||
                p.Subcategory.Category.CategoryName.Contains(type)
            ));
        }

        // 3. XỬ LÝ SẮP XẾP (SORT)
        switch (sortOrder)
        {
            case "price_asc": // Giá tăng dần
                query = query.OrderBy(p => p.Price);
                break;
            case "price_desc": // Giá giảm dần
                query = query.OrderByDescending(p => p.Price);
                break;
            default:
                query = query.OrderByDescending(p => p.ProductId);
                break;
        }

        // 4. LƯU TRẠNG THÁI (để hiển thị lại trên Form Lọc)
        ViewBag.MinPrice = minPrice ?? 0;
        ViewBag.MaxPrice = maxPrice ?? 200000;
        ViewBag.SortOrder = sortOrder;
        // Nếu maDm có giá trị thì giữ lại để View biết đang active mục nào
        ViewBag.ActiveMaDm = maDm;

        // 5. TRẢ KẾT QUẢ VỀ VIEW
        var result = query.ToList();

        return View(result);
    }

    // 
    public IActionResult ProductsBySubCategory(string subCid)
    {
        return RedirectToAction("Index", new { maDm = subCid });
    }

    public IActionResult Detail(string id)
    {
        if (string.IsNullOrEmpty(id)) return NotFound();
        var pd = _context.Products.Include(p => p.Subcategory).FirstOrDefault(x => x.ProductId == id);
        if (pd == null) return NotFound();
        ViewBag.SanphamLienQuan = _context.Products.Where(x => x.SubcategoryId == pd.SubcategoryId && x.ProductId != id).Take(4).ToList();
        return View(pd);
    }
    public IActionResult Search(string keyword)

    {
        if (string.IsNullOrEmpty(keyword))
        {
            ViewBag.CurrentFilter = "Tất cả sản phẩm";
            return View("Index", _context.Products.ToList());
        }
        //cắt khoảng trắng thừa và
        keyword = keyword.Trim();
        // chuyển về chữ thường không dấu để tìm kiếm
        string keywordUnsigned = Sevvice.HashPassword.VietnameseHelper.RemoveSign4VietnameseString(keyword).ToLower();

        ViewBag.CurrentFilter = $"Kết quả tìm kiếm cho '{keyword}'";
        //lấy dữ liệu và lọc
        var allProduct = _context.Products.ToList();
        var results = allProduct
                              .Where(p => VietnameseHelper.RemoveSign4VietnameseString(p.ProductName)
                                  .ToLower()
                                  .Contains(keywordUnsigned)
                              )
                              .ToList();
        return View("Index", results);
    }

    public IActionResult Contact()
    {
        var stores = _context.Stores.ToList();
        return View(stores);
    }
    public IActionResult Privacy() { return View(); }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
    public IActionResult About()
    {
        return View();
    }
    public IActionResult Menu()
    {

        var categories = _context.SubCategories.ToList();
        return View(categories);
    }

}

	
