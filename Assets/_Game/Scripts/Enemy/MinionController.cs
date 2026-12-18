using System;
using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Dice;
using HauntedMansion.Items;
using HauntedMansion.Player;

namespace HauntedMansion.Enemy
{
    // Hai trạng thái hành vi AI của Tay Sai: săn đuổi người chơi hoặc quay về hiến tế cho Ác Linh.
    public enum MinionAIState
    {
        ChasingPlayer,
        ReturningToGhost
    }

    // Điều khiển AI, chuyển đổi trạng thái theo túi đồ và thực thi lượt đi của Tay Sai.
    [RequireComponent(typeof(MonsterStats))]
    public class MinionController : MonoBehaviour
    {
        private MonsterStats stats;
        private MonsterStats ghostReference;

        // Trả về component MonsterStats của Tay Sai; tự tìm hoặc thêm mới kèm chỉ số mặc định nếu còn thiếu.
        public MonsterStats Stats
        {
            get
            {
                // Nếu chưa cache tham chiếu stats thì tiến hành lấy trên cùng GameObject
                if (stats == null)
                {
                    stats = GetComponent<MonsterStats>();
                    // Nếu đối tượng chưa có MonsterStats thì tự gắn thêm và cấu hình chỉ số Tay Sai mặc định
                    if (stats == null)
                    {
                        stats = gameObject.AddComponent<MonsterStats>();
                        stats.Configure(MonsterType.Minion, mightVal: 1, speedVal: 1, soulVal: 0, gunImmunity: false);
                    }
                }
                // Trả về tham chiếu chỉ số đã sẵn sàng
                return stats;
            }
        }
        public MonsterStats GhostReference => ghostReference;
        public MinionAIState CurrentAIState { get; private set; } = MinionAIState.ChasingPlayer;
        public int[] LastMovementRolls { get; private set; } = System.Array.Empty<int>();
        public int LastMovementSteps { get; private set; } = 0;

        public event Action<MinionAIState> OnAIStateChanged;
        public event Action OnSacrificedToGhost;

        // Khởi tạo và cấu hình bộ chỉ số cơ bản cho Tay Sai khi đối tượng được tạo.
        private void Awake()
        {
            // Lấy component MonsterStats gắn bắt buộc trên GameObject
            stats = GetComponent<MonsterStats>();
            // Thiết lập loại quái Minion với sức mạnh 1, tốc độ 1, không có Linh Hồn và nhận sát thương súng
            stats.Configure(MonsterType.Minion, mightVal: 1, speedVal: 1, soulVal: 0, gunImmunity: false);
        }

        // Đăng ký nghe sự kiện đổi túi đồ và đánh giá trạng thái AI ngay lúc bắt đầu.
        private void Start()
        {
            // Gắn handler lắng nghe biến động số lượng đồ rương của người chơi
            SubscribeToInventory();
            // Cập nhật trạng thái AI ban đầu dựa theo túi đồ hiện tại
            EvaluateAIState();
        }

        // Đảm bảo đăng ký lại sự kiện túi đồ và đánh giá lại AI mỗi khi đối tượng được bật.
        private void OnEnable()
        {
            // Gắn lại listener để không bỏ lỡ thay đổi đồ rương khi Tay Sai tái kích hoạt
            SubscribeToInventory();
            // Kiểm tra ngay xem cần săn đuổi người chơi hay quay về hiến tế
            EvaluateAIState();
        }

        // Hủy đăng ký sự kiện túi đồ khi đối tượng tạm bị tắt để tránh rò rỉ tham chiếu.
        private void OnDisable()
        {
            // Ngắt listener khỏi InventoryManager
            UnsubscribeFromInventory();
        }

        // Hủy đăng ký sự kiện túi đồ khi đối tượng bị phá hủy hoàn toàn.
        private void OnDestroy()
        {
            // Ngắt listener nhằm tránh gọi vào đối tượng đã bị hủy
            UnsubscribeFromInventory();
        }

        // Đăng ký hàm EvaluateAIState vào sự kiện OnInventoryChanged (tránh đăng ký trùng lặp).
        public void SubscribeToInventory()
        {
            // Chỉ đăng ký khi Singleton InventoryManager đang tồn tại
            if (InventoryManager.Instance != null)
            {
                // Gỡ trước rồi mới cộng thêm để đảm bảo handler chỉ xuất hiện đúng một lần
                InventoryManager.Instance.OnInventoryChanged -= EvaluateAIState;
                InventoryManager.Instance.OnInventoryChanged += EvaluateAIState;
            }
        }

        // Hủy đăng ký hàm EvaluateAIState khỏi sự kiện OnInventoryChanged.
        public void UnsubscribeFromInventory()
        {
            // Kiểm tra InventoryManager còn tồn tại trước khi gỡ sự kiện
            if (InventoryManager.Instance != null)
            {
                // Ngắt kết nối handler cập nhật trạng thái AI
                InventoryManager.Instance.OnInventoryChanged -= EvaluateAIState;
            }
        }

        // Gán trực tiếp tham chiếu tới Boss Ác Linh để Tay Sai biết đường quay về hiến tế.
        public void SetGhostReference(MonsterStats ghost)
        {
            // Lưu lại tham chiếu MonsterStats của Ác Linh
            ghostReference = ghost;
        }

        // Đánh giá trạng thái AI Tay Sai theo thời gian thực:
        // - Người chơi có dưới 2 vật phẩm rương (không tính súng khởi đầu starting_revolver): ChasingPlayer.
        // - Người chơi có từ 2 vật phẩm rương trở lên: ReturningToGhost (đổi ngay khi nhặt món thứ 2).
        public void EvaluateAIState()
        {
            // Đảm bảo luôn đang lắng nghe sự kiện thay đổi túi đồ
            SubscribeToInventory();
            // Đếm số lượng vật phẩm rương (không tính đồ khởi đầu) trong túi người chơi
            int chestItemCount = InventoryManager.Instance != null ? InventoryManager.Instance.NonStartingItemCount : 0;
            // Xác định trạng thái mục tiêu: >= 2 món thì quay về Ác Linh, ngược lại tiếp tục truy đuổi
            MinionAIState targetState = chestItemCount >= 2 ? MinionAIState.ReturningToGhost : MinionAIState.ChasingPlayer;

            // Chỉ chuyển trạng thái và phát sự kiện khi trạng thái mới khác trạng thái hiện tại
            if (targetState != CurrentAIState)
            {
                // Cập nhật trạng thái AI mới
                CurrentAIState = targetState;
                // In cảnh báo ghi nhận thời điểm Tay Sai đổi mục tiêu
                Debug.LogWarning($"[MinionController] Minion AI state dynamically shifted to: {CurrentAIState} (Non-Starting Chest Items = {chestItemCount})");
                // Phát sự kiện cho UI hoặc hiệu ứng khác phản ứng theo trạng thái AI mới
                OnAIStateChanged?.Invoke(CurrentAIState);
            }
        }

        // Thực thi lượt đi của Tay Sai bằng 1 xúc xắc D6 đặc biệt [0, 0, 1, 1, 1, 2].
        // - Nếu người chơi cầm <= 1 món đồ rương: đuổi theo người chơi, chạm vào gây -1 lên một chỉ số ngẫu nhiên.
        // - Nếu người chơi cầm > 1 món đồ rương: chạy về phía Ác Linh, chạm vào sẽ hiến tế (+1 Linh Hồn cho Ác Linh).
        public void ExecuteTurn(PlayerRoomTracker playerTracker, PlayerStats playerStats, StatType? forcedStatDamage = null, int? forcedDieRoll = null)
        {
            // Bỏ qua lượt nếu Tay Sai chưa có chỉ số hoặc đã hết máu
            if (stats == null || stats.Health <= 0)
                return;

            // Nếu đang bị choáng thì giảm bộ đếm choáng và bỏ qua lượt đi này
            if (stats.IsStunned)
            {
                stats.TickStun();
                Debug.Log("[MinionController] Minion is stunned and skips turn.");
                return;
            }

            // Không thể di chuyển hay kiểm tra va chạm nếu thiếu tracker hoặc phòng hiện tại của người chơi
            if (playerTracker == null || playerTracker.CurrentRoom == null)
                return;

            // Đánh giá lại trạng thái AI mới nhất trước khi di chuyển
            EvaluateAIState();

            // Tung 1 viên xúc xắc D6 đặc biệt để lấy số bước di chuyển [0, 0, 1, 1, 1, 2]
            int steps;
            if (forcedDieRoll.HasValue)
            {
                // Dùng giá trị xúc xắc ép sẵn (phục vụ kiểm thử xác định)
                steps = forcedDieRoll.Value;
                LastMovementRolls = new[] { steps };
            }
            else
            {
                // Tung ngẫu nhiên 1 viên xúc xắc qua DiceSystem và lưu lại mảng mặt xúc xắc
                steps = DiceSystem.RollTotal(1, "Minion Movement Roll", out int[] mRolls);
                LastMovementRolls = mRolls;
            }
            // Ghi nhận số bước di chuyển gần nhất để hiển thị hoặc kiểm tra
            LastMovementSteps = steps;
            Debug.Log($"[MinionController] Minion rolled {steps} movement steps.");

            // Tự tìm lại tham chiếu Boss Ác Linh trong scene nếu đang bị thiếu
            if (ghostReference == null)
            {
                // Quét tất cả quái đang hoạt động trong scene
                MonsterStats[] allMonsters = FindObjectsByType<MonsterStats>();
                foreach (var m in allMonsters)
                {
                    // Chọn Ác Linh đầu tiên còn sống làm đích hiến tế rồi thoát vòng lặp
                    if (m != null && m.Type == MonsterType.Ghost && m.Health > 0)
                    {
                        ghostReference = m;
                        break;
                    }
                }
            }

            // Chọn phòng đích: nếu đang săn đuổi hoặc không có Ác Linh hợp lệ thì nhắm tới phòng người chơi, ngược lại nhắm tới phòng Ác Linh
            RoomZone targetRoom = (CurrentAIState == MinionAIState.ChasingPlayer || ghostReference == null || ghostReference.CurrentRoom == null)
                ? playerTracker.CurrentRoom
                : ghostReference.CurrentRoom;

            // Ghi log trạng thái AI, tên phòng đích và số bước sẽ đi
            Debug.Log($"[MinionController] Minion AI: {CurrentAIState}. Target room: '{targetRoom?.roomName}'. Steps: {steps}.");

            // Di chuyển từng bước theo đường đi ngắn nhất nếu có đủ số bước, đồ thị, phòng xuất phát và phòng đích
            if (steps > 0 && MansionGraph.Instance != null && stats.CurrentRoom != null && targetRoom != null)
            {
                // Lặp đúng số bước đã tung được
                for (int i = 0; i < steps; i++)
                {
                    // Dừng sớm nếu Tay Sai đã tới đúng phòng mục tiêu
                    if (stats.CurrentRoom == targetRoom)
                        break;

                    List<RoomZone> path = MansionGraph.Instance.FindShortestPath(stats.CurrentRoom, targetRoom); // Tìm đường đi ngắn nhất theo BFS từ phòng tay sai tới phòng mục tiêu.
                    if (path != null && path.Count > 1) // Đảm bảo tìm thấy lộ trình hợp lệ và còn ít nhất một bước đi.
                    {
                        stats.SetCurrentRoom(path[1]); // Cho tay sai bước tiến 1 ô vào phòng kế tiếp path[1].
                    }
                    else // Nhánh khi không còn đường đi tiếp hoặc đã chạm mục tiêu.
                    {
                        break; // Ngắt vòng lặp di chuyển của tay sai trong lượt hiện tại.
                    }
                }
            }

            // Kiểm tra điều kiện chạm mặt sau khi tay sai di chuyển xong.
            if (CurrentAIState == MinionAIState.ChasingPlayer) // Kiểm tra xem tay sai có đang ở trạng thái săn đuổi người chơi không.
            {
                // Nếu Tay Sai đứng chung phòng với người chơi và PlayerStats hợp lệ thì gây sát thương
                if (stats.CurrentRoom == playerTracker.CurrentRoom && playerStats != null)
                {
                    // Chọn chỉ số bị trừ: dùng chỉ số ép sẵn nếu có, ngược lại chọn ngẫu nhiên trong 3 chỉ số (0..2)
                    StatType statToDamage = forcedStatDamage ?? (StatType)UnityEngine.Random.Range(0, 3);
                    Debug.LogWarning($"[MinionController] Minion caught Player! Inflicting -1 {statToDamage}.");
                    // Trừ 1 điểm vào chỉ số đã chọn của người chơi
                    playerStats.TakeDamage(statToDamage, 1);
                }
            }
            else // Nhánh trạng thái ReturningToGhost: quay về hiến tế cho Ác Linh
            {
                // Nếu Tay Sai đã vào cùng phòng với Ác Linh còn tham chiếu thì thực hiện hiến tế
                if (ghostReference != null && stats.CurrentRoom == ghostReference.CurrentRoom)
                {
                    Debug.LogWarning("[MinionController] Minion returned to Ghost! Ghost gains +1 Soul Power (Sacrifice).");
                    // Phát hiệu ứng âm thanh hiến tế Tay Sai (nếu AudioManager tồn tại)
                    HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Minion_Sacrifice);
                    // Cộng thêm 1 Sức Mạnh Linh Hồn cho Ác Linh
                    ghostReference.AddSoulPower(1);
                    // Phát sự kiện báo hiệu Tay Sai đã hiến tế thành công
                    OnSacrificedToGhost?.Invoke();

                    // Tay Sai tự hủy sau khi được Ác Linh hấp thụ (tùy Play Mode hay Edit Mode)
                    if (Application.isPlaying)
                        Destroy(gameObject);
                    else
                        DestroyImmediate(gameObject);
                }
            }
        }
    }
}
