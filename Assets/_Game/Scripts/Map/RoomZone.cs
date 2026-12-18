using UnityEngine;

// Phân loại chức năng chính của từng căn phòng trong dinh thự.
public enum RoomType
{
    Foyer, // Sảnh Chính an toàn, nơi bắt đầu cuộc khám phá
    Normal, // Phòng hành lang hoặc phòng sinh hoạt thông thường
    Item, // Phòng có rương chứa vật phẩm trang bị
    Event // Phòng chứa sự kiện ám ảnh cần tương tác và tung xúc xắc
}

[RequireComponent(typeof(BoxCollider2D))] // Bắt buộc GameObject gắn RoomZone phải có sẵn BoxCollider2D làm vùng nhận diện.
public class RoomZone : MonoBehaviour // Lớp đại diện vùng vật lý và định danh logic của mỗi căn phòng.
{
    public string roomName; // Tên hiển thị và khóa nhận diện của căn phòng (ví dụ: Thư Viện).
    public RoomType roomType = RoomType.Normal; // Phân loại phòng (Sảnh, Phòng thường, Phòng đồ hay Phòng sự kiện).

    [Tooltip("If true, moving between this room and other safe foyer rooms will not deduct speed.")] // Chú thích Inspector: bật nếu đi giữa các vùng Sảnh không bị trừ Speed.
    [SerializeField] private bool isSafeFoyerZone = false; // Cờ đánh dấu khu vực sảnh an toàn miễn phí bước di chuyển.

    private BoxCollider2D zoneCollider; // Tham chiếu lưu đệm collider vùng bao của phòng.
    private RoomPiece parentRoomPiece; // Tham chiếu tới thành phần RoomPiece quản lý khối hình ảnh và cửa phòng.

    public bool IsSafeFoyerZone // Thuộc tính kiểm tra phòng này có thuộc khu vực Sảnh an toàn không.
    {
        get // Khối getter tổng hợp điều kiện cờ, loại phòng hoặc tên phòng Sảnh.
        {
            if (isSafeFoyerZone) // Ưu tiên cờ đánh dấu trực tiếp trên Inspector
                return true; // Trả về true nếu đã bật thủ công là vùng Sảnh an toàn

            if (roomType == RoomType.Foyer) // Nếu loại phòng được cấu hình là Sảnh (Foyer)
                return true; // Coi đây là vùng an toàn miễn phí bước đi

            if (!string.IsNullOrEmpty(roomName)) // Dự phòng kiểm tra theo tên phòng nếu cờ chưa được gán
            {
                string lower = roomName.ToLowerInvariant(); // Chuyển tên về chữ thường để so khớp không phân biệt hoa/thường
                if (lower.Contains("foyer") || lower.Contains("entrance") || lower.Contains("grand hall")) // Kiểm tra các từ khóa tên Sảnh Chính tiếng Anh
                    return true; // Xác nhận là khu vực Sảnh an toàn
            }

            return false; // Không thỏa điều kiện Sảnh nào thì trả về false
        }
        set => isSafeFoyerZone = value; // Cho phép code bên ngoài gán trực tiếp cờ vùng Sảnh an toàn
    }

    // Thuộc tính trả về RoomPiece cha quản lý khung phòng và các cửa liên kết.
    public RoomPiece ParentPiece => parentRoomPiece;
    // Thuộc tính lấy BoxCollider2D vùng bao của phòng, tự tìm và lưu đệm nếu chưa gán.
    public BoxCollider2D ZoneCollider
    {
        get
        {
            if (zoneCollider == null) // Chỉ gọi GetComponent khi tham chiếu đệm đang trống
                zoneCollider = GetComponent<BoxCollider2D>(); // Lưu đệm collider để các lần kiểm tra sau nhanh hơn
            return zoneCollider; // Trả về collider vùng bao phòng
        }
    }

    // Khởi tạo tham chiếu collider, RoomPiece cha và tự chuẩn hóa cờ/loại phòng Sảnh Chính.
    private void Awake()
    {
        zoneCollider = GetComponent<BoxCollider2D>(); // Lưu đệm BoxCollider2D gắn cùng GameObject này
        parentRoomPiece = GetComponentInParent<RoomPiece>(); // Tìm thành phần RoomPiece ở nút cha

        // Tự động đánh dấu vùng Sảnh an toàn dựa theo tên phòng hoặc Sảnh khởi đầu
        if (IsSafeFoyerZone) // Nếu phòng được nhận diện là khu vực Sảnh
        {
            isSafeFoyerZone = true; // Bật cứng cờ nội bộ để tránh phải quét lại chuỗi tên
            if (roomType == RoomType.Normal) // Nếu trước đó loại phòng vẫn để mặc định là Normal
                roomType = RoomType.Foyer; // Chuyển loại phòng sang Foyer cho đồng nhất dữ liệu
        }
    }

    // Kiểm tra một tọa độ thế giới 2D có nằm bên trong vùng chữ nhật collider của phòng này hay không.
    public bool ContainsPoint(Vector2 point)
    {
        BoxCollider2D col = ZoneCollider; // Lấy collider vùng phòng (tự động cache nếu cần)
        if (col == null || !col.enabled) // Nếu thiếu collider hoặc collider đang bị tắt
            return false; // Không thể coi điểm là thuộc phòng

        Vector2 localPoint = col.transform.InverseTransformPoint(point) - (Vector3)col.offset; // Đổi điểm từ tọa độ thế giới về tọa độ cục bộ đã trừ độ lệch offset (chính xác cả khi phòng xoay)
        Vector2 halfSize = col.size * 0.5f; // Tính nửa chiều rộng và nửa chiều cao của vùng hộp
        return Mathf.Abs(localPoint.x) <= halfSize.x && Mathf.Abs(localPoint.y) <= halfSize.y; // Điểm nằm trong phòng khi cả hai trục cục bộ không vượt quá nửa kích thước
    }

    // Trả về tâm của vùng phòng theo tọa độ thế giới 2D.
    public Vector2 GetCenterPosition()
    {
        BoxCollider2D col = ZoneCollider; // Lấy collider vùng phòng để tính tâm chính xác theo offset
        return col != null ? (Vector2)col.transform.TransformPoint(col.offset) : (Vector2)transform.position; // Đổi tâm offset sang tọa độ thế giới, hoặc dùng tạm transform.position nếu thiếu collider
    }
}