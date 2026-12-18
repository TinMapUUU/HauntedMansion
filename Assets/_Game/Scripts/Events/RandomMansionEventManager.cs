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
    public enum RandomMansionCardId
    {
        ShadowHand,         // Bàn Tay Bóng Tối: Might roll (<=2 drops 1 non-starting item to another room, else -1 Might)
        SwallowingDarkness, // Màn Đêm Nuốt Chửng: Sanity roll (<=2 dims lantern 8m -> 4.2m for 2 turns + -1 Sanity)
        CryptScream,        // Tiếng Thét Từ Hầm Mộ: Sanity roll (<=2 loses -1 Sanity)
        RottenFloorboards   // Sàn Gỗ Mục Sập: Speed roll (<=2 loses -1 Might)
    }

    [Serializable]
    public struct RandomMansionCardDefinition
    {
        public RandomMansionCardId cardId;
        public string titleVn;
        public string storyVn;
        public StatType rollStat;
        public int passThreshold;
        public string passTextVn;
        public string failSummaryVn;
    }

    [Serializable]
    public struct RandomMansionCardResult
    {
        public RandomMansionCardId cardId;
        public string titleVn;
        public StatType rollStat;
        public int[] rolls;
        public int totalRoll;
        public bool passed;
        public bool droppedItem;
        public string droppedItemName;
        public RoomZone droppedToRoom;
        public bool dimmedLantern;
        public StatType damagedStat;
        public int damageAmount;
        public string outcomeTextVn;
    }

    /// <summary>
    /// Betrayal-style Random Mansion Ambush Cards:
    /// Triggers ~38% on first entry of non-Foyer rooms, capped at 4 unique cards per run,
    /// never overlapping existing modals or end screens.
    /// </summary>
    public class RandomMansionEventManager : MonoBehaviour
    {
        public const int MaxCardsPerRun = 4;
        public const float DefaultTriggerChance = 0.38f;

        public static RandomMansionEventManager Instance { get; private set; }

        [SerializeField] private float triggerChance = DefaultTriggerChance;

        private readonly HashSet<RandomMansionCardId> drawnCards = new HashSet<RandomMansionCardId>();
        private readonly HashSet<string> rolledRoomKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public int DrawnCardsCount => drawnCards.Count;
        public float TriggerChance => triggerChance;

        public event Action<RandomMansionCardResult> OnRandomCardResolved;

        public const int DefaultPassThreshold = 3;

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

        public static void SetInstance(RandomMansionEventManager instance)
        {
            Instance = instance;
        }

        public static RandomMansionCardDefinition GetDefinition(RandomMansionCardId id)
        {
            for (int i = 0; i < AllCards.Length; i++)
            {
                if (AllCards[i].cardId == id)
                    return AllCards[i];
            }
            return AllCards[0];
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void ResetForNewRun()
        {
            drawnCards.Clear();
            rolledRoomKeys.Clear();
        }

        public bool HasDrawnCard(RandomMansionCardId id) => drawnCards.Contains(id);

        /// <summary>
        /// Called when Player enters a room. Rolls ~38% chance on first entry of non-Foyer rooms
        /// to launch one of the 4 unique ambush cards (never overlapping existing modals).
        /// </summary>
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

            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
                return false;

            string normKey = VietnameseLocalization.NormalizeRoomKey(enteredRoom.roomName);
            if (string.IsNullOrEmpty(normKey) || !rolledRoomKeys.Add(normKey))
                return false;

            float roll = forcedRollValue ?? UnityEngine.Random.value;
            if (roll > triggerChance)
                return false;

            // Pick a remaining undrawn unique card
            List<RandomMansionCardId> remaining = new List<RandomMansionCardId>();
            for (int i = 0; i < AllCards.Length; i++)
            {
                if (!drawnCards.Contains(AllCards[i].cardId))
                    remaining.Add(AllCards[i].cardId);
            }

            if (remaining.Count == 0)
                return false;

            RandomMansionCardId chosenId = remaining[UnityEngine.Random.Range(0, remaining.Count)];
            TriggerCard(chosenId, enteredRoom, playerStats, inventory);
            return true;
        }

        public void TriggerCard(
            RandomMansionCardId cardId,
            RoomZone currentRoom,
            PlayerStats playerStats = null,
            InventoryManager inventory = null)
        {
            if (drawnCards.Contains(cardId))
                return;

            PlayerStats stats = playerStats != null ? playerStats : FindAnyObjectByType<PlayerStats>();
            InventoryManager inv = inventory != null ? inventory : InventoryManager.Instance;
            if (stats != null && stats.IsDead)
                return;

            RandomMansionCardDefinition def = GetDefinition(cardId);
            int diceCount = GetDiceCount(def.rollStat, stats, inv);

            if (Application.isPlaying && UIManager.Instance != null && UIManager.Instance.EventLetterView != null)
            {
                drawnCards.Add(cardId);
                UIManager.Instance.EventLetterView.ShowAmbushCard(
                    def,
                    diceCount,
                    onRollConfirmed: () =>
                    {
                        if (UIManager.Instance.MicroChallengeView != null)
                        {
                            UIManager.Instance.MicroChallengeView.ShowAmbushChallenge(
                                def,
                                stats,
                                inv,
                                passed =>
                                {
                                    ResolveCardFromChallengeOutcome(def.cardId, passed, currentRoom, stats, inv);
                                });
                            return;
                        }

                        int total = DiceSystem.RollTotal(diceCount, $"Random Event: {def.cardId}", out int[] rolls);
                        RandomMansionCardResult preview = EvaluateCardOutcome(def, rolls, total, currentRoom, stats, inv, applySideEffects: false);
                        string statVn = VietnameseLocalization.GetStatDisplayName(def.rollStat);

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

            // EditMode / headless synchronous fallback
            ResolveCardImmediate(cardId, currentRoom, stats, inv);
        }

        /// <summary>
        /// Resolves a Sudden Ambush Card directly from a 0-dice interactive mini-challenge outcome.
        /// </summary>
        public RandomMansionCardResult ResolveCardFromChallengeOutcome(
            RandomMansionCardId cardId,
            bool passed,
            RoomZone currentRoom,
            PlayerStats playerStats = null,
            InventoryManager inventory = null,
            MansionGraph graphOverride = null)
        {
            PlayerStats stats = playerStats != null ? playerStats : FindAnyObjectByType<PlayerStats>();
            InventoryManager inv = inventory != null ? inventory : InventoryManager.Instance;
            RandomMansionCardDefinition def = GetDefinition(cardId);

            drawnCards.Add(cardId);
            int[] rolls = Array.Empty<int>();
            int syntheticTotal = passed ? def.passThreshold : 0;

            RandomMansionCardResult result = EvaluateCardOutcome(
                def, rolls, syntheticTotal, currentRoom, stats, inv,
                applySideEffects: true, graphOverride: graphOverride);
            FinishCard(def, result);
            return result;
        }

        public RandomMansionCardResult ResolveCardImmediate(
            RandomMansionCardId cardId,
            RoomZone currentRoom,
            PlayerStats playerStats = null,
            InventoryManager inventory = null,
            int? forcedRollTotal = null,
            MansionGraph graphOverride = null)
        {
            PlayerStats stats = playerStats != null ? playerStats : FindAnyObjectByType<PlayerStats>();
            InventoryManager inv = inventory != null ? inventory : InventoryManager.Instance;
            RandomMansionCardDefinition def = GetDefinition(cardId);

            drawnCards.Add(cardId);
            int diceCount = GetDiceCount(def.rollStat, stats, inv);

            int[] rolls;
            int total;
            if (forcedRollTotal.HasValue)
            {
                total = Mathf.Max(0, forcedRollTotal.Value);
                rolls = new[] { total };
            }
            else
            {
                total = DiceSystem.RollTotal(diceCount, $"Random Event: {def.cardId}", out rolls);
            }

            RandomMansionCardResult result = EvaluateCardOutcome(def, rolls, total, currentRoom, stats, inv, applySideEffects: true, graphOverride: graphOverride);
            FinishCard(def, result);
            return result;
        }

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
            bool passed = total >= def.passThreshold;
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

            if (passed)
            {
                res.outcomeTextVn = def.passTextVn;
                return res;
            }

            if (applySideEffects && GameManager.Instance != null)
            {
                GameManager.Instance.BindPlayerEvents();
            }

            switch (def.cardId)
            {
                case RandomMansionCardId.ShadowHand:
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
                        bool hasDrop = inv != null && inv.NonStartingItemCount > 0;
                        res.outcomeTextVn = hasDrop
                            ? "Thất bại! Bàn tay bóng tối giật văng 1 trang bị rơi sang phòng khác!"
                            : "Thất bại! Bàn tay bóng tối cào rách vai bạn (-1 Sức Mạnh)!";
                    }
                    break;

                case RandomMansionCardId.SwallowingDarkness:
                    res.dimmedLantern = true;
                    res.damagedStat = StatType.Sanity;
                    res.damageAmount = 1;
                    res.outcomeTextVn = "Màn đêm siết chặt! Đèn pin thu hẹp còn 4.2m trong 2 lượt và mất -1 Tinh Thần!";
                    if (applySideEffects)
                    {
                        MansionLightingManager.Instance?.ApplyTemporaryLanternDim(4.2f, 2);
                        stats?.TakeDamage(StatType.Sanity, 1);
                    }
                    break;

                case RandomMansionCardId.CryptScream:
                    res.damagedStat = StatType.Sanity;
                    res.damageAmount = 1;
                    res.outcomeTextVn = "Tiếng thét hầm mộ ám ảnh tâm trí bạn: -1 Tinh Thần!";
                    if (applySideEffects)
                    {
                        stats?.TakeDamage(StatType.Sanity, 1);
                    }
                    break;

                case RandomMansionCardId.RottenFloorboards:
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

            return res;
        }

        private void FinishCard(RandomMansionCardDefinition def, RandomMansionCardResult result)
        {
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

            if (UIManager.Instance != null &&
                (GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.GameOver))
            {
                UIManager.Instance.ShowBanner($"{def.titleVn}: {result.outcomeTextVn}", 5.0f);
            }

            OnRandomCardResolved?.Invoke(result);
            Debug.Log($"[RandomMansionEventManager] Card '{def.cardId}' resolved (Roll={result.totalRoll}, Passed={result.passed}): {result.outcomeTextVn}");
        }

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
