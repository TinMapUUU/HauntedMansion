using System;
using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Core;
using HauntedMansion.Dice;
using HauntedMansion.Effects;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

namespace HauntedMansion.Events
{
    // Định danh các lá thẻ sự kiện ngẫu nhiên khi người chơi khám phá phòng mới
    public enum RandomMansionCardId
    {
        ShadowHand,         // Bàn Tay Bóng Tối: tung Sức Mạnh (<=2 làm rơi 1 vật phẩm phụ sang phòng khác, nếu không có thì -1 Sức Mạnh)
        SwallowingDarkness, // Màn Đêm Nuốt Chửng: tung Tinh Thần (<=2 thu hẹp đèn pin 8m -> 4.2m trong 2 lượt và -1 Tinh Thần)
        CryptScream,        // Tiếng Thét Từ Hầm Mộ: tung Tinh Thần (<=2 mất -1 Tinh Thần)
        RottenFloorboards   // Sàn Gỗ Mục Sập: tung Tốc Độ (<=2 mất -1 Sức Mạnh)
    }

    // Dữ liệu mô tả tĩnh của một lá thẻ sự kiện bất ngờ
    [Serializable]
    public struct RandomMansionCardDefinition
    {
        // Mã định danh lá thẻ
        public RandomMansionCardId cardId;
        // Tiêu đề tiếng Việt hiển thị trên thẻ
        public string titleVn;
        // Nội dung cốt truyện tiếng Việt mô tả tình huống
        public string storyVn;
        // Chỉ số cần dùng để kiểm tra vượt qua thẻ
        public StatType rollStat;
        // Ngưỡng điểm tối thiểu để né tránh hậu quả
        public int passThreshold;
        // Thông báo khi người chơi vượt qua thử thách thành công
        public string passTextVn;
        // Tóm tắt hậu quả khi người chơi thất bại
        public string failSummaryVn;
    }

    // Kết quả sau khi giải quyết một lá thẻ sự kiện bất ngờ
    [Serializable]
    public struct RandomMansionCardResult
    {
        // Mã lá thẻ vừa được xử lý
        public RandomMansionCardId cardId;
        // Tiêu đề tiếng Việt của thẻ
        public string titleVn;
        // Chỉ số đã dùng để kiểm tra
        public StatType rollStat;
        // Chi tiết các mặt xúc xắc đã tung
        public int[] rolls;
        // Tổng điểm xúc xắc (hoặc điểm tổng hợp từ mini-challenge)
        public int totalRoll;
        // Cờ cho biết người chơi có vượt qua thẻ thành công không
        public bool passed;
        // Cờ đánh dấu có làm rơi vật phẩm phụ nào hay không
        public bool droppedItem;
        // Tên tiếng Việt của vật phẩm bị rơi (nếu có)
        public string droppedItemName;
        // Phòng nơi vật phẩm rơi tới (nếu có)
        public RoomZone droppedToRoom;
        // Cờ đánh dấu có bị làm tối đèn pin tạm thời hay không
        public bool dimmedLantern;
        // Chỉ số bị gây sát thương khi thất bại
        public StatType damagedStat;
        // Lượng sát thương bị trừ
        public int damageAmount;
        // Nội dung kết quả cuối cùng bằng tiếng Việt để hiển thị
        public string outcomeTextVn;
    }

    // Hệ thống thẻ phục kích ngẫu nhiên trong dinh thự kiểu Betrayal:
    // Kích hoạt khoảng ~38% ở lần đầu bước vào các phòng không phải Sảnh, tối đa 4 thẻ không trùng mỗi ván,
    // và tuyệt đối không mở chồng lên các hộp thoại modal hoặc màn hình kết thúc.
    public class RandomMansionEventManager : MonoBehaviour
    {
        // Số lá thẻ sự kiện tối đa có thể rút trong một ván chơi
        public const int MaxCardsPerRun = 4;
        // Xác suất mặc định kích hoạt thẻ khi lần đầu vào một phòng mới (38%)
        public const float DefaultTriggerChance = 0.38f;

        // Singleton cho phép truy cập nhanh từ bộ theo dõi phòng và các hệ thống UI
        public static RandomMansionEventManager Instance { get; private set; }

        // Tỷ lệ kích hoạt có thể tinh chỉnh trong Inspector
        [SerializeField] private float triggerChance = DefaultTriggerChance;

        // Tập hợp các thẻ đã rút trong ván hiện tại để không bị lặp lại
        private readonly HashSet<RandomMansionCardId> drawnCards = new HashSet<RandomMansionCardId>();
        // Tập hợp khóa tên phòng đã tung xúc xắc kiểm tra kích hoạt để mỗi phòng chỉ thử một lần
        private readonly HashSet<string> rolledRoomKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Số thẻ sự kiện đã rút tính tới hiện tại
        public int DrawnCardsCount => drawnCards.Count;
        // Xác suất kích hoạt hiện hành
        public float TriggerChance => triggerChance;

        // Sự kiện phát ra mỗi khi một thẻ sự kiện hoàn tất giải quyết
        public event Action<RandomMansionCardResult> OnRandomCardResolved;

        // Ngưỡng mặc định để vượt qua bài kiểm tra của thẻ sự kiện
        public const int DefaultPassThreshold = 3;

        // Danh sách cố định định nghĩa nội dung của cả 4 lá thẻ sự kiện ngẫu nhiên
        public static readonly RandomMansionCardDefinition[] AllCards = new[]
        {
            new RandomMansionCardDefinition
            {
                cardId = RandomMansionCardId.ShadowHand,
                titleVn = "BÀN TAY BÓNG TỐI",
                storyVn = "Từ kẽ nứt dưới sàn gỗ, hàng chục cánh tay đen kịt bất ngờ vươn lên giật mạnh lấy túi đồ của bạn! Bạn phải gồng sức giữ chặt trang bị trước khi bị kéo tuột vào bóng tối.",
                rollStat = StatType.Might,
                passThreshold = DefaultPassThreshold,
                passTextVn = "Bạn ghì chặt túi đồ và hất văng những bàn tay bóng tối — không mất gì!",
                failSummaryVn = "Bị giật văng 1 trang bị rơi sang phòng khác (hoặc -1 Sức Mạnh nếu không mang đồ phụ)!"
            },
            new RandomMansionCardDefinition
            {
                cardId = RandomMansionCardId.SwallowingDarkness,
                titleVn = "MÀN ĐÊM NUỐT CHỬNG",
                storyVn = "Một luồng gió lạnh buốt mang theo màn sương đen đặc ập tới bao trùm ngọn đèn bão trên tay bạn, khiến bóng tối siết chặt tầm nhìn và làm tâm trí bạn chao đảo!",
                rollStat = StatType.Sanity,
                passThreshold = DefaultPassThreshold,
                passTextVn = "Bạn giữ vững tinh thần che chắn ngọn đèn, đẩy lùi làn sương đen!",
                failSummaryVn = "Đèn pin bị thu hẹp còn 4.2m trong 2 lượt và mất -1 Tinh Thần!"
            },
            new RandomMansionCardDefinition
            {
                cardId = RandomMansionCardId.CryptScream,
                titleVn = "TIẾNG THÉT TỪ HẦM MỘ",
                storyVn = "Một tiếng thét ai oán chói tai dội thẳng từ dưới nền đá xuyên qua bức tường, khiến máu trong người bạn như đông cứng lại!",
                rollStat = StatType.Sanity,
                passThreshold = DefaultPassThreshold,
                passTextVn = "Bạn kịp bịt tai trấn tĩnh và không để nỗi kinh hoàng chi phối!",
                failSummaryVn = "Tiếng thét xé nát sự bình tĩnh của bạn: mất -1 Tinh Thần!"
            },
            new RandomMansionCardDefinition
            {
                cardId = RandomMansionCardId.RottenFloorboards,
                titleVn = "SÀN GỖ MỤC SẬP",
                storyVn = "Những tấm ván gỗ mục nát dưới chân bỗng rắc gãy vỡ toác, để lộ hố sập đầy mảnh sắt gỉ ngay bên dưới!",
                rollStat = StatType.Speed,
                passThreshold = DefaultPassThreshold,
                passTextVn = "Bạn phản xạ cực nhanh bật nhảy qua hố sập an toàn!",
                failSummaryVn = "Bạn sụt chân xuống hố sập và va đập mạnh: mất -1 Sức Mạnh!"
            }
        };

        // Cho phép gán thủ công Instance (hữu ích khi kiểm thử đơn vị)
        public static void SetInstance(RandomMansionEventManager instance)
        {
            Instance = instance;
        }

        // Tìm định nghĩa thẻ tương ứng theo mã ID; nếu không thấy thì trả về thẻ đầu tiên làm mặc định
        public static RandomMansionCardDefinition GetDefinition(RandomMansionCardId id)
        {
            // Duyệt tuyến tính qua mảng 4 thẻ sự kiện
            for (int i = 0; i < AllCards.Length; i++)
            {
                if (AllCards[i].cardId == id)
                    return AllCards[i];
            }
            // Giá trị dự phòng an toàn
            return AllCards[0];
        }

        // Thiết lập Singleton khi object được khởi tạo
        private void Awake()
        {
            // Nếu chưa có Instance thì đăng ký chính đối tượng này
            if (Instance == null)
            {
                Instance = this;
            }
            // Nếu đã có bản thể khác thì hủy GameObject bị trùng
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        // Xóa tham chiếu Singleton khi đối tượng bị phá hủy
        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        // Xóa lịch sử thẻ đã rút và danh sách phòng đã tung xúc xắc khi bắt đầu ván mới
        public void ResetForNewRun()
        {
            drawnCards.Clear();
            rolledRoomKeys.Clear();
        }

        // Kiểm tra xem một lá thẻ cụ thể đã được rút trong ván hiện tại hay chưa
        public bool HasDrawnCard(RandomMansionCardId id) => drawnCards.Contains(id);

        // Được gọi khi người chơi bước vào một phòng. Tung xác suất ~38% ở lần đầu vào phòng không phải Sảnh
        // để mở một trong 4 thẻ phục kích độc nhất (không bao giờ đè lên modal đang mở).
        public bool TryTriggerOnRoomEntry( // Hàm thử tung xác suất kích hoạt thẻ sự kiện ngẫu nhiên khi bước vào phòng mới.
            RoomZone enteredRoom, // Tham số phòng mà người chơi vừa đặt chân vào.
            PlayerStats playerStats = null, // Tham chiếu chỉ số người chơi để áp dụng thưởng hoặc trừ máu/tinh thần.
            InventoryManager inventory = null, // Tham chiếu túi đồ để kiểm tra vật phẩm hỗ trợ nếu thẻ sự kiện cần.
            float? forcedRollValue = null) // Giá trị tung ép buộc dùng cho unit test kiểm thử kết quả cố định.
        {
            if (enteredRoom == null || enteredRoom.IsSafeFoyerZone) // Bỏ qua nếu phòng không hợp lệ hoặc là khu vực Sảnh an toàn.
                return false; // Trả về false để không kích hoạt sự kiện tại vùng an toàn.

            if (drawnCards.Count >= MaxCardsPerRun) // Kiểm tra số thẻ sự kiện đã rút trong ván đã đạt giới hạn chưa.
                return false; // Không rút thêm thẻ nữa nếu đã dùng hết hạn mức của một ván.

            if (ModalInputLock.IsAnyModalOpen) // Kiểm tra xem hiện có hộp thoại UI nào khác đang mở chồng lên không.
                return false; // Từ chối kích hoạt thẻ để tránh nhiều popup đè lên nhau cùng lúc.

            // Không mở sự kiện khi ván đấu đã kết thúc (thắng hoặc thua)
            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
                return false;

            // Chuẩn hóa tên phòng và đảm bảo mỗi phòng chỉ quay xác suất đúng một lần duy nhất
            string normKey = VietnameseLocalization.NormalizeRoomKey(enteredRoom.roomName);
            if (string.IsNullOrEmpty(normKey) || !rolledRoomKeys.Add(normKey))
                return false;

            // Dùng giá trị ép buộc (nếu test) hoặc sinh số ngẫu nhiên [0..1] để so với tỷ lệ kích hoạt
            float roll = forcedRollValue ?? UnityEngine.Random.value;
            if (roll > triggerChance)
                return false;

            // Lọc danh sách các lá thẻ còn lại chưa từng rút trong ván này
            List<RandomMansionCardId> remaining = new List<RandomMansionCardId>();
            for (int i = 0; i < AllCards.Length; i++)
            {
                if (!drawnCards.Contains(AllCards[i].cardId))
                    remaining.Add(AllCards[i].cardId);
            }

            // Dừng nếu không còn thẻ nào khả dụng
            if (remaining.Count == 0)
                return false;

            // Chọn ngẫu nhiên một lá thẻ chưa rút rồi kích hoạt nó ngay
            RandomMansionCardId chosenId = remaining[UnityEngine.Random.Range(0, remaining.Count)];
            TriggerCard(chosenId, enteredRoom, playerStats, inventory);
            return true;
        }

        // Kích hoạt một lá thẻ sự kiện cụ thể bằng giao diện thư sự kiện + mini-challenge/khay xúc xắc (hoặc giải quyết ngay khi không ở PlayMode)
        public void TriggerCard(
            RandomMansionCardId cardId,
            RoomZone currentRoom,
            PlayerStats playerStats = null,
            InventoryManager inventory = null)
        {
            // Bỏ qua nếu lá thẻ này đã từng được rút trong ván
            if (drawnCards.Contains(cardId))
                return;

            // Tìm PlayerStats và InventoryManager mặc định nếu không được truyền vào
            PlayerStats stats = playerStats != null ? playerStats : FindAnyObjectByType<PlayerStats>();
            InventoryManager inv = inventory != null ? inventory : InventoryManager.Instance;
            // Không mở thẻ khi người chơi đã tử vong
            if (stats != null && stats.IsDead)
                return;

            // Lấy định nghĩa thẻ và tính số xúc xắc tương ứng theo chỉ số kiểm tra
            RandomMansionCardDefinition def = GetDefinition(cardId);
            int diceCount = GetDiceCount(def.rollStat, stats, inv);

            // Khi chạy thật và có giao diện EventLetterView thì mở lá thư sự kiện cho người chơi tương tác
            if (Application.isPlaying && UIManager.Instance != null && UIManager.Instance.EventLetterView != null)
            {
                // Đánh dấu thẻ đã được rút ngay khi hiển thị
                drawnCards.Add(cardId);
                UIManager.Instance.EventLetterView.ShowAmbushCard(
                    def,
                    diceCount,
                    onRollConfirmed: () =>
                    {
                        // Ưu tiên mở mini-challenge tương tác thay vì tung xúc xắc nếu UI đã có MicroChallengeView
                        if (UIManager.Instance.MicroChallengeView != null)
                        {
                            UIManager.Instance.MicroChallengeView.ShowAmbushChallenge(
                                def,
                                stats,
                                inv,
                                passed =>
                                {
                                    // Giải quyết hậu quả dựa thẳng trên kết quả thắng/thua của mini-challenge
                                    ResolveCardFromChallengeOutcome(def.cardId, passed, currentRoom, stats, inv);
                                });
                            return;
                        }

                        // Dự phòng: tung xúc xắc thực tế và tính trước bản xem trước chưa áp dụng tác dụng phụ
                        int total = DiceSystem.RollTotal(diceCount, $"Random Event: {def.cardId}", out int[] rolls);
                        RandomMansionCardResult preview = EvaluateCardOutcome(def, rolls, total, currentRoom, stats, inv, applySideEffects: false);
                        string statVn = VietnameseLocalization.GetStatDisplayName(def.rollStat);

                        // Hiển thị khay xúc xắc tương tác; chỉ khi khay đóng mới áp dụng hậu quả thực sự
                        UIManager.Instance.ShowSingleRollDiceTray(
                            title: $"SỰ KIỆN BẤT NGỜ — {def.titleVn}",
                            subtitle: $"Tung {diceCount} xúc xắc {statVn} (cần >= {def.passThreshold} để tránh)",
                            rolls: rolls,
                            total: total,
                            outcomeSummary: preview.outcomeTextVn,
                            autoDismissSeconds: 0f,
                            onFinished: () =>
                            {
                                RandomMansionCardResult finalRes = EvaluateCardOutcome(def, rolls, total, currentRoom, stats, inv, applySideEffects: true);
                                FinishCard(def, finalRes);
                            },
                            interactivePlayerThrow: true);
                    });
                return;
            }

            // Nhánh dự phòng đồng bộ khi chạy ở EditMode hoặc không có giao diện (headless/unit test)
            ResolveCardImmediate(cardId, currentRoom, stats, inv);
        }

        // Giải quyết trực tiếp một thẻ phục kích từ kết quả thắng/thua của mini-challenge tương tác (không cần tung xúc xắc)
        public RandomMansionCardResult ResolveCardFromChallengeOutcome(
            RandomMansionCardId cardId,
            bool passed,
            RoomZone currentRoom,
            PlayerStats playerStats = null,
            InventoryManager inventory = null,
            MansionGraph graphOverride = null)
        {
            // Xác định tham chiếu chỉ số, túi đồ và định nghĩa lá thẻ
            PlayerStats stats = playerStats != null ? playerStats : FindAnyObjectByType<PlayerStats>();
            InventoryManager inv = inventory != null ? inventory : InventoryManager.Instance;
            RandomMansionCardDefinition def = GetDefinition(cardId);

            // Đánh dấu thẻ đã được rút
            drawnCards.Add(cardId);
            // Không có mặt xúc xắc lẻ; gán tổng điểm giả lập đạt ngưỡng nếu thắng hoặc 0 nếu thua
            int[] rolls = Array.Empty<int>();
            int syntheticTotal = passed ? def.passThreshold : 0;

            // Đánh giá và áp dụng hiệu ứng thực tế của thẻ rồi hoàn tất ghi nhật ký/thông báo
            RandomMansionCardResult result = EvaluateCardOutcome(
                def, rolls, syntheticTotal, currentRoom, stats, inv,
                applySideEffects: true, graphOverride: graphOverride);
            FinishCard(def, result);
            return result;
        }

        // Giải quyết ngay lập tức một thẻ sự kiện mà không qua giao diện chờ (thường dùng cho EditMode/test)
        public RandomMansionCardResult ResolveCardImmediate(
            RandomMansionCardId cardId,
            RoomZone currentRoom,
            PlayerStats playerStats = null,
            InventoryManager inventory = null,
            int? forcedRollTotal = null,
            MansionGraph graphOverride = null)
        {
            // Chuẩn bị tham chiếu người chơi, kho đồ và thông tin định nghĩa thẻ
            PlayerStats stats = playerStats != null ? playerStats : FindAnyObjectByType<PlayerStats>();
            InventoryManager inv = inventory != null ? inventory : InventoryManager.Instance;
            RandomMansionCardDefinition def = GetDefinition(cardId);

            // Ghi nhận thẻ đã rút và tính số xúc xắc cần tung
            drawnCards.Add(cardId);
            int diceCount = GetDiceCount(def.rollStat, stats, inv);

            int[] rolls;
            int total;
            // Dùng tổng điểm ép buộc nếu truyền vào khi viết unit test
            if (forcedRollTotal.HasValue)
            {
                total = Mathf.Max(0, forcedRollTotal.Value);
                rolls = new[] { total };
            }
            else
            {
                // Tung xúc xắc thật qua DiceSystem
                total = DiceSystem.RollTotal(diceCount, $"Random Event: {def.cardId}", out rolls);
            }

            // Áp dụng hậu quả thực tế, gọi FinishCard và trả về kết quả
            RandomMansionCardResult result = EvaluateCardOutcome(def, rolls, total, currentRoom, stats, inv, applySideEffects: true, graphOverride: graphOverride);
            FinishCard(def, result);
            return result;
        }

        // Tính toán kết quả thắng/thua cho lá thẻ và chỉ gây tác dụng phụ (rơi đồ, giảm sáng, trừ chỉ số) khi applySideEffects = true
        private RandomMansionCardResult EvaluateCardOutcome(
            RandomMansionCardDefinition def,
            int[] rolls,
            int total,
            RoomZone currentRoom,
            PlayerStats stats,
            InventoryManager inv,
            bool applySideEffects,
            MansionGraph graphOverride = null)
        {
            // Kiểm tra đạt ngưỡng vượt qua hay không
            bool passed = total >= def.passThreshold;
            // Khởi tạo struct kết quả với các thông tin nền
            RandomMansionCardResult res = new RandomMansionCardResult
            {
                cardId = def.cardId,
                titleVn = def.titleVn,
                rollStat = def.rollStat,
                rolls = rolls ?? Array.Empty<int>(),
                totalRoll = total,
                passed = passed,
                damagedStat = def.rollStat,
                damageAmount = 0
            };

            // Nếu vượt qua thành công thì trả ngay thông báo an toàn mà không chịu bất kỳ hình phạt nào
            if (passed)
            {
                res.outcomeTextVn = def.passTextVn;
                return res;
            }

            // Đảm bảo GameManager đã lắng nghe sự kiện máu/tinh thần của người chơi trước khi trừ chỉ số
            if (applySideEffects && GameManager.Instance != null)
            {
                GameManager.Instance.BindPlayerEvents();
            }

            // Xử lý hình phạt riêng cho từng loại lá thẻ
            switch (def.cardId)
            {
                case RandomMansionCardId.ShadowHand:
                    // Khi áp dụng thật thì thử tước rơi 1 vật phẩm phụ sang phòng khác; nếu không có thì trừ 1 Sức Mạnh
                    if (applySideEffects)
                    {
                        if (inv != null && inv.TryDropRandomNonStartingItem(currentRoom, out ItemData dropped, out RoomZone dropRoom, graphOverride))
                        {
                            res.droppedItem = true;
                            res.droppedItemName = VietnameseLocalization.GetItemDisplayName(dropped);
                            res.droppedToRoom = dropRoom;
                            string vnRoom = dropRoom != null ? VietnameseLocalization.GetRoomDisplayName(dropRoom.roomName) : "Dinh Thự";
                            res.outcomeTextVn = $"Bàn tay bóng tối giật văng {res.droppedItemName} rơi sang phòng {vnRoom}!";
                        }
                        else
                        {
                            res.damagedStat = StatType.Might;
                            res.damageAmount = 1;
                            stats?.TakeDamage(StatType.Might, 1);
                            res.outcomeTextVn = "Không có trang bị phụ — Bàn tay bóng tối cào rách vai bạn (-1 Sức Mạnh)!";
                        }
                    }
                    else
                    {
                        // Bản xem trước chỉ dự đoán người chơi có vật phẩm phụ để rơi hay không
                        bool hasDrop = inv != null && inv.NonStartingItemCount > 0;
                        res.outcomeTextVn = hasDrop
                            ? "Thất bại! Bàn tay bóng tối giật văng 1 trang bị rơi sang phòng khác!"
                            : "Thất bại! Bàn tay bóng tối cào rách vai bạn (-1 Sức Mạnh)!";
                    }
                    break;

                case RandomMansionCardId.SwallowingDarkness:
                    // Đánh dấu bị tối đèn và mất 1 Tinh Thần
                    res.dimmedLantern = true;
                    res.damagedStat = StatType.Sanity;
                    res.damageAmount = 1;
                    res.outcomeTextVn = "Màn đêm siết chặt! Đèn pin thu hẹp còn 4.2m trong 2 lượt và mất -1 Tinh Thần!";
                    if (applySideEffects)
                    {
                        // Giảm bán kính đèn pin xuống 4.2m trong 2 lượt và trừ 1 Tinh Thần
                        MansionLightingManager.Instance?.ApplyTemporaryLanternDim(4.2f, 2);
                        stats?.TakeDamage(StatType.Sanity, 1);
                    }
                    break;

                case RandomMansionCardId.CryptScream:
                    // Gây -1 Tinh Thần cho người chơi
                    res.damagedStat = StatType.Sanity;
                    res.damageAmount = 1;
                    res.outcomeTextVn = "Tiếng thét hầm mộ ám ảnh tâm trí bạn: -1 Tinh Thần!";
                    if (applySideEffects)
                    {
                        stats?.TakeDamage(StatType.Sanity, 1);
                    }
                    break;

                case RandomMansionCardId.RottenFloorboards:
                    // Gây -1 Sức Mạnh do sập sàn gỗ và phát tiếng sập sàn khi đang chơi thật
                    res.damagedStat = StatType.Might;
                    res.damageAmount = 1;
                    res.outcomeTextVn = "Sàn gỗ mục sập xuống khiến bạn chấn thương: -1 Sức Mạnh!";
                    if (applySideEffects)
                    {
                        if (Application.isPlaying)
                            HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Hazard_RottenFloor);
                        stats?.TakeDamage(StatType.Might, 1);
                    }
                    break;
            }

            // Trả về cấu trúc kết quả đầy đủ
            return res;
        }

        // Hoàn tất xử lý thẻ: ghi vào nhật ký nhiệm vụ, hiển thị banner cảnh báo, phát sự kiện và ghi log
        private void FinishCard(RandomMansionCardDefinition def, RandomMansionCardResult result)
        {
            // Lưu câu chuyện sự kiện bất ngờ vào QuestJournalManager nếu tồn tại
            if (QuestJournalManager.Instance != null)
            {
                QuestJournalManager.Instance.RecordRoomEventStory(new RoomEventOutcomeResult
                {
                    roomKey = "Ambush_" + def.cardId,
                    roomDisplayNameVn = "Sự Kiện Bất Ngờ",
                    eventTitleVn = def.titleVn,
                    storyTextVn = def.storyVn,
                    rollStat = def.rollStat,
                    rolls = result.rolls,
                    totalRoll = result.totalRoll,
                    outcomeTextVn = result.outcomeTextVn
                });
            }

            // Hiển thị banner tóm tắt kết quả miễn là chưa chuyển sang màn hình thua GameOver
            if (UIManager.Instance != null &&
                (GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.GameOver))
            {
                UIManager.Instance.ShowBanner($"{def.titleVn}: {result.outcomeTextVn}", 5.0f);
            }

            // Phát sự kiện hoàn tất để các module khác cập nhật
            OnRandomCardResolved?.Invoke(result);
            // Ghi log phục vụ theo dõi và gỡ lỗi
            Debug.Log($"[RandomMansionEventManager] Card '{def.cardId}' resolved (Roll={result.totalRoll}, Passed={result.passed}): {result.outcomeTextVn}");
        }

        // Lấy số lượng xúc xắc tương ứng với chỉ số kiểm tra (tối thiểu 1 viên, mặc định 3 nếu thiếu PlayerStats)
        private static int GetDiceCount(StatType stat, PlayerStats stats, InventoryManager inv)
        {
            if (stats == null) return 3;
            switch (stat)
            {
                case StatType.Might: return Mathf.Max(1, stats.Might);
                case StatType.Sanity: return Mathf.Max(1, stats.Sanity);
                case StatType.Speed: return Mathf.Max(1, stats.GetEffectiveSpeed(inv));
                default: return 3;
            }
        }
    }
}
