using UnityEngine;

[CreateAssetMenu(fileName = "RoomData_", menuName = "Haunted Mansion/Room Data")] // Thêm mục tạo nhanh asset dữ liệu phòng mới trong menu chuột phải Unity
public class RoomDataSO : ScriptableObject // ScriptableObject chứa cấu hình dữ liệu tĩnh cho từng loại phòng trong dinh thự
{
    [Header("Room Identity")] // Tạo tiêu đề nhóm thông tin nhận diện cơ bản của phòng trong Inspector
    public string roomName; // Tên chính thức của phòng hiển thị trên HUD và thông báo khám phá
    public RoomType roomType = RoomType.Normal; // Phân loại chức năng phòng như Sảnh, Thường, Vật phẩm hay Sự kiện
    public ScenarioType scenarioAffinity = ScenarioType.None; // Thiên hướng kịch bản (Ghost hoặc Maniac) mà phòng sự kiện sẽ đẩy mạnh
    public GameObject roomPrefab; // Tham chiếu tới prefab 2D thực tế được sinh ra khi đặt phòng này

    [TextArea(2, 4)] // Mở rộng khung nhập văn bản mô tả phòng thành nhiều dòng dễ đọc
    public string description = ""; // Đoạn văn mô tả không khí và manh mối đặc trưng của căn phòng

    [Header("Special Room Flags")] // Tạo tiêu đề nhóm cờ đánh dấu các căn phòng có cơ chế đặc biệt
    public bool isSafeRoom = false; // Đánh dấu đây có phải phòng an toàn ngăn quái vật bước vào hay không
    public bool isGunRoom = false; // Đánh dấu phòng kho vũ khí (Armory) có tỷ lệ rơi hoặc cấp súng
    public bool isWineCellar = false; // Đánh dấu phòng Hầm Rượu nơi đặt bẫy đèn chùm hạ gục Maniac
    public bool isLibrary = false; // Đánh dấu phòng Thư Viện nơi người chơi giải mã manh mối cổ thư
    public bool isMirrorRoom = false; // Đánh dấu Phòng Gương nơi thực hiện nghi lễ phong ấn Ác Linh

    [Header("Item Spawn Settings")] // Tạo nhóm thiết lập xác suất xuất hiện vật phẩm trong phòng
    [Range(0f, 1f)] // Giới hạn thanh trượt xác suất từ 0 (không rơi) tới 1 (chắc chắn rơi)
    public float itemSpawnProbability = 0f; // Tỷ lệ sinh ra rương vật phẩm khi căn phòng này được đặt vào bản đồ

    // Thuộc tính lấy nhanh component RoomPiece gắn trên prefab của phòng (hoặc null nếu chưa gán prefab).
    public RoomPiece RoomPiecePrefab => roomPrefab != null ? roomPrefab.GetComponent<RoomPiece>() : null;
}
