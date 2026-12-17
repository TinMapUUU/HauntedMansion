using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HauntedMansion.Audio;

namespace HauntedMansion.UI
{
    /// <summary>
    /// Reusable Gothic Audio Settings panel (Master, BGM, SFX sliders, Mute toggle, SFX preview).
    /// Used in both MainMenuController and PauseMenuView.
    /// </summary>
    public class AudioSettingsPanelView : MonoBehaviour
    {
        private GameObject panelRoot;
        private Slider masterSlider;
        private TMP_Text masterPctText;
        private Slider bgmSlider;
        private TMP_Text bgmPctText;
        private Slider sfxSlider;
        private TMP_Text sfxPctText;
        private Button muteButton;
        private Image muteButtonBg;
        private TMP_Text muteButtonText;
        private Action onClose;
        private bool isSyncing = false;

        public bool IsShowing => panelRoot != null && panelRoot.activeSelf;

        public void Initialize(Transform parent, TMP_FontAsset font, Action closeCallback = null)
        {
            onClose = closeCallback;
            if (panelRoot != null)
                return;

            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            panelRoot = new GameObject("AudioSettings_Overlay");
            panelRoot.transform.SetParent(parent, false);
            RectTransform ovRt = panelRoot.AddComponent<RectTransform>();
            ovRt.anchorMin = Vector2.zero;
            ovRt.anchorMax = Vector2.one;
            ovRt.offsetMin = Vector2.zero;
            ovRt.offsetMax = Vector2.zero;
            panelRoot.AddComponent<Image>().color = new Color(0.02f, 0.02f, 0.04f, 0.86f);

            GameObject frame = new GameObject("Frame");
            frame.transform.SetParent(panelRoot.transform, false);
            RectTransform frRt = frame.AddComponent<RectTransform>();
            frRt.anchorMin = new Vector2(0.5f, 0.5f);
            frRt.anchorMax = new Vector2(0.5f, 0.5f);
            frRt.sizeDelta = new Vector2(700f, 490f);
            frame.AddComponent<Image>().color = new Color(0.76f, 0.56f, 0.24f, 1f);

            GameObject card = new GameObject("Card");
            card.transform.SetParent(frame.transform, false);
            RectTransform cRt = card.AddComponent<RectTransform>();
            cRt.anchorMin = Vector2.zero;
            cRt.anchorMax = Vector2.one;
            cRt.offsetMin = new Vector2(5f, 5f);
            cRt.offsetMax = new Vector2(-5f, -5f);
            card.AddComponent<Image>().color = new Color(0.08f, 0.07f, 0.12f, 0.98f);

            CreateText(card.transform, "Title", activeFont, 34, new Color(0.96f, 0.84f, 0.45f),
                new Vector2(0f, 194f), new Vector2(640f, 44f)).text = "CÀI ĐẶT ÂM THANH";

            CreateSliderRow(card.transform, activeFont, "ÂM LƯỢNG TỔNG (MASTER)", 106f,
                out masterSlider, out masterPctText, val =>
                {
                    if (isSyncing) return;
                    AudioManager.EnsureInstance().SetMasterVolume(val);
                    RefreshLabels();
                });

            CreateSliderRow(card.transform, activeFont, "NHẠC NỀN (BGM & KHÔNG KHÍ)", 28f,
                out bgmSlider, out bgmPctText, val =>
                {
                    if (isSyncing) return;
                    AudioManager.EnsureInstance().SetBgmVolume(val);
                    RefreshLabels();
                });

            CreateSliderRow(card.transform, activeFont, "HIỆU ỨNG ÂM THANH (SFX)", -50f,
                out sfxSlider, out sfxPctText, val =>
                {
                    if (isSyncing) return;
                    AudioManager.EnsureInstance().SetSfxVolume(val);
                    RefreshLabels();
                });

            muteButton = CreateButton(card.transform, "MuteBtn", activeFont, "TẮT TIẾNG: TẮT",
                new Color(0.24f, 0.22f, 0.30f, 1f), Color.white,
                new Vector2(-145f, -126f), new Vector2(250f, 46f), out muteButtonBg, out muteButtonText);
            muteButton.onClick.AddListener(() =>
            {
                AudioManager am = AudioManager.EnsureInstance();
                am.SetMuted(!am.IsMuted);
                RefreshFromAudioManager();
                am.PlaySfx(SoundId.Sfx_Ui_Click);
            });

            Button testSfxBtn = CreateButton(card.transform, "TestSfxBtn", activeFont, "NGHE THỬ SFX",
                new Color(0.18f, 0.36f, 0.44f, 1f), Color.white,
                new Vector2(145f, -126f), new Vector2(250f, 46f), out _, out _);
            testSfxBtn.onClick.AddListener(() =>
            {
                AudioManager.EnsureInstance().PlaySfx(SoundId.Sfx_Gun_ShotSalt);
            });

            Button closeBtn = CreateButton(card.transform, "CloseBtn", activeFont, "QUAY LẠI",
                new Color(0.56f, 0.14f, 0.18f, 1f), Color.white,
                new Vector2(0f, -196f), new Vector2(240f, 48f), out _, out _);
            closeBtn.onClick.AddListener(Hide);

            panelRoot.SetActive(false);
        }

        public void Show(Action closeCallbackOverride = null)
        {
            if (closeCallbackOverride != null)
                onClose = closeCallbackOverride;

            if (panelRoot == null)
                return;

            RefreshFromAudioManager();
            panelRoot.SetActive(true);
            panelRoot.transform.SetAsLastSibling();
        }

        public void Hide()
        {
            if (panelRoot != null)
                panelRoot.SetActive(false);
            if (Application.isPlaying)
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
            onClose?.Invoke();
        }

        public void HideSilent()
        {
            if (panelRoot != null)
                panelRoot.SetActive(false);
        }

        public void RefreshFromAudioManager()
        {
            AudioManager am = AudioManager.EnsureInstance();
            isSyncing = true;
            if (masterSlider != null) masterSlider.value = am.MasterVolume;
            if (bgmSlider != null) bgmSlider.value = am.BgmVolume;
            if (sfxSlider != null) sfxSlider.value = am.SfxVolume;
            isSyncing = false;
            RefreshLabels();
        }

        private void RefreshLabels()
        {
            AudioManager am = AudioManager.EnsureInstance();
            if (masterPctText != null) masterPctText.text = $"{Mathf.RoundToInt(am.MasterVolume * 100f)}%";
            if (bgmPctText != null) bgmPctText.text = $"{Mathf.RoundToInt(am.BgmVolume * 100f)}%";
            if (sfxPctText != null) sfxPctText.text = $"{Mathf.RoundToInt(am.SfxVolume * 100f)}%";

            if (muteButtonText != null)
            {
                muteButtonText.text = am.IsMuted ? "TẮT TIẾNG: ĐANG BẬT" : "TẮT TIẾNG: KHÔNG";
            }
            if (muteButtonBg != null)
            {
                muteButtonBg.color = am.IsMuted
                    ? new Color(0.68f, 0.16f, 0.20f, 1f)
                    : new Color(0.24f, 0.22f, 0.30f, 1f);
            }
        }

        private static void CreateSliderRow(
            Transform parent, TMP_FontAsset font, string label, float yPos,
            out Slider slider, out TMP_Text pctText, Action<float> onValueChanged)
        {
            TMP_Text lbl = CreateText(parent, "Lbl_" + label, font, 22, new Color(0.92f, 0.90f, 0.84f),
                new Vector2(-45f, yPos + 22f), new Vector2(510f, 28f));
            lbl.alignment = TextAlignmentOptions.Left;
            lbl.text = label;

            pctText = CreateText(parent, "Pct_" + label, font, 22, new Color(0.98f, 0.84f, 0.42f),
                new Vector2(252f, yPos + 22f), new Vector2(80f, 28f));
            pctText.alignment = TextAlignmentOptions.Right;

            GameObject slObj = new GameObject("Slider_" + label);
            slObj.transform.SetParent(parent, false);
            RectTransform slRt = slObj.AddComponent<RectTransform>();
            slRt.anchorMin = new Vector2(0.5f, 0.5f);
            slRt.anchorMax = new Vector2(0.5f, 0.5f);
            slRt.anchoredPosition = new Vector2(0f, yPos - 10f);
            slRt.sizeDelta = new Vector2(590f, 24f);

            GameObject bgObj = new GameObject("Background");
            bgObj.transform.SetParent(slObj.transform, false);
            RectTransform bgRt = bgObj.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = new Vector2(0f, 4f);
            bgRt.offsetMax = new Vector2(0f, -4f);
            bgObj.AddComponent<Image>().color = new Color(0.16f, 0.14f, 0.22f, 1f);

            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(slObj.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.offsetMin = new Vector2(4f, 4f);
            faRt.offsetMax = new Vector2(-4f, -4f);

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fRt = fill.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            fill.AddComponent<Image>().color = new Color(0.76f, 0.56f, 0.24f, 1f);

            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(slObj.transform, false);
            RectTransform haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(8f, 0f);
            haRt.offsetMax = new Vector2(-8f, 0f);

            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            RectTransform hRt = handle.AddComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(20f, 28f);
            handle.AddComponent<Image>().color = new Color(1.0f, 0.90f, 0.56f, 1f);

            slider = slObj.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.fillRect = fRt;
            slider.handleRect = hRt;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.onValueChanged.AddListener(v => onValueChanged?.Invoke(v));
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
            Color bgCol, Color txtCol, Vector2 pos, Vector2 size,
            out Image bgImg, out TMP_Text lblTxt)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            bgImg = go.AddComponent<Image>();
            bgImg.color = bgCol;
            Button btn = go.AddComponent<Button>();
            lblTxt = CreateText(go.transform, "Label", font, 22, txtCol, Vector2.zero, new Vector2(size.x - 14f, size.y - 6f));
            lblTxt.text = label;
            return btn;
        }
    }
}
