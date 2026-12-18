using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using HauntedMansion.Combat;
using HauntedMansion.Dice;
using HauntedMansion.Effects;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

namespace HauntedMansion.Core
{
    // Các pha chính của hệ thống lượt chơi trong dinh thự
    public enum TurnPhase
    {
        // Giai đoạn khám phá tự do trước khi sự kiện Ám Ảnh (Haunt) kích hoạt
        Exploration,
        // Lượt hành động và di chuyển của người chơi trong pha Haunt
        PlayerTurn,
        // Lượt di chuyển và dùng kỹ năng của Boss và Tay Sai trong pha Haunt
        MonsterTurn,
        // Trạng thái chờ chuyển giao giữa các hoạt ảnh hoặc bảng xúc xắc
        Waiting
    }

    // Quản lý luồng chuyển lượt giữa người chơi và quái vật, xúc xắc di chuyển và kỹ năng chủ động của Boss
    public class TurnManager : MonoBehaviour
    {
        // Singleton để các hệ thống khác truy cập nhanh vào TurnManager hiện tại
        public static TurnManager Instance { get; private set; }

        // Gán thủ công Instance (thường dùng khi chạy kiểm thử đơn vị)
        public static void SetInstance(TurnManager instance)
        {
            Instance = instance;
        }

        // Pha lượt chơi hiện hành, mặc định bắt đầu ở khám phá tự do
        private TurnPhase currentPhase = TurnPhase.Exploration;
        // Số thứ tự lượt người chơi đã đi trong giai đoạn Haunt
        private int turnNumber = 0;
        // Tổng số lượt quái vật đã thực hiện để kích hoạt kỹ năng Boss mỗi 2 lượt
        private int monsterTurnCount = 0;
        // Hình phạt trừ bước di chuyển sẽ áp dụng vào lượt tiếp theo của người chơi
        private int pendingNextTurnStepPenalty = 0;
        // Cờ khóa chống kết thúc hoặc xử lý chồng chéo nhiều lượt cùng lúc
        private bool isProcessingTurn = false;

        // Cho phép đọc pha hiện tại
        public TurnPhase CurrentPhase => currentPhase;
        // Cho phép đọc số lượt hiện tại của người chơi
        public int TurnNumber => turnNumber;
        // Cho phép đọc số lượt quái vật đã trôi qua
        public int MonsterTurnCount => monsterTurnCount;
        // Cho phép đọc số bước bị trừ đang chờ áp dụng ở lượt tới
        public int PendingNextTurnStepPenalty => pendingNextTurnStepPenalty;

        // Kiểm tra giai đoạn Haunt có đang thực sự diễn ra trong GameManager hay không
        private static bool IsHauntActive =>
            GameManager.Instance != null && GameManager.Instance.CurrentPhase == GamePhase.Haunt;

        // Sự kiện phát ra mỗi khi chuyển đổi pha lượt chơi
        public event Action<TurnPhase> OnPhaseChanged;
        // Sự kiện phát ra mỗi khi bắt đầu lượt mới của người chơi kèm số lượt
        public event Action<int> OnTurnStarted;

        // Thiết lập Singleton khi object được khởi tạo
        private void Awake()
        {
            // Nếu chưa có Instance thì nhận chính component này làm duy nhất
            if (Instance == null)
            {
                Instance = this;
            }
            // Nếu đã có bản thể khác thì hủy GameObject trùng lặp
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        // Xóa tham chiếu Singleton nếu chính object này bị phá hủy
        private void OnDestroy()
        {
            // Chỉ giải phóng khi Instance hiện tại đang trỏ về chính đối tượng này
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // Lắng nghe phím Space mỗi frame để kết thúc lượt hoặc hồi điểm bước di chuyển
        private void Update()
        {
            // Bỏ qua đầu vào khi đang xử lý lượt, bẫy đèn chùm đang rơi hoặc có modal khóa phím
            if (isProcessingTurn || WineCellarTrap.IsAnyTrapDropping || ModalInputLock.IsInputBlocked)
                return;

            // Dừng lắng nghe nếu trò chơi đã kết thúc ở trạng thái thua hoặc thắng
            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
                return;

            // Chỉ xử lý đúng khoảnh khắc người chơi nhấn phím Space trong frame này
            if (Keyboard.current == null || !Keyboard.current.spaceKey.wasPressedThisFrame)
                return;

            // Trong lượt của người chơi ở pha Haunt, nhấn Space sẽ kết thúc lượt để chuyển sang lượt quái vật
            if (currentPhase == TurnPhase.PlayerTurn)
            {
                EndPlayerTurn();
            }
            // Trong pha Khám Phá (Exploration), nhấn Space giúp kết thúc lượt và hồi lại điểm bước di chuyển
            else if (currentPhase == TurnPhase.Exploration)
            {
                PlayerRoomTracker playerTracker = FindAnyObjectByType<PlayerRoomTracker>();
                if (playerTracker != null)
                {
                    // Nạp lại điểm di chuyển cho lượt khám phá mới và ghi log xác nhận
                    playerTracker.StartNewTurn();
                    Debug.Log("[TurnManager] Space pressed in Exploration phase: Replenished speed points.");
                }
            }
        }

        // Đặt lại toàn bộ bộ đếm và coroutine của hệ thống lượt khi bắt đầu ván chơi mới
        public void ResetForNewRun()
        {
            // Hủy mọi coroutine lượt quái vật còn sót lại từ ván trước
            StopAllCoroutines();
            // Mở khóa cờ đang xử lý lượt
            isProcessingTurn = false;
            // Đưa bộ đếm lượt người chơi về 0
            turnNumber = 0;
            // Đưa bộ đếm lượt quái vật về 0
            monsterTurnCount = 0;
            // Xóa hình phạt trừ bước đang tồn đọng
            pendingNextTurnStepPenalty = 0;
            // Đưa pha về Khám Phá ban đầu
            currentPhase = TurnPhase.Exploration;
        }

        // Cộng dồn số bước bị phạt cho lượt di chuyển kế tiếp của người chơi
        public void ApplyNextTurnStepPenalty(int amount)
        {
            // Chỉ cộng khi mức phạt truyền vào là số dương
            if (amount > 0)
            {
                pendingNextTurnStepPenalty += amount;
            }
        }

        // Bắt đầu chu kỳ đánh theo lượt ngay khi sự kiện Haunt được kích hoạt
        public void StartHauntTurns()
        {
            // Không khởi động chu kỳ lượt nếu trò chơi chưa ở pha Haunt
            if (!IsHauntActive)
                return;

            // Dừng mọi coroutine cũ phòng trường hợp khôi phục Checkpoint khi lượt quái trước chưa kịp kết thúc
            StopAllCoroutines();
            // Đặt lại bộ đếm lượt người chơi
            turnNumber = 0;
            // Đặt lại bộ đếm lượt quái vật
            monsterTurnCount = 0;
            // Xóa hình phạt trừ bước tồn đọng
            pendingNextTurnStepPenalty = 0;
            // Chuyển ngay vào lượt đầu tiên của người chơi
            StartPlayerTurn();
        }

        public void StartPlayerTurn() // Hàm khởi động lượt của người chơi trước khi tung xúc xắc Speed
        {
            if (!IsHauntActive || WineCellarTrap.IsAnyTrapDropping) // Kiểm tra Haunt chưa bắt đầu hoặc bẫy đèn chùm đang trong pha rơi
                return; // Thoát hàm để không tung xúc xắc lượt mới khi điều kiện chưa sẵn sàng

            if (GameManager.Instance != null && // Kiểm tra GameManager tồn tại nhằm xác nhận trạng thái chung của ván game
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver || // Kiểm tra xem trò chơi có đang ở trạng thái thua cuộc GameOver không
                 GameManager.Instance.CurrentPhase == GamePhase.Victory)) // Hoặc kiểm tra xem người chơi có đang ở trạng thái chiến thắng Victory không
                return; // Ngừng khởi tạo lượt mới vì trận đấu đã kết thúc thắng hoặc thua

            turnNumber++; // Cộng thêm 1 vào tổng số lượt đã trôi qua trong giai đoạn Haunt
            currentPhase = TurnPhase.PlayerTurn; // Đặt pha hiện tại của TurnManager thành lượt của người chơi (PlayerTurn)
            isProcessingTurn = false; // Đặt lại cờ đang xử lý lượt về false để cho phép hành động

            // Giảm thời gian hồi chiêu 1 lượt cho súng bắn tầm xa đầu lượt
            // Hiệu ứng tối đèn pin tạm thời được trừ ở cuối lượt người chơi (EndPlayerTurn) để hiệu ứng 1 lượt của Ác Linh kéo dài đủ trọn lượt người chơi
            FindAnyObjectByType<PlayerGunCombat>()?.TickRangedCooldownOnNewTurn();

            // Tìm các component quản lý phòng, chỉ số và di chuyển của người chơi trong scene
            PlayerRoomTracker playerTracker = FindAnyObjectByType<PlayerRoomTracker>();
            PlayerStats playerStats = FindAnyObjectByType<PlayerStats>();
            PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();

            // Đồng bộ lại trạng thái khóa/mở di chuyển của nhân vật theo các hộp thoại modal đang mở
            if (playerMovement != null)
            {
                ModalInputLock.SyncPlayerMovementLock();
            }

            // Tính chỉ số Tốc Độ hiệu dụng (ưu tiên lấy từ PlayerStats, nếu thiếu thì lấy mặc định 3 cộng thưởng giày)
            int speedStat = playerStats != null
                ? playerStats.GetEffectiveSpeed(InventoryManager.Instance)
                : 3 + (InventoryManager.Instance != null ? InventoryManager.Instance.SpeedBonus : 0);

            // Trong pha Kịch Bản (Scenario), người chơi tung xúc xắc Tốc Độ để xác định số phòng có thể đi
            // Tối thiểu luôn được 1 bước (sau đó mới trừ hình phạt hoảng loạn từ kỹ năng Sát Khí Gầm Rú của Maniac)
            int rolledSpeed = DiceSystem.RollSpeedDice(speedStat, out int[] speedRolls);
            // Lấy hình phạt bước đang chờ rồi xóa ngay để chỉ áp dụng đúng một lượt này
            int appliedPenalty = pendingNextTurnStepPenalty;
            pendingNextTurnStepPenalty = 0;
            // Tính số bước cuối cùng (không bao giờ âm)
            int finalSteps = appliedPenalty > 0 ? Mathf.Max(0, rolledSpeed - appliedPenalty) : rolledSpeed;

            // Nạp điểm bước di chuyển vào PlayerRoomTracker
            if (playerTracker != null)
            {
                playerTracker.StartNewTurn(rolledSpeed);
                // Nếu có hình phạt bước thì ghi đè bằng số bước sau khi trừ
                if (appliedPenalty > 0)
                {
                    playerTracker.SetSpeedPoints(finalSteps);
                }
            }

            // Ghi log thông tin lượt và kết quả xúc xắc tốc độ
            Debug.Log($"[TurnManager] === TURN {turnNumber}: PLAYER TURN === (Rolled Speed: {rolledSpeed}, Penalty: -{appliedPenalty}, Final Steps: {finalSteps})");
            // Phát sự kiện bắt đầu lượt và đổi pha cho UI hoặc các hệ thống khác lắng nghe
            OnTurnStarted?.Invoke(turnNumber);
            OnPhaseChanged?.Invoke(TurnPhase.PlayerTurn);

            // Khi đang chạy thật và có UIManager, hiển thị khay xúc xắc di chuyển đầu lượt (hoặc hoãn nếu có modal khác)
            if (Application.isPlaying && UIManager.Instance != null)
            {
                string summary = appliedPenalty > 0
                    ? $"Bạn tung được {rolledSpeed} bước, nhưng bị Hoảng Loạn (-{appliedPenalty}) → còn {finalSteps} bước!"
                    : $"Bạn nhận được {finalSteps} bước di chuyển lượt này!";
                UIManager.Instance.ShowOrDeferPlayerTurnMovementRoll(
                    title: $"LƯỢT {turnNumber} — DI CHUYỂN NGƯỜI CHƠI",
                    subtitle: $"Tung {speedStat} xúc xắc Tốc Độ (tối thiểu 1 bước)",
                    rolls: speedRolls,
                    total: finalSteps,
                    outcomeSummary: summary,
                    autoDismissSeconds: 1.5f);
            }
        }

        public void EndPlayerTurn() // Hàm kết thúc lượt của người chơi để bắt đầu tuần tự lượt quái.
        {
            if (!IsHauntActive || currentPhase != TurnPhase.PlayerTurn || isProcessingTurn || WineCellarTrap.IsAnyTrapDropping) // Chặn kết thúc lượt nếu chưa Haunt, sai pha, đang xử lý hoặc bẫy đang rơi.
                return; // Thoát sớm để bảo vệ thứ tự thực thi các lượt quái vật.

            if (GameManager.Instance != null && // Kiểm tra GameManager xem trận đấu đã đi tới hồi kết chưa:
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver || // Trường hợp người chơi đã bị thua cuộc GameOver,
                 GameManager.Instance.CurrentPhase == GamePhase.Victory)) // Hoặc người chơi đã hoàn thành điều kiện chiến thắng Victory.
                return; // Dừng ngay để không chạy tiếp lượt quái khi game đã kết thúc.

            // Tự động ẩn an toàn khay xúc xắc di chuyển nếu kết thúc lượt từ code.
            if (UIManager.Instance != null && UIManager.Instance.DiceTrayView != null && UIManager.Instance.DiceTrayView.IsShowing) // Kiểm tra xem khay xúc xắc 3D có còn đang hiển thị không.
            {
                UIManager.Instance.DiceTrayView.Hide(invokePendingCallback: false); // Ẩn khay xúc xắc mà không gọi callback chờ để tránh treo lượt.
            }

            // Trừ 1 lượt thời gian giảm sáng đèn pin ở cuối lượt người chơi
            // Nhờ vậy cả hiệu ứng giảm sáng 1 lượt của Ghost lẫn 2 lượt từ thẻ Màn Đêm Nuốt Chửng đều kéo dài đủ số lượt
            MansionLightingManager.Instance?.TickLanternDimTurn();

            // Bắt đầu chuỗi xử lý lượt di chuyển và kỹ năng của quái vật
            StartCoroutine(ExecuteMonsterTurnRoutine());
        }

        // Ngưỡng tổng xúc xắc Tinh Thần để kháng được kỹ năng Sát Khí Gầm Rú của Maniac
        public const int ManiacRoarPassThreshold = 3;

        // Kỹ năng chủ động của Boss (kích hoạt mỗi 2 lượt quái vật trong pha Haunt):
        // - Maniac — Sát Khí Gầm Rú: Nếu cách người chơi <= 2 phòng, ép tung xúc xắc Tinh Thần
        //   (<= 2: mất -1 bước di chuyển lượt tới; >= 3: kháng thành công).
        // - Ghost — Tắt Lửa & Triệu Hồi: Tái sinh 1 Tay Sai (nếu đang < 2) VÀ nếu cách người chơi <= 2 phòng
        //   thì thu hẹp bán kính đèn pin người chơi (8m -> 4.5m) trong 1 lượt.
        // Công khai và hỗ trợ tham số cố định để tiện viết unit test xác định.
        public bool ExecuteBossActivePower(
            MonsterStats boss,
            PlayerRoomTracker playerTracker,
            PlayerStats playerStats,
            MansionGraph graphOverride = null,
            int? forcedSanityRollTotal = null)
        {
            // Không kích hoạt kỹ năng nếu Boss không tồn tại, đã bị hạ gục hoặc đang bị choáng
            if (boss == null || boss.Health <= 0 || boss.IsStunned)
                return false;

            // Tính khoảng cách theo số phòng giữa Boss và người chơi dựa trên đồ thị phòng
            MansionGraph graph = graphOverride != null ? graphOverride : MansionGraph.Instance;
            int roomDist = (graph != null && playerTracker != null && playerTracker.CurrentRoom != null && boss.CurrentRoom != null)
                ? graph.GetRoomDistance(boss.CurrentRoom, playerTracker.CurrentRoom)
                : (playerTracker != null && playerTracker.CurrentRoom == boss.CurrentRoom && boss.CurrentRoom != null ? 0 : -1);

            // Nhánh kỹ năng riêng của Kẻ Sát Nhân (Maniac)
            if (boss.Type == MonsterType.Maniac)
            {
                // Chỉ gầm rú khi người chơi ở trong phạm vi tối đa 2 phòng và dữ liệu chỉ số hợp lệ
                if (roomDist < 0 || roomDist > 2 || playerStats == null)
                    return false;

                // Lấy tối thiểu 1 xúc xắc Tinh Thần để người chơi tung kháng hiệu ứng
                int sanityDice = Mathf.Max(1, playerStats.Sanity);
                int[] rolls;
                int total;
                // Cho phép ép tổng xúc xắc khi chạy kiểm thử tự động
                if (forcedSanityRollTotal.HasValue)
                {
                    total = Mathf.Max(0, forcedSanityRollTotal.Value);
                    rolls = new[] { total };
                }
                else
                {
                    // Tung xúc xắc Tinh Thần thực tế thông qua DiceSystem
                    total = DiceSystem.RollTotal(sanityDice, "Maniac Roar Sanity Roll", out rolls);
                }

                // Kiểm tra xem người chơi có bị hoảng loạn do tổng nhỏ hơn ngưỡng yêu cầu không
                bool panicked = total < ManiacRoarPassThreshold;
                string summary = panicked
                    ? "Bạn hoảng loạn trước tiếng gầm của Kẻ Sát Nhân! Lượt tới bị mất -1 bước di chuyển!"
                    : "Bạn giữ vững tinh thần trước tiếng gầm man rợ của Kẻ Sát Nhân!";

                // Nếu thất bại thì gắn phạt -1 bước cho lượt di chuyển kế tiếp
                if (panicked)
                {
                    ApplyNextTurnStepPenalty(1);
                }

                // Ghi log chi tiết kết quả kỹ năng Sát Khí Gầm Rú
                Debug.LogWarning($"[TurnManager] Maniac Active Power 'Sát Khí Gầm Rú' (dist={roomDist}, roll={total}, panicked={panicked}).");
                // Phát âm thanh gầm và sóng chấn động khi chạy trong game thật
                if (Application.isPlaying)
                {
                    HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Boss_ManiacRoar);
                    HauntedMansion.Effects.GameFeedbackDirector.Instance?.PlayBossRoarShockwave(boss.transform.position);
                }

                // Nếu đang chơi thật và không ép kết quả test thì mở khay xúc xắc tương tác cho người chơi tự ném
                if (Application.isPlaying && UIManager.Instance != null && !forcedSanityRollTotal.HasValue)
                {
                    UIManager.Instance.ShowSingleRollDiceTray(
                        title: "KỸ NĂNG BOSS — SÁT KHÍ GẦM RÚ",
                        subtitle: $"Kẻ Sát Nhân gầm vang cách {roomDist} phòng! Tung {sanityDice} xúc xắc Tinh Thần (>= {ManiacRoarPassThreshold} chống hoảng loạn)",
                        rolls: rolls,
                        total: total,
                        outcomeSummary: summary,
                        autoDismissSeconds: 1.4f,
                        onFinished: null,
                        interactivePlayerThrow: true);
                }
                // Ngược lại chỉ hiện banner thông báo tóm tắt kết quả
                else if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowBanner($"SÁT KHÍ GẦM RÚ! {summary}", 4.2f);
                }

                // Trả về true vì kỹ năng đã được thực thi
                return true;
            }
            // Nhánh kỹ năng riêng của Ác Linh (Ghost)
            else if (boss.Type == MonsterType.Ghost)
            {
                // Cờ đánh dấu xem Ác Linh có thực hiện ít nhất một hiệu ứng nào trong lượt này không
                bool didAction = false;

                // 1. Tái sinh 1 Tay Sai nếu số lượng Tay Sai đang hoạt động < 2 (đảm bảo điều kiện thắng 5/5 Linh Lực luôn khả thi)
                if (HauntSpawnManager.Instance != null && HauntSpawnManager.Instance.CanSpawnMinion)
                {
                    // Ưu tiên sinh Tay Sai tại chính phòng hiện tại của Boss, dự phòng bằng phòng đầu tiên trên đồ thị
                    RoomZone spawnRoom = boss.CurrentRoom;
                    if (spawnRoom == null && graph != null && graph.AllRooms.Count > 0)
                        spawnRoom = graph.AllRooms[0];
                    if (spawnRoom != null)
                    {
                        MinionController spawned = HauntSpawnManager.Instance.SpawnMinion(spawnRoom, boss);
                        if (spawned != null)
                        {
                            didAction = true;
                        }
                    }
                }

                // 2. Nếu cách người chơi <= 2 phòng thì thu hẹp bán kính đèn pin người chơi (8m -> 4.5m) trong 1 lượt
                bool dimmed = false;
                if (roomDist >= 0 && roomDist <= 2)
                {
                    MansionLightingManager.Instance?.ApplyTemporaryLanternDim(4.5f, 1);
                    dimmed = true;
                    didAction = true;
                }

                // Phát hiệu ứng âm thanh phù hợp (tắt đèn hoặc triệu hồi Tay Sai) khi đang chơi thật
                if (didAction && Application.isPlaying)
                {
                    HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(
                        dimmed ? HauntedMansion.Audio.SoundId.Sfx_Boss_GhostSnuff : HauntedMansion.Audio.SoundId.Sfx_Minion_Spawn);
                }
                // Hiển thị banner cảnh báo tương ứng với các hiệu ứng vừa diễn ra
                if (didAction && UIManager.Instance != null)
                {
                    string msg = dimmed
                        ? "TẮT LỬA & TRIỆU HỒI! Ác Linh tái sinh Tay Sai và thu hẹp đèn pin của bạn còn 4.5m trong 1 lượt!"
                        : "TRIỆU HỒI ÂM BINH! Ác Linh vừa tái sinh thêm 1 Tay Sai mới trong dinh thự!";
                    UIManager.Instance.ShowBanner(msg, 4.5f);
                }

                // Ghi log chi tiết kết quả kỹ năng Tắt Lửa & Triệu Hồi
                Debug.LogWarning($"[TurnManager] Ghost Active Power 'Tắt Lửa & Triệu Hồi' (dist={roomDist}, dimmed={dimmed}, didAction={didAction}).");
                return didAction;
            }

            // Các loại quái không phải Boss không có kỹ năng chủ động này
            return false;
        }

        // Coroutine tuần tự chạy lượt di chuyển Boss, kỹ năng Boss mỗi 2 lượt, rồi tới lượt từng Tay Sai
        private IEnumerator ExecuteMonsterTurnRoutine()
        {
            // Khóa không cho chuyển lượt đè lên trong lúc coroutine đang chạy
            isProcessingTurn = true;
            // Tăng bộ đếm số lượt quái vật
            monsterTurnCount++;
            // Chuyển pha hiện tại sang lượt quái vật và thông báo sự kiện đổi pha
            currentPhase = TurnPhase.MonsterTurn;
            OnPhaseChanged?.Invoke(TurnPhase.MonsterTurn);

            // Khóa di chuyển người chơi trong toàn bộ lượt quái vật
            PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
            if (playerMovement != null)
            {
                playerMovement.SetMovementLocked(true);
            }

            // Ghi log đánh dấu bắt đầu lượt quái vật
            Debug.Log($"[TurnManager] === TURN {turnNumber}: MONSTER TURN #{monsterTurnCount} ===");

            // Tìm thông tin vị trí phòng và chỉ số người chơi
            PlayerRoomTracker playerTracker = FindAnyObjectByType<PlayerRoomTracker>();
            PlayerStats playerStats = FindAnyObjectByType<PlayerStats>();

            // Tạo nhịp nghỉ ngắn 0.4 giây trước khi Boss bắt đầu hành động
            yield return new WaitForSeconds(0.4f);
            // Ngừng ngay nếu trong lúc chờ pha Haunt đã kết thúc
            if (StopIfHauntEnded())
                yield break;

            // 1. Di chuyển Boss (Ác Linh hoặc Kẻ Sát Nhân) — tung 3 xúc xắc (tối thiểu 1 bước), tự ném nhanh
            MonsterStats boss = HauntSpawnManager.Instance?.SpawnedBoss;
            if (boss != null && boss.Health > 0)
            {
                MonsterController bossCtrl = boss.GetComponent<MonsterController>();
                if (bossCtrl != null)
                {
                    // Lưu trạng thái choáng và vị trí cũ trước khi thực hiện lượt để chạy hiệu ứng trượt
                    bool wasStunned = boss.IsStunned;
                    Vector3 bossStartPos = boss.transform.position;
                    // Thực thi logic AI di chuyển hoặc phục kích của Boss
                    bossCtrl.ExecuteTurn(playerTracker, playerStats);
                    // Nếu Boss không bị choáng, không phục kích và đã chuyển tới phòng đích thì lướt hình ảnh mượt và phát âm thanh
                    if (Application.isPlaying && !wasStunned && bossCtrl.LastAmbushResult == null && boss.CurrentRoom != null)
                    {
                        HauntedMansion.Effects.GameFeedbackDirector.Instance?.GlideMonsterToPosition(boss, bossStartPos, boss.CurrentRoom.GetCenterPosition(), 0.35f);
                        if (bossCtrl.LastMovementSteps > 0)
                        {
                            HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(
                                boss.Type == MonsterType.Maniac
                                    ? HauntedMansion.Audio.SoundId.Sfx_Boss_ManiacStep
                                    : HauntedMansion.Audio.SoundId.Sfx_Boss_GhostWhisper);
                        }
                    }

                    // Nếu Boss chỉ di chuyển bình thường (không mở màn phục kích), hiển thị khay xúc xắc tự động của Boss
                    if (!wasStunned && bossCtrl.LastAmbushResult == null &&
                        Application.isPlaying && UIManager.Instance != null && !StopIfHauntEnded())
                    {
                        string bossVn = VietnameseLocalization.GetMonsterDisplayName(boss.Type);
                        UIManager.Instance.ShowSingleRollDiceTray(
                            title: $"LƯỢT QUÁI VẬT — {bossVn.ToUpperInvariant()}",
                            subtitle: $"Tung {bossCtrl.GetMovementDiceCount()} xúc xắc di chuyển (tối thiểu 1 bước)",
                            rolls: bossCtrl.LastMovementRolls,
                            total: bossCtrl.LastMovementSteps,
                            outcomeSummary: $"{bossVn} di chuyển {bossCtrl.LastMovementSteps} bước!",
                            autoDismissSeconds: 0.9f,
                            onFinished: null,
                            interactivePlayerThrow: false);
                    }

                    // Chờ khay xúc xắc di chuyển của Boss hoặc màn đấu tay đôi phục kích đóng hẳn
                    yield return WaitForDiceTrayOrHauntEnd(6.0f);
                }

                // 1b. Cứ mỗi 2 lượt quái vật, kích hoạt kỹ năng chủ động của Boss nếu còn sống và không bị choáng
                if (!StopIfHauntEnded() && monsterTurnCount % 2 == 0 && boss != null && boss.Health > 0 && !boss.IsStunned)
                {
                    if (ExecuteBossActivePower(boss, playerTracker, playerStats))
                    {
                        // Chờ người chơi xem xong khay xúc xắc kháng kỹ năng (nếu có)
                        yield return WaitForDiceTrayOrHauntEnd(6.0f);
                    }
                }
            }

            // Nghỉ ngắn 0.25 giây trước khi chuyển sang các Tay Sai
            yield return new WaitForSeconds(0.25f);

            // Kiểm tra lại trạng thái Haunt sau thời gian chờ
            if (StopIfHauntEnded())
                yield break;

            // 2. Di chuyển lần lượt từng Tay Sai (tự động tung nhanh 1 xúc xắc)
            MinionController[] minions = FindObjectsByType<MinionController>();
            foreach (var minion in minions)
            {
                // Chỉ xử lý Tay Sai còn sống và tham chiếu chưa bị hủy
                if (minion != null && minion.Stats.Health > 0)
                {
                    // Lưu trạng thái choáng và tọa độ cũ để tạo chuyển động trượt mượt
                    bool wasStunned = minion.Stats.IsStunned;
                    Vector3 minionStartPos = minion.transform.position;
                    // Chạy lượt di chuyển/hành động của Tay Sai
                    minion.ExecuteTurn(playerTracker, playerStats);
                    // Nếu đang chơi thật và Tay Sai không bị choáng, trượt sprite sang phòng mới
                    if (Application.isPlaying && !wasStunned && minion != null && minion.Stats.Health > 0 && minion.Stats.CurrentRoom != null)
                    {
                        HauntedMansion.Effects.GameFeedbackDirector.Instance?.GlideMonsterToPosition(minion.Stats, minionStartPos, minion.Stats.CurrentRoom.GetCenterPosition(), 0.28f);
                    }
                    // Hiển thị nhanh kết quả 1 xúc xắc di chuyển của Tay Sai trên khay xúc xắc
                    if (!wasStunned && Application.isPlaying && UIManager.Instance != null && !StopIfHauntEnded())
                    {
                        UIManager.Instance.ShowSingleRollDiceTray(
                            title: "LƯỢT QUÁI VẬT — TAY SAI",
                            subtitle: "Tung 1 xúc xắc di chuyển",
                            rolls: minion.LastMovementRolls,
                            total: minion.LastMovementSteps,
                            outcomeSummary: $"Tay Sai di chuyển {minion.LastMovementSteps} bước.",
                            autoDismissSeconds: 0.75f,
                            onFinished: null,
                            interactivePlayerThrow: false);

                        // Đợi khay xúc xắc của Tay Sai tự đóng (tối đa 4 giây)
                        yield return WaitForDiceTrayOrHauntEnd(4.0f);
                    }
                    // Nhịp nghỉ ngắn giữa các Tay Sai
                    yield return new WaitForSeconds(0.15f);
                    // Thoát ngay nếu trận đấu đã kết thúc
                    if (StopIfHauntEnded())
                        yield break;
                }
            }

            // Nghỉ ngắn 0.25 giây trước khi trả lượt về cho người chơi
            yield return new WaitForSeconds(0.25f);

            // Chờ bất kỳ bẫy đèn chùm Hầm Rượu nào đang rơi hoàn tất trước khi mở lượt mới
            while (WineCellarTrap.IsAnyTrapDropping)
            {
                yield return null;
            }

            // Đảm bảo trận đấu vẫn đang ở pha Haunt rồi mới bắt đầu lượt người chơi tiếp theo
            if (StopIfHauntEnded())
                yield break;

            // Trả lượt lại cho người chơi và tung xúc xắc tốc độ mới
            StartPlayerTurn();
        }

        // Chờ đến khi khay xúc xắc đóng, pha Haunt kết thúc hoặc hết thời gian chờ tối đa
        private IEnumerator WaitForDiceTrayOrHauntEnd(float maxWaitSeconds)
        {
            // Bộ đếm thời gian chờ (không bị ảnh hưởng bởi Time.timeScale)
            float waited = 0f;
            // Tiếp tục lặp miễn là modal khay xúc xắc vẫn đang mở
            while (ModalInputLock.IsModalOpen(ModalInputLock.DiceTray))
            {
                // Ngắt chờ ngay khi Haunt kết thúc
                if (StopIfHauntEnded())
                    yield break;

                // Kiểm tra xem khay có đang chờ người chơi tự bấm/kéo ném xúc xắc hay không
                bool waitingForManualThrow = UIManager.Instance != null &&
                                             UIManager.Instance.DiceTrayView != null &&
                                             UIManager.Instance.DiceTrayView.IsWaitingForPlayerThrow;
                // Chỉ tính timeout khi không phải đang đợi người chơi thao tác ném thủ công
                if (!waitingForManualThrow)
                {
                    waited += Time.unscaledDeltaTime;
                    // Thoát vòng lặp nếu vượt ngưỡng chờ tối đa để tránh treo lượt
                    if (waited >= maxWaitSeconds)
                        break;
                }
                // Đợi sang frame tiếp theo rồi kiểm tra lại
                yield return null;
            }
        }

        // Kiểm tra xem pha Haunt đã dừng chưa; nếu đã dừng thì mở khóa cờ isProcessingTurn và báo true
        private bool StopIfHauntEnded()
        {
            // Vẫn đang trong pha Haunt thì chưa cần dừng
            if (IsHauntActive)
                return false;

            // Đã thoát pha Haunt nên mở khóa cờ xử lý để tránh kẹt trạng thái
            isProcessingTurn = false;
            return true;
        }
    }
}
