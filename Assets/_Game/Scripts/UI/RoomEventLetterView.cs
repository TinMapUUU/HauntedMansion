using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using HauntedMansion.Core;
using HauntedMansion.Events;

namespace HauntedMansion.UI
{
    /// <summary>
    /// Betrayal-style Aged Parchment Event Letter with Crimson Wax Seal.
    /// Displays the room's Vietnamese narrative story, roll stat & 3-tier outcome guide,
    /// and a primary button to roll dice on the 2.5D Dice Tray.
    /// </summary>
    public class RoomEventLetterView : MonoBehaviour
    {
        private GameObject overlayRoot;
        private TMP_Text roomHeaderText;
        private TMP_Text eventTitleText;
        private TMP_Text storyBodyText;
        private TMP_Text challengeInfoText;
        private Button rollButton;
        private Button cancelButton;

        private Action onConfirmRoll;
        private bool isShowing = false;
        private int openedFrame = -1;

        public bool IsShowing => isShowing && overlayRoot != null && overlayRoot.activeSelf;
        public string DisplayedEventTitle => eventTitleText != null ? eventTitleText.text : "";

        public void Initialize(Transform canvasParent, TMP_FontAsset font)
        {
            if (overlayRoot != null)
                return;

            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            overlayRoot = new GameObject("RoomEventLetter_Overlay");
            overlayRoot.transform.SetParent(canvasParent, false);
            RectTransform rootRt = overlayRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            Image dim = overlayRoot.AddComponent<Image>();
            dim.color = new Color(0.03f, 0.02f, 0.05f, 0.76f);

            // Outer sepia parchment border
            GameObject borderObj = new GameObject("ParchmentFrame");
            borderObj.transform.SetParent(overlayRoot.transform, false);
            RectTransform borderRt = borderObj.AddComponent<RectTransform>();
            borderRt.anchorMin = new Vector2(0.5f, 0.5f);
            borderRt.anchorMax = new Vector2(0.5f, 0.5f);
            borderRt.sizeDelta = new Vector2(640f, 470f);
            Image borderImg = borderObj.AddComponent<Image>();
            borderImg.color = new Color(0.42f, 0.28f, 0.17f, 1f); // Burnt sepia

            // Inner aged parchment paper
            GameObject paperObj = new GameObject("ParchmentPaper");
            paperObj.transform.SetParent(borderObj.transform, false);
            RectTransform paperRt = paperObj.AddComponent<RectTransform>();
            paperRt.anchorMin = Vector2.zero;
            paperRt.anchorMax = Vector2.one;
            paperRt.offsetMin = new Vector2(10f, 10f);
            paperRt.offsetMax = new Vector2(-10f, -10f);
            Image paperImg = paperObj.AddComponent<Image>();
            paperImg.color = new Color(0.94f, 0.87f, 0.75f, 1f); // Aged cream parchment #F0DEC0

            // Crimson Wax Seal pinned at top-right corner of the parchment
            GameObject sealObj = new GameObject("RedWaxSeal");
            sealObj.transform.SetParent(paperObj.transform, false);
            RectTransform sealRt = sealObj.AddComponent<RectTransform>();
            sealRt.anchorMin = new Vector2(1f, 1f);
            sealRt.anchorMax = new Vector2(1f, 1f);
            sealRt.pivot = new Vector2(1f, 1f);
            sealRt.anchoredPosition = new Vector2(-16f, -14f);
            sealRt.sizeDelta = new Vector2(68f, 68f);
            Image sealImg = sealObj.AddComponent<Image>();
            sealImg.sprite = PixelArtUIGenerator.GetRedWaxSealSprite();
            sealImg.raycastTarget = false;

            Color inkDark = new Color(0.18f, 0.11f, 0.08f, 1f);
            Color inkCrimson = new Color(0.58f, 0.10f, 0.14f, 1f);
            Color inkSubtle = new Color(0.36f, 0.24f, 0.16f, 1f);

            roomHeaderText = CreateText(paperObj.transform, "RoomHeader", activeFont, 20, TextAlignmentOptions.Left,
                inkCrimson, new Vector2(-42f, 186f), new Vector2(490f, 28f));

            eventTitleText = CreateText(paperObj.transform, "EventTitle", activeFont, 30, TextAlignmentOptions.Left,
                inkDark, new Vector2(-42f, 152f), new Vector2(490f, 38f));
            eventTitleText.enableAutoSizing = true;
            eventTitleText.fontSizeMin = 20;
            eventTitleText.fontSizeMax = 30;

            // Decorative divider line
            GameObject div = new GameObject("Divider");
            div.transform.SetParent(paperObj.transform, false);
            RectTransform divRt = div.AddComponent<RectTransform>();
            divRt.anchorMin = new Vector2(0.5f, 0.5f);
            divRt.anchorMax = new Vector2(0.5f, 0.5f);
            divRt.anchoredPosition = new Vector2(0f, 126f);
            divRt.sizeDelta = new Vector2(560f, 3f);
            Image divImg = div.AddComponent<Image>();
            divImg.color = new Color(0.55f, 0.38f, 0.24f, 0.65f);

            storyBodyText = CreateText(paperObj.transform, "StoryBody", activeFont, 23, TextAlignmentOptions.TopLeft,
                inkDark, new Vector2(0f, 24f), new Vector2(560f, 180f));
            storyBodyText.textWrappingMode = TextWrappingModes.Normal;

            // Challenge rules box
            GameObject rulesBox = new GameObject("ChallengeBox");
            rulesBox.transform.SetParent(paperObj.transform, false);
            RectTransform rulesRt = rulesBox.AddComponent<RectTransform>();
            rulesRt.anchorMin = new Vector2(0.5f, 0.5f);
            rulesRt.anchorMax = new Vector2(0.5f, 0.5f);
            rulesRt.anchoredPosition = new Vector2(0f, -104f);
            rulesRt.sizeDelta = new Vector2(560f, 76f);
            Image rulesImg = rulesBox.AddComponent<Image>();
            rulesImg.color = new Color(0.84f, 0.75f, 0.60f, 0.9f);

            challengeInfoText = CreateText(rulesBox.transform, "ChallengeInfo", activeFont, 20, TextAlignmentOptions.Center,
                inkSubtle, Vector2.zero, new Vector2(540f, 68f));
            challengeInfoText.textWrappingMode = TextWrappingModes.Normal;
            challengeInfoText.enableAutoSizing = true;
            challengeInfoText.fontSizeMin = 15;
            challengeInfoText.fontSizeMax = 20;

            // Buttons row
            rollButton = CreateButton(paperObj.transform, "RollDiceButton", activeFont,
                "[Space] TUNG XÚC XẮC", new Color(0.68f, 0.12f, 0.18f, 1f), Color.white,
                new Vector2(-100f, -182f), new Vector2(260f, 48f));
            rollButton.onClick.AddListener(HandleConfirmRoll);

            cancelButton = CreateButton(paperObj.transform, "CancelButton", activeFont,
                "[Esc] ĐỂ SAU", new Color(0.32f, 0.25f, 0.20f, 1f), new Color(0.95f, 0.90f, 0.80f),
                new Vector2(165f, -182f), new Vector2(170f, 48f));
            cancelButton.onClick.AddListener(Hide);

            overlayRoot.SetActive(false);
        }

        private void Update()
        {
            if (!isShowing)
                return;

            if (Application.isPlaying && openedFrame == Time.frameCount)
                return;

            if (Keyboard.current == null)
                return;

            if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)
            {
                HandleConfirmRoll();
            }
            else if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                Hide();
            }
        }

        public void Show(RoomEventDefinition def, int diceCount, Action confirmCallback)
        {
            if (overlayRoot == null || def == null)
            {
                confirmCallback?.Invoke();
                return;
            }

            onConfirmRoll = confirmCallback;
            string statVn = VietnameseLocalization.GetStatDisplayName(def.rollStat);
            string rewardStatVn = VietnameseLocalization.GetStatDisplayName(def.highRewardStat);
            string penaltyStatVn = VietnameseLocalization.GetStatDisplayName(def.lowPenaltyStat);

            roomHeaderText.text = $"THƯ SỰ KIỆN PHÒNG — {def.roomDisplayNameVn.ToUpperInvariant()}";
            eventTitleText.text = def.eventTitleVn;
            storyBodyText.text = def.storyTextVn;
            challengeInfoText.text =
                $"Thử thách {statVn}: Tung {diceCount} xúc xắc (mặt 0 / 1 / 2)\n" +
                $"Cao (>= 3): +{def.highRewardDelta} {rewardStatVn}   |   TB (= 2): Không đổi   |   Thấp (<= 1): {def.lowPenaltyDelta} {penaltyStatVn}";

            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
            isShowing = true;
            openedFrame = Time.frameCount;
            ModalInputLock.Acquire(ModalInputLock.RoomEventLetter);
        }

        public void Hide()
        {
            isShowing = false;
            onConfirmRoll = null;
            if (overlayRoot != null)
                overlayRoot.SetActive(false);
            ModalInputLock.Release(ModalInputLock.RoomEventLetter);
        }

        private void HandleConfirmRoll()
        {
            Action cb = onConfirmRoll;
            Hide();
            cb?.Invoke();
        }

        private static TMP_Text CreateText(
            Transform parent, string name, TMP_FontAsset font, float size,
            TextAlignmentOptions align, Color color, Vector2 pos, Vector2 sizeDelta)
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

            Image img = go.AddComponent<Image>();
            img.color = bgCol;
            Button btn = go.AddComponent<Button>();

            TMP_Text txt = CreateText(go.transform, "Label", font, 22, TextAlignmentOptions.Center,
                textCol, Vector2.zero, sizeDelta);
            txt.text = label;
            return btn;
        }
    }
}
