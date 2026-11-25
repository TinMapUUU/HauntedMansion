using UnityEngine;

public class DeadEndDoorHandler : MonoBehaviour
{
    [Header("Dead End Wall Visuals")]
    [SerializeField] private Sprite brickWallSprite;
    [SerializeField] private Color wallColor = new Color(0.35f, 0.28f, 0.25f, 1f); // Dark brick tint

    private bool isSealed = false;
    public bool IsSealed => isSealed;

    /// <summary>
    /// Converts this door into a solid brick wall ("Mảng tường gạch phẳng lì").
    /// Disables exploration triggers, activates solid collider blocker, and updates visual.
    /// </summary>
    public void ConvertToSolidWall(Sprite defaultWallSprite = null)
    {
        if (isSealed)
            return;

        isSealed = true;

        // 1. Disable exploration door script & trigger
        ExplorationDoor explorationDoor = GetComponent<ExplorationDoor>();
        if (explorationDoor != null)
        {
            explorationDoor.enabled = false;
        }

        Collider2D[] allColliders = GetComponents<Collider2D>();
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

        // 3. Update Visuals to solid brick wall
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

        if (brickWallSprite == null)
            brickWallSprite = defaultWallSprite;

        renderer.sprite = brickWallSprite != null
            ? brickWallSprite
            : Resources.Load<Sprite>("Square") ?? FindDefaultSquare();
        renderer.color = brickWallSprite != null ? Color.white : wallColor;
        renderer.drawMode = SpriteDrawMode.Simple;
        renderer.sortingLayerName = "Walls";
        renderer.sortingOrder = 5;
        renderer.enabled = true;

        // Match URP 2D lighting of the parent room's Tilemap_Walls so sealed dead-end bricks don't glow unlit.
        Material wallMaterial = ResolveParentWallMaterial();
        if (wallMaterial != null && (renderer.sharedMaterial == null || renderer.sharedMaterial.name == "Sprites-Default"))
        {
            renderer.sharedMaterial = wallMaterial;
        }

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

    private Material ResolveParentWallMaterial()
    {
        RoomPiece parentRoom = GetComponentInParent<RoomPiece>();
        if (parentRoom == null)
            return null;

        UnityEngine.Tilemaps.TilemapRenderer[] tilemapRenderers = parentRoom.GetComponentsInChildren<UnityEngine.Tilemaps.TilemapRenderer>(true);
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
