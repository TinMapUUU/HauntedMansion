using UnityEngine;

public enum DoorDirection // Enum định nghĩa 4 hướng cửa của một ô phòng trên lưới bản đồ
{
    North, // Hướng Bắc (phía trên trên bản đồ 2D)
    East, // Hướng Đông (bên phải trên bản đồ 2D)
    South, // Hướng Nam (phía dưới trên bản đồ 2D)
    West // Hướng Tây (bên trái trên bản đồ 2D)
}

public class DoorMarker : MonoBehaviour // Component gắn ở mỗi vị trí cửa của prefab phòng để đánh dấu hướng
{
    [SerializeField] private DoorDirection direction; // Hướng cửa gốc của prefab, có thể chỉnh trực tiếp trong Inspector
    [SerializeField] private bool hasDoor = true; // Cờ xác định vị trí này thực sự có cửa thông hay là tường kín

    public DoorDirection Direction // Thuộc tính công khai cho phép đọc và cập nhật hướng cửa khi xoay phòng
    {
        get => direction;
        set => direction = value;
    }

    public bool HasDoor
    {
        get => hasDoor;
        set => hasDoor = value;
    }
}