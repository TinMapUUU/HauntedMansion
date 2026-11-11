using UnityEngine;

public enum RoomType
{
    Foyer,
    Normal,
    Item,
    Event
}

[RequireComponent(typeof(BoxCollider2D))]
public class RoomZone : MonoBehaviour
{
    public string roomName;
    public RoomType roomType = RoomType.Normal;

    [Tooltip("If true, moving between this room and other safe foyer rooms will not deduct speed.")]
    [SerializeField] private bool isSafeFoyerZone = false;

    private BoxCollider2D zoneCollider;
    private RoomPiece parentRoomPiece;

    public bool IsSafeFoyerZone
    {
        get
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