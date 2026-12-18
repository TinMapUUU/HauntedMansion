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
    private bool facingFlipX = false;
    private float footstepDistanceAccum = 0.85f;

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

    private void OnDisable()
    {
        moveInput = Vector2.zero;
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
        }
    }

    public void SetDirectionalSprites(Sprite front, Sprite side, Sprite back)
    {
        spritesExplicitlyConfigured = true;
        frontSprite = front;
        sideSprite = side;
        backSprite = back;

        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>() ?? GetComponentInChildren<SpriteRenderer>();

        ApplyCurrentFacingVisual();
    }

    public void SetMovementLocked(bool locked)
    {
        isMovementLocked = locked;
        if (locked)
        {
            moveInput = Vector2.zero;
            if (rb == null)
                rb = GetComponent<Rigidbody2D>();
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

        if (!IsValidMoveInput(rawInput))
        {
            moveInput = Vector2.zero;
            return;
        }

        moveInput = rawInput.normalized;
        UpdateDirectionalVisual(rawInput);
    }

    private void Update() // Hàm Update chạy mỗi khung hình để đọc phím di chuyển từ bàn phím
    {
        if (isMovementLocked || HauntedMansion.Core.ModalInputLock.IsAnyModalOpen) // Kiểm tra nhân vật đang bị khóa di chuyển hoặc có hộp thoại đang mở
        {
            moveInput = Vector2.zero; // Đưa vector vận tốc nhập vào về 0 để nhân vật đứng yên ngay
            return; // Thoát sớm khỏi Update, bỏ qua toàn bộ xử lý đọc phím di chuyển
        }

        if (Keyboard.current == null) // Kiểm tra thiết bị bàn phím của New Input System có tồn tại không
            return; // Không có bàn phím thì thoát hàm để tránh lỗi NullReferenceException

        Vector2 input = Vector2.zero; // Khởi tạo biến tạm lưu hướng di chuyển 2D của khung hình này

        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) // Kiểm tra người chơi có đang giữ phím W hoặc mũi tên lên
            input.y += 1; // Cộng +1 vào trục Y để tạo hướng đi lên trên bản đồ

        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
            input.y -= 1;

        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
            input.x -= 1;

        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
            input.x += 1;

        SetMoveInput(input);
    }

    private void FixedUpdate() // Vòng lặp vật lý cố định dùng để cập nhật vận tốc di chuyển nhân vật.
    {
        if (rb == null) // Kiểm tra xem biến Rigidbody2D đã được gán hay chưa.
            rb = GetComponent<Rigidbody2D>(); // Tự động tìm và lấy component Rigidbody2D gắn trên cùng GameObject người chơi.
        if (rb == null) // Kiểm tra lại lần nữa đề phòng GameObject hoàn toàn không có Rigidbody2D.
            return; // Thoát khỏi hàm sớm để tránh lỗi NullReferenceException khi thiếu vật lý.

        if (isMovementLocked || HauntedMansion.Core.ModalInputLock.IsAnyModalOpen) // Kiểm tra nhân vật có bị khóa di chuyển hoặc đang mở bảng hội thoại không.
        {
            rb.linearVelocity = Vector2.zero; // Đặt vận tốc về 0 để nhân vật đứng yên ngay lập tức.
            return; // Dừng xử lý di chuyển trong khung hình vật lý này.
        }

        if (roomTracker == null) // Kiểm tra bộ theo dõi phòng hiện tại của người chơi đã có chưa.
            roomTracker = GetComponent<PlayerRoomTracker>(); // Lấy component PlayerRoomTracker trên nhân vật để theo dõi phòng đang đứng.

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

        if (Application.isPlaying && velocity.sqrMagnitude > 0.05f)
        {
            footstepDistanceAccum += velocity.magnitude * Time.fixedDeltaTime;
            if (footstepDistanceAccum >= 1.45f)
            {
                footstepDistanceAccum = 0f;
                string roomNorm = roomTracker != null && roomTracker.CurrentRoom != null
                    ? HauntedMansion.Core.VietnameseLocalization.NormalizeRoomKey(roomTracker.CurrentRoom.roomName)
                    : "";
                bool isStone = roomNorm == "winecellar" || roomNorm == "crypt" || roomNorm == "basement" || roomNorm == "mirrorroom";
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(
                    isStone ? HauntedMansion.Audio.SoundId.Sfx_Footstep_Stone : HauntedMansion.Audio.SoundId.Sfx_Footstep_Wood);
            }
        }
        else if (velocity.sqrMagnitude <= 0.05f)
        {
            footstepDistanceAccum = 0.85f;
        }
    }

    private static bool IsValidMoveInput(Vector2 rawInput)
    {
        return !float.IsNaN(rawInput.x) && !float.IsNaN(rawInput.y) &&
               !float.IsInfinity(rawInput.x) && !float.IsInfinity(rawInput.y) &&
               rawInput.sqrMagnitude > 0.0001f;
    }

    private void UpdateDirectionalVisual(Vector2 rawInput)
    {
        if (!IsValidMoveInput(rawInput))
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
            facingFlipX = movingRight;
        }
        else if (rawInput.y > 0f)
        {
            currentFacing = FacingDirection.Up;
            facingFlipX = rawInput.x < 0f;
        }
        else
        {
            currentFacing = FacingDirection.Down;
            facingFlipX = rawInput.x > 0f;
        }

        ApplyCurrentFacingVisual();
    }

    private void ApplyCurrentFacingVisual()
    {
        if (spriteRenderer == null)
            return;

        Sprite targetSprite;
        bool targetFlipX = facingFlipX;

        switch (currentFacing)
        {
            case FacingDirection.Left:
                targetSprite = sideSprite != null ? sideSprite : frontSprite;
                targetFlipX = false;
                break;
            case FacingDirection.Right:
                targetSprite = sideSprite != null ? sideSprite : frontSprite;
                targetFlipX = true;
                break;
            case FacingDirection.Up:
                targetSprite = backSprite != null ? backSprite : frontSprite;
                break;
            default:
                targetSprite = frontSprite;
                break;
        }

        if (targetSprite != null)
        {
            spriteRenderer.sprite = targetSprite;
            spriteRenderer.flipX = targetFlipX;
        }
    }

    private void EnsureSpriteReferences()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>() ?? GetComponentInChildren<SpriteRenderer>();

        if (spritesExplicitlyConfigured)
            return;

#if UNITY_EDITOR
        bool replacedPlaceholder = false;
        if (frontSprite == null || sideSprite == null || backSprite == null)
        {
            Object[] sheetSprites = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(
                "Assets/_Game/Art/Characters/Player_Detective_Sheet.png");
            if (sheetSprites != null)
            {
                Sprite sheetFront = null;
                Sprite sheetSide = null;
                Sprite sheetBack = null;

                foreach (Object asset in sheetSprites)
                {
                    if (!(asset is Sprite s))
                        continue;

                    if (s.name == "Detective_Front")
                        sheetFront = s;
                    else if (s.name == "Detective_Walk")
                        sheetSide = s;
                    else if (s.name == "Detective_Back." || s.name.StartsWith("Detective_Back"))
                        sheetBack = s;
                }

                Sprite currentSrSprite = spriteRenderer != null ? spriteRenderer.sprite : null;
                bool isPlaceholderOrSheetSprite = currentSrSprite == null ||
                                                  currentSrSprite == sheetFront ||
                                                  currentSrSprite == sheetSide ||
                                                  currentSrSprite == sheetBack ||
                                                  currentSrSprite.name == "Square" ||
                                                  currentSrSprite.name.StartsWith("Detective_");

                if (frontSprite == null && isPlaceholderOrSheetSprite)
                    frontSprite = sheetFront;
                if (sideSprite == null)
                    sideSprite = sheetSide;
                if (backSprite == null)
                    backSprite = sheetBack;

                if (spriteRenderer != null && currentSrSprite != null &&
                    currentSrSprite.name == "Square" && frontSprite != null)
                {
                    replacedPlaceholder = true;
                }
            }
        }
#endif

        if (frontSprite == null && spriteRenderer != null && spriteRenderer.sprite != null &&
            spriteRenderer.sprite != sideSprite && spriteRenderer.sprite != backSprite)
        {
            frontSprite = spriteRenderer.sprite;
        }

        if (spriteRenderer != null && frontSprite != null &&
            (spriteRenderer.sprite == null
#if UNITY_EDITOR
             || replacedPlaceholder
#endif
            ))
        {
            spriteRenderer.sprite = frontSprite;
            spriteRenderer.flipX = false;
        }
    }
}