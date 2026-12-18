using System;
using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Core;
using HauntedMansion.Events;
using HauntedMansion.Items;

namespace HauntedMansion.Scenario
{
    // Một bản ghi cốt truyện/manh mối được lưu trong tab Hồ Sơ của Sổ Tay Nhiệm Vụ.
    [Serializable]
    public class StoryJournalEntry
    {
        public string roomKey; // Khóa phòng nội bộ để đối chiếu tránh ghi trùng
        public string roomDisplayNameVn; // Tên phòng tiếng Việt hiển thị trên trang nhật ký
        public string titleVn; // Tiêu đề tiếng Việt của sự kiện hoặc manh mối
        public string storyBodyVn; // Nội dung câu chuyện hoặc manh mối đã mở khóa
        public string diceSummaryVn; // Tóm tắt kết quả tung xúc xắc (hoặc nguồn ghi chép)
        public string outcomeTextVn; // Hậu quả/phần thưởng cuối cùng của sự kiện
    }

    // Dữ liệu 4 phần của mục tiêu nhiệm vụ chính hiển thị trên Sổ Tay Nhiệm Vụ.
    [Serializable]
    public struct MainQuestContent
    {
        public string headerTitleVn; // Tiêu đề lớn tương ứng với pha hiện tại
        public string whatToDoVn; // Mục "Cần làm gì"
        public string whereToGoVn; // Mục "Đi đâu"
        public string whatToFindVn; // Mục "Cần tìm gì" kèm dấu [X]/[ ]
        public string howToDoItVn; // Mục "Cách thực hiện" và phím tắt liên quan
    }

    // Lưu trữ mục tiêu nhiệm vụ chính 4 phần theo thời gian thực (thích ứng Khám Phá / Ám Ảnh Kẻ Sát Nhân / Ám Ảnh Ác Linh)
    // cùng kho lưu trữ câu chuyện phân trang từ 7 Sự Kiện Phòng kiểu Betrayal và Manh Mối Thư Viện.
    public class QuestJournalManager : MonoBehaviour
    {
        public static QuestJournalManager Instance { get; private set; } // Singleton quản lý sổ tay nhiệm vụ trong scene

        private readonly List<StoryJournalEntry> storyEntries = new List<StoryJournalEntry>(); // Danh sách các trang nhật ký cốt truyện đã mở
        private bool hasLibraryClue = false; // Cờ đánh dấu đã ghi nhận manh mối Thư Viện hay chưa

        public IReadOnlyList<StoryJournalEntry> StoryEntries => storyEntries; // Cung cấp danh sách chỉ đọc cho giao diện sổ tay
        public bool HasLibraryClue => hasLibraryClue; // Cho biết người chơi đã lưu manh mối Thư Viện chưa

        public event Action OnJournalUpdated; // Sự kiện phát ra mỗi khi nội dung sổ tay thay đổi để UI tự làm mới

        // Gán thủ công singleton QuestJournalManager (phục vụ kiểm thử hoặc khởi tạo sớm).
        public static void SetInstance(QuestJournalManager instance)
        {
            Instance = instance; // Cập nhật tham chiếu Instance toàn cục
        }

        // Khởi tạo singleton khi GameObject thức dậy và tiêu hủy bản sao trùng lặp.
        private void Awake()
        {
            if (Instance == null) // Nếu chưa có instance nào tồn tại
            {
                Instance = this; // Đăng ký chính đối tượng này làm singleton
            }
            else if (Instance != this) // Nếu đã có một instance khác trong scene
            {
                Destroy(gameObject); // Hủy đối tượng thừa để tránh lệch dữ liệu sổ tay
            }
        }

        // Giải phóng tham chiếu singleton nếu chính đối tượng này bị hủy.
        private void OnDestroy()
        {
            if (Instance == this) // Chỉ xóa khi Instance hiện tại trỏ về chính đối tượng này
            {
                Instance = null; // Đặt lại về null để tránh tham chiếu rác
            }
        }

        // Xóa sạch toàn bộ ghi chép khi bắt đầu một lượt chơi mới và thông báo UI cập nhật.
        public void ResetForNewRun()
        {
            storyEntries.Clear(); // Xóa danh sách các trang nhật ký của ván cũ
            hasLibraryClue = false; // Đặt lại trạng thái chưa có manh mối Thư Viện
            OnJournalUpdated?.Invoke(); // Báo cho giao diện vẽ lại sổ tay trống
        }

        // Phát tín hiệu thủ công yêu cầu UI Sổ Tay làm mới (ví dụ khi nhặt đồ hoặc đổi pha).
        public void NotifyJournalStateChanged()
        {
            OnJournalUpdated?.Invoke(); // Kích hoạt sự kiện cập nhật cho các listener giao diện
        }

        // Ghi lại một kết quả sự kiện phòng vừa hoàn tất vào kho lưu trữ cốt truyện của sổ tay.
        public void RecordRoomEventStory(RoomEventOutcomeResult result)
        {
            if (string.IsNullOrWhiteSpace(result.roomKey)) // Bỏ qua nếu kết quả thiếu khóa phòng hợp lệ
                return; // Thoát sớm để tránh tạo trang nhật ký lỗi

            if (result.grantedLibraryClue) // Nếu sự kiện phòng này đồng thời trao manh mối Thư Viện
                hasLibraryClue = true; // Bật cờ đã sở hữu manh mối Thư Viện

            string faces = result.rolls != null && result.rolls.Length > 0 // Nối các mặt xúc xắc thành chuỗi "a + b + c"
                ? string.Join(" + ", result.rolls) // Dùng danh sách từng viên xúc xắc nếu có
                : result.totalRoll.ToString(); // Dự phòng chỉ hiển thị tổng điểm

            string statName = VietnameseLocalization.GetStatDisplayName(result.rollStat); // Chuyển tên chỉ số tung xúc xắc sang tiếng Việt

            storyEntries.Add(new StoryJournalEntry // Tạo bản ghi nhật ký mới và thêm vào cuối danh sách
            {
                roomKey = result.roomKey, // Lưu khóa phòng gốc
                roomDisplayNameVn = result.roomDisplayNameVn, // Lưu tên phòng tiếng Việt
                titleVn = result.eventTitleVn, // Lưu tiêu đề sự kiện
                storyBodyVn = result.storyTextVn, // Lưu đoạn văn cốt truyện
                diceSummaryVn = $"Xúc xắc {statName}: [{faces}] = {result.totalRoll}", // Định dạng dòng tóm tắt kết quả tung xúc xắc
                outcomeTextVn = result.outcomeTextVn // Lưu dòng kết quả tác động lên người chơi
            });

            OnJournalUpdated?.Invoke(); // Báo giao diện cập nhật số trang và nội dung mới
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
                    storyBodyVn = clueText, // Lưu nội dung văn bản manh mối cổ thư
                    diceSummaryVn = "Ghi chép điều tra", // Nhãn nguồn thu thập thay cho tung xúc xắc
                    outcomeTextVn = "Đã lưu manh mối mật mã dinh thự vào hồ sơ." // Ghi chú xác nhận đã mở khóa manh mối
                });
            }

            OnJournalUpdated?.Invoke(); // Thông báo cho UI làm mới danh sách hồ sơ và dấu tick nhiệm vụ
        }

        // Tổng hợp nội dung 4 phần của Nhiệm Vụ Chính phù hợp với pha game, kịch bản và tiến độ vật phẩm hiện tại.
        public MainQuestContent BuildMainQuestContent()
        {
            GamePhase phase = GameManager.Instance != null ? GameManager.Instance.CurrentPhase : GamePhase.Exploration; // Lấy pha game hiện tại, mặc định là Khám Phá
            ScenarioType scenario = ScenarioManager.Instance != null ? ScenarioManager.Instance.ActiveScenario : ScenarioType.None; // Lấy kịch bản Ám Ảnh đang kích hoạt
            InventoryManager inv = InventoryManager.Instance; // Lấy tham chiếu túi đồ để kiểm tra trang bị
            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>(); // Tìm bộ quản lý đặt phòng để lấy số phòng hiện tại/tối đa
            int placedRooms = rpm != null ? rpm.PlacedRoomsCount : (MansionGraph.Instance != null ? MansionGraph.Instance.AllRooms.Count : 1); // Ưu tiên đếm từ RoomPlacementManager, dự phòng từ đồ thị phòng
            int maxRooms = rpm != null ? rpm.MaxTotalRooms : 11; // Giới hạn tổng số phòng của dinh thự (mặc định 11)
            int eventsDone = RoomEventManager.Instance != null ? RoomEventManager.Instance.CompletedEventsCount : 0; // Đếm số phòng sự kiện đã hoàn thành

            bool hasGun = inv != null && inv.HasGun; // Người chơi có đang cầm súng không
            bool hasArmor = inv != null && inv.HasArmor; // Người chơi có đang mặc áo giáp không
            bool hasShoes = inv != null && inv.HasShoes; // Người chơi có đang mang giày da không
            int itemCount = inv != null ? inv.ItemCount : 0; // Tổng số vật phẩm hiện có trong túi

            string checkGun = hasGun ? "[X]" : "[ ]"; // Ô đánh dấu hoàn thành Súng Lục
            string checkArmor = hasArmor ? "[X]" : "[ ]"; // Ô đánh dấu hoàn thành Áo Giáp
            string checkShoes = hasShoes ? "[X]" : "[ ]"; // Ô đánh dấu hoàn thành Giày Da
            string checkClue = hasLibraryClue ? "[X]" : "[ ]"; // Ô đánh dấu đã đọc Manh Mối Thư Viện

            bool hasTrapPin = ScenarioManager.Instance != null && ScenarioManager.Instance.HasManiacTrapPin; // Kiểm tra đã nhặt Chốt Khóa Mồi Bẫy trong kịch bản Maniac chưa
            string pinRoomVn = ScenarioManager.Instance != null ? ScenarioManager.Instance.ManiacTrapPinRoomNameVn : "Kho Vũ Khí / Nhà Bếp"; // Lấy tên tiếng Việt phòng chứa chốt bẫy
            string checkTrapPin = hasTrapPin ? "[X]" : "[ ]"; // Ô đánh dấu Chốt Khóa Mồi Bẫy
            bool hasRitualClue = MirrorRoomRitual.HasCollectedLibraryClue(); // Kiểm tra đã có manh mối phục vụ nghi lễ Phòng Gương chưa
            string checkRitualClue = hasRitualClue ? "[X]" : "[ ]"; // Ô đánh dấu Manh Mối Hồn Ma

            if (phase == GamePhase.Haunt && scenario == ScenarioType.Maniac) // Trường hợp pha Ám Ảnh — kịch bản Kẻ Sát Nhân
            {
                return new MainQuestContent // Trả bộ hướng dẫn 4 mục tập trung vào tìm chốt bẫy và dụ vào Hầm Rượu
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

            if (phase == GamePhase.Haunt && scenario == ScenarioType.Ghost) // Trường hợp pha Ám Ảnh — kịch bản Ác Linh
            {
                return new MainQuestContent // Trả bộ hướng dẫn 4 mục cho 2 cách hạ Ác Linh (đạn muối hoặc nghi lễ Phòng Gương)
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

            // Mặc định: pha Khám Phá ban đầu của dinh thự
            return new MainQuestContent // Trả bộ hướng dẫn 4 mục cho giai đoạn mở rộng bản đồ và thu thập trang bị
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
