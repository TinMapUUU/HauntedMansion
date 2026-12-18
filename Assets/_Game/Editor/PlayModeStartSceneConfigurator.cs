using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HauntedMansion.Editor
{
    /// <summary>
    /// Ensures pressing Play in the Unity Editor always boots Assets/_Game/Scenes/MainMenu.unity first
    /// (before entering the Entrance Hall in Game.unity), while keeping the currently open Edit Mode scene intact.
    /// Yields automatically when automated Play Mode regression runners explicitly open Game.unity.
    /// </summary>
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
            EditorApplication.delayCall += ApplyDelayed;
        }

        public static bool IsAlwaysPlayFromMainMenuEnabled
        {
            get => EditorPrefs.GetBool(PrefAlwaysPlayFromMainMenu, true);
            set
            {
                EditorPrefs.SetBool(PrefAlwaysPlayFromMainMenu, value);
                ApplyConfiguration();
            }
        }

        public static bool HasTemporaryBypass =>
            SessionState.GetBool(SessionBypassKey, false) ||
            SessionState.GetBool("HauntedMansion.RestartRegression.Pending", false) ||
            SessionState.GetBool("HauntedMansion.TurnRegression.Pending", false);

        public static void BeginTemporaryBypass()
        {
            SessionState.SetBool(SessionBypassKey, true);
            EditorSceneManager.playModeStartScene = null;
        }

        public static void EndTemporaryBypass()
        {
            SessionState.EraseBool(SessionBypassKey);
            ApplyConfiguration();
        }

        [MenuItem(ToggleMenuPath, false, 200)]
        private static void ToggleAlwaysPlayFromMainMenu()
        {
            IsAlwaysPlayFromMainMenuEnabled = !IsAlwaysPlayFromMainMenuEnabled;
            Debug.Log($"[PlayModeStartSceneConfigurator] Always Play From MainMenu = {IsAlwaysPlayFromMainMenuEnabled}");
        }

        [MenuItem(ToggleMenuPath, true)]
        private static bool ValidateToggleAlwaysPlayFromMainMenu()
        {
            Menu.SetChecked(ToggleMenuPath, IsAlwaysPlayFromMainMenuEnabled);
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        private static void ApplyDelayed()
        {
            ApplyConfiguration();
            Menu.SetChecked(ToggleMenuPath, IsAlwaysPlayFromMainMenuEnabled);
        }

        public static void ApplyConfiguration()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (HasTemporaryBypass || !IsAlwaysPlayFromMainMenuEnabled)
            {
                EditorSceneManager.playModeStartScene = null;
                return;
            }

            SceneAsset mainMenuScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath);
            if (mainMenuScene != null)
            {
                EditorSceneManager.playModeStartScene = mainMenuScene;
            }
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                EndTemporaryBypass();
            }
        }
    }
}
