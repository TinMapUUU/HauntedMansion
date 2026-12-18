using UnityEngine;
using UnityEngine.Tilemaps;

public class DeadEndDoorHandler : MonoBehaviour
{
    [Header("Dead End Wall Visuals")]
    [SerializeField] private Sprite brickWallSprite;
    [SerializeField] private Color wallColor = new Color(0.35f, 0.28f, 0.25f, 1f); // Dark brick tint

    private bool isSealed = false;
    public bool IsSealed => isSealed;

    /// <summary>
    /// Converts this door into a solid wall matching the parent room's WorldOrientedWallReskin
    /// WallThemeSO (world-oriented, upright, SpriteDrawMode.Tiled, flush on the ±6.5m perimeter wall),
    /// or falls back to the standalone brick wall sprite when no parent theme exists.
    /// </summary>
    public void ConvertToSolidWall(Sprite defaultWallSprite = null) // Biến một cửa cụt không nối được thành bức tường kín chặn lối đi.
    {
        if (isSealed) // Kiểm tra xem cánh cửa này đã bị niêm phong thành tường trước đó chưa.
            return; // Thoát hàm ngay để tránh xử lý biến đổi tường lặp lại lần hai.

        isSealed = true; // Đánh dấu trạng thái cửa đã bị bịt kín hoàn toàn.

        // Bước 1: Vô hiệu hóa script khám phá và vùng trigger của cửa.
        ExplorationDoor explorationDoor = GetComponent<ExplorationDoor>(); // Lấy component ExplorationDoor gắn trên cùng GameObject cửa hiện tại.
        if (explorationDoor != null) // Kiểm tra xem cửa này có gắn script ExplorationDoor hay không.
        {
            explorationDoor.enabled = false; // Tắt script ExplorationDoor để người chơi không kích hoạt mở phòng qua cửa cụt.
        }

        Collider2D[] allColliders = GetComponents<Collider2D>(); // Lấy tất cả Collider2D trên cửa để chuyển từ trigger sang tường cứng.
        foreach (var col in allColliders)
        {
            if (col.isTrigger)
            {
                col.enabled = false;
            }
        }

        // 2. Enable or create solid blocker collider
        Transform blockerTransform = transform.Find("Blocker");
        GameObject blockerObject = blockerTransform != null ? blockerTransform.gameObject : gameObject;
        BoxCollider2D solidCollider = blockerObject.GetComponent<BoxCollider2D>();
        if (solidCollider == null)
        {
            solidCollider = blockerObject.AddComponent<BoxCollider2D>();
            solidCollider.size = new Vector2(1.2f, 1.2f);
        }
        solidCollider.isTrigger = false;
        solidCollider.enabled = true;

        // 3. Update Visuals to solid wall
        Transform visual = transform.Find("BrickWallVisual") ?? solidCollider.transform.Find("BrickWallVisual");
        if (visual == null)
        {
            visual = new GameObject("BrickWallVisual").transform;
        }
        visual.SetParent(solidCollider.transform, false);
        visual.localRotation = Quaternion.identity;
        visual.gameObject.SetActive(true);

        SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();
        if (renderer == null)
            renderer = visual.gameObject.AddComponent<SpriteRenderer>();

        renderer.sortingLayerName = "Walls";
        renderer.sortingOrder = 5;
        renderer.enabled = true;

        // Match URP 2D lighting of the parent room's Tilemap_Walls so sealed dead-end walls don't glow unlit.
        Material wallMaterial = ResolveParentWallMaterial();
        if (wallMaterial != null && (renderer.sharedMaterial == null || renderer.sharedMaterial.name == "Sprites-Default"))
        {
            renderer.sharedMaterial = wallMaterial;
        }

        // Check if parent room has Strategy A WorldOrientedWallReskin + WallThemeSO
        WorldOrientedWallReskin reskin = GetComponentInParent<WorldOrientedWallReskin>();
        if (reskin != null && reskin.WallTheme != null)
        {
            DoorDirection worldDir = ResolveWorldDoorDirection(explorationDoor);
            WallSlot worldSlot = DoorDirectionToWallSlot(worldDir);
            Tile themedTile = reskin.WallTheme.GetTileForSlot(worldSlot) as Tile;
            Sprite themedSprite = themedTile != null ? themedTile.sprite : null;

            if (themedSprite != null)
            {
                bool isHorizontal = worldDir == DoorDirection.North || worldDir == DoorDirection.South;
                Vector2 worldOpeningSize = isHorizontal ? new Vector2(2f, 1f) : new Vector2(1f, 2f);
                Vector2 worldDirVec = DoorDirectionToVector(worldDir);

                renderer.sprite = themedSprite;
                renderer.color = Color.white;
                renderer.drawMode = SpriteDrawMode.Tiled;
                renderer.size = worldOpeningSize;

                // Keep wall sprite upright in world space regardless of parent room rotation
                visual.rotation = Quaternion.identity;
                visual.localScale = Vector3.one;

                // Offset 0.5m inward along -worldDir so the 1m-thick wall sits flush on the ±6.5m perimeter
                // instead of overhanging 0.5m across the ±7.0m room seam.
                Vector3 blockerWorldCenter = solidCollider.transform.TransformPoint(solidCollider.offset);
                Vector3 inwardOffset = new Vector3(-worldDirVec.x * 0.5f, -worldDirVec.y * 0.5f, 0f);
                visual.position = blockerWorldCenter + inwardOffset;

                SpriteRenderer themedDoorRenderer = GetComponent<SpriteRenderer>();
                if (themedDoorRenderer != null)
                    themedDoorRenderer.enabled = false;

                gameObject.name = gameObject.name + "_DeadEndSealed";
                Debug.Log($"[DeadEndDoorHandler] Door '{gameObject.name}' sealed with themed {worldSlot} wall sprite ({reskin.WallTheme.name}).");
                return;
            }
        }

        // Standalone / unthemed fallback (preserves standalone dead-end wall behavior)
        if (brickWallSprite == null)
            brickWallSprite = defaultWallSprite;

        renderer.sprite = brickWallSprite != null
            ? brickWallSprite
            : Resources.Load<Sprite>("Square") ?? FindDefaultSquare();
        renderer.color = brickWallSprite != null ? Color.white : wallColor;
        renderer.drawMode = SpriteDrawMode.Simple;

        // Size the visual to the full door-opening width/height, NOT the thin physics blocker.
        // The blocker stays thin (0.2m) so physics are correct; the visual fills the gap properly (2m wide or tall).
        BoxCollider2D triggerCol = null;
        foreach (var col in allColliders)
        {
            if (col is BoxCollider2D box && box.isTrigger)
            {
                triggerCol = box;
                break;
            }
        }

        Vector2 baseSize = triggerCol != null ? triggerCol.size : solidCollider.size;
        if (triggerCol != null && solidCollider.transform != transform)
        {
            Vector3 blockerScale = solidCollider.transform.localScale;
            if (Mathf.Abs(blockerScale.x) > 0.0001f) baseSize.x /= Mathf.Abs(blockerScale.x);
            if (Mathf.Abs(blockerScale.y) > 0.0001f) baseSize.y /= Mathf.Abs(blockerScale.y);
        }
        Vector2 openingSize = new Vector2(
            Mathf.Max(baseSize.x, solidCollider.size.x, 1f),
            Mathf.Max(baseSize.y, solidCollider.size.y, 1f)
        );

        Vector2 spriteSize = renderer.sprite.bounds.size;
        float safeSpriteX = spriteSize.x > 0.0001f ? spriteSize.x : 1f;
        float safeSpriteY = spriteSize.y > 0.0001f ? spriteSize.y : 1f;
        visual.localScale = new Vector3(openingSize.x / safeSpriteX, openingSize.y / safeSpriteY, 1f);
        visual.localPosition = (Vector3)solidCollider.offset - Vector3.Scale(renderer.sprite.bounds.center, visual.localScale);

        SpriteRenderer doorRenderer = GetComponent<SpriteRenderer>();
        if (doorRenderer != null)
            doorRenderer.enabled = false;

        gameObject.name = gameObject.name + "_DeadEndSealed";
        Debug.Log($"[DeadEndDoorHandler] Door '{gameObject.name}' successfully converted into solid wall ('Mảng tường gạch phẳng lì').");
    }

    private DoorDirection ResolveWorldDoorDirection(ExplorationDoor explorationDoor)
    {
        RoomPiece parentRoom = GetComponentInParent<RoomPiece>();
        DoorMarker marker = GetComponent<DoorMarker>();
        if (parentRoom != null && marker != null)
        {
            int steps = parentRoom.SyncRotationStepsFromTransform();
            return parentRoom.RotateDirection(marker.Direction, steps);
        }

        if (explorationDoor != null)
        {
            return explorationDoor.Direction;
        }

        if (marker != null)
        {
            return marker.Direction;
        }

        // Geometric fallback relative to parent room center
        if (parentRoom != null)
        {
            Vector2 delta = (Vector2)(transform.position - parentRoom.GetVisualCenter());
            if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
                return delta.x >= 0f ? DoorDirection.East : DoorDirection.West;
            return delta.y >= 0f ? DoorDirection.North : DoorDirection.South;
        }

        return DoorDirection.North;
    }

    private static WallSlot DoorDirectionToWallSlot(DoorDirection dir)
    {
        switch (dir)
        {
            case DoorDirection.North: return WallSlot.North;
            case DoorDirection.East: return WallSlot.East;
            case DoorDirection.South: return WallSlot.South;
            case DoorDirection.West: return WallSlot.West;
            default: return WallSlot.North;
        }
    }

    private static Vector2 DoorDirectionToVector(DoorDirection dir)
    {
        switch (dir)
        {
            case DoorDirection.North: return Vector2.up;
            case DoorDirection.East: return Vector2.right;
            case DoorDirection.South: return Vector2.down;
            case DoorDirection.West: return Vector2.left;
            default: return Vector2.up;
        }
    }

    private Material ResolveParentWallMaterial()
    {
        RoomPiece parentRoom = GetComponentInParent<RoomPiece>();
        if (parentRoom == null)
            return null;

        TilemapRenderer[] tilemapRenderers = parentRoom.GetComponentsInChildren<TilemapRenderer>(true);
        foreach (var tr in tilemapRenderers)
        {
            if (tr != null && tr.name == "Tilemap_Walls" && tr.sharedMaterial != null)
            {
                return tr.sharedMaterial;
            }
        }

        return null;
    }

    private Sprite FindDefaultSquare()
    {
        Texture2D tex = new Texture2D(16, 16);
        Color brickColor = wallColor;
        Color mortarColor = new Color(wallColor.r * 0.65f, wallColor.g * 0.65f, wallColor.b * 0.65f, 1f);

        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                // Procedural brick pattern: horizontal mortar lines every 4 pixels, vertical mortar staggered
                bool isHorizontalMortar = (y % 4 == 0);
                bool isVerticalMortar = ((y / 4) % 2 == 0) ? (x % 8 == 0) : ((x + 4) % 8 == 0);
                bool isMortar = isHorizontalMortar || isVerticalMortar;

                tex.SetPixel(x, y, isMortar ? mortarColor : brickColor);
            }
        }
        tex.filterMode = FilterMode.Point;
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
    }
}
