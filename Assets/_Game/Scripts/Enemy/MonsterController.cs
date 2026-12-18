using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Combat;
using HauntedMansion.Dice;
using HauntedMansion.Player;

namespace HauntedMansion.Enemy
{
    // Lớp cơ sở điều khiển hành vi di chuyển và giao tranh phục kích của quái/Boss theo lượt.
    [RequireComponent(typeof(MonsterStats))]
    public class MonsterController : MonoBehaviour
    {
        // Tham chiếu lưu đệm tới component chứa chỉ số của quái.
        protected MonsterStats stats;

        // Thuộc tính truy cập MonsterStats, tự tìm trên cùng GameObject nếu chưa được gán.
        public MonsterStats Stats
        {
            get
            {
                // Nếu biến lưu đệm còn trống thì lấy từ GameObject hiện tại.
                if (stats == null)
                    stats = GetComponent<MonsterStats>();
                // Trả về đối tượng chỉ số của quái.
                return stats;
            }
        }

        // Mảng kết quả từng viên xúc xắc di chuyển ở lượt gần nhất.
        public int[] LastMovementRolls { get; protected set; } = System.Array.Empty<int>();
        // Tổng số bước di chuyển thực tế ở lượt gần nhất.
        public int LastMovementSteps { get; protected set; } = 0;
        // Kết quả cuộc đấu xúc xắc phục kích gần nhất (nếu có).
        public DuelResult? LastAmbushResult { get; protected set; }

        // Hàm Unity khởi tạo tham chiếu MonsterStats ngay khi quái được tạo ra.
        protected virtual void Awake()
        {
            // Lấy sẵn component MonsterStats nếu chưa được gán từ trước.
            if (stats == null)
                stats = GetComponent<MonsterStats>();
        }

        // Xác định số xúc xắc di chuyển quái được tung trong lượt của mình:
        // - Maniac tung 3 viên (tối thiểu 1 bước, cân bằng cho mặt [0,0,0,1,1,2], trung bình ~2.1 phòng/lượt).
        // - Ghost tung 3 viên (tối thiểu 1 bước).
        // - Các quái khác mặc định tung theo chỉ số Speed.
        public virtual int GetMovementDiceCount()
        {
            // Nếu thiếu dữ liệu chỉ số thì tạm dùng mặc định 3 viên xúc xắc.
            if (Stats == null)
                return 3;

            // Chọn số viên xúc xắc dựa theo loại quái/Boss.
            switch (Stats.Type)
            {
                case MonsterType.Maniac:
                    // Maniac luôn tung 3 viên xúc xắc di chuyển.
                    return 3;
                case MonsterType.Ghost:
                    // Ghost luôn tung 3 viên xúc xắc di chuyển.
                    return 3;
                default:
                    // Các quái khác dùng Speed nhưng đảm bảo ít nhất 1 viên.
                    return Mathf.Max(1, Stats.Speed);
            }
        }

        // Tung xúc xắc để tính số bước di chuyển cho quái và lưu lại lịch sử kết quả.
        public virtual int RollMovementSteps(out int[] rolls)
        {
            // Lấy số viên xúc xắc tương ứng với loại quái hiện tại.
            int diceCount = GetMovementDiceCount();
            // Tạo nhãn mô tả ngữ cảnh tung xúc xắc để ghi log/hiển thị.
            string context = Stats != null ? $"{Stats.Type} Movement Roll" : "Monster Movement Roll";
            // Gọi hệ thống xúc xắc tung tổng điểm và xuất ra từng mặt xúc xắc.
            int raw = DiceSystem.RollTotal(diceCount, context, out rolls);
            // Đảm bảo quái luôn đi được tối thiểu 1 bước mỗi lượt.
            int steps = Mathf.Max(1, raw);
            // Lưu lại mảng mặt xúc xắc và tổng số bước để UI hoặc test kiểm tra.
            LastMovementRolls = rolls;
            LastMovementSteps = steps;
            // Trả về số bước di chuyển hợp lệ.
            return steps;
        }

        // Thực thi toàn bộ lượt của quái: kiểm tra choáng, tung bước đi, đuổi theo phòng người chơi và phục kích.
        // Được gọi bởi TurnManager trong pha lượt của quái.
        public virtual void ExecuteTurn(
            PlayerRoomTracker playerTracker,
            PlayerStats playerStats,
            int? forcedMoveSteps = null,
            int? forcedAmbushPlayerRoll = null,
            int? forcedAmbushMonsterRoll = null)
        {
            // Xóa kết quả phục kích cũ trước khi bắt đầu lượt mới.
            LastAmbushResult = null;

            // Bỏ qua lượt nếu thiếu chỉ số hoặc quái đã hết máu.
            if (Stats == null || Stats.Health <= 0)
                return;

            // Nếu quái đang bị choáng thì giảm số lượt choáng và bỏ qua lượt này.
            if (Stats.IsStunned)
            {
                Stats.TickStun(); // Giảm bộ đếm số lượt bị choáng còn lại của quái đi 1
                Debug.Log($"[MonsterController] {Stats.Type} is stunned and skips turn."); // Ghi log lên Console thông báo quái đang choáng nên bị bỏ qua lượt
                return; // Kết thúc lượt quái ngay lập tức, không cho di chuyển hay tấn công
            }

            if (playerTracker == null || playerTracker.CurrentRoom == null) // Kiểm tra nếu thiếu tracker người chơi hoặc chưa rõ phòng hiện tại
                return; // Thoát lượt an toàn vì chưa xác định được phòng của Player

            RoomZone playerRoom = playerTracker.CurrentRoom; // Lấy phòng hiện tại của Player làm mục tiêu để quái tìm đường đuổi

            // Tung xúc xắc di chuyển cho quái (GetMovementDiceCount trả về 3 viên cho Maniac/Ghost, tối thiểu 1 bước)
            int moves; // Khai báo biến lưu số bước đi được phép của quái trong lượt này
            if (forcedMoveSteps.HasValue) // Kiểm tra có tham số ép số bước di chuyển cố định (dùng khi test) không
            {
                moves = Mathf.Max(0, forcedMoveSteps.Value); // Dùng số bước ép buộc và đảm bảo giá trị không bị âm
                // Lưu số bước và mảng xúc xắc giả lập để đồng bộ trạng thái kiểm tra.
                LastMovementSteps = moves;
                LastMovementRolls = new[] { moves };
            }
            else
            {
                // Tung xúc xắc ngẫu nhiên để xác định số bước đi trong lượt này.
                moves = RollMovementSteps(out _);
            }

            // Chỉ tìm đường di chuyển khi quái chưa ở cùng phòng người chơi và bản đồ MansionGraph đã sẵn sàng.
            if (Stats.CurrentRoom != playerRoom && MansionGraph.Instance != null)
            {
                // Lặp từng bước một theo tổng số bước đi đã tung được.
                for (int i = 0; i < moves; i++)
                {
                    // Nếu đã đuổi kịp phòng người chơi thì dừng ngay để không đi quá.
                    if (Stats.CurrentRoom == playerRoom)
                        break;

                    List<RoomZone> path = MansionGraph.Instance.FindShortestPath(Stats.CurrentRoom, playerRoom); // Tìm đường ngắn nhất bằng BFS từ phòng hiện tại của boss tới người chơi.
                    if (path != null && path.Count > 1) // Kiểm tra có đường đi và boss chưa đứng cùng phòng đích.
                    {
                        Stats.SetCurrentRoom(path[1]); // Di chuyển boss bước sang phòng kế tiếp path[1] trên đường ngắn nhất.
                        Debug.Log($"[MonsterController] {Stats.Type} moved to '{path[1].roomName}' ({i + 1}/{moves})"); // Ghi log tiến độ từng bước di chuyển của boss trong lượt.
                    }
                    else // Nhánh xử lý khi không tìm được đường đi hoặc đã tới nơi.
                    {
                        break; // Thoát khỏi vòng lặp bước đi của boss trong lượt này.
                    }
                }
            }

            // Nếu boss bước vào hoặc đang đứng cùng phòng người chơi, kích hoạt đụng độ xúc xắc.
            if (Stats.CurrentRoom == playerRoom) // Kiểm tra boss và người chơi hiện có chung một phòng không.
            {
                // Gọi hàm xử lý trận phục kích xúc xắc với người chơi.
                OnReachedPlayerRoom(playerTracker, playerStats, forcedAmbushPlayerRoll, forcedAmbushMonsterRoll);
            }
        }

        // Kích hoạt trận đấu xúc xắc phục kích khi quái vào cùng phòng với người chơi.
        protected virtual void OnReachedPlayerRoom(
            PlayerRoomTracker playerTracker,
            PlayerStats playerStats,
            int? forcedPlayerRoll = null,
            int? forcedMonsterRoll = null)
        {
            // Bỏ qua nếu thiếu thông tin chỉ số người chơi hoặc quái.
            if (playerStats == null || Stats == null)
                return;

            // Ghi log thông báo quái đã tiếp cận phòng của người chơi và bắt đầu đụng độ.
            Debug.Log($"[MonsterController] {Stats.Type} reached Player's room! Launching Boss Ambush Dice Duel.");
            // Tìm instance DiceCombatSystem đang hoạt động (ưu tiên Singleton, dự phòng tìm trong Scene).
            DiceCombatSystem combat = DiceCombatSystem.Instance != null
                ? DiceCombatSystem.Instance
                : FindAnyObjectByType<DiceCombatSystem>();

            // Lấy component di chuyển của người chơi (nếu có) để hỗ trợ đẩy lùi/khóa di chuyển sau đụng độ.
            PlayerMovement playerMovement = playerTracker != null
                ? playerTracker.GetComponent<PlayerMovement>()
                : null;

            // Nếu scene đã có sẵn DiceCombatSystem thì chạy trực tiếp trận phục kích.
            if (combat != null)
            {
                // Thực thi đấu xúc xắc phục kích giữa Boss và người chơi rồi lưu kết quả.
                LastAmbushResult = combat.ExecuteBossAmbushDuel(
                    playerStats, Stats, playerTracker, playerMovement,
                    null, MansionGraph.Instance,
                    forcedPlayerRoll, forcedMonsterRoll);
            }
            else
            {
                // Phương án dự phòng chạy tạm khi không có DiceCombatSystem trong unit test cô lập.
                GameObject tempHost = new GameObject("_TempAmbushCombat");
                DiceCombatSystem tempCombat = tempHost.AddComponent<DiceCombatSystem>();
                // Chạy trận phục kích qua component tạm vừa tạo.
                LastAmbushResult = tempCombat.ExecuteBossAmbushDuel(
                    playerStats, Stats, playerTracker, playerMovement,
                    null, MansionGraph.Instance,
                    forcedPlayerRoll, forcedMonsterRoll);
                // Dọn sạch object tạm theo đúng ngữ cảnh đang chạy Play mode hay Edit mode.
                if (Application.isPlaying) Destroy(tempHost);
                else DestroyImmediate(tempHost);
            }
        }
    }
}
