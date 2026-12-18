using UnityEngine;
using UnityEngine.InputSystem;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

namespace HauntedMansion.Events
{
    // Gắn lên đạo cụ chủ đề bên trong 7 phòng sự kiện kiểu Betrayal.
    // Nhấp nháy khi chưa hoàn tất, hiển thị biểu tượng đèn hiệu vàng phía trên đạo cụ,
    // và mở Thư Sự Kiện giấy da khi người chơi nhấn [E] ở gần
    // đồng thời tôn trọng thứ tự ưu tiên phím [E] (rương vật phẩm, bẫy Hầm Rượu khả dụng,
    // nghi thức Phòng Gương khả dụng, và giao tranh trực tiếp sẽ được ưu tiên trước).
    public class RoomEventInteractable : MonoBehaviour
    {
        [SerializeField] private string roomKey = ""; // Khóa định danh phòng sự kiện
        [SerializeField] private float interactRadius = 2.8f; // Bán kính tối đa cho phép người chơi nhấn [E] tương tác
        [SerializeField] private float blinkSpeed = 3.8f; // Tốc độ nhấp nháy sáng của đạo cụ sự kiện
        [SerializeField] private Color blinkHighlightColor = new Color(1.0f, 0.88f, 0.42f, 1.0f); // Màu ánh vàng pha vào sprite khi nhấp nháy

        private RoomPiece parentRoomPiece; // Tham chiếu tới khối RoomPiece chứa đạo cụ này
        private RoomZone parentRoomZone; // Tham chiếu tới vùng RoomZone của căn phòng cha
        private SpriteRenderer targetRenderer; // SpriteRenderer của đạo cụ sẽ đổi màu nhấp nháy
        private Color baseColor = Color.white; // Màu gốc ban đầu của sprite đạo cụ
        private bool baseColorCached = false; // Cờ đánh dấu đã lưu đệm màu gốc chưa
        private SpriteRenderer beaconRenderer; // SpriteRenderer của biểu tượng dấu chấm than vàng trên đầu đạo cụ
        private GameObject beaconObj; // GameObject chứa đèn hiệu báo sự kiện chưa hoàn tất
        private static Sprite sharedBeaconSprite; // Sprite pixel hình thoi vàng dùng chung cho mọi phòng sự kiện
        private static int lastTriggeredFrame = -1; // Số frame cuối cùng một sự kiện phòng được kích hoạt (chống bấm trùng)

        // Khóa phòng hiệu lực: ưu tiên roomKey gán tay, nếu trống thì lấy theo roomName của RoomZone cha.
        public string RoomKey => string.IsNullOrWhiteSpace(roomKey)
            ? (parentRoomZone != null ? parentRoomZone.roomName : "")
            : roomKey;

        // Trả về true nếu sự kiện của phòng này đã được hoàn thành.
        public bool IsCompleted => RoomEventManager.Instance != null && RoomEventManager.Instance.IsEventCompleted(RoomKey);
        // Trả về true nếu phòng thuộc danh sách phòng sự kiện và chưa hoàn tất (được phép nhấp nháy).
        public bool IsBlinkingActive => !IsCompleted && RoomEventCatalog.IsEventRoom(RoomKey);
        // Trả về bán kính tương tác hiện tại.
        public float InteractRadius => interactRadius;
        // Trả về frame cuối cùng vừa kích hoạt sự kiện để các hệ thống khác tránh tranh chấp phím [E].
        public static int LastTriggeredFrame => lastTriggeredFrame;
        // Đặt lại bộ đếm frame tương tác tĩnh khi khởi động ván mới hoặc test.
        public static void ResetStaticInteractState() => lastTriggeredFrame = -1;

        // Cấu hình khóa phòng và bán kính tương tác bằng code, sau đó dò lại các tham chiếu cha.
        public void Configure(string key, float radius = 2.8f)
        {
            roomKey = key; // Gán khóa phòng sự kiện mới
            interactRadius = Mathf.Max(1.4f, radius); // Giới hạn bán kính tối thiểu 1.4m để người chơi dễ chạm tới
            ResolveReferences(); // Dò lại RoomPiece, RoomZone và SpriteRenderer liên quan
        }

        // Khi khởi tạo: dò tham chiếu cần thiết và tạo đèn hiệu vàng báo sự kiện trên đạo cụ.
        private void Awake()
        {
            ResolveReferences(); // Lấy tham chiếu phòng cha và sprite hiển thị
            EnsureVisualBeacon(); // Khởi tạo icon đèn hiệu hình thoi màu vàng nếu là phòng sự kiện
        }

        // Khi bật component: đồng bộ tham chiếu, đăng ký sự kiện hoàn tất và cập nhật hình ảnh ngay lập tức.
        private void OnEnable()
        {
            ResolveReferences(); // Đảm bảo các tham chiếu không bị thiếu sau khi bật lại object
            if (RoomEventManager.Instance != null) // Kiểm tra manager sự kiện phòng có tồn tại không
            {
                RoomEventManager.Instance.OnRoomEventCompletedKey -= HandleEventCompleted; // Gỡ trước để tránh gắn trùng listener
                RoomEventManager.Instance.OnRoomEventCompletedKey += HandleEventCompleted; // Nghe sự kiện phòng hoàn tất để tắt đèn hiệu
            }
            UpdateVisualState(0f); // Cập nhật trạng thái màu/đèn hiệu ngay ở frame đầu
        }

        // Khi tắt component: hủy đăng ký sự kiện và khôi phục màu gốc cho đạo cụ.
        private void OnDisable()
        {
            if (RoomEventManager.Instance != null) // Nếu manager sự kiện phòng còn tồn tại
            {
                RoomEventManager.Instance.OnRoomEventCompletedKey -= HandleEventCompleted; // Hủy lắng nghe hoàn tất sự kiện
            }
            RestoreBaseVisual(); // Trả lại màu ban đầu và ẩn đèn hiệu
        }

        // Dò tìm và lưu đệm RoomPiece cha, RoomZone cha, khóa phòng, SpriteRenderer và màu gốc.
        private void ResolveReferences()
        {
            if (parentRoomPiece == null) // Nếu chưa tìm RoomPiece cha
                parentRoomPiece = GetComponentInParent<RoomPiece>(); // Dò ngược lên cây phân cấp để lấy RoomPiece

            if (parentRoomZone == null) // Nếu chưa có tham chiếu RoomZone
            {
                if (parentRoomPiece != null) parentRoomZone = parentRoomPiece.GetRoomZone(); // Ưu tiên lấy qua RoomPiece để đúng zone chính
                if (parentRoomZone == null) parentRoomZone = GetComponentInParent<RoomZone>(); // Dự phòng dò trực tiếp trên nút cha
            }

            if (string.IsNullOrWhiteSpace(roomKey) && parentRoomZone != null) // Nếu roomKey chưa được set tay
                roomKey = parentRoomZone.roomName; // Tự lấy tên phòng từ RoomZone cha

            if (targetRenderer == null) // Nếu chưa tìm SpriteRenderer của đạo cụ
            {
                targetRenderer = GetComponent<SpriteRenderer>(); // Thử lấy ngay trên chính GameObject này
                if (targetRenderer == null) // Nếu sprite nằm ở object con
                    targetRenderer = GetComponentInChildren<SpriteRenderer>(); // Tìm SpriteRenderer đầu tiên ở con
            }

            if (targetRenderer != null && !baseColorCached) // Lưu màu gốc đúng một lần để không bị ghi đè bởi màu nhấp nháy
            {
                baseColor = targetRenderer.color; // Ghi nhớ màu ban đầu
                baseColorCached = true; // Đánh dấu đã cache xong
            }
        }

        // Tạo GameObject đèn hiệu hình thoi màu vàng nổi phía trên đạo cụ nếu đang chạy game.
        private void EnsureVisualBeacon()
        {
            if (!Application.isPlaying) // Không sinh thêm GameObject đèn hiệu trong Edit Mode
                return; // Thoát sớm

            if (beaconObj != null || !RoomEventCatalog.IsEventRoom(RoomKey)) // Bỏ qua nếu đã tạo rồi hoặc đây không phải phòng sự kiện
                return; // Thoát sớm

            beaconObj = new GameObject("RoomEvent_PulseBeacon"); // Tạo đối tượng đèn hiệu mới
            beaconObj.transform.SetParent(transform, false); // Gắn làm con của đạo cụ mà không giữ tọa độ thế giới cũ
            beaconObj.transform.localPosition = new Vector3(0f, 1.05f, 0f); // Đặt cao hơn đạo cụ một khoảng 1.05 đơn vị
            beaconObj.transform.localScale = new Vector3(0.55f, 0.55f, 1f); // Thu nhỏ vừa phải để không che khuất đạo cụ

            beaconRenderer = beaconObj.AddComponent<SpriteRenderer>(); // Gắn renderer hiển thị sprite đèn hiệu
            beaconRenderer.sprite = GetOrCreateBeaconSprite(); // Lấy sprite dấu chấm than vàng dùng chung
            Material unlitMat = PixelArtUIGenerator.GetUnlitSpriteMaterial(); // Lấy vật liệu unlit để đèn hiệu luôn sáng rõ trong bóng tối
            if (unlitMat != null) // Chỉ gán khi material có sẵn
                beaconRenderer.sharedMaterial = unlitMat; // Dùng sharedMaterial để tiết kiệm bộ nhớ batching
            beaconRenderer.sortingLayerName = "Foreground"; // Vẽ trên lớp tiền cảnh để nổi trên đồ đạc
            beaconRenderer.sortingOrder = 15; // Ưu tiên vẽ đè trên sprite đạo cụ
            beaconRenderer.color = new Color(1.0f, 0.85f, 0.30f, 0.92f); // Nhuộm vàng ấm hơi trong suốt

            // Giữ đèn hiệu luôn thẳng đứng bất kể phòng bị xoay 90/180/270 độ
            UprightPropVisual upright = beaconObj.AddComponent<UprightPropVisual>(); // Gắn script tự khóa góc thẳng đứng
            upright.LockWorldUpright = true; // Bật khóa hướng theo trục thế giới
        }

        // Sinh bằng code sprite pixel 16x16 hình thoi vàng có dấu chấm than '!' và dùng chung cho mọi instance.
        private static Sprite GetOrCreateBeaconSprite()
        {
            if (sharedBeaconSprite != null) // Tái sử dụng sprite đã tạo nếu có sẵn trong bộ nhớ tĩnh
                return sharedBeaconSprite; // Trả về sprite dùng chung

            const int size = 16; // Kích thước ảnh pixel vuông 16x16
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false); // Tạo texture RGBA không tạo mipmap
            tex.filterMode = FilterMode.Point; // Dùng lọc điểm ảnh Point để giữ cạnh pixel sắc nét
            Color clear = new Color(0, 0, 0, 0); // Màu trong suốt cho phần nền ngoài hình thoi
            Color gold = new Color(1f, 0.86f, 0.28f, 1f); // Màu vàng chủ đạo thân hình thoi
            Color cream = new Color(1f, 0.97f, 0.82f, 1f); // Màu kem sáng tạo điểm nhấn
            Color dark = new Color(0.24f, 0.12f, 0.05f, 1f); // Màu nâu đậm cho viền và dấu chấm than

            for (int y = 0; y < size; y++) // Quét từng hàng pixel theo trục dọc
            {
                for (int x = 0; x < size; x++) // Quét từng cột pixel theo trục ngang
                {
                    int dx = Mathf.Abs(x - 7); // Khoảng cách ngang tính từ tâm (7,7)
                    int dy = Mathf.Abs(y - 7); // Khoảng cách dọc tính từ tâm (7,7)
                    int manhattan = dx + dy; // Dùng khoảng cách Manhattan để vẽ hình thoi
                    if (manhattan == 6) tex.SetPixel(x, y, dark); // Vẽ viền nâu đậm ở rìa hình thoi
                    else if (manhattan <= 5) tex.SetPixel(x, y, gold); // Tô vàng phần bên trong hình thoi
                    else tex.SetPixel(x, y, clear); // Để trong suốt bên ngoài hình thoi
                }
            }

            // Vẽ dấu chấm than '!' sắc nét ở chính giữa hình thoi vàng
            for (int y = 7; y <= 11; y++) // Phần thân thẳng của dấu chấm than cao 5 pixel
            {
                tex.SetPixel(7, y, dark); // Cột trái thân dấu '!'
                tex.SetPixel(8, y, dark); // Cột phải thân dấu '!'
            }
            tex.SetPixel(7, 4, dark); // Chấm tròn dưới dấu '!' (góc trái dưới)
            tex.SetPixel(8, 4, dark); // Chấm tròn dưới dấu '!' (góc phải dưới)
            tex.SetPixel(7, 5, dark); // Chấm tròn dưới dấu '!' (góc trái trên)
            tex.SetPixel(8, 5, dark); // Chấm tròn dưới dấu '!' (góc phải trên)
            tex.SetPixel(6, 11, cream); // Điểm phản sáng nhỏ góc trên trái giúp sprite nổi khối

            tex.Apply(); // Đẩy dữ liệu pixel vừa vẽ lên GPU
            sharedBeaconSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f); // Tạo sprite với pivot chính giữa và PPU = 16
            return sharedBeaconSprite; // Trả về sprite vừa tạo
        }

        // Lắng nghe sự kiện hoàn tất để tắt hiệu ứng nhấp nháy đúng căn phòng vừa hoàn thành.
        private void HandleEventCompleted(string completedNormKey)
        {
            if (VietnameseLocalization.NormalizeRoomKey(RoomKey) == completedNormKey) // Chỉ phản ứng nếu khóa phòng chuẩn hóa khớp nhau
            {
                RestoreBaseVisual(); // Khôi phục màu gốc và ẩn biểu tượng dấu chấm than vàng
            }
        }

        // Trả lại màu ban đầu cho đạo cụ (giữ nguyên độ trong suốt alpha hiện tại) và tắt đèn hiệu.
        private void RestoreBaseVisual()
        {
            if (targetRenderer != null && baseColorCached) // Kiểm tra sprite và màu gốc đã sẵn sàng
            {
                // Giữ lại giá trị alpha xem trước nếu phòng cha đang trong chế độ preview đặt phòng
                float currentAlpha = targetRenderer.color.a; // Đọc alpha hiện tại để không làm mờ sai trạng thái
                targetRenderer.color = new Color(baseColor.r, baseColor.g, baseColor.b, currentAlpha); // Phục hồi 3 kênh RGB gốc và giữ alpha cũ
            }

            if (beaconObj != null) // Nếu đối tượng đèn hiệu đã được tạo
            {
                beaconObj.SetActive(false); // Ẩn đèn hiệu khi sự kiện xong hoặc đang tắt
            }
        }

        // Mỗi khung hình: cập nhật hoạt ảnh nhấp nháy và kiểm tra người chơi bấm phím [E] để tương tác.
        private void Update()
        {
            UpdateVisualState(Time.time); // Cập nhật màu nhấp nháy và độ nảy đèn hiệu theo thời gian game

            if (ModalInputLock.IsInputBlocked) // Bỏ qua input nếu đang có modal hoặc khóa input toàn cục
                return; // Thoát sớm

            if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame) // Chỉ xử lý khi phím E vừa được nhấn trong frame này
                return; // Thoát sớm nếu không có thao tác bấm E

            TryTriggerInteraction(); // Kiểm tra đủ điều kiện và ưu tiên rồi mở sự kiện phòng
        }

        // Tính hiệu ứng nhịp sáng hình sin cho đạo cụ và chuyển động lơ lửng cho đèn hiệu.
        private void UpdateVisualState(float time)
        {
            bool active = IsBlinkingActive; // Xác định sự kiện có còn cần thu hút chú ý hay không
            if (!active) // Nếu sự kiện đã xong hoặc không phải phòng sự kiện
            {
                RestoreBaseVisual(); // Trả lại giao diện tĩnh bình thường
                return; // Thoát sớm
            }

            if (parentRoomPiece != null && parentRoomPiece.IsPreview) // Khi phòng đang là bóng xem trước lúc đặt phòng
            {
                if (beaconObj != null) beaconObj.SetActive(false); // Ẩn đèn hiệu để bản xem trước gọn gàng hơn
                return; // Thoát sớm
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(time * blinkSpeed); // Tạo sóng sin dao động mượt trong khoảng [0, 1]
            if (targetRenderer != null && baseColorCached) // Nếu có sprite và màu gốc hợp lệ
            {
                Color blended = Color.Lerp(baseColor, blinkHighlightColor, pulse * 0.62f); // Pha trộn tối đa 62% màu vàng sáng vào màu gốc
                blended.a = targetRenderer.color.a; // Giữ nguyên độ trong suốt hiện hành
                targetRenderer.color = blended; // Áp màu đã pha lên sprite đạo cụ
            }

            if (beaconObj != null) // Nếu đèn hiệu vàng tồn tại
            {
                beaconObj.SetActive(true); // Hiện đèn hiệu lên trên đầu đạo cụ
                beaconObj.transform.localPosition = new Vector3(0f, 1.05f + pulse * 0.18f, 0f); // Nhún lên xuống nhẹ 0.18 đơn vị theo nhịp sóng sin
                if (beaconRenderer != null) // Nếu có SpriteRenderer đèn hiệu
                {
                    Color c = beaconRenderer.color; // Đọc màu hiện tại của đèn hiệu
                    c.a = Mathf.Lerp(0.55f, 1.0f, pulse); // Thay đổi độ mờ từ 0.55 đến 1.0 tạo cảm giác phát sáng
                    beaconRenderer.color = c; // Cập nhật lại màu đèn hiệu
                }
            }
        }

        // Trả về true trong pha Ám Ảnh Ác Linh khi điểm tương tác này CHÍNH LÀ manh mối Thư Viện chưa nhặt
        // và người chơi đang đứng ngay sát nó (<= 1.8m), giúp Ác Linh/Tay Sai đứng canh Thư Viện không thể chặn nhặt manh mối!
        public bool IsActiveGhostHauntClueObjective(PlayerRoomTracker player = null)
        {
            if (!IsBlinkingActive || RoomEventManager.Instance == null) // Chỉ xét khi điểm sự kiện còn đang mở và có manager
                return false; // Không phải mục tiêu manh mối hợp lệ

            if (VietnameseLocalization.NormalizeRoomKey(RoomKey) != "library") // Chỉ áp dụng ngoại lệ cho phòng Thư Viện
                return false; // Không phải Thư Viện thì trả về false

            if (ScenarioManager.Instance == null || !ScenarioManager.Instance.HauntTriggered || // Chỉ áp dụng khi pha Ám Ảnh đã nổ ra
                ScenarioManager.Instance.ActiveScenario != ScenarioType.Ghost) // Và kịch bản phải là Ác Linh
                return false; // Ngoài kịch bản Ác Linh thì trả về false

            if (MirrorRoomRitual.HasCollectedLibraryClue()) // Nếu đã lấy manh mối Thư Viện rồi
                return false; // Không cần ưu tiên vượt giao tranh nữa

            ResolveReferences(); // Đảm bảo tham chiếu RoomZone cha đã được nạp

            if (player == null) // Nếu không truyền sẵn tham chiếu người chơi
                player = FindAnyObjectByType<PlayerRoomTracker>(); // Tự tìm người chơi trong scene
            if (player == null || !player.isActiveAndEnabled) // Nếu không có người chơi đang hoạt động
                return false; // Trả về false

            if (parentRoomZone != null && player.CurrentRoom != parentRoomZone) // Người chơi phải đứng đúng trong phòng Thư Viện
                return false; // Khác phòng thì không cho ưu tiên

            if (player.TryGetComponent(out PlayerStats ps) && ps.IsDead) // Không cho người chơi đã gục tương tác
                return false; // Trả về false

            return Vector2.Distance(player.transform.position, transform.position) <= 1.8f; // Chỉ ưu tiên khi đứng rất sát đạo cụ manh mối (<= 1.8m)
        }

        public bool TryTriggerInteraction(PlayerRoomTracker player = null) // Thử kích hoạt tương tác sự kiện hoặc nghi thức trong phòng khi nhấn nút.
        {
            if (!IsBlinkingActive) // Kiểm tra điểm tương tác có đang ở trạng thái phát sáng sẵn sàng hay không.
                return false; // Trả về false để từ chối tương tác nếu sự kiện chưa mở hoặc đã xong.

            if (Application.isPlaying && // Kiểm tra khi game đang chạy để chặn bấm trùng nhiều tương tác cùng lúc.
                (lastTriggeredFrame == Time.frameCount || // Chặn kích hoạt lại nếu điểm tương tác này vừa chạy trong cùng khung hình.
                 ItemPickup.LastCollectedFrame == Time.frameCount || // Chặn tương tác nếu người chơi vừa nhặt vật phẩm ở đúng khung hình này.
                 TrapLockingPinPickup.LastCollectedFrame == Time.frameCount || // Chặn tương tác nếu chốt bẫy Maniac vừa được nhặt trong cùng frame.
                 WineCellarTrap.LastInteractedFrame == Time.frameCount || // Chặn tương tác nếu bẫy Hầm Rượu vừa xử lý xong ở cùng frame.
                 MirrorRoomRitual.LastInteractedFrame == Time.frameCount)) // Chặn tương tác nếu nghi thức Phòng Gương vừa được kích hoạt cùng frame.
                return false; // Trả về false để tránh một lần bấm phím E kích hoạt hai sự kiện liền.

            if (ModalInputLock.IsAnyModalOpen) // Kiểm tra xem có bảng giao diện modal nào đang che trên màn hình không.
                return false; // Không cho phép kích hoạt sự kiện phòng khi người chơi đang mở popup.

            if (GameManager.Instance != null && // Chặn tương tác nếu ván chơi đã kết thúc (Thắng hoặc Thua)
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver || // Trạng thái đã thua
                 GameManager.Instance.CurrentPhase == GamePhase.Victory)) // Trạng thái đã thắng
                return false; // Không mở sự kiện khi game đã kết thúc

            if (WineCellarTrap.IsAnyTrapDropping) // Chờ hoạt ảnh đèn chùm Hầm Rượu rơi hoàn tất
                return false; // Tránh cắt ngang cảnh bẫy đang kích hoạt

            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>(); // Tìm bộ quản lý đặt phòng
            if (rpm != null && rpm.IsPlacing) // Nếu người chơi đang xoay/đặt phòng mới
                return false; // Không kích hoạt sự kiện phòng trong lúc đang chọn vị trí phòng

            ResolveReferences(); // Làm mới các tham chiếu phòng và renderer trước khi kiểm tra khoảng cách

            if (player == null) // Nếu chưa truyền người chơi thì tự tìm trong scene
                player = FindAnyObjectByType<PlayerRoomTracker>(); // Lấy đối tượng theo dõi phòng của người chơi

            if (player == null || !player.isActiveAndEnabled) // Nếu thiếu người chơi hoặc object đang tắt
                return false; // Từ chối tương tác

            PlayerStats playerStats = player.GetComponent<PlayerStats>(); // Lấy chỉ số sức khỏe của người chơi
            if (playerStats != null && playerStats.IsDead) // Nếu người chơi đã tử vong
                return false; // Không cho kích hoạt sự kiện

            if (parentRoomZone != null && player.CurrentRoom != parentRoomZone) // Phải đứng bên trong đúng căn phòng chứa đạo cụ
                return false; // Tránh kích hoạt xuyên tường từ phòng kế bên

            float dist = Vector2.Distance(player.transform.position, transform.position); // Tính khoảng cách 2D giữa người chơi và đạo cụ
            if (dist > interactRadius) // Nếu vượt quá tầm tương tác cho phép
                return false; // Không mở sự kiện

            // Ưu tiên phím [E] mức 1: Nhường cho các rương vật phẩm ItemPickup chưa nhặt ở gần
            ItemPickup[] pickups = FindObjectsByType<ItemPickup>(FindObjectsInactive.Exclude); // Quét tất cả rương vật phẩm đang bật
            foreach (ItemPickup pickup in pickups) // Duyệt từng rương
            {
                if (pickup != null && !pickup.IsCollected && // Nếu rương còn chưa được thu thập
                    Vector2.Distance(player.transform.position, pickup.transform.position) <= 1.8f) // Và người chơi đứng trong tầm 1.8m
                {
                    return false; // Nhường phím [E] cho thao tác nhặt vật phẩm trước
                }
            }

            // Ưu tiên phím [E] mức 1b: Nhường cho chốt khóa bẫy TrapLockingPinPickup chưa nhặt ở gần
            TrapLockingPinPickup[] pins = FindObjectsByType<TrapLockingPinPickup>(FindObjectsInactive.Exclude); // Quét tất cả chốt bẫy đang hiện
            foreach (TrapLockingPinPickup pin in pins) // Duyệt từng chốt bẫy
            {
                if (pin != null && pin.IsPlayerInPickupRange(player)) // Nếu người chơi đang trong tầm nhặt chốt khóa
                    return false; // Nhường phím [E] cho thao tác nhặt chốt bẫy
            }

            // Ưu tiên phím [E] mức 2: Nhường cho bẫy Hầm Rượu khi bẫy kích hoạt được HOẶC người chơi đứng ở cần gạt trong pha Ám Ảnh Kẻ Sát Nhân
            WineCellarTrap wineTrap = parentRoomPiece != null // Tìm component bẫy đèn chùm trong cùng phòng
                ? parentRoomPiece.GetComponentInChildren<WineCellarTrap>(true) // Tìm cả ở con đang ẩn để an toàn
                : null; // Không có RoomPiece cha thì để null
            bool isManiacHaunt = ScenarioManager.Instance != null && // Kiểm tra có đang ở pha Ám Ảnh kịch bản Kẻ Sát Nhân không
                                 ScenarioManager.Instance.HauntTriggered && // Đã bùng phát Haunt
                                 ScenarioManager.Instance.ActiveScenario == ScenarioType.Maniac; // Kịch bản đang chạy là Maniac
            if (wineTrap != null && (wineTrap.CanTriggerTrapNow(player) || (isManiacHaunt && wineTrap.IsPlayerAtOrNearLever(player)))) // Nếu bẫy sẵn sàng hoặc đang đứng sát cần gạt trong pha săn Maniac
                return false; // Nhường phím [E] cho bẫy Hầm Rượu

            // Ưu tiên phím [E] mức 3: Nhường cho nghi thức Phòng Gương khi pha Ám Ảnh Ác Linh cần nhận phím [E]
            MirrorRoomRitual ritual = parentRoomPiece != null // Tìm component nghi thức trong cùng phòng
                ? parentRoomPiece.GetComponentInChildren<MirrorRoomRitual>(true) // Tìm trong toàn bộ nhánh con của phòng
                : null; // Để null nếu thiếu RoomPiece
            if (ritual != null && ritual.ShouldClaimInteractKey(player)) // Nếu nghi thức đang đủ điều kiện chiếm quyền phím [E]
                return false; // Nhường phím [E] cho nghi thức Phòng Gương

            // Ưu tiên phím [E] mức 4: Nhường cho giao tranh cùng phòng (NGOẠI TRỪ khi đây chính là mục tiêu manh mối Thư Viện đang đứng sát trong pha Ác Linh)
            if (player.CurrentRoom != null && !IsActiveGhostHauntClueObjective(player)) // Bỏ qua nhường giao tranh nếu đang ưu tiên nhặt manh mối Thư Viện
            {
                bool hasGun = InventoryManager.Instance != null && InventoryManager.Instance.HasGun; // Kiểm tra người chơi có súng để bắn Kẻ Sát Nhân không
                MonsterStats[] monsters = FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude); // Quét mọi quái vật đang hoạt động trong scene
                foreach (MonsterStats m in monsters) // Duyệt từng quái vật
                {
                    if (m != null && m.Health > 0 && m.CurrentRoom == player.CurrentRoom && // Quái còn sống và đứng cùng phòng với người chơi
                        (m.Type == MonsterType.Ghost || hasGun)) // Là Ác Linh (đấu Tinh Thần) hoặc người chơi có súng bắn
                    {
                        return false; // Nhường phím [E] cho hành động giao tranh cùng phòng
                    }
                }
            }

            if (RoomEventManager.Instance == null) // Kiểm tra an toàn sự tồn tại của bộ quản lý sự kiện phòng
                return false; // Thoát nếu thiếu manager

            if (Application.isPlaying) // Chỉ ghi nhận frame khi đang chạy thực
                lastTriggeredFrame = Time.frameCount; // Khóa chống kích hoạt kép trong cùng frame

            return RoomEventManager.Instance.BeginRoomEventInteraction(RoomKey, parentRoomPiece, playerStats); // Mở bảng thư sự kiện phòng và trả về kết quả thành công hay không
        }
    }
}
