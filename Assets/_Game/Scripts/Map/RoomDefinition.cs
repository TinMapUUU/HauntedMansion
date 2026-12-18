using UnityEngine;

// Phân loại kịch bản Boss gắn liền với phòng hoặc lượt chơi hiện tại
public enum ScenarioType
{
    // Không thuộc riêng kịch bản Boss nào (phòng trung lập)
    None,
    // Liên quan đến kịch bản Ác Linh (Ghost)
    Ghost,
    // Liên quan đến kịch bản Kẻ Sát Nhân (Maniac)
    Maniac
}

[System.Serializable] // Cho phép Unity tuần tự hóa lớp này để hiển thị và chỉnh sửa trong Inspector
public class RoomDefinition // Lớp dữ liệu mô tả cấu hình một loại phòng trong bộ bài phòng (Room Deck)
{
    public string roomName; // Tên hiển thị của căn phòng (ví dụ Armory, Wine Cellar, Mirror Room)
    public RoomPiece prefab; // Prefab phòng tương ứng sẽ được sinh ra khi rút trúng lá phòng này
    public RoomType roomType = RoomType.Normal; // Phân loại phòng (Foyer, Normal, Item hoặc Event) để áp dụng luật riêng
    public ScenarioType scenarioAffinity = ScenarioType.None; // Kịch bản Boss gắn với phòng (None, Ghost hoặc Maniac) để điều chỉnh trọng số

    [Header("Special Room Flags")] // Tiêu đề trong Inspector gom các cờ đánh dấu phòng chức năng đặc biệt
    public bool isGunRoom = false; // Đánh dấu đây là phòng Vũ Khí (Armory), nơi đảm bảo có thể tìm súng
    public bool isWineCellar = false; // Đánh dấu đây là Hầm Rượu (Wine Cellar), nơi đặt bẫy đèn chùm hạ Maniac
    public bool isLibrary = false; // Đánh dấu đây là Thư Viện (Library), nơi tìm manh mối nghi lễ trừ tà Ghost

    [TextArea(2, 4)] // Hiển thị ô nhập văn bản nhiều dòng (2 đến 4 dòng) gọn gàng trong Inspector
    public string description = ""; // Đoạn mô tả cốt truyện hoặc gợi ý của căn phòng dùng cho UI
}