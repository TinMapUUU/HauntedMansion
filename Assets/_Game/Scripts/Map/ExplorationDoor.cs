using UnityEngine;

public class ExplorationDoor : MonoBehaviour
{
    [SerializeField] private DoorDirection direction;
    [SerializeField] private RoomPlacementManager placementManager;

    private bool explored = false;
    private BoxCollider2D blocker;
    private RoomPiece parentRoomPiece;

    public DoorDirection Direction => direction;
    public bool IsExplored => explored;
    public RoomPiece ParentPiece => parentRoomPiece;

    private void Awake()
    {
        parentRoomPiece = GetComponentInParent<RoomPiece>();
        SetupBlocker();
    }

    public void Configure(
        DoorDirection newDirection,
        RoomPlacementManager manager,
        bool alreadyExplored = false
    )
    {
        direction = newDirection;
        placementManager = manager;
        explored = alreadyExplored;
        parentRoomPiece = GetComponentInParent<RoomPiece>();

        SetupBlocker();

        if (blocker != null)
            blocker.enabled = !explored;
    }

    private void SetupBlocker()
    {
        Transform blockerTransform = transform.Find("Blocker");

        if (blockerTransform == null)
        {
            GameObject blockerObject = new GameObject("Blocker");
            blockerObject.transform.SetParent(transform);
            blockerObject.transform.localPosition = Vector3.zero;
            blockerObject.transform.localRotation = Quaternion.identity;
            blockerObject.transform.localScale = Vector3.one;

            blockerTransform = blockerObject.transform;
        }

        blocker = blockerTransform.GetComponent<BoxCollider2D>();
        if (blocker == null)
        {
            blocker = blockerTransform.gameObject.AddComponent<BoxCollider2D>();
        }

        blocker.isTrigger = false;

        DoorDirection localDirection = TryGetComponent(out DoorMarker marker) ? marker.Direction : direction;
        BoxCollider2D trigger = GetComponent<BoxCollider2D>();
        Vector2 openingSize = trigger != null && trigger.isTrigger ? trigger.size : new Vector2(0.8f, 0.8f);

        blockerTransform.localPosition = Vector3.zero;
        blockerTransform.localRotation = Quaternion.identity;

        switch (localDirection)
        {
            case DoorDirection.North:
            case DoorDirection.South:
                blocker.size = new Vector2(openingSize.x, 0.2f);
                break;

            case DoorDirection.East:
            case DoorDirection.West:
                blocker.size = new Vector2(0.2f, openingSize.y);
                break;
        }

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

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.TryGetComponent<PlayerRoomTracker>(out _))
            return;

        if (explored)
            return;

        if (placementManager != null)
        {
            placementManager.CancelPlacement();
        }
    }

    public void MarkExplored()
    {
        explored = true;

        if (blocker != null)
            blocker.enabled = false;
    }

    /// <summary>
    /// Seals this door into a solid wall via DeadEndDoorHandler.
    /// </summary>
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
