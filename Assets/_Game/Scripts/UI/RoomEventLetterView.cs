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
        private TMP_Text rollButtonLabel;
        private Button cancelButton;

        private Action onConfirmRoll;
        private bool isShowing = false;
        private bool isMandatoryAmbush = false;
        private int openedFrame = -1;

        public bool IsShowing => isShowing && overlayRoot != null && overlayRoot.activeSelf;
        public string DisplayedEventTitle => eventTitleText != null ? eventTitleText.text : "";
        public string DisplayedChallengeInfo => challengeInfoText != null ? challengeInfoText.text : "";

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
            dim.color = new Color(0.03f, 0.02f, 0.05f, 0.78f);

            // Outer sepia parchment border (enlarged 820x600 for crisp Vietnamese readability)
            GameObject borderObj = new GameObject("ParchmentFrame");
            borderObj.transform.SetParent(overlayRoot.transform, false);
            RectTransform borderRt = borderObj.AddComponent<RectTransform>();
            borderRt.anchorMin = new Vector2(0.5f, 0.5f);
            borderRt.anchorMax = new Vector2(0.5f, 0.5f);
            borderRt.sizeDelta = new Vector2(820f, 600f);
            Image borderImg = borderObj.AddComponent<Image>();
            borderImg.color = new Color(0.42f, 0.28f, 0.17f, 1f); // Burnt sepia

            // Inner aged parchment paper
            GameObject paperObj = new GameObject("ParchmentPaper");
            paperObj.transform.SetParent(borderObj.transform, false);
            RectTransform paperRt = paperObj.AddComponent<RectTransform>();
            paperRt.anchorMin = Vector2.zero;
            paperRt.anchorMax = Vector2.one;
            paperRt.offsetMin = new Vector2(12f, 12f);
            paperRt.offsetMax = new Vector2(-12f, -12f);
            Image paperImg = paperObj.AddComponent<Image>();
            paperImg.color = new Color(0.94f, 0.87f, 0.75f, 1f); // Aged cream parchment #F0DEC0

            // Crimson Wax Seal pinned at top-right corner of the parchment
            GameObject sealObj = new GameObject("RedWaxSeal");
            sealObj.transform.SetParent(paperObj.transform, false);
            RectTransform sealRt = sealObj.AddComponent<RectTransform>();
            sealRt.anchorMin = new Vector2(1f, 1f);
            sealRt.anchorMax = new Vector2(1f, 1f);
            sealRt.pivot = new Vector2(1f, 1f);
            sealRt.anchoredPosition = new Vector2(-18f, -16f);
            sealRt.sizeDelta = new Vector2(80f, 80f);
            Image sealImg = sealObj.AddComponent<Image>();
            sealImg.sprite = PixelArtUIGenerator.GetRedWaxSealSprite();
            sealImg.raycastTarget = false;

            Color inkDark = new Color(0.18f, 0.11f, 0.08f, 1f);
            Color inkCrimson = new Color(0.58f, 0.10f, 0.14f, 1f);
            Color inkSubtle = new Color(0.36f, 0.24f, 0.16f, 1f);

            roomHeaderText = CreateText(paperObj.transform, "RoomHeader", activeFont, 26, TextAlignmentOptions.Left,
                inkCrimson, new Vector2(-50f, 238f), new Vector2(630f, 34f));

            eventTitleText = CreateText(paperObj.transform, "EventTitle", activeFont, 34, TextAlignmentOptions.Left,
                inkDark, new Vector2(-50f, 196f), new Vector2(630f, 44f));
            eventTitleText.enableAutoSizing = true;
            eventTitleText.fontSizeMin = 24;
            eventTitleText.fontSizeMax = 34;

            // Decorative divider line
            GameObject div = new GameObject("Divider");
            div.transform.SetParent(paperObj.transform, false);
            RectTransform divRt = div.AddComponent<RectTransform>();
            divRt.anchorMin = new Vector2(0.5f, 0.5f);
            divRt.anchorMax = new Vector2(0.5f, 0.5f);
            divRt.anchoredPosition = new Vector2(0f, 162f);
            divRt.sizeDelta = new Vector2(730f, 3f);
            Image divImg = div.AddComponent<Image>();
            divImg.color = new Color(0.55f, 0.38f, 0.24f, 0.65f);

            storyBodyText = CreateText(paperObj.transform, "StoryBody", activeFont, 28, TextAlignmentOptions.TopLeft,
                inkDark, new Vector2(0f, 32f), new Vector2(730f, 230f));
            storyBodyText.textWrappingMode = TextWrappingModes.Normal;
            storyBodyText.enableAutoSizing = true;
            storyBodyText.fontSizeMin = 22;
            storyBodyText.fontSizeMax = 28;

            // Challenge rules box
            GameObject rulesBox = new GameObject("ChallengeBox");
            rulesBox.transform.SetParent(paperObj.transform, false);
            RectTransform rulesRt = rulesBox.AddComponent<RectTransform>();
            rulesRt.anchorMin = new Vector2(0.5f, 0.5f);
            rulesRt.anchorMax = new Vector2(0.5f, 0.5f);
            rulesRt.anchoredPosition = new Vector2(0f, -132f);
            rulesRt.sizeDelta = new Vector2(730f, 94f);
            Image rulesImg = rulesBox.AddComponent<Image>();
            rulesImg.color = new Color(0.84f, 0.75f, 0.60f, 0.92f);

            challengeInfoText = CreateText(rulesBox.transform, "ChallengeInfo", activeFont, 26, TextAlignmentOptions.Center,
                inkSubtle, Vector2.zero, new Vector2(706f, 84f));
            challengeInfoText.textWrappingMode = TextWrappingModes.Normal;
            challengeInfoText.enableAutoSizing = true;
            challengeInfoText.fontSizeMin = 20;
            challengeInfoText.fontSizeMax = 26;

            // Buttons row
            rollButton = CreateButton(paperObj.transform, "RollDiceButton", activeFont,
                "[Space] TUNG XÚC XẮC", new Color(0.68f, 0.12f, 0.18f, 1f), Color.white,
                new Vector2(-120f, -228f), new Vector2(310f, 56f));
            rollButtonLabel = rollButton.GetComponentInChildren<TMP_Text>();
            rollButton.onClick.AddListener(HandleConfirmRoll);

            cancelButton = CreateButton(paperObj.transform, "CancelButton", activeFont,
                "[Esc] ĐỂ SAU", new Color(0.32f, 0.25f, 0.20f, 1f), new Color(0.95f, 0.90f, 0.80f),
                new Vector2(200f, -228f), new Vector2(210f, 56f));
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
            else if (!isMandatoryAmbush && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                ModalInputLock.MarkEscapeConsumedThisFrame();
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

            isMandatoryAmbush = false;
            if (cancelButton != null) cancelButton.gameObject.SetActive(true);
            if (rollButton != null) rollButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(-120f, -228f);
            if (rollButtonLabel != null) rollButtonLabel.text = "[Space] TUNG XÚC XẮC";

            onConfirmRoll = confirmCallback;
            string statVn = VietnameseLocalization.GetStatDisplayName(def.rollStat);
            string rewardStatVn = VietnameseLocalization.GetStatDisplayName(def.highRewardStat);
            string penaltyStatVn = VietnameseLocalization.GetStatDisplayName(def.lowPenaltyStat);

            roomHeaderText.text = $"THƯ SỰ KIỆN PHÒNG — {def.roomDisplayNameVn.ToUpperInvariant()}";
            eventTitleText.text = def.eventTitleVn;
            storyBodyText.text = def.storyTextVn;
            challengeInfoText.text =
                $"Thử thách {statVn}: Tung {diceCount} xúc xắc (0 ×3 | 1 ×2 | 2 ×1)\n" +
                $"Cao (>= {RoomEventCatalog.HighTierMinRoll}): +{def.highRewardDelta} {rewardStatVn}   |   TB (= {RoomEventCatalog.MidTierRoll}): Không đổi   |   Thấp (<= {RoomEventCatalog.LowTierMaxRoll}): {def.lowPenaltyDelta} {penaltyStatVn}";

            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
            isShowing = true;
            openedFrame = Time.frameCount;
            ModalInputLock.Acquire(ModalInputLock.RoomEventLetter);
            if (Application.isPlaying)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Event_LetterOpen);
        }

        public void ShowAmbushCard(RandomMansionCardDefinition def, int diceCount, Action onRollConfirmed)
        {
            if (overlayRoot == null)
            {
                onRollConfirmed?.Invoke();
                return;
            }

            isMandatoryAmbush = true;
            if (cancelButton != null) cancelButton.gameObject.SetActive(false);
            if (rollButton != null) rollButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -228f);
            if (rollButtonLabel != null) rollButtonLabel.text = "[Space] ĐỐI PHÓ NGAY!";

            onConfirmRoll = onRollConfirmed;
            string challengeLine = def.cardId switch
            {
                RandomMansionCardId.ShadowHand =>
                    "Thử thách Sức Mạnh (Không xúc xắc): Bấm liên tục [Space / E] trong 3.8 giây để giật lại túi đồ!",
                RandomMansionCardId.SwallowingDarkness =>
                    "Thử thách Tinh Thần (Không xúc xắc): Nhấn [Space / E] đúng vùng vàng trên thanh sáng 2 lần!",
                RandomMansionCardId.CryptScream =>
                    "Thử thách Tinh Thần (Không xúc xắc): Nhấn đúng chuỗi 3 phím định tâm [W / A / S / D]!",
                RandomMansionCardId.RottenFloorboards =>
                    "Thử thách Tốc Độ (Không xúc xắc): Chọn nhanh tấm ván chắc màu xanh [1 / 2 / 3]!",
                _ => "Thử thách phản xạ nhanh (Không xúc xắc)!"
            };

            roomHeaderText.text = "THẺ SỰ KIỆN BẤT NGỜ — PHẢI ĐỐI PHÓ NGAY!";
            eventTitleText.text = def.titleVn;
            storyBodyText.text = def.storyVn;
            challengeInfoText.text =
                $"{challengeLine}\nĐạt: Thoát nạn   |   Trượt: {def.failSummaryVn}";

            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
            isShowing = true;
            openedFrame = Time.frameCount;
            ModalInputLock.Acquire(ModalInputLock.RoomEventLetter);
            if (Application.isPlaying)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Boss_Ambush);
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

            TMP_Text txt = CreateText(go.transform, "Label", font, 26, TextAlignmentOptions.Center,
                textCol, Vector2.zero, sizeDelta);
            txt.text = label;
            return btn;
        }
    }
}
