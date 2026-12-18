using UnityEngine;

// Đại diện cho một cánh cửa chưa khám phá trên phòng, có thể chặn người chơi hoặc mở/nối sang phòng mới.
public class ExplorationDoor : MonoBehaviour
{
    // Hướng đặt cánh cửa (Bắc, Nam, Đông, Tây).
    [SerializeField] private DoorDirection direction;
    // Tham chiếu tới bộ quản lý đặt và nối phòng trong màn chơi.
    [SerializeField] private RoomPlacementManager placementManager;

    // Trạng thái đánh dấu cửa đã được khám phá hay chưa.
    private bool explored = false;
    // Collider đặc dùng để chặn người chơi đi xuyên qua khi cửa chưa mở.
    private BoxCollider2D blocker;
    // Phòng cha đang chứa cánh cửa này.
    private RoomPiece parentRoomPiece;

    // Các thuộc tính chỉ đọc để hệ thống khác tra cứu thông tin cửa.
    public DoorDirection Direction => direction;
    public bool IsExplored => explored;
    public RoomPiece ParentPiece => parentRoomPiece;

    // Khởi tạo tham chiếu phòng cha và tạo collider chặn cửa ngay khi đối tượng được nạp.
    private void Awake()
    {
        // Tìm thành phần RoomPiece ở đối tượng cha.
        parentRoomPiece = GetComponentInParent<RoomPiece>();
        // Thiết lập vật chắn (Blocker) theo hướng và kích thước cửa.
        SetupBlocker();
    }

    // Cấu hình lại hướng cửa, bộ quản lý đặt phòng và trạng thái đã khám phá từ bên ngoài.
    public void Configure(
        DoorDirection newDirection,
        RoomPlacementManager manager,
        bool alreadyExplored = false
    )
    {
        // Gán hướng cửa mới, tham chiếu manager và cờ trạng thái khám phá.
        direction = newDirection;
        placementManager = manager;
        explored = alreadyExplored;
        // Cập nhật lại tham chiếu phòng cha phòng khi cửa vừa được đổi parent.
        parentRoomPiece = GetComponentInParent<RoomPiece>();

        // Dựng hoặc cập nhật kích thước collider chặn cửa cho khớp hướng mới.
        SetupBlocker();

        // Chỉ bật vật chắn khi cửa chưa được khám phá.
        if (blocker != null)
            blocker.enabled = !explored;
    }

    // Tạo (nếu chưa có) và canh chỉnh kích thước/vị trí collider vật lý chặn cửa.
    private void SetupBlocker()
    {
        // Tìm đối tượng con tên "Blocker" đang nằm dưới cánh cửa.
        Transform blockerTransform = transform.Find("Blocker");

        // Nếu chưa tồn tại đối tượng Blocker thì tạo mới và gắn làm con của cửa.
        if (blockerTransform == null)
        {
            GameObject blockerObject = new GameObject("Blocker");
            blockerObject.transform.SetParent(transform);
            // Đưa vị trí, góc xoay và tỷ lệ cục bộ về mặc định.
            blockerObject.transform.localPosition = Vector3.zero;
            blockerObject.transform.localRotation = Quaternion.identity;
            blockerObject.transform.localScale = Vector3.one;

            // Lưu lại Transform mới tạo để cấu hình tiếp.
            blockerTransform = blockerObject.transform;
        }

        // Lấy hoặc gắn thêm BoxCollider2D cho Blocker để tạo vật cản vật lý.
        blocker = blockerTransform.GetComponent<BoxCollider2D>();
        if (blocker == null)
        {
            blocker = blockerTransform.gameObject.AddComponent<BoxCollider2D>();
        }

        // Đảm bảo Blocker là collider đặc (không phải trigger) để chặn người chơi.
        blocker.isTrigger = false;

        // Ưu tiên lấy hướng từ DoorMarker gắn trên cùng đối tượng; nếu không có thì dùng field direction.
        DoorDirection localDirection = TryGetComponent(out DoorMarker marker) ? marker.Direction : direction;
        // Lấy collider cảm biến trigger của cửa để tính bề rộng ô cửa.
        BoxCollider2D trigger = GetComponent<BoxCollider2D>();
        // Nếu không có trigger hợp lệ thì dùng kích thước mặc định 0.8 x 0.8.
        Vector2 openingSize = trigger != null && trigger.isTrigger ? trigger.size : new Vector2(0.8f, 0.8f);

        // Căn Blocker trùng tâm và không xoay so với cửa.
        blockerTransform.localPosition = Vector3.zero;
        blockerTransform.localRotation = Quaternion.identity;

        // Đặt kích thước thanh chắn mỏng theo đúng chiều ngang/dọc của hướng cửa.
        switch (localDirection)
        {
            case DoorDirection.North:
            case DoorDirection.South:
                // Cửa Bắc/Nam nằm ngang nên giữ chiều rộng X và độ dày Y nhỏ.
                blocker.size = new Vector2(openingSize.x, 0.2f);
                break;

            case DoorDirection.East:
            case DoorDirection.West:
                // Cửa Đông/Tây nằm dọc nên giữ độ dày X nhỏ và chiều cao Y.
                blocker.size = new Vector2(0.2f, openingSize.y);
                break;
        }

        // Bật vật chắn nếu cửa chưa khám phá, ngược lại tắt để người chơi đi qua.
        blocker.enabled = !explored;
    }

    private void OnTriggerEnter2D(Collider2D other) // Hàm tự chạy khi có vật thể chạm vào vùng cảm biến mở cửa.
    {
        if (!other.TryGetComponent<PlayerRoomTracker>(out PlayerRoomTracker player)) // Kiểm tra vật thể vừa chạm vào cửa có phải là người chơi không.
            return; // Bỏ qua nếu vật thể va chạm không phải người chơi.

        if (explored) // Kiểm tra cánh cửa này đã từng được mở và khám phá trước đó chưa.
            return; // Thoát sớm vì cửa đã mở rồi, không sinh thêm phòng mới nữa.

        if (placementManager == null) // Kiểm tra biến quản lý đặt phòng đã được tham chiếu sẵn chưa.
        {
            placementManager = FindAnyObjectByType<RoomPlacementManager>(); // Tìm RoomPlacementManager trong Scene nếu chưa được gán sẵn từ trước.
        }

        if (placementManager == null) // Kiểm tra lại xem có tìm thấy RoomPlacementManager trong Scene hay không.
            return; // Thoát hàm an toàn nếu không có trình quản lý đặt phòng.

        // Nếu phía bên kia đã có phòng thật, chỉ nối hai phòng với nhau.
        if (placementManager.TryConnectToExistingRoom(this, player))
            return;

        // Chưa có phòng -> mới bắt đầu khám phá
        placementManager.BeginPlacement(this);
    }

    // Tự chạy khi có vật thể rời khỏi vùng cảm biến của cửa; hủy chế độ đặt phòng nếu người chơi rút lui.
    private void OnTriggerExit2D(Collider2D other)
    {
        // Bỏ qua nếu vật thể rời đi không phải người chơi.
        if (!other.TryGetComponent<PlayerRoomTracker>(out _))
            return;

        // Không làm gì nếu cửa đã mở/đã khám phá rồi.
        if (explored)
            return;

        // Yêu cầu RoomPlacementManager hủy phiên xem trước đặt phòng đang mở.
        if (placementManager != null)
        {
            placementManager.CancelPlacement();
        }
    }

    // Đánh dấu cửa đã được mở/nối thành công và vô hiệu hóa vật cản để người chơi đi qua.
    public void MarkExplored()
    {
        // Cập nhật cờ trạng thái sang đã khám phá.
        explored = true;

        // Tắt collider chắn cửa nếu đang tồn tại.
        if (blocker != null)
            blocker.enabled = false;
    }

    // Bịt kín cánh cửa này thành bức tường đặc thông qua DeadEndDoorHandler.
    public void SealAsDeadEnd() // Hàm biến một cánh cửa không thể nối tiếp thành bức tường cụt
    {
        DeadEndDoorHandler deadEnd = GetComponent<DeadEndDoorHandler>(); // Tìm component DeadEndDoorHandler sẵn có trên chính cánh cửa khám phá này
        if (deadEnd == null) // Kiểm tra cánh cửa này đã được gắn sẵn DeadEndDoorHandler hay chưa
        {
            deadEnd = gameObject.AddComponent<DeadEndDoorHandler>(); // Nếu chưa có, gắn thêm DeadEndDoorHandler để xử lý phong tỏa cửa
        }
        if (placementManager == null) // Kiểm tra biến tham chiếu tới RoomPlacementManager có bị trống hay không
            placementManager = FindAnyObjectByType<RoomPlacementManager>(); // Tìm kiếm RoomPlacementManager trong scene để lấy sprite tường gạch bịt cửa

        deadEnd.ConvertToSolidWall(placementManager != null ? placementManager.DeadEndWallSprite : null); // Đổi cánh cửa thành tường chắn đặc bằng sprite tường cụt từ RoomPlacementManager
    }
}
