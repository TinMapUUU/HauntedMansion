using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using HauntedMansion.Audio;
using HauntedMansion.Core;
using HauntedMansion.Scenario;

namespace HauntedMansion.UI
{
    /// <summary>
    /// In-Game [Esc] Pause Menu with strict Escape priority guard:
    /// - Never intercepts [Esc] when cancelling room placement or closing QuestBook, Minimap, EventLetter, DiceTray, or RangedPrompt.
    /// - Embeds AudioSettingsPanelView, Restart, and Return to Main Menu.
    /// </summary>
    public class PauseMenuView : MonoBehaviour // Lớp quản lý giao diện Menu Tạm Dừng (Esc) và các nút điều hướng trong trận.
    {
        public const string PauseModalId = "PauseMenu"; // Định danh duy nhất để đăng ký khóa nhập liệu với ModalInputLock.

        private GameObject overlayRoot; // Gốc lớp phủ nền tối làm mờ toàn màn hình khi tạm dừng.
        private GameObject menuCardRoot; // Khung thẻ chứa các nút Tiếp tục, Cài đặt âm thanh, Chơi lại và Menu chính.
        private AudioSettingsPanelView audioSettingsView; // Panel chỉnh âm lượng Master, nhạc nền BGM và hiệu ứng SFX lồng bên trong.
        private Button hudMenuButton; // Nút bấm nhỏ trên góc HUD giúp mở Pause Menu bằng chuột.

        private Action onRestart; // Hàm callback gọi lại khi người chơi chọn chơi lại ván mới.
        private Action onReturnToMainMenu; // Hàm callback gọi lại khi người chơi chọn thoát về màn hình chính.
        private bool isOpen = false; // Biến cờ theo dõi trạng thái Pause Menu hiện đang đóng hay mở.

        public bool IsOpen => isOpen && overlayRoot != null && overlayRoot.activeSelf; // Kiểm tra chính xác menu có vừa mở cờ logic vừa đang hiển thị thật không.

        public void Initialize(Transform canvasParent, TMP_FontAsset font, Action restartCb, Action returnMainMenuCb)
        {
            onRestart = restartCb;
            onReturnToMainMenu = returnMainMenuCb;
            if (overlayRoot != null)
                return;

            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            overlayRoot = new GameObject("PauseMenu_Overlay");
            overlayRoot.transform.SetParent(canvasParent, false);
            RectTransform ovRt = overlayRoot.AddComponent<RectTransform>();
            ovRt.anchorMin = Vector2.zero;
            ovRt.anchorMax = Vector2.one;
            ovRt.offsetMin = Vector2.zero;
            ovRt.offsetMax = Vector2.zero;
            overlayRoot.AddComponent<Image>().color = new Color(0.02f, 0.02f, 0.04f, 0.84f);

            GameObject frame = new GameObject("Frame");
            frame.transform.SetParent(overlayRoot.transform, false);
            RectTransform frRt = frame.AddComponent<RectTransform>();
            frRt.anchorMin = new Vector2(0.5f, 0.5f);
            frRt.anchorMax = new Vector2(0.5f, 0.5f);
            frRt.sizeDelta = new Vector2(460f, 440f);
            frame.AddComponent<Image>().color = new Color(0.76f, 0.56f, 0.24f, 1f);

            menuCardRoot = new GameObject("Card");
            menuCardRoot.transform.SetParent(frame.transform, false);
            RectTransform cRt = menuCardRoot.AddComponent<RectTransform>();
            cRt.anchorMin = Vector2.zero;
            cRt.anchorMax = Vector2.one;
            cRt.offsetMin = new Vector2(5f, 5f);
            cRt.offsetMax = new Vector2(-5f, -5f);
            menuCardRoot.AddComponent<Image>().color = new Color(0.08f, 0.07f, 0.12f, 0.98f);

            CreateText(menuCardRoot.transform, "Title", activeFont, 34, new Color(0.96f, 0.84f, 0.45f),
                new Vector2(0f, 158f), new Vector2(420f, 46f)).text = "TẠM DỪNG";

            Button resumeBtn = CreateButton(menuCardRoot.transform, "ResumeBtn", activeFont, "TIẾP TỤC KHÁM PHÁ",
                new Color(0.20f, 0.46f, 0.30f, 1f), Color.white, new Vector2(0f, 76f), new Vector2(340f, 52f));
            resumeBtn.onClick.AddListener(Close);

            Button audioBtn = CreateButton(menuCardRoot.transform, "AudioBtn", activeFont, "CÀI ĐẶT ÂM THANH",
                new Color(0.24f, 0.22f, 0.32f, 1f), Color.white, new Vector2(0f, 10f), new Vector2(340f, 52f));
            audioBtn.onClick.AddListener(OpenAudioSettings);

            Button restartBtn = CreateButton(menuCardRoot.transform, "RestartBtn", activeFont, "CHƠI LẠI TỪ ĐẦU",
                new Color(0.54f, 0.20f, 0.18f, 1f), Color.white, new Vector2(0f, -56f), new Vector2(340f, 52f));
            restartBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
                Close();
                onRestart?.Invoke();
            });

            Button mainMenuBtn = CreateButton(menuCardRoot.transform, "MainMenuBtn", activeFont, "VỀ MÀN HÌNH CHÍNH",
                new Color(0.18f, 0.26f, 0.38f, 1f), Color.white, new Vector2(0f, -122f), new Vector2(340f, 52f));
            mainMenuBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
                Close();
                onReturnToMainMenu?.Invoke();
            });

            audioSettingsView = gameObject.AddComponent<AudioSettingsPanelView>();
            audioSettingsView.Initialize(overlayRoot.transform, activeFont, () =>
            {
                if (menuCardRoot != null) menuCardRoot.transform.parent.gameObject.SetActive(true);
            });

            overlayRoot.SetActive(false);

            EnsureHudMenuButton(canvasParent, activeFont);
        }

        private void EnsureHudMenuButton(Transform canvasParent, TMP_FontAsset font)
        {
            if (hudMenuButton != null || canvasParent == null)
                return;

            GameObject go = new GameObject("HudPauseMenuBtn");
            go.transform.SetParent(canvasParent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-16f, -338f);
            rt.sizeDelta = new Vector2(260f, 34f);

            go.AddComponent<Image>().color = new Color(0.14f, 0.14f, 0.22f, 0.92f);
            hudMenuButton = go.AddComponent<Button>();
            hudMenuButton.onClick.AddListener(() =>
            {
                if (!isOpen && CanOpenPauseMenu())
                    Open();
            });

            CreateText(go.transform, "Label", font, 19, new Color(0.86f, 0.90f, 0.98f),
                Vector2.zero, new Vector2(248f, 30f)).text = "[Esc] TẠM DỪNG / ÂM THANH";
        }

        private void OnDestroy()
        {
            ModalInputLock.Release(PauseModalId);
        }

        private void Update()
        {
            if (hudMenuButton != null && GameManager.Instance != null)
            {
                bool showBtn = GameManager.Instance.CurrentPhase != GamePhase.Victory &&
                               GameManager.Instance.CurrentPhase != GamePhase.GameOver;
                if (hudMenuButton.gameObject.activeSelf != showBtn)
                    hudMenuButton.gameObject.SetActive(showBtn);
            }

            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
                return;

            if (isOpen)
            {
                if (audioSettingsView != null && audioSettingsView.IsShowing)
                {
                    audioSettingsView.Hide();
                }
                else
                {
                    Close();
                }
                return;
            }

            if (CanOpenPauseMenu())
            {
                Open();
            }
        }

        public bool CanOpenPauseMenu()
        {
            if (ModalInputLock.WasEscapeConsumedThisFrame || ModalInputLock.IsInputBlocked)
                return false;

            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.Victory ||
                 GameManager.Instance.CurrentPhase == GamePhase.GameOver))
                return false;

            if (WineCellarTrap.IsAnyTrapDropping)
                return false;

            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            if (rpm != null && rpm.IsPlacing)
                return false;

            return true;
        }

        public void Open()
        {
            if (overlayRoot == null || isOpen)
                return;

            isOpen = true;
            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
            if (menuCardRoot != null) menuCardRoot.transform.parent.gameObject.SetActive(true);
            if (audioSettingsView != null) audioSettingsView.HideSilent();

            ModalInputLock.Acquire(PauseModalId);
            if (Application.isPlaying)
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
        }

        public void Close()
        {
            if (!isOpen)
                return;

            isOpen = false;
            if (audioSettingsView != null) audioSettingsView.HideSilent();
            if (overlayRoot != null) overlayRoot.SetActive(false);
            ModalInputLock.Release(PauseModalId);
            if (Application.isPlaying)
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
        }

        private void OpenAudioSettings()
        {
            if (Application.isPlaying)
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
            if (menuCardRoot != null) menuCardRoot.transform.parent.gameObject.SetActive(false);
            if (audioSettingsView != null)
            {
                audioSettingsView.Show(() =>
                {
                    if (menuCardRoot != null) menuCardRoot.transform.parent.gameObject.SetActive(true);
                });
            }
        }

        private static TMP_Text CreateText(
            Transform parent, string name, TMP_FontAsset font, float size,
            Color color, Vector2 pos, Vector2 sizeDelta)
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
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Button CreateButton(
            Transform parent, string name, TMP_FontAsset font, string label,
            Color bgCol, Color txtCol, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            go.AddComponent<Image>().color = bgCol;
            Button btn = go.AddComponent<Button>();
            CreateText(go.transform, "Label", font, 23, txtCol, Vector2.zero, new Vector2(size.x - 14f, size.y - 6f)).text = label;
            return btn;
        }
    }
}
