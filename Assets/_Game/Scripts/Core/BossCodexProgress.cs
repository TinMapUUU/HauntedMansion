using System;
using UnityEngine;
using HauntedMansion.Scenario;

namespace HauntedMansion.Core
{
    public struct BossDossierProfile
    {
        public ScenarioType Scenario;
        public string BossNameVn;
        public string BossTitleVn;
        public string WinConditionVn;
        public string StatsAndWeaknessVn;
        public string HiddenSkillsVn;
        public string CombinedDossierText;
        public string PortraitResourcePath;
    }

    /// <summary>
    /// Persistent PlayerPrefs progression for Boss Win-Condition Codex + First-Run Quest Book flag.
    /// Strict secret rule: Boss entries remain locked until the Player defeats that Boss in a Victory!
    /// </summary>
    public static class BossCodexProgress
    {
        public const string PrefManiacUnlocked = "HM_Codex_ManiacUnlocked"; // Khóa PlayerPrefs lưu trạng thái đã mở khóa hồ sơ Boss Maniac hay chưa
        public const string PrefManiacWins = "HM_Codex_ManiacWins"; // Khóa PlayerPrefs lưu tổng số lần người chơi thắng kịch bản Maniac
        public const string PrefGhostUnlocked = "HM_Codex_GhostUnlocked"; // Khóa PlayerPrefs lưu trạng thái đã mở khóa hồ sơ Boss Ghost hay chưa
        public const string PrefGhostWins = "HM_Codex_GhostWins"; // Khóa PlayerPrefs lưu tổng số lần người chơi thắng kịch bản Ghost
        public const string PrefSeenIntroQuestBook = "HM_HasSeenIntroQuestBook"; // Khóa PlayerPrefs ghi nhớ người chơi đã xem sổ hướng dẫn mở đầu hay chưa

        public static event Action OnCodexUpdated; // Sự kiện phát ra mỗi khi tiến độ Hồ sơ Boss thay đổi để cập nhật UI

        public static bool IsUnlocked(ScenarioType scenario) // Hàm kiểm tra hồ sơ của loại Boss tương ứng đã được mở khóa chưa
        {
            if (scenario == ScenarioType.Maniac) // Kiểm tra xem đối tượng cần tra cứu có phải Boss Maniac hay không
                return PlayerPrefs.GetInt(PrefManiacUnlocked, 0) != 0; // Đọc giá trị int từ PlayerPrefs và trả về true nếu khác 0 (đã mở)
            if (scenario == ScenarioType.Ghost) // Kiểm tra xem đối tượng cần tra cứu có phải thực thể Ghost hay không
                return PlayerPrefs.GetInt(PrefGhostUnlocked, 0) != 0; // Đọc trạng thái mở khóa hồ sơ Ghost từ bộ nhớ lưu trữ PlayerPrefs
            return false; // Trả về false với các giá trị ScenarioType không hợp lệ hoặc là None
        }

        public static int GetWinCount(ScenarioType scenario) // Hàm đọc tổng số lần người chơi đã đánh bại kịch bản boss tương ứng.
        {
            if (scenario == ScenarioType.Maniac) // Kiểm tra nếu kịch bản đang hỏi là boss Kẻ Sát Nhân (Maniac).
                return Mathf.Max(0, PlayerPrefs.GetInt(PrefManiacWins, 0)); // Đọc số trận thắng Maniac từ PlayerPrefs và chặn không cho âm.
            if (scenario == ScenarioType.Ghost) // Kiểm tra nếu kịch bản đang hỏi là boss Ác Linh (Ghost).
                return Mathf.Max(0, PlayerPrefs.GetInt(PrefGhostWins, 0)); // Đọc số trận thắng Ghost từ PlayerPrefs và đảm bảo giá trị tối thiểu bằng 0.
            return 0; // Trả về 0 nếu kịch bản truyền vào chưa xác định.
        }

        public static int UnlockedCount => // Thuộc tính tính nhanh tổng số boss đã được mở khóa trong Hồ sơ Boss:
            (IsUnlocked(ScenarioType.Maniac) ? 1 : 0) + // Cộng thêm 1 nếu đã từng thắng và mở khóa hồ sơ Maniac,
            (IsUnlocked(ScenarioType.Ghost) ? 1 : 0); // Cộng thêm 1 nếu đã từng thắng và mở khóa hồ sơ Ghost.

        public static void UnlockBoss(ScenarioType scenario) // Hàm mở khóa hồ sơ Boss trong Codex và tăng số lần thắng vào PlayerPrefs
        {
            if (scenario == ScenarioType.Maniac) // Nếu người chơi vừa thắng ở kịch bản Maniac (Kẻ Sát Nhân)
            {
                PlayerPrefs.SetInt(PrefManiacUnlocked, 1); // Lưu cờ 1 vào PlayerPrefs đánh dấu đã mở khóa hồ sơ Maniac
                PlayerPrefs.SetInt(PrefManiacWins, GetWinCount(ScenarioType.Maniac) + 1); // Tăng tổng số lần thắng Maniac thêm 1 và lưu lại vào PlayerPrefs
            }
            else if (scenario == ScenarioType.Ghost) // Ngược lại nếu người chơi vừa thắng ở kịch bản Ghost (Hồn Ma)
            {
                PlayerPrefs.SetInt(PrefGhostUnlocked, 1); // Lưu cờ 1 vào PlayerPrefs đánh dấu đã mở khóa hồ sơ Ghost
                PlayerPrefs.SetInt(PrefGhostWins, GetWinCount(ScenarioType.Ghost) + 1); // Tăng tổng số lần thắng Ghost thêm 1 và lưu lại vào PlayerPrefs
            }
            else // Trường hợp kịch bản không thuộc Maniac hay Ghost (ví dụ None)
            {
                return; // Thoát hàm ngay, không lưu dữ liệu mở khóa không hợp lệ
            }

            PlayerPrefs.Save();
            OnCodexUpdated?.Invoke();
        }

        public static void ResetCodex()
        {
            PlayerPrefs.SetInt(PrefManiacUnlocked, 0);
            PlayerPrefs.SetInt(PrefManiacWins, 0);
            PlayerPrefs.SetInt(PrefGhostUnlocked, 0);
            PlayerPrefs.SetInt(PrefGhostWins, 0);
            PlayerPrefs.Save();
            OnCodexUpdated?.Invoke();
        }

        public static bool HasSeenIntroQuestBook => PlayerPrefs.GetInt(PrefSeenIntroQuestBook, 0) != 0;

        public static void MarkIntroQuestBookSeen()
        {
            PlayerPrefs.SetInt(PrefSeenIntroQuestBook, 1);
            PlayerPrefs.Save();
        }

        public static void ResetIntroQuestBookSeen()
        {
            PlayerPrefs.SetInt(PrefSeenIntroQuestBook, 0);
            PlayerPrefs.Save();
        }

        public static BossDossierProfile GetProfile(ScenarioType scenario)
        {
            if (scenario == ScenarioType.Ghost)
            {
                string win = "• Gom đủ 5/5 Sức Mạnh Linh Hồn từ việc tập kích thắng hoặc hiến tế Tay Sai.\n• Hoặc kéo chỉ số Tinh Thần của Thám Tử về 0.";
                string stats = "• Sức Mạnh Tinh Thần: 4 xúc xắc | Máu: 6 HP | Di chuyển: 3 xúc xắc (tối thiểu 1 bước).\n• Điểm yếu: Đạn Muối (đấu Tinh Thần + Súng) hoặc Nghi Lễ Phòng Gương (Manh Mối + 3 đồ).";
                string skills = "• Tái sinh Tay Sai mỗi 2 lượt (chúng đổi hướng hiến tế cho Ác Linh khi bạn cầm >= 2 đồ rương).\n• Hút +1 Linh Hồn khi tập kích thắng và 'Tắt Lửa' thu hẹp đèn pin còn 4.5m.";
                return new BossDossierProfile
                {
                    Scenario = ScenarioType.Ghost,
                    BossNameVn = "ÁC LINH BLACKFORD (THE GHOST)",
                    BossTitleVn = "Bóng Ma Oán Hận Trăm Năm",
                    WinConditionVn = win,
                    StatsAndWeaknessVn = stats,
                    HiddenSkillsVn = skills,
                    CombinedDossierText =
                        "HỒ SƠ BÍ MẬT ĐÃ GIẢI MÃ — ĐIỀU KIỆN THẮNG CỦA BOSS\n" +
                        "• Điều kiện thắng của Ác Linh: Gom đủ 5/5 Sức Mạnh Linh Hồn hoặc kéo Tinh Thần bạn về 0 (Sức Mạnh Tinh Thần 4, di chuyển 3 xúc xắc).\n" +
                        "• Kỹ năng ẩn: Tái sinh Tay Sai mỗi 2 lượt (hiến tế khi bạn cầm >= 2 đồ rương), hút +1 Linh Hồn khi tập kích thắng và 'Tắt Lửa' thu hẹp đèn pin.",
                    PortraitResourcePath = "Portraits/Char_Ghost"
                };
            }

            string maniacWin = "• Kéo bất kỳ chỉ số nào của Thám Tử về 0 (Sức Mạnh, Tinh Thần hoặc Tốc Độ).\n• Hoặc ép bạn kiệt sức không thể mở khóa bẫy Hầm Rượu.";
            string maniacStats = "• Sức Mạnh: 5 xúc xắc | Di chuyển: 3 xúc xắc (tối thiểu 1 bước).\n• Đặc tính & Điểm yếu: MIỄN NHIỄM ĐẠN SÚNG! Chỉ bị tiêu diệt khi bị nhử vào Hầm Rượu và dính Đèn Chùm Sắt (cần Chốt Khóa).";
            string maniacSkills = "• Đòn thắng chênh >= 2 đánh rơi 1 trang bị phụ sang phòng khác.\n• Mỗi 2 lượt trong phạm vi <= 2 phòng kích hoạt 'Sát Khí Gầm Rú' gây hoảng loạn (-1 bước đi).";
            return new BossDossierProfile
            {
                Scenario = ScenarioType.Maniac,
                BossNameVn = "KẺ SÁT NHÂN (THE MANIAC)",
                BossTitleVn = "Đồ Tể Đeo Mặt Nạ Dinh Thự",
                WinConditionVn = maniacWin,
                StatsAndWeaknessVn = maniacStats,
                HiddenSkillsVn = maniacSkills,
                CombinedDossierText =
                    "HỒ SƠ BÍ MẬT ĐÃ GIẢI MÃ — ĐIỀU KIỆN THẮNG CỦA BOSS\n" +
                    "• Điều kiện thắng của Kẻ Sát Nhân: Kéo bất kỳ chỉ số nào của Thám Tử về 0 (Sức Mạnh 5, di chuyển 3 xúc xắc, miễn nhiễm đạn).\n" +
                    "• Kỹ năng ẩn: Đòn thắng chênh >= 2 đánh rơi 1 trang bị sang phòng khác; mỗi 2 lượt kích hoạt 'Sát Khí Gầm Rú' gây hoảng loạn (-1 bước đi).",
                PortraitResourcePath = "Portraits/Char_Maniac"
            };
        }

        public static Sprite LoadPortraitSprite(ScenarioType scenario)
        {
            BossDossierProfile profile = GetProfile(scenario);
            if (string.IsNullOrEmpty(profile.PortraitResourcePath))
                return null;
            return Resources.Load<Sprite>(profile.PortraitResourcePath);
        }
    }
}
