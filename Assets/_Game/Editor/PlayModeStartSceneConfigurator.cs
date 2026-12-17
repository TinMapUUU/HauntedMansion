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
    [InitializeOnLoad]
    public static class PlayModeStartSceneConfigurator
    {
        public const string MainMenuScenePath = "Assets/_Game/Scenes/MainMenu.unity";
        public const string PrefAlwaysPlayFromMainMenu = "HauntedMansion.AlwaysPlayFromMainMenu";
        public const string SessionBypassKey = "HauntedMansion.PlayModeStartScene.Bypass";
        private const string ToggleMenuPath = "Tools/Haunted Mansion/Always Play From MainMenu";

        static PlayModeStartSceneConfigurator()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;

            // Apply immediately when AssetDatabase is ready, and once more on delayCall for cold imports.
            ApplyConfiguration();
            EditorApplication.delayCall -= ApplyDelayed;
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
