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
    /// Boss-Specific Victory Artwork Modal (enlarged 920x680):
    /// - Maniac Victory: Dedicated Crimson-Brass panel with Shattered Wine Cellar Chandelier pixel art,
    ///   "VỤ ÁN KHÉP LẠI" stamp, epilogue, AND unlocked Secret Boss Win-Condition Dossier!
    /// - Ghost Victory: Dedicated Arcane Violet-Moonlight panel with Sealed Void Portal pixel art,
    ///   "TRỪ TÀ HOÀN TẤT" stamp, epilogue, AND unlocked Secret Boss Win-Condition Dossier!
    /// - STRICT SECRET RULE: On Game Over (Loss) and during gameplay, the Boss Win-Condition Dossier
    ///   and Boss Victory panels are STRICTLY HIDDEN — revealed ONLY when Player WINS!
    /// </summary>
    public class VictoryBossModalView : MonoBehaviour
    {
        public const string SecretDossierHeader = "HỒ SƠ BÍ MẬT ĐÃ GIẢI MÃ — ĐIỀU KIỆN THẮNG CỦA BOSS";

        public const string ManiacSecretWinConditionText =
            "• Điều kiện thắng của Kẻ Sát Nhân: Kéo bất kỳ chỉ số nào của Thám Tử về 0 (Sức Mạnh 5, di chuyển 3 xúc xắc, miễn nhiễm đạn).\n" +
            "• Kỹ năng ẩn: Đòn thắng chênh >= 2 đánh rơi 1 trang bị sang phòng khác; mỗi 2 lượt kích hoạt 'Sát Khí Gầm Rú' gây hoảng loạn (-1 bước đi).";

        public const string GhostSecretWinConditionText =
            "• Điều kiện thắng của Ác Linh: Gom đủ 5/5 Sức Mạnh Linh Hồn hoặc kéo Tinh Thần bạn về 0 (Sức Mạnh Tinh Thần 4, di chuyển 3 xúc xắc).\n" +
            "• Kỹ năng ẩn: Tái sinh Tay Sai mỗi 2 lượt (hiến tế khi bạn cầm >= 2 đồ rương), hút +1 Linh Hồn khi tập kích thắng và 'Tắt Lửa' thu hẹp đèn pin.";

        private GameObject maniacVictoryPanel;
        private TMP_Text maniacReasonText;
        private TMP_Text maniacSummaryText;
        private TMP_Text maniacBossDossierText;
        private Image maniacArtImage;
        private Button maniacPlayAgainBtn;

        private GameObject ghostVictoryPanel;
        private TMP_Text ghostReasonText;
        private TMP_Text ghostSummaryText;
        private TMP_Text ghostBossDossierText;
        private Image ghostArtImage;
        private Button ghostPlayAgainBtn;

        public GameObject ManiacVictoryPanel => maniacVictoryPanel;
        public GameObject GhostVictoryPanel => ghostVictoryPanel;
        public bool IsManiacVictoryVisible => maniacVictoryPanel != null && maniacVictoryPanel.activeSelf;
        public bool IsGhostVictoryVisible => ghostVictoryPanel != null && ghostVictoryPanel.activeSelf;
        public bool IsAnyBossVictoryVisible => IsManiacVictoryVisible || IsGhostVictoryVisible;
        public Sprite ManiacArtworkSprite => maniacArtImage != null ? maniacArtImage.sprite : null;
        public Sprite GhostArtworkSprite => ghostArtImage != null ? ghostArtImage.sprite : null;
        public string ManiacDisplayedDossierText => maniacBossDossierText != null ? maniacBossDossierText.text : "";
        public string GhostDisplayedDossierText => ghostBossDossierText != null ? ghostBossDossierText.text : "";
        public string ActiveDisplayedDossierText =>
            IsGhostVictoryVisible ? GhostDisplayedDossierText :
            (IsManiacVictoryVisible ? ManiacDisplayedDossierText : "");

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
                dossierBgColor: new Color(0.14f, 0.03f, 0.05f, 0.96f),
                headerTitle: "CHIẾN THẮNG — KẺ SÁT NHÂN BỊ HẠ GỤC",
                stampLabel: "HỒ SƠ MẬT: VỤ ÁN KHÉP LẠI",
                artworkSprite: PixelArtUIGenerator.GetManiacVictoryArtworkSprite(),
                epilogueText: "Chiếc đèn chùm sắt ngàn cân đổ sập giữa Hầm Rượu đã chấm dứt cơn ác mộng đẫm máu của gia tộc Blackford.",
                bossDossierBody: $"{SecretDossierHeader}\n{ManiacSecretWinConditionText}",
                out maniacArtImage,
                out maniacReasonText,
                out maniacBossDossierText,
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
                dossierBgColor: new Color(0.06f, 0.03f, 0.14f, 0.96f),
                headerTitle: "CHIẾN THẮNG — ÁC LINH BỊ PHONG ẤN",
                stampLabel: "BÍ TÍCH HOÀN TẤT: TRỪ TÀ THÀNH CÔNG",
                artworkSprite: PixelArtUIGenerator.GetGhostVictoryArtworkSprite(),
                epilogueText: "Ánh sáng tím từ Cổng Hư Không và làn khói đạn muối đã xé tan lời nguyền trăm năm, trả lại sự tĩnh lặng cho dinh thự.",
                bossDossierBody: $"{SecretDossierHeader}\n{GhostSecretWinConditionText}",
                out ghostArtImage,
                out ghostReasonText,
                out ghostBossDossierText,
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
            Color dossierBgColor,
            string headerTitle,
            string stampLabel,
            Sprite artworkSprite,
            string epilogueText,
            string bossDossierBody,
            out Image artImg,
            out TMP_Text reasonTxt,
            out TMP_Text dossierTxt,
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
            overlay.AddComponent<Image>().color = new Color(0.02f, 0.01f, 0.04f, 0.86f);

            // Outer frame (enlarged 920x680)
            GameObject frame = new GameObject("Frame");
            frame.transform.SetParent(overlay.transform, false);
            RectTransform frRt = frame.AddComponent<RectTransform>();
            frRt.anchorMin = new Vector2(0.5f, 0.5f);
            frRt.anchorMax = new Vector2(0.5f, 0.5f);
            frRt.sizeDelta = new Vector2(920f, 680f);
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
            stRt.sizeDelta = new Vector2(520f, 36f);
            stamp.AddComponent<Image>().color = stampBgColor;
            CreateText(stamp.transform, "StampText", font, 22, Color.white, Vector2.zero, new Vector2(500f, 32f)).text = stampLabel;

            // Header
            CreateText(card.transform, "HeaderText", font, 34, frameColor,
                new Vector2(0f, 256f), new Vector2(860f, 44f)).text = headerTitle;

            // Dedicated Boss Pixel-Art Illustration
            GameObject artObj = new GameObject("BossVictoryArtwork");
            artObj.transform.SetParent(card.transform, false);
            RectTransform artRt = artObj.AddComponent<RectTransform>();
            artRt.anchorMin = new Vector2(0.5f, 0.5f);
            artRt.anchorMax = new Vector2(0.5f, 0.5f);
            artRt.anchoredPosition = new Vector2(0f, 134f);
            artRt.sizeDelta = new Vector2(360f, 196f);
            artImg = artObj.AddComponent<Image>();
            artImg.sprite = artworkSprite;
            artImg.preserveAspect = true;
            artImg.raycastTarget = false;

            // Victory Reason & Epilogue
            reasonTxt = CreateText(card.transform, "ReasonText", font, 24, new Color(1f, 0.95f, 0.80f),
                new Vector2(0f, 8f), new Vector2(840f, 46f));
            reasonTxt.textWrappingMode = TextWrappingModes.Normal;
            reasonTxt.enableAutoSizing = true;
            reasonTxt.fontSizeMin = 18;
            reasonTxt.fontSizeMax = 24;

            TMP_Text epilogue = CreateText(card.transform, "EpilogueText", font, 21, new Color(0.86f, 0.88f, 0.94f),
                new Vector2(0f, -38f), new Vector2(840f, 42f));
            epilogue.textWrappingMode = TextWrappingModes.Normal;
            epilogue.text = epilogueText;

            // Secret Boss Win-Condition Dossier Box (UNLOCKED ONLY ON VICTORY!)
            GameObject dossierFrame = new GameObject("BossWinConditionDossierFrame");
            dossierFrame.transform.SetParent(card.transform, false);
            RectTransform dfRt = dossierFrame.AddComponent<RectTransform>();
            dfRt.anchorMin = new Vector2(0.5f, 0.5f);
            dfRt.anchorMax = new Vector2(0.5f, 0.5f);
            dfRt.anchoredPosition = new Vector2(0f, -138f);
            dfRt.sizeDelta = new Vector2(850f, 146f);
            dossierFrame.AddComponent<Image>().color = frameColor;

            GameObject dossierInner = new GameObject("BossWinConditionDossierInner");
            dossierInner.transform.SetParent(dossierFrame.transform, false);
            RectTransform diRt = dossierInner.AddComponent<RectTransform>();
            diRt.anchorMin = Vector2.zero;
            diRt.anchorMax = Vector2.one;
            diRt.offsetMin = new Vector2(3f, 3f);
            diRt.offsetMax = new Vector2(-3f, -3f);
            dossierInner.AddComponent<Image>().color = dossierBgColor;

            dossierTxt = CreateText(dossierInner.transform, "BossWinConditionText", font, 21, new Color(1.0f, 0.93f, 0.72f),
                Vector2.zero, new Vector2(816f, 132f));
            dossierTxt.alignment = TextAlignmentOptions.TopLeft;
            dossierTxt.textWrappingMode = TextWrappingModes.Normal;
            dossierTxt.enableAutoSizing = true;
            dossierTxt.fontSizeMin = 16;
            dossierTxt.fontSizeMax = 21;
            dossierTxt.text = bossDossierBody;

            summaryTxt = CreateText(card.transform, "SummaryText", font, 20, new Color(0.78f, 0.84f, 0.92f),
                new Vector2(0f, -234f), new Vector2(840f, 44f));
            summaryTxt.textWrappingMode = TextWrappingModes.Normal;

            // Play Again Button
            GameObject btnObj = new GameObject("PlayAgainBtn");
            btnObj.transform.SetParent(card.transform, false);
            RectTransform btnRt = btnObj.AddComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.5f, 0.5f);
            btnRt.anchorMax = new Vector2(0.5f, 0.5f);
            btnRt.anchoredPosition = new Vector2(0f, -292f);
            btnRt.sizeDelta = new Vector2(280f, 50f);
            btnObj.AddComponent<Image>().color = stampBgColor;
            playAgainBtn = btnObj.AddComponent<Button>();
            CreateText(btnObj.transform, "Label", font, 26, Color.white, Vector2.zero, new Vector2(268f, 44f)).text = "CHƠI LẠI TỪ ĐẦU";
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
