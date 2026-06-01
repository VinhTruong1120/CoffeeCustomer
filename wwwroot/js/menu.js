document.addEventListener("DOMContentLoaded", function () {
    fetch('/json/danhmuc.json?v=' + new Date().getTime()) 
        .then(response => {
            if (!response.ok) throw new Error("Không tìm thấy file JSON!");
            return response.json();
        })
        .then(data => {
            renderMenu(data);
        })
        .catch(error => console.error('Lỗi tải menu:', error));
});

function renderMenu(menuData) {
    const container = document.getElementById('sidebar-menu');
    if (!container) return;

    let html = '';
    // Lấy danh sách các nhóm (Unique)
    const groups = [...new Set(menuData.map(item => item.loaiDm))];

    groups.forEach(groupName => {
        // Tạo tiêu đề nhóm
        html += `
            <div class="menu-group mb-3">
                <h5 class="text-coffee fw-bold border-bottom pb-2 mb-2" style="color: #6f4e37;">
                    ${groupName}
                </h5>
                <div class="list-group list-group-flush">
        `;

        // Lấy các món trong nhóm
        const itemsInGroup = menuData.filter(x => x.loaiDm === groupName);

        itemsInGroup.forEach(item => {
            // Trim() mã để xóa khoảng trắng thừa nếu có
            const cleanId = item.maDm.trim();

            // Tạo Link: Đảm bảo trỏ đúng Action 'ProductsBySubCategory'
            html += `
                <a href="/Home/ProductsBySubCategory?subCid=${cleanId}" 
                   class="list-group-item list-group-item-action border-0 py-2 ps-3 text-dark">
                   <i class="fas fa-caret-right me-2 text-muted"></i> ${item.tenDm}
                </a>
            `;
        });

        html += `</div></div>`;
    });

    container.innerHTML = html;
}