using UnityEngine;
using UnityEngine.InputSystem;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

namespace HauntedMansion.Map
{
    // Đạo cụ kể chuyện môi trường nhẹ có thể nhấn [E] để xem mô tả.
    // Kiểm tra theo khoảng cách gần (không thêm collider vật lý trong Props) và luôn nhường phím [E]
    // cho các tương tác chính của phòng (LibraryClue, MirrorRoomRitual, WineCellarTrap, ItemPickup,
    // đánh quái, đặt phòng) để không bao giờ xung đột phím [E].
    public class InspectableLoreProp : MonoBehaviour
    {
        [SerializeField] private string loreTitle = "INSPECT"; // Tiêu đề hiển thị trên khung lore toast khi soi đồ vật
        [TextArea(2, 4)]
        [SerializeField] private string loreText = ""; // Nội dung cốt truyện / mô tả hiển thị khi người chơi bấm [E]
        [SerializeField] private float interactRadius = 2.4f; // Bán kính tối đa cho phép người chơi tương tác soi đồ vật
        [SerializeField] private float toastDuration = 4.5f; // Thời gian hiển thị thông báo lore toast (giây)

        private static int lastInspectedFrame = -1; // Lưu frame cuối cùng có một đạo cụ lore được soi để tránh hai prop cùng kích hoạt một lúc

        private RoomZone parentRoomZone; // Vùng phòng chứa đạo cụ này
        private MirrorRoomRitual parentRitual; // Nghi thức phòng gương trong cùng phòng (nếu có) để nhường phím [E]
        private LibraryClue parentLibraryClue; // Manh mối thư viện trong cùng phòng (nếu có) để nhường phím [E]
        private WineCellarTrap parentWineTrap; // Bẫy hầm rượu trong cùng phòng (nếu có) để nhường phím [E]
        private HauntedMansion.Events.RoomEventInteractable parentRoomEvent; // Điểm sự kiện phòng kiểu Betrayal (nếu có) để nhường phím [E]
        private bool hasBeenInspected = false; // Đánh dấu đạo cụ này đã từng được người chơi soi hay chưa

        public string LoreTitle => loreTitle; // Thuộc tính chỉ đọc trả về tiêu đề lore
        public string LoreText => loreText; // Thuộc tính chỉ đọc trả về nội dung lore
        public bool HasBeenInspected => hasBeenInspected; // Thuộc tính chỉ đọc cho biết đạo cụ đã từng được xem chưa

        // Thiết lập tiêu đề, nội dung lore và bán kính tương tác bằng code (tối thiểu 1.0).
        public void Configure(string title, string text, float radius = 2.4f)
        {
            loreTitle = title; // Gán tiêu đề lore mới
            loreText = text; // Gán nội dung mô tả mới
            interactRadius = Mathf.Max(1.0f, radius); // Đảm bảo bán kính tương tác không nhỏ hơn 1 mét/đơn vị
        }

        // Khởi tạo và dò các tham chiếu tương tác chính của phòng cha.
        private void Awake()
        {
            ResolveParentReferences(); // Tìm sẵn RoomZone và các script tương tác ưu tiên trong cùng phòng
        }

        // Tự động tìm vùng phòng và các component tương tác chính nằm cùng RoomPiece để phục vụ kiểm tra nhường phím [E].
        private void ResolveParentReferences()
        {
            // Lấy mảnh phòng cha gần nhất (nếu đạo cụ nằm dưới một RoomPiece).
            RoomPiece parentPiece = GetComponentInParent<RoomPiece>();
            // Nếu chưa biết vùng phòng thì ưu tiên lấy từ RoomPiece, sau đó mới dò ngược lên cây cha.
            if (parentRoomZone == null)
            {
                if (parentPiece != null) parentRoomZone = parentPiece.GetRoomZone();
                if (parentRoomZone == null) parentRoomZone = GetComponentInParent<RoomZone>();
            }
            // Dò nghi thức phòng gương ở nhánh con của phòng (kể cả đang ẩn).
            if (parentRitual == null && parentPiece != null)
                parentRitual = parentPiece.GetComponentInChildren<MirrorRoomRitual>(true);
            // Dò manh mối thư viện trong cùng phòng.
            if (parentLibraryClue == null && parentPiece != null)
                parentLibraryClue = parentPiece.GetComponentInChildren<LibraryClue>(true);
            // Dò bẫy hầm rượu trong cùng phòng.
            if (parentWineTrap == null && parentPiece != null)
                parentWineTrap = parentPiece.GetComponentInChildren<WineCellarTrap>(true);
            // Dò điểm sự kiện phòng gắn trực tiếp trên object này hoặc trong nhánh con của phòng.
            if (parentRoomEvent == null)
            {
                parentRoomEvent = GetComponent<HauntedMansion.Events.RoomEventInteractable>();
                if (parentRoomEvent == null && parentPiece != null)
                    parentRoomEvent = parentPiece.GetComponentInChildren<HauntedMansion.Events.RoomEventInteractable>(true);
            }
        }

        // Theo dõi phím [E] mỗi frame để thử soi đạo cụ khi không bị modal khóa input.
        private void Update()
        {
            // Không nhận input khi có modal đang mở hoặc vừa mới đóng trong cùng frame.
            if (ModalInputLock.IsInputBlocked)
                return;

            // Chỉ tiếp tục nếu có bàn phím và người chơi vừa nhấn phím [E] trong frame này.
            if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
                return;

            // Gọi hàm kiểm tra ưu tiên và hiển thị nội dung lore nếu hợp lệ.
            TryInspect();
        }

        // Thử soi đạo cụ lore; trả về true nếu đã hiển thị lore thành công, false nếu bị chặn hoặc nhường phím [E].
        public bool TryInspect(PlayerRoomTracker player = null)
        {
            // Bỏ qua nếu đạo cụ chưa được cấu hình nội dung lore.
            if (string.IsNullOrEmpty(loreText))
                return false;

            // Mỗi frame chỉ cho phép một đạo cụ lore phản hồi để tránh toast ghi đè lẫn nhau.
            if (Application.isPlaying && lastInspectedFrame == Time.frameCount)
                return false;

            // Không cho soi đồ vật khi trận đấu đã kết thúc (Thua hoặc Thắng).
            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
                return false;

            // Không cho soi khi bẫy hầm rượu đang thả xuống.
            if (WineCellarTrap.IsAnyTrapDropping)
                return false;

            // Không cho soi khi người chơi đang trong chế độ chọn vị trí đặt phòng mới.
            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            if (rpm != null && rpm.IsPlacing)
                return false;

            // Đảm bảo các tham chiếu phòng cha đã được lấy đầy đủ trước khi xét ưu tiên.
            ResolveParentReferences();

            // Nếu caller không truyền player thì tự tìm PlayerRoomTracker đang hoạt động.
            if (player == null)
                player = FindAnyObjectByType<PlayerRoomTracker>();

            // Không có người chơi hoặc component đang tắt thì thoát sớm.
            if (player == null || !player.isActiveAndEnabled)
                return false;

            // Chỉ cho phép soi khi người chơi đang đứng trong đúng cùng phòng với đạo cụ.
            if (parentRoomZone != null && player.CurrentRoom != parentRoomZone)
                return false;

            // Kiểm tra khoảng cách 2D giữa người chơi và đạo cụ có nằm trong bán kính tương tác không.
            float dist = Vector2.Distance(player.transform.position, transform.position);
            if (dist > interactRadius)
                return false;

            // Nhường phím [E] cho Sự kiện phòng kiểu Betrayal chưa hoàn thành khi RoomEventManager đang hoạt động và người chơi đứng trong tầm.
            if (parentRoomEvent != null && HauntedMansion.Events.RoomEventManager.Instance != null &&
                parentRoomEvent.IsBlinkingActive &&
                Vector2.Distance(player.transform.position, parentRoomEvent.transform.position) <= parentRoomEvent.InteractRadius)
                return false;

            // Nhường phím [E] cho MirrorRoomRitual khi nghi thức ám ảnh bóng ma đang giữ quyền tương tác.
            if (parentRitual != null && parentRitual.ShouldClaimInteractKey(player))
                return false;

            // Nhường phím [E] cho LibraryClue khi manh mối chưa nhặt HOẶC vừa mới nhặt ngay trong frame này (tránh ghi đè thông báo cùng frame).
            if (parentLibraryClue != null)
            {
                bool clueJustCollected = parentLibraryClue.LastCollectedFrame == Time.frameCount && parentLibraryClue.LastCollectedFrame >= 0;
                if (!parentLibraryClue.IsCollected || clueJustCollected)
                {
                    float clueDist = Vector2.Distance(player.transform.position, parentLibraryClue.transform.position);
                    // Nếu người chơi đang đứng gần manh mối trong bán kính 2.4 thì nhường phím [E].
                    if (clueDist <= 2.4f)
                        return false;
                }
            }

            // Nhường phím [E] cho WineCellarTrap khi bẫy có thể kích hoạt HOẶC người chơi đang đứng cạnh cần gạt.
            if (parentWineTrap != null && (parentWineTrap.CanTriggerTrapNow(player) || parentWineTrap.IsPlayerAtOrNearLever(player)))
                return false;

            // Nhường phím [E] cho chốt khóa bẫy (TrapLockingPinPickup) chưa nhặt ở gần.
            TrapLockingPinPickup[] pins = FindObjectsByType<TrapLockingPinPickup>(FindObjectsInactive.Exclude);
            foreach (TrapLockingPinPickup pin in pins)
            {
                if (pin != null && pin.IsPlayerInPickupRange(player))
                    return false;
            }

            // Nhường phím [E] cho các rương vật phẩm (ItemPickup) chưa nhặt trong phạm vi 1.8.
            ItemPickup[] pickups = FindObjectsByType<ItemPickup>(FindObjectsInactive.Exclude);
            foreach (ItemPickup pickup in pickups)
            {
                if (pickup != null && !pickup.IsCollected &&
                    Vector2.Distance(player.transform.position, pickup.transform.position) <= 1.8f)
                {
                    return false;
                }
            }

            // Nhường phím [E] cho giao tranh trực tiếp khi có quái vật có thể đánh trong cùng phòng.
            if (player.CurrentRoom != null)
            {
                // Kiểm tra người chơi có súng hay không (vì kẻ thù thường cần súng, còn bóng ma thì luôn giao tranh được).
                bool hasGun = InventoryManager.Instance != null && InventoryManager.Instance.HasGun;
                MonsterStats[] monsters = FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude);
                foreach (MonsterStats m in monsters)
                {
                    if (m != null && m.Health > 0 && m.CurrentRoom == player.CurrentRoom &&
                        (m.Type == MonsterType.Ghost || hasGun))
                    {
                        return false;
                    }
                }
            }

            // Đánh dấu frame hiện tại đã xử lý soi lore để chặn các prop khác chạy trùng frame.
            if (Application.isPlaying)
                lastInspectedFrame = Time.frameCount;

            // Ghi nhận trạng thái đã từng soi, phát âm thanh phát hiện manh mối và in log.
            hasBeenInspected = true;
            HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Clue_Found);
            Debug.Log($"[InspectableLoreProp] {loreTitle}: {loreText}");

            // Hiển thị bảng thông báo lore toast trên giao diện UIManager nếu tồn tại.
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowLoreToast(loreTitle, loreText, toastDuration);
            }

            // Trả về true báo hiệu đã soi đạo cụ thành công.
            return true;
        }
    }
}
