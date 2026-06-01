// 1. Hàm Bật/Tắt khung chat
function toggleChat() {
    var chatBox = document.getElementById("chatContainer");
    if (!chatBox) return; // Kiểm tra nếu chưa tìm thấy khung chat

    if (chatBox.style.display === "none" || chatBox.style.display === "") {
        chatBox.style.display = "flex";
        // Tự động focus vào ô nhập liệu khi mở
        var input = document.getElementById("userChatInput");
        if(input) input.focus();
    } else {
        chatBox.style.display = "none";
    }
}

// 2. Hàm Gửi tin nhắn
function sendMessageToAI() {
    var input = document.getElementById("userChatInput");
    var message = input.value.trim();
    if (!message) return;

    var chatBody = document.getElementById("chatBody");

    // Hiện tin nhắn người dùng
    chatBody.innerHTML += `<div class="message user-message">${message}</div>`;
    input.value = ""; // Xóa ô nhập

    // Hiện loading
    var loadingId = "loading-" + Date.now();
    chatBody.innerHTML += `<div class="message bot-message" id="${loadingId}">Đang suy nghĩ... ☕</div>`;
    chatBody.scrollTop = chatBody.scrollHeight;

    // Gọi AJAX
    $.ajax({
        url: '/ChatBot/GetRecommendation',
        type: 'POST',
        data: { message: message },
        success: function (response) {
            var loadingEl = document.getElementById(loadingId);
            if(loadingEl) loadingEl.remove();
            
            chatBody.innerHTML += `<div class="message bot-message">${response.message}</div>`;
            chatBody.scrollTop = chatBody.scrollHeight;
        },
        error: function () {
            var loadingEl = document.getElementById(loadingId);
            if(loadingEl) loadingEl.remove();
            chatBody.innerHTML += `<div class="message bot-message">Lỗi kết nối server AI!</div>`;
        }
    });
}

// 3. Sự kiện nhấn Enter
document.addEventListener("DOMContentLoaded", function() {
    var input = document.getElementById("userChatInput");
    if (input) {
        input.addEventListener("keypress", function(event) {
            if (event.key === "Enter") {
                event.preventDefault();
                sendMessageToAI();
            }
        });
    }
});