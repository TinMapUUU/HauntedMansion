using System;
using System.Collections.Generic;
using HauntedMansion.Core;
using HauntedMansion.Player;

namespace HauntedMansion.Events
{
    // Phân loại bậc kết quả khi tung xúc xắc sự kiện phòng.
    public enum RoomEventTier
    {
        Low,    // Thất bại (tổng <= 2)
        Mid,    // Trung lập (tổng == 3)
        High    // Thành công (tổng >= 4)
    }

    // Dữ liệu định nghĩa tĩnh cho một sự kiện phòng (phong cách Betrayal).
    [Serializable]
    public class RoomEventDefinition
    {
        public string roomKey;              // Tên phòng chuẩn tiếng Anh, ví dụ "Library"
        public string roomDisplayNameVn;    // Tên phòng hiển thị tiếng Việt, ví dụ "Thư Viện"
        public string eventTitleVn;         // Tiêu đề trên lá thư giấy da
        public string propHintVn;           // Gợi ý tên vật thể cần tương tác
        public string targetPropName;       // Tên GameObject prop chính bên trong prefab phòng
        public string storyTextVn;          // Toàn bộ nội dung cốt truyện của sự kiện
        public StatType rollStat;           // Chỉ số dùng để xác định số xúc xắc cần tung

        public StatType highRewardStat;     // Chỉ số được cộng khi đạt bậc High
        public int highRewardDelta;         // Lượng cộng khi đạt bậc High (thường là +1)
        public string highOutcomeTextVn;    // Văn bản kết quả khi thành công (High)

        public string midOutcomeTextVn;     // Văn bản kết quả trung lập (không đổi chỉ số)

        public StatType lowPenaltyStat;     // Chỉ số bị trừ khi rơi vào bậc Low
        public int lowPenaltyDelta;         // Lượng trừ khi rơi vào bậc Low (thường là -1)
        public string lowOutcomeTextVn;     // Văn bản kết quả khi thất bại (Low)

        public bool grantsLibraryClue;      // Có cấp manh mối mật mã Thư Viện hay không
        public bool triggersCryptSpikesOnFail; // Có kích hoạt bẫy chông sắt Hầm Mộ khi thất bại không
    }

    // Cấu trúc lưu kết quả sau khi người chơi hoàn thành tung xúc xắc một sự kiện phòng.
    [Serializable]
    public struct RoomEventOutcomeResult
    {
        public string roomKey;
        public string roomDisplayNameVn;
        public string eventTitleVn;
        public string storyTextVn;
        public StatType rollStat;
        public int[] rolls;
        public int totalRoll;
        public RoomEventTier tier;
        public StatType affectedStat;
        public int statDelta;
        public string outcomeTextVn;
        public bool triggeredCryptSpikes;
        public bool grantedLibraryClue;
    }

    // Danh mục chuẩn chứa 7 sự kiện phòng phong cách Betrayal
    // (không tính Sảnh Chính và 3 phòng vật phẩm: Kho Vũ Khí, Gác Mái, Phòng Thí Nghiệm).
    public static class RoomEventCatalog
    {
        // Bảng tra cứu sự kiện theo tên phòng đã chuẩn hóa (không phân biệt hoa thường).
        private static readonly Dictionary<string, RoomEventDefinition> byNormalizedKey =
            new Dictionary<string, RoomEventDefinition>(StringComparer.OrdinalIgnoreCase);

        // Danh sách giữ nguyên thứ tự toàn bộ 7 sự kiện đã đăng ký.
        private static readonly List<RoomEventDefinition> allEvents = new List<RoomEventDefinition>();

        // Constructor tĩnh khởi tạo và đăng ký toàn bộ 7 sự kiện phòng khi lớp được nạp lần đầu.
        static RoomEventCatalog()
        {
            // Đăng ký sự kiện phòng Thư Viện (thử thách Tinh Thần, luôn cấp manh mối mật mã).
            Register(new RoomEventDefinition
            {
                roomKey = "Library",
                roomDisplayNameVn = "Thư Viện",
                eventTitleVn = "LỜI THÌ THẦM CỦA VỊ QUẢN THƯ",
                propHintVn = "Hồn Ma Học Giả / Giá Sách Cổ",
                targetPropName = "ClueVisual",
                storyTextVn = "Giữa ánh trăng lạnh xuyên qua khung cửa vòm, bóng mờ của vị quản thư cũ vẫn đang lật từng trang cổ thư ố vàng. Ông ta ngước đôi mắt rỗng lên nhìn bạn và thì thầm mật mã phong ấn dinh thự — nhưng tri thức bị nguyền rủa ấy đang xoáy sâu vào tâm trí bạn.",
                rollStat = StatType.Sanity,
                highRewardStat = StatType.Sanity,
                highRewardDelta = 1,
                highOutcomeTextVn = "Tâm trí vững vàng! Bạn giải mã trọn vẹn cổ thư: +1 Tinh Thần và nhận Manh Mối Mật Mã.",
                midOutcomeTextVn = "Bạn giữ được bình tĩnh, kịp ghi chép lại Manh Mối Mật Mã mà không bị tổn hại tinh thần.",
                lowPenaltyStat = StatType.Sanity,
                lowPenaltyDelta = -1,
                lowOutcomeTextVn = "Tiếng thì thầm dội vang khiến bạn choáng váng: -1 Tinh Thần (nhưng bạn vẫn ghi nhận được Manh Mối Mật Mã).",
                grantsLibraryClue = true,
                triggersCryptSpikesOnFail = false
            });

            // Đăng ký sự kiện Phòng Làm Việc (thử thách Tinh Thần quanh bảng ghim thám tử và két sắt).
            Register(new RoomEventDefinition
            {
                roomKey = "Study",
                roomDisplayNameVn = "Phòng Làm Việc",
                eventTitleVn = "HỒ SƠ MẤT TÍCH GIA TỘC BLACKFORD",
                propHintVn = "Bảng Ghim Thám Tử / Két Sắt",
                targetPropName = "Prop_Detective_Corkboard",
                storyTextVn = "Những sợi chỉ đỏ nối chằng chịt các bức ảnh nạn nhân trên bảng ghim dẫn thẳng đến ổ khóa số của chiếc két sắt âm tường. Khi ngón tay bạn chạm vào núm xoay lạnh toát, một luồng ảo ảnh tâm linh tràn ra từ xấp hồ sơ mật bên trong.",
                rollStat = StatType.Sanity,
                highRewardStat = StatType.Sanity,
                highRewardDelta = 1,
                highOutcomeTextVn = "Bạn xâu chuỗi chính xác mọi manh mối và phá giải bẫy tâm linh: +1 Tinh Thần.",
                midOutcomeTextVn = "Ổ khóa kẹt cứng giữa chừng, bạn kịp lùi tay lại — không bị ảnh hưởng gì.",
                lowPenaltyStat = StatType.Sanity,
                lowPenaltyDelta = -1,
                lowOutcomeTextVn = "Những hình ảnh kinh hoàng trong hồ sơ ám ảnh tâm trí bạn: -1 Tinh Thần.",
                grantsLibraryClue = false,
                triggersCryptSpikesOnFail = false
            });

            // Đăng ký sự kiện Nhà Bếp (thử thách Sức Mạnh với nồi thuốc hầm trên bếp gang).
            Register(new RoomEventDefinition
            {
                roomKey = "Kitchen",
                roomDisplayNameVn = "Nhà Bếp",
                eventTitleVn = "NỒI THUỐC HẦM TRÊN BẾP GANG",
                propHintVn = "Bếp Gang Đỏ Lửa",
                targetPropName = "Prop_CastIronStove",
                storyTextVn = "Bữa tiệc nửa đêm đã bị bỏ dở trong hoảng loạn, nhưng chiếc bếp gang vẫn rực than đỏ. Một nồi thuốc hầm kỳ dị đang sôi sùng sục, bốc lên làn khói đen nồng nặc mùi thảo dược cổ và sắt rỉ. Bạn quyết định mở nắp nồi để kiểm tra.",
                rollStat = StatType.Might,
                highRewardStat = StatType.Might,
                highRewardDelta = 1,
                highOutcomeTextVn = "Hơi thuốc thảo dược cổ hòa cùng sức bền của bạn giúp cơ thể sảng khoái lạ thường: +1 Sức Mạnh.",
                midOutcomeTextVn = "Bạn nín thở đậy vung lại thật nhanh, khói đen tan đi mà không gây ảnh hưởng gì.",
                lowPenaltyStat = StatType.Might,
                lowPenaltyDelta = -1,
                lowOutcomeTextVn = "Luồng hơi nóng và khói độc bùng lên bỏng rát cánh tay bạn: -1 Sức Mạnh.",
                grantsLibraryClue = false,
                triggersCryptSpikesOnFail = false
            });

            // Đăng ký sự kiện Nhà Kính (thử thách Tốc Độ quanh đài phun nước rêu giữa vườn hoa độc).
            Register(new RoomEventDefinition
            {
                roomKey = "Conservatory",
                roomDisplayNameVn = "Nhà Kính",
                eventTitleVn = "DÒNG NƯỚC CỔ GIỮA VƯỜN HOA ĐỘC",
                propHintVn = "Đài Phun Nước Rêu",
                targetPropName = "Prop_Conservatory_Fountain",
                storyTextVn = "Qua những ô kính vỡ nát, mưa bão nuôi lớn đám dây gai đen và hoa đỏ độc đang khép chặt quanh đài phun nước rêu phong. Dòng nước giữa đài bất ngờ phát sáng xanh dịu, nhưng các nhánh gai bắt đầu cựa quậy như muốn quấn lấy chân bạn.",
                rollStat = StatType.Speed,
                highRewardStat = StatType.Speed,
                highRewardDelta = 1,
                highOutcomeTextVn = "Bạn lách gọn qua bụi gai đen và vốc được dòng nước cổ thanh tẩy: +1 Tốc Độ.",
                midOutcomeTextVn = "Bạn nhảy lùi ra kịp thời trước khi dây gai khép lại — không bị ảnh hưởng gì.",
                lowPenaltyStat = StatType.Speed,
                lowPenaltyDelta = -1,
                lowOutcomeTextVn = "Gai độc cứa rách cổ chân khiến bước chạy của bạn nặng nề hơn: -1 Tốc Độ.",
                grantsLibraryClue = false,
                triggersCryptSpikesOnFail = false
            });

            // Đăng ký sự kiện Hầm Rượu (thử thách Sức Mạnh khi cạy thùng rượu khắc ấn ký).
            Register(new RoomEventDefinition
            {
                roomKey = "Wine Cellar",
                roomDisplayNameVn = "Hầm Rượu",
                eventTitleVn = "THÙNG RƯỢU KHẮC ẤN KÝ NGHI LỄ",
                propHintVn = "Thùng Rượu Phong Ấn",
                targetPropName = "DoubleWineBarrels",
                storyTextVn = "Sâu trong góc ẩm ướt của Hầm Rượu, một thùng gỗ sồi cổ khắc đầy ấn ký nghi lễ đang rỉ ra thứ chất lỏng đỏ sẫm mang mùi sắt lạnh buốt. Bạn dùng hết sức để cạy nắp thùng tìm bí mật bị giấu kín bên trong.",
                rollStat = StatType.Might,
                highRewardStat = StatType.Might,
                highRewardDelta = 1,
                highOutcomeTextVn = "Bạn bật tung nắp thùng và tìm thấy bình dược tửu tiếp thêm sinh lực: +1 Sức Mạnh.",
                midOutcomeTextVn = "Chiếc thùng cổ quá chắc chắn không nhúc nhích, bạn đành bỏ qua — không bị ảnh hưởng gì.",
                lowPenaltyStat = StatType.Speed,
                lowPenaltyDelta = -1,
                lowOutcomeTextVn = "Thùng gỗ vỡ toác, dòng rượu lạnh buốt và mảnh gỗ trượt dưới chân khiến bạn trẹo gót: -1 Tốc Độ.",
                grantsLibraryClue = false,
                triggersCryptSpikesOnFail = false
            });

            // Đăng ký sự kiện Hầm Mộ (thử thách Tốc Độ né cơ quan chông sắt khi thất bại).
            Register(new RoomEventDefinition
            {
                roomKey = "Crypt",
                roomDisplayNameVn = "Hầm Mộ",
                eventTitleVn = "CƠ QUAN CHÔNG SẮT QUAN TÀI ĐÁ",
                propHintVn = "Quan Tài Đá & Bẫy Chông Sắt",
                targetPropName = "Prop_Stone_Sarcophagus",
                storyTextVn = "Dưới ánh đuốc chập chờn, dòng văn bia trên nắp quan tài đá gia tộc bị cào xước từ bên trong. Vừa khi bạn chạm tay vào phiến đá, cơ quan ngầm dưới sàn bỗng vang lên tiếng lách cách chói tai — hàng chông sắt ẩn dưới lưới sàn sắp bật tung lên!",
                rollStat = StatType.Speed,
                highRewardStat = StatType.Sanity,
                highRewardDelta = 1,
                highOutcomeTextVn = "Bạn lộn người né gọn bẫy chông và kịp chộp lấy lá bùa hộ mệnh cổ: +1 Tinh Thần.",
                midOutcomeTextVn = "Bạn giật mình nhảy lùi ra khỏi tấm lưới sàn vừa kịp lúc — không hề hấn gì.",
                lowPenaltyStat = StatType.Might,
                lowPenaltyDelta = -1,
                lowOutcomeTextVn = "Cơ quan bẫy chông sắt 5 tầng bật tung lên đâm sượt qua vai bạn! (-1 Sức Mạnh).",
                grantsLibraryClue = false,
                triggersCryptSpikesOnFail = true
            });

            // Đăng ký sự kiện Phòng Gương (thử thách Tinh Thần khi đối diện gương ma cổ).
            Register(new RoomEventDefinition
            {
                roomKey = "Mirror Room",
                roomDisplayNameVn = "Phòng Gương",
                eventTitleVn = "ẢNH PHẢN CHIẾU TRONG GƯƠNG MA",
                propHintVn = "Gương Ma Cổ / Tượng Lich",
                targetPropName = "Prop_Haunted_Mirror",
                storyTextVn = "Giữa căn phòng phủ đầy ánh sao hư không, chiếc gương cổ nứt vỡ không phản chiếu hiện tại — nó cho thấy chính bóng dáng bạn đang bị màn sương đen nuốt chửng dần từ phía sau. Mặt gương gợn sóng như mời gọi bạn đối diện nỗi sợ của mình.",
                rollStat = StatType.Sanity,
                highRewardStat = StatType.Sanity,
                highRewardDelta = 1,
                highOutcomeTextVn = "Bạn nhìn thẳng vào nỗi sợ và đập tan ảo ảnh trong gương: +1 Tinh Thần.",
                midOutcomeTextVn = "Bạn quay mặt đi kịp lúc, giữ vững tâm trí trước cám dỗ của chiếc gương — không bị ảnh hưởng.",
                lowPenaltyStat = StatType.Sanity,
                lowPenaltyDelta = -1,
                lowOutcomeTextVn = "Bóng tối trong gương vươn tay bóp nghẹt ý chí của bạn: -1 Tinh Thần.",
                grantsLibraryClue = false,
                triggersCryptSpikesOnFail = false
            });
        }

        // Đăng ký một định nghĩa sự kiện vào từ điển tra cứu theo khóa chuẩn hóa và danh sách tổng.
        private static void Register(RoomEventDefinition def)
        {
            // Chuẩn hóa tên phòng (bỏ khoảng trắng/chữ hoa) để tra cứu không phụ thuộc cách viết.
            string norm = VietnameseLocalization.NormalizeRoomKey(def.roomKey);
            byNormalizedKey[norm] = def;
            allEvents.Add(def);
        }

        // Trả về danh sách chỉ đọc gồm toàn bộ 7 sự kiện phòng.
        public static IReadOnlyList<RoomEventDefinition> AllEvents => allEvents;

        // Kiểm tra tên phòng truyền vào có thuộc danh sách phòng sự kiện hay không.
        public static bool IsEventRoom(string roomName)
        {
            // Tái sử dụng TryGetEvent và bỏ qua đối tượng định nghĩa trả về.
            return TryGetEvent(roomName, out _);
        }

        // Tìm định nghĩa sự kiện tương ứng với tên phòng (trả false nếu không phải phòng sự kiện).
        public static bool TryGetEvent(string roomName, out RoomEventDefinition definition)
        {
            // Chuẩn hóa tên phòng trước khi tra từ điển.
            string norm = VietnameseLocalization.NormalizeRoomKey(roomName);
            return byNormalizedKey.TryGetValue(norm, out definition);
        }

        public const int HighTierMinRoll = 4; // Ngưỡng tổng xúc xắc tối thiểu để đạt kết quả tốt (High)
        public const int MidTierRoll = 3;     // Tổng xúc xắc đạt kết quả trung lập (Mid)
        public const int LowTierMaxRoll = 2;  // Ngưỡng tổng xúc xắc tối đa bị tính thất bại (Low)

        // Phân loại tổng điểm xúc xắc thành bậc Low, Mid hoặc High.
        public static RoomEventTier ClassifyRollTotal(int totalRoll)
        {
            // Từ 4 điểm trở lên là thành công cao (High).
            if (totalRoll >= HighTierMinRoll) return RoomEventTier.High;
            // Đúng 3 điểm là trung lập (Mid).
            if (totalRoll == MidTierRoll) return RoomEventTier.Mid;
            // Từ 2 điểm trở xuống là thất bại (Low).
            return RoomEventTier.Low;
        }

        // Đánh giá đầy đủ kết quả sự kiện phòng dựa trên định nghĩa và mảng xúc xắc đã tung.
        public static RoomEventOutcomeResult EvaluateOutcome(RoomEventDefinition def, int[] rolls, int totalRoll)
        {
            // Xếp bậc kết quả theo tổng xúc xắc.
            RoomEventTier tier = ClassifyRollTotal(totalRoll);
            // Khởi tạo gói kết quả với thông tin chung của sự kiện và dữ liệu lần tung.
            RoomEventOutcomeResult result = new RoomEventOutcomeResult
            {
                roomKey = def.roomKey,
                roomDisplayNameVn = def.roomDisplayNameVn,
                eventTitleVn = def.eventTitleVn,
                storyTextVn = def.storyTextVn,
                rollStat = def.rollStat,
                rolls = rolls ?? Array.Empty<int>(), // Đảm bảo mảng rolls không bị null
                totalRoll = totalRoll,
                tier = tier,
                grantedLibraryClue = def.grantsLibraryClue
            };

            // Áp dụng chỉ số thưởng/phạt, lời mô tả và cờ bẫy chông theo từng bậc.
            switch (tier)
            {
                case RoomEventTier.High:
                    // Thành công: nhận điểm thưởng và không kích hoạt bẫy chông.
                    result.affectedStat = def.highRewardStat;
                    result.statDelta = def.highRewardDelta;
                    result.outcomeTextVn = def.highOutcomeTextVn;
                    result.triggeredCryptSpikes = false;
                    break;
                case RoomEventTier.Mid:
                    // Trung lập: không thay đổi chỉ số và không kích hoạt bẫy chông.
                    result.affectedStat = def.rollStat;
                    result.statDelta = 0;
                    result.outcomeTextVn = def.midOutcomeTextVn;
                    result.triggeredCryptSpikes = false;
                    break;
                default:
                    // Thất bại: chịu điểm phạt và kích hoạt bẫy chông nếu sự kiện có cấu hình (Hầm Mộ).
                    result.affectedStat = def.lowPenaltyStat;
                    result.statDelta = def.lowPenaltyDelta;
                    result.outcomeTextVn = def.lowOutcomeTextVn;
                    result.triggeredCryptSpikes = def.triggersCryptSpikesOnFail;
                    break;
            }

            // Trả về đối tượng kết quả hoàn chỉnh cho controller và giao diện.
            return result;
        }
    }
}
