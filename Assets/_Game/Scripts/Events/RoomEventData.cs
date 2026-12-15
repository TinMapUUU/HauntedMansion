using System;
using System.Collections.Generic;
using HauntedMansion.Core;
using HauntedMansion.Player;

namespace HauntedMansion.Events
{
    public enum RoomEventTier
    {
        Low,    // <= 2
        Mid,    // == 3
        High    // >= 4
    }

    [Serializable]
    public class RoomEventDefinition
    {
        public string roomKey;              // Canonical English room name e.g. "Library"
        public string roomDisplayNameVn;    // Vietnamese room name e.g. "Thư Viện"
        public string eventTitleVn;         // Parchment letter title
        public string propHintVn;           // Prop name hint
        public string targetPropName;       // Primary prop GameObject name inside room prefab
        public string storyTextVn;          // Full Betrayal-style story text
        public StatType rollStat;           // Stat used to roll dice

        public StatType highRewardStat;
        public int highRewardDelta;         // Usually +1
        public string highOutcomeTextVn;

        public string midOutcomeTextVn;     // Neutral / no stat change

        public StatType lowPenaltyStat;
        public int lowPenaltyDelta;         // Usually -1
        public string lowOutcomeTextVn;

        public bool grantsLibraryClue;
        public bool triggersCryptSpikesOnFail;
    }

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

    /// <summary>
    /// Canonical catalog for the 7 Betrayal-style Room Events
    /// (excluding Foyer and the 3 Item rooms: Armory, Attic, Laboratory).
    /// </summary>
    public static class RoomEventCatalog
    {
        private static readonly Dictionary<string, RoomEventDefinition> byNormalizedKey =
            new Dictionary<string, RoomEventDefinition>(StringComparer.OrdinalIgnoreCase);

        private static readonly List<RoomEventDefinition> allEvents = new List<RoomEventDefinition>();

        static RoomEventCatalog()
        {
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

        private static void Register(RoomEventDefinition def)
        {
            string norm = VietnameseLocalization.NormalizeRoomKey(def.roomKey);
            byNormalizedKey[norm] = def;
            allEvents.Add(def);
        }

        public static IReadOnlyList<RoomEventDefinition> AllEvents => allEvents;

        public static bool IsEventRoom(string roomName)
        {
            return TryGetEvent(roomName, out _);
        }

        public static bool TryGetEvent(string roomName, out RoomEventDefinition definition)
        {
            string norm = VietnameseLocalization.NormalizeRoomKey(roomName);
            return byNormalizedKey.TryGetValue(norm, out definition);
        }

        public const int HighTierMinRoll = 4;
        public const int MidTierRoll = 3;
        public const int LowTierMaxRoll = 2;

        public static RoomEventTier ClassifyRollTotal(int totalRoll)
        {
            if (totalRoll >= HighTierMinRoll) return RoomEventTier.High;
            if (totalRoll == MidTierRoll) return RoomEventTier.Mid;
            return RoomEventTier.Low;
        }

        public static RoomEventOutcomeResult EvaluateOutcome(RoomEventDefinition def, int[] rolls, int totalRoll)
        {
            RoomEventTier tier = ClassifyRollTotal(totalRoll);
            RoomEventOutcomeResult result = new RoomEventOutcomeResult
            {
                roomKey = def.roomKey,
                roomDisplayNameVn = def.roomDisplayNameVn,
                eventTitleVn = def.eventTitleVn,
                storyTextVn = def.storyTextVn,
                rollStat = def.rollStat,
                rolls = rolls ?? Array.Empty<int>(),
                totalRoll = totalRoll,
                tier = tier,
                grantedLibraryClue = def.grantsLibraryClue
            };

            switch (tier)
            {
                case RoomEventTier.High:
                    result.affectedStat = def.highRewardStat;
                    result.statDelta = def.highRewardDelta;
                    result.outcomeTextVn = def.highOutcomeTextVn;
                    result.triggeredCryptSpikes = false;
                    break;
                case RoomEventTier.Mid:
                    result.affectedStat = def.rollStat;
                    result.statDelta = 0;
                    result.outcomeTextVn = def.midOutcomeTextVn;
                    result.triggeredCryptSpikes = false;
                    break;
                default:
                    result.affectedStat = def.lowPenaltyStat;
                    result.statDelta = def.lowPenaltyDelta;
                    result.outcomeTextVn = def.lowOutcomeTextVn;
                    result.triggeredCryptSpikes = def.triggersCryptSpikesOnFail;
                    break;
            }

            return result;
        }
    }
}
