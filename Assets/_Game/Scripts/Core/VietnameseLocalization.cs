using System;
using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;

namespace HauntedMansion.Core
{
    /// <summary>
    /// Central Vietnamese localization helper & canonical 11-room minimap color palette.
    /// Keeps internal English identifiers intact for deterministic game logic and regression tests
    /// while rendering 100% Vietnamese strings across all player-facing UI.
    /// </summary>
    public static class VietnameseLocalization
    {
        public static string NormalizeRoomKey(string roomName)
        {
            if (string.IsNullOrWhiteSpace(roomName))
                return "";

            string trimmed = roomName.Trim();
            string compact = trimmed
                .Replace("Room_", "")
                .Replace("Room", "")
                .Replace(" ", "")
                .Replace("_", "")
                .ToLowerInvariant();

            switch (compact)
            {
                case "foyer":
                case "entrancehall":
                case "grandhall":
                case "sảnhchính":
                case "sanhchinh":
                    return "foyer";
                case "armory":
                case "gunroom":
                case "khovũkhí":
                case "khovukhi":
                    return "armory";
                case "attic":
                case "vault":
                case "gácmái":
                case "gacmai":
                    return "attic";
                case "crypt":
                case "hầmmộ":
                case "hammo":
                    return "crypt";
                case "laboratory":
                case "lab":
                case "phòngthínghiệm":
                case "phongthinghiem":
                    return "laboratory";
                case "library":
                case "thưviện":
                case "thuvien":
                    return "library";
                case "study":
                case "phònglàmviệc":
                case "phonglamviec":
                    return "study";
                case "kitchen":
                case "nhàbếp":
                case "nhabep":
                    return "kitchen";
                case "conservatory":
                case "nhàkính":
                case "nhakinh":
                    return "conservatory";
                case "winecellar":
                case "cellar":
                case "hầmrượu":
                case "hamruou":
                    return "winecellar";
                case "mirror":
                case "mirrorroom":
                case "ritualchamber":
                case "phònggương":
                case "phongguong":
                    return "mirror";
                default:
                    return compact;
            }
        }

        public static string GetRoomDisplayName(string roomName)
        {
            if (string.IsNullOrWhiteSpace(roomName))
                return "Hành Lang";

            switch (NormalizeRoomKey(roomName))
            {
                case "foyer": return "Sảnh Chính";
                case "armory": return "Kho Vũ Khí";
                case "attic": return "Gác Mái";
                case "crypt": return "Hầm Mộ";
                case "laboratory": return "Phòng Thí Nghiệm";
                case "library": return "Thư Viện";
                case "study": return "Phòng Làm Việc";
                case "kitchen": return "Nhà Bếp";
                case "conservatory": return "Nhà Kính";
                case "winecellar": return "Hầm Rượu";
                case "mirror": return "Phòng Gương";
                default: return roomName;
            }
        }

        public static string GetRoomTypeLabel(RoomType type)
        {
            switch (type)
            {
                case RoomType.Foyer: return "Sảnh An Toàn";
                case RoomType.Item: return "Phòng Vật Phẩm";
                case RoomType.Event: return "Phòng Sự Kiện Ám Ảnh";
                default: return "Phòng Dinh Thự";
            }
        }

        public static Color GetRoomMinimapColor(string roomName)
        {
            string hex = GetRoomMinimapColorHex(roomName);
            if (ColorUtility.TryParseHtmlString(hex, out Color parsed))
                return parsed;
            return new Color(0.55f, 0.58f, 0.63f, 1f);
        }

        public static string GetRoomMinimapColorHex(string roomName)
        {
            switch (NormalizeRoomKey(roomName))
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
                default: return "#6E7785";
            }
        }

        public static string GetStatDisplayName(StatType stat)
        {
            switch (stat)
            {
                case StatType.Might: return "Sức Mạnh";
                case StatType.Sanity: return "Tinh Thần";
                case StatType.Speed: return "Tốc Độ";
                default: return stat.ToString();
            }
        }

        public static string GetGamePhaseDisplayName(GamePhase phase)
        {
            switch (phase)
            {
                case GamePhase.Exploration: return "Khám Phá";
                case GamePhase.Haunt: return "Ám Ảnh";
                case GamePhase.GameOver: return "Thất Bại";
                case GamePhase.Victory: return "Chiến Thắng";
                default: return phase.ToString();
            }
        }

        public static string GetTurnPhaseDisplayName(TurnPhase phase)
        {
            switch (phase)
            {
                case TurnPhase.Exploration: return "Khám Phá";
                case TurnPhase.PlayerTurn: return "Lượt Người Chơi";
                case TurnPhase.MonsterTurn: return "Lượt Quái Vật";
                case TurnPhase.Waiting: return "Đang Xử Lý";
                default: return phase.ToString();
            }
        }

        public static string GetScenarioDisplayName(ScenarioType scenario)
        {
            switch (scenario)
            {
                case ScenarioType.Maniac: return "Kẻ Sát Nhân";
                case ScenarioType.Ghost: return "Ác Linh";
                default: return "Chưa Kích Hoạt";
            }
        }

        public static string GetMonsterDisplayName(MonsterType type)
        {
            switch (type)
            {
                case MonsterType.Maniac: return "Kẻ Sát Nhân";
                case MonsterType.Ghost: return "Ác Linh";
                case MonsterType.Minion: return "Tay Sai";
                default: return "Quái Vật";
            }
        }

        public static string GetItemDisplayName(ItemData item)
        {
            if (item == null)
                return "Vật Phẩm";

            string lower = (item.itemName ?? "").Trim().ToLowerInvariant();
            if (lower.Contains("old revolver") || (item.itemId ?? "").Contains("starting_revolver"))
                return "Súng Lục Cũ";
            if (lower.Contains("pistol") || lower.Contains("revolver") || item.itemType == ItemType.Gun)
                return item.bonusDice >= 2 ? "Súng Lục Bạc" : "Súng Lục Cũ";
            if (lower.Contains("armor") || lower.Contains("vest") || item.itemType == ItemType.Armor)
                return "Áo Giáp Chống Đạn";
            if (lower.Contains("shoes") || lower.Contains("boots") || item.itemType == ItemType.Shoes)
                return "Giày Da Nhẹ";
            if (lower.Contains("medical") || lower.Contains("first aid") || item.itemType == ItemType.Medical)
                return "Hộp Cứu Thương";

            return string.IsNullOrWhiteSpace(item.itemName) ? "Vật Phẩm" : item.itemName;
        }

        public static string GetItemDescription(ItemData item)
        {
            if (item == null)
                return "";

            switch (item.itemType)
            {
                case ItemType.Gun:
                    return $"Đạn VÔ HẠN (hồi chiêu bắn xa 1 lượt). Cộng +{Mathf.Max(1, item.bonusDice)} viên xúc xắc khi giao tranh và cho phép bắn tầm xa theo đường thẳng (1–2 phòng).";
                case ItemType.Armor:
                    return $"Áo giáp sợi Kevlar gia cố. Giảm -{Mathf.Max(1, item.damageReduction)} sát thương khi bị quái vật tấn công.";
                case ItemType.Shoes:
                    return $"Giày da bền nhẹ. Tăng +{Mathf.Max(1, item.speedBonus)} Tốc Độ di chuyển mỗi lượt.";
                case ItemType.Medical:
                    return "Bộ dụng cụ y tế khẩn cấp dùng để sơ cứu vết thương.";
                default:
                    return string.IsNullOrWhiteSpace(item.description) ? "Vật phẩm cổ thu thập được trong dinh thự." : item.description;
            }
        }

        public static IReadOnlyList<string> AllCanonicalRoomKeys { get; } = new[]
        {
            "Foyer", "Armory", "Attic", "Crypt", "Laboratory",
            "Library", "Study", "Kitchen", "Conservatory", "Wine Cellar", "Mirror Room"
        };
    }
}
