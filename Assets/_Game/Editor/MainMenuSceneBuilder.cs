using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using HauntedMansion.Effects;
using HauntedMansion.UI;

namespace HauntedMansion.Editor
{
    /// <summary>
    /// Builds Assets/_Game/Scenes/MainMenu.unity with:
    /// - Main Camera (AudioListener + GothicBackdropController)
    /// - EventSystem with InputSystemUIInputModule (required for activeInputHandler = 1!)
    /// - ScreenSpaceOverlay Canvas (1920x1080, Match 0.5) + MainMenuController with serialized assets
    /// - Standalone-safe Portraits copied into Assets/_Game/Resources/Portraits/
    /// - EditorBuildSettings configured: [0] MainMenu.unity, [1] Game.unity.
    /// </summary>
    public static class MainMenuSceneBuilder
    {
        public const string MainMenuScenePath = "Assets/_Game/Scenes/MainMenu.unity";
        public const string GameScenePath = "Assets/_Game/Scenes/Game.unity";
        private const string ResourcesPortraitsDir = "Assets/_Game/Resources/Portraits";

        [MenuItem("Tools/Haunted Mansion/Build MainMenu Scene & Setup Build Settings")]
        public static void BuildMainMenuScene()
        {
            EnsureStandalonePortraits();

            string prevScenePath = SceneManager.GetActiveScene().path;
            Scene menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera + AudioListener + GothicBackdropController
            GameObject camObj = new GameObject("Main Camera");
            camObj.tag = "MainCamera";
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 8f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.031f, 0.031f, 0.063f, 1f);
            camObj.AddComponent<AudioListener>();
            camObj.AddComponent<GothicBackdropController>();

            // 2. EventSystem with InputSystemUIInputModule (CRITICAL: New Input System ONLY!)
            GameObject evtObj = new GameObject("EventSystem");
            evtObj.AddComponent<EventSystem>();
            evtObj.AddComponent<InputSystemUIInputModule>();

            // 3. MainMenu Canvas + Controller
            GameObject canvasObj = new GameObject("MainMenu_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            MainMenuController controller = canvasObj.AddComponent<MainMenuController>();

            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Game/Art/Fonts/PixelGothic_SDF.asset");
            Sprite doubleDoor = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Packs/Architecture/Prop_Gothic_DoubleDoor.png");
            Sprite archedWindow = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Packs/Architecture/Prop_Gothic_ArchedWindow.png");

            List<Sprite> torches = new List<Sprite>();
            for (int i = 0; i < 6; i++)
            {
                Sprite t = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Game/Art/Packs/Fire/Anim_Torch_Wall_{i}.png");
                if (t != null) torches.Add(t);
            }

            controller.ConfigureAssets(font, doubleDoor, archedWindow, torches.ToArray());
            EditorUtility.SetDirty(controller);

            Directory.CreateDirectory("Assets/_Game/Scenes");
            EditorSceneManager.SaveScene(menuScene, MainMenuScenePath);

            // 4. Configure Build Settings: [0] MainMenu.unity, [1] Game.unity
            List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true)
            };
            EditorBuildSettings.scenes = buildScenes.ToArray();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            PlayModeStartSceneConfigurator.ApplyConfiguration();

            // Reopen Game.unity if that was active before running in GUI editor
            if (!string.IsNullOrEmpty(prevScenePath) && File.Exists(prevScenePath) && prevScenePath != MainMenuScenePath)
            {
                EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
            }

            Debug.Log($"[MainMenuSceneBuilder] Built {MainMenuScenePath} and set Build Settings ([0] MainMenu, [1] Game).");
        }

        private static void EnsureStandalonePortraits()
        {
            Directory.CreateDirectory(ResourcesPortraitsDir);
            CopySpriteToResources("Assets/_Game/Art/Characters/Char_Maniac.png", $"{ResourcesPortraitsDir}/Char_Maniac.png");
            CopySpriteToResources("Assets/_Game/Art/Characters/Char_Ghost.png", $"{ResourcesPortraitsDir}/Char_Ghost.png");
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static void CopySpriteToResources(string srcPath, string dstPath)
        {
            if (!File.Exists(srcPath))
                return;

            File.Copy(srcPath, dstPath, overwrite: true);
            AssetDatabase.ImportAsset(dstPath, ImportAssetOptions.ForceSynchronousImport);

            TextureImporter imp = AssetImporter.GetAtPath(dstPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
        }
    }
}
