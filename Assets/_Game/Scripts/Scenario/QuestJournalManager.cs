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

        public void NotifyJournalStateChanged()
        {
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

        public void RecordLibraryClue(string clueText) // Ghi lại manh mối cổ thư tìm được ở Thư Viện vào sổ nhiệm vụ.
        {
            if (hasLibraryClue) // Kiểm tra xem manh mối ở Thư Viện đã được ghi nhận trước đó chưa.
                return; // Thoát hàm để không thêm trùng lặp cùng một manh mối vào sổ.

            hasLibraryClue = true; // Đánh dấu người chơi đã thu thập xong manh mối tại Thư Viện.
            bool alreadyHasLibraryEntry = storyEntries.Exists(e => // Kiểm tra trong danh sách ghi chép cốt truyện đã có mục Thư Viện chưa.
                VietnameseLocalization.NormalizeRoomKey(e.roomKey) == "library"); // Chuẩn hóa tên khóa phòng để đối chiếu chính xác với phòng Thư Viện.
            if (!alreadyHasLibraryEntry) // Chỉ thêm ghi chép mới nếu mục của Thư Viện chưa tồn tại trong sổ.
            {
                storyEntries.Add(new StoryJournalEntry // Tạo và thêm một mục StoryJournalEntry mới vào danh sách cốt truyện.
                {
                    roomKey = "Library", // Gán mã định danh phòng là Library để đồng bộ dữ liệu.
                    roomDisplayNameVn = "Thư Viện", // Đặt tên hiển thị tiếng Việt trên giao diện sổ là Thư Viện.
                    titleVn = "MANH MỐI CỔ THƯ", // Đặt tiêu đề tiếng Việt nổi bật cho đoạn ghi chép manh mối này.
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

            bool hasTrapPin = ScenarioManager.Instance != null && ScenarioManager.Instance.HasManiacTrapPin;
            string pinRoomVn = ScenarioManager.Instance != null ? ScenarioManager.Instance.ManiacTrapPinRoomNameVn : "Kho Vũ Khí / Nhà Bếp";
            string checkTrapPin = hasTrapPin ? "[X]" : "[ ]";
            bool hasRitualClue = MirrorRoomRitual.HasCollectedLibraryClue();
            string checkRitualClue = hasRitualClue ? "[X]" : "[ ]";

            if (phase == GamePhase.Haunt && scenario == ScenarioType.Maniac)
            {
                return new MainQuestContent
                {
                    headerTitleVn = "NHIỆM VỤ ÁM ẢNH — KẺ SÁT NHÂN",
                    whatToDoVn =
                        "• Sống sót trước Kẻ Sát Nhân đang săn lùng bạn trong bóng tối.\n" +
                        "• Bước 1: Tìm Chốt Khóa Mồi Bẫy để mở khóa cơ quan cần gạt.\n" +
                        "• Bước 2: Dụ hắn vào Hầm Rượu và giật bẫy Đèn Chùm Sắt!",
                    whereToGoVn =
                        $"• Chốt Khóa Mồi Bẫy đang nhấp nháy tại phòng: {pinRoomVn}.\n" +
                        "• Hầm Rượu (ô đỏ rượu vang trên Minimap [M]): đứng sát cần gạt khi Kẻ Sát Nhân ở giữa vùng rơi.",
                    whatToFindVn =
                        $"{checkTrapPin} Chốt Khóa Mồi Bẫy ({pinRoomVn})\n" +
                        $"{checkGun} Súng Lục (Đạn VÔ HẠN — hồi chiêu bắn xa 1 lượt)\n" +
                        $"{checkArmor} Áo Giáp (-1 sát thương)  {checkShoes} Giày Da (+1 Tốc Độ)\n" +
                        $"• Phòng đã mở: {placedRooms}/{maxRooms} | Sự kiện: {eventsDone}/7",
                    howToDoItVn =
                        "• Đầu lượt tung xúc xắc Tốc Độ (tối thiểu 1 bước), nhấn [Space] để kết thúc lượt.\n" +
                        "• Bắn Kẻ Sát Nhân gây 0 sát thương nhưng đẩy lùi 2 phòng (nếu bắn trượt, hắn lao tới gần 1 phòng!).\n" +
                        "• Hồ sơ bí mật về năng lực thật của Boss chỉ được giải mã sau khi bạn chiến thắng!"
                };
            }

            if (phase == GamePhase.Haunt && scenario == ScenarioType.Ghost)
            {
                return new MainQuestContent
                {
                    headerTitleVn = "NHIỆM VỤ ÁM ẢNH — ÁC LINH",
                    whatToDoVn =
                        "• Sống sót trước Ác Linh và lũ Tay Sai rình rập trong dinh thự.\n" +
                        "• Chiến thắng bằng 1 trong 2 cách:\n" +
                        "  1) Tiêu diệt Ác Linh bằng Súng đạn muối (Tinh Thần + Súng).\n" +
                        "  2) Thu thập Manh Mối Thư Viện + đủ 3 vật phẩm rồi làm Nghi Lễ tại Phòng Gương!",
                    whereToGoVn =
                        "• Thư Viện (giải mã cổ thư lấy Manh Mối Hồn Ma) & Phòng Gương (ô tím hư không trên Minimap [M]).\n" +
                        "• Theo dõi Mũi Tên Đỏ Máu & khoảng cách phòng để giữ đường ngắm bắn xa 1–2 phòng.",
                    whatToFindVn =
                        $"{checkRitualClue} Manh Mối Hồn Ma (Thư Viện)\n" +
                        $"• Số vật phẩm đang mang: {itemCount}/3 (nếu bị rơi, xem chấm vàng trên Minimap)\n" +
                        $"{checkGun} Súng Lục (Đạn muối VÔ HẠN)  {checkArmor} Áo Giáp  {checkShoes} Giày Da",
                    howToDoItVn =
                        "• Cảnh giác: Màn sương đen và lũ Tay Sai hành động rất khó lường — đừng để chúng áp sát!\n" +
                        "• Bấm [E] cùng phòng hoặc bắn thẳng từ xa (hồi chiêu 1 lượt) để đấu Tinh Thần với Ác Linh.\n" +
                        "• Đứng tại Phòng Gương khi đã đủ Manh Mối + 3 vật phẩm và bấm [E] để phong ấn Ác Linh.\n" +
                        "• Hồ sơ bí mật về năng lực thật của Boss chỉ được giải mã sau khi bạn chiến thắng!"
                };
            }

            // Default: Exploration Phase
            return new MainQuestContent
            {
                headerTitleVn = "NHIỆM VỤ KHÁM PHÁ DINH THỰ",
                whatToDoVn =
                    "• Mở rộng bản đồ dinh thự, thu thập trang bị sinh tồn và giải mã bí ẩn các phòng.\n" +
                    "• Cẩn trọng: Khi khám phá đủ 2 Phòng Sự Kiện Ám Ảnh (hoặc đến phòng cuối 11/11), giai đoạn Ám Ảnh (Haunt) sẽ bùng phát!",
                whereToGoVn =
                    "• Đi qua các cánh cửa chưa mở từ Sảnh Chính, xoay phòng [R] và đặt bằng [Enter].\n" +
                    "• 3 Phòng Vật Phẩm: Kho Vũ Khí (Súng), Gác Mái (Giáp), Phòng Thí Nghiệm (Giày).\n" +
                    "• 7 Phòng Sự Kiện: tìm vật thể nhấp nháy vàng và nhấn [E] để đọc thư cốt truyện.",
                whatToFindVn =
                    $"• Bản đồ dinh thự: {placedRooms}/{maxRooms} phòng\n" +
                    $"• Sự kiện cốt truyện đã giải: {eventsDone}/7\n" +
                    $"{checkGun} Súng Lục (Đạn VÔ HẠN)  {checkArmor} Áo Giáp  {checkShoes} Giày Da\n" +
                    $"{checkClue} Manh Mối Mật Mã (Thư Viện)",
                howToDoItVn =
                    "• WASD: Di chuyển | [E]: Tương tác rương / sự kiện phòng / chiến đấu.\n" +
                    "• [Tab]: Mở/đóng Sổ Tay Nhiệm Vụ | [M]: Phóng to Minimap.\n" +
                    "• Luật Hardcore: Nếu bất kỳ chỉ số nào (Sức Mạnh / Tinh Thần / Tốc Độ) tụt về 0 trong lúc khám phá, bạn sẽ Thất Bại ngay lập tức!"
            };
        }
    }
}
