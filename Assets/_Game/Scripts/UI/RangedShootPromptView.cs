using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using HauntedMansion.Core;
using HauntedMansion.Enemy;

namespace HauntedMansion.UI
{
    // Hộp thoại xác nhận chiến thuật hiện ra khi Người chơi cầm Súng và có đường ngắm thẳng sạch
    // (1-2 phòng qua cửa mở) tới Boss trong lượt Người chơi của pha Ám ảnh (Haunt).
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

        // Khởi tạo giao diện hộp thoại xác nhận bắn tầm xa gồm lớp mờ nền, thẻ chính, thanh viền đỏ và hai nút.
        public void Initialize(Transform canvasParent, TMP_FontAsset font)
        {
            // Không dựng lặp nếu đã khởi tạo rồi.
            if (panelRoot != null)
                return;

            // Dùng font truyền vào hoặc dự phòng font TMP mặc định.
            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            // Tạo lớp phủ mờ đỏ sậm toàn màn hình.
            panelRoot = new GameObject("RangedShootPrompt_Overlay");
            panelRoot.transform.SetParent(canvasParent, false);
            RectTransform rootRt = panelRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            Image dim = panelRoot.AddComponent<Image>();
            dim.color = new Color(0.04f, 0.01f, 0.02f, 0.58f);

            // Tạo thẻ hộp thoại căn giữa màn hình.
            GameObject card = new GameObject("PromptCard");
            card.transform.SetParent(panelRoot.transform, false);
            RectTransform cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(680f, 280f);
            Image cardBg = card.AddComponent<Image>();
            cardBg.color = new Color(0.11f, 0.06f, 0.09f, 0.96f);

            // Thanh nhấn màu đỏ thẫm nằm sát mép trên của thẻ.
            GameObject topBar = new GameObject("AccentBar");
            topBar.transform.SetParent(card.transform, false);
            RectTransform barRt = topBar.AddComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0f, 1f);
            barRt.anchorMax = new Vector2(1f, 1f);
            barRt.pivot = new Vector2(0.5f, 1f);
            barRt.sizeDelta = new Vector2(0f, 6f);
            topBar.AddComponent<Image>().color = new Color(0.82f, 0.14f, 0.22f, 1f);

            // Tạo tiêu đề cảnh báo đường ngắm thẳng.
            titleText = CreateText(card.transform, "Title", activeFont, 30,
                new Color(1.0f, 0.36f, 0.38f), new Vector2(0f, 92f), new Vector2(640f, 40f));
            titleText.text = "ĐƯỜNG NGẮM THẲNG — ĐẠN: VÔ HẠN";

            // Tạo vùng nội dung thông điệp hỗ trợ xuống dòng và tự co cỡ chữ.
            messageText = CreateText(card.transform, "Message", activeFont, 25,
                new Color(0.95f, 0.93f, 0.88f), new Vector2(0f, 14f), new Vector2(630f, 96f));
            messageText.textWrappingMode = TextWrappingModes.Normal;
            messageText.enableAutoSizing = true;
            messageText.fontSizeMin = 20;
            messageText.fontSizeMax = 25;

            // Tạo nút xác nhận bắn ngay ([E]).
            shootButton = CreateButton(card.transform, "ShootBtn", activeFont, "[E] BẮN NGAY",
                new Color(0.76f, 0.14f, 0.20f, 1f), Color.white, new Vector2(-140f, -86f), new Vector2(240f, 54f));
            shootButton.onClick.AddListener(ConfirmShoot);

            // Tạo nút bỏ qua phát bắn ([Esc]).
            dismissButton = CreateButton(card.transform, "DismissBtn", activeFont, "[Esc] BỎ QUA",
                new Color(0.24f, 0.24f, 0.30f, 1f), new Color(0.90f, 0.90f, 0.94f), new Vector2(140f, -86f), new Vector2(220f, 54f));
            dismissButton.onClick.AddListener(Dismiss);

            // Mặc định ẩn modal sau khi tạo xong.
            panelRoot.SetActive(false);
        }

        // Lắng nghe phím tắt [E]/[Enter] để bắn và [Esc] để bỏ qua khi modal đang mở.
        private void Update()
        {
            // Bỏ qua nếu modal chưa mở hoặc không có thiết bị bàn phím.
            if (!isShowing || Keyboard.current == null)
                return;

            // Chặn nhận lại phím đã mở modal ngay trong cùng một frame.
            if (Application.isPlaying && openedFrame == Time.frameCount)
                return;

            // Nhấn E hoặc Enter để xác nhận bắn Boss.
            if (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)
            {
                ConfirmShoot();
            }
            // Nhấn Esc để đánh dấu đã tiêu thụ phím Esc trong frame và đóng modal.
            else if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                ModalInputLock.MarkEscapeConsumedThisFrame();
                Dismiss();
            }
        }

        // Hiển thị modal hỏi bắn tầm xa theo loại Boss, khoảng cách phòng và khóa input modal.
        public void Show(MonsterStats boss, int roomDistance, Action confirmShoot, Action dismissCallback)
        {
            // Dừng nếu UI chưa tạo hoặc thiếu thông tin Boss.
            if (panelRoot == null || boss == null)
                return;

            // Lưu hai callback xử lý sau khi người chơi chọn.
            onShoot = confirmShoot;
            onDismiss = dismissCallback;

            // Lấy tên tiếng Việt của Boss và mô tả hiệu ứng bắn tương ứng từng loại Boss.
            string bossVn = VietnameseLocalization.GetMonsterDisplayName(boss.Type);
            string effectHint = boss.Type == MonsterType.Maniac
                ? "(Đẩy lùi 0 sát thương — hồi chiêu 1 lượt; bắn trượt Boss lao tới 1 phòng!)"
                : "(Đấu Tinh Thần + Đạn muối — hồi chiêu 1 lượt; bắn trượt Boss lao tới 1 phòng!)";
            messageText.text = $"Đang nhắm thẳng {bossVn} (cách {roomDistance} phòng)!\nBạn có muốn bắn không? {effectHint}";

            // Bật modal lên trên cùng, ghi lại frame mở và xin khóa điều khiển modal.
            panelRoot.SetActive(true);
            panelRoot.transform.SetAsLastSibling();
            isShowing = true;
            openedFrame = Time.frameCount;
            ModalInputLock.Acquire(ModalInputLock.RangedShootPrompt);
            // Phát hiệu ứng khóa mục tiêu khi đang ở chế độ Play.
            if (Application.isPlaying)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Gun_LockOn);
        }

        // Ẩn modal im lặng, xóa callback tạm và nhả khóa input modal.
        public void HideSilently()
        {
            isShowing = false;
            onShoot = null;
            onDismiss = null;
            // Tắt panel nếu tồn tại.
            if (panelRoot != null)
                panelRoot.SetActive(false);
            // Nhả khóa để gameplay/UI khác nhận lại phím.
            ModalInputLock.Release(ModalInputLock.RangedShootPrompt);
        }

        // Xác nhận bắn: đóng modal trước rồi mới gọi callback onShoot.
        public void ConfirmShoot()
        {
            // Sao chép delegate trước khi HideSilently xóa sạch tham chiếu.
            Action cb = onShoot;
            HideSilently();
            cb?.Invoke();
        }

        // Bỏ qua lượt bắn: đóng modal trước rồi mới gọi callback onDismiss.
        public void Dismiss()
        {
            // Sao chép delegate trước khi HideSilently xóa sạch tham chiếu.
            Action cb = onDismiss;
            HideSilently();
            cb?.Invoke();
        }

        // Tạo đối tượng chữ TextMeshProUGUI căn giữa, neo tâm và tắt raycast.
        private static TMP_Text CreateText(
            Transform parent, string name, TMP_FontAsset font, float size,
            Color color, Vector2 pos, Vector2 sizeDelta)
        {
            // Tạo GameObject con và cấu hình RectTransform neo giữa.
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            // Thêm component chữ và áp dụng định dạng.
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.raycastTarget = false;
            // Trả về component chữ vừa dựng.
            return tmp;
        }

        // Tạo nhanh nút bấm UI có nền màu và nhãn chữ căn giữa.
        private static Button CreateButton(
            Transform parent, string name, TMP_FontAsset font, string label,
            Color bgCol, Color textCol, Vector2 pos, Vector2 sizeDelta)
        {
            // Tạo GameObject nút và căn neo giữa theo kích thước truyền vào.
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            // Gắn ảnh nền và component Button.
            go.AddComponent<Image>().color = bgCol;
            Button btn = go.AddComponent<Button>();
            // Tạo nhãn chữ đặt ở tâm nút.
            TMP_Text txt = CreateText(go.transform, "Label", font, 24, textCol, Vector2.zero, sizeDelta);
            txt.text = label;
            // Trả về component Button.
            return btn;
        }
    }
}
