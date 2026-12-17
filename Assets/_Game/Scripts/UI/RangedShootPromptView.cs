using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using HauntedMansion.Core;
using HauntedMansion.Enemy;

namespace HauntedMansion.UI
{
    /// <summary>
    /// Tactical confirmation modal shown when Player holds a Gun and has a clean straight-line sight
    /// (1–2 rooms through open doors) to the Boss during Haunt Player Turn.
    /// </summary>
    public class RangedShootPromptView : MonoBehaviour
    {
        private GameObject panelRoot;
        private TMP_Text titleText;
        private TMP_Text messageText;
        private Button shootButton;
        private Button dismissButton;

        private Action onShoot;
        private Action onDismiss;
        private bool isShowing = false;
        private int openedFrame = -1;

        public bool IsShowing => isShowing && panelRoot != null && panelRoot.activeSelf;
        public string LastMessage => messageText != null ? messageText.text : "";

        public void Initialize(Transform canvasParent, TMP_FontAsset font)
        {
            if (panelRoot != null)
                return;

            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            panelRoot = new GameObject("RangedShootPrompt_Overlay");
            panelRoot.transform.SetParent(canvasParent, false);
            RectTransform rootRt = panelRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            Image dim = panelRoot.AddComponent<Image>();
            dim.color = new Color(0.04f, 0.01f, 0.02f, 0.58f);

            GameObject card = new GameObject("PromptCard");
            card.transform.SetParent(panelRoot.transform, false);
            RectTransform cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(680f, 280f);
            Image cardBg = card.AddComponent<Image>();
            cardBg.color = new Color(0.11f, 0.06f, 0.09f, 0.96f);

            // Crimson accent top bar
            GameObject topBar = new GameObject("AccentBar");
            topBar.transform.SetParent(card.transform, false);
            RectTransform barRt = topBar.AddComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0f, 1f);
            barRt.anchorMax = new Vector2(1f, 1f);
            barRt.pivot = new Vector2(0.5f, 1f);
            barRt.sizeDelta = new Vector2(0f, 6f);
            topBar.AddComponent<Image>().color = new Color(0.82f, 0.14f, 0.22f, 1f);

            titleText = CreateText(card.transform, "Title", activeFont, 30,
                new Color(1.0f, 0.36f, 0.38f), new Vector2(0f, 92f), new Vector2(640f, 40f));
            titleText.text = "ĐƯỜNG NGẮM THẲNG — ĐẠN: VÔ HẠN";

            messageText = CreateText(card.transform, "Message", activeFont, 25,
                new Color(0.95f, 0.93f, 0.88f), new Vector2(0f, 14f), new Vector2(630f, 96f));
            messageText.textWrappingMode = TextWrappingModes.Normal;
            messageText.enableAutoSizing = true;
            messageText.fontSizeMin = 20;
            messageText.fontSizeMax = 25;

            shootButton = CreateButton(card.transform, "ShootBtn", activeFont, "[E] BẮN NGAY",
                new Color(0.76f, 0.14f, 0.20f, 1f), Color.white, new Vector2(-140f, -86f), new Vector2(240f, 54f));
            shootButton.onClick.AddListener(ConfirmShoot);

            dismissButton = CreateButton(card.transform, "DismissBtn", activeFont, "[Esc] BỎ QUA",
                new Color(0.24f, 0.24f, 0.30f, 1f), new Color(0.90f, 0.90f, 0.94f), new Vector2(140f, -86f), new Vector2(220f, 54f));
            dismissButton.onClick.AddListener(Dismiss);

            panelRoot.SetActive(false);
        }

        private void Update()
        {
            if (!isShowing || Keyboard.current == null)
                return;

            if (Application.isPlaying && openedFrame == Time.frameCount)
                return;

            if (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)
            {
                ConfirmShoot();
            }
            else if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                ModalInputLock.MarkEscapeConsumedThisFrame();
                Dismiss();
            }
        }

        public void Show(MonsterStats boss, int roomDistance, Action confirmShoot, Action dismissCallback)
        {
            if (panelRoot == null || boss == null)
                return;

            onShoot = confirmShoot;
            onDismiss = dismissCallback;

            string bossVn = VietnameseLocalization.GetMonsterDisplayName(boss.Type);
            string effectHint = boss.Type == MonsterType.Maniac
                ? "(Đẩy lùi 0 sát thương — hồi chiêu 1 lượt; bắn trượt Boss lao tới 1 phòng!)"
                : "(Đấu Tinh Thần + Đạn muối — hồi chiêu 1 lượt; bắn trượt Boss lao tới 1 phòng!)";
            messageText.text = $"Đang nhắm thẳng {bossVn} (cách {roomDistance} phòng)!\nBạn có muốn bắn không? {effectHint}";

            panelRoot.SetActive(true);
            panelRoot.transform.SetAsLastSibling();
            isShowing = true;
            openedFrame = Time.frameCount;
            ModalInputLock.Acquire(ModalInputLock.RangedShootPrompt);
            if (Application.isPlaying)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Gun_LockOn);
        }

        public void HideSilently()
        {
            isShowing = false;
            onShoot = null;
            onDismiss = null;
            if (panelRoot != null)
                panelRoot.SetActive(false);
            ModalInputLock.Release(ModalInputLock.RangedShootPrompt);
        }

        public void ConfirmShoot()
        {
            Action cb = onShoot;
            HideSilently();
            cb?.Invoke();
        }

        public void Dismiss()
        {
            Action cb = onDismiss;
            HideSilently();
            cb?.Invoke();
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
            Color bgCol, Color textCol, Vector2 pos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            go.AddComponent<Image>().color = bgCol;
            Button btn = go.AddComponent<Button>();
            TMP_Text txt = CreateText(go.transform, "Label", font, 24, textCol, Vector2.zero, sizeDelta);
            txt.text = label;
            return btn;
        }
    }
}
