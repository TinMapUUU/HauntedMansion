using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HauntedMansion.Audio;

namespace HauntedMansion.UI
{
    /// <summary>
    /// Pre-Game Screen "LUẬT CHƠI & ĐIỀU KHIỂN" Modal:
    /// Concise Vietnamese guide covering the 2 game phases, [0,0,0,1,1,2] dice system, and keyboard controls.
    /// </summary>
    public class RulesGuideModalView : MonoBehaviour
    {
        private GameObject overlayRoot;
        private Action onClosed;

        public bool IsShowing => overlayRoot != null && overlayRoot.activeSelf;

        public void Initialize(Transform parent, TMP_FontAsset font, Action closedCallback = null)
        {
            onClosed = closedCallback;
            if (overlayRoot != null)
                return;

            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            overlayRoot = new GameObject("RulesGuide_Overlay");
            overlayRoot.transform.SetParent(parent, false);
            RectTransform ovRt = overlayRoot.AddComponent<RectTransform>();
            ovRt.anchorMin = Vector2.zero;
            ovRt.anchorMax = Vector2.one;
            ovRt.offsetMin = Vector2.zero;
            ovRt.offsetMax = Vector2.zero;
            overlayRoot.AddComponent<Image>().color = new Color(0.02f, 0.02f, 0.04f, 0.88f);

            GameObject frame = new GameObject("Frame");
            frame.transform.SetParent(overlayRoot.transform, false);
            RectTransform frRt = frame.AddComponent<RectTransform>();
            frRt.anchorMin = new Vector2(0.5f, 0.5f);
            frRt.anchorMax = new Vector2(0.5f, 0.5f);
            frRt.sizeDelta = new Vector2(980f, 660f);
            frame.AddComponent<Image>().color = new Color(0.76f, 0.56f, 0.24f, 1f);

            GameObject card = new GameObject("Card");
            card.transform.SetParent(frame.transform, false);
            RectTransform cRt = card.AddComponent<RectTransform>();
            cRt.anchorMin = Vector2.zero;
            cRt.anchorMax = Vector2.one;
            cRt.offsetMin = new Vector2(5f, 5f);
            cRt.offsetMax = new Vector2(-5f, -5f);
            card.AddComponent<Image>().color = new Color(0.07f, 0.07f, 0.12f, 0.98f);

            CreateText(card.transform, "Title", activeFont, 34, new Color(0.96f, 0.84f, 0.45f),
                new Vector2(0f, 286f), new Vector2(900f, 44f), TextAlignmentOptions.Center).text = "LUẬT CHƠI & PHÍM ĐIỀU KHIỂN";

            // Section 1: 2 Phases
            CreateSectionBox(card.transform, activeFont, "PhasesBox",
                new Vector2(0f, 174f), new Vector2(910f, 152f),
                "1. HAI GIAI ĐOẠN CỦA DINH THỰ BLACKFORD",
                "• PHA 1 — KHÁM PHÁ: Bước qua cửa để rút & đặt phòng mới (xoay [R], xác nhận [Enter]). Mở rương nhặt trang bị, giải quyết Thư Sự Kiện, giữ Sức Mạnh / Tinh Thần / Tốc Độ không rơi về 0!\n" +
                "• PHA 2 — ÁM ẢNH (HAUNT): Khi tích lũy đủ điềm gở hoặc mở đủ 11/11 phòng, Boss sẽ thức tỉnh! Giao tranh theo lượt: lần theo manh mối và hạ Boss bằng điểm yếu riêng của từng kịch bản (luật thắng của Boss là BÍ MẬT cho đến khi bạn chiến thắng!).");

            // Section 2: Dice System with 3/4 isometric icons
            GameObject diceBox = CreateSectionBox(card.transform, activeFont, "DiceBox",
                new Vector2(0f, 24f), new Vector2(910f, 124f),
                "2. HỆ XÚC XẮC ĐẶC BIỆT [ 0, 0, 0, 1, 1, 2 ]",
                "• Mọi phép thử & giao tranh dùng xúc xắc 6 mặt đặc thù: ba mặt 0, hai mặt 1, một mặt 2.\n" +
                "• Giữ [Space] hoặc [Chuột Trái] để lắc nạp lực, thả ra để tung lên bệ đá!");

            for (int f = 0; f < 3; f++)
            {
                Sprite dieSpr = PixelArtUIGenerator.GetIsoDieFaceSprite(f);
                if (dieSpr != null)
                {
                    GameObject dObj = new GameObject($"DieIcon_{f}");
                    dObj.transform.SetParent(diceBox.transform, false);
                    RectTransform dRt = dObj.AddComponent<RectTransform>();
                    dRt.anchorMin = new Vector2(0.5f, 0.5f);
                    dRt.anchorMax = new Vector2(0.5f, 0.5f);
                    dRt.anchoredPosition = new Vector2(290f + f * 58f, -14f);
                    dRt.sizeDelta = new Vector2(46f, 46f);
                    Image dImg = dObj.AddComponent<Image>();
                    dImg.sprite = dieSpr;
                    dImg.preserveAspect = true;
                    dImg.raycastTarget = false;
                }
            }

            // Section 3: Controls Table
            CreateSectionBox(card.transform, activeFont, "ControlsBox",
                new Vector2(0f, -138f), new Vector2(910f, 168f),
                "3. BẢNG PHÍM ĐIỀU KHIỂN NHANH",
                "• [W A S D] / [Mũi Tên] : Di chuyển Thám Tử giữa các phòng đã nối cửa.\n" +
                "• [E] : Mở cửa đặt phòng mới / Mở rương / Kéo cần gạt / Làm nghi thức / Bắn Quái.\n" +
                "• [R] / [Enter] : Xoay hướng phòng mới 90° và xác nhận đặt phòng.\n" +
                "• [Space] : Lắc & Tung xúc xắc / Kết thúc lượt Thám Tử trong Pha Ám Ảnh.\n" +
                "• [Tab] hoặc [Q] : Mở Sổ Nhiệm Vụ & Hồ Sơ Cốt Truyện   |   [M] : Bản đồ mở rộng   |   [Esc] : Hủy / Tạm dừng.");

            Button closeBtn = CreateButton(card.transform, "CloseBtn", activeFont, "ĐÃ HIỂU — ĐÓNG",
                new Color(0.56f, 0.14f, 0.18f, 1f), Color.white,
                new Vector2(0f, -268f), new Vector2(260f, 50f));
            closeBtn.onClick.AddListener(Hide);

            overlayRoot.SetActive(false);
        }

        public void Show()
        {
            if (overlayRoot == null)
                return;
            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
        }

        public void Hide()
        {
            if (overlayRoot != null)
                overlayRoot.SetActive(false);
            if (Application.isPlaying)
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
            onClosed?.Invoke();
        }

        public void HideSilent()
        {
            if (overlayRoot != null)
                overlayRoot.SetActive(false);
        }

        private static GameObject CreateSectionBox(
            Transform parent, TMP_FontAsset font, string name,
            Vector2 pos, Vector2 size, string title, string body)
        {
            GameObject box = new GameObject(name);
            box.transform.SetParent(parent, false);
            RectTransform rt = box.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            box.AddComponent<Image>().color = new Color(0.12f, 0.11f, 0.19f, 0.96f);

            TMP_Text t = CreateText(box.transform, "Header", font, 23, new Color(0.98f, 0.84f, 0.42f),
                new Vector2(0f, size.y * 0.5f - 20f), new Vector2(size.x - 28f, 28f), TextAlignmentOptions.Left);
            t.text = title;

            TMP_Text b = CreateText(box.transform, "Body", font, 20, new Color(0.88f, 0.90f, 0.96f),
                new Vector2(0f, -14f), new Vector2(size.x - 28f, size.y - 40f), TextAlignmentOptions.TopLeft);
            b.textWrappingMode = TextWrappingModes.Normal;
            b.enableAutoSizing = true;
            b.fontSizeMin = 16;
            b.fontSizeMax = 20;
            b.text = body;
            return box;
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
            CreateText(go.transform, "Label", font, 23, txtCol, Vector2.zero, new Vector2(size.x - 14f, size.y - 6f), TextAlignmentOptions.Center).text = label;
            return btn;
        }
    }
}
