using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HauntedMansion.Core;
using HauntedMansion.Events;
using HauntedMansion.Player;

namespace HauntedMansion.UI
{
    /// <summary>
    /// Boss-Specific Victory Artwork Modal:
    /// - Maniac Victory: Dedicated Crimson-Brass panel with Shattered Wine Cellar Chandelier pixel art,
    ///   "VỤ ÁN KHÉP LẠI" stamp, Maniac epilogue & run summary.
    /// - Ghost Victory: Dedicated Arcane Violet-Moonlight panel with Sealed Void Portal pixel art,
    ///   "TRỪ TÀ HOÀN TẤT" stamp, Ghost epilogue & run summary.
    /// - On Game Over (Loss): STRICTLY HIDDEN — neither Boss Victory artwork panel is ever shown!
    /// </summary>
    public class VictoryBossModalView : MonoBehaviour
    {
        private GameObject maniacVictoryPanel;
        private TMP_Text maniacReasonText;
        private TMP_Text maniacSummaryText;
        private Image maniacArtImage;
        private Button maniacPlayAgainBtn;

        private GameObject ghostVictoryPanel;
        private TMP_Text ghostReasonText;
        private TMP_Text ghostSummaryText;
        private Image ghostArtImage;
        private Button ghostPlayAgainBtn;

        public GameObject ManiacVictoryPanel => maniacVictoryPanel;
        public GameObject GhostVictoryPanel => ghostVictoryPanel;
        public bool IsManiacVictoryVisible => maniacVictoryPanel != null && maniacVictoryPanel.activeSelf;
        public bool IsGhostVictoryVisible => ghostVictoryPanel != null && ghostVictoryPanel.activeSelf;
        public bool IsAnyBossVictoryVisible => IsManiacVictoryVisible || IsGhostVictoryVisible;
        public Sprite ManiacArtworkSprite => maniacArtImage != null ? maniacArtImage.sprite : null;
        public Sprite GhostArtworkSprite => ghostArtImage != null ? ghostArtImage.sprite : null;

        public void Initialize(Transform canvasParent, TMP_FontAsset font, Action onPlayAgain)
        {
            if (maniacVictoryPanel != null && ghostVictoryPanel != null)
                return;

            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            // 1. Maniac Victory Panel (Crimson & Aged Brass theme)
            maniacVictoryPanel = BuildBossVictoryPanel(
                canvasParent,
                "VictoryPanel_ManiacBoss",
                activeFont,
                frameColor: new Color(0.76f, 0.56f, 0.24f, 1f),
                bgColor: new Color(0.22f, 0.05f, 0.08f, 0.96f),
                stampBgColor: new Color(0.68f, 0.12f, 0.18f, 1f),
                headerTitle: "CHIẾN THẮNG — KẺ SÁT NHÂN BỊ HẠ GỤC",
                stampLabel: "HỒ SƠ MẬT: VỤ ÁN KHÉP LẠI",
                artworkSprite: PixelArtUIGenerator.GetManiacVictoryArtworkSprite(),
                epilogueText: "Chiếc đèn chùm sắt ngàn cân đổ sập giữa Hầm Rượu đã chấm dứt cơn ác mộng đẫm máu của gia tộc Blackford. Bạn bước ra khỏi cánh cửa dinh thự khi bình minh ló rạng.",
                out maniacArtImage,
                out maniacReasonText,
                out maniacSummaryText,
                out maniacPlayAgainBtn,
                onPlayAgain);

            // 2. Ghost Victory Panel (Arcane Violet & Moonlight Cyan theme)
            ghostVictoryPanel = BuildBossVictoryPanel(
                canvasParent,
                "VictoryPanel_GhostBoss",
                activeFont,
                frameColor: new Color(0.32f, 0.84f, 0.96f, 1f),
                bgColor: new Color(0.11f, 0.06f, 0.22f, 0.96f),
                stampBgColor: new Color(0.45f, 0.18f, 0.72f, 1f),
                headerTitle: "CHIẾN THẮNG — ÁC LINH BỊ PHONG ẤN",
                stampLabel: "BÍ TÍCH HOÀN TẤT: TRỪ TÀ THÀNH CÔNG",
                artworkSprite: PixelArtUIGenerator.GetGhostVictoryArtworkSprite(),
                epilogueText: "Ánh sáng tím từ Cổng Hư Không và làn khói đạn muối đã xé tan lời nguyền trăm năm. Những chiếc gương vỡ lắng xuống, trả lại sự tĩnh lặng vĩnh viễn cho dinh thự.",
                out ghostArtImage,
                out ghostReasonText,
                out ghostSummaryText,
                out ghostPlayAgainBtn,
                onPlayAgain);

            HideAll();
        }

        public void ShowForScenario(ScenarioType scenario, string victoryReason)
        {
            HideAll();

            string statsSummary = BuildRunStatsSummary();

            if (scenario == ScenarioType.Ghost)
            {
                if (ghostVictoryPanel != null)
                {
                    ghostReasonText.text = !string.IsNullOrEmpty(victoryReason)
                        ? victoryReason
                        : "Bạn đã phong ấn Ác Linh và giải thoát dinh thự!";
                    ghostSummaryText.text = statsSummary;
                    ghostVictoryPanel.SetActive(true);
                    ghostVictoryPanel.transform.SetAsLastSibling();
                }
            }
            else
            {
                // Maniac victory (also fallback if scenario wasn't explicitly set in a direct victory test)
                if (maniacVictoryPanel != null)
                {
                    maniacReasonText.text = !string.IsNullOrEmpty(victoryReason)
                        ? victoryReason
                        : "Bạn đã tiêu diệt Kẻ Sát Nhân và sống sót thoát khỏi dinh thự!";
                    maniacSummaryText.text = statsSummary;
                    maniacVictoryPanel.SetActive(true);
                    maniacVictoryPanel.transform.SetAsLastSibling();
                }
            }
        }

        public void HideAll()
        {
            if (maniacVictoryPanel != null) maniacVictoryPanel.SetActive(false);
            if (ghostVictoryPanel != null) ghostVictoryPanel.SetActive(false);
        }

        private static string BuildRunStatsSummary()
        {
            PlayerStats ps = FindAnyObjectByType<PlayerStats>();
            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            int turns = TurnManager.Instance != null ? TurnManager.Instance.TurnNumber : 0;
            int rooms = rpm != null ? rpm.PlacedRoomsCount : (MansionGraph.Instance != null ? MansionGraph.Instance.AllRooms.Count : 1);
            int eventsDone = RoomEventManager.Instance != null ? RoomEventManager.Instance.CompletedEventsCount : 0;
            string statsLine = ps != null
                ? $"Sức Mạnh: {ps.Might}  |  Tinh Thần: {ps.Sanity}  |  Tốc Độ: {ps.Speed}"
                : "";

            return $"Số lượt Ám Ảnh: {turns}  |  Phòng đã khám phá: {rooms}/11  |  Sự kiện hoàn thành: {eventsDone}/7\n{statsLine}";
        }

        private static GameObject BuildBossVictoryPanel(
            Transform parent,
            string name,
            TMP_FontAsset font,
            Color frameColor,
            Color bgColor,
            Color stampBgColor,
            string headerTitle,
            string stampLabel,
            Sprite artworkSprite,
            string epilogueText,
            out Image artImg,
            out TMP_Text reasonTxt,
            out TMP_Text summaryTxt,
            out Button playAgainBtn,
            Action onPlayAgain)
        {
            GameObject overlay = new GameObject(name);
            overlay.transform.SetParent(parent, false);
            RectTransform ovRt = overlay.AddComponent<RectTransform>();
            ovRt.anchorMin = Vector2.zero;
            ovRt.anchorMax = Vector2.one;
            ovRt.offsetMin = Vector2.zero;
            ovRt.offsetMax = Vector2.zero;
            overlay.AddComponent<Image>().color = new Color(0.02f, 0.01f, 0.04f, 0.84f);

            // Outer frame
            GameObject frame = new GameObject("Frame");
            frame.transform.SetParent(overlay.transform, false);
            RectTransform frRt = frame.AddComponent<RectTransform>();
            frRt.anchorMin = new Vector2(0.5f, 0.5f);
            frRt.anchorMax = new Vector2(0.5f, 0.5f);
            frRt.sizeDelta = new Vector2(720f, 540f);
            frame.AddComponent<Image>().color = frameColor;

            // Inner card
            GameObject card = new GameObject("Card");
            card.transform.SetParent(frame.transform, false);
            RectTransform cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = Vector2.zero;
            cardRt.anchorMax = Vector2.one;
            cardRt.offsetMin = new Vector2(6f, 6f);
            cardRt.offsetMax = new Vector2(-6f, -6f);
            card.AddComponent<Image>().color = bgColor;

            // Stamp ribbon at top
            GameObject stamp = new GameObject("BossStamp");
            stamp.transform.SetParent(card.transform, false);
            RectTransform stRt = stamp.AddComponent<RectTransform>();
            stRt.anchorMin = new Vector2(0.5f, 1f);
            stRt.anchorMax = new Vector2(0.5f, 1f);
            stRt.pivot = new Vector2(0.5f, 1f);
            stRt.anchoredPosition = new Vector2(0f, -14f);
            stRt.sizeDelta = new Vector2(420f, 32f);
            stamp.AddComponent<Image>().color = stampBgColor;
            CreateText(stamp.transform, "StampText", font, 19, Color.white, Vector2.zero, new Vector2(400f, 28f)).text = stampLabel;

            // Header
            CreateText(card.transform, "HeaderText", font, 30, frameColor,
                new Vector2(0f, 192f), new Vector2(660f, 40f)).text = headerTitle;

            // Dedicated Boss Pixel-Art Illustration
            GameObject artObj = new GameObject("BossVictoryArtwork");
            artObj.transform.SetParent(card.transform, false);
            RectTransform artRt = artObj.AddComponent<RectTransform>();
            artRt.anchorMin = new Vector2(0.5f, 0.5f);
            artRt.anchorMax = new Vector2(0.5f, 0.5f);
            artRt.anchoredPosition = new Vector2(0f, 66f);
            artRt.sizeDelta = new Vector2(384f, 216f);
            artImg = artObj.AddComponent<Image>();
            artImg.sprite = artworkSprite;
            artImg.preserveAspect = true;
            artImg.raycastTarget = false;

            // Victory Reason & Epilogue
            reasonTxt = CreateText(card.transform, "ReasonText", font, 21, new Color(1f, 0.95f, 0.80f),
                new Vector2(0f, -72f), new Vector2(650f, 52f));
            reasonTxt.textWrappingMode = TextWrappingModes.Normal;

            TMP_Text epilogue = CreateText(card.transform, "EpilogueText", font, 19, new Color(0.86f, 0.88f, 0.94f),
                new Vector2(0f, -126f), new Vector2(650f, 56f));
            epilogue.textWrappingMode = TextWrappingModes.Normal;
            epilogue.text = epilogueText;

            summaryTxt = CreateText(card.transform, "SummaryText", font, 18, new Color(0.75f, 0.82f, 0.90f),
                new Vector2(0f, -176f), new Vector2(650f, 42f));
            summaryTxt.textWrappingMode = TextWrappingModes.Normal;

            // Play Again Button
            GameObject btnObj = new GameObject("PlayAgainBtn");
            btnObj.transform.SetParent(card.transform, false);
            RectTransform btnRt = btnObj.AddComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.5f, 0.5f);
            btnRt.anchorMax = new Vector2(0.5f, 0.5f);
            btnRt.anchoredPosition = new Vector2(0f, -226f);
            btnRt.sizeDelta = new Vector2(240f, 44f);
            btnObj.AddComponent<Image>().color = stampBgColor;
            playAgainBtn = btnObj.AddComponent<Button>();
            CreateText(btnObj.transform, "Label", font, 23, Color.white, Vector2.zero, new Vector2(230f, 40f)).text = "CHƠI LẠI TỪ ĐẦU";
            if (onPlayAgain != null)
                playAgainBtn.onClick.AddListener(() => onPlayAgain());

            overlay.SetActive(false);
            return overlay;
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
    }
}
