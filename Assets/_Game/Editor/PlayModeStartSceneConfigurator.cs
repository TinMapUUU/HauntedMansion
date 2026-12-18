using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HauntedMansion.Editor
{
    // Đảm bảo khi nhấn Play trong Unity Editor sẽ luôn khởi động Assets/_Game/Scenes/MainMenu.unity trước
    // (trước khi vào Sảnh Chính trong Game.unity), đồng thời giữ nguyên scene Edit Mode đang mở.
    // Tự động nhường quyền khi các bộ kiểm thử Play Mode tự động mở trực tiếp Game.unity.
    [InitializeOnLoad] // Thuộc tính ép Unity chạy constructor tĩnh của lớp này ngay khi mở Editor
    public static class PlayModeStartSceneConfigurator // Lớp Editor tự động cấu hình scene khởi đầu là MainMenu khi nhấn Play
    {
        public const string MainMenuScenePath = "Assets/_Game/Scenes/MainMenu.unity"; // Đường dẫn cố định trỏ tới file scene MainMenu dùng làm điểm bắt đầu Play Mode
        public const string PrefAlwaysPlayFromMainMenu = "HauntedMansion.AlwaysPlayFromMainMenu"; // Khóa EditorPrefs lưu tùy chọn có luôn chạy game từ MainMenu hay không
        public const string SessionBypassKey = "HauntedMansion.PlayModeStartScene.Bypass"; // Khóa SessionState tạm thời bỏ qua việc ép mở MainMenu khi cần test scene lẻ
        private const string ToggleMenuPath = "Tools/Haunted Mansion/Always Play From MainMenu"; // Đường dẫn tạo mục bật tắt nhanh tùy chọn này trên thanh menu Tools

        static PlayModeStartSceneConfigurator() // Constructor tĩnh tự động chạy khi Unity Editor tải lại code hoặc khởi động
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged; // Hủy đăng ký sự kiện đổi trạng thái Play Mode trước để tránh gắn trùng lặp
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged; // Đăng ký hàm lắng nghe mỗi khi người dùng bấm Play hoặc Stop trong Editor

            // Áp dụng cấu hình ngay khi AssetDatabase sẵn sàng và lặp lại một lần lúc cold import
            ApplyConfiguration(); // Gọi hàm gán scene MainMenu làm playModeStartScene cho trình biên tập Unity
            EditorApplication.delayCall -= ApplyDelayed; // Gỡ callback delayCall cũ nếu có trước khi hẹn chạy lại sau frame đầu
            EditorApplication.delayCall += ApplyDelayed; // Đăng ký chạy lại cấu hình trễ một nhịp để đảm bảo AssetDatabase đã nạp xong
        }

        // Thuộc tính đọc/ghi tùy chọn có luôn khởi chạy Play Mode từ MainMenu hay không.
        public static bool IsAlwaysPlayFromMainMenuEnabled
        {
            get => EditorPrefs.GetBool(PrefAlwaysPlayFromMainMenu, true); // Đọc giá trị từ EditorPrefs, mặc định bật (true)
            set
            {
                EditorPrefs.SetBool(PrefAlwaysPlayFromMainMenu, value); // Lưu tùy chọn mới vào EditorPrefs để giữ qua các phiên mở Editor
                ApplyConfiguration(); // Áp dụng lại cấu hình scene khởi đầu ngay sau khi đổi tùy chọn
            }
        }

        // Kiểm tra xem có cờ tạm bỏ qua ép mở MainMenu trong SessionState hay không.
        public static bool HasTemporaryBypass =>
            SessionState.GetBool(SessionBypassKey, false) || // Cờ bypass chung của PlayModeStartSceneConfigurator
            SessionState.GetBool("HauntedMansion.RestartRegression.Pending", false) || // Cờ chờ kiểm thử tự động khởi động lại
            SessionState.GetBool("HauntedMansion.TurnRegression.Pending", false); // Cờ chờ kiểm thử tự động vòng lượt

        // Bật chế độ tạm bỏ qua ép mở MainMenu để runner kiểm thử có thể mở trực tiếp scene khác.
        public static void BeginTemporaryBypass()
        {
            SessionState.SetBool(SessionBypassKey, true); // Ghi cờ bypass vào bộ nhớ phiên Editor hiện tại
            EditorSceneManager.playModeStartScene = null; // Gỡ scene khởi đầu cố định để Play mở đúng scene đang active
        }

        // Tắt chế độ tạm bỏ qua và khôi phục lại cấu hình scene khởi đầu mặc định.
        public static void EndTemporaryBypass()
        {
            SessionState.EraseBool(SessionBypassKey); // Xóa cờ bypass khỏi SessionState
            ApplyConfiguration(); // Áp dụng lại playModeStartScene theo tùy chọn người dùng
        }

        // Mục menu bật/tắt tùy chọn luôn chạy game từ MainMenu trong thanh Tools.
        [MenuItem(ToggleMenuPath, false, 200)]
        private static void ToggleAlwaysPlayFromMainMenu()
        {
            IsAlwaysPlayFromMainMenuEnabled = !IsAlwaysPlayFromMainMenuEnabled; // Đảo trạng thái bật/tắt và tự gọi ApplyConfiguration
            Debug.Log($"[PlayModeStartSceneConfigurator] Always Play From MainMenu = {IsAlwaysPlayFromMainMenuEnabled}"); // Ghi log xác nhận trạng thái mới ra Console
        }

        // Hàm kiểm tra hợp lệ và cập nhật dấu tick cho mục menu bật/tắt.
        [MenuItem(ToggleMenuPath, true)]
        private static bool ValidateToggleAlwaysPlayFromMainMenu()
        {
            Menu.SetChecked(ToggleMenuPath, IsAlwaysPlayFromMainMenuEnabled); // Đồng bộ dấu chọn trên menu với giá trị hiện tại trong EditorPrefs
            return !EditorApplication.isPlayingOrWillChangePlaymode; // Chỉ cho phép bấm menu khi không ở hoặc sắp vào Play Mode
        }

        // Áp dụng cấu hình và cập nhật dấu tick menu sau khi Editor ổn định sau cold import.
        private static void ApplyDelayed()
        {
            ApplyConfiguration(); // Gán lại scene khởi đầu phòng trường hợp AssetDatabase chưa sẵn sàng lúc khởi tạo sớm
            Menu.SetChecked(ToggleMenuPath, IsAlwaysPlayFromMainMenuEnabled); // Cập nhật lại trạng thái dấu chọn trên menu Tools
        }

        // Áp dụng scene khởi đầu Play Mode dựa trên tùy chọn người dùng và trạng thái bypass.
        public static void ApplyConfiguration()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) // Bỏ qua nếu Editor đang chạy Play Mode hoặc đang chuyển chế độ
                return; // Tránh sửa playModeStartScene giữa lúc chuyển trạng thái

            if (HasTemporaryBypass || !IsAlwaysPlayFromMainMenuEnabled) // Nếu đang tạm bỏ qua hoặc người dùng tắt tính năng này
            {
                EditorSceneManager.playModeStartScene = null; // Cho phép Unity Play từ scene đang mở hiện tại
                return; // Kết thúc sớm vì không cần nạp MainMenu
            }

            SceneAsset mainMenuScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath); // Tải asset scene MainMenu theo đường dẫn cố định
            if (mainMenuScene != null) // Kiểm tra asset MainMenu tồn tại hợp lệ trước khi gán
            {
                EditorSceneManager.playModeStartScene = mainMenuScene; // Đặt MainMenu làm scene khởi đầu mỗi khi nhấn Play
            }
        }

        // Lắng nghe thay đổi trạng thái Play Mode để tự gỡ cờ bypass khi quay về Edit Mode.
        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode) // Chỉ xử lý khi Editor đã quay hẳn về Edit Mode sau phiên Play
            {
                EndTemporaryBypass(); // Dọn cờ tạm bỏ qua và khôi phục lại scene khởi đầu MainMenu
            }
        }
    }
}
