using UnityEngine;
using UnityEngine.Tilemaps;

public class RoomPiece : MonoBehaviour
{
    private Collider2D[] colliders;
    private Tilemap[] tilemaps;
    private Renderer[] renderers;
    private DoorMarker[] doors;

    // 0 = 0°
    // 1 = 90° clockwise
    // 2 = 180°
    // 3 = 270°
    private int rotationSteps = 0;
    [SerializeField] private BoxCollider2D placementBounds;

    public int RotationSteps => rotationSteps;
    public BoxCollider2D PlacementBounds => placementBounds;

    private void Awake()
    {
        colliders = GetComponentsInChildren<Collider2D>(true);
        tilemaps = GetComponentsInChildren<Tilemap>(true);
        renderers = GetComponentsInChildren<Renderer>(true);
        doors = GetComponentsInChildren<DoorMarker>(true);
    }

    public void SetPreview(bool preview)
    {
        if (colliders == null || colliders.Length == 0)
            colliders = GetComponentsInChildren<Collider2D>(true);

        if (tilemaps == null || tilemaps.Length == 0)
            tilemaps = GetComponentsInChildren<Tilemap>(true);

        foreach (Collider2D col in colliders)
        {
            if (col == null)
                continue;

            if (col == placementBounds)
            {
                col.enabled = false;
                continue;
            }

            col.enabled = !preview;
        }

        foreach (Tilemap tilemap in tilemaps)
        {
            if (tilemap == null)
                continue;

            Color color = tilemap.color;
            color.a = preview ? 0.45f : 1f;
            tilemap.color = color;
        }
    }

    public Vector3 GetVisualCenter()
    {
        if (placementBounds != null)
            return placementBounds.transform.TransformPoint(placementBounds.offset);

        if (renderers == null || renderers.Length == 0)
            renderers = GetComponentsInChildren<Renderer>(true);

        bool foundRenderer = false;
        Bounds combinedBounds = new Bounds();

        foreach (Renderer rend in renderers)
        {
            if (rend == null || !rend.enabled)
                continue;

            if (!foundRenderer)
            {
                combinedBounds = rend.bounds;
                foundRenderer = true;
            }
            else
            {
                combinedBounds.Encapsulate(rend.bounds);
            }
        }

        return foundRenderer ? combinedBounds.center : transform.position;
    }

    public void Rotate90Clockwise()
    {
        Vector3 center = GetVisualCenter();

        transform.RotateAround(
            center,
            Vector3.forward,
            -90f
        );

        rotationSteps = (rotationSteps + 1) % 4;

        UprightPropVisual[] uprights = GetComponentsInChildren<UprightPropVisual>(true);
        foreach (UprightPropVisual upright in uprights)
        {
            if (upright != null)
                upright.AlignUpright();
        }
    }

    public DoorMarker GetDoorFacing(DoorDirection worldDirection)
    {
        if (doors == null || doors.Length == 0)
            doors = GetComponentsInChildren<DoorMarker>(true);

        foreach (DoorMarker door in doors)
        {
            if (door == null || !door.HasDoor)
                continue;

            DoorDirection rotatedDirection = RotateDirection(door.Direction, rotationSteps);
            if (rotatedDirection == worldDirection)
                return door;
        }

        return null;
    }

    public DoorDirection RotateDirection(DoorDirection direction, int steps)
    {
        int value = (int)direction;
        value = (value + steps) % 4;
        return (DoorDirection)value;
    }

    public void SetupExplorationDoors(RoomPlacementManager manager, DoorDirection connectedDirection)
    {
        if (doors == null || doors.Length == 0)
            doors = GetComponentsInChildren<DoorMarker>(true);

        foreach (DoorMarker door in doors)
        {
            if (door == null || !door.HasDoor)
                continue;

            DoorDirection worldDirection = RotateDirection(door.Direction, rotationSteps);

            BoxCollider2D trigger = door.GetComponent<BoxCollider2D>();
            if (trigger == null)
            {
                trigger = door.gameObject.AddComponent<BoxCollider2D>();
                trigger.size = new Vector2(0.8f, 0.8f);
            }

            trigger.isTrigger = true;

            ExplorationDoor explorationDoor = door.GetComponent<ExplorationDoor>();
            if (explorationDoor == null)
            {
                explorationDoor = door.gameObject.AddComponent<ExplorationDoor>();
            }

            bool isConnectingDoor = worldDirection == connectedDirection;
            explorationDoor.Configure(worldDirection, manager, isConnectingDoor);
        }
    }

    public bool IsOverlappingPlacedRoom()
    {
        if (placementBounds == null)
            return false;

        Vector2 center = placementBounds.transform.TransformPoint(placementBounds.offset);
        Vector3 scale = placementBounds.transform.lossyScale;
        Vector2 size = new Vector2(
            placementBounds.size.x * Mathf.Abs(scale.x),
            placementBounds.size.y * Mathf.Abs(scale.y)
        );

        float angle = placementBounds.transform.eulerAngles.z;
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, angle);

        foreach (Collider2D hit in hits)
        {
            RoomZone room = hit.GetComponent<RoomZone>();
            if (room == null)
                continue;

            // Nếu RoomZone này thuộc chính preview room, không tính là overlap.
            if (room.transform.IsChildOf(transform))
                continue;

            return true;
        }

        return false;
    }

    public RoomZone GetRoomZone()
    {
        return GetComponentInChildren<RoomZone>();
    }

    public ExplorationDoor[] GetExplorationDoors()
    {
        return GetComponentsInChildren<ExplorationDoor>(true);
    }
}
