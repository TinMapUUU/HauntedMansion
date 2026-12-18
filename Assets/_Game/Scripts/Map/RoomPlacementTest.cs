using UnityEngine;
using UnityEngine.InputSystem;

// Script thử nghiệm đơn giản cho việc sinh phòng xem trước, xoay và xác nhận đặt phòng bằng bàn phím.
public class RoomPlacementTest : MonoBehaviour
{
    [SerializeField] private RoomPiece roomPrefab;
    [SerializeField] private Transform placementAnchor;

    private RoomPiece previewRoom;
    private bool placed = false;

    // Khởi tạo phòng xem trước ngay khi đối tượng bắt đầu chạy.
    private void Start()
    {
        // Sinh bản sao phòng ở chế độ xem trước tại vị trí neo đã gán
        SpawnPreview();
    }

    // Lắng nghe phím tắt mỗi khung hình để xoay hoặc đặt phòng xem trước.
    private void Update()
    {
        // Bỏ qua nếu chưa có phòng xem trước hoặc phòng đã được đặt xong
        if (previewRoom == null || placed)
            return;

        // R = xoay 90 độ
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            // Gọi hàm xoay phòng xem trước 90 độ theo chiều kim đồng hồ
            previewRoom.Rotate90Clockwise();
        }

        // Enter = xác nhận đặt
        if (Keyboard.current.enterKey.wasPressedThisFrame)
        {
            // Chốt vị trí và thoát khỏi chế độ xem trước
            PlaceRoom();
        }
    }

    // Tạo ra một phòng từ prefab tại điểm neo và bật trạng thái xem trước.
    private void SpawnPreview()
    {
        // Khởi tạo đối tượng phòng mới tại vị trí placementAnchor với góc xoay mặc định
        previewRoom = Instantiate(
            roomPrefab,
            placementAnchor.position,
            Quaternion.identity
        );

        // Bật chế độ hiển thị xem trước cho phòng vừa tạo
        previewRoom.SetPreview(true);
    }

    // Xác nhận đặt phòng cố định và đánh dấu hoàn tất quá trình đặt.
    private void PlaceRoom()
    {
        // Tắt chế độ xem trước để chuyển phòng sang trạng thái bình thường
        previewRoom.SetPreview(false);
        // Đánh dấu cờ đã đặt để ngừng nhận phím xoay và phím đặt trong Update
        placed = true;

        // Ghi log xác nhận phòng đã được đặt thành công
        Debug.Log("Room placed!");
    }
}