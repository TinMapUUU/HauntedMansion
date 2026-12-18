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
    // Tiện ích Editor thiết lập ánh sáng 2D, hậu kỳ (Bloom/Vignette), HUD linh hồn, font Gothic tiếng Việt và bộ bài 11 phòng
    public static class LightingSetupUtility
    {
        // Đường dẫn các prefab, scene và profile hậu kỳ được cấu hình tự động
        private const string LibraryPrefabPath = "Assets/_Game/Prefabs/Rooms/Room_Library.prefab";
        private const string CryptPrefabPath = "Assets/_Game/Prefabs/Rooms/Room_Crypt.prefab";
        private const string HudCanvasPrefabPath = "Assets/_Game/Prefabs/UI/HUD_Canvas.prefab";
        private const string GameScenePath = "Assets/_Game/Scenes/Game.unity";
        private const string GhostScenarioScenePath = "Assets/_Game/Scenes/GhostScenario.unity";
        private const string DefaultVolumeProfilePath = "Assets/Settings/DefaultVolumeProfile.asset";

        // Đường dẫn sprite biểu tượng đầu lâu (chưa sáng / đã sáng) và font pixel Gothic
        private const string SkullUnlitSpritePath = "Assets/_Game/Art/UI/Icon_SoulSkull_Unlit.png";
        private const string SkullLitSpritePath = "Assets/_Game/Art/UI/Icon_SoulSkull_Lit.png";
        private const string PixelGothicFontPath = "Assets/_Game/Art/Fonts/PixelGothic_SDF.asset";

        // Thông số màu sắc và cường độ ánh sáng chuẩn theo phong cách Gothic cân bằng
        private static readonly Color ObsidianCameraColor = new Color(0.031f, 0.031f, 0.063f, 1.0f); // Màu nền camera xanh đen obsidian (#080810)
        private static readonly Color GlobalNightColor = new Color(0.18f, 0.20f, 0.38f, 1.0f); // Màu ánh sáng môi trường ban đêm xanh tím trầm
        private const float GlobalNightIntensity = 0.30f; // Cường độ ánh sáng toàn cục vừa đủ tối nhưng vẫn nhìn rõ phòng
        private static readonly Color LanternColor = new Color(1.0f, 0.86f, 0.56f, 1.0f); // Màu vàng ấm của đèn lồng người chơi
        private const float LanternIntensity = 1.35f; // Cường độ ánh sáng đèn lồng
        private const float LanternInnerRadius = 2.0f; // Bán kính vùng sáng đậm bên trong quanh người chơi
        private const float LanternOuterRadius = 8.0f; // Bán kính tầm nhìn tối đa của đèn lồng

        // Mục menu Editor chạy trọn bộ thiết lập nghệ thuật, ánh sáng, hậu kỳ, HUD và dữ liệu 11 phòng
        [MenuItem("Tools/Haunted Mansion/Setup Week 3 Art & Lighting")]
        public static void SetupWeek3ArtAndLighting()
        {
            Debug.Log("[LightingSetupUtility] Starting Gothic Balanced Lighting, Post-Processing, Backdrop, Lore Toast & 11-Room Scene setup...");

            // Chạy tuần tự từng bước cấu hình profile, prefab phòng, giao diện HUD, localization và 2 scene chính
            SetupPostProcessingProfile();
            SetupLibraryMoonlight();
            SetupCryptTorches();
            SetupSoulPowerHud();
            SetupModalGothicFont();
            LocalizeGameplayPrefabs();
            SetupGameSceneLighting();
            SetupGhostScenarioSceneHygiene();

            // Lưu toàn bộ asset vừa sửa và làm mới AssetDatabase để Unity ghi xuống đĩa
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[LightingSetupUtility] Art, Lighting, Post-Processing & Scene setup successfully completed!");
        }

        // Cấu hình hiệu ứng hậu kỳ Bloom và Vignette nhẹ trong DefaultVolumeProfile.asset
        public static void SetupPostProcessingProfile()
        {
            // Nạp VolumeProfile mặc định của dự án; cảnh báo và thoát nếu không tìm thấy
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(DefaultVolumeProfilePath);
            if (profile == null)
            {
                Debug.LogWarning($"[LightingSetupUtility] VolumeProfile not found at {DefaultVolumeProfilePath}");
                return;
            }

            // Bật và tinh chỉnh hiệu ứng Bloom nhẹ để đèn lồng và đuốc tỏa sáng mềm mại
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

            // Bật Vignette màu xanh đen chàm sâu để tạo viền u ám kiểu Gothic quanh màn hình
            if (profile.TryGet<Vignette>(out Vignette vignette))
            {
                vignette.active = true;
                vignette.color.overrideState = true;
                vignette.color.value = new Color(0.035f, 0.027f, 0.071f, 1.0f); // Màu xanh chàm đen Gothic sâu thẳm
                vignette.intensity.overrideState = true;
                vignette.intensity.value = 0.24f;
                vignette.smoothness.overrideState = true;
                vignette.smoothness.value = 0.45f;
                EditorUtility.SetDirty(vignette);
            }

            // Đánh dấu asset đã thay đổi để Unity lưu lại
            EditorUtility.SetDirty(profile);
            Debug.Log("[LightingSetupUtility] Configured subtle Bloom (0.32) + Vignette (0.24) in DefaultVolumeProfile.asset.");
        }

        // Thêm hoặc cập nhật nguồn sáng ánh trăng xanh chiếu qua cửa sổ trong prefab Room_Library
        public static void SetupLibraryMoonlight()
        {
            // Mở nội dung prefab Thư Viện để chỉnh sửa an toàn
            GameObject root = PrefabUtility.LoadPrefabContents(LibraryPrefabPath);
            if (root == null)
            {
                Debug.LogError("[LightingSetupUtility] Failed to load Room_Library prefab!");
                return;
            }

            // Tìm đèn ánh trăng có sẵn hoặc tạo mới rồi đặt đúng vị trí cửa sổ trên tường trái
            Transform existingLight = root.transform.Find("Light_Moonlight_Window");
            GameObject lightObj = existingLight != null ? existingLight.gameObject : new GameObject("Light_Moonlight_Window");
            lightObj.transform.SetParent(root.transform, false);
            lightObj.transform.localPosition = new Vector3(-2.25f, 5.2f, 0f);

            // Lấy hoặc gắn Light2D dạng Point với sắc xanh ánh trăng và bật chiếu cho mọi sorting layer
            Light2D light = lightObj.GetComponent<Light2D>();
            if (light == null) light = lightObj.AddComponent<Light2D>();

            light.lightType = Light2D.LightType.Point;
            light.color = new Color(0.65f, 0.82f, 1.0f, 1.0f);
            light.intensity = 1.15f;
            light.pointLightInnerRadius = 1.8f;
            light.pointLightOuterRadius = 6.5f;
            light.falloffIntensity = 0.5f;
            RoomGraphicsUpgradeUtility.SetAllSortingLayersOnLight2D(light);

            // Lưu thay đổi ngược về prefab rồi giải phóng bản tạm trong bộ nhớ
            PrefabUtility.SaveAsPrefabAsset(root, LibraryPrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("[LightingSetupUtility] Saved Library moonlight light.");
        }

        // Thiết lập cặp ngọn đuốc lập lòe hai bên trong prefab Room_Crypt
        public static void SetupCryptTorches()
        {
            // Nạp nội dung prefab Hầm Mộ để thêm/cập nhật hai nguồn sáng đuốc
            GameObject root = PrefabUtility.LoadPrefabContents(CryptPrefabPath);
            if (root == null)
            {
                Debug.LogError("[LightingSetupUtility] Failed to load Room_Crypt prefab!");
                return;
            }

            // Dùng chung tông cam lửa ấm cho cả hai cây đuốc trái và phải
            Color torchColor = new Color(1.0f, 0.55f, 0.16f, 1.0f);

            ConfigureTorch(root.transform, "Torch_Left", new Vector3(-3.5f, 2.0f, 0f), torchColor);
            ConfigureTorch(root.transform, "Torch_Right", new Vector3(3.5f, 2.0f, 0f), torchColor);

            // Lưu prefab và dọn bản load tạm
            PrefabUtility.SaveAsPrefabAsset(root, CryptPrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("[LightingSetupUtility] Saved Crypt torches.");
        }

        // Tạo hoặc cập nhật một ngọn đuốc gồm Light2D dạng Point và hiệu ứng nhấp nháy TorchFlicker2D
        private static void ConfigureTorch(Transform parent, string name, Vector3 localPos, Color color)
        {
            // Tái sử dụng GameObject đèn đuốc cũ nếu đã có, nếu chưa thì tạo mới dưới parent
            Transform existing = parent.Find($"Light_Crypt_{name}");
            GameObject obj = existing != null ? existing.gameObject : new GameObject($"Light_Crypt_{name}");
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;

            // Gắn và cấu hình thông số bán kính/cường độ cho đèn điểm 2D trên tất cả các lớp vẽ
            Light2D light = obj.GetComponent<Light2D>();
            if (light == null) light = obj.AddComponent<Light2D>();

            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = 1.25f;
            light.pointLightInnerRadius = 1.0f;
            light.pointLightOuterRadius = 5.0f;
            light.falloffIntensity = 0.58f;
            RoomGraphicsUpgradeUtility.SetAllSortingLayersOnLight2D(light);

            // Gắn thêm component nhấp nháy lửa để ánh đuốc rung nhẹ tự nhiên
            TorchFlicker2D flicker = obj.GetComponent<TorchFlicker2D>();
            if (flicker == null) flicker = obj.AddComponent<TorchFlicker2D>();
            flicker.Configure(1.25f, 0.25f, 8.5f, color);
        }

        // Nâng cấp prefab HUD_Canvas: chỉnh bố cục 1920x1080, thêm thanh Linh Hồn Ác Linh, khung Lore Toast và Việt hóa chữ tĩnh
        public static void SetupSoulPowerHud()
        {
            // Nạp nội dung prefab HUD_Canvas để chỉnh sửa trực tiếp
            GameObject root = PrefabUtility.LoadPrefabContents(HudCanvasPrefabPath);
            if (root == null)
            {
                Debug.LogError("[LightingSetupUtility] Failed to load HUD_Canvas prefab!");
                return;
            }

            // Lấy component điều khiển HUD và vùng HUDPanel chính (rơi về root nếu không thấy)
            HUDCanvasView hudView = root.GetComponent<HUDCanvasView>();
            Transform hudPanel = root.transform.Find("HUDPanel");
            if (hudPanel == null) hudPanel = root.transform;

            // Nạp sprite đầu lâu sáng/tối và font Gothic tiếng Việt
            Sprite unlitSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SkullUnlitSpritePath);
            Sprite litSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SkullLitSpritePath);
            TMP_FontAsset gothicFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PixelGothicFontPath);

            // --- 0. Nâng cấp chữ và bố cục HUD_Canvas (giữ chuẩn 1920x1080 và không chồng lấn ở tỉ lệ 4:3) ---
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.referenceResolution = new Vector2(1920f, 1080f);
            }

            // Đặt lại vị trí và kích thước panel chính ở góc trên bên trái
            if (hudPanel is RectTransform hudPanelRt)
            {
                hudPanelRt.anchoredPosition = new Vector2(20f, -20f);
                hudPanelRt.sizeDelta = new Vector2(484f, 346f);
            }

            // Căn chỉnh cỡ chữ tự động cho tên phòng hiện tại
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

            // Căn chỉnh cỡ chữ tự động cho dòng hiển thị giai đoạn/lượt chơi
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

            // Chuẩn hóa bố cục ba hàng chỉ số Sức Mạnh, Tinh Thần và Tốc Độ
            ConfigureHudStatRow(hudPanel.Find("MightRow"), -100f, 40f, 26f);
            ConfigureHudStatRow(hudPanel.Find("SanityRow"), -144f, 40f, 26f);
            ConfigureHudStatRow(hudPanel.Find("SpeedRow"), -188f, 40f, 26f);

            // Chỉnh vị trí và cỡ chữ tiêu đề túi đồ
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

            // Sắp xếp đều ba ô trang bị Súng, Áo Giáp và Giày
            ConfigureHudInventorySlot(hudPanel.Find("GunSlot"), 16f, -266f, 148f, 68f, 20f);
            ConfigureHudInventorySlot(hudPanel.Find("ArmorSlot"), 170f, -266f, 148f, 68f, 20f);
            ConfigureHudInventorySlot(hudPanel.Find("ShoesSlot"), 324f, -266f, 148f, 68f, 20f);

            // Căn chỉnh thanh thông báo banner ở phía trên giữa màn hình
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

            // --- 1. Panel Linh Hồn Ác Linh (nằm gọn bên dưới chỉ số/túi đồ của HUDPanel, nhãn 22pt rõ ràng) ---
            Transform existingPanel = hudPanel.Find("GhostSoulPowerPanel");
            GameObject soulPanelObj = existingPanel != null ? existingPanel.gameObject : new GameObject("GhostSoulPowerPanel");
            soulPanelObj.transform.SetParent(hudPanel, false);

            // Neo panel ở góc trên trái nhưng dịch xuống -356px để không chạm vào hàng túi đồ
            RectTransform panelRect = GetOrAdd<RectTransform>(soulPanelObj);
            panelRect.anchorMin = new Vector2(0f, 1f);
            panelRect.anchorMax = new Vector2(0f, 1f);
            panelRect.pivot = new Vector2(0f, 1f);
            panelRect.anchoredPosition = new Vector2(0f, -356f);
            panelRect.sizeDelta = new Vector2(300f, 76f);

            // Tạo nhãn tiêu đề "LINH HỒN ÁC LINH" màu xanh ngọc ở phía trên panel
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

            // Tạo 5 biểu tượng đầu lâu dàn hàng ngang biểu diễn mức năng lượng linh hồn (0..5)
            Image[] skulls = new Image[5];
            float startX = -88f;
            float stepX = 44f;
            for (int i = 0; i < 5; i++)
            {
                string skullName = $"SkullPip_{i + 1}";
                Transform skullTr = soulPanelObj.transform.Find(skullName);
                GameObject skullObj = skullTr != null ? skullTr.gameObject : new GameObject(skullName);
                skullObj.transform.SetParent(soulPanelObj.transform, false);

                // Đặt vị trí từng đầu lâu cách nhau đều 44px tính từ mốc startX
                RectTransform sRect = GetOrAdd<RectTransform>(skullObj);
                sRect.anchorMin = new Vector2(0.5f, 0f);
                sRect.anchorMax = new Vector2(0.5f, 0f);
                sRect.pivot = new Vector2(0.5f, 0f);
                sRect.anchoredPosition = new Vector2(startX + i * stepX, 6f);
                sRect.sizeDelta = new Vector2(34f, 34f);

                // Khởi đầu bằng sprite chưa thắp sáng và màu xám mờ
                Image img = GetOrAdd<Image>(skullObj);
                img.sprite = unlitSprite;
                img.color = new Color(0.35f, 0.40f, 0.50f, 0.45f);
                skulls[i] = img;
            }

            // --- 2. Panel thông báo cốt truyện phòng ở đáy giữa màn hình (gắn trực tiếp dưới gốc HUD_Canvas) ---
            Transform existingToast = root.transform.Find("LoreToastPanel") ?? hudPanel.Find("LoreToastPanel");
            GameObject toastObj = existingToast != null ? existingToast.gameObject : new GameObject("LoreToastPanel");
            toastObj.transform.SetParent(root.transform, false);

            // Neo ở cạnh dưới chính giữa màn hình, cách mép đáy 28px
            RectTransform toastRect = GetOrAdd<RectTransform>(toastObj);
            toastRect.anchorMin = new Vector2(0.5f, 0f);
            toastRect.anchorMax = new Vector2(0.5f, 0f);
            toastRect.pivot = new Vector2(0.5f, 0f);
            toastRect.anchoredPosition = new Vector2(0f, 28f);
            toastRect.sizeDelta = new Vector2(760f, 108f);

            // Đặt nền tối bán trong suốt không chặn thao tác chuột
            Image toastBg = GetOrAdd<Image>(toastObj);
            toastBg.color = new Color(0.05f, 0.04f, 0.10f, 0.88f);
            toastBg.raycastTarget = false;

            // Thêm CanvasGroup ở trạng thái ẩn hoàn toàn để điều khiển fade in/out mượt mà
            CanvasGroup toastGroup = GetOrAdd<CanvasGroup>(toastObj);
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
            toastGroup.interactable = false;

            // Tạo dòng tiêu đề màu vàng nhạt cho tên phòng trong thông báo cốt truyện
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

            // Tạo vùng nội dung mô tả phòng tự xuống dòng bên dưới tiêu đề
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

            // Ẩn khung thông báo mặc định cho tới khi người chơi bước vào phòng lần đầu
            toastObj.SetActive(false);

            // Gắn toàn bộ tham chiếu SerializedField vào HUDCanvasView qua SerializedObject
            SerializedObject so = new SerializedObject(hudView);
            so.FindProperty("ghostSoulPowerPanel").objectReferenceValue = soulPanelObj;
            so.FindProperty("ghostSoulPowerValueText").objectReferenceValue = titleText;
            so.FindProperty("soulSkullUnlitSprite").objectReferenceValue = unlitSprite;
            so.FindProperty("soulSkullLitSprite").objectReferenceValue = litSprite;
            so.FindProperty("loreToastPanel").objectReferenceValue = toastObj;
            so.FindProperty("loreToastCanvasGroup").objectReferenceValue = toastGroup;
            so.FindProperty("loreToastTitleText").objectReferenceValue = toastTitleText;
            so.FindProperty("loreToastBodyText").objectReferenceValue = toastBodyText;

            // Gán lại mảng 5 ảnh đầu lâu cho thuộc tính soulPowerSkullImages
            SerializedProperty pipsProp = so.FindProperty("soulPowerSkullImages");
            pipsProp.ClearArray();
            pipsProp.arraySize = 5;
            for (int i = 0; i < 5; i++)
            {
                pipsProp.GetArrayElementAtIndex(i).objectReferenceValue = skulls[i];
            }
            so.ApplyModifiedProperties();

            // Ẩn panel Linh Hồn mặc định vì chỉ bật lên trong kịch bản Ghost
            soulPanelObj.SetActive(false);

            // Gắn GothicFontReplacer để đồng bộ font PixelGothic_SDF và dịch các nhãn tĩnh sang tiếng Việt
            GothicFontReplacer replacer = GetOrAdd<GothicFontReplacer>(root);
            if (gothicFont != null)
            {
                SerializedObject soReplacer = new SerializedObject(replacer);
                soReplacer.FindProperty("gothicFontAsset").objectReferenceValue = gothicFont;
                soReplacer.ApplyModifiedProperties();

                // Đảm bảo mọi TMP_Text bên trong HUD_Canvas đều dùng PixelGothic_SDF (VT323) và chữ tiếng Việt
                foreach (TMP_Text txt in root.GetComponentsInChildren<TMP_Text>(true))
                {
                    txt.font = gothicFont;
                    LocalizeStaticHudText(txt);
                }
            }

            // Lưu lại prefab HUD_Canvas và giải phóng nội dung tạm
            PrefabUtility.SaveAsPrefabAsset(root, HudCanvasPrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("[LightingSetupUtility] Saved HUD_Canvas with Soul Power skulls, Lore Toast panel, Vietnamese labels, and VT323 PixelGothic_SDF.");
        }

        // Căn vị trí, kích thước icon và auto-size chữ cho một hàng chỉ số trên HUD
        private static void ConfigureHudStatRow(Transform row, float yPos, float height, float fontSize)
        {
            // Bỏ qua nếu không tìm thấy hàng chỉ số này trong prefab
            if (row == null) return;
            // Đặt tọa độ Y và chiều cao của hàng
            if (row is RectTransform rt)
            {
                rt.anchoredPosition = new Vector2(0f, yPos);
                rt.sizeDelta = new Vector2(-32f, height);
            }
            // Chuẩn hóa kích thước biểu tượng vuông 34x34px
            Transform iconTr = row.Find("Icon");
            if (iconTr is RectTransform iconRt)
            {
                iconRt.sizeDelta = new Vector2(34f, 34f);
            }
            // Bật tự co giãn cỡ chữ trong khoảng 18..fontSize để không bị cắt chữ
            TMP_Text valTxt = row.GetComponentInChildren<TMP_Text>(true);
            if (valTxt != null)
            {
                valTxt.fontSize = fontSize;
                valTxt.enableAutoSizing = true;
                valTxt.fontSizeMin = 18;
                valTxt.fontSizeMax = fontSize;
            }
        }

        // Căn vị trí, kích thước khung và bật xuống dòng/auto-size cho một ô vật phẩm trong túi đồ HUD
        private static void ConfigureHudInventorySlot(Transform slot, float xPos, float yPos, float width, float height, float fontSize)
        {
            // Bỏ qua nếu prefab không có ô tương ứng
            if (slot == null) return;
            // Cập nhật vị trí và kích thước RectTransform của ô trang bị
            if (slot is RectTransform rt)
            {
                rt.anchoredPosition = new Vector2(xPos, yPos);
                rt.sizeDelta = new Vector2(width, height);
            }
            // Cho phép tên vật phẩm xuống dòng và tự thu nhỏ xuống tối thiểu 14pt khi tên dài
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

        // Chuyển đổi các đoạn chữ tiếng Anh tĩnh mặc định trong HUD_Canvas sang tiếng Việt tương ứng
        private static void LocalizeStaticHudText(TMP_Text txt)
        {
            // Bỏ qua nếu thành phần chữ null hoặc rỗng
            if (txt == null || string.IsNullOrEmpty(txt.text))
                return;

            // Cắt khoảng trắng hai đầu và viết hoa để so khớp không phân biệt hoa thường
            string raw = txt.text.Trim();
            string upper = raw.ToUpperInvariant();
            // Ánh xạ từng nhóm nhãn quen thuộc sang thông điệp tiếng Việt hiển thị mặc định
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

        // Gắn font Gothic và Việt hóa chữ mặc định trong prefab bảng giao tranh xúc xắc DiceDuel_Modal
        public static void SetupModalGothicFont()
        {
            const string modalPath = "Assets/_Game/Prefabs/UI/DiceDuel_Modal.prefab";
            // Nạp nội dung prefab DiceDuel_Modal để chỉnh sửa
            GameObject root = PrefabUtility.LoadPrefabContents(modalPath);
            if (root == null)
            {
                Debug.LogError("[LightingSetupUtility] Failed to load DiceDuel_Modal prefab!");
                return;
            }

            // Nạp font Gothic và đảm bảo có gắn GothicFontReplacer ở gốc prefab
            TMP_FontAsset gothicFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PixelGothicFontPath);
            GothicFontReplacer replacer = GetOrAdd<GothicFontReplacer>(root);
            if (gothicFont != null)
            {
                SerializedObject soReplacer = new SerializedObject(replacer);
                soReplacer.FindProperty("gothicFontAsset").objectReferenceValue = gothicFont;
                soReplacer.ApplyModifiedProperties();

                // Đổi font và dịch các nhãn tiếng Anh mặc định trên toàn bộ TMP_Text con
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

            // Lưu lại prefab và giải phóng bản load tạm
            PrefabUtility.SaveAsPrefabAsset(root, modalPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("[LightingSetupUtility] Saved DiceDuel_Modal with GothicFontReplacer and Vietnamese defaults.");
        }

        // Cập nhật thông báo bẫy đèn chùm và gợi ý mở rương vật phẩm trong các prefab gameplay sang tiếng Việt
        public static void LocalizeGameplayPrefabs()
        {
            const string vnChandelierMsg = "Chiếc đèn chùm sắt khổng lồ rơi ầm xuống, nghiền nát Kẻ Sát Nhân!";
            const string vnChestPrompt = "Nhấn [E] để Mở Rương";

            // Việt hóa chuỗi trapSuccessMessage trên các prefab chứa WineCellarTrap
            string[] trapPrefabs =
            {
                "Assets/_Game/Prefabs/Trap_Chandelier.prefab",
                "Assets/_Game/Prefabs/Rooms/Room_WineCellar.prefab"
            };
            foreach (string path in trapPrefabs)
            {
                // Bỏ qua file không tồn tại hoặc không load được nội dung prefab
                if (!System.IO.File.Exists(path)) continue;
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;
                bool changed = false;
                // Cập nhật từng WineCellarTrap con nếu thông báo chưa khớp bản tiếng Việt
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
                // Chỉ ghi lại prefab xuống đĩa khi thực sự có thay đổi
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }

            // Việt hóa chuỗi promptText trên các prefab rương vật phẩm Armor, LeatherShoes và Pistol
            string[] itemPrefabs =
            {
                "Assets/_Game/Prefabs/Items/Armor.prefab",
                "Assets/_Game/Prefabs/Items/LeatherShoes.prefab",
                "Assets/_Game/Prefabs/Items/Pistol.prefab"
            };
            foreach (string path in itemPrefabs)
            {
                // Bỏ qua nếu file prefab không có hoặc lỗi khi mở
                if (!System.IO.File.Exists(path)) continue;
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;
                bool changed = false;
                // Đổi lời nhắc tương tác của mọi ItemPickup con sang tiếng Việt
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
                // Chỉ lưu khi có chỉnh sửa rồi dọn bản tạm
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }

            Debug.Log("[LightingSetupUtility] Localized Trap_Chandelier, Room_WineCellar, and ItemPickup prefabs to Vietnamese.");
        }

        // Mở Game.unity và thiết lập ánh sáng nền, đèn lồng người chơi, MansionLightingManager, camera, bộ 10 lá phòng và danh mục lore
        public static void SetupGameSceneLighting()
        {
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

            // 1. Ánh sáng toàn cục Global Light 2D (Gothic cân bằng: cường độ 0.30, xanh tím tối, phủ mọi sorting layer)
            Light2D globalLight = null;
            Light2D[] allLights = Object.FindObjectsByType<Light2D>(FindObjectsInactive.Exclude);
            // Dò tìm Light2D kiểu Global đang có trong scene
            foreach (var l in allLights)
            {
                if (l != null && l.lightType == Light2D.LightType.Global)
                {
                    globalLight = l;
                    break;
                }
            }

            // Nếu scene chưa có đèn toàn cục thì tạo mới đối tượng GlobalLight2D_NightAtmosphere
            if (globalLight == null)
            {
                GameObject gObj = new GameObject("GlobalLight2D_NightAtmosphere");
                globalLight = gObj.AddComponent<Light2D>();
                globalLight.lightType = Light2D.LightType.Global;
            }

            // Áp màu đêm, cường độ chuẩn và gán chiếu lên toàn bộ các lớp sorting layer
            globalLight.color = GlobalNightColor;
            globalLight.intensity = GlobalNightIntensity;
            RoomGraphicsUpgradeUtility.SetAllSortingLayersOnLight2D(globalLight);

            // 2. Đèn lồng Point Light 2D gắn theo người chơi (tầm nhìn bán kính 8.0m)
            GameObject player = GameObject.Find("Player");
            if (player != null)
            {
                // Tìm hoặc tạo đèn lồng con gắn ngay tâm nhân vật
                Transform lanternChild = player.transform.Find("PlayerLantern_Light2D");
                GameObject lanternObj = lanternChild != null ? lanternChild.gameObject : new GameObject("PlayerLantern_Light2D");
                lanternObj.transform.SetParent(player.transform, false);
                lanternObj.transform.localPosition = Vector3.zero;

                // Cấu hình bán kính trong/ngoài, độ suy giảm sáng và phủ tất cả sorting layer
                Light2D lanternLight = GetOrAdd<Light2D>(lanternObj);
                lanternLight.lightType = Light2D.LightType.Point;
                lanternLight.color = LanternColor;
                lanternLight.intensity = LanternIntensity;
                lanternLight.pointLightInnerRadius = LanternInnerRadius;
                lanternLight.pointLightOuterRadius = LanternOuterRadius;
                lanternLight.falloffIntensity = 0.55f;
                RoomGraphicsUpgradeUtility.SetAllSortingLayersOnLight2D(lanternLight);
            }

            // 3. Đồng bộ thông số mặc định Gothic cân bằng cho MansionLightingManager
            GameObject managersRoot = GameObject.Find("[System_Managers]");
            if (managersRoot == null) managersRoot = new GameObject("[System_Managers]");

            // Tìm MansionLightingManager sẵn có hoặc tạo mới dưới nhóm [System_Managers]
            MansionLightingManager lm = Object.FindAnyObjectByType<MansionLightingManager>();
            if (lm == null)
            {
                GameObject lmObj = new GameObject("MansionLightingManager");
                lmObj.transform.SetParent(managersRoot.transform, false);
                lm = lmObj.AddComponent<MansionLightingManager>();
            }
            {
                // Ghi trực tiếp các giá trị ánh sáng đêm và đèn lồng vào SerializedField của manager
                SerializedObject soLm = new SerializedObject(lm);
                soLm.FindProperty("globalNightColor").colorValue = GlobalNightColor;
                soLm.FindProperty("globalNightIntensity").floatValue = GlobalNightIntensity;
                soLm.FindProperty("playerLanternColor").colorValue = LanternColor;
                soLm.FindProperty("playerLanternIntensity").floatValue = LanternIntensity;
                soLm.FindProperty("playerLanternInnerRadius").floatValue = LanternInnerRadius;
                soLm.FindProperty("playerLanternOuterRadius").floatValue = LanternOuterRadius;
                soLm.ApplyModifiedPropertiesWithoutUndo();
            }

            // 4. Camera chính: nền xanh đen obsidian và bật URP 2D Post-Processing
            ConfigureCameraAndGothicBackdrop();

            // 5. RoomPlacementManager: bộ 10 lá phòng riêng biệt kèm maxTotalRooms = 11 (tính cả Sảnh Chính)
            ConfigureGameScene10CardDeck();

            // 6. UIManager: nạp đủ 11 RoomDataSO phục vụ thông báo cốt truyện khi vào phòng lần đầu
            ConfigureUIManagerRoomLoreCatalog();

            // Đánh dấu scene đã sửa rồi lưu lại Game.unity
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[LightingSetupUtility] Saved Game.unity with Gothic Balanced Lighting, Post-Processing, Backdrop, 10-card Deck (11 rooms), and Room Lore Catalog.");
        }

        // Đồng bộ hóa scene GhostScenario.unity cho khớp nền, hậu kỳ, ánh sáng và bộ bài 11 phòng của Game.unity
        public static void SetupGhostScenarioSceneHygiene()
        {
            // Bỏ qua nếu dự án không có file GhostScenario.unity
            if (!System.IO.File.Exists(GhostScenarioScenePath))
                return;

            // Mở scene GhostScenario và đồng bộ camera, nền Gothic, bộ 10 lá phòng và danh mục lore
            var scene = EditorSceneManager.OpenScene(GhostScenarioScenePath, OpenSceneMode.Single);
            ConfigureCameraAndGothicBackdrop();
            ConfigureGameScene10CardDeck(); // Sửa lỗi cốt lõi: đồng bộ GhostScenario.unity về đủ 11 phòng (bộ 10 lá) khớp Game.unity!
            ConfigureUIManagerRoomLoreCatalog();

            // Chuẩn hóa lại sorting layer và thông số của đèn toàn cục và đèn lồng trong scene này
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

            // Lưu scene GhostScenario sau khi đồng bộ xong
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[LightingSetupUtility] Saved GhostScenario.unity with matching Obsidian backdrop & URP Post-Processing.");

            // Mở lại Game.unity làm scene mặc định đang làm việc
            EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
        }

        // Đặt màu nền camera, bật post-processing URP và đảm bảo có đối tượng nền động GothicBackdropController
        private static void ConfigureCameraAndGothicBackdrop()
        {
            Camera cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
            // Nếu tìm thấy camera thì đặt màu obsidian và kích hoạt renderPostProcessing
            if (cam != null)
            {
                cam.backgroundColor = ObsidianCameraColor;
                UniversalAdditionalCameraData camData = GetOrAdd<UniversalAdditionalCameraData>(cam);
                camData.renderPostProcessing = true;
                EditorUtility.SetDirty(cam);
                EditorUtility.SetDirty(camData);
            }

            // Tạo thêm GameObject GothicBackdrop nếu scene chưa có controller này
            GothicBackdropController backdrop = Object.FindAnyObjectByType<GothicBackdropController>();
            if (backdrop == null)
            {
                GameObject bgObj = new GameObject("GothicBackdrop");
                bgObj.AddComponent<GothicBackdropController>();
            }
        }

        // Ghi lại bộ bài gồm 10 loại phòng đặc trưng (tổng 11 phòng tính cả Foyer) vào RoomPlacementManager
        private static void ConfigureGameScene10CardDeck()
        {
            RoomPlacementManager rpm = Object.FindAnyObjectByType<RoomPlacementManager>();
            // Thoát sớm nếu scene hiện tại không có RoomPlacementManager
            if (rpm == null) return;

            // Bảng khai báo cấu hình cho 10 lá phòng: asset RoomData, tên dự phòng, prefab, loại phòng, kịch bản và cờ đặc biệt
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

            // Thiết lập tổng số phòng tối đa là 11 và resize mảng roomDeck khớp đúng 10 lá phòng
            SerializedObject so = new SerializedObject(rpm);
            so.FindProperty("maxTotalRooms").intValue = 11;
            SerializedProperty deckProp = so.FindProperty("roomDeck");
            deckProp.arraySize = entries.Length;

            // Lần lượt nạp asset dữ liệu/prefab của từng phòng và điền vào phần tử tương ứng của roomDeck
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

            // Áp dụng các thay đổi SerializedObject và đánh dấu bẩn để scene lưu lại
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rpm);
        }

        // Gắn đủ 11 asset RoomDataSO vào trường roomLoreCatalog của UIManager để hiện Lore Toast khi vào phòng lần đầu
        private static void ConfigureUIManagerRoomLoreCatalog()
        {
            UIManager uiMgr = Object.FindAnyObjectByType<UIManager>();
            // Bỏ qua nếu scene không có UIManager
            if (uiMgr == null) return;

            // Danh sách tên toàn bộ 11 asset dữ liệu phòng trong dinh thự
            string[] roomDataNames = new[]
            {
                "RoomData_Foyer", "RoomData_Study", "RoomData_Library", "RoomData_Kitchen",
                "RoomData_Conservatory", "RoomData_Attic", "RoomData_Armory",
                "RoomData_WineCellar", "RoomData_Laboratory", "RoomData_Crypt", "RoomData_MirrorRoom"
            };

            // Nạp các asset RoomDataSO tồn tại và gom vào danh sách catalog
            List<RoomDataSO> catalog = new List<RoomDataSO>();
            foreach (string name in roomDataNames)
            {
                RoomDataSO soData = AssetDatabase.LoadAssetAtPath<RoomDataSO>($"Assets/_Game/Data/Rooms/{name}.asset");
                if (soData != null) catalog.Add(soData);
            }

            // Ghi toàn bộ danh sách RoomDataSO vào mảng roomLoreCatalog của UIManager qua SerializedObject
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

        // Lấy component T có sẵn trên GameObject, nếu chưa có thì tự động thêm mới
        private static T GetOrAdd<T>(GameObject obj) where T : Component
        {
            T comp = obj.GetComponent<T>();
            if (comp == null) comp = obj.AddComponent<T>();
            return comp;
        }

        // Bản nạp chồng tiện lợi cho phép gọi GetOrAdd trực tiếp từ một Component bất kỳ
        private static T GetOrAdd<T>(Component host) where T : Component
        {
            return GetOrAdd<T>(host.gameObject);
        }    }
}
#endif
