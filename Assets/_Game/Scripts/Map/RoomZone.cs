using UnityEngine;

public enum RoomType
{
    Foyer,
    Normal,
    Item,
    Event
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
            if (isSafeFoyerZone)
                return true;

            if (roomType == RoomType.Foyer)
                return true;

            if (!string.IsNullOrEmpty(roomName))
            {
                string lower = roomName.ToLowerInvariant();
                if (lower.Contains("foyer") || lower.Contains("entrance") || lower.Contains("grand hall"))
                    return true;
            }

            return false;
        }
        set => isSafeFoyerZone = value;
    }

    public RoomPiece ParentPiece => parentRoomPiece;
    public BoxCollider2D ZoneCollider
    {
        get
        {
            if (zoneCollider == null)
                zoneCollider = GetComponent<BoxCollider2D>();
            return zoneCollider;
        }
    }

    private void Awake()
    {
        zoneCollider = GetComponent<BoxCollider2D>();
        parentRoomPiece = GetComponentInParent<RoomPiece>();

        // Auto-mark safe foyer zone based on name or starting foyer
        if (IsSafeFoyerZone)
        {
            isSafeFoyerZone = true;
            if (roomType == RoomType.Normal)
                roomType = RoomType.Foyer;
        }
    }

    public bool ContainsPoint(Vector2 point)
    {
        BoxCollider2D col = ZoneCollider;
        if (col == null || !col.enabled)
            return false;

        Vector2 localPoint = col.transform.InverseTransformPoint(point) - (Vector3)col.offset;
        Vector2 halfSize = col.size * 0.5f;
        return Mathf.Abs(localPoint.x) <= halfSize.x && Mathf.Abs(localPoint.y) <= halfSize.y;
    }

    public Vector2 GetCenterPosition()
    {
        BoxCollider2D col = ZoneCollider;
        return col != null ? (Vector2)col.transform.TransformPoint(col.offset) : (Vector2)transform.position;
    }
}