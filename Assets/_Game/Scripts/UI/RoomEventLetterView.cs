using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using HauntedMansion.Core;
using HauntedMansion.Events;

namespace HauntedMansion.UI
{
    // Giao diện Bức thư sự kiện bằng giấy da cổ kèm dấu sáp đỏ (phong cách Betrayal).
    // Hiển thị câu chuyện tiếng Việt của phòng, chỉ số cần tung xúc xắc và bảng thưởng/phạt 3 mức,
    // cùng nút chính để chuyển sang Khay xúc xắc 2.5D hoặc nút đối phó thẻ phục kích bất ngờ.
    public class RoomEventLetterView : MonoBehaviour
    {
        private GameObject overlayRoot; // Panel phủ toàn màn hình làm nền tối và gốc chứa bức thư
        private TMP_Text roomHeaderText; // Dòng tiêu đề nhỏ phía trên ghi tên phòng / loại thẻ
        private TMP_Text eventTitleText; // Tiêu đề chính của sự kiện
        private TMP_Text storyBodyText; // Đoạn văn kể chuyện của sự kiện
        private TMP_Text challengeInfoText; // Khung tóm tắt luật thử thách và kết quả thắng/thua
        private Button rollButton; // Nút xác nhận tung xúc xắc / đối phó ngay
        private TMP_Text rollButtonLabel; // Nhãn chữ bên trong nút xác nhận
        private Button cancelButton; // Nút "Để sau" (chỉ hiện với thư sự kiện phòng thông thường)

        private Action onConfirmRoll; // Callback gọi khi người chơi bấm xác nhận tung xúc xắc hoặc đối phó
        private bool isShowing = false; // Cờ cho biết bức thư đang mở
        private bool isMandatoryAmbush = false; // True nếu đây là thẻ phục kích bắt buộc (ẩn nút Esc / Để sau)
        private int openedFrame = -1; // Frame lúc mở thư để tránh ăn phím Space/Enter từ cùng frame kích hoạt

        public bool IsShowing => isShowing && overlayRoot != null && overlayRoot.activeSelf; // Trả về true khi thư đang thực sự hiển thị
        public string DisplayedEventTitle => eventTitleText != null ? eventTitleText.text : ""; // Tiêu đề sự kiện đang hiển thị (phục vụ kiểm tra/test)
        public string DisplayedChallengeInfo => challengeInfoText != null ? challengeInfoText.text : ""; // Nội dung luật thử thách đang hiển thị

        // Dựng toàn bộ cây UI bức thư giấy da cổ lên Canvas cha (chỉ dựng 1 lần).
        public void Initialize(Transform canvasParent, TMP_FontAsset font)
        {
            // Nếu đã khởi tạo rồi thì bỏ qua để không tạo trùng UI.
            if (overlayRoot != null)
                return;

            // Chọn font được truyền vào hoặc font mặc định của TextMeshPro nếu null.
            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            // Tạo lớp phủ nền tối chiếm toàn màn hình.
            overlayRoot = new GameObject("RoomEventLetter_Overlay");
            overlayRoot.transform.SetParent(canvasParent, false);
            RectTransform rootRt = overlayRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // Gán màu đen tím bán trong suốt cho nền phủ.
            Image dim = overlayRoot.AddComponent<Image>();
            dim.color = new Color(0.03f, 0.02f, 0.05f, 0.78f);

            // Viền ngoài màu nâu giấy da cháy (phóng to 820x600 để chữ tiếng Việt sắc nét, dễ đọc).
            GameObject borderObj = new GameObject("ParchmentFrame");
            borderObj.transform.SetParent(overlayRoot.transform, false);
            RectTransform borderRt = borderObj.AddComponent<RectTransform>();
            borderRt.anchorMin = new Vector2(0.5f, 0.5f);
            borderRt.anchorMax = new Vector2(0.5f, 0.5f);
            borderRt.sizeDelta = new Vector2(820f, 600f);
            Image borderImg = borderObj.AddComponent<Image>();
            borderImg.color = new Color(0.42f, 0.28f, 0.17f, 1f); // Màu nâu sepia sẫm

            // Lớp giấy da cũ bên trong, thụt lề 12px để lộ viền nâu ngoài.
            GameObject paperObj = new GameObject("ParchmentPaper");
            paperObj.transform.SetParent(borderObj.transform, false);
            RectTransform paperRt = paperObj.AddComponent<RectTransform>();
            paperRt.anchorMin = Vector2.zero;
            paperRt.anchorMax = Vector2.one;
            paperRt.offsetMin = new Vector2(12f, 12f);
            paperRt.offsetMax = new Vector2(-12f, -12f);
            Image paperImg = paperObj.AddComponent<Image>();
            paperImg.color = new Color(0.94f, 0.87f, 0.75f, 1f); // Màu kem giấy da cổ #F0DEC0

            // Dấu sáp đỏ gắn ở góc trên bên phải của bức thư.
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
            sealImg.raycastTarget = false; // Không chặn thao tác click xuyên qua dấu sáp

            // Bảng màu mực cho tiêu đề, chữ chính và phần ghi chú luật.
            Color inkDark = new Color(0.18f, 0.11f, 0.08f, 1f);
            Color inkCrimson = new Color(0.58f, 0.10f, 0.14f, 1f);
            Color inkSubtle = new Color(0.36f, 0.24f, 0.16f, 1f);

            // Tạo dòng tiêu đề phụ ghi loại thư và tên phòng.
            roomHeaderText = CreateText(paperObj.transform, "RoomHeader", activeFont, 26, TextAlignmentOptions.Left,
                inkCrimson, new Vector2(-50f, 238f), new Vector2(630f, 34f));

            // Tạo tiêu đề sự kiện có bật tự co cỡ chữ để không bị tràn khung.
            eventTitleText = CreateText(paperObj.transform, "EventTitle", activeFont, 34, TextAlignmentOptions.Left,
                inkDark, new Vector2(-50f, 196f), new Vector2(630f, 44f));
            eventTitleText.enableAutoSizing = true;
            eventTitleText.fontSizeMin = 24;
            eventTitleText.fontSizeMax = 34;

            // Đường kẻ trang trí ngăn cách tiêu đề và nội dung câu chuyện.
            GameObject div = new GameObject("Divider");
            div.transform.SetParent(paperObj.transform, false);
            RectTransform divRt = div.AddComponent<RectTransform>();
            divRt.anchorMin = new Vector2(0.5f, 0.5f);
            divRt.anchorMax = new Vector2(0.5f, 0.5f);
            divRt.anchoredPosition = new Vector2(0f, 162f);
            divRt.sizeDelta = new Vector2(730f, 3f);
            Image divImg = div.AddComponent<Image>();
            divImg.color = new Color(0.55f, 0.38f, 0.24f, 0.65f);

            // Khung văn bản kể chuyện chính, tự động xuống dòng và co cỡ chữ khi nội dung dài.
            storyBodyText = CreateText(paperObj.transform, "StoryBody", activeFont, 28, TextAlignmentOptions.TopLeft,
                inkDark, new Vector2(0f, 32f), new Vector2(730f, 230f));
            storyBodyText.textWrappingMode = TextWrappingModes.Normal;
            storyBodyText.enableAutoSizing = true;
            storyBodyText.fontSizeMin = 22;
            storyBodyText.fontSizeMax = 28;

            // Khung nền tóm tắt luật thử thách và phần thưởng/phạt.
            GameObject rulesBox = new GameObject("ChallengeBox");
            rulesBox.transform.SetParent(paperObj.transform, false);
            RectTransform rulesRt = rulesBox.AddComponent<RectTransform>();
            rulesRt.anchorMin = new Vector2(0.5f, 0.5f);
            rulesRt.anchorMax = new Vector2(0.5f, 0.5f);
            rulesRt.anchoredPosition = new Vector2(0f, -132f);
            rulesRt.sizeDelta = new Vector2(730f, 94f);
            Image rulesImg = rulesBox.AddComponent<Image>();
            rulesImg.color = new Color(0.84f, 0.75f, 0.60f, 0.92f);

            // Dòng chữ luật chơi đặt căn giữa bên trong ChallengeBox.
            challengeInfoText = CreateText(rulesBox.transform, "ChallengeInfo", activeFont, 26, TextAlignmentOptions.Center,
                inkSubtle, Vector2.zero, new Vector2(706f, 84f));
            challengeInfoText.textWrappingMode = TextWrappingModes.Normal;
            challengeInfoText.enableAutoSizing = true;
            challengeInfoText.fontSizeMin = 20;
            challengeInfoText.fontSizeMax = 26;

            // Hàng nút bấm: nút xác nhận tung xúc xắc (đỏ đậm) và nút để sau (nâu xám).
            rollButton = CreateButton(paperObj.transform, "RollDiceButton", activeFont,
                "[Space] TUNG XÚC XẮC", new Color(0.68f, 0.12f, 0.18f, 1f), Color.white,
                new Vector2(-120f, -228f), new Vector2(310f, 56f));
            rollButtonLabel = rollButton.GetComponentInChildren<TMP_Text>();
            rollButton.onClick.AddListener(HandleConfirmRoll);

            cancelButton = CreateButton(paperObj.transform, "CancelButton", activeFont,
                "[Esc] ĐỂ SAU", new Color(0.32f, 0.25f, 0.20f, 1f), new Color(0.95f, 0.90f, 0.80f),
                new Vector2(200f, -228f), new Vector2(210f, 56f));
            cancelButton.onClick.AddListener(Hide);

            // Ẩn toàn bộ hộp thoại cho tới khi có sự kiện gọi Show.
            overlayRoot.SetActive(false);
        }

        // Lắng nghe phím Space/Enter để xác nhận hoặc phím Esc để tạm đóng (nếu không phải thẻ bắt buộc).
        private void Update()
        {
            // Bỏ qua nếu bức thư không mở.
            if (!isShowing)
                return;

            // Chặn nhận phím ngay trong frame vừa mở thư để tránh tự xác nhận do phím nhấn cũ.
            if (Application.isPlaying && openedFrame == Time.frameCount)
                return;

            // Không có thiết bị bàn phím thì dừng.
            if (Keyboard.current == null)
                return;

            // Space hoặc Enter xác nhận tung xúc xắc / đối phó ngay.
            if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)
            {
                HandleConfirmRoll();
            }
            // Esc chỉ cho đóng khi thư không phải thẻ phục kích bắt buộc.
            else if (!isMandatoryAmbush && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                ModalInputLock.MarkEscapeConsumedThisFrame(); // Tránh menu Pause bật theo phím Esc này
                Hide();
            }
        }

        // Mở bức thư sự kiện phòng thông thường với thông tin chỉ số cần tung và bảng thưởng/phạt 3 mức.
        public void Show(RoomEventDefinition def, int diceCount, Action confirmCallback)
        {
            // Nếu UI chưa dựng hoặc dữ liệu sự kiện rỗng thì gọi thẳng callback để không kẹt luồng game.
            if (overlayRoot == null || def == null)
            {
                confirmCallback?.Invoke();
                return;
            }

            // Cấu hình giao diện cho sự kiện tùy chọn (có nút Để sau, nút chính lệch trái).
            isMandatoryAmbush = false;
            if (cancelButton != null) cancelButton.gameObject.SetActive(true);
            if (rollButton != null) rollButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(-120f, -228f);
            if (rollButtonLabel != null) rollButtonLabel.text = "[Space] TUNG XÚC XẮC";

            // Lưu callback và đổi tên các chỉ số sang tiếng Việt.
            onConfirmRoll = confirmCallback;
            string statVn = VietnameseLocalization.GetStatDisplayName(def.rollStat);
            string rewardStatVn = VietnameseLocalization.GetStatDisplayName(def.highRewardStat);
            string penaltyStatVn = VietnameseLocalization.GetStatDisplayName(def.lowPenaltyStat);

            // Đổ tiêu đề phòng, tên sự kiện, nội dung truyện và luật tung xúc xắc 3 mức.
            roomHeaderText.text = $"THƯ SỰ KIỆN PHÒNG — {def.roomDisplayNameVn.ToUpperInvariant()}";
            eventTitleText.text = def.eventTitleVn;
            storyBodyText.text = def.storyTextVn;
            challengeInfoText.text =
                $"Thử thách {statVn}: Tung {diceCount} xúc xắc (0 ×3 | 1 ×2 | 2 ×1)\n" +
                $"Cao (>= {RoomEventCatalog.HighTierMinRoll}): +{def.highRewardDelta} {rewardStatVn}   |   TB (= {RoomEventCatalog.MidTierRoll}): Không đổi   |   Thấp (<= {RoomEventCatalog.LowTierMaxRoll}): {def.lowPenaltyDelta} {penaltyStatVn}";

            // Bật overlay lên trên cùng, khóa input modal và phát âm thanh mở thư.
            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
            isShowing = true;
            openedFrame = Time.frameCount;
            ModalInputLock.Acquire(ModalInputLock.RoomEventLetter);
            if (Application.isPlaying)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Event_LetterOpen);
        }

        // Mở bức thư thẻ phục kích bất ngờ (bắt buộc đối phó ngay, không thể nhấn Esc bỏ qua).
        public void ShowAmbushCard(RandomMansionCardDefinition def, int diceCount, Action onRollConfirmed)
        {
            // Nếu UI chưa được dựng thì gọi thẳng callback để luồng thử thách vẫn chạy tiếp.
            if (overlayRoot == null)
            {
                onRollConfirmed?.Invoke();
                return;
            }

            // Chuyển sang chế độ bắt buộc: ẩn nút Để sau và căn giữa nút chính.
            isMandatoryAmbush = true;
            if (cancelButton != null) cancelButton.gameObject.SetActive(false);
            if (rollButton != null) rollButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -228f);
            if (rollButtonLabel != null) rollButtonLabel.text = "[Space] ĐỐI PHÓ NGAY!";

            // Lưu callback và chọn dòng mô tả cơ chế phản xạ tương ứng từng thẻ phục kích.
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

            // Đổ nội dung tiêu đề, câu chuyện và hậu quả nếu thất bại.
            roomHeaderText.text = "THẺ SỰ KIỆN BẤT NGỜ — PHẢI ĐỐI PHÓ NGAY!";
            eventTitleText.text = def.titleVn;
            storyBodyText.text = def.storyVn;
            challengeInfoText.text =
                $"{challengeLine}\nĐạt: Thoát nạn   |   Trượt: {def.failSummaryVn}";

            // Bật overlay lên trên cùng, khóa input modal và phát âm thanh cảnh báo phục kích.
            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
            isShowing = true;
            openedFrame = Time.frameCount;
            ModalInputLock.Acquire(ModalInputLock.RoomEventLetter);
            if (Application.isPlaying)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Boss_Ambush);
        }

        // Đóng bức thư sự kiện, xóa callback chờ và gỡ khóa modal RoomEventLetter.
        public void Hide()
        {
            isShowing = false;
            onConfirmRoll = null;
            if (overlayRoot != null)
                overlayRoot.SetActive(false);
            ModalInputLock.Release(ModalInputLock.RoomEventLetter);
        }

        // Lưu tạm callback xác nhận, đóng thư trước rồi mới gọi callback để tránh kẹt trạng thái modal chồng nhau.
        private void HandleConfirmRoll()
        {
            Action cb = onConfirmRoll;
            Hide();
            cb?.Invoke();
        }

        // Hàm tiện ích tạo một TextMeshProUGUI căn neo giữa với đầy đủ thông số chữ, màu sắc và kích thước.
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
            if (font != null) tmp.font = font; // Chỉ gán font khi hợp lệ
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false; // Tắt raycast để không che thao tác click vào nút
            return tmp;
        }

        // Hàm tiện ích tạo một Button UI có nền màu và nhãn chữ căn giữa.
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

            // Thêm Image làm nền nút và component Button điều khiển click.
            Image img = go.AddComponent<Image>();
            img.color = bgCol;
            Button btn = go.AddComponent<Button>();

            // Tạo nhãn chữ đặt chính giữa nút.
            TMP_Text txt = CreateText(go.transform, "Label", font, 26, TextAlignmentOptions.Center,
                textCol, Vector2.zero, sizeDelta);
            txt.text = label;
            return btn;
        }
    }
}
