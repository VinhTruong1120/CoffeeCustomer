    document.addEventListener("DOMContentLoaded", function() {
        // Tọa độ HUIT (Lấy làm trụ sở chính trên map)
        var mapLat = 10.801842;
    var mapLng = 106.618667;

    var map = L.map('map').setView([mapLat, mapLng], 16);

    L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
        attribution: '&copy; OpenStreetMap contributors'
        }).addTo(map);

    var coffeeIcon = L.icon({
        iconUrl: 'https://cdn-icons-png.flaticon.com/512/684/684908.png',
    iconSize: [38, 38],
    iconAnchor: [19, 38],
    popupAnchor: [0, -38]
        });

    // Marker cho HUIT
    L.marker([mapLat, mapLng], {icon: coffeeIcon})
    .addTo(map)
    .bindPopup("<b>Trụ sở chính (HUIT)</b><br>140 Lê Trọng Tấn")
        .openPopup();
    });
