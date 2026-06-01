using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using Microsoft.Data.SqlClient; 
using System.Linq;
using System.Threading.Tasks;
using Ban_Caffee.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ban_Caffee.OrderService
{
    public class ProductItem
    {
        public string? Masp { get; set; }
        public int SoLuong { get; set; }

        private readonly MyDbContext _context;
        private readonly ILogger<ProductItem> _logger;

        public ProductItem() { }

        public ProductItem(MyDbContext context, ILogger<ProductItem> logger)
        {
            _context = context;
            _logger = logger;
        }

        protected DataTable? TaoBangThamSoSanPham(List<ProductItem> dsP)
        {
            if (dsP == null || !dsP.Any()) return null;

            DataTable dt = new DataTable();
            dt.Columns.Add("Id", typeof(string)); 
            dt.Columns.Add("Quantity", typeof(int));

            foreach (ProductItem product in dsP)
            {
                dt.Rows.Add(product.Masp, product.SoLuong);
            }
            return dt;
        }

        private string GenerateOrderId()
        {
            // Format: DH + Ngày giờ phút giây
            return "DH" + DateTime.Now.ToString("ddHHmmss");
        }

        public async Task<Models.Order?> taoDon(List<ProductItem> dssp, string makhach)
        {
            var dbConnection = _context.Database.GetDbConnection();
            
            if (dbConnection.State != ConnectionState.Open)
            {
                await dbConnection.OpenAsync();
            }

            using (var command = dbConnection.CreateCommand())
            {
                var returnValueParam = new SqlParameter
                {
                    ParameterName = "@ReturnValue",
                    SqlDbType = SqlDbType.Int,
                    Direction = ParameterDirection.ReturnValue
                };

                try
                {
                    string newOrderId = GenerateOrderId();

                    command.CommandText = "dbo.usp_CreateOrder";
                    command.CommandType = CommandType.StoredProcedure;

                    // Truyền tham số
                    command.Parameters.Add(new SqlParameter("@CustomerId", SqlDbType.Char, 10) { Value = (object)makhach ?? DBNull.Value });
                    
                    command.Parameters.Add(new SqlParameter("@StaffId", SqlDbType.Int) { Value = 19 });

                    // OrderId tự sinh từ C#
                    command.Parameters.Add(new SqlParameter("@OrderId", SqlDbType.Char, 10) { Value = newOrderId });

                    DataTable? danhSachSanPham = TaoBangThamSoSanPham(dssp);
                    if (danhSachSanPham == null) throw new ArgumentException("Giỏ hàng trống.");

                    SqlParameter tvpParam = new SqlParameter
                    {
                        ParameterName = "@ListProduct",
                        SqlDbType = SqlDbType.Structured,
                        TypeName = "dbo.DetailType",
                        Value = danhSachSanPham
                    };
                    command.Parameters.Add(tvpParam);
                    command.Parameters.Add(returnValueParam);

                    await command.ExecuteNonQueryAsync();

                    int result = (int)returnValueParam.Value;

                    if (result == 0)
                    {
                        var donhang = await _context.Orders
                            .Include(ord => ord.OrderDetails)
                            .ThenInclude(detail => detail.Product)
                            .FirstOrDefaultAsync(dh => dh.OrderId == newOrderId);
                        
                        return donhang;
                    }
                    
                    throw new Exception($"Lỗi tạo đơn hàng từ SQL (Return Code: {result})");
                }
                catch (Exception ex)
                {
                    _logger?.LogError($"Lỗi tạo đơn: {ex.Message}");
                    throw;
                }
                finally
                {
                    if (dbConnection.State == ConnectionState.Open)
                    {
                        await dbConnection.CloseAsync();
                    }
                }
            }
        }
    }
}