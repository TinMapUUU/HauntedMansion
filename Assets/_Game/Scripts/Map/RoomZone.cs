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
    public BoxCollider2D ZoneCollider => zoneCollider;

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
        if (zoneCollider == null)
            zoneCollider = GetComponent<BoxCollider2D>();

        return zoneCollider != null && zoneCollider.bounds.Contains(point);
    }

    public Vector2 GetCenterPosition()
    {
        if (zoneCollider == null)
            zoneCollider = GetComponent<BoxCollider2D>();

        return zoneCollider != null ? (Vector2)zoneCollider.bounds.center : (Vector2)transform.position;
    }
}