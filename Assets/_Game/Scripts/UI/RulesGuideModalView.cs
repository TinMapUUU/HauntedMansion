using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HauntedMansion.Audio;

namespace HauntedMansion.UI
{
    // Modal hướng dẫn "LUẬT CHƠI & ĐIỀU KHIỂN" trước khi vào game:
    // Tóm tắt ngắn gọn bằng tiếng Việt về 2 giai đoạn chơi, hệ xúc xắc [0,0,0,1,1,2] và bảng phím điều khiển.
    public class RulesGuideModalView : MonoBehaviour
    {
        private GameObject overlayRoot; // GameObject nền phủ toàn màn hình của modal luật chơi
        private Action onClosed; // Callback được gọi lại sau khi người chơi đóng modal

        // Kiểm tra modal luật chơi hiện có đang mở trên màn hình hay không.
        public bool IsShowing => overlayRoot != null && overlayRoot.activeSelf;

        // Dựng toàn bộ cây UI modal luật chơi gồm 3 mục (giai đoạn, xúc xắc, điều khiển) và nút đóng.
        public void Initialize(Transform parent, TMP_FontAsset font, Action closedCallback = null)
        {
            // Lưu callback đóng modal để gọi khi người chơi bấm nút đóng.
            onClosed = closedCallback;
            // Nếu UI đã được dựng từ trước thì không tạo trùng lại.
            if (overlayRoot != null)
                return;

            // Ưu tiên font truyền vào; nếu null thì dùng font mặc định của TMP_Settings.
            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            // Tạo lớp nền mờ phủ kín toàn bộ canvas.
            overlayRoot = new GameObject("RulesGuide_Overlay");
            overlayRoot.transform.SetParent(parent, false);
            RectTransform ovRt = overlayRoot.AddComponent<RectTransform>();
            ovRt.anchorMin = Vector2.zero;
            ovRt.anchorMax = Vector2.one;
            ovRt.offsetMin = Vector2.zero;
            ovRt.offsetMax = Vector2.zero;
            overlayRoot.AddComponent<Image>().color = new Color(0.02f, 0.02f, 0.04f, 0.88f);

            // Tạo khung viền vàng kim căn giữa màn hình kích thước 980x660.
            GameObject frame = new GameObject("Frame");
            frame.transform.SetParent(overlayRoot.transform, false);
            RectTransform frRt = frame.AddComponent<RectTransform>();
            frRt.anchorMin = new Vector2(0.5f, 0.5f);
            frRt.anchorMax = new Vector2(0.5f, 0.5f);
            frRt.sizeDelta = new Vector2(980f, 660f);
            frame.AddComponent<Image>().color = new Color(0.76f, 0.56f, 0.24f, 1f);

            // Tạo tấm nền tối bên trong khung viền (thụt vào 5px mỗi cạnh để lộ đường viền).
            GameObject card = new GameObject("Card");
            card.transform.SetParent(frame.transform, false);
            RectTransform cRt = card.AddComponent<RectTransform>();
            cRt.anchorMin = Vector2.zero;
            cRt.anchorMax = Vector2.one;
            cRt.offsetMin = new Vector2(5f, 5f);
            cRt.offsetMax = new Vector2(-5f, -5f);
            card.AddComponent<Image>().color = new Color(0.07f, 0.07f, 0.12f, 0.98f);

            // Tạo tiêu đề chính phía trên cùng của modal.
            CreateText(card.transform, "Title", activeFont, 34, new Color(0.96f, 0.84f, 0.45f),
                new Vector2(0f, 286f), new Vector2(900f, 44f), TextAlignmentOptions.Center).text = "LUẬT CHƠI & PHÍM ĐIỀU KHIỂN";

            // Mục 1: Giới thiệu 2 giai đoạn của game (Khám phá và Ám ảnh).
            CreateSectionBox(card.transform, activeFont, "PhasesBox",
                new Vector2(0f, 174f), new Vector2(910f, 152f),
                "1. HAI GIAI ĐOẠN CỦA DINH THỰ BLACKFORD",
                "• PHA 1 — KHÁM PHÁ: Bước qua cửa để rút & đặt phòng mới (xoay [R], xác nhận [Enter]). Mở rương nhặt trang bị, giải quyết Thư Sự Kiện, giữ Sức Mạnh / Tinh Thần / Tốc Độ không rơi về 0!\n" +
                "• PHA 2 — ÁM ẢNH (HAUNT): Khi tích lũy đủ điềm gở hoặc mở đủ 11/11 phòng, Boss sẽ thức tỉnh! Giao tranh theo lượt: lần theo manh mối và hạ Boss bằng điểm yếu riêng của từng kịch bản (luật thắng của Boss là BÍ MẬT cho đến khi bạn chiến thắng!).");

            // Mục 2: Giải thích hệ xúc xắc kèm 3 icon mặt xúc xắc góc nhìn 3/4.
            GameObject diceBox = CreateSectionBox(card.transform, activeFont, "DiceBox",
                new Vector2(0f, 24f), new Vector2(910f, 124f),
                "2. HỆ XÚC XẮC ĐẶC BIỆT [ 0, 0, 0, 1, 1, 2 ]",
                "• Mọi phép thử & giao tranh dùng xúc xắc 6 mặt đặc thù: ba mặt 0, hai mặt 1, một mặt 2.\n" +
                "• Giữ [Space] hoặc [Chuột Trái] để lắc nạp lực, thả ra để tung lên bệ đá!");

            // Đặt 3 biểu tượng mặt xúc xắc (0, 1, 2) ngang nhau ở góc phải khung mục 2.
            for (int f = 0; f < 3; f++)
            {
                Sprite dieSpr = PixelArtUIGenerator.GetIsoDieFaceSprite(f);
                // Chỉ dựng icon nếu sprite đã được tạo hợp lệ.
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

            // Mục 3: Bảng tóm tắt phím điều khiển nhanh.
            CreateSectionBox(card.transform, activeFont, "ControlsBox",
                new Vector2(0f, -138f), new Vector2(910f, 168f),
                "3. BẢNG PHÍM ĐIỀU KHIỂN NHANH",
                "• [W A S D] / [Mũi Tên] : Di chuyển Thám Tử giữa các phòng đã nối cửa.\n" +
                "• [E] : Mở cửa đặt phòng mới / Mở rương / Kéo cần gạt / Làm nghi thức / Bắn Quái.\n" +
                "• [R] / [Enter] : Xoay hướng phòng mới 90° và xác nhận đặt phòng.\n" +
                "• [Space] : Lắc & Tung xúc xắc / Kết thúc lượt Thám Tử trong Pha Ám Ảnh.\n" +
                "• [Tab] hoặc [Q] : Mở Sổ Nhiệm Vụ & Hồ Sơ Cốt Truyện   |   [M] : Bản đồ mở rộng   |   [Esc] : Hủy / Tạm dừng.");

            // Tạo nút đóng phía dưới và gắn sự kiện gọi Hide().
            Button closeBtn = CreateButton(card.transform, "CloseBtn", activeFont, "ĐÃ HIỂU — ĐÓNG",
                new Color(0.56f, 0.14f, 0.18f, 1f), Color.white,
                new Vector2(0f, -268f), new Vector2(260f, 50f));
            closeBtn.onClick.AddListener(Hide);

            // Mặc định ẩn modal sau khi khởi tạo xong.
            overlayRoot.SetActive(false);
        }

        // Hiển thị modal luật chơi và đưa lên lớp trên cùng của Canvas.
        public void Show()
        {
            // Bỏ qua nếu modal chưa được khởi tạo.
            if (overlayRoot == null)
                return;
            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
        }

        // Ẩn modal luật chơi, phát tiếng click UI và gọi callback onClosed.
        public void Hide()
        {
            // Tắt đối tượng gốc nếu còn tồn tại.
            if (overlayRoot != null)
                overlayRoot.SetActive(false);
            // Phát âm thanh bấm nút khi đang ở Play mode.
            if (Application.isPlaying)
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
            // Báo cho màn hình gọi biết modal đã đóng.
            onClosed?.Invoke();
        }

        // Ẩn modal trong im lặng (không phát âm thanh và không gọi callback).
        public void HideSilent()
        {
            if (overlayRoot != null)
                overlayRoot.SetActive(false);
        }

        // Tạo một hộp nội dung gồm nền tối, tiêu đề vàng và phần thân chữ tự co giãn.
        private static GameObject CreateSectionBox(
            Transform parent, TMP_FontAsset font, string name,
            Vector2 pos, Vector2 size, string title, string body)
        {
            // Dựng GameObject nền của hộp mục thông tin.
            GameObject box = new GameObject(name);
            box.transform.SetParent(parent, false);
            RectTransform rt = box.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            box.AddComponent<Image>().color = new Color(0.12f, 0.11f, 0.19f, 0.96f);

            // Dựng nhãn tiêu đề phía trên bên trong hộp.
            TMP_Text t = CreateText(box.transform, "Header", font, 23, new Color(0.98f, 0.84f, 0.42f),
                new Vector2(0f, size.y * 0.5f - 20f), new Vector2(size.x - 28f, 28f), TextAlignmentOptions.Left);
            t.text = title;

            // Dựng phần nội dung có bật tự xuống dòng và tự co cỡ chữ từ 16 đến 20 để tránh tràn khung.
            TMP_Text b = CreateText(box.transform, "Body", font, 20, new Color(0.88f, 0.90f, 0.96f),
                new Vector2(0f, -14f), new Vector2(size.x - 28f, size.y - 40f), TextAlignmentOptions.TopLeft);
            b.textWrappingMode = TextWrappingModes.Normal;
            b.enableAutoSizing = true;
            b.fontSizeMin = 16;
            b.fontSizeMax = 20;
            b.text = body;
            // Trả về GameObject hộp để caller có thể gắn thêm phần tử con (ví dụ icon xúc xắc).
            return box;
        }

        // Helper tạo nhanh nhãn TextMeshProUGUI căn giữa neo và tắt raycastTarget để không chặn bấm.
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
            // Chỉ gán font khi font khác null để giữ fallback của TextMeshPro.
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        // Helper tạo nút UI cơ bản gồm nền Image, component Button và nhãn chữ căn giữa.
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
            // Tạo nhãn chữ đặt gọn bên trong nút (trừ lề 14x6 pixel).
            CreateText(go.transform, "Label", font, 23, txtCol, Vector2.zero, new Vector2(size.x - 14f, size.y - 6f), TextAlignmentOptions.Center).text = label;
            return btn;
        }
    }
}
