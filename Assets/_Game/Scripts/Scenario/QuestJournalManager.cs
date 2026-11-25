using System;
using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Core;
using HauntedMansion.Events;
using HauntedMansion.Items;

namespace HauntedMansion.Scenario
{
    [Serializable]
    public class StoryJournalEntry
    {
        public string roomKey;
        public string roomDisplayNameVn;
        public string titleVn;
        public string storyBodyVn;
        public string diceSummaryVn;
        public string outcomeTextVn;
    }

    [Serializable]
    public struct MainQuestContent
    {
        public string headerTitleVn;
        public string whatToDoVn;
        public string whereToGoVn;
        public string whatToFindVn;
        public string howToDoItVn;
    }

    /// <summary>
    /// Stores live Main Quest 4-section objectives (adapting to Exploration / Maniac Haunt / Ghost Haunt)
    /// and the paginated Story Archive from the 7 Betrayal-style Room Events & Library Clues.
    /// </summary>
    public class QuestJournalManager : MonoBehaviour
    {
        public static QuestJournalManager Instance { get; private set; }

        private readonly List<StoryJournalEntry> storyEntries = new List<StoryJournalEntry>();
        private bool hasLibraryClue = false;

        public IReadOnlyList<StoryJournalEntry> StoryEntries => storyEntries;
        public bool HasLibraryClue => hasLibraryClue;

        public event Action OnJournalUpdated;

        public static void SetInstance(QuestJournalManager instance)
        {
            Instance = instance;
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
            {
                Instance = null;
            }
        }

        public void ResetForNewRun()
        {
            storyEntries.Clear();
            hasLibraryClue = false;
            OnJournalUpdated?.Invoke();
        }

        public void RecordRoomEventStory(RoomEventOutcomeResult result)
        {
            if (string.IsNullOrWhiteSpace(result.roomKey))
                return;

            if (result.grantedLibraryClue)
                hasLibraryClue = true;

            string faces = result.rolls != null && result.rolls.Length > 0
                ? string.Join(" + ", result.rolls)
                : result.totalRoll.ToString();

            string statName = VietnameseLocalization.GetStatDisplayName(result.rollStat);

            storyEntries.Add(new StoryJournalEntry
            {
                roomKey = result.roomKey,
                roomDisplayNameVn = result.roomDisplayNameVn,
                titleVn = result.eventTitleVn,
                storyBodyVn = result.storyTextVn,
                diceSummaryVn = $"Xúc xắc {statName}: [{faces}] = {result.totalRoll}",
                outcomeTextVn = result.outcomeTextVn
            });

            OnJournalUpdated?.Invoke();
        }

        public void RecordLibraryClue(string clueText)
        {
            if (hasLibraryClue)
                return;

            hasLibraryClue = true;
            bool alreadyHasLibraryEntry = storyEntries.Exists(e =>
                VietnameseLocalization.NormalizeRoomKey(e.roomKey) == "library");
            if (!alreadyHasLibraryEntry)
            {
                storyEntries.Add(new StoryJournalEntry
                {
                    roomKey = "Library",
                    roomDisplayNameVn = "Thư Viện",
                    titleVn = "MANH MỐI CỔ THƯ",
                    storyBodyVn = clueText,
                    diceSummaryVn = "Ghi chép điều tra",
                    outcomeTextVn = "Đã lưu manh mối mật mã dinh thự vào hồ sơ."
                });
            }

            OnJournalUpdated?.Invoke();
        }

        public MainQuestContent BuildMainQuestContent()
        {
            GamePhase phase = GameManager.Instance != null ? GameManager.Instance.CurrentPhase : GamePhase.Exploration;
            ScenarioType scenario = ScenarioManager.Instance != null ? ScenarioManager.Instance.ActiveScenario : ScenarioType.None;
            InventoryManager inv = InventoryManager.Instance;
            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            int placedRooms = rpm != null ? rpm.PlacedRoomsCount : (MansionGraph.Instance != null ? MansionGraph.Instance.AllRooms.Count : 1);
            int maxRooms = rpm != null ? rpm.MaxTotalRooms : 11;
            int eventsDone = RoomEventManager.Instance != null ? RoomEventManager.Instance.CompletedEventsCount : 0;

            bool hasGun = inv != null && inv.HasGun;
            bool hasArmor = inv != null && inv.HasArmor;
            bool hasShoes = inv != null && inv.HasShoes;
            int itemCount = inv != null ? inv.ItemCount : 0;

            string checkGun = hasGun ? "[X]" : "[ ]";
            string checkArmor = hasArmor ? "[X]" : "[ ]";
            string checkShoes = hasShoes ? "[X]" : "[ ]";
            string checkClue = hasLibraryClue ? "[X]" : "[ ]";

            if (phase == GamePhase.Haunt && scenario == ScenarioType.Maniac)
            {
                return new MainQuestContent
                {
                    headerTitleVn = "NHIỆM VỤ ÁM ẢNH — KẺ SÁT NHÂN",
                    whatToDoVn =
                        "• Sống sót trước Kẻ Sát Nhân đang săn lùng bạn.\n" +
                        "• Dụ hắn vào Hầm Rượu và kích hoạt bẫy Đèn Chùm Sắt để tiêu diệt hắn ngay lập tức!",
                    whereToGoVn =
                        "• Hầm Rượu (ô đỏ rượu vang trên Minimap [M]).\n" +
                        "• Đứng sát cần gạt trên tường khi Kẻ Sát Nhân bước vào vùng rơi đèn chùm ở giữa phòng.",
                    whatToFindVn =
                        $"{checkGun} Súng Lục (Đạn ∞ — đẩy lùi Kẻ Sát Nhân)\n" +
                        $"{checkArmor} Áo Giáp (-1 sát thương khi thua đấu)\n" +
                        $"{checkShoes} Giày Da (+1 xúc xắc Tốc Độ)\n" +
                        $"• Phòng đã mở: {placedRooms}/{maxRooms} | Sự kiện: {eventsDone}/7",
                    howToDoItVn =
                        "• Đầu lượt tung xúc xắc Tốc Độ (tối thiểu 1 bước), nhấn [Space] để kết thúc lượt.\n" +
                        "• Bắn Kẻ Sát Nhân (cận phòng [E] hoặc bắn xa 1–2 phòng đường thẳng) gây 0 sát thương nhưng đẩy lùi hắn 2 phòng.\n" +
                        "• Cần Sức Mạnh >= 2 hoặc có Súng để giật cần gạt [E] tại Hầm Rượu."
                };
            }

            if (phase == GamePhase.Haunt && scenario == ScenarioType.Ghost)
            {
                return new MainQuestContent
                {
                    headerTitleVn = "NHIỆM VỤ ÁM ẢNH — ÁC LINH",
                    whatToDoVn =
                        "• Ngăn Ác Linh đạt 5/5 Sức Mạnh Linh Hồn (chặn Tay Sai hiến tế!).\n" +
                        "• Chiến thắng bằng 1 trong 2 cách:\n" +
                        "  1) Tiêu diệt Ác Linh bằng Súng đạn muối (Tinh Thần + Súng).\n" +
                        "  2) Mang đủ 3 vật phẩm về Phòng Gương làm Nghi Lễ Trừ Tà!",
                    whereToGoVn =
                        "• Phòng Gương (ô tím hư không trên Minimap [M]) để làm Nghi Lễ Trừ Tà.\n" +
                        "• Theo dõi Mũi Tên Đỏ Máu & khoảng cách phòng để giữ đường ngắm bắn xa 1–2 phòng.",
                    whatToFindVn =
                        $"• Số vật phẩm đang mang: {itemCount}/3\n" +
                        $"{checkGun} Súng Lục (Kho Vũ Khí — đạn muối ∞)\n" +
                        $"{checkArmor} Áo Giáp (Gác Mái)\n" +
                        $"{checkShoes} Giày Da (Phòng Thí Nghiệm)",
                    howToDoItVn =
                        "• Khi mang > 1 vật phẩm, Tay Sai sẽ quay về hiến tế cho Ác Linh (+1 Linh Hồn) — hãy chặn chúng!\n" +
                        "• Bấm [E] cùng phòng hoặc bắn thẳng từ xa (1–2 phòng thông cửa) để đấu Tinh Thần với Ác Linh.\n" +
                        "• Đứng tại Phòng Gương với >= 3 vật phẩm và bấm [E] để mở Cổng Hư Không phong ấn Ác Linh."
                };
            }

            // Default: Exploration Phase
            return new MainQuestContent
            {
                headerTitleVn = "NHIỆM VỤ KHÁM PHÁ DINH THỰ",
                whatToDoVn =
                    "• Mở rộng bản đồ dinh thự, thu thập trang bị sinh tồn và giải mã bí ẩn các phòng.\n" +
                    "• Cẩn trọng: Khi khám phá đủ 2 Phòng Sự Kiện Ám Ảnh cùng kịch bản, giai đoạn Ám Ảnh (Haunt) sẽ bùng phát!",
                whereToGoVn =
                    "• Đi qua các cánh cửa chưa mở từ Sảnh Chính, xoay phòng [R] và đặt bằng [Enter].\n" +
                    "• 3 Phòng Vật Phẩm: Kho Vũ Khí (Súng), Gác Mái (Giáp), Phòng Thí Nghiệm (Giày).\n" +
                    "• 7 Phòng Sự Kiện: tìm vật thể nhấp nháy vàng và nhấn [E] để đọc thư cốt truyện.",
                whatToFindVn =
                    $"• Bản đồ dinh thự: {placedRooms}/{maxRooms} phòng\n" +
                    $"• Sự kiện cốt truyện đã giải: {eventsDone}/7\n" +
                    $"{checkGun} Súng Lục (Đạn ∞)  {checkArmor} Áo Giáp  {checkShoes} Giày Da\n" +
                    $"{checkClue} Manh Mối Mật Mã (Thư Viện)",
                howToDoItVn =
                    "• WASD: Di chuyển | [E]: Tương tác rương / sự kiện phòng / chiến đấu.\n" +
                    "• [Tab]: Mở/đóng Sổ Tay Nhiệm Vụ | [M]: Phóng to Minimap.\n" +
                    "• Luật Hardcore: Nếu bất kỳ chỉ số nào (Sức Mạnh / Tinh Thần / Tốc Độ) tụt về 0 trong lúc khám phá, bạn sẽ Thất Bại ngay lập tức!"
            };
        }
    }
}
