using UnityEngine;
using UnityEngine.InputSystem;

// Điều khiển di chuyển 2D, khóa di chuyển theo phòng/hội thoại, đổi sprite theo hướng nhìn và phát tiếng bước chân.
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerMovement : MonoBehaviour
{
    // Bốn hướng quay mặt của nhân vật thám tử.
    public enum FacingDirection
    {
        Down,   // Quay mặt về phía trước (nhìn xuống màn hình)
        Up,     // Quay lưng (nhìn lên trên)
        Left,   // Quay sang trái
        Right   // Quay sang phải
    }

    [SerializeField] private float moveSpeed = 4.5f; // Tốc độ di chuyển cơ bản của nhân vật

    [Header("Directional Visuals")]
    [SerializeField] private SpriteRenderer spriteRenderer; // Component vẽ sprite nhân vật
    [SerializeField] private Sprite frontSprite; // Sprite nhìn thẳng phía trước
    [SerializeField] private Sprite sideSprite;  // Sprite nhìn nghiêng (trái/phải)
    [SerializeField] private Sprite backSprite;  // Sprite quay lưng

    private Rigidbody2D rb; // Bộ xử lý vật lý 2D để gán vận tốc di chuyển
    private PlayerRoomTracker roomTracker; // Bộ theo dõi phòng hiện tại và số bước chân còn lại
    private Vector2 moveInput; // Hướng di chuyển đã chuẩn hóa từ bàn phím hoặc gọi ngoài
    private bool isMovementLocked = false; // Cờ khóa di chuyển tạm thời (khi cắt cảnh/đấu xúc xắc/modal)
    private bool spritesExplicitlyConfigured = false; // Cờ đánh dấu sprite đã được cấu hình thủ công qua code
    private FacingDirection currentFacing = FacingDirection.Down; // Hướng quay mặt hiện tại
    private bool facingFlipX = false; // Trạng thái lật ngang sprite theo trục X
    private float footstepDistanceAccum = 0.85f; // Quãng đường tích lũy để canh nhịp phát tiếng bước chân

    // Các thuộc tính chỉ đọc để module khác hoặc unit test kiểm tra trạng thái di chuyển và sprite.
    public bool IsMovementLocked => isMovementLocked;
    public FacingDirection CurrentFacing => currentFacing;
    public Sprite FrontSprite => frontSprite;
    public Sprite SideSprite => sideSprite;
    public Sprite BackSprite => backSprite;

    // Khởi tạo tham chiếu Rigidbody2D, PlayerRoomTracker và tự động đảm bảo sprite hướng nhìn.
    private void Awake()
    {
        // Lấy component vật lý và bộ theo dõi phòng trên cùng GameObject.
        rb = GetComponent<Rigidbody2D>();
        roomTracker = GetComponent<PlayerRoomTracker>();
        // Tự dò sprite hướng nhìn nếu chưa được gán trong Inspector.
        EnsureSpriteReferences();
    }

    // Dừng hoàn toàn input và vận tốc vật lý khi component hoặc GameObject bị tắt.
    private void OnDisable()
    {
        // Xóa hướng di chuyển đang lưu để tránh trôi nhân vật khi bật lại.
        moveInput = Vector2.zero;
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            // Đưa vận tốc Rigidbody2D về 0 ngay lập tức.
            rb.linearVelocity = Vector2.zero;
        }
    }

    // Gán tường minh bộ 3 sprite (trước, ngang, sau) và áp dụng ngay lên hướng nhìn hiện tại.
    public void SetDirectionalSprites(Sprite front, Sprite side, Sprite back)
    {
        // Đánh dấu đã cấu hình thủ công để EnsureSpriteReferences không ghi đè lại.
        spritesExplicitlyConfigured = true;
        frontSprite = front;
        sideSprite = side;
        backSprite = back;

        // Tự tìm SpriteRenderer trên chính object hoặc object con nếu chưa có.
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>() ?? GetComponentInChildren<SpriteRenderer>();

        // Cập nhật ngay hình ảnh hiển thị theo hướng hiện tại.
        ApplyCurrentFacingVisual();
    }

    // Bật hoặc tắt khóa di chuyển của người chơi; khi khóa sẽ dừng ngay vận tốc vật lý.
    public void SetMovementLocked(bool locked)
    {
        // Lưu trạng thái khóa mới.
        isMovementLocked = locked;
        if (locked)
        {
            // Xóa input và chặn quán tính di chuyển ngay lập tức.
            moveInput = Vector2.zero;
            if (rb == null)
                rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }
        }
    }

    // Nhận vector hướng di chuyển thô (từ bàn phím hoặc test), kiểm tra hợp lệ rồi cập nhật sprite hướng nhìn.
    public void SetMoveInput(Vector2 rawInput)
    {
        // Nếu đang bị khóa di chuyển thì luôn xóa hướng nhập về 0.
        if (isMovementLocked)
        {
            moveInput = Vector2.zero;
            return;
        }

        // Bỏ qua vector lỗi (NaN, vô cực) hoặc độ dài quá nhỏ gần bằng 0.
        if (!IsValidMoveInput(rawInput))
        {
            moveInput = Vector2.zero;
            return;
        }

        // Chuẩn hóa vector về độ dài 1 để đi chéo không nhanh hơn đi thẳng.
        moveInput = rawInput.normalized;
        // Cập nhật sprite và hướng quay mặt khớp với vector đầu vào.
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

        // Kiểm tra phím S hoặc mũi tên xuống để đi xuống dưới.
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed)
            input.y -= 1;

        // Kiểm tra phím A hoặc mũi tên trái để đi sang trái.
        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
            input.x -= 1;

        // Kiểm tra phím D hoặc mũi tên phải để đi sang phải.
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
            input.x += 1;

        // Đẩy hướng tổng hợp qua SetMoveInput để chuẩn hóa và đổi hướng sprite.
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

        // Tính vận tốc mục tiêu bằng hướng chuẩn hóa nhân tốc độ di chuyển.
        Vector2 velocity = moveInput * moveSpeed;

        // Nếu người chơi đã hết điểm Tốc Độ (bước đi), chặn bước ra ngoài ranh giới phòng hiện tại.
        // Vẫn luôn cho phép đi lại tự do bên trong phòng hiện tại.
        if (roomTracker != null && roomTracker.SpeedPoints <= 0)
        {
            // Dự đoán vị trí tiếp theo theo từng trục X và Y riêng biệt để vẫn trượt dọc mép tường được.
            Vector2 nextX = rb.position + new Vector2(velocity.x * Time.fixedDeltaTime, 0f);
            Vector2 nextY = rb.position + new Vector2(0f, velocity.y * Time.fixedDeltaTime);

            // Chặn thành phần X nếu bước ngang sẽ ra khỏi phòng.
            if (!roomTracker.CanMoveTo(nextX))
                velocity.x = 0f;

            // Chặn thành phần Y nếu bước dọc sẽ ra khỏi phòng.
            if (!roomTracker.CanMoveTo(nextY))
                velocity.y = 0f;
        }

        // Gán vận tốc cuối cùng vào Rigidbody2D.
        rb.linearVelocity = velocity;

        // Phát âm thanh bước chân dựa theo quãng đường đi được và chất liệu sàn phòng hiện tại.
        if (Application.isPlaying && velocity.sqrMagnitude > 0.05f)
        {
            // Cộng dồn quãng đường di chuyển trong bước vật lý này.
            footstepDistanceAccum += velocity.magnitude * Time.fixedDeltaTime;
            if (footstepDistanceAccum >= 1.45f)
            {
                // Reset bộ đếm khi đủ một nhịp bước chân.
                footstepDistanceAccum = 0f;
                // Lấy tên phòng đã chuẩn hóa để phân biệt sàn đá hay sàn gỗ.
                string roomNorm = roomTracker != null && roomTracker.CurrentRoom != null
                    ? HauntedMansion.Core.VietnameseLocalization.NormalizeRoomKey(roomTracker.CurrentRoom.roomName)
                    : "";
                bool isStone = roomNorm == "winecellar" || roomNorm == "crypt" || roomNorm == "basement" || roomNorm == "mirrorroom";
                // Phát tiếng bước chân đá hoặc gỗ tương ứng qua AudioManager.
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(
                    isStone ? HauntedMansion.Audio.SoundId.Sfx_Footstep_Stone : HauntedMansion.Audio.SoundId.Sfx_Footstep_Wood);
            }
        }
        else if (velocity.sqrMagnitude <= 0.05f)
        {
            // Đặt sẵn độ tích lũy gần ngưỡng để bước đầu tiên khi bắt đầu đi phát tiếng sớm hơn.
            footstepDistanceAccum = 0.85f;
        }
    }

    // Kiểm tra vector hướng đi không chứa NaN/Infinity và có độ lớn đáng kể.
    private static bool IsValidMoveInput(Vector2 rawInput)
    {
        return !float.IsNaN(rawInput.x) && !float.IsNaN(rawInput.y) &&
               !float.IsInfinity(rawInput.x) && !float.IsInfinity(rawInput.y) &&
               rawInput.sqrMagnitude > 0.0001f;
    }

    // Suy ra hướng quay mặt (trái/phải/lên/xuống) và trạng thái lật ngang từ vector đầu vào.
    private void UpdateDirectionalVisual(Vector2 rawInput)
    {
        // Bỏ qua nếu vector nhập không hợp lệ.
        if (!IsValidMoveInput(rawInput))
            return;

        // Đảm bảo đã có tham chiếu SpriteRenderer và sprite các hướng.
        EnsureSpriteReferences();
        if (spriteRenderer == null)
            return;

        // So sánh biên độ trục ngang và dọc để quyết định ưu tiên hướng nhìn.
        float absX = Mathf.Abs(rawInput.x);
        float absY = Mathf.Abs(rawInput.y);

        if (absX > absY)
        {
            // Ưu tiên hướng ngang trái hoặc phải.
            bool movingRight = rawInput.x > 0f;
            currentFacing = movingRight ? FacingDirection.Right : FacingDirection.Left;
            facingFlipX = movingRight;
        }
        else if (rawInput.y > 0f)
        {
            // Đi lên: quay lưng và lật nhẹ nếu có lệch sang trái.
            currentFacing = FacingDirection.Up;
            facingFlipX = rawInput.x < 0f;
        }
        else
        {
            // Đi xuống: quay mặt trước và lật nhẹ nếu có lệch sang phải.
            currentFacing = FacingDirection.Down;
            facingFlipX = rawInput.x > 0f;
        }

        // Áp dụng sprite và cờ lật ngang vừa xác định lên SpriteRenderer.
        ApplyCurrentFacingVisual();
    }

    // Áp dụng đúng sprite và flipX tương ứng với currentFacing hiện tại.
    private void ApplyCurrentFacingVisual()
    {
        // Thoát nếu thiếu SpriteRenderer.
        if (spriteRenderer == null)
            return;

        Sprite targetSprite;
        bool targetFlipX = facingFlipX;

        // Chọn sprite theo hướng nhìn (dùng frontSprite dự phòng nếu thiếu side/back).
        switch (currentFacing)
        {
            case FacingDirection.Left:
                // Hướng trái: dùng sprite ngang không lật.
                targetSprite = sideSprite != null ? sideSprite : frontSprite;
                targetFlipX = false;
                break;
            case FacingDirection.Right:
                // Hướng phải: dùng sprite ngang và lật trục X.
                targetSprite = sideSprite != null ? sideSprite : frontSprite;
                targetFlipX = true;
                break;
            case FacingDirection.Up:
                // Hướng lên: dùng sprite quay lưng.
                targetSprite = backSprite != null ? backSprite : frontSprite;
                break;
            default:
                // Hướng xuống mặc định: dùng sprite mặt trước.
                targetSprite = frontSprite;
                break;
        }

        // Chỉ cập nhật lên SpriteRenderer khi có sprite đích hợp lệ.
        if (targetSprite != null)
        {
            spriteRenderer.sprite = targetSprite;
            spriteRenderer.flipX = targetFlipX;
        }
    }

    // Tự tìm SpriteRenderer và nạp dự phòng sprite thám tử từ sprite sheet khi chạy trong Unity Editor.
    private void EnsureSpriteReferences()
    {
        // Lấy SpriteRenderer trên object hiện tại hoặc tìm ở object con.
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>() ?? GetComponentInChildren<SpriteRenderer>();

        // Nếu đã gọi SetDirectionalSprites thủ công thì không tự nạp đè nữa.
        if (spritesExplicitlyConfigured)
            return;

#if UNITY_EDITOR
        // Cờ đánh dấu vừa cần thay sprite tạm "Square" bằng sprite thám tử thật.
        bool replacedPlaceholder = false;
        // Khi thiếu ít nhất một sprite hướng nhìn thì nạp từ sprite sheet nhân vật trong Editor.
        if (frontSprite == null || sideSprite == null || backSprite == null)
        {
            Object[] sheetSprites = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(
                "Assets/_Game/Art/Characters/Player_Detective_Sheet.png");
            if (sheetSprites != null)
            {
                Sprite sheetFront = null;
                Sprite sheetSide = null;
                Sprite sheetBack = null;

                // Duyệt các sub-asset trong sprite sheet để tách đúng mặt trước, đi ngang, quay lưng.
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

                // Kiểm tra sprite hiện tại có phải rỗng, hình vuông tạm hay thuộc sheet mặc định không.
                Sprite currentSrSprite = spriteRenderer != null ? spriteRenderer.sprite : null;
                bool isPlaceholderOrSheetSprite = currentSrSprite == null ||
                                                  currentSrSprite == sheetFront ||
                                                  currentSrSprite == sheetSide ||
                                                  currentSrSprite == sheetBack ||
                                                  currentSrSprite.name == "Square" ||
                                                  currentSrSprite.name.StartsWith("Detective_");

                // Điền các sprite còn thiếu từ sheet.
                if (frontSprite == null && isPlaceholderOrSheetSprite)
                    frontSprite = sheetFront;
                if (sideSprite == null)
                    sideSprite = sheetSide;
                if (backSprite == null)
                    backSprite = sheetBack;

                // Đánh dấu cần thay thế nếu SpriteRenderer đang dùng placeholder "Square".
                if (spriteRenderer != null && currentSrSprite != null &&
                    currentSrSprite.name == "Square" && frontSprite != null)
                {
                    replacedPlaceholder = true;
                }
            }
        }
#endif

        // Nếu vẫn chưa có frontSprite nhưng renderer đang gắn sprite riêng biệt thì lấy làm frontSprite.
        if (frontSprite == null && spriteRenderer != null && spriteRenderer.sprite != null &&
            spriteRenderer.sprite != sideSprite && spriteRenderer.sprite != backSprite)
        {
            frontSprite = spriteRenderer.sprite;
        }

        // Gán frontSprite làm hình ảnh hiển thị mặc định khi renderer trống hoặc vừa thay placeholder.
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