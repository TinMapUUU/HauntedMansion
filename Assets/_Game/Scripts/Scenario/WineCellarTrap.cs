using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Events;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.UI;

namespace HauntedMansion.Scenario
{
    // Các trạng thái hiển thị gợi ý tương tác (beacon, quầng sáng, đèn) cho cần gạt bẫy đèn chùm
    public enum LeverCueState
    {
        Hidden,                 // Ẩn hoàn toàn gợi ý cần gạt
        IdleExploration,        // Đang khám phá bình thường và người chơi đứng gần cần gạt
        LockedNeedsPin,         // Đang khóa vì thiếu Chốt Khóa Mồi Bẫy trong kịch bản Kẻ Sát Nhân
        ArmedWaitingForManiac,  // Đã có chốt và sẵn sàng, đang chờ Kẻ Sát Nhân bước vào dưới đèn chùm
        ReadyToPullNow,         // Kẻ Sát Nhân đã đứng dưới đèn chùm, có thể kéo cần gạt ngay
        Triggered               // Bẫy đã được kích hoạt và đèn chùm đã rơi
    }

    // Quản lý bẫy đèn chùm sắt ở Hầm Rượu: gợi ý cần gạt, kiểm tra điều kiện kéo bẫy, hiệu ứng rơi/va chạm và kết thúc chiến thắng
    public class WineCellarTrap : MonoBehaviour
    {
        [Header("Room & Trap Rules")]
        [SerializeField] private RoomZone wineCellarRoom; // Phòng Hầm Rượu chứa bẫy
        [SerializeField] private string trapSuccessMessage = "Chiếc đèn chùm sắt khổng lồ rơi ầm xuống, nghiền nát Kẻ Sát Nhân!"; // Thông báo khi bẫy hạ gục Kẻ Sát Nhân

        [Header("Lever & Impact Zones")]
        [SerializeField] private BoxCollider2D leverInteractionZone; // Vùng tương tác để người chơi kéo cần gạt
        [SerializeField] private BoxCollider2D maniacTrapZone;       // Vùng bên dưới đèn chùm để phát hiện Kẻ Sát Nhân
        [SerializeField] private Transform leverHandle;              // Transform tay cầm cần gạt
        [SerializeField] private SpriteRenderer leverRenderer;       // SpriteRenderer của cần gạt
        [SerializeField] private Sprite[] leverFrames;               // 5 khung hình hoạt ảnh cần gạt từ doors_lever_chest_animation.png (y=176..192)
        [SerializeField] private Transform chandelierLandingPoint;   // Điểm chạm đất của đèn chùm khi rơi xuống
        [SerializeField] private float leverInteractRadius = 2.2f;   // Bán kính dự phòng cho phép tương tác quanh cần gạt
        [SerializeField] private float maniacDropFallbackRadius = 2.4f; // Bán kính dự phòng phát hiện Kẻ Sát Nhân quanh tâm đèn chùm

        [Header("Chandelier Single-Sprite Visuals (Trap_Chandelier_Hanging)")]
        [Tooltip("Assign Trap_Chandelier_Hanging sprite here or directly on the Chandelier SpriteRenderer.")]
        [SerializeField] private Sprite chandelierSprite;            // Sprite đèn chùm treo
        [SerializeField] private Transform chandelierTransform;      // Transform gốc của hình ảnh đèn chùm
        [SerializeField] private SpriteRenderer chandelierRenderer;  // SpriteRenderer hiển thị đèn chùm
        [SerializeField] private Light2D candleLight;                // Đèn 2D giả lập ánh nến trên đèn chùm
        [SerializeField] private ParticleSystem dustParticles;       // Hệ hạt bụi nổ tung khi đèn chùm rơi chạm đất

        [Header("Drop & Crush Sequence Settings")]
        [SerializeField] private float dropDuration = 0.2f;          // Thời gian đèn chùm rơi tự do (giây)
        [SerializeField] private float fallbackDropHeight = 3.5f;    // Độ cao rơi dự phòng khi không có bố trí không gian đầy đủ
        [SerializeField] private float minimumDropClearance = 0.35f; // Khoảng cách tối thiểu giữa vị trí treo và điểm rơi
        [SerializeField] private Vector2 impactOffset = Vector2.zero; // Độ lệch vị trí rơi so với mục tiêu
        [SerializeField] private float crushedRotationZ = 45f;       // Góc nghiêng Z của đèn chùm sau khi vỡ
        [SerializeField] private float crushedScaleY = 0.6f;         // Tỉ lệ bẹp theo trục Y sau khi va chạm
        [SerializeField] private Color crushedColor = Color.gray;    // Màu tối/xám của đèn chùm sau khi bị hỏng

        [Header("Candle Light & Impact Polish")]
        [SerializeField] private Color warmCandleColor = new Color(1f, 0.78f, 0.35f, 1f); // Màu ánh nến vàng ấm mặc định
        [SerializeField] private float candleLightIntensity = 1.35f;  // Cường độ sáng mặc định của đèn nến
        [SerializeField] private float candleLightRadius = 4.5f;      // Bán kính chiếu sáng ngoài của đèn nến
        [SerializeField] private float impactShakeDuration = 0.25f;   // Thời gian rung camera khi đèn chùm chạm đất
        [SerializeField] private float impactShakeMagnitude = 0.28f;  // Biên độ rung camera khi va chạm
        [SerializeField] private float victoryUiDelay = 0.7f;         // Độ trễ trước khi hiện giao diện chiến thắng
        [SerializeField] private bool enableIdleSway = true;          // Bật hiệu ứng đèn chùm đung đưa nhẹ khi chờ
        [SerializeField] private float swayAmplitudeDegrees = 2.2f;   // Biên độ góc đung đưa (độ)
        [SerializeField] private float swaySpeed = 1.5f;              // Tốc độ đung đưa
        [SerializeField] private bool enableCandleFlicker = true;     // Bật hiệu ứng ánh nến lập lòe
        [SerializeField] private float flickerIntensityDelta = 0.12f; // Độ dao động cường độ khi nến lập lòe
        [SerializeField] private float flickerSpeed = 7.5f;           // Tốc độ lập lòe ánh nến
        [SerializeField] private bool autoCreateCandleLight = true;   // Tự tạo Light2D nếu đèn chùm chưa có
        [SerializeField] private bool autoCreateCandleGlow = true;    // Tự tạo quầng sáng giả cho nến nếu chưa có
        [SerializeField] private bool autoCreateDustParticles = true; // Tự tạo hiệu ứng hạt bụi nếu chưa có
        [SerializeField] private SpriteRenderer candleGlowRenderer;   // SpriteRenderer quầng sáng mềm quanh nến

        private readonly List<Collider2D> zoneHits = new List<Collider2D>(); // Bộ đệm tái sử dụng khi quét OverlapBox
        private Quaternion readyLeverRotation;                               // Góc xoay ban đầu của cần gạt trước khi kéo
        // Kiểm tra bẫy đã được thiết lập đầy đủ vùng cần gạt, vùng bẫy Kẻ Sát Nhân và điểm rơi chưa
        private bool HasSpatialSetup => leverInteractionZone != null && maniacTrapZone != null &&
                                        chandelierLandingPoint != null;

        private static int activeDroppingCount = 0; // Số lượng bẫy đèn chùm đang rơi cùng lúc trên toàn scene

        private bool trapTriggered = false;               // Cờ đánh dấu bẫy đã được kích hoạt
        private bool isDropping = false;                  // Cờ đánh dấu đèn chùm đang trong hoạt ảnh rơi
        private bool countedAsDropping = false;           // Cờ tránh cộng/trừ trùng vào activeDroppingCount
        private bool initialStateCached = false;          // Cờ đánh dấu đã lưu trạng thái hình ảnh ban đầu
        private bool lockedPlayerMovement = false;        // Cờ đánh dấu bẫy đang khóa di chuyển của người chơi
        private PlayerMovement lockedMovementComponent;   // Tham chiếu PlayerMovement đang bị khóa
        private Coroutine dropCoroutine;                  // Coroutine chạy chuỗi rơi và nghiền nát

        private Vector3 initialLocalPosition;             // Vị trí cục bộ ban đầu của đèn chùm
        private Quaternion initialLocalRotation = Quaternion.identity; // Góc xoay cục bộ ban đầu
        private Vector3 initialLocalScale = Vector3.one;  // Tỉ lệ cục bộ ban đầu
        private Color initialColor = Color.white;         // Màu sắc sprite đèn chùm ban đầu
        private Color initialCandleColor = Color.white;   // Màu đèn nến ban đầu
        private float initialCandleIntensity = 1.35f;     // Cường độ đèn nến ban đầu
        private Vector3 initialCandleGlowScale = new Vector3(1.6f, 1.3f, 1f); // Kích thước quầng sáng nến ban đầu
        private Color candleGlowBaseColor = new Color(1f, 0.72f, 0.25f, 0.42f); // Màu gốc của quầng sáng nến

        private Material runtimeDustMaterial;             // Material hạt bụi tạo động lúc chạy (cần hủy khi OnDestroy)
        private Texture2D runtimeDustTexture;             // Texture bụi tròn mềm tạo động
        private Texture2D runtimeCandleGlowTexture;       // Texture quầng sáng nến tạo động
        private Sprite runtimeCandleGlowSprite;           // Sprite quầng sáng nến tạo động
        private Light2D runtimeFallbackGlobalLight;       // Đèn Global 2D dự phòng nếu scene chưa có

        private GameObject leverBeaconObj;                // GameObject chứa biểu tượng nút [E] nổi trên cần gạt
        private SpriteRenderer leverBeaconRenderer;       // SpriteRenderer của biểu tượng nút [E]
        private GameObject leverGlowHaloObj;              // GameObject quầng sáng nền quanh cần gạt
        private SpriteRenderer leverGlowHaloRenderer;     // SpriteRenderer của quầng sáng nền
        private Light2D leverGlowLight;                   // Đèn Light2D phát sáng tại cần gạt
        private Color initialLeverColor = Color.white;    // Màu gốc của sprite cần gạt trước khi nhuộm màu gợi ý
        private bool initialLeverColorCached = false;     // Cờ đánh dấu đã lưu màu gốc của cần gạt
        private RoomPiece parentRoomPiece;                // Tham chiếu mảnh phòng cha chứa bẫy này

        // Các thuộc tính công khai cho phép hệ thống khác và unit test truy vấn trạng thái bẫy
        public static bool IsAnyTrapDropping => activeDroppingCount > 0;
        public static int LastInteractedFrame { get; private set; } = -1;
        // Đặt lại khung hình tương tác gần nhất (dùng khi reset trạng thái tĩnh)
        public static void ResetStaticInteractState() => LastInteractedFrame = -1;
        public bool IsTriggered => trapTriggered;
        public bool IsDropping => isDropping;
        public bool HasVisualChandelier => chandelierTransform != null || chandelierRenderer != null;
        public Transform ChandelierTransform => chandelierTransform;
        public SpriteRenderer ChandelierRenderer => chandelierRenderer;
        public Light2D CandleLight => candleLight;
        public SpriteRenderer CandleGlowRenderer => candleGlowRenderer;
        public ParticleSystem DustParticles => dustParticles;
        public LeverCueState CurrentLeverCueState { get; private set; } = LeverCueState.Hidden;
        public string LastInteractionFeedback { get; private set; } = "";
        public GameObject LeverCueObject => leverBeaconObj;
        public SpriteRenderer LeverCueRenderer => leverBeaconRenderer;
        public SpriteRenderer LeverCueGlowRenderer => leverGlowHaloRenderer;
        public Light2D LeverCueLight => leverGlowLight;

#if UNITY_EDITOR
        // Tự động gắn tham chiếu phòng và sprite đèn chùm mặc định khi Reset component trong Unity Editor
        private void Reset()
        {
            // Tìm lại phòng Hầm Rượu cha nếu có
            ResolveRoomReference();
            // Nếu chưa chọn sprite đèn chùm thì tải tự động từ đường dẫn tài nguyên chuẩn
            if (chandelierSprite == null)
            {
                chandelierSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Props/Trap_Chandelier_Hanging.png");
            }
        }
#endif

        // Cấu hình phòng Hầm Rượu và tùy chọn ghi đè sprite đèn chùm cho bẫy
        public void Configure(RoomZone room, Sprite spriteOverride = null)
        {
            // Ghi nhớ trước đó bẫy đã có hình ảnh đèn chùm hay chưa
            bool hadVisualBefore = HasVisualChandelier;
            // Gán tham chiếu phòng Hầm Rượu
            wineCellarRoom = room;
            // Nếu có truyền sprite ghi đè thì cập nhật cho cả field và SpriteRenderer (nếu đang trống)
            if (spriteOverride != null)
            {
                chandelierSprite = spriteOverride;
                if (chandelierRenderer != null && chandelierRenderer.sprite == null)
                {
                    chandelierRenderer.sprite = spriteOverride;
                }
            }

            // Tự tìm/khởi tạo các tham chiếu hình ảnh, ánh sáng, bụi còn thiếu
            ResolveVisualReferences();
            // Căn chỉnh lại đèn chùm thẳng đứng theo phòng nếu mảnh phòng bị xoay
            AlignHangingVisualToRoomIfNeeded();
            // Lưu trạng thái hình ảnh ban đầu nếu chưa lưu hoặc vừa mới tạo hình ảnh đèn chùm
            if (!initialStateCached || (!hadVisualBefore && HasVisualChandelier))
            {
                CacheInitialVisualState();
            }
            // Nếu bẫy chưa sập thì áp dụng lại trạng thái hiển thị bình thường
            if (!trapTriggered)
            {
                ApplyNormalVisualState();
            }
        }

        // Gán trực tiếp các thành phần hình ảnh, đèn nến, hiệu ứng bụi và sprite cho đèn chùm
        public void ConfigureVisuals(
            Transform visualTransform,
            SpriteRenderer spriteRenderer,
            Light2D light = null,
            ParticleSystem particles = null,
            Sprite spriteOverride = null)
        {
            // Ưu tiên spriteRenderer truyền vào; nếu thiếu thì thử lấy trên visualTransform
            chandelierRenderer = spriteRenderer != null
                ? spriteRenderer
                : (visualTransform != null ? visualTransform.GetComponent<SpriteRenderer>() : null);
            // Ưu tiên visualTransform truyền vào; nếu thiếu thì lấy transform từ chandelierRenderer
            chandelierTransform = visualTransform != null
                ? visualTransform
                : (chandelierRenderer != null ? chandelierRenderer.transform : null);
            // Gán tham chiếu đèn nến và hệ hạt bụi
            candleLight = light;
            dustParticles = particles;

            // Nếu có sprite ghi đè thì gán trực tiếp lên đèn chùm
            if (spriteOverride != null)
            {
                chandelierSprite = spriteOverride;
                if (chandelierRenderer != null)
                {
                    chandelierRenderer.sprite = spriteOverride;
                }
            }
            // Ngược lại, nếu renderer đang trống sprite nhưng đã có sprite mặc định thì gán vào
            else if (chandelierRenderer != null && chandelierRenderer.sprite == null && chandelierSprite != null)
            {
                chandelierRenderer.sprite = chandelierSprite;
            }

            // Xóa cờ cache cũ và lưu lại trạng thái ban đầu theo bộ visual mới
            initialStateCached = false;
            CacheInitialVisualState();
            // Nếu bẫy chưa kích hoạt thì khôi phục trạng thái hiển thị bình thường
            if (!trapTriggered)
            {
                ApplyNormalVisualState();
            }
        }

        // Kiểm tra cần gạt có danh sách khung hình hoạt ảnh sprite hay không
        private bool HasLeverFrames => leverFrames != null && leverFrames.Length > 0;
        private Coroutine leverAnimCoroutine; // Coroutine chạy hoạt ảnh gạt cần theo từng khung hình

        // Khởi tạo tham chiếu, lưu trạng thái ban đầu và hiển thị gợi ý cần gạt khi đối tượng thức dậy
        private void Awake()
        {
            // Lấy mảnh phòng cha để biết trạng thái preview (nếu có)
            parentRoomPiece = GetComponentInParent<RoomPiece>();
            // Nếu có tay cầm cần gạt thì lưu góc xoay ban đầu và tìm SpriteRenderer của nó
            if (leverHandle != null)
            {
                readyLeverRotation = leverHandle.localRotation;
                ResolveLeverRenderer();
            }
            // Đưa cần gạt về khung hình đầu tiên (chưa kéo)
            ApplyLeverFrame(0);
            // Tìm tham chiếu phòng Hầm Rượu và các thành phần hình ảnh đèn chùm
            ResolveRoomReference();
            ResolveVisualReferences();
            // Căn thẳng đèn chùm theo phòng nếu cần thiết
            AlignHangingVisualToRoomIfNeeded();
            // Lưu lại vị trí/góc/tỉ lệ/màu ban đầu rồi áp dụng trạng thái treo bình thường
            CacheInitialVisualState();
            ApplyNormalVisualState();
            // Tạo sẵn các thành phần gợi ý tương tác và làm mới hiển thị
            EnsureLeverCueVisuals();
            RefreshLeverCueVisual();
        }

        // Tìm SpriteRenderer của cần gạt (tránh nhầm với beacon và quầng sáng) và lưu màu gốc
        private void ResolveLeverRenderer()
        {
            // Chỉ dò tìm khi chưa có leverRenderer nhưng đã có leverHandle
            if (leverRenderer == null && leverHandle != null)
            {
                // Thử lấy trực tiếp trên leverHandle trước
                leverRenderer = leverHandle.GetComponent<SpriteRenderer>();
                // Nếu không có ở object gốc thì tìm trong các object con (kể cả đang ẩn)
                if (leverRenderer == null)
                {
                    SpriteRenderer[] renderers = leverHandle.GetComponentsInChildren<SpriteRenderer>(true);
                    foreach (SpriteRenderer sr in renderers)
                    {
                        // Bỏ qua các renderer thuộc biểu tượng [E] và quầng sáng gợi ý
                        if (sr != null && sr != leverBeaconRenderer && sr != leverGlowHaloRenderer)
                        {
                            leverRenderer = sr;
                            break;
                        }
                    }
                }
            }
            // Lưu màu gốc của cần gạt một lần để sau này pha màu nhấp nháy không làm mất màu ban đầu
            if (leverRenderer != null && !initialLeverColorCached)
            {
                initialLeverColor = leverRenderer.color;
                initialLeverColorCached = true;
            }
        }

        // Áp dụng sprite khung hình thứ index cho cần gạt (được kẹp an toàn trong biên mảng)
        private void ApplyLeverFrame(int index)
        {
            // Thoát ngay nếu không có khung hình hoạt ảnh cần gạt
            if (!HasLeverFrames)
                return;
            // Đảm bảo đã có tham chiếu SpriteRenderer của cần gạt
            ResolveLeverRenderer();
            if (leverRenderer != null)
            {
                // Kẹp chỉ số hợp lệ rồi gán sprite nếu phần tử khác null
                int clamped = Mathf.Clamp(index, 0, leverFrames.Length - 1);
                if (leverFrames[clamped] != null)
                    leverRenderer.sprite = leverFrames[clamped];
            }
        }

        // Coroutine phát tuần tự các khung hình hoạt ảnh khi người chơi kéo cần gạt
        private IEnumerator PlayLeverPullRoutine()
        {
            // Dừng ngay nếu không có khung hình nào
            if (!HasLeverFrames)
                yield break;

            // Lần lượt đổi sprite qua từng khung hình với khoảng nghỉ 0.045 giây mỗi khung
            for (int i = 0; i < leverFrames.Length; i++)
            {
                ApplyLeverFrame(i);
                yield return new WaitForSeconds(0.045f);
            }
            // Đánh dấu coroutine hoạt ảnh cần gạt đã chạy xong
            leverAnimCoroutine = null;
        }

        // Cập nhật cờ đang rơi của bẫy này và đồng bộ bộ đếm tĩnh activeDroppingCount
        private void SetDroppingState(bool dropping)
        {
            isDropping = dropping;
            // Khi bắt đầu rơi mà chưa được tính vào bộ đếm thì tăng lên 1
            if (dropping && !countedAsDropping)
            {
                countedAsDropping = true;
                activeDroppingCount++;
            }
            // Khi ngừng rơi mà đang được tính vào bộ đếm thì giảm đi 1 (không nhỏ hơn 0)
            else if (!dropping && countedAsDropping)
            {
                countedAsDropping = false;
                activeDroppingCount = Mathf.Max(0, activeDroppingCount - 1);
            }
        }

        // Dọn trạng thái đang rơi và mở khóa di chuyển người chơi nếu đối tượng bị tắt đột ngột
        private void OnDisable()
        {
            // Hủy trạng thái rơi để không làm kẹt activeDroppingCount
            if (isDropping || countedAsDropping)
            {
                SetDroppingState(false);
                dropCoroutine = null;
            }

            // Đảm bảo người chơi không bị khóa di chuyển vĩnh viễn
            UnlockLockedPlayerMovement();
        }

        // Dọn trạng thái và giải phóng các tài nguyên tạo động lúc chạy (material, texture, sprite, light) khi bị hủy
        private void OnDestroy()
        {
            // Reset cờ rơi và mở khóa người chơi
            SetDroppingState(false);
            UnlockLockedPlayerMovement();

            // Hủy material bụi tạo động (dùng Destroy khi Play, DestroyImmediate khi Edit)
            if (runtimeDustMaterial != null)
            {
                if (Application.isPlaying) Destroy(runtimeDustMaterial);
                else DestroyImmediate(runtimeDustMaterial);
                runtimeDustMaterial = null;
            }

            // Hủy texture bụi tạo động
            if (runtimeDustTexture != null)
            {
                if (Application.isPlaying) Destroy(runtimeDustTexture);
                else DestroyImmediate(runtimeDustTexture);
                runtimeDustTexture = null;
            }

            // Hủy sprite quầng sáng nến tạo động
            if (runtimeCandleGlowSprite != null)
            {
                if (Application.isPlaying) Destroy(runtimeCandleGlowSprite);
                else DestroyImmediate(runtimeCandleGlowSprite);
                runtimeCandleGlowSprite = null;
            }

            // Hủy texture quầng sáng nến tạo động
            if (runtimeCandleGlowTexture != null)
            {
                if (Application.isPlaying) Destroy(runtimeCandleGlowTexture);
                else DestroyImmediate(runtimeCandleGlowTexture);
                runtimeCandleGlowTexture = null;
            }

            // Hủy GameObject đèn Global 2D dự phòng nếu script tự sinh ra nó
            if (runtimeFallbackGlobalLight != null)
            {
                GameObject fallbackObj = runtimeFallbackGlobalLight.gameObject;
                if (Application.isPlaying) Destroy(fallbackObj);
                else DestroyImmediate(fallbackObj);
                runtimeFallbackGlobalLight = null;
            }
        }

        // Cập nhật hiệu ứng gợi ý cần gạt, đung đưa/ánh nến khi chờ và lắng nghe phím [E] mỗi khung hình
        private void Update()
        {
            // Khi đang chơi, liên tục làm mới hiệu ứng nhấp nháy gợi ý trên cần gạt
            if (Application.isPlaying)
            {
                RefreshLeverCueVisual();
            }

            // Nếu bẫy đã sập thì không xử lý hiệu ứng chờ hay tương tác nữa
            if (trapTriggered)
                return;

            // Khi đèn chùm chưa rơi và có visual, chạy hiệu ứng đung đưa và nến lập lòe
            if (!isDropping && HasVisualChandelier && Application.isPlaying)
            {
                UpdateIdleHangingEffects();
            }

            // Nếu đang mở hộp thoại/menu khóa input thì bỏ qua phím tương tác
            if (ModalInputLock.IsInputBlocked)
                return;

            // Kiểm tra người chơi vừa bấm phím [E] trong khung hình này hay không
            TryInteract(Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame);
        }

        // Kiểm tra một RoomZone có phải phòng Hầm Rượu (Wine Cellar) hay không
        private bool IsRoomWineCellar(RoomZone room)
        {
            // Phòng null chắc chắn không phải Hầm Rượu
            if (room == null)
                return false;
            // So sánh theo tham chiếu trực tiếp hoặc theo tên phòng có chứa từ khóa "wine"
            return room == wineCellarRoom ||
                   (!string.IsNullOrEmpty(room.roomName) &&
                    room.roomName.ToLowerInvariant().Contains("wine"));
        }

        // Lấy vị trí thế giới đại diện cho cần gạt (ưu tiên tay cầm, rồi vùng tương tác, cuối cùng là vị trí script)
        private Vector3 GetLeverWorldPosition()
        {
            if (leverHandle != null)
                return leverHandle.position;
            if (leverInteractionZone != null)
                return leverInteractionZone.transform.TransformPoint(leverInteractionZone.offset);
            return transform.position;
        }

        // Lấy vị trí thế giới tâm rơi của đèn chùm (ưu tiên điểm rơi, rồi vùng bẫy, rồi tâm phòng)
        private Vector3 GetTrapDropWorldPosition()
        {
            if (chandelierLandingPoint != null)
                return chandelierLandingPoint.position;
            if (maniacTrapZone != null)
                return maniacTrapZone.transform.TransformPoint(maniacTrapZone.offset);
            return wineCellarRoom != null ? (Vector3)wineCellarRoom.GetCenterPosition() : transform.position;
        }

        // Trả về true khi người chơi còn sống trong Hầm Rượu và đang đứng tại hoặc gần cần gạt.
        // Dùng bởi PlayerGunCombat để bấm [E] cạnh cần gạt KHÔNG BAO GIỜ vô tình bắn Kẻ Sát Nhân thay vì tương tác cần gạt
        // (ngay cả khi thiếu Chốt Khóa Mồi Bẫy hoặc đang chờ Kẻ Sát Nhân bước vào bẫy).
        public bool IsPlayerAtOrNearLever(PlayerRoomTracker player = null)
        {
            // Nếu bẫy đã kích hoạt hoặc đang rơi thì không coi là đang đứng chờ tương tác cần gạt
            if (trapTriggered || isDropping)
                return false;

            // Không xử lý khi ván đấu đã ở trạng thái GameOver hoặc Victory
            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
                return false;

            // Đảm bảo đã có tham chiếu phòng Hầm Rượu
            ResolveRoomReference();

            // Nếu chưa thiết lập vùng không gian thì dùng điều kiện kích hoạt thuần túy
            if (!HasSpatialSetup)
                return CanTriggerTrapNow(player);

            // Đồng bộ biến đổi vật lý 2D trước khi kiểm tra va chạm quanh cần gạt
            Physics2D.SyncTransforms();
            PlayerRoomTracker atLever = FindPlayerAtLever(player);
            if (atLever == null)
                return false;

            // Chỉ tính hợp lệ nếu người chơi chưa chết
            PlayerStats ps = atLever.GetComponent<PlayerStats>();
            return ps == null || !ps.IsDead;
        }

        // Kiểm tra thuần túy xem bẫy có thể kích hoạt ngay lúc này hay không (không gây tác dụng phụ).
        // Dùng để phân xử ưu tiên phím [E] giữa cần gạt và các sự kiện/vật thể trong Hầm Rượu.
        public bool CanTriggerTrapNow(PlayerRoomTracker player = null, MonsterStats targetManiac = null)
        {
            // Bẫy đã kích hoạt thì không thể kích hoạt lại
            if (trapTriggered)
                return false;

            // Bỏ qua nếu màn chơi đã kết thúc (thắng hoặc thua)
            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
                return false;

            // Đảm bảo tham chiếu phòng Hầm Rượu đã sẵn sàng
            ResolveRoomReference();

            // Tìm người chơi ở vùng cần gạt nếu có bố trí không gian; nếu không thì tìm người chơi bất kỳ
            if (HasSpatialSetup)
            {
                Physics2D.SyncTransforms();
                player = FindPlayerAtLever(player);
            }
            else if (player == null)
            {
                player = FindAnyObjectByType<PlayerRoomTracker>();
            }

            // Người chơi phải tồn tại và đang đứng trong Hầm Rượu
            if (player == null || !IsRoomWineCellar(player.CurrentRoom))
                return false;

            // Tìm Kẻ Sát Nhân đang đứng trong vùng đèn chùm (hoặc cùng phòng ở chế độ dự phòng)
            MonsterStats maniac = targetManiac;
            if (HasSpatialSetup)
            {
                maniac = FindManiacInTrap(targetManiac);
            }
            else if (maniac == null)
            {
                MonsterStats[] monsters = FindObjectsByType<MonsterStats>();
                foreach (var m in monsters)
                {
                    // Chọn Kẻ Sát Nhân còn sống đang ở cùng phòng với người chơi
                    if (m.Type == MonsterType.Maniac && m.Health > 0 && m.CurrentRoom == player.CurrentRoom)
                    {
                        maniac = m;
                        break;
                    }
                }
            }

            // Không có mục tiêu Kẻ Sát Nhân hợp lệ thì chưa thể sập bẫy
            if (maniac == null || maniac.Type != MonsterType.Maniac || maniac.Health <= 0)
                return false;

            // Người chơi đã chết thì không thể kéo cần gạt
            PlayerStats playerStats = player.GetComponent<PlayerStats>();
            if (playerStats != null && playerStats.IsDead)
                return false;

            // Cần tối thiểu Sức Mạnh >= 2 hoặc đang có Súng để cắt/bắn đứt dây xích đèn chùm
            bool hasMight = playerStats != null && playerStats.Might >= 2;
            InventoryManager inv = InventoryManager.Instance != null
                ? InventoryManager.Instance
                : FindAnyObjectByType<InventoryManager>();
            bool hasGun = inv != null && inv.HasGun;

            if (!hasMight && !hasGun)
                return false;

            // Cuối cùng kiểm tra đã có Chốt Khóa Mồi Bẫy (nếu đang trong kịch bản Kẻ Sát Nhân)
            return HasRequiredTrapPin();
        }

        // Kiểm tra kịch bản Ác Mộng hiện tại có phải kịch bản Kẻ Sát Nhân (Maniac) đã kích hoạt hay không
        private static bool IsManiacHauntActive()
        {
            return ScenarioManager.Instance != null &&
                   ScenarioManager.Instance.HauntTriggered &&
                   ScenarioManager.Instance.ActiveScenario == ScenarioType.Maniac;
        }

        // Kiểm tra kịch bản Ác Mộng hiện tại có phải kịch bản Bóng Ma (Ghost) đã kích hoạt hay không
        private static bool IsGhostHauntActive()
        {
            return ScenarioManager.Instance != null &&
                   ScenarioManager.Instance.HauntTriggered &&
                   ScenarioManager.Instance.ActiveScenario == ScenarioType.Ghost;
        }

        // Kiểm tra người chơi đã có Chốt Khóa Mồi Bẫy khi đang ở kịch bản Kẻ Sát Nhân (ngoài kịch bản này luôn trả về true)
        private static bool HasRequiredTrapPin()
        {
            if (IsManiacHauntActive())
            {
                return ScenarioManager.Instance.HasManiacTrapPin;
            }
            return true;
        }

        // Trả về true khi phím [E] nên được ưu tiên cho cần gạt Hầm Rượu thay vì bắn súng trong PlayerGunCombat:
        // - Luôn ưu tiên trong kịch bản Kẻ Sát Nhân (hoặc khi nhắm vào Kẻ Sát Nhân) lúc người chơi đứng cạnh cần gạt
        //   (kể cả khi thiếu chốt hoặc đang chờ Kẻ Sát Nhân bước vào bẫy), HOẶC
        // - Bất cứ khi nào CanTriggerTrapNow trả về true.
        // Trả về false trong kịch bản Bóng Ma đối đầu Ma/quái con để người chơi vẫn chiến đấu bình thường trong Hầm Rượu.
        public bool ShouldClaimInteractKeyOverCombat(PlayerRoomTracker player = null, MonsterStats targetMonster = null)
        {
            // Bẫy đã sập hoặc đang rơi thì nhường phím [E] cho hệ thống chiến đấu
            if (trapTriggered || isDropping)
                return false;

            // Nếu mục tiêu là Kẻ Sát Nhân và bẫy đủ điều kiện kích hoạt ngay thì ưu tiên kéo bẫy
            if (targetMonster != null && targetMonster.Type == MonsterType.Maniac && CanTriggerTrapNow(player, targetMonster))
                return true;

            // Nếu người chơi không đứng gần cần gạt thì không giành phím [E]
            if (!IsPlayerAtOrNearLever(player))
                return false;

            // Trong kịch bản Kẻ Sát Nhân luôn ưu tiên cần gạt khi đứng cạnh để hiện phản hồi rõ ràng
            if (IsManiacHauntActive())
                return true;

            // Nếu mục tiêu là Kẻ Sát Nhân ngay cạnh cần gạt thì vẫn ưu tiên bẫy
            if (targetMonster != null && targetMonster.Type == MonsterType.Maniac)
                return true;

            // Các trường hợp còn lại (vd: kịch bản Bóng Ma) nhường phím [E] cho chiến đấu
            return false;
        }

        // Xử lý khi người chơi nhấn phím tương tác [E] và tránh trùng sự kiện với vật phẩm nhặt cùng khung hình
        private void TryInteract(bool interactPressed)
        {
            // Chỉ xử lý khi bẫy có thiết lập vùng không gian và phím [E] vừa được nhấn
            if (!HasSpatialSetup || !interactPressed)
                return;

            // Chặn trùng khung hình: nếu rương/vật phẩm rơi hoặc Chốt Khóa Mồi Bẫy đã tiêu thụ [E] trong khung hình này thì bỏ qua
            if (Application.isPlaying &&
                (ItemPickup.LastCollectedFrame == Time.frameCount ||
                 TrapLockingPinPickup.LastCollectedFrame == Time.frameCount))
            {
                return;
            }

            // Gọi kiểm tra và thử kích hoạt bẫy
            CheckAndTriggerTrap();
        }

        // Khởi tạo hoặc tìm lại các đối tượng gợi ý trực quan của cần gạt: biểu tượng [E], quầng sáng và đèn 2D
        private void EnsureLeverCueVisuals()
        {
            // Chọn điểm neo ưu tiên là tay cầm cần gạt, nếu thiếu thì dùng vùng tương tác
            Transform anchor = leverHandle != null ? leverHandle : (leverInteractionZone != null ? leverInteractionZone.transform : null);
            if (anchor == null)
                return;

            // Lấy material unlit để biểu tượng gợi ý luôn nhìn rõ trong phòng tối
            Material unlitMat = PixelArtUIGenerator.GetUnlitSpriteMaterial();

            // Tạo hoặc tái sử dụng GameObject biểu tượng nút [E] nổi phía trên cần gạt
            if (leverBeaconObj == null)
            {
                Transform existing = anchor.Find("LeverInteractBeacon");
                if (existing != null)
                {
                    leverBeaconObj = existing.gameObject;
                }
                else
                {
                    leverBeaconObj = new GameObject("LeverInteractBeacon");
                    leverBeaconObj.transform.SetParent(anchor, false);
                    leverBeaconObj.transform.localPosition = new Vector3(0f, 0.92f, 0f);
                    leverBeaconObj.transform.localScale = new Vector3(0.68f, 0.68f, 1f);
                }

                // Gắn hoặc lấy SpriteRenderer và cấu hình sprite nút [E], material không chịu bóng, layer hiển thị phía trước
                leverBeaconRenderer = leverBeaconObj.GetComponent<SpriteRenderer>();
                if (leverBeaconRenderer == null)
                    leverBeaconRenderer = leverBeaconObj.AddComponent<SpriteRenderer>();
                leverBeaconRenderer.sprite = PixelArtUIGenerator.GetInteractKeyBadgeSprite();
                if (unlitMat != null)
                    leverBeaconRenderer.sharedMaterial = unlitMat;
                leverBeaconRenderer.sortingLayerName = "Foreground";
                leverBeaconRenderer.sortingOrder = 16;

                // Khóa biểu tượng luôn thẳng đứng theo trục thế giới kể cả khi mảnh phòng bị xoay
                UprightPropVisual upright = leverBeaconObj.GetComponent<UprightPropVisual>();
                if (upright == null)
                    upright = leverBeaconObj.AddComponent<UprightPropVisual>();
                upright.LockWorldUpright = true;
                upright.AlignUpright();
            }

            // Tạo hoặc tái sử dụng quầng sáng tròn mềm nằm phía sau cần gạt
            if (leverGlowHaloObj == null)
            {
                Transform existingHalo = anchor.Find("LeverCueGlowHalo");
                if (existingHalo != null)
                {
                    leverGlowHaloObj = existingHalo.gameObject;
                }
                else
                {
                    leverGlowHaloObj = new GameObject("LeverCueGlowHalo");
                    leverGlowHaloObj.transform.SetParent(anchor, false);
                    leverGlowHaloObj.transform.localPosition = Vector3.zero;
                    leverGlowHaloObj.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
                }

                // Thiết lập SpriteRenderer quầng sáng với material unlit nằm trên layer Props
                leverGlowHaloRenderer = leverGlowHaloObj.GetComponent<SpriteRenderer>();
                if (leverGlowHaloRenderer == null)
                    leverGlowHaloRenderer = leverGlowHaloObj.AddComponent<SpriteRenderer>();
                leverGlowHaloRenderer.sprite = PixelArtUIGenerator.GetSoftGlowHaloSprite();
                if (unlitMat != null)
                    leverGlowHaloRenderer.sharedMaterial = unlitMat;
                leverGlowHaloRenderer.sortingLayerName = "Props";
                leverGlowHaloRenderer.sortingOrder = 2;
            }

            // Tạo hoặc tái sử dụng đèn điểm Light2D chiếu sáng quanh cần gạt
            if (leverGlowLight == null)
            {
                Transform existingLight = anchor.Find("LeverCueLight2D");
                if (existingLight != null)
                {
                    leverGlowLight = existingLight.GetComponent<Light2D>();
                }
                else
                {
                    GameObject lightObj = new GameObject("LeverCueLight2D");
                    lightObj.transform.SetParent(anchor, false);
                    lightObj.transform.localPosition = Vector3.zero;
                    leverGlowLight = lightObj.AddComponent<Light2D>();
                    leverGlowLight.lightType = Light2D.LightType.Point;
                    leverGlowLight.pointLightInnerRadius = 0.25f;
                    leverGlowLight.pointLightOuterRadius = 2.6f;
                    leverGlowLight.falloffIntensity = 0.55f;
                }
                // Đảm bảo đèn tác động lên tất cả sorting layer
                PixelArtUIGenerator.ApplyAllSortingLayersToLight2D(leverGlowLight);
            }
        }

        // Cập nhật trạng thái hiệu ứng nhấp nháy, ánh sáng Light2D và biểu tượng [E] của cần gạt
        // giúp phân biệt rõ: bị khóa (thiếu chốt), sẵn sàng (chờ Kẻ Sát Nhân), kéo ngay, khám phá gần, và đã kích hoạt.
        public void RefreshLeverCueVisual(PlayerRoomTracker playerOverride = null, MonsterStats maniacOverride = null)
        {
            // Bỏ qua nếu cần gạt chưa có cả tay cầm lẫn vùng tương tác
            if (leverHandle == null && leverInteractionZone == null)
                return;

            // Đảm bảo các đối tượng hiệu ứng và tham chiếu cần thiết đã sẵn sàng
            EnsureLeverCueVisuals();
            ResolveLeverRenderer();
            ResolveRoomReference();

            // Lưu tham chiếu mảnh phòng cha nếu trước đó chưa lấy được
            if (parentRoomPiece == null)
                parentRoomPiece = GetComponentInParent<RoomPiece>();

            // Nếu phòng đang ở chế độ xem trước khi đặt mảnh phòng thì ẩn gợi ý cần gạt
            if (parentRoomPiece != null && parentRoomPiece.IsPreview)
            {
                CurrentLeverCueState = LeverCueState.Hidden;
                ApplyLeverCueVisual(LeverCueState.Hidden, 0f);
                return;
            }

            // Nếu bẫy đã kích hoạt thì chuyển sang trạng thái Triggered và tắt gợi ý
            if (trapTriggered)
            {
                CurrentLeverCueState = LeverCueState.Triggered;
                ApplyLeverCueVisual(LeverCueState.Triggered, 0f);
                return;
            }

            // Thu thập trạng thái kịch bản, chốt khóa bẫy, vị trí người chơi và Kẻ Sát Nhân
            bool isManiacHaunt = IsManiacHauntActive();
            bool hasPin = HasRequiredTrapPin();
            PlayerRoomTracker player = playerOverride != null ? playerOverride : FindAnyObjectByType<PlayerRoomTracker>();
            bool playerNear = player != null && IsPlayerAtOrNearLever(player);
            MonsterStats maniacInTrap = HasSpatialSetup ? FindManiacInTrap(maniacOverride) : maniacOverride;

            // Chế độ dự phòng khi thiếu bố trí không gian: dò Kẻ Sát Nhân đang cùng phòng Hầm Rượu với người chơi
            if (maniacInTrap == null && !HasSpatialSetup && player != null && IsRoomWineCellar(player.CurrentRoom))
            {
                foreach (var m in FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude))
                {
                    if (m != null && m.Type == MonsterType.Maniac && m.Health > 0 && IsRoomWineCellar(m.CurrentRoom))
                    {
                        maniacInTrap = m;
                        break;
                    }
                }
            }

            // Chọn trạng thái gợi ý phù hợp theo thứ tự ưu tiên
            LeverCueState nextState;
            if (isManiacHaunt)
            {
                // Chưa có Chốt Khóa Mồi Bẫy thì báo màu cam đỏ
                if (!hasPin)
                {
                    nextState = LeverCueState.LockedNeedsPin;
                }
                // Đã có chốt và Kẻ Sát Nhân đứng dưới đèn chùm thì báo xanh lá (kéo ngay)
                else if (maniacInTrap != null && maniacInTrap.Type == MonsterType.Maniac && maniacInTrap.Health > 0)
                {
                    nextState = LeverCueState.ReadyToPullNow;
                }
                // Đã có chốt nhưng đang chờ Kẻ Sát Nhân đi vào bẫy thì báo vàng ấm
                else
                {
                    nextState = LeverCueState.ArmedWaitingForManiac;
                }
            }
            else if (maniacInTrap != null && maniacInTrap.Type == MonsterType.Maniac && maniacInTrap.Health > 0)
            {
                // Trường hợp kiểm thử/debug ngoài kịch bản nhưng Kẻ Sát Nhân đã đứng sẵn dưới đèn chùm
                nextState = LeverCueState.ReadyToPullNow;
            }
            else if (IsGhostHauntActive())
            {
                // Trong kịch bản Bóng Ma, cần gạt đèn chùm không phải mục tiêu; ẩn gợi ý để tránh gây hiểu nhầm khi giao tranh
                nextState = LeverCueState.Hidden;
            }
            else if (playerNear)
            {
                // Giai đoạn khám phá bình thường: chỉ hiện nhẹ khi người chơi đứng gần
                nextState = LeverCueState.IdleExploration;
            }
            else
            {
                // Không có điều kiện phù hợp thì ẩn gợi ý
                nextState = LeverCueState.Hidden;
            }

            // Lưu trạng thái hiện tại và cập nhật hình ảnh nhấp nháy theo thời gian thực
            CurrentLeverCueState = nextState;
            ApplyLeverCueVisual(nextState, Application.isPlaying ? Time.time : 0f);
        }

        // Áp dụng thông số màu sắc, kích thước, dao động nhấp nháy và ánh sáng theo từng trạng thái LeverCueState
        private void ApplyLeverCueVisual(LeverCueState state, float time)
        {
            // Xác định trạng thái này có cần hiển thị biểu tượng gợi ý và ánh sáng hay không
            bool showBeacon = state == LeverCueState.IdleExploration ||
                              state == LeverCueState.LockedNeedsPin ||
                              state == LeverCueState.ArmedWaitingForManiac ||
                              state == LeverCueState.ReadyToPullNow;

            // Nếu không hiển thị thì tắt toàn bộ beacon, quầng sáng, đèn và trả màu gốc cho cần gạt
            if (!showBeacon)
            {
                if (leverBeaconObj != null) leverBeaconObj.SetActive(false);
                if (leverGlowHaloObj != null) leverGlowHaloObj.SetActive(false);
                if (leverGlowLight != null) leverGlowLight.enabled = false;
                if (leverRenderer != null && initialLeverColorCached)
                {
                    float a = leverRenderer.color.a;
                    leverRenderer.color = new Color(initialLeverColor.r, initialLeverColor.g, initialLeverColor.b, a);
                }
                return;
            }

            // Khai báo bộ tham số hiệu ứng nhấp nháy cho từng trạng thái
            float pulseSpeed;
            Color badgeColor;
            Color highlightColor;
            Color glowColor;
            float baseScale;
            float bobAmp;
            float minLight;
            float maxLight;
            float haloBaseScale;
            float haloMaxAlpha;

            // Chọn bảng màu, tốc độ đập và cường độ sáng tương ứng với trạng thái cần gạt
            switch (state)
            {
                case LeverCueState.ReadyToPullNow:
                    pulseSpeed = 7.2f;
                    badgeColor = new Color(0.32f, 1.00f, 0.52f, 1.0f);   // Xanh ngọc sáng: KÉO NGAY!
                    highlightColor = new Color(0.45f, 1.00f, 0.58f, 1.0f);
                    glowColor = new Color(0.28f, 1.00f, 0.48f, 1.0f);
                    baseScale = 0.82f;
                    bobAmp = 0.22f;
                    minLight = 1.25f;
                    maxLight = 2.25f;
                    haloBaseScale = 1.85f;
                    haloMaxAlpha = 0.72f;
                    break;

                case LeverCueState.ArmedWaitingForManiac:
                    pulseSpeed = 4.4f;
                    badgeColor = new Color(1.00f, 0.88f, 0.34f, 1.0f);   // Vàng ấm: Bẫy đã lắp chốt, đang chờ mục tiêu!
                    highlightColor = new Color(1.00f, 0.86f, 0.42f, 1.0f);
                    glowColor = new Color(1.00f, 0.80f, 0.26f, 1.0f);
                    baseScale = 0.70f;
                    bobAmp = 0.16f;
                    minLight = 0.85f;
                    maxLight = 1.45f;
                    haloBaseScale = 1.50f;
                    haloMaxAlpha = 0.55f;
                    break;

                case LeverCueState.LockedNeedsPin:
                    pulseSpeed = 3.4f;
                    badgeColor = new Color(1.00f, 0.48f, 0.28f, 0.96f);  // Cam đỏ cảnh báo: Thiếu Chốt Khóa Mồi Bẫy!
                    highlightColor = new Color(1.00f, 0.52f, 0.35f, 1.0f);
                    glowColor = new Color(1.00f, 0.38f, 0.20f, 1.0f);
                    baseScale = 0.66f;
                    bobAmp = 0.12f;
                    minLight = 0.65f;
                    maxLight = 1.15f;
                    haloBaseScale = 1.40f;
                    haloMaxAlpha = 0.52f;
                    break;

                default: // Khám phá bình thường khi người chơi đứng gần
                    pulseSpeed = 3.0f;
                    badgeColor = new Color(0.95f, 0.88f, 0.68f, 0.88f);  // Nút [E] màu giấy cũ ánh hổ phách dịu
                    highlightColor = new Color(1.00f, 0.92f, 0.68f, 1.0f);
                    glowColor = new Color(1.00f, 0.82f, 0.46f, 1.0f);
                    baseScale = 0.62f;
                    bobAmp = 0.10f;
                    minLight = 0.45f;
                    maxLight = 0.85f;
                    haloBaseScale = 1.25f;
                    haloMaxAlpha = 0.38f;
                    break;
            }

            // Tính nhịp sóng sin chuẩn hóa từ 0 đến 1 để tạo hiệu ứng nhấp nháy mượt
            float pulse = 0.5f + 0.5f * Mathf.Sin(time * pulseSpeed);

            // Cập nhật vị trí nhún lên xuống, tỉ lệ phóng to/thu nhỏ và độ mờ của biểu tượng nút [E]
            if (leverBeaconObj != null)
            {
                leverBeaconObj.SetActive(true);
                leverBeaconObj.transform.localPosition = new Vector3(0f, 0.92f + pulse * bobAmp, 0f);
                float sc = baseScale * Mathf.Lerp(0.94f, 1.12f, pulse);
                leverBeaconObj.transform.localScale = new Vector3(sc, sc, 1f);
                if (leverBeaconRenderer != null)
                {
                    Color c = badgeColor;
                    c.a = Mathf.Lerp(badgeColor.a * 0.78f, 1.0f, pulse);
                    leverBeaconRenderer.color = c;
                }
            }

            // Cập nhật tỉ lệ nở/co và độ trong suốt của quầng sáng nền quanh cần gạt
            if (leverGlowHaloObj != null)
            {
                leverGlowHaloObj.SetActive(true);
                float haloScale = haloBaseScale * Mathf.Lerp(0.88f, 1.18f, pulse);
                leverGlowHaloObj.transform.localScale = new Vector3(haloScale, haloScale, 1f);
                if (leverGlowHaloRenderer != null)
                {
                    Color hc = glowColor;
                    hc.a = Mathf.Lerp(haloMaxAlpha * 0.45f, haloMaxAlpha, pulse);
                    leverGlowHaloRenderer.color = hc;
                }
            }

            // Bật đèn Light2D tại cần gạt và nội suy cường độ theo nhịp nhấp nháy
            if (leverGlowLight != null)
            {
                leverGlowLight.enabled = true;
                leverGlowLight.color = glowColor;
                leverGlowLight.intensity = Mathf.Lerp(minLight, maxLight, pulse);
            }

            // Pha màu sáng nhấn lên sprite cần gạt (mạnh hơn khi ở trạng thái ReadyToPullNow)
            if (leverRenderer != null && initialLeverColorCached)
            {
                float tintStrength = state == LeverCueState.ReadyToPullNow ? 0.72f : 0.48f;
                Color blended = Color.Lerp(initialLeverColor, highlightColor, pulse * tintStrength);
                blended.a = leverRenderer.color.a;
                leverRenderer.color = blended;
            }
        }

        // Cập nhật hiệu ứng đèn chùm đung đưa nhẹ và ánh nến lập lòe trong lúc chờ kích hoạt bẫy
        private void UpdateIdleHangingEffects()
        {
            // Lắc nhẹ góc Z của đèn chùm theo hàm sin nếu tính năng đung đưa đang bật
            if (enableIdleSway && chandelierTransform != null)
            {
                float swayAngle = Mathf.Sin(Time.time * swaySpeed) * swayAmplitudeDegrees;
                chandelierTransform.localRotation = initialLocalRotation * Quaternion.Euler(0f, 0f, swayAngle);
            }

            // Tạo hiệu ứng lập lòe tự nhiên bằng cách cộng hai sóng sin khác tần số
            if (enableCandleFlicker)
            {
                float flicker = Mathf.Sin(Time.time * flickerSpeed) * flickerIntensityDelta
                              + Mathf.Sin(Time.time * (flickerSpeed * 1.73f)) * (flickerIntensityDelta * 0.5f);

                // Cập nhật cường độ đèn nến 2D (giữ tối thiểu 0.1 để không tắt hẳn)
                if (candleLight != null && candleLight.enabled)
                {
                    candleLight.intensity = Mathf.Max(0.1f, initialCandleIntensity + flicker);
                }

                // Đồng bộ tỉ lệ và độ mờ của quầng sáng nến theo nhịp lập lòe
                if (candleGlowRenderer != null && candleGlowRenderer.enabled)
                {
                    float scalePulse = 1f + flicker * 0.35f;
                    candleGlowRenderer.transform.localScale = initialCandleGlowScale * scalePulse;
                    Color glowCol = candleGlowBaseColor;
                    glowCol.a = Mathf.Clamp01(candleGlowBaseColor.a + flicker * 0.35f);
                    candleGlowRenderer.color = glowCol;
                }
            }
        }

        // Hàm công khai thử kích hoạt bẫy đèn chùm kèm hoạt ảnh rơi bình thường
        public bool CheckAndTriggerTrap(PlayerRoomTracker player = null, MonsterStats targetManiac = null)
        {
            return TryTriggerTrap(player, targetManiac, immediateImpact: false);
        }

        // Hàm công khai thử kích hoạt bẫy đèn chùm và cho va chạm ngay lập tức (thường dùng cho unit test)
        public bool CheckAndTriggerTrapImmediate(PlayerRoomTracker player = null, MonsterStats targetManiac = null)
        {
            return TryTriggerTrap(player, targetManiac, immediateImpact: true);
        }

        private bool TryTriggerTrap(PlayerRoomTracker player, MonsterStats targetManiac, bool immediateImpact) // Hàm thử kích hoạt bẫy đèn chùm Hầm Rượu hạ Boss Maniac nếu đủ điều kiện
        {
            if (trapTriggered) // Kiểm tra xem bẫy đèn chùm đã từng bị sập trước đó hay chưa
                return false; // Trả về false vì bẫy chỉ kích hoạt được duy nhất một lần trong ván

            if (GameManager.Instance != null && // Kiểm tra GameManager tồn tại và ván đấu đã bước sang trạng thái kết thúc
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver || // bao gồm trường hợp ván đấu đang ở pha GameOver (người chơi thua)
                 GameManager.Instance.CurrentPhase == GamePhase.Victory)) // hoặc trường hợp ván đấu đã đạt pha Victory (người chơi chiến thắng)
            {
                return false; // Không kích hoạt bẫy nữa vì màn chơi đã ngã ngũ
            }

            ResolveRoomReference(); // Tự tìm và gắn tham chiếu tới phòng Wine Cellar nếu đang bị thiếu

            if (HasSpatialSetup) // Kiểm tra bẫy đã có vùng va chạm và bố trí không gian vật lý chưa
            {
                // Đồng bộ biến đổi vật lý 2D rồi kiểm tra người chơi có đứng ở cần gạt không
                Physics2D.SyncTransforms();
                player = FindPlayerAtLever(player);
            }
            else if (player == null)
            {
                // Trường hợp không có vùng va chạm: tự tìm người chơi đầu tiên trong scene
                player = FindAnyObjectByType<PlayerRoomTracker>();
            }

            // Không kích hoạt nếu không tìm thấy người chơi hoặc người chơi không ở trong Hầm Rượu
            if (player == null || !IsRoomWineCellar(player.CurrentRoom))
                return false;

            // Không cho phép người chơi đã tử vong kéo cần gạt
            PlayerStats playerStats = player.GetComponent<PlayerStats>();
            if (playerStats != null && playerStats.IsDead)
            {
                return false;
            }

            // 0. Nếu trong Hầm Rượu có vật phẩm ItemPickup chưa nhặt nằm trong tầm và GẦN người chơi hơn cần gạt
            //    (vd: đồ rơi gần giữa-phải phòng), nhường phím [E] cho ItemPickup khi bẫy chưa sẵn sàng đè Kẻ Sát Nhân.
            if (HasSpatialSetup && !CanTriggerTrapNow(player, targetManiac) && IsCloserActivePickupBlockingLever(player))
            {
                return false;
            }

            // 1. Kiểm tra Chốt Khóa Mồi Bẫy TRƯỚC TIÊN trong kịch bản Kẻ Sát Nhân để nhấn [E] ở cần gạt
            //    LUÔN phản hồi ngay lập tức ngay cả khi Kẻ Sát Nhân chưa bước vào dưới đèn chùm!
            if (!HasRequiredTrapPin())
            {
                // Ghi nhận khung hình đã tương tác, phát tiếng cần gạt kẹt và cảnh báo vị trí Chốt Khóa
                if (Application.isPlaying) LastInteractedFrame = Time.frameCount;
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Trap_LeverLocked);
                string pinRoomVn = ScenarioManager.Instance != null ? ScenarioManager.Instance.ManiacTrapPinRoomNameVn : "Kho Vũ Khí / Nhà Bếp";
                string pinWarn = $"Cần gạt bị kẹt! Hãy tìm Chốt Khóa Mồi Bẫy đang nhấp nháy tại phòng {pinRoomVn} trước!";
                LastInteractionFeedback = pinWarn;
                Debug.LogWarning($"[WineCellarTrap] {pinWarn}");
                // Hiện toast nhắc nhở trên giao diện nếu có UIManager
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowLoreToast("THIẾU CHỐT KHÓA MỒI BẪY", pinWarn, 4.2f);
                }
                return false;
            }

            // 2. Kiểm tra Kẻ Sát Nhân có đang ở trong vùng rơi của đèn chùm hay không
            MonsterStats maniac = targetManiac;
            if (HasSpatialSetup)
            {
                // Quét vùng va chạm/bán kính rơi để tìm đúng Kẻ Sát Nhân dưới đèn chùm
                maniac = FindManiacInTrap(targetManiac);
            }
            else if (maniac == null)
            {
                // Fallback khi thiếu vùng không gian: duyệt danh sách quái tìm Kẻ Sát Nhân cùng phòng
                MonsterStats[] monsters = FindObjectsByType<MonsterStats>();
                foreach (var m in monsters)
                {
                    if (m.Type == MonsterType.Maniac && m.Health > 0 && m.CurrentRoom == player.CurrentRoom)
                    {
                        maniac = m;
                        break;
                    }
                }
            }

            // Nếu chưa có Kẻ Sát Nhân hợp lệ đứng dưới đèn chùm thì hiện thông báo hướng dẫn phù hợp
            if (maniac == null || maniac.Type != MonsterType.Maniac || maniac.Health <= 0)
            {
                if (IsManiacHauntActive())
                {
                    // Kịch bản Kẻ Sát Nhân: nhắc người chơi nhử mục tiêu vào giữa phòng dưới đèn chùm
                    if (Application.isPlaying) LastInteractedFrame = Time.frameCount;
                    string waitMsg = "Cần gạt đã lắp chốt! Hãy nhử Kẻ Sát Nhân vào giữa Hầm Rượu (ngay dưới Đèn Chùm Sắt) rồi nhấn [E] kéo cần gạt!";
                    LastInteractionFeedback = waitMsg;
                    Debug.Log($"[WineCellarTrap] {waitMsg}");
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.ShowLoreToast("CHƯA CÓ MỤC TIÊU DƯỚI ĐÈN CHÙM", waitMsg, 4.0f);
                    }
                }
                else if (HasSpatialSetup && !IsGhostHauntActive() && !HasEngageableNonManiacInRoom(player.CurrentRoom) &&
                         !IsCloserActiveRoomEventBlockingExplorationHint(player))
                {
                    // Giai đoạn khám phá bình thường: giới thiệu chức năng bẫy nếu không vướng quái hay sự kiện phòng gần hơn
                    if (Application.isPlaying) LastInteractedFrame = Time.frameCount;
                    string exploreMsg = "Cơ quan thả chiếc đèn chùm sắt khổng lồ giữa Hầm Rượu. Dùng để tiêu diệt Kẻ Sát Nhân khi Ác Mộng bắt đầu!";
                    LastInteractionFeedback = exploreMsg;
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.ShowLoreToast("CẦN GẠT ĐÈN CHÙM SẮT", exploreMsg, 3.8f);
                    }
                }
                return false;
            }

            // 3. Kiểm tra điều kiện lực kéo: Sức Mạnh >= 2 HOẶC có Súng (để cắt/bắn đứt dây cáp đèn chùm)
            bool hasMight = playerStats != null && playerStats.Might >= 2;
            InventoryManager inv = InventoryManager.Instance != null
                ? InventoryManager.Instance
                : FindAnyObjectByType<InventoryManager>();
            bool hasGun = inv != null && inv.HasGun;

            // Nếu không đủ cả Sức Mạnh lẫn Súng thì từ chối kích hoạt và báo cảnh báo
            if (!hasMight && !hasGun)
            {
                if (Application.isPlaying) LastInteractedFrame = Time.frameCount;
                string weakMsg = "Bạn cần ít nhất 2 Sức Mạnh hoặc Súng để kéo đứt dây xích đèn chùm sắt!";
                LastInteractionFeedback = weakMsg;
                Debug.LogWarning("[WineCellarTrap] You lack the strength (Might < 2) and have no gun to sever the heavy chandelier cable!");
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowLoreToast("KHÔNG ĐỦ LỰC KÉO CẦN GẠT", weakMsg, 4.0f);
                }
                return false;
            }

            // Đảm bảo tham chiếu hình ảnh đèn chùm và trạng thái gốc đã sẵn sàng trước khi thả rơi
            ResolveVisualReferences();
            if (!initialStateCached)
            {
                CacheInitialVisualState();
            }

            // Kích hoạt bẫy đèn chùm!
            if (Application.isPlaying) LastInteractedFrame = Time.frameCount;
            trapTriggered = true;
            LastInteractionFeedback = trapSuccessMessage;
            // Tắt gợi ý nhấp nháy của cần gạt sau khi đã kéo
            RefreshLeverCueVisual(player, maniac);
            // Phát âm thanh gạt cần và tiếng đèn chùm rơi (nếu có chạy hoạt ảnh rơi)
            HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Trap_LeverPull);
            if (!immediateImpact)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Chandelier_Fall);

            // Chạy hoạt ảnh gạt cần bằng mảng sprite nếu có; nếu không thì xoay tay cầm cần gạt -70 độ
            if (HasLeverFrames)
            {
                if (!immediateImpact && Application.isPlaying && gameObject.activeInHierarchy)
                {
                    // Ngắt coroutine hoạt ảnh cũ (nếu còn) rồi phát lại từ đầu
                    if (leverAnimCoroutine != null)
                        StopCoroutine(leverAnimCoroutine);
                    leverAnimCoroutine = StartCoroutine(PlayLeverPullRoutine());
                }
                else
                {
                    // Khi va chạm tức thì hoặc không Play mode thì nhảy thẳng tới khung hình cuối
                    ApplyLeverFrame(leverFrames.Length - 1);
                }
            }
            else if (leverHandle != null)
            {
                leverHandle.localRotation = readyLeverRotation * Quaternion.Euler(0f, 0f, -70f);
            }
            Debug.LogWarning($"[WineCellarTrap] CHANDELIER DROPPED! {trapSuccessMessage}");

            // Quyết định chạy hoạt ảnh rơi dần hay áp dụng va chạm nghiền nát ngay lập tức
            bool shouldAnimate = !immediateImpact &&
                                 Application.isPlaying &&
                                 gameObject.activeInHierarchy &&
                                 HasVisualChandelier &&
                                 dropDuration > 0f;

            if (shouldAnimate)
            {
                // Bắt đầu coroutine thả đèn chùm rơi theo gia tốc trọng lực
                dropCoroutine = StartCoroutine(PlayDropAndCrushRoutine(maniac, player));
            }
            else
            {
                // Hoàn tất va chạm ngay (khi immediateImpact = true hoặc thiếu visual)
                CompleteImpact(maniac);
            }

            return true;
        }

        // Kiểm tra trong mảnh phòng Hầm Rượu có sự kiện tương tác đang nhấp nháy nằm gần người chơi hơn cần gạt hay không
        private bool IsCloserActiveRoomEventBlockingExplorationHint(PlayerRoomTracker player)
        {
            // Không có người chơi hoặc không có RoomEventManager thì không bị chặn
            if (player == null || RoomEventManager.Instance == null)
                return false;

            // Lấy mảnh phòng chứa bẫy đèn chùm
            RoomPiece piece = parentRoomPiece != null ? parentRoomPiece : GetComponentInParent<RoomPiece>();
            if (piece == null)
                return false;

            // Tìm sự kiện phòng con đang bật nhấp nháy chờ tương tác
            RoomEventInteractable evt = piece.GetComponentInChildren<RoomEventInteractable>(true);
            if (evt == null || !evt.IsBlinkingActive)
                return false;

            // Chỉ chặn gợi ý khám phá của cần gạt nếu người chơi đứng trong tầm sự kiện và gần sự kiện hơn cần gạt
            float distToEvt = Vector2.Distance(player.transform.position, evt.transform.position);
            float distToLever = Vector2.Distance(player.transform.position, GetLeverWorldPosition());
            return distToEvt <= evt.InteractRadius && distToEvt < distToLever;
        }

        // Kiểm tra có vật phẩm nhặt (ItemPickup hoặc Chốt Khóa Mồi Bẫy) nằm trong tầm nhặt và gần người chơi hơn cần gạt không
        private bool IsCloserActivePickupBlockingLever(PlayerRoomTracker player)
        {
            // Không có người chơi thì không thể tính khoảng cách
            if (player == null)
                return false;

            // Tính khoảng cách từ người chơi tới cần gạt làm mốc so sánh
            float distToLever = Vector2.Distance(player.transform.position, GetLeverWorldPosition());
            // Quét toàn bộ ItemPickup đang hoạt động trong scene
            ItemPickup[] pickups = FindObjectsByType<ItemPickup>(FindObjectsInactive.Exclude);
            for (int i = 0; i < pickups.Length; i++)
            {
                ItemPickup p = pickups[i];
                // Nếu vật phẩm trong tầm nhặt và gần hơn cần gạt thì nhường phím [E] cho vật phẩm
                if (p != null && p.IsPlayerInPickupRange(player))
                {
                    float distToItem = Vector2.Distance(player.transform.position, p.transform.position);
                    if (distToItem < distToLever)
                        return true;
                }
            }

            // Quét toàn bộ Chốt Khóa Mồi Bẫy đang hoạt động trong scene
            TrapLockingPinPickup[] pins = FindObjectsByType<TrapLockingPinPickup>(FindObjectsInactive.Exclude);
            for (int i = 0; i < pins.Length; i++)
            {
                TrapLockingPinPickup pin = pins[i];
                // Nếu chốt khóa trong tầm nhặt và gần hơn cần gạt thì nhường phím [E] cho chốt khóa
                if (pin != null && pin.IsPlayerInPickupRange(player))
                {
                    float distToPin = Vector2.Distance(player.transform.position, pin.transform.position);
                    if (distToPin < distToLever)
                        return true;
                }
            }

            // Không có vật phẩm nào gần hơn cần gạt
            return false;
        }

        // Kiểm tra trong phòng hiện có quái vật khác Kẻ Sát Nhân mà người chơi có thể giao chiến (Ma hoặc quái thường khi có súng)
        private static bool HasEngageableNonManiacInRoom(RoomZone room)
        {
            // Phòng null thì không có quái nào
            if (room == null)
                return false;

            // Quái thường (không phải Ma/Kẻ Sát Nhân) chỉ giao chiến được khi người chơi có súng
            bool hasGun = InventoryManager.Instance != null && InventoryManager.Instance.HasGun;
            MonsterStats[] monsters = FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude);
            for (int i = 0; i < monsters.Length; i++)
            {
                MonsterStats m = monsters[i];
                // Trả về true ngay khi gặp mục tiêu còn sống cùng phòng có thể đánh/bắn
                if (m != null && m.Health > 0 && m.CurrentRoom == room && m.Type != MonsterType.Maniac &&
                    (m.Type == MonsterType.Ghost || hasGun))
                {
                    return true;
                }
            }
            return false;
        }

        // Đọc toàn bộ collider nằm trong một vùng BoxCollider2D (kể cả trigger) vào bộ đệm zoneHits
        private void ReadZone(BoxCollider2D zone)
        {
            // Xóa kết quả quét cũ trước khi kiểm tra vùng mới
            zoneHits.Clear();
            // Bỏ qua nếu vùng null hoặc đang tắt
            if (zone == null || !zone.isActiveAndEnabled)
                return;

            // Quy đổi kích thước vùng theo tỉ lệ tuyệt đối lossyScale để OverlapBox chính xác cả khi cha bị scale
            Transform zoneTransform = zone.transform;
            Vector2 scale = zoneTransform.lossyScale;
            Vector2 size = Vector2.Scale(zone.size, new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
            // Cho phép bắt cả trigger collider khi quét vật lý 2D
            ContactFilter2D filter = new ContactFilter2D { useTriggers = true };
            Physics2D.OverlapBox(zoneTransform.TransformPoint(zone.offset), size,
                zoneTransform.eulerAngles.z, filter, zoneHits);
        }

        // Tìm người chơi đang đứng trong vùng cần gạt (hoặc nằm trong bán kính dự phòng quanh cần gạt)
        private PlayerRoomTracker FindPlayerAtLever(PlayerRoomTracker requiredPlayer)
        {
            // Ưu tiên kiểm tra va chạm trực tiếp trong BoxCollider2D leverInteractionZone
            ReadZone(leverInteractionZone);
            foreach (Collider2D hit in zoneHits)
            {
                PlayerRoomTracker candidate = hit.GetComponentInParent<PlayerRoomTracker>();
                // Khớp đúng người chơi yêu cầu (nếu có) và đang đứng trong phòng Hầm Rượu
                if (candidate != null && (requiredPlayer == null || requiredPlayer == candidate) &&
                    IsRoomWineCellar(candidate.CurrentRoom))
                {
                    return candidate;
                }
            }

            // Cơ chế dự phòng theo bán kính quanh vị trí cần gạt để khi người chơi đứng sát cần gạt trên tường
            // vẫn tương tác ổn định ngay cả khi collider hơi lệch ra ngoài BoxCollider2D 2x2.
            PlayerRoomTracker fallback = requiredPlayer != null ? requiredPlayer : FindAnyObjectByType<PlayerRoomTracker>();
            if (fallback != null && fallback.isActiveAndEnabled && IsRoomWineCellar(fallback.CurrentRoom))
            {
                float dist = Vector2.Distance(fallback.transform.position, GetLeverWorldPosition());
                if (dist <= leverInteractRadius)
                {
                    return fallback;
                }
            }

            // Không tìm thấy người chơi ở gần cần gạt
            return null;
        }

        // Tìm Kẻ Sát Nhân còn sống đang đứng trong vùng đèn chùm rơi (hoặc trong bán kính dự phòng quanh tâm rơi)
        private MonsterStats FindManiacInTrap(MonsterStats requiredTarget = null)
        {
            // Ưu tiên kiểm tra va chạm vật lý trong vùng maniacTrapZone
            ReadZone(maniacTrapZone);
            foreach (Collider2D hit in zoneHits)
            {
                MonsterStats monster = hit.GetComponentInParent<MonsterStats>();
                // Chỉ nhận Kẻ Sát Nhân còn máu và khớp requiredTarget (nếu được truyền vào)
                if (monster != null && monster.Type == MonsterType.Maniac && monster.Health > 0 &&
                    (requiredTarget == null || requiredTarget == monster))
                {
                    return monster;
                }
            }

            // Cơ chế dự phòng theo bán kính quanh điểm rơi đèn chùm để Kẻ Sát Nhân đứng giữa phòng dưới đèn chùm
            // luôn được nhận diện kể cả khi OverlapBox bỏ sót hoặc collider tạm tắt.
            Vector3 dropCenter = GetTrapDropWorldPosition();
            if (requiredTarget != null)
            {
                // Khi đã chỉ định sẵn mục tiêu thì chỉ kiểm tra khoảng cách của đúng mục tiêu đó
                if (requiredTarget.Type == MonsterType.Maniac && requiredTarget.Health > 0 &&
                    IsRoomWineCellar(requiredTarget.CurrentRoom) &&
                    Vector2.Distance(requiredTarget.transform.position, dropCenter) <= maniacDropFallbackRadius)
                {
                    return requiredTarget;
                }
                return null;
            }

            // Khi không chỉ định mục tiêu, duyệt toàn bộ quái đang bật trong scene
            MonsterStats[] monsters = FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude);
            foreach (MonsterStats m in monsters)
            {
                // Chọn Kẻ Sát Nhân còn sống đang trong Hầm Rượu và nằm trong bán kính dưới đèn chùm
                if (m != null && m.Type == MonsterType.Maniac && m.Health > 0 &&
                    IsRoomWineCellar(m.CurrentRoom) &&
                    Vector2.Distance(m.transform.position, dropCenter) <= maniacDropFallbackRadius)
                {
                    return m;
                }
            }

            // Không có Kẻ Sát Nhân nào trong vùng bẫy
            return null;
        }

        // Đặt lại bẫy đèn chùm về trạng thái ban đầu chưa kích hoạt (hỗ trợ chơi lại hoặc kiểm thử)
        public void ResetTrap()
        {
            // Hủy coroutine đèn chùm rơi nếu đang chạy dở
            if (dropCoroutine != null)
            {
                StopCoroutine(dropCoroutine);
                dropCoroutine = null;
            }

            // Hủy coroutine hoạt ảnh gạt cần nếu đang chạy dở
            if (leverAnimCoroutine != null)
            {
                StopCoroutine(leverAnimCoroutine);
                leverAnimCoroutine = null;
            }
            // Đặt lại các cờ trạng thái, bộ đếm rơi và chuỗi phản hồi gần nhất
            SetDroppingState(false);
            trapTriggered = false;
            LastInteractionFeedback = "";
            // Đưa cần gạt về sprite khung đầu tiên hoặc góc xoay ban đầu
            if (HasLeverFrames)
            {
                ApplyLeverFrame(0);
            }
            else if (leverHandle != null)
            {
                leverHandle.localRotation = readyLeverRotation;
            }
            // Mở khóa di chuyển của người chơi nếu còn đang bị bẫy giữ
            UnlockLockedPlayerMovement();

            // Nếu chưa lưu trạng thái gốc của visual thì tìm tham chiếu và lưu ngay bây giờ
            if (!initialStateCached)
            {
                ResolveVisualReferences();
                CacheInitialVisualState();
            }

            // Khôi phục hình ảnh đèn chùm nguyên vẹn và làm mới gợi ý cần gạt
            ApplyNormalVisualState();
            RefreshLeverCueVisual();
        }

        // Coroutine khóa tạm người chơi, thả đèn chùm rơi tăng tốc theo trọng lực rồi hoàn tất pha nghiền nát
        private IEnumerator PlayDropAndCrushRoutine(MonsterStats maniac, PlayerRoomTracker player)
        {
            // Tăng bộ đếm bẫy đang rơi để các hệ thống khác biết đang diễn ra hoạt cảnh
            SetDroppingState(true);

            // Tìm PlayerMovement và khóa di chuyển trong lúc đèn chùm rơi để tránh trượt khỏi cảnh va chạm
            PlayerMovement playerMovement = player != null
                ? player.GetComponent<PlayerMovement>()
                : FindAnyObjectByType<PlayerMovement>();

            if (playerMovement != null && !playerMovement.IsMovementLocked)
            {
                playerMovement.SetMovementLocked(true);
                lockedPlayerMovement = true;
                lockedMovementComponent = playerMovement;
            }

            // Tự tạo hệ hạt bụi nếu chưa có và đã bật cờ autoCreateDustParticles
            if (dustParticles == null && autoCreateDustParticles && HasVisualChandelier)
            {
                dustParticles = CreateDefaultDustParticles();
            }

            // Tính vị trí bắt đầu rơi và vị trí chạm đất mục tiêu
            Vector3 currentWorldPos = chandelierTransform != null ? chandelierTransform.position : transform.position;
            Vector3 targetWorldPos = ResolveImpactWorldPosition(maniac, currentWorldPos);
            Vector3 startWorldPos = currentWorldPos;

            // Đưa góc xoay đèn chùm về vị trí chuẩn trước khi rơi thẳng xuống
            if (chandelierTransform != null)
            {
                chandelierTransform.localRotation = initialLocalRotation;
            }

            // Với bố trí dự phòng (không có spatial setup), nâng đèn lên cao hơn mặt đất nếu khoảng rơi quá thấp
            if (!HasSpatialSetup && startWorldPos.y < targetWorldPos.y + minimumDropClearance)
            {
                startWorldPos.y = targetWorldPos.y + fallbackDropHeight;
                if (chandelierTransform != null)
                {
                    chandelierTransform.position = startWorldPos;
                }
            }

            // Nội suy vị trí đèn chùm theo hàm bậc hai t*t để tạo cảm giác rơi nhanh dần do trọng lực
            float elapsed = 0f;
            while (elapsed < dropDuration)
            {
                // Thoát sớm an toàn nếu bẫy bị ResetTrap giữa lúc đang rơi
                if (!trapTriggered)
                {
                    SetDroppingState(false);
                    dropCoroutine = null;
                    yield break;
                }

                // Chế độ dự phòng: cập nhật bám theo vị trí mới của Kẻ Sát Nhân nếu mục tiêu còn di chuyển
                if (!HasSpatialSetup && maniac != null)
                {
                    targetWorldPos = ResolveImpactWorldPosition(maniac, startWorldPos);
                }

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dropDuration);
                float eased = t * t; // Gia tốc rơi nhanh dần như trọng lực

                if (chandelierTransform != null)
                {
                    chandelierTransform.position = Vector3.Lerp(startWorldPos, targetWorldPos, eased);
                }

                // Chờ sang khung hình tiếp theo
                yield return null;
            }

            // Cập nhật lần cuối vị trí va chạm nếu không có spatial setup cố định
            if (!HasSpatialSetup && maniac != null)
            {
                targetWorldPos = ResolveImpactWorldPosition(maniac, startWorldPos);
            }

            // Kết thúc trạng thái rơi và thực hiện va chạm nghiền nát
            SetDroppingState(false);
            dropCoroutine = null;
            CompleteImpact(maniac, targetWorldPos, triggeredFromAnimation: true);
        }

        // Xử lý hậu quả tại thời điểm đèn chùm chạm đất: vỡ đèn, phát âm thanh, rung camera, hạ Kẻ Sát Nhân và thắng ván
        private void CompleteImpact(MonsterStats maniac, Vector3? explicitImpactWorldPos = null, bool triggeredFromAnimation = false)
        {
            // Chọn tọa độ va chạm tường minh nếu có, ngược lại tự tính từ mục tiêu hoặc điểm rơi
            Vector3 currentPos = chandelierTransform != null ? chandelierTransform.position : transform.position;
            Vector3 impactWorldPos = explicitImpactWorldPos ?? ResolveImpactWorldPosition(maniac, currentPos);

            // Chuyển hình ảnh đèn chùm sang trạng thái vỡ/bẹp, tắt đèn nến và phát nổ bụi
            ApplyCrushedVisualState(impactWorldPos);
            // Phát hiệu ứng âm thanh đèn chùm rơi va chạm nặng
            HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Chandelier_Crash);

            // Rung camera tạo lực tác động mạnh khi đang chơi và có bật thông số rung
            if (Application.isPlaying && HasVisualChandelier && impactShakeDuration > 0f && impactShakeMagnitude > 0f)
            {
                CameraFollow cameraFollow = FindAnyObjectByType<CameraFollow>();
                if (cameraFollow != null)
                {
                    cameraFollow.TriggerShake(impactShakeDuration, impactShakeMagnitude);
                }
            }

            // Khi có vùng không gian cố định, quét lại mục tiêu tại thời điểm chạm đất để tránh đè trượt
            if (HasSpatialSetup)
            {
                Physics2D.SyncTransforms();
                maniac = FindManiacInTrap();
            }

            // Nếu Kẻ Sát Nhân đã rời khỏi vùng rơi hoặc đã chết thì chỉ mở khóa người chơi rồi thoát
            if (maniac == null || maniac.Health <= 0)
            {
                UnlockLockedPlayerMovement();
                return;
            }

            // Gây sát thương chí mạng tối thiểu 999 để tiêu diệt chắc chắn Kẻ Sát Nhân
            maniac.TakeDamage(Mathf.Max(999, maniac.Health));

            // Kích hoạt chiến thắng!
            if (GameManager.Instance != null)
            {
                // Để GameManager giữ/quản lý trạng thái khóa người chơi khi chuyển sang màn Victory
                lockedPlayerMovement = false;
                lockedMovementComponent = null;
                // Có độ trễ ngắn nếu chạy từ hoạt ảnh để người chơi kịp nhìn khoảnh khắc đèn chùm nghiền mục tiêu
                float uiDelay = triggeredFromAnimation ? victoryUiDelay : 0f;
                GameManager.Instance.TriggerVictory(trapSuccessMessage, uiDelay);
            }
            else
            {
                // Nếu không có GameManager (vd: test độc lập) thì mở lại di chuyển cho người chơi
                UnlockLockedPlayerMovement();
            }
        }

        // Xác định tọa độ thế giới nơi đèn chùm chạm đất (ưu tiên landing point, sau đó vị trí Kẻ Sát Nhân, cuối cùng rơi thẳng)
        private Vector3 ResolveImpactWorldPosition(MonsterStats maniac, Vector3 fallbackWorldPos)
        {
            // Nếu đã gắn sẵn điểm rơi chandelierLandingPoint thì luôn dùng tọa độ đó
            if (chandelierLandingPoint != null)
                return chandelierLandingPoint.position;

            // Nếu không có điểm rơi cố định nhưng có Kẻ Sát Nhân thì nhắm thẳng vào vị trí của nó cộng offset
            if (maniac != null)
            {
                return new Vector3(
                    maniac.transform.position.x + impactOffset.x,
                    maniac.transform.position.y + impactOffset.y,
                    fallbackWorldPos.z
                );
            }

            // Phương án cuối: rơi thẳng xuống một khoảng fallbackDropHeight từ vị trí hiện tại
            return new Vector3(
                fallbackWorldPos.x + impactOffset.x,
                fallbackWorldPos.y + impactOffset.y - fallbackDropHeight,
                fallbackWorldPos.z
            );
        }

        // Chuyển hình ảnh đèn chùm sang trạng thái đổ vỡ sau va chạm: xoay nghiêng, nén bẹp, đổi màu xám, tắt nến và nổ bụi
        private void ApplyCrushedVisualState(Vector3 impactWorldPos)
        {
            if (chandelierTransform != null)
            {
                // Đặt đúng vị trí va chạm
                chandelierTransform.position = impactWorldPos;
                // Nếu parent bị xoay (vd: mảnh phòng xoay 90/180/270 độ) thì gán góc thế giới để đèn vẫn nghiêng đúng hướng nhìn
                if (chandelierTransform.parent != null &&
                    Quaternion.Angle(chandelierTransform.parent.rotation, Quaternion.identity) > 0.1f)
                {
                    chandelierTransform.rotation = Quaternion.Euler(0f, 0f, crushedRotationZ);
                }
                else
                {
                    Vector3 initialEuler = initialLocalRotation.eulerAngles;
                    chandelierTransform.localRotation = Quaternion.Euler(initialEuler.x, initialEuler.y, crushedRotationZ);
                }
                // Nén dẹt chiều cao Y theo crushedScaleY để tạo cảm giác đèn bị móp vỡ
                chandelierTransform.localScale = new Vector3(
                    initialLocalScale.x,
                    initialLocalScale.y * crushedScaleY,
                    initialLocalScale.z
                );
            }

            // Đổi màu đèn chùm sang tông tối/xám bị hỏng
            if (chandelierRenderer != null)
            {
                chandelierRenderer.color = crushedColor;
            }

            // Tắt đèn nến 2D sau khi đèn chùm rơi vỡ
            if (candleLight != null)
            {
                candleLight.enabled = false;
            }

            // Tắt sprite quầng sáng nến
            if (candleGlowRenderer != null)
            {
                candleGlowRenderer.enabled = false;
            }

            // Phát tung cụm hạt bụi tại điểm va chạm
            if (dustParticles != null)
            {
                var main = dustParticles.main;
                // Nếu hệ hạt là con của đèn chùm thì chuyển sang không gian World để bụi không bị xoay/bẹp theo đèn
                if (chandelierTransform != null &&
                    (dustParticles.transform == chandelierTransform || dustParticles.transform.IsChildOf(chandelierTransform)))
                {
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                }
                else
                {
                    // Nếu tách rời thì dời hệ hạt tới đúng điểm chạm đất
                    dustParticles.transform.position = impactWorldPos;
                }

                // Xóa sạch hạt cũ (nếu có) rồi phát đợt bụi mới
                dustParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                dustParticles.Play(true);
            }
        }

        // Tự động tìm và gán tham chiếu RoomZone của Hầm Rượu nếu chưa được gán trong Inspector
        private void ResolveRoomReference()
        {
            if (wineCellarRoom == null)
            {
                // Tìm lần lượt ở object cha, thông qua RoomPiece cha, hoặc ngay trên chính GameObject này
                wineCellarRoom = GetComponentInParent<RoomZone>()
                    ?? GetComponentInParent<RoomPiece>()?.GetRoomZone()
                    ?? GetComponent<RoomZone>();
            }
        }

        // Tính độ cao treo đèn chùm phía trên tâm phòng dựa vào chiều cao thực tế của vùng phòng trong không gian thế giới
        private float ResolveHangingHeightOffset()
        {
            if (wineCellarRoom != null && wineCellarRoom.ZoneCollider != null)
            {
                BoxCollider2D zoneCol = wineCellarRoom.ZoneCollider;
                Vector3 lossy = zoneCol.transform.lossyScale;
                // Kích thước thực tế của vùng phòng sau khi nhân với lossyScale
                Vector2 worldSize = new Vector2(
                    Mathf.Abs(zoneCol.size.x * lossy.x),
                    Mathf.Abs(zoneCol.size.y * lossy.y)
                );
                // Chiếu hình chữ nhật xoay lên trục Y thế giới để lấy đúng nửa chiều cao nhìn thấy
                float angleRad = zoneCol.transform.eulerAngles.z * Mathf.Deg2Rad;
                float cos = Mathf.Abs(Mathf.Cos(angleRad));
                float sin = Mathf.Abs(Mathf.Sin(angleRad));
                float roomHalfHeight = 0.5f * (worldSize.x * sin + worldSize.y * cos);
                // Fallback sang bounds.extents.y nếu phép chiếu quá nhỏ
                if (roomHalfHeight <= 0.1f)
                {
                    roomHalfHeight = zoneCol.bounds.extents.y;
                }
                // Giới hạn độ cao treo trong khoảng [1.4, fallbackDropHeight] theo 72% nửa chiều cao phòng
                if (roomHalfHeight > 0.1f)
                {
                    return Mathf.Min(fallbackDropHeight, Mathf.Max(1.4f, roomHalfHeight * 0.72f));
                }
            }

            // Mặc định dùng fallbackDropHeight khi chưa có ZoneCollider
            return fallbackDropHeight;
        }

        // Căn lại đèn chùm thẳng đứng ở phía trên tâm phòng nếu mảnh phòng cha bị xoay (chỉ dùng cho chế độ chưa có spatial setup)
        private void AlignHangingVisualToRoomIfNeeded()
        {
            // Bỏ qua nếu đã có spatial setup, bẫy đã sập/đang rơi, hoặc không có object hình ảnh tách riêng
            if (HasSpatialSetup || trapTriggered || isDropping || chandelierTransform == null || chandelierTransform == transform)
                return;

            // Kiểm tra xem mảnh phòng, transform cha hoặc chính bẫy có bị xoay hay không
            RoomPiece parentPiece = GetComponentInParent<RoomPiece>();
            bool pieceRotated = parentPiece != null && parentPiece.RotationSteps != 0;
            bool parentRotated = transform.parent != null &&
                Quaternion.Angle(transform.parent.rotation, Quaternion.identity) > 0.1f;
            bool selfRotated = Quaternion.Angle(transform.rotation, Quaternion.identity) > 0.1f;

            // Không bị xoay thì không cần chỉnh lại
            if (!pieceRotated && !parentRotated && !selfRotated)
                return;

            // Nếu script gắn trên object con riêng (không phải RoomPiece/RoomZone) thì đặt lại gốc về tâm phòng và thẳng góc
            if (GetComponent<RoomPiece>() == null && GetComponent<RoomZone>() == null)
            {
                Vector2 roomCenter = wineCellarRoom != null
                    ? wineCellarRoom.GetCenterPosition()
                    : (Vector2)transform.position;
                transform.position = new Vector3(roomCenter.x, roomCenter.y, transform.position.z);
                transform.rotation = Quaternion.identity;
            }
            else
            {
                // Ngược lại chỉ xoay thẳng và nhấc riêng visual đèn chùm lên phía trên tâm phòng
                chandelierTransform.rotation = Quaternion.identity;
                Vector2 roomCenter = wineCellarRoom != null
                    ? wineCellarRoom.GetCenterPosition()
                    : (Vector2)transform.position;
                float hangingOffsetY = ResolveHangingHeightOffset();
                chandelierTransform.position = new Vector3(roomCenter.x, roomCenter.y + hangingOffsetY, chandelierTransform.position.z);
            }

            // Đánh dấu cần cache lại trạng thái gốc sau khi vừa dời vị trí/góc
            initialStateCached = false;
        }

        // Tự tìm hoặc khởi tạo đầy đủ các thành phần hình ảnh của đèn chùm: sprite, ánh nến, quầng sáng và hệ hạt bụi
        private void ResolveVisualReferences()
        {
            // Nếu chưa có renderer nhưng đã có transform đèn chùm thì thử lấy SpriteRenderer trên đó
            if (chandelierRenderer == null && chandelierTransform != null)
            {
                chandelierRenderer = chandelierTransform.GetComponent<SpriteRenderer>();
            }

            // Ngược lại nếu chưa có transform nhưng đã có renderer thì lấy transform từ renderer
            if (chandelierTransform == null && chandelierRenderer != null)
            {
                chandelierTransform = chandelierRenderer.transform;
            }

            // Nếu vẫn chưa có cả hai, tìm object con theo tên quy ước ở bẫy, phòng, hoặc RoomPiece cha
            if (chandelierTransform == null && chandelierRenderer == null)
            {
                Transform namedChild = FindNamedChandelierTransform(transform);
                if (namedChild == null && wineCellarRoom != null)
                {
                    if (wineCellarRoom.transform != transform)
                    {
                        namedChild = FindNamedChandelierTransform(wineCellarRoom.transform);
                    }

                    // Thử tìm tiếp từ RoomPiece cha của phòng Hầm Rượu nếu vẫn chưa thấy
                    if (namedChild == null &&
                        wineCellarRoom.transform.parent != null &&
                        wineCellarRoom.transform.parent.GetComponent<RoomPiece>() != null)
                    {
                        namedChild = FindNamedChandelierTransform(wineCellarRoom.transform.parent);
                    }
                }

                if (namedChild != null)
                {
                    chandelierTransform = namedChild;
                    chandelierRenderer = namedChild.GetComponent<SpriteRenderer>();
                }
                else
                {
                    // Cuối cùng thử lấy SpriteRenderer nằm ngay trên chính GameObject gắn script này
                    SpriteRenderer selfRenderer = GetComponent<SpriteRenderer>();
                    if (selfRenderer != null)
                    {
                        chandelierRenderer = selfRenderer;
                        chandelierTransform = transform;
                    }
                }
            }

            // Nếu vẫn không có SpriteRenderer thì tải sprite từ Resources và tạo động object ChandelierVisual
            if (chandelierRenderer == null)
            {
                if (chandelierSprite == null)
                {
                    chandelierSprite = Resources.Load<Sprite>("Trap_Chandelier_Hanging");
                }

                if (chandelierSprite != null)
                {
                    // Đặt đèn chùm treo phía trên tâm phòng Hầm Rượu ở góc thẳng đứng
                    Vector2 roomCenter = wineCellarRoom != null
                        ? wineCellarRoom.GetCenterPosition()
                        : (Vector2)transform.position;
                    float hangingOffsetY = ResolveHangingHeightOffset();

                    GameObject visualObj = new GameObject("ChandelierVisual");
                    visualObj.transform.SetParent(transform, true);
                    visualObj.transform.position = new Vector3(roomCenter.x, roomCenter.y + hangingOffsetY, 0f);
                    visualObj.transform.rotation = Quaternion.identity;
                    chandelierTransform = visualObj.transform;
                    chandelierRenderer = visualObj.AddComponent<SpriteRenderer>();
                    chandelierRenderer.sprite = chandelierSprite;
                    chandelierRenderer.sortingLayerName = "Foreground";
                    chandelierRenderer.sortingOrder = 15;
                }
            }
            // Nếu đã có renderer nhưng đang thiếu sprite thì gán sprite mặc định
            else if (chandelierRenderer.sprite == null && chandelierSprite != null)
            {
                chandelierRenderer.sprite = chandelierSprite;
            }

            // Tìm đèn nến Light2D có sẵn hoặc tự tạo mới khi đang Play
            if (candleLight == null)
            {
                if (chandelierTransform != null)
                {
                    candleLight = chandelierTransform.GetComponentInChildren<Light2D>(true);
                }
                else
                {
                    candleLight = GetComponent<Light2D>();
                }

                if (candleLight == null && Application.isPlaying && autoCreateCandleLight && HasVisualChandelier)
                {
                    candleLight = CreateDefaultCandleLight();
                }
            }

            // Đảm bảo scene có ít nhất một Global Light2D để ánh sáng điểm không làm tối đen toàn màn hình
            if (candleLight != null && Application.isPlaying)
            {
                EnsureSceneHasGlobalLight2D();
            }

            // Tìm quầng sáng mềm quanh nến (CandleGlow) hoặc tự tạo mới khi đang Play
            if (candleGlowRenderer == null && chandelierTransform != null)
            {
                Transform glowChild = chandelierTransform.Find("CandleGlow");
                if (glowChild != null)
                {
                    candleGlowRenderer = glowChild.GetComponent<SpriteRenderer>();
                }

                if (candleGlowRenderer == null && Application.isPlaying && autoCreateCandleGlow && HasVisualChandelier)
                {
                    candleGlowRenderer = CreateDefaultCandleGlow();
                }
            }

            // Tìm hệ hạt bụi khi rơi vỡ hoặc tự tạo mới khi đang Play
            if (dustParticles == null)
            {
                if (chandelierTransform != null)
                {
                    dustParticles = chandelierTransform.GetComponentInChildren<ParticleSystem>(true);
                }

                if (dustParticles == null)
                {
                    Transform existingDust = transform.Find("ChandelierDustParticles");
                    if (existingDust != null)
                    {
                        dustParticles = existingDust.GetComponent<ParticleSystem>();
                    }
                    else
                    {
                        dustParticles = GetComponent<ParticleSystem>();
                    }
                }

                if (dustParticles == null && Application.isPlaying && autoCreateDustParticles && HasVisualChandelier)
                {
                    dustParticles = CreateDefaultDustParticles();
                }
            }

            // Đảm bảo hệ hạt bụi có material/texture hợp lệ để không hiển thị ô vuông hồng/trắng
            if (dustParticles != null && Application.isPlaying && HasVisualChandelier)
            {
                EnsureDustParticleMaterial(dustParticles);
            }
        }

        // Tìm object con đèn chùm dưới root theo các tên quy ước phổ biến
        private static Transform FindNamedChandelierTransform(Transform root)
        {
            if (root == null)
                return null;

            return root.Find("Chandelier")
                ?? root.Find("ChandelierVisual")
                ?? root.Find("Trap_Chandelier_Hanging");
        }

        // Lưu lại toàn bộ trạng thái hình ảnh ban đầu (vị trí, xoay, tỉ lệ, màu, ánh nến, quầng sáng) để hỗ trợ ResetTrap
        private void CacheInitialVisualState()
        {
            // Lưu biến đổi cục bộ của đèn chùm; dùng giá trị mặc định nếu chưa có visual transform
            if (chandelierTransform != null)
            {
                initialLocalPosition = chandelierTransform.localPosition;
                initialLocalRotation = chandelierTransform.localRotation;
                initialLocalScale = chandelierTransform.localScale;
            }
            else
            {
                initialLocalPosition = Vector3.zero;
                initialLocalRotation = Quaternion.identity;
                initialLocalScale = Vector3.one;
            }

            // Lưu màu gốc của sprite đèn chùm
            initialColor = chandelierRenderer != null ? chandelierRenderer.color : Color.white;

            // Lưu màu và cường độ đèn nến ban đầu (ưu tiên tông vàng ấm nếu đèn đang để trắng mặc định)
            if (candleLight != null)
            {
                initialCandleColor = candleLight.color == Color.white ? warmCandleColor : candleLight.color;
                initialCandleIntensity = candleLight.intensity > 0f ? candleLight.intensity : candleLightIntensity;
            }
            else
            {
                initialCandleColor = warmCandleColor;
                initialCandleIntensity = candleLightIntensity;
            }

            // Lưu tỉ lệ và màu gốc của quầng sáng nến nếu có
            if (candleGlowRenderer != null)
            {
                initialCandleGlowScale = candleGlowRenderer.transform.localScale;
                candleGlowBaseColor = candleGlowRenderer.color;
            }

            // Đánh dấu đã lưu xong trạng thái ban đầu
            initialStateCached = true;
        }

        // Khôi phục hình ảnh đèn chùm về trạng thái treo bình thường nguyên vẹn và tắt bụi nổ
        private void ApplyNormalVisualState()
        {
            // Khôi phục vị trí, góc xoay và tỉ lệ ban đầu
            if (chandelierTransform != null)
            {
                chandelierTransform.localPosition = initialLocalPosition;
                chandelierTransform.localRotation = initialLocalRotation;
                chandelierTransform.localScale = initialLocalScale;
            }

            // Hiện lại sprite đèn chùm với màu gốc và đảm bảo có sprite
            if (chandelierRenderer != null)
            {
                chandelierRenderer.enabled = true;
                chandelierRenderer.color = initialColor;
                if (chandelierRenderer.sprite == null && chandelierSprite != null)
                {
                    chandelierRenderer.sprite = chandelierSprite;
                }
            }

            // Bật lại ánh nến 2D với màu và cường độ ban đầu
            if (candleLight != null)
            {
                candleLight.color = initialCandleColor;
                candleLight.intensity = initialCandleIntensity;
                candleLight.enabled = true;
            }

            // Bật lại quầng sáng mềm quanh nến với kích thước và màu gốc
            if (candleGlowRenderer != null)
            {
                candleGlowRenderer.transform.localScale = initialCandleGlowScale;
                candleGlowRenderer.color = candleGlowBaseColor;
                candleGlowRenderer.enabled = true;
            }

            // Tắt tự phát khi Awake và xóa toàn bộ hạt bụi còn sót lại
            if (dustParticles != null)
            {
                var main = dustParticles.main;
                main.playOnAwake = false;
                dustParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        // Tạo đèn Global Light2D dự phòng nếu scene hiện tại chưa có đèn toàn cục nào đang bật
        private void EnsureSceneHasGlobalLight2D()
        {
            // Nếu đã tạo đèn dự phòng rồi thì không tạo trùng
            if (runtimeFallbackGlobalLight != null)
                return;

            // Quét toàn bộ Light2D trong scene xem đã có Global Light2D hoạt động chưa
            Light2D[] existingLights = FindObjectsByType<Light2D>();
            foreach (var l in existingLights)
            {
                if (l != null && l.lightType == Light2D.LightType.Global && l.enabled)
                {
                    return;
                }
            }

            // Chưa có thì sinh đèn Global ánh xanh lạnh dịu để đảm bảo tầm nhìn cơ bản
            GameObject globalObj = new GameObject("WineCellar_FallbackGlobalLight2D");
            Light2D globalLight = globalObj.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = new Color(0.82f, 0.85f, 0.95f, 1f);
            globalLight.intensity = 0.8f;
            runtimeFallbackGlobalLight = globalLight;
        }

        // Tạo động nguồn sáng điểm Light2D vàng ấm gắn vào đèn chùm
        private Light2D CreateDefaultCandleLight()
        {
            Transform parent = chandelierTransform != null ? chandelierTransform : transform;
            GameObject lightObj = new GameObject("CandleLight");
            lightObj.transform.SetParent(parent, false);
            lightObj.transform.localPosition = Vector3.zero;

            // Cấu hình kiểu Point Light với bán kính và độ suy giảm ánh sáng theo thông số Inspector
            Light2D light2D = lightObj.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Point;
            light2D.color = warmCandleColor;
            light2D.intensity = candleLightIntensity;
            light2D.pointLightInnerRadius = 0.6f;
            light2D.pointLightOuterRadius = candleLightRadius;
            light2D.falloffIntensity = 0.6f;
            return light2D;
        }

        // Tạo động SpriteRenderer quầng sáng mềm xung quanh nến trên đèn chùm
        private SpriteRenderer CreateDefaultCandleGlow()
        {
            Transform parent = chandelierTransform != null ? chandelierTransform : transform;
            GameObject glowObj = new GameObject("CandleGlow");
            glowObj.transform.SetParent(parent, false);
            glowObj.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            glowObj.transform.localScale = initialCandleGlowScale;

            // Sinh texture tròn mờ mềm và đóng gói thành Sprite có tâm ở giữa
            runtimeCandleGlowTexture = CreateSoftDustTexture();
            runtimeCandleGlowSprite = Sprite.Create(
                runtimeCandleGlowTexture,
                new Rect(0, 0, runtimeCandleGlowTexture.width, runtimeCandleGlowTexture.height),
                new Vector2(0.5f, 0.5f),
                runtimeCandleGlowTexture.width
            );

            // Gắn SpriteRenderer và đặt sortingOrder nằm ngay dưới sprite đèn chùm
            SpriteRenderer glowSr = glowObj.AddComponent<SpriteRenderer>();
            glowSr.sprite = runtimeCandleGlowSprite;
            glowSr.color = candleGlowBaseColor;
            glowSr.sortingLayerName = chandelierRenderer != null && !string.IsNullOrEmpty(chandelierRenderer.sortingLayerName)
                ? chandelierRenderer.sortingLayerName
                : "Foreground";
            glowSr.sortingOrder = chandelierRenderer != null ? chandelierRenderer.sortingOrder - 1 : 14;
            return glowSr;
        }

        // Tạo động hệ hạt bụi phát nổ một lần khi đèn chùm rơi chạm sàn
        private ParticleSystem CreateDefaultDustParticles()
        {
            GameObject dustObj = new GameObject("ChandelierDustParticles");
            dustObj.transform.SetParent(transform, false);
            dustObj.transform.localPosition = chandelierTransform != null ? chandelierTransform.localPosition : Vector3.zero;

            // Tạo ParticleSystem và dừng sẵn để chỉ phát lúc va chạm
            ParticleSystem ps = dustObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            // Thiết lập thông số chính: phát 1 đợt không lặp trong không gian World để bụi bay tự nhiên
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.7f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.6f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.75f, 0.72f, 0.66f, 0.85f),
                new Color(0.42f, 0.40f, 0.38f, 0.75f)
            );
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0f;

            // Thiết lập phát nổ 24 hạt tức thì tại thời điểm t = 0
            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 24) });

            // Tỏa đều từ hình tròn bán kính 0.4 quanh điểm rơi
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.4f;

            // Hãm tốc độ dần để đám bụi bung mạnh lúc đầu rồi lơ lửng chậm lại
            var limitVelocity = ps.limitVelocityOverLifetime;
            limitVelocity.enabled = true;
            limitVelocity.limit = 0.6f;
            limitVelocity.dampen = 0.25f;

            // Phóng to nhẹ rồi thu nhỏ về 0 khi hạt bụi tan dần
            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            AnimationCurve sizeCurve = new AnimationCurve(
                new Keyframe(0f, 0.7f),
                new Keyframe(0.35f, 1.1f),
                new Keyframe(1f, 0f)
            );
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            // Đổi màu sẫm dần và mờ dần độ alpha về 0 cuối vòng đời
            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.6f, 0.6f, 0.6f), 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(grad);

            // Cấu hình lớp hiển thị phía trên đèn chùm và gắn material bụi mềm hợp lệ
            ParticleSystemRenderer psRenderer = dustObj.GetComponent<ParticleSystemRenderer>();
            if (psRenderer != null)
            {
                psRenderer.sortingLayerName = chandelierRenderer != null && !string.IsNullOrEmpty(chandelierRenderer.sortingLayerName)
                    ? chandelierRenderer.sortingLayerName
                    : "Foreground";
                psRenderer.sortingOrder = 16;
                EnsureDustParticleMaterial(ps);
            }

            return ps;
        }

        // Gán material/texture tròn mềm tương thích URP 2D cho hệ hạt bụi nếu material hiện tại bị thiếu hoặc là mặc định
        private void EnsureDustParticleMaterial(ParticleSystem ps)
        {
            if (ps == null)
                return;

            ParticleSystemRenderer psRenderer = ps.GetComponent<ParticleSystemRenderer>();
            if (psRenderer == null)
                return;

            // Chỉ thay material khi đang null, dùng Default-Particle cũ, hoặc thiếu mainTexture
            if (psRenderer.sharedMaterial == null ||
                psRenderer.sharedMaterial.name.StartsWith("Default-Particle") ||
                psRenderer.sharedMaterial.mainTexture == null)
            {
                // Ưu tiên shader URP 2D unlit, dự phòng về Sprites/Default
                Shader particleShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                                     ?? Shader.Find("Sprites/Default");
                if (particleShader != null)
                {
                    if (runtimeDustTexture == null)
                    {
                        runtimeDustTexture = CreateSoftDustTexture();
                    }
                    if (runtimeDustMaterial == null)
                    {
                        runtimeDustMaterial = new Material(particleShader);
                        runtimeDustMaterial.mainTexture = runtimeDustTexture;
                    }
                    psRenderer.material = runtimeDustMaterial;
                }
            }
        }

        // Sinh Texture2D hình tròn trắng 32x32 với viền mờ dần theo bình phương khoảng cách (dùng cho bụi và quầng sáng nến)
        private static Texture2D CreateSoftDustTexture()
        {
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float maxDist = size * 0.5f;

            // Duyệt từng pixel để tính alpha giảm mượt từ tâm ra rìa
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center) / maxDist;
                    float alpha = Mathf.Clamp01(1f - dist);
                    alpha = alpha * alpha;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            // Bật lọc song tuyến và kẹp biên để khi phóng to không bị răng cưa hay lặp mép
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply();
            return tex;
        }

        // Mở khóa di chuyển cho người chơi nếu chính bẫy đèn chùm này đang giữ khóa
        private void UnlockLockedPlayerMovement()
        {
            if (lockedPlayerMovement && lockedMovementComponent != null)
            {
                lockedMovementComponent.SetMovementLocked(false);
            }

            // Xóa cờ và tham chiếu để tránh mở khóa nhầm lần sau
            lockedPlayerMovement = false;
            lockedMovementComponent = null;
        }
    }
}

