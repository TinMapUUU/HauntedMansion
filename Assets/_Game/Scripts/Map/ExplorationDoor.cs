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

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.TryGetComponent<PlayerRoomTracker>(out PlayerRoomTracker player))
            return;

        if (explored)
            return;

        if (placementManager == null)
        {
            placementManager = FindAnyObjectByType<RoomPlacementManager>();
        }

        if (placementManager == null)
            return;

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
    public void SealAsDeadEnd()
    {
        DeadEndDoorHandler deadEnd = GetComponent<DeadEndDoorHandler>();
        if (deadEnd == null)
        {
            deadEnd = gameObject.AddComponent<DeadEndDoorHandler>();
        }
        if (placementManager == null)
            placementManager = FindAnyObjectByType<RoomPlacementManager>();

        deadEnd.ConvertToSolidWall(placementManager != null ? placementManager.DeadEndWallSprite : null);
    }
}
