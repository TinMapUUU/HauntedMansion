#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;
using TMPro;
using HauntedMansion.Effects;
using HauntedMansion.UI;

namespace HauntedMansion.Editor
{
    public static class LightingSetupUtility
    {
        private const string LibraryPrefabPath = "Assets/_Game/Prefabs/Rooms/Room_Library.prefab";
        private const string CryptPrefabPath = "Assets/_Game/Prefabs/Rooms/Room_Crypt.prefab";
        private const string HudCanvasPrefabPath = "Assets/_Game/Prefabs/UI/HUD_Canvas.prefab";
        private const string GameScenePath = "Assets/_Game/Scenes/Game.unity";

        private const string SkullUnlitSpritePath = "Assets/_Game/Art/UI/Icon_SoulSkull_Unlit.png";
        private const string SkullLitSpritePath = "Assets/_Game/Art/UI/Icon_SoulSkull_Lit.png";
        private const string PixelGothicFontPath = "Assets/_Game/Art/Fonts/PixelGothic_SDF.asset";

        [MenuItem("Tools/Haunted Mansion/Setup Week 3 Art & Lighting")]
        public static void SetupWeek3ArtAndLighting()
        {
            Debug.Log("[LightingSetupUtility] Starting Week 3 Lighting, Soul Power HUD, and Gothic Art setup...");

            SetupLibraryMoonlight();
            SetupCryptTorches();
            SetupSoulPowerHud();
            SetupModalGothicFont();
            SetupGameSceneLighting();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LightingSetupUtility] Week 3 Art & Lighting setup successfully completed!");
        }

        public static void SetupLibraryMoonlight()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(LibraryPrefabPath);
            if (root == null)
            {
                Debug.LogError("[LightingSetupUtility] Failed to load Room_Library prefab!");
                return;
            }

            Transform existingLight = root.transform.Find("Light_Moonlight_Window");
            GameObject lightObj = existingLight != null ? existingLight.gameObject : new GameObject("Light_Moonlight_Window");
            lightObj.transform.SetParent(root.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 3.5f, 0f);

            Light2D light = lightObj.GetComponent<Light2D>();
            if (light == null) light = lightObj.AddComponent<Light2D>();

            light.lightType = Light2D.LightType.Point;
            light.color = new Color(0.65f, 0.82f, 1.0f, 1.0f); // Pale moonlight
            light.intensity = 0.85f;
            light.pointLightInnerRadius = 1.5f;
            light.pointLightOuterRadius = 5.5f;
            light.falloffIntensity = 0.5f;

            PrefabUtility.SaveAsPrefabAsset(root, LibraryPrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("[LightingSetupUtility] Saved Library moonlight light.");
        }

        public static void SetupCryptTorches()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(CryptPrefabPath);
            if (root == null)
            {
                Debug.LogError("[LightingSetupUtility] Failed to load Room_Crypt prefab!");
                return;
            }

            Color torchColor = new Color(1.0f, 0.55f, 0.15f, 1.0f); // Warm flame orange

            ConfigureTorch(root.transform, "Torch_Left", new Vector3(-3.5f, 2.0f, 0f), torchColor);
            ConfigureTorch(root.transform, "Torch_Right", new Vector3(3.5f, 2.0f, 0f), torchColor);

            PrefabUtility.SaveAsPrefabAsset(root, CryptPrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("[LightingSetupUtility] Saved Crypt torches.");
        }

        private static void ConfigureTorch(Transform parent, string name, Vector3 localPos, Color color)
        {
            Transform existing = parent.Find($"Light_Crypt_{name}");
            GameObject obj = existing != null ? existing.gameObject : new GameObject($"Light_Crypt_{name}");
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;

            Light2D light = obj.GetComponent<Light2D>();
            if (light == null) light = obj.AddComponent<Light2D>();

            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = 1.0f;
            light.pointLightInnerRadius = 0.8f;
            light.pointLightOuterRadius = 4.0f;
            light.falloffIntensity = 0.6f;

            TorchFlicker2D flicker = obj.GetComponent<TorchFlicker2D>();
            if (flicker == null) flicker = obj.AddComponent<TorchFlicker2D>();
            flicker.Configure(1.0f, 0.25f, 8.5f, color);
        }

        public static void SetupSoulPowerHud()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(HudCanvasPrefabPath);
            if (root == null)
            {
                Debug.LogError("[LightingSetupUtility] Failed to load HUD_Canvas prefab!");
                return;
            }

            HUDCanvasView hudView = root.GetComponent<HUDCanvasView>();
            Transform hudPanel = root.transform.Find("HUDPanel");
            if (hudPanel == null) hudPanel = root.transform;

            Sprite unlitSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SkullUnlitSpritePath);
            Sprite litSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SkullLitSpritePath);
            TMP_FontAsset gothicFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PixelGothicFontPath);

            Transform existingPanel = hudPanel.Find("GhostSoulPowerPanel");
            GameObject soulPanelObj = existingPanel != null ? existingPanel.gameObject : new GameObject("GhostSoulPowerPanel");
            soulPanelObj.transform.SetParent(hudPanel, false);

            RectTransform panelRect = soulPanelObj.GetComponent<RectTransform>();
            if (panelRect == null) panelRect = soulPanelObj.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(1f, 1f);
            panelRect.anchorMax = new Vector2(1f, 1f);
            panelRect.pivot = new Vector2(1f, 1f);
            panelRect.anchoredPosition = new Vector2(-20f, -20f);
            panelRect.sizeDelta = new Vector2(220f, 65f);

            // Title label
            Transform titleTr = soulPanelObj.transform.Find("SoulPowerLabel");
            GameObject titleObj = titleTr != null ? titleTr.gameObject : new GameObject("SoulPowerLabel");
            titleObj.transform.SetParent(soulPanelObj.transform, false);
            RectTransform titleRect = titleObj.GetComponent<RectTransform>();
            if (titleRect == null) titleRect = titleObj.AddComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, 0f);
            titleRect.sizeDelta = new Vector2(220f, 22f);

            TextMeshProUGUI titleText = titleObj.GetComponent<TextMeshProUGUI>();
            if (titleText == null) titleText = titleObj.AddComponent<TextMeshProUGUI>();
            titleText.text = "GHOST SOUL POWER";
            titleText.fontSize = 14;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = new Color(0.4f, 0.95f, 1.0f, 1.0f);
            if (gothicFont != null) titleText.font = gothicFont;

            // 5 Skull pips
            Image[] skulls = new Image[5];
            float startX = -70f;
            float stepX = 35f;

            for (int i = 0; i < 5; i++)
            {
                string skullName = $"SkullPip_{i + 1}";
                Transform skullTr = soulPanelObj.transform.Find(skullName);
                GameObject skullObj = skullTr != null ? skullTr.gameObject : new GameObject(skullName);
                skullObj.transform.SetParent(soulPanelObj.transform, false);

                RectTransform sRect = skullObj.GetComponent<RectTransform>();
                if (sRect == null) sRect = skullObj.AddComponent<RectTransform>();
                sRect.anchorMin = new Vector2(0.5f, 0f);
                sRect.anchorMax = new Vector2(0.5f, 0f);
                sRect.pivot = new Vector2(0.5f, 0f);
                sRect.anchoredPosition = new Vector2(startX + i * stepX, 6f);
                sRect.sizeDelta = new Vector2(28f, 28f);

                Image img = skullObj.GetComponent<Image>();
                if (img == null) img = skullObj.AddComponent<Image>();
                img.sprite = unlitSprite;
                img.color = new Color(0.35f, 0.40f, 0.50f, 0.45f);
                skulls[i] = img;
            }

            // Wire serialized fields on HUDCanvasView via SerializedObject
            SerializedObject so = new SerializedObject(hudView);
            so.FindProperty("ghostSoulPowerPanel").objectReferenceValue = soulPanelObj;
            so.FindProperty("ghostSoulPowerValueText").objectReferenceValue = titleText;
            so.FindProperty("soulSkullUnlitSprite").objectReferenceValue = unlitSprite;
            so.FindProperty("soulSkullLitSprite").objectReferenceValue = litSprite;

            SerializedProperty pipsProp = so.FindProperty("soulPowerSkullImages");
            pipsProp.ClearArray();
            pipsProp.arraySize = 5;
            for (int i = 0; i < 5; i++)
            {
                pipsProp.GetArrayElementAtIndex(i).objectReferenceValue = skulls[i];
            }
            so.ApplyModifiedProperties();

            // Default panel hidden until Haunt/Ghost appears
            soulPanelObj.SetActive(false);

            // Ensure GothicFontReplacer is attached to HUD_Canvas
            GothicFontReplacer replacer = root.GetComponent<GothicFontReplacer>();
            if (replacer == null) replacer = root.AddComponent<GothicFontReplacer>();
            if (gothicFont != null)
            {
                SerializedObject soReplacer = new SerializedObject(replacer);
                soReplacer.FindProperty("gothicFontAsset").objectReferenceValue = gothicFont;
                soReplacer.ApplyModifiedProperties();
            }

            PrefabUtility.SaveAsPrefabAsset(root, HudCanvasPrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("[LightingSetupUtility] Saved HUD_Canvas with Soul Power skulls and GothicFontReplacer.");
        }

        public static void SetupModalGothicFont()
        {
            const string modalPath = "Assets/_Game/Prefabs/UI/DiceDuel_Modal.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(modalPath);
            if (root == null)
            {
                Debug.LogError("[LightingSetupUtility] Failed to load DiceDuel_Modal prefab!");
                return;
            }

            TMP_FontAsset gothicFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PixelGothicFontPath);
            GothicFontReplacer replacer = root.GetComponent<GothicFontReplacer>();
            if (replacer == null) replacer = root.AddComponent<GothicFontReplacer>();
            if (gothicFont != null)
            {
                SerializedObject soReplacer = new SerializedObject(replacer);
                soReplacer.FindProperty("gothicFontAsset").objectReferenceValue = gothicFont;
                soReplacer.ApplyModifiedProperties();
            }

            PrefabUtility.SaveAsPrefabAsset(root, modalPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("[LightingSetupUtility] Saved DiceDuel_Modal with GothicFontReplacer.");
        }

        public static void SetupGameSceneLighting()
        {
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

            // 1. Global Light 2D
            Light2D globalLight = null;
            Light2D[] allLights = Object.FindObjectsByType<Light2D>(FindObjectsInactive.Exclude);
            foreach (var l in allLights)
            {
                if (l != null && l.lightType == Light2D.LightType.Global)
                {
                    globalLight = l;
                    break;
                }
            }

            if (globalLight == null)
            {
                GameObject gObj = new GameObject("GlobalLight2D_NightAtmosphere");
                globalLight = gObj.AddComponent<Light2D>();
                globalLight.lightType = Light2D.LightType.Global;
            }

            globalLight.color = new Color(0.12f, 0.12f, 0.28f, 1.0f); // Dark blue-violet
            globalLight.intensity = 0.15f; // Weak ambient night light

            // 2. Player Lantern Point Light 2D (5m vision radius)
            GameObject player = GameObject.Find("Player");
            if (player != null)
            {
                Transform lanternChild = player.transform.Find("PlayerLantern_Light2D");
                GameObject lanternObj = lanternChild != null ? lanternChild.gameObject : new GameObject("PlayerLantern_Light2D");
                lanternObj.transform.SetParent(player.transform, false);
                lanternObj.transform.localPosition = Vector3.zero;

                Light2D lanternLight = lanternObj.GetComponent<Light2D>();
                if (lanternLight == null) lanternLight = lanternObj.AddComponent<Light2D>();

                lanternLight.lightType = Light2D.LightType.Point;
                lanternLight.color = new Color(1.0f, 0.85f, 0.52f, 1.0f); // Warm yellow
                lanternLight.intensity = 1.2f;
                lanternLight.pointLightInnerRadius = 1.2f;
                lanternLight.pointLightOuterRadius = 5.0f; // 5m vision radius
                lanternLight.falloffIntensity = 0.55f;
            }

            // 3. MansionLightingManager
            GameObject managersRoot = GameObject.Find("[System_Managers]");
            if (managersRoot == null) managersRoot = new GameObject("[System_Managers]");

            MansionLightingManager lm = Object.FindAnyObjectByType<MansionLightingManager>();
            if (lm == null)
            {
                GameObject lmObj = new GameObject("MansionLightingManager");
                lmObj.transform.SetParent(managersRoot.transform, false);
                lmObj.AddComponent<MansionLightingManager>();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[LightingSetupUtility] Saved Game.unity scene with 2D lighting.");
        }
    }
}
#endif
