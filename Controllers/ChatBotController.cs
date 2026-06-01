using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json; // Dùng thư viện này để xử lý JSON

namespace Ban_Caffee.Controllers
{
    public class ChatBotController : Controller
    {
        private readonly HttpClient _httpClient;

        public ChatBotController()
        {
            _httpClient = new HttpClient();
        }

        [HttpPost]
        public async Task<IActionResult> GetRecommendation(string message)
        {
            // URL của Python Server chúng ta vừa tạo
            string pythonApiUrl = "http://127.0.0.1:5000/ask-ai";

            try
            {
                // Đóng gói dữ liệu gửi đi
                var payload = new { message = message };
                var jsonPayload = JsonSerializer.Serialize(payload);
                var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                // Gửi yêu cầu sang Python
                var response = await _httpClient.PostAsync(pythonApiUrl, content);

                if (response.IsSuccessStatusCode)
                {
                    // Đọc phản hồi từ Python
                    var responseString = await response.Content.ReadAsStringAsync();
                    
                    // Parse JSON để lấy nội dung trả lời
                    using (JsonDocument doc = JsonDocument.Parse(responseString))
                    {
                        string aiResponse = doc.RootElement.GetProperty("response").GetString();
                        return Json(new { success = true, message = aiResponse });
                    }
                }
                else
                {
                    return Json(new { success = false, message = "Server AI đang bận." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi kết nối AI: " + ex.Message });
            }
        }
    }
}