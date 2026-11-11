using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    public enum FacingDirection
    {
        Down,
        Up,
        Left,
        Right
    }

    [SerializeField] private float moveSpeed = 4.5f;

    [Header("Directional Visuals")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite frontSprite;
    [SerializeField] private Sprite sideSprite;
    [SerializeField] private Sprite backSprite;

    private Rigidbody2D rb;
    private PlayerRoomTracker roomTracker;
    private Vector2 moveInput;
    private bool isMovementLocked = false;
    private bool spritesExplicitlyConfigured = false;
    private FacingDirection currentFacing = FacingDirection.Down;

    public bool IsMovementLocked => isMovementLocked;
    public FacingDirection CurrentFacing => currentFacing;
    public Sprite FrontSprite => frontSprite;
    public Sprite SideSprite => sideSprite;
    public Sprite BackSprite => backSprite;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        roomTracker = GetComponent<PlayerRoomTracker>();
        EnsureSpriteReferences();
    }

    public void SetDirectionalSprites(Sprite front, Sprite side, Sprite back)
    {
        spritesExplicitlyConfigured = true;
        frontSprite = front;
        sideSprite = side;
        backSprite = back;

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer != null && spriteRenderer.sprite == null && frontSprite != null)
        {
            spriteRenderer.sprite = frontSprite;
            spriteRenderer.flipX = false;
        }
    }

    public void SetMovementLocked(bool locked)
    {
        isMovementLocked = locked;
        if (locked)
        {
            moveInput = Vector2.zero;
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }
        }
    }

    public void SetMoveInput(Vector2 rawInput)
    {
        if (isMovementLocked)
        {
            moveInput = Vector2.zero;
            return;
        }

        moveInput = rawInput.sqrMagnitude > 0.0001f ? rawInput.normalized : Vector2.zero;
        UpdateDirectionalVisual(rawInput);
    }

    private void Update()
    {
        if (isMovementLocked)
        {
            moveInput = Vector2.zero;
            return;
        }

        if (Keyboard.current == null)
            return;

        Vector2 input = Vector2.zero;

        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed)
            input.y += 1;

        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
            input.y -= 1;

        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
            input.x -= 1;

        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
            input.x += 1;

        SetMoveInput(input);
    }

    private void FixedUpdate()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();
        if (rb == null)
            return;

        if (isMovementLocked)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 velocity = moveInput * moveSpeed;

        // If player is out of Speed points, prevent crossing outside current room bounds.
        // Free movement within current room is always permitted.
        if (roomTracker != null && roomTracker.SpeedPoints <= 0)
        {
            Vector2 nextX = rb.position + new Vector2(velocity.x * Time.fixedDeltaTime, 0f);
            Vector2 nextY = rb.position + new Vector2(0f, velocity.y * Time.fixedDeltaTime);

            if (!roomTracker.CanMoveTo(nextX))
                velocity.x = 0f;

            if (!roomTracker.CanMoveTo(nextY))
                velocity.y = 0f;
        }

        rb.linearVelocity = velocity;
    }

    private void UpdateDirectionalVisual(Vector2 rawInput)
    {
        if (rawInput.sqrMagnitude <= 0.0001f)
            return;

        EnsureSpriteReferences();
        if (spriteRenderer == null)
            return;

        float absX = Mathf.Abs(rawInput.x);
        float absY = Mathf.Abs(rawInput.y);

        if (absX > absY)
        {
            bool movingRight = rawInput.x > 0f;
            currentFacing = movingRight ? FacingDirection.Right : FacingDirection.Left;
            Sprite targetSprite = sideSprite != null ? sideSprite : frontSprite;
            if (targetSprite != null)
                spriteRenderer.sprite = targetSprite;
            spriteRenderer.flipX = movingRight;
        }
        else if (rawInput.y > 0f)
        {
            currentFacing = FacingDirection.Up;
            Sprite targetSprite = backSprite != null ? backSprite : frontSprite;
            if (targetSprite != null)
                spriteRenderer.sprite = targetSprite;
            spriteRenderer.flipX = rawInput.x < 0f;
        }
        else
        {
            currentFacing = FacingDirection.Down;
            if (frontSprite != null)
                spriteRenderer.sprite = frontSprite;
            spriteRenderer.flipX = rawInput.x > 0f;
        }
    }

    private void EnsureSpriteReferences()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spritesExplicitlyConfigured)
            return;

        if (frontSprite == null && spriteRenderer != null && spriteRenderer.sprite != null &&
            spriteRenderer.sprite != sideSprite && spriteRenderer.sprite != backSprite)
        {
            frontSprite = spriteRenderer.sprite;
        }

#if UNITY_EDITOR
        if (frontSprite == null || sideSprite == null || backSprite == null)
        {
            Object[] sheetSprites = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(
                "Assets/_Game/Art/Characters/Player_Detective_Sheet.png");
            if (sheetSprites != null)
            {
                foreach (Object asset in sheetSprites)
                {
                    if (!(asset is Sprite s))
                        continue;

                    if (frontSprite == null && s.name == "Detective_Front")
                        frontSprite = s;
                    else if (sideSprite == null && s.name == "Detective_Walk")
                        sideSprite = s;
                    else if (backSprite == null && (s.name == "Detective_Back." || s.name.StartsWith("Detective_Back")))
                        backSprite = s;
                }
            }
        }
#endif

        if (spriteRenderer != null && spriteRenderer.sprite == null && frontSprite != null)
        {
            spriteRenderer.sprite = frontSprite;
            spriteRenderer.flipX = false;
        }
    }
}