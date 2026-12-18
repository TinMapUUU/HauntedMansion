using System;
using UnityEngine;
using HauntedMansion.Scenario;

namespace HauntedMansion.Core
{
    // Cấu trúc lưu toàn bộ thông tin hồ sơ hiển thị cho một loại Boss trong Codex.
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

    // Lưu trữ tiến độ Hồ sơ Điều kiện Thắng của Boss bằng PlayerPrefs kèm cờ đã xem Sổ Nhiệm Vụ lần đầu.
    // Quy tắc bảo mật nghiêm ngặt: hồ sơ Boss chỉ được mở khóa sau khi người chơi giành chiến thắng trước Boss đó.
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

            PlayerPrefs.Save(); // Ghi ngay toàn bộ thay đổi mở khóa và số trận thắng xuống bộ nhớ lưu trữ
            OnCodexUpdated?.Invoke(); // Phát sự kiện để giao diện Hồ sơ Boss tự động làm mới
        }

        // Đặt lại toàn bộ tiến độ mở khóa và số trận thắng của cả hai Boss trong PlayerPrefs.
        public static void ResetCodex()
        {
            // Xóa cờ mở khóa và số trận thắng của Boss Maniac về 0
            PlayerPrefs.SetInt(PrefManiacUnlocked, 0);
            PlayerPrefs.SetInt(PrefManiacWins, 0);
            // Xóa cờ mở khóa và số trận thắng của Boss Ghost về 0
            PlayerPrefs.SetInt(PrefGhostUnlocked, 0);
            PlayerPrefs.SetInt(PrefGhostWins, 0);
            // Lưu ngay các giá trị vừa đặt lại xuống đĩa
            PlayerPrefs.Save();
            // Thông báo cho UI cập nhật lại trạng thái đã bị khóa
            OnCodexUpdated?.Invoke();
        }

        // Kiểm tra người chơi đã từng xem Sổ Nhiệm Vụ mở đầu hay chưa (khác 0 là đã xem).
        public static bool HasSeenIntroQuestBook => PlayerPrefs.GetInt(PrefSeenIntroQuestBook, 0) != 0;

        // Đánh dấu người chơi đã xem Sổ Nhiệm Vụ mở đầu và lưu vào PlayerPrefs.
        public static void MarkIntroQuestBookSeen()
        {
            // Ghi giá trị 1 cho cờ đã xem hướng dẫn mở đầu
            PlayerPrefs.SetInt(PrefSeenIntroQuestBook, 1);
            // Ép Unity lưu thay đổi xuống bộ nhớ bền vững ngay lập tức
            PlayerPrefs.Save();
        }

        // Đặt lại cờ đã xem Sổ Nhiệm Vụ mở đầu về chưa xem (hữu ích khi test hoặc reset dữ liệu).
        public static void ResetIntroQuestBookSeen()
        {
            // Ghi giá trị 0 để lần mở game tiếp theo hiện lại sổ hướng dẫn
            PlayerPrefs.SetInt(PrefSeenIntroQuestBook, 0);
            // Lưu ngay thay đổi xuống đĩa
            PlayerPrefs.Save();
        }

        // Trả về dữ liệu hồ sơ tiếng Việt đầy đủ (tên, điều kiện thắng, điểm yếu, kỹ năng ẩn, chân dung) của Boss.
        public static BossDossierProfile GetProfile(ScenarioType scenario)
        {
            // Nếu là kịch bản Ác Linh (Ghost) thì xây dựng và trả về hồ sơ tương ứng
            if (scenario == ScenarioType.Ghost)
            {
                // Chuẩn bị mô tả điều kiện thắng của Ác Linh
                string win = "• Gom đủ 5/5 Sức Mạnh Linh Hồn từ việc tập kích thắng hoặc hiến tế Tay Sai.\n• Hoặc kéo chỉ số Tinh Thần của Thám Tử về 0.";
                // Chuẩn bị mô tả chỉ số và điểm yếu của Ác Linh
                string stats = "• Sức Mạnh Tinh Thần: 4 xúc xắc | Máu: 6 HP | Di chuyển: 3 xúc xắc (tối thiểu 1 bước).\n• Điểm yếu: Đạn Muối (đấu Tinh Thần + Súng) hoặc Nghi Lễ Phòng Gương (Manh Mối + 3 đồ).";
                // Chuẩn bị mô tả kỹ năng ẩn của Ác Linh
                string skills = "• Tái sinh Tay Sai mỗi 2 lượt (chúng đổi hướng hiến tế cho Ác Linh khi bạn cầm >= 2 đồ rương).\n• Hút +1 Linh Hồn khi tập kích thắng và 'Tắt Lửa' thu hẹp đèn pin còn 4.5m.";
                // Trả về cấu trúc hồ sơ đầy đủ cho kịch bản Ghost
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

            // Các trường hợp còn lại mặc định trả về hồ sơ của Kẻ Sát Nhân (Maniac)
            // Chuẩn bị mô tả điều kiện thắng của Maniac
            string maniacWin = "• Kéo bất kỳ chỉ số nào của Thám Tử về 0 (Sức Mạnh, Tinh Thần hoặc Tốc Độ).\n• Hoặc ép bạn kiệt sức không thể mở khóa bẫy Hầm Rượu.";
            // Chuẩn bị mô tả chỉ số và điểm yếu của Maniac
            string maniacStats = "• Sức Mạnh: 5 xúc xắc | Di chuyển: 3 xúc xắc (tối thiểu 1 bước).\n• Đặc tính & Điểm yếu: MIỄN NHIỄM ĐẠN SÚNG! Chỉ bị tiêu diệt khi bị nhử vào Hầm Rượu và dính Đèn Chùm Sắt (cần Chốt Khóa).";
            // Chuẩn bị mô tả kỹ năng ẩn của Maniac
            string maniacSkills = "• Đòn thắng chênh >= 2 đánh rơi 1 trang bị phụ sang phòng khác.\n• Mỗi 2 lượt trong phạm vi <= 2 phòng kích hoạt 'Sát Khí Gầm Rú' gây hoảng loạn (-1 bước đi).";
            // Trả về cấu trúc hồ sơ đầy đủ cho kịch bản Maniac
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

        // Tải Sprite ảnh chân dung Boss từ thư mục Resources theo đường dẫn trong hồ sơ.
        public static Sprite LoadPortraitSprite(ScenarioType scenario)
        {
            // Lấy hồ sơ tương ứng để đọc đường dẫn ảnh chân dung
            BossDossierProfile profile = GetProfile(scenario);
            // Nếu đường dẫn rỗng thì trả về null ngay để tránh gọi Resources.Load không hợp lệ
            if (string.IsNullOrEmpty(profile.PortraitResourcePath))
                return null;
            // Nạp và trả về Sprite chân dung Boss từ Resources
            return Resources.Load<Sprite>(profile.PortraitResourcePath);
        }
    }
}
