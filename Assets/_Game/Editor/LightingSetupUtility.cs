#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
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
        private const string GhostScenarioScenePath = "Assets/_Game/Scenes/GhostScenario.unity";
        private const string DefaultVolumeProfilePath = "Assets/Settings/DefaultVolumeProfile.asset";

        private const string SkullUnlitSpritePath = "Assets/_Game/Art/UI/Icon_SoulSkull_Unlit.png";
        private const string SkullLitSpritePath = "Assets/_Game/Art/UI/Icon_SoulSkull_Lit.png";
        private const string PixelGothicFontPath = "Assets/_Game/Art/Fonts/PixelGothic_SDF.asset";

        private static readonly Color ObsidianCameraColor = new Color(0.031f, 0.031f, 0.063f, 1.0f); // #080810
        private static readonly Color GlobalNightColor = new Color(0.18f, 0.20f, 0.38f, 1.0f);
        private const float GlobalNightIntensity = 0.30f;
        private static readonly Color LanternColor = new Color(1.0f, 0.86f, 0.56f, 1.0f);
        private const float LanternIntensity = 1.35f;
        private const float LanternInnerRadius = 2.0f;
        private const float LanternOuterRadius = 8.0f;

        [MenuItem("Tools/Haunted Mansion/Setup Week 3 Art & Lighting")]
        public static void SetupWeek3ArtAndLighting()
        {
            Debug.Log("[LightingSetupUtility] Starting Gothic Balanced Lighting, Post-Processing, Backdrop, Lore Toast & 11-Room Scene setup...");

            SetupPostProcessingProfile();
            SetupLibraryMoonlight();
            SetupCryptTorches();
            SetupSoulPowerHud();
            SetupModalGothicFont();
            LocalizeGameplayPrefabs();
            SetupGameSceneLighting();
            SetupGhostScenarioSceneHygiene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LightingSetupUtility] Art, Lighting, Post-Processing & Scene setup successfully completed!");
        }

        public static void SetupPostProcessingProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(DefaultVolumeProfilePath);
            if (profile == null)
            {
                Debug.LogWarning($"[LightingSetupUtility] VolumeProfile not found at {DefaultVolumeProfilePath}");
                return;
            }

            if (profile.TryGet<Bloom>(out Bloom bloom))
            {
                bloom.active = true;
                bloom.threshold.overrideState = true;
                bloom.threshold.value = 0.88f;
                bloom.intensity.overrideState = true;
                bloom.intensity.value = 0.32f;
                bloom.scatter.overrideState = true;
                bloom.scatter.value = 0.62f;
                EditorUtility.SetDirty(bloom);
            }

            if (profile.TryGet<Vignette>(out Vignette vignette))
            {
                vignette.active = true;
                vignette.color.overrideState = true;
                vignette.color.value = new Color(0.035f, 0.027f, 0.071f, 1.0f); // Deep gothic indigo-black
                vignette.intensity.overrideState = true;
                vignette.intensity.value = 0.24f;
                vignette.smoothness.overrideState = true;
                vignette.smoothness.value = 0.45f;
                EditorUtility.SetDirty(vignette);
            }

            EditorUtility.SetDirty(profile);
            Debug.Log("[LightingSetupUtility] Configured subtle Bloom (0.32) + Vignette (0.24) in DefaultVolumeProfile.asset.");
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
            lightObj.transform.localPosition = new Vector3(-2.25f, 5.2f, 0f);

            Light2D light = lightObj.GetComponent<Light2D>();
            if (light == null) light = lightObj.AddComponent<Light2D>();

            light.lightType = Light2D.LightType.Point;
            light.color = new Color(0.65f, 0.82f, 1.0f, 1.0f);
            light.intensity = 1.15f;
            light.pointLightInnerRadius = 1.8f;
            light.pointLightOuterRadius = 6.5f;
            light.falloffIntensity = 0.5f;
            RoomGraphicsUpgradeUtility.SetAllSortingLayersOnLight2D(light);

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

            Color torchColor = new Color(1.0f, 0.55f, 0.16f, 1.0f);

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
            light.intensity = 1.25f;
            light.pointLightInnerRadius = 1.0f;
            light.pointLightOuterRadius = 5.0f;
            light.falloffIntensity = 0.58f;
            RoomGraphicsUpgradeUtility.SetAllSortingLayersOnLight2D(light);

            TorchFlicker2D flicker = obj.GetComponent<TorchFlicker2D>();
            if (flicker == null) flicker = obj.AddComponent<TorchFlicker2D>();
            flicker.Configure(1.25f, 0.25f, 8.5f, color);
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

            // --- 0. Upgrade HUD_Canvas Typography & Layout (keeping CanvasScaler 1920x1080 & 4:3 non-overlap!) ---
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.referenceResolution = new Vector2(1920f, 1080f);
            }

            if (hudPanel is RectTransform hudPanelRt)
            {
                hudPanelRt.anchoredPosition = new Vector2(20f, -20f);
                hudPanelRt.sizeDelta = new Vector2(484f, 346f);
            }

            Transform roomNameTr = hudPanel.Find("RoomNameText");
            if (roomNameTr != null)
            {
                if (roomNameTr is RectTransform rRt)
                {
                    rRt.anchoredPosition = new Vector2(0f, -12f);
                    rRt.sizeDelta = new Vector2(-32f, 38f);
                }
                TMP_Text rTxt = roomNameTr.GetComponent<TMP_Text>();
                if (rTxt != null)
                {
                    rTxt.fontSize = 32;
                    rTxt.enableAutoSizing = true;
                    rTxt.fontSizeMin = 22;
                    rTxt.fontSizeMax = 32;
                }
            }

            Transform phaseTurnTr = hudPanel.Find("PhaseTurnText");
            if (phaseTurnTr != null)
            {
                if (phaseTurnTr is RectTransform pRt)
                {
                    pRt.anchoredPosition = new Vector2(0f, -52f);
                    pRt.sizeDelta = new Vector2(-32f, 42f);
                }
                TMP_Text pTxt = phaseTurnTr.GetComponent<TMP_Text>();
                if (pTxt != null)
                {
                    pTxt.fontSize = 20;
                    pTxt.enableAutoSizing = true;
                    pTxt.fontSizeMin = 14;
                    pTxt.fontSizeMax = 20;
                }
            }

            ConfigureHudStatRow(hudPanel.Find("MightRow"), -100f, 40f, 26f);
            ConfigureHudStatRow(hudPanel.Find("SanityRow"), -144f, 40f, 26f);
            ConfigureHudStatRow(hudPanel.Find("SpeedRow"), -188f, 40f, 26f);

            Transform invHeaderTr = hudPanel.Find("InventoryHeader");
            if (invHeaderTr != null)
            {
                if (invHeaderTr is RectTransform ihRt)
                {
                    ihRt.anchoredPosition = new Vector2(0f, -236f);
                    ihRt.sizeDelta = new Vector2(-32f, 26f);
                }
                TMP_Text ihTxt = invHeaderTr.GetComponent<TMP_Text>();
                if (ihTxt != null) ihTxt.fontSize = 20;
            }

            ConfigureHudInventorySlot(hudPanel.Find("GunSlot"), 16f, -266f, 148f, 68f, 20f);
            ConfigureHudInventorySlot(hudPanel.Find("ArmorSlot"), 170f, -266f, 148f, 68f, 20f);
            ConfigureHudInventorySlot(hudPanel.Find("ShoesSlot"), 324f, -266f, 148f, 68f, 20f);

            Transform bannerPanelTr = root.transform.Find("BannerPanel");
            if (bannerPanelTr != null)
            {
                if (bannerPanelTr is RectTransform bRt)
                {
                    bRt.anchoredPosition = new Vector2(0f, -24f);
                    bRt.sizeDelta = new Vector2(620f, 98f);
                }
                TMP_Text bTxt = bannerPanelTr.GetComponentInChildren<TMP_Text>(true);
                if (bTxt != null)
                {
                    bTxt.fontSize = 28;
                    bTxt.enableAutoSizing = true;
                    bTxt.fontSizeMin = 20;
                    bTxt.fontSizeMax = 28;
                }
            }

            // --- 1. Ghost Soul Power Panel (cleanly below HUDPanel stats/inventory, larger 22pt label) ---
            Transform existingPanel = hudPanel.Find("GhostSoulPowerPanel");
            GameObject soulPanelObj = existingPanel != null ? existingPanel.gameObject : new GameObject("GhostSoulPowerPanel");
            soulPanelObj.transform.SetParent(hudPanel, false);

            RectTransform panelRect = GetOrAdd<RectTransform>(soulPanelObj);
            panelRect.anchorMin = new Vector2(0f, 1f);
            panelRect.anchorMax = new Vector2(0f, 1f);
            panelRect.pivot = new Vector2(0f, 1f);
            panelRect.anchoredPosition = new Vector2(0f, -356f);
            panelRect.sizeDelta = new Vector2(300f, 76f);

            Transform titleTr = soulPanelObj.transform.Find("SoulPowerLabel");
            GameObject titleObj = titleTr != null ? titleTr.gameObject : new GameObject("SoulPowerLabel");
            titleObj.transform.SetParent(soulPanelObj.transform, false);
            RectTransform titleRect = GetOrAdd<RectTransform>(titleObj);
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -2f);
            titleRect.sizeDelta = new Vector2(0f, 28f);

            TextMeshProUGUI titleText = GetOrAdd<TextMeshProUGUI>(titleObj);
            titleText.text = "LINH HỒN ÁC LINH";
            titleText.fontSize = 22;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.color = new Color(0.4f, 0.95f, 1.0f, 1.0f);
            if (gothicFont != null) titleText.font = gothicFont;

            Image[] skulls = new Image[5];
            float startX = -88f;
            float stepX = 44f;
            for (int i = 0; i < 5; i++)
            {
                string skullName = $"SkullPip_{i + 1}";
                Transform skullTr = soulPanelObj.transform.Find(skullName);
                GameObject skullObj = skullTr != null ? skullTr.gameObject : new GameObject(skullName);
                skullObj.transform.SetParent(soulPanelObj.transform, false);

                RectTransform sRect = GetOrAdd<RectTransform>(skullObj);
                sRect.anchorMin = new Vector2(0.5f, 0f);
                sRect.anchorMax = new Vector2(0.5f, 0f);
                sRect.pivot = new Vector2(0.5f, 0f);
                sRect.anchoredPosition = new Vector2(startX + i * stepX, 6f);
                sRect.sizeDelta = new Vector2(34f, 34f);

                Image img = GetOrAdd<Image>(skullObj);
                img.sprite = unlitSprite;
                img.color = new Color(0.35f, 0.40f, 0.50f, 0.45f);
                skulls[i] = img;
            }

            // --- 2. Subtle Bottom-Center Room Lore Toast Panel (parented to HUD_Canvas root so it sits cleanly at screen bottom-center!) ---
            Transform existingToast = root.transform.Find("LoreToastPanel") ?? hudPanel.Find("LoreToastPanel");
            GameObject toastObj = existingToast != null ? existingToast.gameObject : new GameObject("LoreToastPanel");
            toastObj.transform.SetParent(root.transform, false);

            RectTransform toastRect = GetOrAdd<RectTransform>(toastObj);
            toastRect.anchorMin = new Vector2(0.5f, 0f);
            toastRect.anchorMax = new Vector2(0.5f, 0f);
            toastRect.pivot = new Vector2(0.5f, 0f);
            toastRect.anchoredPosition = new Vector2(0f, 28f);
            toastRect.sizeDelta = new Vector2(760f, 108f);

            Image toastBg = GetOrAdd<Image>(toastObj);
            toastBg.color = new Color(0.05f, 0.04f, 0.10f, 0.88f);
            toastBg.raycastTarget = false;

            CanvasGroup toastGroup = GetOrAdd<CanvasGroup>(toastObj);
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
            toastGroup.interactable = false;

            Transform toastTitleTr = toastObj.transform.Find("LoreToastTitle");
            GameObject toastTitleObj = toastTitleTr != null ? toastTitleTr.gameObject : new GameObject("LoreToastTitle");
            toastTitleObj.transform.SetParent(toastObj.transform, false);
            RectTransform ttRect = GetOrAdd<RectTransform>(toastTitleObj);
            ttRect.anchorMin = new Vector2(0f, 1f);
            ttRect.anchorMax = new Vector2(1f, 1f);
            ttRect.pivot = new Vector2(0.5f, 1f);
            ttRect.anchoredPosition = new Vector2(0f, -8f);
            ttRect.sizeDelta = new Vector2(-28f, 32f);

            TextMeshProUGUI toastTitleText = GetOrAdd<TextMeshProUGUI>(toastTitleObj);
            toastTitleText.text = "";
            toastTitleText.fontSize = 24;
            toastTitleText.alignment = TextAlignmentOptions.Center;
            toastTitleText.color = new Color(0.95f, 0.80f, 0.45f, 1.0f);
            toastTitleText.raycastTarget = false;
            if (gothicFont != null) toastTitleText.font = gothicFont;

            Transform toastBodyTr = toastObj.transform.Find("LoreToastBody");
            GameObject toastBodyObj = toastBodyTr != null ? toastBodyTr.gameObject : new GameObject("LoreToastBody");
            toastBodyObj.transform.SetParent(toastObj.transform, false);
            RectTransform tbRect = GetOrAdd<RectTransform>(toastBodyObj);
            tbRect.anchorMin = new Vector2(0f, 0f);
            tbRect.anchorMax = new Vector2(1f, 1f);
            tbRect.pivot = new Vector2(0.5f, 0.5f);
            tbRect.offsetMin = new Vector2(18f, 10f);
            tbRect.offsetMax = new Vector2(-18f, -40f);

            TextMeshProUGUI toastBodyText = GetOrAdd<TextMeshProUGUI>(toastBodyObj);
            toastBodyText.text = "";
            toastBodyText.fontSize = 20;
            toastBodyText.alignment = TextAlignmentOptions.Center;
            toastBodyText.textWrappingMode = TextWrappingModes.Normal;
            toastBodyText.color = new Color(0.88f, 0.90f, 0.96f, 0.95f);
            toastBodyText.raycastTarget = false;
            if (gothicFont != null) toastBodyText.font = gothicFont;

            toastObj.SetActive(false);

            // Wire serialized fields on HUDCanvasView via SerializedObject
            SerializedObject so = new SerializedObject(hudView);
            so.FindProperty("ghostSoulPowerPanel").objectReferenceValue = soulPanelObj;
            so.FindProperty("ghostSoulPowerValueText").objectReferenceValue = titleText;
            so.FindProperty("soulSkullUnlitSprite").objectReferenceValue = unlitSprite;
            so.FindProperty("soulSkullLitSprite").objectReferenceValue = litSprite;
            so.FindProperty("loreToastPanel").objectReferenceValue = toastObj;
            so.FindProperty("loreToastCanvasGroup").objectReferenceValue = toastGroup;
            so.FindProperty("loreToastTitleText").objectReferenceValue = toastTitleText;
            so.FindProperty("loreToastBodyText").objectReferenceValue = toastBodyText;

            SerializedProperty pipsProp = so.FindProperty("soulPowerSkullImages");
            pipsProp.ClearArray();
            pipsProp.arraySize = 5;
            for (int i = 0; i < 5; i++)
            {
                pipsProp.GetArrayElementAtIndex(i).objectReferenceValue = skulls[i];
            }
            so.ApplyModifiedProperties();

            soulPanelObj.SetActive(false);

            GothicFontReplacer replacer = GetOrAdd<GothicFontReplacer>(root);
            if (gothicFont != null)
            {
                SerializedObject soReplacer = new SerializedObject(replacer);
                soReplacer.FindProperty("gothicFontAsset").objectReferenceValue = gothicFont;
                soReplacer.ApplyModifiedProperties();

                // Ensure every TMP_Text inside HUD_Canvas uses PixelGothic_SDF (VT323) and Vietnamese defaults
                foreach (TMP_Text txt in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    txt.font = gothicFont;
                    LocalizeStaticHudText(txt);
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, HudCanvasPrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("[LightingSetupUtility] Saved HUD_Canvas with Soul Power skulls, Lore Toast panel, Vietnamese labels, and VT323 PixelGothic_SDF.");
        }

        private static void ConfigureHudStatRow(Transform row, float yPos, float height, float fontSize)
        {
            if (row == null) return;
            if (row is RectTransform rt)
            {
                rt.anchoredPosition = new Vector2(0f, yPos);
                rt.sizeDelta = new Vector2(-32f, height);
            }
            Transform iconTr = row.Find("Icon");
            if (iconTr is RectTransform iconRt)
            {
                iconRt.sizeDelta = new Vector2(34f, 34f);
            }
            TMP_Text valTxt = row.GetComponentInChildren<TMP_Text>(true);
            if (valTxt != null)
            {
                valTxt.fontSize = fontSize;
                valTxt.enableAutoSizing = true;
                valTxt.fontSizeMin = 18;
                valTxt.fontSizeMax = fontSize;
            }
        }

        private static void ConfigureHudInventorySlot(Transform slot, float xPos, float yPos, float width, float height, float fontSize)
        {
            if (slot == null) return;
            if (slot is RectTransform rt)
            {
                rt.anchoredPosition = new Vector2(xPos, yPos);
                rt.sizeDelta = new Vector2(width, height);
            }
            TMP_Text lbl = slot.GetComponentInChildren<TMP_Text>(true);
            if (lbl != null)
            {
                lbl.fontSize = fontSize;
                lbl.enableAutoSizing = true;
                lbl.fontSizeMin = 14;
                lbl.fontSizeMax = fontSize;
                lbl.textWrappingMode = TextWrappingModes.Normal;
            }
        }

        private static void LocalizeStaticHudText(TMP_Text txt)
        {
            if (txt == null || string.IsNullOrEmpty(txt.text))
                return;

            string raw = txt.text.Trim();
            string upper = raw.ToUpperInvariant();
            if (upper == "GAME OVER" || upper == "GAME OVER!" || upper == "YOU PERISHED")
                txt.text = "BẠN ĐÃ GỤC NGÃ";
            else if (upper.Contains("RESPAWN"))
                txt.text = "HỒI SINH TẠI ĐIỂM LƯU";
            else if (upper == "RESTART" || upper == "RESTART GAME" || upper == "RESTART RUN")
                txt.text = "CHƠI LẠI TỪ ĐẦU";
            else if (upper == "VICTORY" || upper == "VICTORY!")
                txt.text = "CHIẾN THẮNG!";
            else if (upper == "PLAY AGAIN")
                txt.text = "CHƠI LẠI";
            else if (upper == "EMPTY")
                txt.text = "TRỐNG";
            else if (upper == "INVENTORY")
                txt.text = "TÚI ĐỒ";
            else if (upper.Contains("SURVIVED THE HAUNTED MANSION"))
                txt.text = "Bạn đã sống sót thoát khỏi Dinh Thự Ma Ám!";
            else if (upper.Contains("DARKNESS CLAIMED YOU"))
                txt.text = "Bóng tối đã nuốt chửng bạn trong dinh thự.";
            else if (upper.StartsWith("EXPLORATION") && upper.Contains("WASD"))
                txt.text = "Khám Phá  |  WASD: Đi | E: Tương tác | R: Xoay | Tab: Sổ | M: Map";
            else if (upper.StartsWith("ROOM:"))
                txt.text = "PHÒNG: Sảnh Chính";
            else if (upper.StartsWith("MIGHT"))
                txt.text = "SỨC MẠNH  3";
            else if (upper.StartsWith("SANITY"))
                txt.text = "TINH THẦN  3";
            else if (upper.StartsWith("SPEED"))
                txt.text = "TỐC ĐỘ  3  (3/3)";
            else if (upper.Contains("SOUL POWER"))
                txt.text = "LINH HỒN  0/5";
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
            GothicFontReplacer replacer = GetOrAdd<GothicFontReplacer>(root);
            if (gothicFont != null)
            {
                SerializedObject soReplacer = new SerializedObject(replacer);
                soReplacer.FindProperty("gothicFontAsset").objectReferenceValue = gothicFont;
                soReplacer.ApplyModifiedProperties();

                foreach (TMP_Text txt in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    txt.font = gothicFont;
                    string u = (txt.text ?? "").Trim().ToUpperInvariant();
                    if (u.Contains("DUEL")) txt.text = "GIAO TRANH XÚC XẮC";
                    else if (u.StartsWith("PLAYER")) txt.text = "BẠN: 0";
                    else if (u.StartsWith("MONSTER")) txt.text = "QUÁI: 0";
                    else if (u.Contains("DELTA:") || u.Contains("DAMAGE:")) txt.text = "Chênh lệch: 0 | Sát thương: 0";
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, modalPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("[LightingSetupUtility] Saved DiceDuel_Modal with GothicFontReplacer and Vietnamese defaults.");
        }

        public static void LocalizeGameplayPrefabs()
        {
            const string vnChandelierMsg = "Chiếc đèn chùm sắt khổng lồ rơi ầm xuống, nghiền nát Kẻ Sát Nhân!";
            const string vnChestPrompt = "Nhấn [E] để Mở Rương";

            string[] trapPrefabs =
            {
                "Assets/_Game/Prefabs/Trap_Chandelier.prefab",
                "Assets/_Game/Prefabs/Rooms/Room_WineCellar.prefab"
            };
            foreach (string path in trapPrefabs)
            {
                if (!System.IO.File.Exists(path)) continue;
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;
                bool changed = false;
                foreach (var trap in root.GetComponentsInChildren<HauntedMansion.Scenario.WineCellarTrap>(true))
                {
                    SerializedObject soTrap = new SerializedObject(trap);
                    SerializedProperty msgProp = soTrap.FindProperty("trapSuccessMessage");
                    if (msgProp != null && msgProp.stringValue != vnChandelierMsg)
                    {
                        msgProp.stringValue = vnChandelierMsg;
                        soTrap.ApplyModifiedPropertiesWithoutUndo();
                        changed = true;
                    }
                }
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }

            string[] itemPrefabs =
            {
                "Assets/_Game/Prefabs/Items/Armor.prefab",
                "Assets/_Game/Prefabs/Items/LeatherShoes.prefab",
                "Assets/_Game/Prefabs/Items/Pistol.prefab"
            };
            foreach (string path in itemPrefabs)
            {
                if (!System.IO.File.Exists(path)) continue;
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;
                bool changed = false;
                foreach (var pickup in root.GetComponentsInChildren<HauntedMansion.Items.ItemPickup>(true))
                {
                    SerializedObject soPickup = new SerializedObject(pickup);
                    SerializedProperty promptProp = soPickup.FindProperty("promptText");
                    if (promptProp != null && promptProp.stringValue != vnChestPrompt)
                    {
                        promptProp.stringValue = vnChestPrompt;
                        soPickup.ApplyModifiedPropertiesWithoutUndo();
                        changed = true;
                    }
                }
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }

            Debug.Log("[LightingSetupUtility] Localized Trap_Chandelier, Room_WineCellar, and ItemPickup prefabs to Vietnamese.");
        }

        public static void SetupGameSceneLighting()
        {
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

            // 1. Global Light 2D (Gothic Balanced: 0.30 intensity, dark blue-violet, all sorting layers)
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

            globalLight.color = GlobalNightColor;
            globalLight.intensity = GlobalNightIntensity;
            RoomGraphicsUpgradeUtility.SetAllSortingLayersOnLight2D(globalLight);

            // 2. Player Lantern Point Light 2D (8.0m vision radius)
            GameObject player = GameObject.Find("Player");
            if (player != null)
            {
                Transform lanternChild = player.transform.Find("PlayerLantern_Light2D");
                GameObject lanternObj = lanternChild != null ? lanternChild.gameObject : new GameObject("PlayerLantern_Light2D");
                lanternObj.transform.SetParent(player.transform, false);
                lanternObj.transform.localPosition = Vector3.zero;

                Light2D lanternLight = GetOrAdd<Light2D>(lanternObj);
                lanternLight.lightType = Light2D.LightType.Point;
                lanternLight.color = LanternColor;
                lanternLight.intensity = LanternIntensity;
                lanternLight.pointLightInnerRadius = LanternInnerRadius;
                lanternLight.pointLightOuterRadius = LanternOuterRadius;
                lanternLight.falloffIntensity = 0.55f;
                RoomGraphicsUpgradeUtility.SetAllSortingLayersOnLight2D(lanternLight);
            }

            // 3. MansionLightingManager synced to Gothic Balanced defaults
            GameObject managersRoot = GameObject.Find("[System_Managers]");
            if (managersRoot == null) managersRoot = new GameObject("[System_Managers]");

            MansionLightingManager lm = Object.FindAnyObjectByType<MansionLightingManager>();
            if (lm == null)
            {
                GameObject lmObj = new GameObject("MansionLightingManager");
                lmObj.transform.SetParent(managersRoot.transform, false);
                lm = lmObj.AddComponent<MansionLightingManager>();
            }
            {
                SerializedObject soLm = new SerializedObject(lm);
                soLm.FindProperty("globalNightColor").colorValue = GlobalNightColor;
                soLm.FindProperty("globalNightIntensity").floatValue = GlobalNightIntensity;
                soLm.FindProperty("playerLanternColor").colorValue = LanternColor;
                soLm.FindProperty("playerLanternIntensity").floatValue = LanternIntensity;
                soLm.FindProperty("playerLanternInnerRadius").floatValue = LanternInnerRadius;
                soLm.FindProperty("playerLanternOuterRadius").floatValue = LanternOuterRadius;
                soLm.ApplyModifiedPropertiesWithoutUndo();
            }

            // 4. Main Camera: Midnight Obsidian background + URP 2D Post-Processing enabled
            ConfigureCameraAndGothicBackdrop();

            // 5. RoomPlacementManager: 10 distinct room cards + maxTotalRooms = 11
            ConfigureGameScene10CardDeck();

            // 6. UIManager: Wire all 11 RoomDataSO assets for First-Visit Room Lore Toast
            ConfigureUIManagerRoomLoreCatalog();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[LightingSetupUtility] Saved Game.unity with Gothic Balanced Lighting, Post-Processing, Backdrop, 10-card Deck (11 rooms), and Room Lore Catalog.");
        }

        public static void SetupGhostScenarioSceneHygiene()
        {
            if (!System.IO.File.Exists(GhostScenarioScenePath))
                return;

            var scene = EditorSceneManager.OpenScene(GhostScenarioScenePath, OpenSceneMode.Single);
            ConfigureCameraAndGothicBackdrop();
            ConfigureGameScene10CardDeck(); // Core Fix: Sync GhostScenario.unity to 11 rooms (10-card deck) matching Game.unity!
            ConfigureUIManagerRoomLoreCatalog();

            Light2D[] lights = Object.FindObjectsByType<Light2D>(FindObjectsInactive.Include);
            foreach (Light2D l in lights)
            {
                if (l == null) continue;
                RoomGraphicsUpgradeUtility.SetAllSortingLayersOnLight2D(l);
                if (l.lightType == Light2D.LightType.Global)
                {
                    l.color = GlobalNightColor;
                    l.intensity = GlobalNightIntensity;
                }
                else if (l.gameObject.name.Contains("PlayerLantern"))
                {
                    l.pointLightOuterRadius = LanternOuterRadius;
                    l.pointLightInnerRadius = LanternInnerRadius;
                    l.intensity = LanternIntensity;
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[LightingSetupUtility] Saved GhostScenario.unity with matching Obsidian backdrop & URP Post-Processing.");

            // Reopen Game.unity as default active scene
            EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        }

        private static void ConfigureCameraAndGothicBackdrop()
        {
            Camera cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
            if (cam != null)
            {
                cam.backgroundColor = ObsidianCameraColor;
                UniversalAdditionalCameraData camData = GetOrAdd<UniversalAdditionalCameraData>(cam);
                camData.renderPostProcessing = true;
                EditorUtility.SetDirty(cam);
                EditorUtility.SetDirty(camData);
            }

            GothicBackdropController backdrop = Object.FindAnyObjectByType<GothicBackdropController>();
            if (backdrop == null)
            {
                GameObject bgObj = new GameObject("GothicBackdrop");
                bgObj.AddComponent<GothicBackdropController>();
            }
        }

        private static void ConfigureGameScene10CardDeck()
        {
            RoomPlacementManager rpm = Object.FindAnyObjectByType<RoomPlacementManager>();
            if (rpm == null) return;

            var entries = new (string assetName, string fallbackName, string prefabPath, RoomType type, ScenarioType affinity, bool isGun, bool isWine, bool isLib)[]
            {
                ("RoomData_Armory", "Armory", "Assets/_Game/Prefabs/Rooms/Room_Armory.prefab", RoomType.Item, ScenarioType.None, true, false, false),
                ("RoomData_Attic", "Attic", "Assets/_Game/Prefabs/Rooms/Room_Attic.prefab", RoomType.Item, ScenarioType.None, false, false, false),
                ("RoomData_Laboratory", "Laboratory", "Assets/_Game/Prefabs/Rooms/Room_Laboratory.prefab", RoomType.Item, ScenarioType.None, false, false, false),
                ("RoomData_Library", "Library", "Assets/_Game/Prefabs/Rooms/Room_Library.prefab", RoomType.Normal, ScenarioType.None, false, false, true),
                ("RoomData_Study", "Study", "Assets/_Game/Prefabs/Rooms/Room_Study.prefab", RoomType.Normal, ScenarioType.None, false, false, false),
                ("RoomData_Kitchen", "Kitchen", "Assets/_Game/Prefabs/Rooms/Room_Kitchen.prefab", RoomType.Normal, ScenarioType.None, false, false, false),
                ("RoomData_Conservatory", "Conservatory", "Assets/_Game/Prefabs/Rooms/Room_Conservatory.prefab", RoomType.Normal, ScenarioType.None, false, false, false),
                ("RoomData_WineCellar", "Wine Cellar", "Assets/_Game/Prefabs/Rooms/Room_WineCellar.prefab", RoomType.Event, ScenarioType.Maniac, false, true, false),
                ("RoomData_Crypt", "Crypt", "Assets/_Game/Prefabs/Rooms/Room_Crypt.prefab", RoomType.Event, ScenarioType.Ghost, false, false, false),
                ("RoomData_MirrorRoom", "Mirror Room", "Assets/_Game/Prefabs/Rooms/Room_MirrorRoom.prefab", RoomType.Event, ScenarioType.None, false, false, false)
            };

            SerializedObject so = new SerializedObject(rpm);
            so.FindProperty("maxTotalRooms").intValue = 11;
            SerializedProperty deckProp = so.FindProperty("roomDeck");
            deckProp.arraySize = entries.Length;

            for (int i = 0; i < entries.Length; i++)
            {
                var e = entries[i];
                RoomDataSO dataSO = AssetDatabase.LoadAssetAtPath<RoomDataSO>($"Assets/_Game/Data/Rooms/{e.assetName}.asset");
                RoomPiece piece = AssetDatabase.LoadAssetAtPath<RoomPiece>(e.prefabPath);

                SerializedProperty elem = deckProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("roomName").stringValue = dataSO != null ? dataSO.roomName : e.fallbackName;
                elem.FindPropertyRelative("prefab").objectReferenceValue = piece;
                elem.FindPropertyRelative("roomType").enumValueIndex = (int)e.type;
                elem.FindPropertyRelative("scenarioAffinity").enumValueIndex = (int)e.affinity;
                elem.FindPropertyRelative("isGunRoom").boolValue = e.isGun;
                elem.FindPropertyRelative("isWineCellar").boolValue = e.isWine;
                elem.FindPropertyRelative("isLibrary").boolValue = e.isLib;
                elem.FindPropertyRelative("description").stringValue = dataSO != null ? dataSO.description : "";
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rpm);
        }

        private static void ConfigureUIManagerRoomLoreCatalog()
        {
            UIManager uiMgr = Object.FindAnyObjectByType<UIManager>();
            if (uiMgr == null) return;

            string[] roomDataNames = new[]
            {
                "RoomData_Foyer", "RoomData_Study", "RoomData_Library", "RoomData_Kitchen",
                "RoomData_Conservatory", "RoomData_Attic", "RoomData_Armory",
                "RoomData_WineCellar", "RoomData_Laboratory", "RoomData_Crypt", "RoomData_MirrorRoom"
            };

            List<RoomDataSO> catalog = new List<RoomDataSO>();
            foreach (string name in roomDataNames)
            {
                RoomDataSO soData = AssetDatabase.LoadAssetAtPath<RoomDataSO>($"Assets/_Game/Data/Rooms/{name}.asset");
                if (soData != null) catalog.Add(soData);
            }

            SerializedObject soUi = new SerializedObject(uiMgr);
            SerializedProperty catProp = soUi.FindProperty("roomLoreCatalog");
            if (catProp != null)
            {
                catProp.arraySize = catalog.Count;
                for (int i = 0; i < catalog.Count; i++)
                {
                    catProp.GetArrayElementAtIndex(i).objectReferenceValue = catalog[i];
                }
                soUi.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(uiMgr);
            }
        }

        private static T GetOrAdd<T>(GameObject obj) where T : Component
        {
            T comp = obj.GetComponent<T>();
            if (comp == null) comp = obj.AddComponent<T>();
            return comp;
        }

        private static T GetOrAdd<T>(Component host) where T : Component
        {
            return GetOrAdd<T>(host.gameObject);
        }    }
}
#endif
