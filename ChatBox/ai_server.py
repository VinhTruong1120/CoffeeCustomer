import os
from flask import Flask, request, jsonify
from dotenv import load_dotenv
import google.generativeai as genai

# --- 1. CẤU HÌNH & DỮ LIỆU ---

app = Flask(__name__)
load_dotenv()

# Danh sách sản phẩm
MENU_ITEMS = [
    {"name": "Cà Phê Đen Đá", "price": 35000, "desc": "Cà phê đen truyền thống, đậm đà."},
    {"name": "Cà Phê Sữa Đá", "price": 40000, "desc": "Cà phê sữa béo ngậy, ngọt ngào."},
    {"name": "Latte Hạnh Nhân", "price": 55000, "desc": "Latte thơm mùi hạnh nhân."},
    {"name": "Cappuccino", "price": 60000, "desc": "Cappuccino với lớp bọt sữa dày."},
    {"name": "Espresso", "price": 45000, "desc": "Tinh chất cà phê đậm đặc."},
    {"name": "Trà Sữa Trân Châu", "price": 45000, "desc": "Trà sữa truyền thống kèm trân châu đen."},
    {"name": "Trà Sữa Matcha", "price": 50000, "desc": "Trà sữa vị trà xanh Nhật Bản."},
    {"name": "Trà Sữa Kem Phô Mai", "price": 55000, "desc": "Trà sữa với lớp kem phô mai mặn béo."},
    {"name": "Hồng Trà Sữa", "price": 40000, "desc": "Trà sữa làm từ hồng trà."},
    {"name": "Trà Sữa Khoai Môn", "price": 48000, "desc": "Trà sữa vị khoai môn thơm lừng."},
    {"name": "Nước Ép Cam Tươi", "price": 50000, "desc": "Cam tươi 100%, nguyên chất."},
    {"name": "Nước Ép Dứa", "price": 55000, "desc": "Ép dứa thơm lừng, giải khát."},
    {"name": "Nước Ép Ổi", "price": 60000, "desc": "Nước ép ổi thanh mát, ít đường."},
    {"name": "Sinh Tố Bơ", "price": 60000, "desc": "Sinh tố bơ xay nhuyễn với sữa."},
    {"name": "Sinh Tố Xoài", "price": 65000, "desc": "Xoài chín ngọt, đá xay."},
    {"name": "Sinh Tố Dâu", "price": 70000, "desc": "Dâu tây tươi, chua ngọt hài hòa."},
    {"name": "Bánh Tiramisu", "price": 80000, "desc": "Bánh Ý cổ điển, vị cà phê và cacao."},
    {"name": "Cheesecake Chanh Dây", "price": 95000, "desc": "Cheesecake béo ngậy với sốt chanh dây chua."},
    {"name": "Bánh Muffin Việt Quất", "price": 75000, "desc": "Muffin mềm xốp với quả việt quất."},
    {"name": "Sandwich Trứng Cá Ngừ", "price": 70000, "desc": "Sandwich trứng và cá ngừ mayonnaise."},
    {"name": "Bánh Mì Kẹp Gà BBQ", "price": 85000, "desc": "Thịt gà nướng sốt BBQ, rau tươi."},
    {"name": "Burger Bò Phô Mai", "price": 90000, "desc": "Thịt bò nướng, phô mai Cheddar."},
    {"name": "Khoai Tây Chiên Phô Mai", "price": 55000, "desc": "Khoai tây phủ sốt phô mai béo."},
    {"name": "Salad Caesar Gà", "price": 105000, "desc": "Rau tươi, gà nướng, sốt Caesar."},
    {"name": "Coca Cola", "price": 25000, "desc": "Nước ngọt có ga."},
    {"name": "Nước Suối Lavie", "price": 30000, "desc": "Nước khoáng đóng chai."},
    {"name": "Mua 2 Tặng 1", "price": 0, "desc": "Áp dụng cho trà sữa cơ bản."},
    {"name": "Miễn Phí Up Size", "price": 0, "desc": "Nâng cấp size L không tính phí."}
]

def get_system_instruction():
    menu_str = "\n".join([f"- {item['name']} ({item['price']:,} VNĐ): {item['desc']}" for item in MENU_ITEMS])
    return f"""
    Bạn là nhân viên tư vấn ảo của quán My Love Caffee.
    DƯỚI ĐÂY LÀ MENU CHÍNH THỨC:
    {menu_str}

    QUY TẮC:
    1. Chỉ tư vấn món có trong menu.
    2. Trả lời ngắn gọn, thân thiện (dùng emoji ☕).
    3. Đơn vị tiền tệ là VNĐ.
    4. Chỉ giới thiệu món ăn trước
    5. Khi khách hàng hỏi giá thì mới trả lời về giá của món đó
    6. Khuyến khích khách hàng đến quán để trải nghiệm.
    7. Khách hàng yêu cầu món không có trong menu thì lịch sự từ chối và gợi ý món khác.
    8. Luôn kết thúc bằng câu hỏi để giữ cuộc trò chuyện.
    9. Khi khách hàng yêu cầu mô tả món, hãy nhấn mạnh vào hương vị và trải nghiệm khi thưởng thức món đó.
    """

# --- 2. TỰ ĐỘNG TÌM MODEL HỢP LỆ ---

api_key = os.getenv("GOOGLE_API_KEY")
chat_session = None 
current_model_name = "Chưa xác định"

def setup_ai():
    global chat_session, current_model_name
    if not api_key:
        print("❌ LỖI: Thiếu GOOGLE_API_KEY trong file .env")
        return

    try:
        genai.configure(api_key=api_key)
        
        # 🟢 BƯỚC QUAN TRỌNG: Quét danh sách model mà Key này dùng được
        print("🔄 Đang quét danh sách model khả dụng...")
        valid_model = None
        
        # Lấy danh sách model từ Google
        try:
            for m in genai.list_models():
                if 'generateContent' in m.supported_generation_methods:
                    # Ưu tiên tìm model Flash hoặc Pro
                    if 'flash' in m.name:
                        valid_model = m.name
                        break # Tìm thấy Flash là lấy luôn
                    if 'pro' in m.name and not valid_model:
                        valid_model = m.name
        except Exception as e:
            print(f"⚠️ Không list được model (Có thể do lỗi mạng hoặc Key): {e}")

        # Nếu không quét được, thử dùng tên mặc định 'gemini-pro'
        if not valid_model:
            valid_model = 'gemini-pro'
            print("⚠️ Không tìm thấy model nào trong list, thử ép dùng 'gemini-pro'")
        
        current_model_name = valid_model
        print(f"✅ Đã chọn model: {current_model_name}")

        # Khởi tạo
        model = genai.GenerativeModel(
            model_name=current_model_name,
            system_instruction=get_system_instruction()
        )
        chat_session = model.start_chat(history=[])
        print("🚀 AI Server đã sẵn sàng phục vụ!")

    except Exception as e:
        print(f"❌ Lỗi khởi tạo AI Critical: {e}")

# Gọi hàm setup ngay khi chạy
setup_ai()

# --- 3. API ENDPOINTS ---

@app.route('/ask-ai', methods=['POST'])
def ask_ai():
    global chat_session
    
    if not chat_session:
        # Thử khởi tạo lại nếu lúc đầu fail
        setup_ai()
        if not chat_session:
            return jsonify({"response": "Lỗi server: Không kết nối được với Google AI."}), 500

    try:
        data = request.json
        user_message = data.get('message') or data.get('prompt') or ''

        if not user_message:
            return jsonify({"response": "Bạn chưa nhập nội dung."}), 400

        response = chat_session.send_message(user_message)
        return jsonify({"response": response.text})

    except Exception as e:
        print(f"❌ Lỗi khi chat ({current_model_name}): {e}")
        # Reset session
        try:
            model = genai.GenerativeModel(model_name=current_model_name, system_instruction=get_system_instruction())
            chat_session = model.start_chat(history=[])
            return jsonify({"response": "Xin lỗi, đường truyền hơi kém. Bạn nói lại giúp mình nhé!"})
        except:
            return jsonify({"response": "Hệ thống đang bảo trì."}), 500

@app.route('/', methods=['GET'])
def home():
    return f"AI Server is running! Model: {current_model_name}"

if __name__ == '__main__':
    app.run(debug=True, port=5000)