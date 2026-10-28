using UnityEngine;

public class DeadEndDoorHandler : MonoBehaviour
{
    [Header("Dead End Wall Visuals")]
    [SerializeField] private Sprite brickWallSprite;
    [SerializeField] private Color wallColor = new Color(0.35f, 0.28f, 0.25f, 1f); // Dark brick tint

    private bool isSealed = false;
    private BoxCollider2D solidCollider;
    private SpriteRenderer wallRenderer;

    public bool IsSealed => isSealed;

    private void Awake()
    {
        EnsureComponents();
    }

    private void EnsureComponents()
    {
        solidCollider = GetComponent<BoxCollider2D>();
        wallRenderer = GetComponent<SpriteRenderer>();
    }

    /// <summary>
    /// Converts this door into a solid brick wall ("Mảng tường gạch phẳng lì").
    /// Disables exploration triggers, activates solid collider blocker, and updates visual.
    /// </summary>
    public void ConvertToSolidWall()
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
        if (blockerTransform != null)
        {
            BoxCollider2D blockerCol = blockerTransform.GetComponent<BoxCollider2D>();
            if (blockerCol != null)
            {
                blockerCol.isTrigger = false;
                blockerCol.enabled = true;
            }
        }
        else
        {
            if (solidCollider == null)
            {
                solidCollider = gameObject.AddComponent<BoxCollider2D>();
            }
            solidCollider.isTrigger = false;
            solidCollider.enabled = true;
            solidCollider.size = new Vector2(1.2f, 1.2f);
        }

        // 3. Update Visuals to solid brick wall
        GameObject visualObj = transform.Find("BrickWallVisual")?.gameObject;
        if (visualObj == null)
        {
            visualObj = new GameObject("BrickWallVisual");
            visualObj.transform.SetParent(transform);
            visualObj.transform.localPosition = Vector3.zero;
            visualObj.transform.localRotation = Quaternion.identity;
            visualObj.transform.localScale = Vector3.one;

            SpriteRenderer sr = visualObj.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 5;

            if (brickWallSprite != null)
            {
                sr.sprite = brickWallSprite;
            }
            else
            {
                // Fallback to square sprite with brick color
                Sprite square = Resources.Load<Sprite>("Square") ?? FindDefaultSquare();
                sr.sprite = square;
                sr.color = wallColor;
                sr.size = new Vector2(1.2f, 0.4f);
            }
        }
        else
        {
            visualObj.SetActive(true);
        }

        gameObject.name = gameObject.name + "_DeadEndSealed";
        Debug.Log($"[DeadEndDoorHandler] Door '{gameObject.name}' successfully converted into solid wall ('Mảng tường gạch phẳng lì').");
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
