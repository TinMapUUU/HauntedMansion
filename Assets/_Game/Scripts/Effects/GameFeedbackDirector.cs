using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Events;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

namespace HauntedMansion.Effects
{
    // Bộ điều phối hiệu ứng hình ảnh thế giới & sự kiện nằm dưới [System_Managers]:
    // - Hiệu ứng bùng nổ khi Boss Haunt xuất hiện + nháy viền màn hình + rung camera
    // - Sóng chấn động 'Sát Khí Gầm Rú' của Kẻ Sát Nhân
    // - Nháy màn hình và chữ chỉ số nổi cho sự kiện phòng & sự kiện ngẫu nhiên
    // - Hiệu ứng nổ bẫy (bào tử Hoa Độc, tia lửa Chông Hầm Mộ, mảnh gỗ Sàn Mục)
    // - Biểu tượng sao choáng quay quanh đầu Boss/Tay Sai bị choáng
    // - Trượt Boss mượt mà giữa các phòng trong lượt của quái vật
    public class GameFeedbackDirector : MonoBehaviour // Lớp điều phối hiệu ứng hình ảnh VFX và phản hồi trạng thái khi có sự kiện
    {
        public static GameFeedbackDirector Instance { get; private set; } // Thuộc tính Singleton giúp các hệ thống khác gọi phát hiệu ứng phản hồi

        private bool subscribed = false; // Cờ đánh dấu đã đăng ký lắng nghe các sự kiện game hay chưa để tránh lặp
        private readonly Dictionary<MonsterStats, GameObject> stunIndicators = new Dictionary<MonsterStats, GameObject>(); // Từ điển ánh xạ từng quái vật với biểu tượng sao choáng bay trên đầu
        private static Sprite stunStarSprite; // Biến tĩnh lưu sprite ngôi sao dùng chung cho biểu tượng choáng của mọi quái

        // Hàm thiết lập thực thể Instance cho GameFeedbackDirector từ bên ngoài
        public static void SetInstance(GameFeedbackDirector inst) // Hàm thiết lập thực thể Instance cho GameFeedbackDirector từ bên ngoài
        {
            Instance = inst; // Gán tham chiếu inst vào thuộc tính tĩnh Instance dùng chung
        }

        // Hàm Awake chạy khi khởi tạo object để thiết lập Singleton và loại bỏ bản sao trùng lặp
        private void Awake() // Hàm Awake chạy khi khởi tạo object để thiết lập Singleton và đăng ký sự kiện
        {
            // Nếu chưa có Instance nào thì giữ lại object này làm Singleton
            if (Instance == null)
            {
                Instance = this;
            }
            // Nếu đã tồn tại một Instance khác thì hủy object trùng lặp này
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        // Khởi tạo lớp phủ nháy màn hình và đăng ký các sự kiện game khi bắt đầu chạy
        private void Start()
        {
            // Bỏ qua nếu không ở chế độ Play
            if (!Application.isPlaying)
                return;

            // Đảm bảo lớp phủ ScreenFlashOverlay luôn tồn tại trong scene
            ScreenFlashOverlay.EnsureInstance();
            // Bắt đầu lắng nghe các sự kiện Haunt, phòng, thẻ ngẫu nhiên và đặt phòng
            SubscribeEvents();
        }

        // Mỗi khung hình kiểm tra lại việc đăng ký sự kiện và cập nhật hoạt ảnh sao choáng trên đầu quái
        private void Update()
        {
            // Không chạy logic thời gian thực ngoài chế độ Play
            if (!Application.isPlaying)
                return;

            // Thử đăng ký lại sự kiện nếu lúc Start các manager chưa kịp khởi tạo
            if (!subscribed)
            {
                SubscribeEvents();
            }

            // Cập nhật trạng thái hiển thị và chuyển động xoay của các biểu tượng sao choáng
            UpdateStunIndicators();
        }

        // Hủy đăng ký sự kiện và giải phóng tham chiếu Singleton khi đối tượng bị hủy
        private void OnDestroy()
        {
            // Gỡ toàn bộ listener sự kiện để tránh rò rỉ tham chiếu
            UnsubscribeEvents();
            // Nếu đây là Instance hiện hành thì đặt lại về null
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // Đăng ký lắng nghe các sự kiện từ ScenarioManager, RoomEventManager, RandomMansionEventManager và RoomPlacementManager
        public void SubscribeEvents()
        {
            // Thoát sớm nếu đã đăng ký rồi để không bị gọi trùng handler
            if (subscribed)
                return;

            // Đăng ký sự kiện kích hoạt Haunt (tránh trùng bằng cách trừ trước khi cộng)
            if (ScenarioManager.Instance != null)
            {
                ScenarioManager.Instance.OnHauntTriggered -= HandleHauntTriggered;
                ScenarioManager.Instance.OnHauntTriggered += HandleHauntTriggered;
            }

            // Đăng ký sự kiện hoàn tất xử lý sự kiện phòng
            if (RoomEventManager.Instance != null)
            {
                RoomEventManager.Instance.OnRoomEventResolved -= HandleRoomEventResolved;
                RoomEventManager.Instance.OnRoomEventResolved += HandleRoomEventResolved;
            }

            // Đăng ký sự kiện hoàn tất rút và giải thẻ sự kiện dinh thự ngẫu nhiên
            if (RandomMansionEventManager.Instance != null)
            {
                RandomMansionEventManager.Instance.OnRandomCardResolved -= HandleRandomCardResolved;
                RandomMansionEventManager.Instance.OnRandomCardResolved += HandleRandomCardResolved;
            }

            // Tìm bộ quản lý đặt phòng và lắng nghe khi có phòng mới được ghép vào bản đồ
            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            if (rpm != null)
            {
                rpm.OnRoomPlaced -= HandleRoomPlaced;
                rpm.OnRoomPlaced += HandleRoomPlaced;
            }

            // Đánh dấu đã đăng ký hoàn tất
            subscribed = true;
        }

        // Gỡ đăng ký toàn bộ các sự kiện đã gắn trước đó
        private void UnsubscribeEvents()
        {
            // Nếu chưa từng đăng ký thì không cần gỡ
            if (!subscribed)
                return;

            // Gỡ listener khỏi ScenarioManager nếu còn tồn tại
            if (ScenarioManager.Instance != null)
            {
                ScenarioManager.Instance.OnHauntTriggered -= HandleHauntTriggered;
            }
            // Gỡ listener khỏi RoomEventManager nếu còn tồn tại
            if (RoomEventManager.Instance != null)
            {
                RoomEventManager.Instance.OnRoomEventResolved -= HandleRoomEventResolved;
            }
            // Gỡ listener khỏi RandomMansionEventManager nếu còn tồn tại
            if (RandomMansionEventManager.Instance != null)
            {
                RandomMansionEventManager.Instance.OnRandomCardResolved -= HandleRandomCardResolved;
            }

            // Gỡ listener đặt phòng nếu còn tìm thấy RoomPlacementManager
            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            if (rpm != null)
            {
                rpm.OnRoomPlaced -= HandleRoomPlaced;
            }

            // Đặt lại cờ trạng thái về chưa đăng ký
            subscribed = false;
        }

        // Xử lý hiệu ứng bùng nổ, nháy viền, rung camera và gắn theo dõi choáng khi kịch bản Haunt bùng phát
        private void HandleHauntTriggered(ScenarioType scenario)
        {
            // Chỉ phát hiệu ứng khi game đang chạy Play
            if (!Application.isPlaying)
                return;

            // Chọn màu tím ma mị cho kịch bản Ma (Ghost), đỏ máu cho Kẻ Sát Nhân (Maniac)
            Color flashCol = scenario == ScenarioType.Ghost
                ? new Color(0.58f, 0.22f, 0.96f, 1f)
                : new Color(0.92f, 0.12f, 0.16f, 1f);

            // Nháy viền màn hình với màu chủ đạo của kịch bản
            ScreenFlashOverlay.EnsureInstance().FlashEdge(flashCol, 0.72f, 0.75f);

            // Tìm camera chính và kích hoạt rung mạnh tạo cảm giác kịch tính
            CameraFollow cam = FindAnyObjectByType<CameraFollow>();
            if (cam != null)
            {
                cam.TriggerShake(0.42f, 0.24f);
            }

            // Nếu Boss đã được sinh ra thì bắn hạt nổ tại chỗ đứng và gắn listener trạng thái choáng
            MonsterStats boss = HauntSpawnManager.Instance != null ? HauntSpawnManager.Instance.SpawnedBoss : null;
            if (boss != null)
            {
                CombatFeedbackController.SpawnBurstParticles(boss.transform.position, flashCol, 22, 4.5f, 0.65f);
                BindBossStunListener(boss);
            }
        }

        // Gắn hàm lắng nghe thay đổi trạng thái choáng cho Boss hoặc quái vật được truyền vào
        private void BindBossStunListener(MonsterStats monster)
        {
            // Bỏ qua nếu quái vật null
            if (monster == null)
                return;
            // Trừ trước khi cộng để đảm bảo không đăng ký lặp
            monster.OnStunStateChanged -= HandleBossStunChanged;
            monster.OnStunStateChanged += HandleBossStunChanged;
        }

        // Bật hoặc tắt biểu tượng sao choáng mỗi khi trạng thái choáng của Boss thay đổi
        private void HandleBossStunChanged(bool stunned)
        {
            // Lấy tham chiếu Boss hiện tại và đồng bộ hiển thị vòng sao choáng
            MonsterStats boss = HauntSpawnManager.Instance != null ? HauntSpawnManager.Instance.SpawnedBoss : null;
            if (boss != null)
            {
                EnsureStunIndicator(boss, stunned);
            }
        }

        // Phát hiệu ứng phản hồi (bẫy chông, nháy viền xanh/đỏ, chữ nổi tăng/giảm chỉ số) khi sự kiện phòng kết thúc
        private void HandleRoomEventResolved(RoomEventOutcomeResult outcome)
        {
            // Không phát VFX ngoài chế độ Play
            if (!Application.isPlaying)
                return;

            // Xác định vị trí hiện tại của người chơi để neo hiệu ứng hạt và chữ nổi
            PlayerRoomTracker tracker = FindAnyObjectByType<PlayerRoomTracker>();
            Vector3 pos = tracker != null ? tracker.transform.position : Vector3.zero;

            // Nếu kích hoạt bẫy chông hầm mộ thì phát tia lửa và rung camera nhẹ
            if (outcome.triggeredCryptSpikes)
            {
                PlaySpikeTrapBurst(pos);
            }

            // Nếu chỉ số tăng: nháy xanh ngọc và hiện chữ nổi "+X Chỉ Số"
            if (outcome.statDelta > 0)
            {
                ScreenFlashOverlay.Instance?.FlashEdge(new Color(0.18f, 0.88f, 0.52f, 1f), 0.45f, 0.42f);
                string statVn = VietnameseLocalization.GetStatDisplayName(outcome.affectedStat);
                FloatingWorldText.Spawn(pos, $"+{outcome.statDelta} {statVn}", new Color(0.38f, 1.0f, 0.62f, 1f), 5.6f, 1.15f);
            }
            // Nếu chỉ số giảm: nháy đỏ tím và hiện chữ nổi "-X Chỉ Số"
            else if (outcome.statDelta < 0)
            {
                ScreenFlashOverlay.Instance?.FlashEdge(new Color(0.75f, 0.14f, 0.35f, 1f), 0.52f, 0.45f);
                string statVn = VietnameseLocalization.GetStatDisplayName(outcome.affectedStat);
                FloatingWorldText.Spawn(pos, $"{outcome.statDelta} {statVn}", new Color(1.0f, 0.35f, 0.42f, 1f), 5.6f, 1.15f);
            }
        }

        // Phát hiệu ứng phản hồi khi thẻ sự kiện dinh thự ngẫu nhiên được giải quyết
        private void HandleRandomCardResolved(RandomMansionCardResult card)
        {
            // Không chạy khi game chưa ở chế độ Play
            if (!Application.isPlaying)
                return;

            // Lấy vị trí người chơi làm gốc hiển thị chữ nổi và mảnh vỡ bẫy
            PlayerRoomTracker tracker = FindAnyObjectByType<PlayerRoomTracker>();
            Vector3 pos = tracker != null ? tracker.transform.position : Vector3.zero;

            // Trường hợp người chơi vượt qua thử thách: nháy xanh và hiện chữ "VƯỢT QUA!"
            if (card.passed)
            {
                ScreenFlashOverlay.Instance?.FlashEdge(new Color(0.22f, 0.86f, 0.55f, 1f), 0.38f, 0.38f);
                FloatingWorldText.Spawn(pos, "VƯỢT QUA!", new Color(0.45f, 1.0f, 0.68f, 1f), 5.2f, 1.0f);
                return;
            }

            // Trường hợp thất bại: nháy viền tím đỏ báo nguy
            ScreenFlashOverlay.Instance?.FlashEdge(new Color(0.68f, 0.14f, 0.52f, 1f), 0.55f, 0.48f);
            // Nếu đúng thẻ Sàn Gỗ Mục thì bắn hiệu ứng mảnh gỗ văng kèm rung nhẹ
            if (card.cardId == RandomMansionCardId.RottenFloorboards)
            {
                PlayRottenFloorBurst(pos);
            }
            // Nếu bị mất máu/chỉ số thì hiện chữ nổi trừ điểm
            if (card.damageAmount > 0)
            {
                string statVn = VietnameseLocalization.GetStatDisplayName(card.damagedStat);
                FloatingWorldText.Spawn(pos, $"-{card.damageAmount} {statVn}", new Color(1.0f, 0.36f, 0.46f, 1f), 5.6f, 1.15f);
            }
            // Nếu không mất chỉ số mà bị rơi đồ thì hiện cảnh báo tên vật phẩm bị rơi
            else if (card.droppedItem)
            {
                FloatingWorldText.Spawn(pos, $"RƠI {card.droppedItemName.ToUpperInvariant()}!", new Color(1.0f, 0.72f, 0.24f, 1f), 5.2f, 1.15f);
            }
        }

        // Bắn chùm hạt bụi xám nhẹ tại tâm căn phòng mới mỗi khi đặt xong một mảnh phòng
        private void HandleRoomPlaced(RoomDefinition _, RoomPiece piece)
        {
            // Bỏ qua nếu ngoài chế độ Play hoặc mảnh phòng bị null
            if (!Application.isPlaying || piece == null)
                return;
            // Tạo hiệu ứng bụi hạ nền ngay trung tâm thị giác của phòng mới đặt
            CombatFeedbackController.SpawnBurstParticles(piece.GetVisualCenter(), new Color(0.75f, 0.72f, 0.66f, 0.65f), 12, 2.8f, 0.45f);
        }

        // Phát hiệu ứng sóng chấn động 'Sát Khí Gầm Rú' của Boss Kẻ Sát Nhân
        public void PlayBossRoarShockwave(Vector3 worldPos)
        {
            // Thoát sớm nếu không ở chế độ Play
            if (!Application.isPlaying)
                return;
            // Nháy viền đỏ rực, rung camera mạnh, bắn hạt xung kích và hiện chữ nổi cảnh báo
            ScreenFlashOverlay.Instance?.FlashEdge(new Color(0.92f, 0.14f, 0.18f, 1f), 0.52f, 0.50f);
            FindAnyObjectByType<CameraFollow>()?.TriggerShake(0.32f, 0.22f);
            CombatFeedbackController.SpawnBurstParticles(worldPos, new Color(0.95f, 0.20f, 0.24f, 1f), 18, 4.6f, 0.52f);
            FloatingWorldText.Spawn(worldPos, "SÁT KHÍ GẦM RÚ!", new Color(1.0f, 0.32f, 0.34f, 1f), 5.5f, 1.15f);
        }

        // Phát hiệu ứng bào tử độc màu hồng tím khi bẫy Hoa Độc nổ
        public void PlayToxicFlowerBurst(Vector3 worldPos)
        {
            if (!Application.isPlaying)
                return;
            // Bắn 16 hạt bào tử và nháy viền màn hình màu tím hồng độc hại
            CombatFeedbackController.SpawnBurstParticles(worldPos, new Color(0.86f, 0.22f, 0.68f, 1f), 16, 3.2f, 0.52f);
            ScreenFlashOverlay.Instance?.FlashEdge(new Color(0.78f, 0.18f, 0.58f, 1f), 0.42f, 0.42f);
        }

        // Phát hiệu ứng tia lửa thép và rung camera nhẹ khi dính bẫy Chông Hầm Mộ
        public void PlaySpikeTrapBurst(Vector3 worldPos)
        {
            if (!Application.isPlaying)
                return;
            // Bắn 14 hạt tia lửa màu bạc xanh và rung camera ngắn
            CombatFeedbackController.SpawnBurstParticles(worldPos, new Color(0.82f, 0.86f, 0.94f, 1f), 14, 3.5f, 0.36f);
            FindAnyObjectByType<CameraFollow>()?.TriggerShake(0.20f, 0.16f);
        }

        // Phát hiệu ứng mảnh gỗ văng và rung camera khi Sàn Gỗ Mục sụp xuống
        public void PlayRottenFloorBurst(Vector3 worldPos)
        {
            if (!Application.isPlaying)
                return;
            // Bắn 14 hạt màu nâu gỗ và rung camera nhẹ
            CombatFeedbackController.SpawnBurstParticles(worldPos, new Color(0.62f, 0.40f, 0.22f, 1f), 14, 3.4f, 0.42f);
            FindAnyObjectByType<CameraFollow>()?.TriggerShake(0.22f, 0.18f);
        }

        // Bắt đầu hiệu ứng trượt mượt quái vật từ fromPos tới toPos trong khoảng duration giây
        public void GlideMonsterToPosition(MonsterStats monster, Vector3 fromPos, Vector3 toPos, float duration = 0.28f)
        {
            // Không chạy nếu ngoài Play mode, quái null hoặc object điều phối đang tắt
            if (!Application.isPlaying || monster == null || !gameObject.activeInHierarchy)
                return;
            // Bỏ qua nếu quãng đường di chuyển quá nhỏ (< 0.05m)
            if (Vector2.Distance(fromPos, toPos) < 0.05f)
                return;
            // Khởi chạy coroutine nội suy chuyển động mượt
            StartCoroutine(GlideRoutine(monster, fromPos, toPos, duration));
        }

        // Coroutine nội suy smoothstep đưa quái vật trượt từ điểm đầu tới điểm đích
        private IEnumerator GlideRoutine(MonsterStats monster, Vector3 fromPos, Vector3 toPos, float duration)
        {
            float t = 0f; // Biến đếm thời gian trôi qua
            // Lặp khi chưa hết thời lượng, quái còn tồn tại và còn sống
            while (t < duration && monster != null && monster.Health > 0)
            {
                // Nhường quyền ngay nếu CombatFeedbackController đang diễn hoạt một nhịp giao chiến
                if (CombatFeedbackController.Instance != null && CombatFeedbackController.Instance.IsPlayingBeat)
                    yield break;

                // Tăng bộ đếm theo Time.deltaTime và chuẩn hóa tiến độ u trong [0, 1]
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                // Công thức smoothstep giúp tăng tốc và giảm tốc tự nhiên
                float smooth = u * u * (3f - 2f * u);
                // Cập nhật vị trí quái bằng phép nội suy tuyến tính giữa fromPos và toPos
                monster.transform.position = Vector3.Lerp(fromPos, toPos, smooth);
                // Chờ sang frame kế tiếp
                yield return null;
            }

            // Chốt vị trí đích chính xác khi kết thúc nếu quái còn sống và không bị gián đoạn bởi đòn đánh
            if (monster != null && monster.Health > 0 &&
                (CombatFeedbackController.Instance == null || !CombatFeedbackController.Instance.IsPlayingBeat))
            {
                monster.transform.position = toPos;
            }
        }

        // Tạo mới (nếu chưa có) và bật/tắt biểu tượng sao choáng gắn làm con trên đầu quái vật
        public void EnsureStunIndicator(MonsterStats monster, bool visible)
        {
            // Bỏ qua nếu tham chiếu quái vật không hợp lệ
            if (monster == null)
                return;

            // Nếu yêu cầu ẩn: tìm indicator sẵn có và tắt SetActive rồi thoát
            if (!visible)
            {
                if (stunIndicators.TryGetValue(monster, out GameObject existing) && existing != null)
                {
                    existing.SetActive(false);
                }
                return;
            }

            // Nếu chưa có indicator hoặc đã bị hủy thì tạo mới và gắn trên đầu quái
            if (!stunIndicators.TryGetValue(monster, out GameObject indicator) || indicator == null)
            {
                indicator = new GameObject("StunStarsIndicator");
                indicator.transform.SetParent(monster.transform, false);
                indicator.transform.localPosition = new Vector3(0f, 1.05f, 0f);
                indicator.transform.localScale = new Vector3(0.65f, 0.65f, 1f);

                // Gắn SpriteRenderer dùng sprite ngôi sao pixel và vật liệu không bị tối bởi ánh sáng
                SpriteRenderer sr = indicator.AddComponent<SpriteRenderer>();
                sr.sprite = GetOrCreateStunStarSprite();
                sr.sharedMaterial = PixelArtUIGenerator.GetUnlitSpriteMaterial();
                sr.sortingLayerName = "Foreground";
                sr.sortingOrder = 22;
                sr.color = new Color(1.0f, 0.92f, 0.28f, 1f);

                // Lưu vào từ điển quản lý theo từng quái vật
                stunIndicators[monster] = indicator;
            }

            // Bật hiển thị biểu tượng sao choáng
            indicator.SetActive(true);
        }

        // Đồng bộ trạng thái choáng của Boss, tạo hiệu ứng nhấp nhô xoay tròn cho sao choáng và dọn rác từ điển
        private void UpdateStunIndicators()
        {
            // Kiểm tra trực tiếp Boss hiện tại để bảo đảm biểu tượng luôn khớp với trạng thái IsStunned
            MonsterStats boss = HauntSpawnManager.Instance != null ? HauntSpawnManager.Instance.SpawnedBoss : null;
            if (boss != null && boss.IsStunned && boss.Health > 0)
            {
                EnsureStunIndicator(boss, true);
            }
            else if (boss != null && (!boss.IsStunned || boss.Health <= 0))
            {
                EnsureStunIndicator(boss, false);
            }

            // Nếu không có indicator nào đang được quản lý thì thoát sớm
            if (stunIndicators.Count == 0)
                return;

            List<MonsterStats> toRemove = null; // Danh sách tạm gom các khóa null cần xóa khỏi từ điển
            // Duyệt qua toàn bộ các biểu tượng sao choáng đang theo dõi
            foreach (var kv in stunIndicators)
            {
                // Nếu quái hoặc object indicator đã bị hủy thì đánh dấu để dọn dẹp sau vòng lặp
                if (kv.Key == null || kv.Value == null)
                {
                    if (toRemove == null) toRemove = new List<MonsterStats>();
                    toRemove.Add(kv.Key);
                    continue;
                }

                // Tắt indicator nếu quái hết choáng hoặc đã bị tiêu diệt
                if (!kv.Key.IsStunned || kv.Key.Health <= 0)
                {
                    kv.Value.SetActive(false);
                }
                // Khi đang hiển thị thì tạo quỹ đạo lắc hình sin/cos và xoay vòng 180 độ/giây
                else if (kv.Value.activeSelf)
                {
                    float bob = Mathf.Sin(Time.unscaledTime * 5f) * 0.10f;
                    kv.Value.transform.localPosition = new Vector3(Mathf.Cos(Time.unscaledTime * 4f) * 0.15f, 1.05f + bob, 0f);
                    kv.Value.transform.Rotate(0f, 0f, 180f * Time.unscaledDeltaTime);
                }
            }

            // Xóa các mục không còn hợp lệ khỏi từ điển sau khi kết thúc duyệt foreach
            if (toRemove != null)
            {
                for (int i = 0; i < toRemove.Count; i++)
                    stunIndicators.Remove(toRemove[i]);
            }
        }

        // Tạo (một lần duy nhất) hoặc lấy lại sprite pixel cụm 3 ngôi sao choáng dùng chung
        private static Sprite GetOrCreateStunStarSprite()
        {
            // Trả về cache ngay nếu đã tạo từ trước
            if (stunStarSprite != null) return stunStarSprite;
            const int s = 18; // Kích thước texture vuông 18x18 pixel
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color clear = Color.clear;
            // Xóa toàn bộ pixel ban đầu về trong suốt
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, clear);

            // Hàm cục bộ vẽ một ngôi sao hình thoi nhỏ bán kính 2 pixel theo khoảng cách Manhattan
            void DrawMiniStar(int cx, int cy, Color col)
            {
                for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                        if (Mathf.Abs(dx) + Mathf.Abs(dy) <= 2)
                            tex.SetPixel(Mathf.Clamp(cx + dx, 0, s - 1), Mathf.Clamp(cy + dy, 0, s - 1), col);
            }

            // Vẽ 3 ngôi sao vàng với độ sáng khác nhau tạo thành cụm vòng choáng
            DrawMiniStar(4, 10, new Color(1f, 0.94f, 0.32f, 1f));
            DrawMiniStar(13, 11, new Color(1f, 0.88f, 0.25f, 1f));
            DrawMiniStar(9, 4, new Color(1f, 0.98f, 0.65f, 1f));
            // Áp dụng các pixel đã vẽ và tạo Sprite tâm giữa (0.5, 0.5) với PPU = 18
            tex.Apply();
            stunStarSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 18f);
            return stunStarSprite;
        }
    }
}
