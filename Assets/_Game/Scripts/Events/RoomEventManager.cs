using System;
using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Core;
using HauntedMansion.Dice;
using HauntedMansion.Items;
using HauntedMansion.Map;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

namespace HauntedMansion.Events
{
    // Quản lý 7 sự kiện phòng theo phong cách Betrayal:
    // - Mỗi phòng trong 7 phòng chỉ kích hoạt tối đa 1 lần trong mỗi ván chơi.
    // - Xử lý tung xúc xắc (Cao từ 4 trở lên: +1 chỉ số, Trung bình = 3: trung tính, Thấp từ 2 trở xuống: -1 chỉ số).
    // - Luật roguelite khắc nghiệt: nếu một chỉ số tụt về 0 (kể cả khi đang Thám hiểm), Game Over ngay lập tức.
    // - Kích hoạt hiệu ứng bẫy gai 5 khung hình ở Hầm Mộ (Crypt) khi thất bại, trao manh mối Thư Viện (LibraryClue),
    //   và ghi nhật ký mọi sự kiện đã hoàn thành vào QuestJournalManager.
    public class RoomEventManager : MonoBehaviour
    {
        // Singleton truy cập toàn cục tới bộ quản lý sự kiện phòng.
        public static RoomEventManager Instance { get; private set; }

        // Tập hợp khóa các phòng đã hoàn tất sự kiện (không phân biệt chữ hoa/thường).
        private readonly HashSet<string> completedRoomKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Số lượng sự kiện phòng đã hoàn thành trong ván hiện tại.
        public int CompletedEventsCount => completedRoomKeys.Count;

        // Sự kiện phát ra kèm kết quả chi tiết sau khi giải quyết một sự kiện phòng.
        public event Action<RoomEventOutcomeResult> OnRoomEventResolved;
        // Sự kiện phát ra kèm khóa phòng chuẩn hóa khi phòng đó vừa hoàn tất sự kiện.
        public event Action<string> OnRoomEventCompletedKey;

        // Gán trực tiếp singleton instance (phục vụ khởi tạo thủ công hoặc kiểm thử).
        public static void SetInstance(RoomEventManager instance)
        {
            // Lưu tham chiếu instance được truyền vào.
            Instance = instance;
        }

        // Đăng ký singleton khi đối tượng được nạp; hủy bản trùng lặp nếu đã tồn tại.
        private void Awake()
        {
            // Nếu chưa có instance nào thì đặt đối tượng này làm singleton.
            if (Instance == null)
            {
                Instance = this;
            }
            // Nếu đã có một instance khác thì hủy GameObject này để tránh trùng lặp.
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        // Dọn dẹp tham chiếu singleton khi đối tượng bị phá hủy.
        private void OnDestroy()
        {
            // Chỉ xóa Instance nếu nó đang trỏ tới chính đối tượng này.
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // Xóa danh sách các phòng đã hoàn tất sự kiện để chuẩn bị cho ván chơi mới.
        public void ResetForNewRun()
        {
            // Làm trống toàn bộ tập khóa phòng đã làm sự kiện.
            completedRoomKeys.Clear();
        }

        // Kiểm tra xem sự kiện của phòng tương ứng đã được hoàn thành hay chưa.
        public bool IsEventCompleted(string roomName)
        {
            // Chuẩn hóa tên phòng về khóa thống nhất để tra cứu chính xác.
            string norm = VietnameseLocalization.NormalizeRoomKey(roomName);
            // Hợp lệ khi khóa không rỗng và đã tồn tại trong danh sách hoàn tất.
            return !string.IsNullOrEmpty(norm) && completedRoomKeys.Contains(norm);
        }

        // Tính số viên xúc xắc người chơi được tung cho sự kiện dựa trên chỉ số yêu cầu của phòng.
        public int GetPlayerDiceCountForEvent(RoomEventDefinition def, PlayerStats stats, InventoryManager inv = null)
        {
            // Nếu không có dữ liệu định nghĩa sự kiện thì trả về tối thiểu 1 viên.
            if (def == null)
                return 1;

            // Nếu chưa tìm thấy PlayerStats thì dùng mức mặc định 3 viên.
            if (stats == null)
                return 3;

            // Lấy chỉ số tương ứng với loại kiểm tra của sự kiện và kẹp tối thiểu 1 viên xúc xắc.
            switch (def.rollStat)
            {
                case StatType.Might:
                    // Kiểm tra Sức Mạnh (Might).
                    return Mathf.Max(1, stats.Might);
                case StatType.Sanity:
                    // Kiểm tra Tinh Thần (Sanity).
                    return Mathf.Max(1, stats.Sanity);
                case StatType.Speed:
                    // Kiểm tra Tốc Độ hiệu dụng (có tính vật phẩm trong túi đồ).
                    return Mathf.Max(1, stats.GetEffectiveSpeed(inv != null ? inv : InventoryManager.Instance));
                default:
                    // Dự phòng 3 viên cho trường hợp loại chỉ số không xác định.
                    return 3;
            }
        }

        // Mở giao diện bức thư sự kiện trên giấy da cho phòng chỉ định.
        // Khi người chơi xác nhận tung, hàm mở khay xúc xắc 2.5D và áp dụng kết quả.
        public bool BeginRoomEventInteraction(
            string roomName,
            RoomPiece roomPiece = null,
            PlayerStats playerStats = null,
            Action<RoomEventOutcomeResult> onCompleted = null)
        {
            // Tra cứu định nghĩa sự kiện theo tên phòng; thoát nếu phòng không có sự kiện.
            if (!RoomEventCatalog.TryGetEvent(roomName, out RoomEventDefinition def))
                return false;

            // Không cho kích hoạt lại nếu sự kiện của phòng này đã hoàn tất.
            if (IsEventCompleted(roomName))
                return false;

            // Chặn tương tác sự kiện khi ván chơi đã kết thúc (Game Over hoặc Chiến thắng).
            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
                return false;

            // Lấy PlayerStats được truyền vào hoặc tự tìm trong scene.
            PlayerStats stats = playerStats != null ? playerStats : FindAnyObjectByType<PlayerStats>();
            // Không mở sự kiện nếu người chơi đã tử vong.
            if (stats != null && stats.IsDead)
                return false;

            // Tính số lượng xúc xắc người chơi sẽ tung cho sự kiện này.
            int diceCount = GetPlayerDiceCountForEvent(def, stats);

            // Trong Play Mode có UIManager thì hiển thị bức thư sự kiện để người chơi xác nhận tung.
            if (Application.isPlaying && UIManager.Instance != null)
            {
                UIManager.Instance.ShowRoomEventLetter(
                    def,
                    diceCount,
                    onRollConfirmed: () =>
                    {
                        // Sau khi người chơi bấm xác nhận trên thư, chạy bước tung xúc xắc trên khay.
                        ExecuteRoomEventRollWithTray(def, roomPiece, stats, onCompleted);
                    });
                return true;
            }

            // Phương án dự phòng ở EditMode / chạy không giao diện: giải quyết đồng bộ ngay lập tức.
            RoomEventOutcomeResult outcome = ResolveRoomEventImmediate(roomName, roomPiece, stats);
            // Báo kết quả cho callback nếu có người lắng nghe.
            onCompleted?.Invoke(outcome);
            return true;
        }

        // Thực hiện tung xúc xắc cho sự kiện phòng, hiển thị khay xúc xắc rồi áp dụng kết quả sau khi xong hoạt ảnh.
        private void ExecuteRoomEventRollWithTray(
            RoomEventDefinition def,
            RoomPiece roomPiece,
            PlayerStats stats,
            Action<RoomEventOutcomeResult> onCompleted)
        {
            // Kiểm tra lại phòng tránh trường hợp sự kiện vừa bị hoàn tất trùng.
            if (IsEventCompleted(def.roomKey))
                return;

            // Lấy số xúc xắc, tung ngẫu nhiên và đánh giá bậc kết quả (Cao / TB / Thấp).
            int diceCount = GetPlayerDiceCountForEvent(def, stats);
            int total = DiceSystem.RollTotal(diceCount, $"Room Event Roll: {def.roomKey}", out int[] rolls);
            RoomEventOutcomeResult outcome = RoomEventCatalog.EvaluateOutcome(def, rolls, total);

            // Soạn dòng phụ đề mô tả số xúc xắc, chỉ số và các mốc điểm kết quả.
            string subtitle = $"Tung {diceCount} xúc xắc {VietnameseLocalization.GetStatDisplayName(def.rollStat)} " +
                              $"(Cao >= {RoomEventCatalog.HighTierMinRoll} | TB = {RoomEventCatalog.MidTierRoll} | Thấp <= {RoomEventCatalog.LowTierMaxRoll})";

            // Nếu đang ở Play Mode và có UIManager thì hiển thị khay xúc xắc cho người chơi tương tác.
            if (Application.isPlaying && UIManager.Instance != null)
            {
                UIManager.Instance.ShowSingleRollDiceTray(
                    title: $"{def.roomDisplayNameVn.ToUpperInvariant()} — {def.eventTitleVn}",
                    subtitle: subtitle,
                    rolls: rolls,
                    total: total,
                    outcomeSummary: outcome.outcomeTextVn,
                    autoDismissSeconds: 0f,
                    onFinished: () =>
                    {
                        // Sau khi khay xúc xắc đóng lại, áp dụng hậu quả và gọi callback hoàn tất.
                        ApplyResolvedOutcome(def, outcome, roomPiece, stats);
                        onCompleted?.Invoke(outcome);
                    });
            }
            else
            {
                // Nếu không có UI thì áp dụng kết quả và thông báo ngay.
                ApplyResolvedOutcome(def, outcome, roomPiece, stats);
                onCompleted?.Invoke(outcome);
            }
        }

        // Điểm vào đồng bộ và tất định (phù hợp cho unit test và chạy không giao diện).
        public RoomEventOutcomeResult ResolveRoomEventImmediate(
            string roomName,
            RoomPiece roomPiece = null,
            PlayerStats playerStats = null,
            int[] forcedRolls = null,
            int? forcedTotal = null)
        {
            // Tra cứu định nghĩa sự kiện phòng; trả về mặc định nếu không tồn tại.
            if (!RoomEventCatalog.TryGetEvent(roomName, out RoomEventDefinition def))
            {
                return default;
            }

            // Không xử lý lặp lại nếu phòng này đã hoàn tất sự kiện.
            if (IsEventCompleted(roomName))
            {
                return default;
            }

            // Tìm PlayerStats và tính số lượng xúc xắc cần dùng.
            PlayerStats stats = playerStats != null ? playerStats : FindAnyObjectByType<PlayerStats>();
            int diceCount = GetPlayerDiceCountForEvent(def, stats);

            // Chuẩn bị mảng mặt xúc xắc và tổng điểm từ dữ liệu ép buộc (test) hoặc tung ngẫu nhiên.
            int[] rolls;
            int total;
            if (forcedRolls != null)
            {
                // Sử dụng mảng mặt xúc xắc cố định và tự cộng tổng.
                rolls = forcedRolls;
                total = 0;
                for (int i = 0; i < rolls.Length; i++) total += rolls[i];
            }
            else if (forcedTotal.HasValue)
            {
                // Đảm bảo tổng ép buộc không âm rồi tách ngược thành các mặt xúc xắc hợp lệ.
                total = Mathf.Max(0, forcedTotal.Value);
                rolls = DecomposeTotal(total);
            }
            else
            {
                // Tung ngẫu nhiên bình thường theo số xúc xắc của người chơi.
                total = DiceSystem.RollTotal(diceCount, $"Room Event Roll: {def.roomKey}", out rolls);
            }

            // Đánh giá kết quả theo bảng quy tắc, áp dụng ngay lên trạng thái game rồi trả về.
            RoomEventOutcomeResult outcome = RoomEventCatalog.EvaluateOutcome(def, rolls, total);
            ApplyResolvedOutcome(def, outcome, roomPiece, stats);
            return outcome;
        }

        // Áp dụng toàn bộ hệ quả sau khi đã có kết quả sự kiện: đánh dấu hoàn thành, chạy bẫy, trao manh mối, chỉnh chỉ số và ghi nhật ký.
        private void ApplyResolvedOutcome(
            RoomEventDefinition def,
            RoomEventOutcomeResult outcome,
            RoomPiece roomPiece,
            PlayerStats stats)
        {
            // Chuẩn hóa khóa phòng và thêm vào tập đã hoàn thành; thoát nếu khóa đã được thêm trước đó.
            string norm = VietnameseLocalization.NormalizeRoomKey(def.roomKey);
            if (!completedRoomKeys.Add(norm))
                return;

            // Đảm bảo GameManager đã gắn với PlayerStats để trường hợp chỉ số về 0 luôn kích hoạt Game Over (kể cả lúc Thám hiểm).
            if (GameManager.Instance != null)
            {
                GameManager.Instance.BindPlayerEvents();
            }

            // 1. Kích hoạt bẫy gai sàn 5 giai đoạn tại Hầm Mộ (Crypt) khi người chơi thất bại.
            if (outcome.triggeredCryptSpikes)
            {
                FloorSpikeTrapVisual spike = null;
                // Ưu tiên tìm bẫy gai nằm trong chính mảnh phòng hiện tại.
                if (roomPiece != null)
                {
                    spike = roomPiece.GetComponentInChildren<FloorSpikeTrapVisual>(true);
                }
                if (spike == null)
                {
                    // Nếu chưa tìm thấy thì quét toàn scene để lấy bẫy gai thuộc phòng Crypt.
                    FloorSpikeTrapVisual[] allSpikes = FindObjectsByType<FloorSpikeTrapVisual>(FindObjectsInactive.Exclude);
                    foreach (var s in allSpikes)
                    {
                        RoomZone z = s.GetComponentInParent<RoomPiece>()?.GetRoomZone() ?? s.GetComponentInParent<RoomZone>();
                        if (z != null && VietnameseLocalization.NormalizeRoomKey(z.roomName) == "crypt")
                        {
                            spike = s;
                            break;
                        }
                    }
                    // Dự phòng lấy bẫy gai đầu tiên nếu không xác định được phòng Crypt.
                    if (spike == null && allSpikes.Length > 0)
                        spike = allSpikes[0];
                }

                // Chạy chuỗi hoạt ảnh gai bật lên trong 0.65 giây nếu có bẫy.
                if (spike != null)
                {
                    spike.PlayTriggerSequence(0.65f);
                }
            }

            // 2. Trao manh mối Thư Viện nếu sự kiện thuộc phòng Library có phần thưởng manh mối.
            if (outcome.grantedLibraryClue)
            {
                // Ưu tiên tìm LibraryClue trong phòng hiện tại, sau đó mới tìm toàn scene.
                LibraryClue clue = roomPiece != null
                    ? roomPiece.GetComponentInChildren<LibraryClue>(true)
                    : FindAnyObjectByType<LibraryClue>();
                if (clue != null)
                {
                    // Đánh dấu manh mối đã được thu thập thông qua sự kiện phòng.
                    clue.MarkCollectedFromRoomEvent();
                }
                else
                {
                    // Trường hợp không có object LibraryClue trong scene thì mở manh mối trực tiếp qua ScenarioManager.
                    ScenarioManager.Instance?.RevealClue(LibraryClue.ClueText);
                }
            }

            // 3. Áp dụng biến thiên chỉ số (luật roguelite: tụt về 0 khi đang Thám hiểm vẫn Game Over ngay).
            if (stats != null && outcome.statDelta != 0)
            {
                stats.ModifyStat(outcome.affectedStat, outcome.statDelta);
            }

            // 4. Lưu diễn biến sự kiện vào kho lưu trữ câu chuyện trong Sổ Nhiệm Vụ (Quest Journal).
            if (QuestJournalManager.Instance != null)
            {
                QuestJournalManager.Instance.RecordRoomEventStory(outcome);
            }

            // 5. Hiển thị băng thông báo kết quả trên HUD nếu người chơi vẫn sống sót.
            if (UIManager.Instance != null &&
                (GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.GameOver))
            {
                UIManager.Instance.ShowBanner($"{def.roomDisplayNameVn}: {outcome.outcomeTextVn}", 5.0f);
            }

            // Phát sự kiện thông báo cho các hệ thống khác cập nhật giao diện hoặc tiến trình.
            OnRoomEventCompletedKey?.Invoke(norm);
            OnRoomEventResolved?.Invoke(outcome);

            // Ghi log thông tin tóm tắt kết quả sự kiện ra Console để dễ gỡ lỗi.
            Debug.Log($"[RoomEventManager] Resolved '{def.roomKey}' (Total={outcome.totalRoll}, Tier={outcome.tier}, Delta={outcome.statDelta} {outcome.affectedStat}).");
        }

        // Phân tách một tổng điểm thành mảng các mặt xúc xắc (ưu tiên dùng số 2 và phần dư là số 1).
        private static int[] DecomposeTotal(int total)
        {
            // Nếu tổng nhỏ hơn hoặc bằng 0 thì trả về một viên mặt 0.
            if (total <= 0) return new[] { 0 };
            // Tính số viên mặt 2 và số viên mặt 1 cần dùng.
            int twos = total / 2;
            int ones = total % 2;
            // Cấp phát mảng đúng tổng số viên xúc xắc.
            int[] arr = new int[twos + ones];
            // Điền các phần tử giá trị 2 vào đầu mảng.
            for (int i = 0; i < twos; i++) arr[i] = 2;
            // Nếu còn dư 1 thì gán phần tử cuối cùng bằng 1.
            if (ones > 0) arr[twos] = 1;
            // Trả về mảng xúc xắc đã phân tách.
            return arr;
        }
    }
}
