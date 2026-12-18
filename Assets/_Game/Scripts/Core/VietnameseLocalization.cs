using System;
using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;

namespace HauntedMansion.Core
{
    // Tiện ích bản địa hóa tiếng Việt trung tâm và bảng màu minimap chuẩn cho 11 phòng.
    // Giữ nguyên các định danh tiếng Anh nội bộ để đảm bảo logic xác định và bộ test ổn định,
    // đồng thời hiển thị 100% chuỗi tiếng Việt trên toàn bộ giao diện người chơi.
    public static class VietnameseLocalization
    {
        // Chuẩn hóa tên phòng (tiếng Anh, tiếng Việt có dấu/không dấu, tiền tố Room_) về khóa ngắn nội bộ.
        public static string NormalizeRoomKey(string roomName)
        {
            if (string.IsNullOrWhiteSpace(roomName)) // Nếu tên phòng rỗng hoặc chỉ toàn khoảng trắng
                return ""; // Trả về chuỗi rỗng để tránh xử lý null

            string trimmed = roomName.Trim(); // Cắt bỏ khoảng trắng dư ở hai đầu chuỗi
            string compact = trimmed // Rút gọn chuỗi để so khớp linh hoạt nhiều biến thể tên phòng
                .Replace("Room_", "") // Loại bỏ tiền tố "Room_" thường dùng trong tên prefab/asset
                .Replace("Room", "") // Loại bỏ từ "Room" đi kèm
                .Replace(" ", "") // Bỏ toàn bộ dấu cách giữa các từ
                .Replace("_", "") // Bỏ toàn bộ dấu gạch dưới
                .ToLowerInvariant(); // Đưa về chữ thường không phụ thuộc ngôn ngữ hệ thống

            switch (compact) // Ánh xạ mọi biến thể viết tên về 11 khóa chuẩn tiếng Anh viết thường
            {
                case "foyer": // Khóa Sảnh Chính (tiếng Anh)
                case "entrancehall": // Biến thể tên Entrance Hall
                case "grandhall": // Biến thể tên Grand Hall
                case "sảnhchính": // Tên tiếng Việt có dấu viết liền
                case "sanhchinh": // Tên tiếng Việt không dấu viết liền
                    return "foyer"; // Trả về khóa chuẩn của Sảnh Chính
                case "armory": // Khóa Kho Vũ Khí (tiếng Anh)
                case "gunroom": // Biến thể tên Gun Room
                case "khovũkhí": // Tên tiếng Việt có dấu viết liền
                case "khovukhi": // Tên tiếng Việt không dấu viết liền
                    return "armory"; // Trả về khóa chuẩn của Kho Vũ Khí
                case "attic": // Khóa Gác Mái (tiếng Anh)
                case "vault": // Biến thể tên Vault
                case "gácmái": // Tên tiếng Việt có dấu viết liền
                case "gacmai": // Tên tiếng Việt không dấu viết liền
                    return "attic"; // Trả về khóa chuẩn của Gác Mái
                case "crypt": // Khóa Hầm Mộ (tiếng Anh)
                case "hầmmộ": // Tên tiếng Việt có dấu viết liền
                case "hammo": // Tên tiếng Việt không dấu viết liền
                    return "crypt"; // Trả về khóa chuẩn của Hầm Mộ
                case "laboratory": // Khóa Phòng Thí Nghiệm (tiếng Anh)
                case "lab": // Viết tắt tiếng Anh Lab
                case "phòngthínghiệm": // Tên tiếng Việt có dấu viết liền
                case "phongthinghiem": // Tên tiếng Việt không dấu viết liền
                    return "laboratory"; // Trả về khóa chuẩn của Phòng Thí Nghiệm
                case "library": // Khóa Thư Viện (tiếng Anh)
                case "thưviện": // Tên tiếng Việt có dấu viết liền
                case "thuvien": // Tên tiếng Việt không dấu viết liền
                    return "library"; // Trả về khóa chuẩn của Thư Viện
                case "study": // Khóa Phòng Làm Việc (tiếng Anh)
                case "phònglàmviệc": // Tên tiếng Việt có dấu viết liền
                case "phonglamviec": // Tên tiếng Việt không dấu viết liền
                    return "study"; // Trả về khóa chuẩn của Phòng Làm Việc
                case "kitchen": // Khóa Nhà Bếp (tiếng Anh)
                case "nhàbếp": // Tên tiếng Việt có dấu viết liền
                case "nhabep": // Tên tiếng Việt không dấu viết liền
                    return "kitchen"; // Trả về khóa chuẩn của Nhà Bếp
                case "conservatory": // Khóa Nhà Kính (tiếng Anh)
                case "nhàkính": // Tên tiếng Việt có dấu viết liền
                case "nhakinh": // Tên tiếng Việt không dấu viết liền
                    return "conservatory"; // Trả về khóa chuẩn của Nhà Kính
                case "winecellar": // Khóa Hầm Rượu (tiếng Anh)
                case "cellar": // Viết tắt Cellar
                case "hầmrượu": // Tên tiếng Việt có dấu viết liền
                case "hamruou": // Tên tiếng Việt không dấu viết liền
                    return "winecellar"; // Trả về khóa chuẩn của Hầm Rượu
                case "mirror": // Viết tắt Phòng Gương
                case "mirrorroom": // Khóa Mirror Room (tiếng Anh)
                case "ritualchamber": // Biến thể tên phòng nghi lễ
                case "phònggương": // Tên tiếng Việt có dấu viết liền
                case "phongguong": // Tên tiếng Việt không dấu viết liền
                    return "mirror"; // Trả về khóa chuẩn của Phòng Gương
                default: // Trường hợp không khớp với 11 phòng quen thuộc
                    return compact; // Giữ nguyên chuỗi đã rút gọn để dùng tạm làm khóa
            }
        }

        // Chuyển tên hoặc khóa phòng sang tên hiển thị tiếng Việt có dấu trên UI.
        public static string GetRoomDisplayName(string roomName)
        {
            if (string.IsNullOrWhiteSpace(roomName)) // Nếu không có tên phòng cụ thể (ví dụ đang ngoài hành lang)
                return "Hành Lang"; // Hiển thị mặc định là "Hành Lang"

            switch (NormalizeRoomKey(roomName)) // Chuẩn hóa trước khi tra tên tiếng Việt chính thức
            {
                case "foyer": return "Sảnh Chính"; // Trả tên Sảnh Chính
                case "armory": return "Kho Vũ Khí"; // Trả tên Kho Vũ Khí
                case "attic": return "Gác Mái"; // Trả tên Gác Mái
                case "crypt": return "Hầm Mộ"; // Trả tên Hầm Mộ
                case "laboratory": return "Phòng Thí Nghiệm"; // Trả tên Phòng Thí Nghiệm
                case "library": return "Thư Viện"; // Trả tên Thư Viện
                case "study": return "Phòng Làm Việc"; // Trả tên Phòng Làm Việc
                case "kitchen": return "Nhà Bếp"; // Trả tên Nhà Bếp
                case "conservatory": return "Nhà Kính"; // Trả tên Nhà Kính
                case "winecellar": return "Hầm Rượu"; // Trả tên Hầm Rượu
                case "mirror": return "Phòng Gương"; // Trả tên Phòng Gương
                default: return roomName; // Nếu là tên lạ thì trả lại nguyên bản đầu vào
            }
        }

        // Chuyển phân loại RoomType thành nhãn mô tả tiếng Việt trên HUD và tooltip.
        public static string GetRoomTypeLabel(RoomType type)
        {
            switch (type) // Rẽ nhánh theo enum loại phòng
            {
                case RoomType.Foyer: return "Sảnh An Toàn"; // Nhãn cho Sảnh Chính không tốn Speed
                case RoomType.Item: return "Phòng Vật Phẩm"; // Nhãn cho phòng chứa rương trang bị
                case RoomType.Event: return "Phòng Sự Kiện Ám Ảnh"; // Nhãn cho 7 phòng sự kiện cốt truyện
                default: return "Phòng Dinh Thự"; // Nhãn mặc định cho phòng thông thường
            }
        }

        // Trả về màu Unity Color chuẩn của phòng trên minimap dựa theo mã hex quy định.
        public static Color GetRoomMinimapColor(string roomName)
        {
            string hex = GetRoomMinimapColorHex(roomName); // Lấy mã màu hex theo khóa chuẩn của phòng
            if (ColorUtility.TryParseHtmlString(hex, out Color parsed)) // Chuyển chuỗi hex sang kiểu Color của Unity
                return parsed; // Trả về màu đã phân tích thành công
            return new Color(0.55f, 0.58f, 0.63f, 1f); // Màu xám dự phòng nếu phân tích chuỗi hex thất bại
        }

        // Bảng tra mã màu hex chuẩn riêng biệt cho từng phòng trong 11 phòng trên minimap.
        public static string GetRoomMinimapColorHex(string roomName)
        {
            switch (NormalizeRoomKey(roomName)) // Chuẩn hóa khóa phòng trước khi tra màu
            {
                case "foyer": return "#8C95A0";        // Xám chuẩn
                case "armory": return "#3B6FD4";       // Xanh thép Cobalt
                case "attic": return "#C89B3C";        // Vàng gỗ hổ phách
                case "crypt": return "#2E9E8F";        // Xanh ngọc ma quái
                case "laboratory": return "#24B8D8";   // Xanh Cyan điện
                case "library": return "#7A3E2A";      // Nâu gỗ gụ đậm
                case "study": return "#D96B27";        // Cam đất / Đồng đỏ
                case "kitchen": return "#E5C158";      // Vàng kem ấm
                case "conservatory": return "#37A64B"; // Xanh lá lục bảo
                case "winecellar": return "#B8293D";   // Đỏ rượu vang
                case "mirror": return "#9B4DFF";       // Tím hư không
                default: return "#6E7785"; // Màu xám đá mặc định cho phòng không xác định
            }
        }

        // Chuyển tên chỉ số nhân vật sang tiếng Việt để hiển thị trên HUD và nhật ký tung xúc xắc.
        public static string GetStatDisplayName(StatType stat)
        {
            switch (stat) // Rẽ nhánh theo loại chỉ số
            {
                case StatType.Might: return "Sức Mạnh"; // Chỉ số chiến đấu vật lý và mang súng
                case StatType.Sanity: return "Tinh Thần"; // Chỉ số chống ám ảnh và đấu Ác Linh
                case StatType.Speed: return "Tốc Độ"; // Chỉ số tung xúc xắc di chuyển mỗi lượt
                default: return stat.ToString(); // Dự phòng chuyển tên enum thành chuỗi
            }
        }

        // Chuyển pha tổng thể của ván chơi (GamePhase) sang tên tiếng Việt.
        public static string GetGamePhaseDisplayName(GamePhase phase)
        {
            switch (phase) // Rẽ nhánh theo trạng thái chính của trò chơi
            {
                case GamePhase.Exploration: return "Khám Phá"; // Giai đoạn mở phòng tìm đồ
                case GamePhase.Haunt: return "Ám Ảnh"; // Giai đoạn Boss thức tỉnh và truy đuổi
                case GamePhase.GameOver: return "Thất Bại"; // Trạng thái thua trận
                case GamePhase.Victory: return "Chiến Thắng"; // Trạng thái thắng trận
                default: return phase.ToString(); // Dự phòng trả tên enum gốc
            }
        }

        // Chuyển pha lượt đi (TurnPhase) sang nhãn tiếng Việt.
        public static string GetTurnPhaseDisplayName(TurnPhase phase)
        {
            switch (phase) // Rẽ nhánh theo lượt hiện hành
            {
                case TurnPhase.Exploration: return "Khám Phá"; // Đi tự do trong pha Khám Phá
                case TurnPhase.PlayerTurn: return "Lượt Người Chơi"; // Lượt thao tác của người chơi trong pha Ám Ảnh
                case TurnPhase.MonsterTurn: return "Lượt Quái Vật"; // Lượt di chuyển/tấn công của Boss và Tay Sai
                case TurnPhase.Waiting: return "Đang Xử Lý"; // Trạng thái tạm chờ hoạt ảnh hoặc modal
                default: return phase.ToString(); // Dự phòng trả tên enum gốc
            }
        }

        // Chuyển loại kịch bản Ám Ảnh (ScenarioType) sang tên tiếng Việt.
        public static string GetScenarioDisplayName(ScenarioType scenario)
        {
            switch (scenario) // Rẽ nhánh theo kịch bản Boss
            {
                case ScenarioType.Maniac: return "Kẻ Sát Nhân"; // Kịch bản bẫy đèn chùm Hầm Rượu
                case ScenarioType.Ghost: return "Ác Linh"; // Kịch bản đạn muối và nghi lễ Phòng Gương
                default: return "Chưa Kích Hoạt"; // Khi pha Ám Ảnh chưa bùng phát
            }
        }

        // Chuyển loại quái vật (MonsterType) sang tên hiển thị tiếng Việt.
        public static string GetMonsterDisplayName(MonsterType type)
        {
            switch (type) // Rẽ nhánh theo loại kẻ địch
            {
                case MonsterType.Maniac: return "Kẻ Sát Nhân"; // Boss vật lý
                case MonsterType.Ghost: return "Ác Linh"; // Boss tâm linh
                case MonsterType.Minion: return "Tay Sai"; // Quái phụ đi kèm Ác Linh
                default: return "Quái Vật"; // Nhãn chung dự phòng
            }
        }

        // Chuyển thông tin vật phẩm (ItemData) sang tên tiếng Việt thống nhất cho túi đồ và thông báo.
        public static string GetItemDisplayName(ItemData item)
        {
            if (item == null) // Nếu tham chiếu vật phẩm bị trống
                return "Vật Phẩm"; // Trả về tên gọi chung mặc định

            string lower = (item.itemName ?? "").Trim().ToLowerInvariant(); // Chuẩn hóa tên gốc về chữ thường để dò từ khóa
            if (lower.Contains("old revolver") || (item.itemId ?? "").Contains("starting_revolver")) // Phân biệt riêng khẩu súng khởi đầu
                return "Súng Lục Cũ"; // Tên hiển thị khẩu súng khởi đầu
            if (lower.Contains("pistol") || lower.Contains("revolver") || item.itemType == ItemType.Gun) // Các loại súng còn lại
                return item.bonusDice >= 2 ? "Súng Lục Bạc" : "Súng Lục Cũ"; // Súng cộng từ 2 xúc xắc trở lên là Súng Lục Bạc
            if (lower.Contains("armor") || lower.Contains("vest") || item.itemType == ItemType.Armor) // Vật phẩm giáp bảo vệ
                return "Áo Giáp Chống Đạn"; // Tên hiển thị áo giáp
            if (lower.Contains("shoes") || lower.Contains("boots") || item.itemType == ItemType.Shoes) // Vật phẩm giày tăng tốc
                return "Giày Da Nhẹ"; // Tên hiển thị giày
            if (lower.Contains("medical") || lower.Contains("first aid") || item.itemType == ItemType.Medical) // Vật phẩm y tế hồi phục
                return "Hộp Cứu Thương"; // Tên hiển thị hộp cứu thương

            return string.IsNullOrWhiteSpace(item.itemName) ? "Vật Phẩm" : item.itemName; // Nếu không khớp nhóm nào thì dùng tên gốc hoặc "Vật Phẩm"
        }

        // Tạo đoạn mô tả tác dụng vật phẩm bằng tiếng Việt dựa trên loại và thông số thực tế.
        public static string GetItemDescription(ItemData item)
        {
            if (item == null) // Nếu dữ liệu vật phẩm null
                return ""; // Trả chuỗi rỗng

            switch (item.itemType) // Rẽ nhánh theo nhóm vật phẩm
            {
                case ItemType.Gun: // Mô tả cho súng (hiển thị số xúc xắc cộng thêm tối thiểu là 1)
                    return $"Đạn VÔ HẠN (hồi chiêu bắn xa 1 lượt). Cộng +{Mathf.Max(1, item.bonusDice)} viên xúc xắc khi giao tranh và cho phép bắn tầm xa theo đường thẳng (1–2 phòng).";
                case ItemType.Armor: // Mô tả cho áo giáp (mức giảm sát thương tối thiểu là 1)
                    return $"Áo giáp sợi Kevlar gia cố. Giảm -{Mathf.Max(1, item.damageReduction)} sát thương khi bị quái vật tấn công.";
                case ItemType.Shoes: // Mô tả cho giày (tốc độ cộng thêm tối thiểu là 1)
                    return $"Giày da bền nhẹ. Tăng +{Mathf.Max(1, item.speedBonus)} Tốc Độ di chuyển mỗi lượt.";
                case ItemType.Medical: // Mô tả cố định cho hộp cứu thương
                    return "Bộ dụng cụ y tế khẩn cấp dùng để sơ cứu vết thương.";
                default: // Vật phẩm khác: ưu tiên mô tả sẵn có hoặc câu mặc định
                    return string.IsNullOrWhiteSpace(item.description) ? "Vật phẩm cổ thu thập được trong dinh thự." : item.description;
            }
        }

        // Danh sách chỉ đọc gồm đủ 11 khóa tên phòng chuẩn của toàn bộ dinh thự.
        public static IReadOnlyList<string> AllCanonicalRoomKeys { get; } = new[]
        {
            "Foyer", "Armory", "Attic", "Crypt", "Laboratory",
            "Library", "Study", "Kitchen", "Conservatory", "Wine Cellar", "Mirror Room"
        };
    }
}
