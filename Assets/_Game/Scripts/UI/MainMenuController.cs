using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using HauntedMansion.Audio;
using HauntedMansion.Core;
using HauntedMansion.Effects;

namespace HauntedMansion.UI
{
    /// <summary>
    /// Pre-Game Gothic Title Screen controller in MainMenu.unity:
    /// - Animated Gothic mansion double doors, arched window, flickering wall torches, and storm mist backdrop.
    /// - Plays Bgm_Title + Amb_MansionWind.
    /// - 5 Menu actions: Bắt Đầu Khám Phá, Hồ Sơ Boss (X/2), Luật Chơi & Điều Khiển, Cài Đặt Âm Thanh, Thoát Game.
    /// </summary>
    public class MainMenuController : MonoBehaviour // Lớp điều khiển giao diện Menu chính, các nút bấm và hiệu ứng ngọn đuốc
    {
        [Header("Serialized Art Assets (Standalone-safe)")] // Nhóm tài nguyên đồ họa serialize sẵn để bản build độc lập không bị thiếu ảnh
        [SerializeField] private TMP_FontAsset gothicFont; // Tham chiếu font chữ phong cách Gothic dùng cho toàn bộ chữ trên Menu
        [SerializeField] private Sprite gothicDoubleDoorSprite; // Lưu ảnh sprite cánh cửa đôi Gothic trang trí làm nền chính của Menu
        [SerializeField] private Sprite gothicArchedWindowSprite; // Lưu ảnh sprite cửa sổ vòm cổ kính hiển thị ánh trăng sau màn hình chính
        [SerializeField] private Sprite[] torchFrames; // Mảng các khung hình ngọn đuốc dùng để chạy hoạt ảnh lửa bập bùng

        private GameObject mainPanelRoot; // Lưu GameObject gốc chứa toàn bộ bảng nút bấm của màn hình Menu chính
        private TMP_Text codexBtnLabel; // Tham chiếu chữ trên nút Hồ sơ Boss để cập nhật số lượng đã mở
        private Image leftTorchImage; // Thành phần Image hiển thị hoạt ảnh ngọn đuốc cháy bên trái màn hình
        private Image rightTorchImage; // Thành phần Image hiển thị hoạt ảnh ngọn đuốc cháy bên phải màn hình
        private Image windowGlowImage; // Ảnh hiệu ứng hắt sáng qua cửa sổ vòm để tạo nhịp nhấp nháy nhẹ

        private BossCodexModalView codexView; // Tham chiếu tới cửa sổ modal Hồ sơ Boss mở từ màn hình Menu
        private RulesGuideModalView rulesView;
        private AudioSettingsPanelView audioSettingsView;

        private bool isTransitioning = false;
        private float torchAnimTimer = 0f;
        private int torchFrameIdx = 0;

        public void ConfigureAssets(TMP_FontAsset font, Sprite doubleDoor, Sprite archedWindow, Sprite[] torches)
        {
            gothicFont = font;
            gothicDoubleDoorSprite = doubleDoor;
            gothicArchedWindowSprite = archedWindow;
            torchFrames = torches;
        }

        private void Start()
        {
            if (!Application.isPlaying)
                return;

            AudioManager am = AudioManager.EnsureInstance();
            am.StopHeartbeat();
            am.StopLoopSfx();
            am.PlayBgm(SoundId.Bgm_Title, 0.9f);
            am.PlayAmbience(SoundId.Amb_MansionWind);

            ScreenFlashOverlay.EnsureInstance().FadeFromBlack(0.65f);

            BuildMenuUI();
            BossCodexProgress.OnCodexUpdated += RefreshCodexBadge;
            RefreshCodexBadge();
        }

        private void OnDestroy()
        {
            BossCodexProgress.OnCodexUpdated -= RefreshCodexBadge;
        }

        private void Update()
        {
            if (!Application.isPlaying)
                return;

            // Animate flickering wall torches
            if (torchFrames != null && torchFrames.Length > 0)
            {
                torchAnimTimer += Time.unscaledDeltaTime;
                if (torchAnimTimer >= 0.11f)
                {
                    torchAnimTimer = 0f;
                    torchFrameIdx = (torchFrameIdx + 1) % torchFrames.Length;
                    Sprite frame = torchFrames[torchFrameIdx];
                    if (frame != null)
                    {
                        if (leftTorchImage != null) leftTorchImage.sprite = frame;
                        if (rightTorchImage != null) rightTorchImage.sprite = frame;
                    }
                }
            }

            if (windowGlowImage != null)
            {
                float pulse = 0.55f + 0.15f * Mathf.Sin(Time.unscaledTime * 2.1f);
                windowGlowImage.color = new Color(0.42f, 0.62f, 0.98f, pulse);
            }

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (codexView != null && codexView.IsShowing) codexView.Hide();
                else if (rulesView != null && rulesView.IsShowing) rulesView.Hide();
                else if (audioSettingsView != null && audioSettingsView.IsShowing) audioSettingsView.Hide();
            }
        }

        private void BuildMenuUI()
        {
            if (mainPanelRoot != null)
                return;

            TMP_FontAsset font = gothicFont != null ? gothicFont : TMP_Settings.defaultFontAsset;

            // Dark translucent atmospheric overlay panel
            mainPanelRoot = new GameObject("MenuLayoutRoot");
            mainPanelRoot.transform.SetParent(transform, false);
            RectTransform rootRt = mainPanelRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // Right-side Gothic Mansion Doorway Showcase
            GameObject showcase = new GameObject("GothicDoorShowcase");
            showcase.transform.SetParent(mainPanelRoot.transform, false);
            RectTransform scRt = showcase.AddComponent<RectTransform>();
            scRt.anchorMin = new Vector2(0.5f, 0.5f);
            scRt.anchorMax = new Vector2(0.5f, 0.5f);
            scRt.anchoredPosition = new Vector2(360f, -10f);
            scRt.sizeDelta = new Vector2(540f, 640f);

            // Soft moonlight glow behind window
            GameObject glowObj = new GameObject("MoonlightGlow");
            glowObj.transform.SetParent(showcase.transform, false);
            RectTransform glRt = glowObj.AddComponent<RectTransform>();
            glRt.anchorMin = new Vector2(0.5f, 0.5f);
            glRt.anchorMax = new Vector2(0.5f, 0.5f);
            glRt.anchoredPosition = new Vector2(0f, 180f);
            glRt.sizeDelta = new Vector2(280f, 280f);
            windowGlowImage = glowObj.AddComponent<Image>();
            windowGlowImage.sprite = PixelArtUIGenerator.GetSoftGlowHaloSprite();
            windowGlowImage.color = new Color(0.42f, 0.62f, 0.98f, 0.55f);
            windowGlowImage.raycastTarget = false;

            if (gothicArchedWindowSprite != null)
            {
                GameObject winObj = new GameObject("ArchedWindow");
                winObj.transform.SetParent(showcase.transform, false);
                RectTransform wRt = winObj.AddComponent<RectTransform>();
                wRt.anchorMin = new Vector2(0.5f, 0.5f);
                wRt.anchorMax = new Vector2(0.5f, 0.5f);
                wRt.anchoredPosition = new Vector2(0f, 185f);
                wRt.sizeDelta = new Vector2(180f, 220f);
                Image wImg = winObj.AddComponent<Image>();
                wImg.sprite = gothicArchedWindowSprite;
                wImg.preserveAspect = true;
                wImg.raycastTarget = false;
            }

            if (gothicDoubleDoorSprite != null)
            {
                GameObject doorObj = new GameObject("MansionDoubleDoor");
                doorObj.transform.SetParent(showcase.transform, false);
                RectTransform dRt = doorObj.AddComponent<RectTransform>();
                dRt.anchorMin = new Vector2(0.5f, 0.5f);
                dRt.anchorMax = new Vector2(0.5f, 0.5f);
                dRt.anchoredPosition = new Vector2(0f, -90f);
                dRt.sizeDelta = new Vector2(280f, 340f);
                Image dImg = doorObj.AddComponent<Image>();
                dImg.sprite = gothicDoubleDoorSprite;
                dImg.preserveAspect = true;
                dImg.raycastTarget = false;
            }

            if (torchFrames != null && torchFrames.Length > 0)
            {
                leftTorchImage = CreateTorchGraphic(showcase.transform, "LeftTorch", new Vector2(-190f, -45f), torchFrames[0]);
                rightTorchImage = CreateTorchGraphic(showcase.transform, "RightTorch", new Vector2(190f, -45f), torchFrames[0]);
            }

            // Left-side Title & 5 Navigation Buttons
            GameObject leftMenu = new GameObject("TitleAndButtonsColumn");
            leftMenu.transform.SetParent(mainPanelRoot.transform, false);
            RectTransform lmRt = leftMenu.AddComponent<RectTransform>();
            lmRt.anchorMin = new Vector2(0.5f, 0.5f);
            lmRt.anchorMax = new Vector2(0.5f, 0.5f);
            lmRt.anchoredPosition = new Vector2(-330f, 0f);
            lmRt.sizeDelta = new Vector2(640f, 680f);

            TMP_Text tagLine = CreateText(leftMenu.transform, "Tagline", font, 24, new Color(0.84f, 0.72f, 0.44f),
                new Vector2(0f, 278f), new Vector2(620f, 34f), TextAlignmentOptions.Left);
            tagLine.text = "BOARDGAME KINH DỊ CHIẾN THUẬT • TURN-BASED ROGUELITE";

            TMP_Text title = CreateText(leftMenu.transform, "GameTitle", font, 76, new Color(0.98f, 0.86f, 0.48f),
                new Vector2(0f, 206f), new Vector2(640f, 92f), TextAlignmentOptions.Left);
            title.text = "HAUNTED MANSION";

            TMP_Text subtitle = CreateText(leftMenu.transform, "Subtitle", font, 28, new Color(0.84f, 0.88f, 0.96f),
                new Vector2(0f, 138f), new Vector2(620f, 44f), TextAlignmentOptions.Left);
            subtitle.text = "Dinh Thự Blackford — Bí Ẩn Đêm Ám Ảnh";

            Button startBtn = CreateMenuButton(leftMenu.transform, "Btn_StartGame", font, "BẮT ĐẦU KHÁM PHÁ",
                new Color(0.68f, 0.14f, 0.18f, 1f), new Color(0.88f, 0.66f, 0.28f, 1f),
                new Vector2(-40f, 42f), new Vector2(520f, 68f), 30, out _);
            startBtn.onClick.AddListener(HandleStartGameClicked);

            Button codexBtn = CreateMenuButton(leftMenu.transform, "Btn_BossCodex", font, "HỒ SƠ BOSS (0/2)",
                new Color(0.16f, 0.13f, 0.24f, 0.96f), new Color(0.76f, 0.56f, 0.24f, 1f),
                new Vector2(-40f, -44f), new Vector2(520f, 58f), 26, out codexBtnLabel);
            codexBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
                codexView.Show();
            });

            Button rulesBtn = CreateMenuButton(leftMenu.transform, "Btn_RulesGuide", font, "LUẬT CHƠI & ĐIỀU KHIỂN",
                new Color(0.14f, 0.14f, 0.21f, 0.96f), new Color(0.56f, 0.52f, 0.44f, 1f),
                new Vector2(-40f, -118f), new Vector2(520f, 56f), 25, out _);
            rulesBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
                rulesView.Show();
            });

            Button audioBtn = CreateMenuButton(leftMenu.transform, "Btn_AudioSettings", font, "CÀI ĐẶT ÂM THANH",
                new Color(0.14f, 0.14f, 0.21f, 0.96f), new Color(0.56f, 0.52f, 0.44f, 1f),
                new Vector2(-40f, -192f), new Vector2(520f, 56f), 25, out _);
            audioBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
                audioSettingsView.Show();
            });

            Button quitBtn = CreateMenuButton(leftMenu.transform, "Btn_QuitGame", font, "THOÁT GAME",
                new Color(0.11f, 0.10f, 0.15f, 0.96f), new Color(0.45f, 0.32f, 0.34f, 1f),
                new Vector2(-40f, -266f), new Vector2(520f, 52f), 24, out _);
            quitBtn.onClick.AddListener(HandleQuitClicked);

            TMP_Text footer = CreateText(mainPanelRoot.transform, "FooterHint", font, 20, new Color(0.62f, 0.66f, 0.76f),
                new Vector2(0f, -490f), new Vector2(1200f, 30f), TextAlignmentOptions.Center);
            footer.text = "Mẹo: Chiến thắng mỗi Boss để giải mã Điều Kiện Thắng & lưu vĩnh viễn vào Hồ Sơ Boss!";

            // Modals
            codexView = gameObject.AddComponent<BossCodexModalView>();
            codexView.Initialize(transform, font);

            rulesView = gameObject.AddComponent<RulesGuideModalView>();
            rulesView.Initialize(transform, font);

            audioSettingsView = gameObject.AddComponent<AudioSettingsPanelView>();
            audioSettingsView.Initialize(transform, font);
        }

        private void RefreshCodexBadge()
        {
            if (codexBtnLabel != null)
            {
                codexBtnLabel.text = $"HỒ SƠ BOSS (ĐÃ GIẢI MÃ {BossCodexProgress.UnlockedCount}/2)";
            }
        }

        private void HandleStartGameClicked()
        {
            if (isTransitioning)
                return;

            isTransitioning = true;
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Door_CreakOpen);
            ScreenFlashOverlay.EnsureInstance().FadeToBlack(0.42f, () =>
            {
                if (Application.CanStreamedLevelBeLoaded(GameManager.GameSceneName))
                {
                    SceneManager.LoadScene(GameManager.GameSceneName);
                }
                else
                {
                    SceneManager.LoadScene(1);
                }
            });
        }

        private void HandleQuitClicked()
        {
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static Image CreateTorchGraphic(Transform parent, string name, Vector2 pos, Sprite sprite)
        {
            GameObject halo = new GameObject(name + "_Halo");
            halo.transform.SetParent(parent, false);
            RectTransform hRt = halo.AddComponent<RectTransform>();
            hRt.anchorMin = new Vector2(0.5f, 0.5f);
            hRt.anchorMax = new Vector2(0.5f, 0.5f);
            hRt.anchoredPosition = pos + new Vector2(0f, 18f);
            hRt.sizeDelta = new Vector2(150f, 150f);
            Image hImg = halo.AddComponent<Image>();
            hImg.sprite = PixelArtUIGenerator.GetSoftGlowHaloSprite();
            hImg.color = new Color(1.0f, 0.58f, 0.18f, 0.45f);
            hImg.raycastTarget = false;

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(76f, 96f);
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static Button CreateMenuButton(
            Transform parent, string name, TMP_FontAsset font, string label,
            Color bgCol, Color borderCol, Vector2 pos, Vector2 size, float fontSize, out TMP_Text outLabel)
        {
            GameObject outer = new GameObject(name);
            outer.transform.SetParent(parent, false);
            RectTransform oRt = outer.AddComponent<RectTransform>();
            oRt.anchorMin = new Vector2(0.5f, 0.5f);
            oRt.anchorMax = new Vector2(0.5f, 0.5f);
            oRt.anchoredPosition = pos;
            oRt.sizeDelta = size;
            outer.AddComponent<Image>().color = borderCol;

            GameObject inner = new GameObject("Inner");
            inner.transform.SetParent(outer.transform, false);
            RectTransform iRt = inner.AddComponent<RectTransform>();
            iRt.anchorMin = Vector2.zero;
            iRt.anchorMax = Vector2.one;
            iRt.offsetMin = new Vector2(3f, 3f);
            iRt.offsetMax = new Vector2(-3f, -3f);
            Image innerImg = inner.AddComponent<Image>();
            innerImg.color = bgCol;

            Button btn = outer.AddComponent<Button>();
            btn.targetGraphic = innerImg;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.18f, 1.12f, 1.04f, 1f);
            cb.pressedColor = new Color(0.84f, 0.80f, 0.76f, 1f);
            btn.colors = cb;

            EventTrigger trig = outer.AddComponent<EventTrigger>();
            EventTrigger.Entry hoverEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            hoverEntry.callback.AddListener(_ =>
            {
                if (Application.isPlaying)
                    AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Hover, 0.8f);
            });
            trig.triggers.Add(hoverEntry);

            outLabel = CreateText(inner.transform, "Label", font, fontSize, Color.white, Vector2.zero,
                new Vector2(size.x - 24f, size.y - 8f), TextAlignmentOptions.Center);
            outLabel.text = label;
            return btn;
        }

        private static TMP_Text CreateText(
            Transform parent, string name, TMP_FontAsset font, float size,
            Color color, Vector2 pos, Vector2 sizeDelta, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
