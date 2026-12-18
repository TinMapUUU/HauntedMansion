using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HauntedMansion.Audio;

namespace HauntedMansion.UI
{
    // Bảng cài đặt âm thanh phong cách Gothic tái sử dụng được (Master, BGM, SFX, nút tắt tiếng và nghe thử SFX).
    // Được dùng chung trong cả MainMenuController lẫn PauseMenuView.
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
        // Cờ chặn callback onValueChanged khi đang đồng bộ ngược giá trị từ AudioManager vào slider.
        private bool isSyncing = false;

        public bool IsShowing => panelRoot != null && panelRoot.activeSelf;

        // Khởi tạo toàn bộ giao diện overlay, khung viền, các thanh trượt âm lượng và các nút chức năng.
        public void Initialize(Transform parent, TMP_FontAsset font, Action closeCallback = null)
        {
            // Lưu callback sẽ gọi lại khi đóng bảng.
            onClose = closeCallback;
            // Tránh dựng trùng UI nếu panel đã được khởi tạo trước đó.
            if (panelRoot != null)
                return;

            // Ưu tiên font truyền vào, nếu null thì lấy font mặc định của TMP.
            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            // Tạo lớp phủ tối toàn màn hình làm nền cho hộp thoại cài đặt.
            panelRoot = new GameObject("AudioSettings_Overlay");
            panelRoot.transform.SetParent(parent, false);
            RectTransform ovRt = panelRoot.AddComponent<RectTransform>();
            ovRt.anchorMin = Vector2.zero;
            ovRt.anchorMax = Vector2.one;
            ovRt.offsetMin = Vector2.zero;
            ovRt.offsetMax = Vector2.zero;
            panelRoot.AddComponent<Image>().color = new Color(0.02f, 0.02f, 0.04f, 0.86f);

            // Tạo khung viền màu đồng vàng căn giữa màn hình.
            GameObject frame = new GameObject("Frame");
            frame.transform.SetParent(panelRoot.transform, false);
            RectTransform frRt = frame.AddComponent<RectTransform>();
            frRt.anchorMin = new Vector2(0.5f, 0.5f);
            frRt.anchorMax = new Vector2(0.5f, 0.5f);
            frRt.sizeDelta = new Vector2(700f, 490f);
            frame.AddComponent<Image>().color = new Color(0.76f, 0.56f, 0.24f, 1f);

            // Tạo phần nền thẻ tối bên trong khung viền (thụt vào 5px mỗi cạnh).
            GameObject card = new GameObject("Card");
            card.transform.SetParent(frame.transform, false);
            RectTransform cRt = card.AddComponent<RectTransform>();
            cRt.anchorMin = Vector2.zero;
            cRt.anchorMax = Vector2.one;
            cRt.offsetMin = new Vector2(5f, 5f);
            cRt.offsetMax = new Vector2(-5f, -5f);
            card.AddComponent<Image>().color = new Color(0.08f, 0.07f, 0.12f, 0.98f);

            // Tạo tiêu đề bảng cài đặt âm thanh.
            CreateText(card.transform, "Title", activeFont, 34, new Color(0.96f, 0.84f, 0.45f),
                new Vector2(0f, 194f), new Vector2(640f, 44f)).text = "CÀI ĐẶT ÂM THANH";

            // Hàng thanh trượt âm lượng tổng (Master).
            CreateSliderRow(card.transform, activeFont, "ÂM LƯỢNG TỔNG (MASTER)", 106f,
                out masterSlider, out masterPctText, val =>
                {
                    // Bỏ qua sự kiện nếu đang đồng bộ giá trị từ AudioManager.
                    if (isSyncing) return;
                    AudioManager.EnsureInstance().SetMasterVolume(val);
                    RefreshLabels();
                });

            // Hàng thanh trượt nhạc nền và âm thanh không khí (BGM).
            CreateSliderRow(card.transform, activeFont, "NHẠC NỀN (BGM & KHÔNG KHÍ)", 28f,
                out bgmSlider, out bgmPctText, val =>
                {
                    // Tránh ghi ngược lại khi UI chỉ đang cập nhật hiển thị.
                    if (isSyncing) return;
                    AudioManager.EnsureInstance().SetBgmVolume(val);
                    RefreshLabels();
                });

            // Hàng thanh trượt hiệu ứng âm thanh (SFX).
            CreateSliderRow(card.transform, activeFont, "HIỆU ỨNG ÂM THANH (SFX)", -50f,
                out sfxSlider, out sfxPctText, val =>
                {
                    // Không gọi setter nếu thay đổi đến từ code đồng bộ.
                    if (isSyncing) return;
                    AudioManager.EnsureInstance().SetSfxVolume(val);
                    RefreshLabels();
                });

            // Nút bật/tắt chế độ im lặng toàn bộ âm thanh.
            muteButton = CreateButton(card.transform, "MuteBtn", activeFont, "TẮT TIẾNG: TẮT",
                new Color(0.24f, 0.22f, 0.30f, 1f), Color.white,
                new Vector2(-145f, -126f), new Vector2(250f, 46f), out muteButtonBg, out muteButtonText);
            muteButton.onClick.AddListener(() =>
            {
                // Đảo trạng thái mute, cập nhật lại giao diện và phát tiếng click phản hồi.
                AudioManager am = AudioManager.EnsureInstance();
                am.SetMuted(!am.IsMuted);
                RefreshFromAudioManager();
                am.PlaySfx(SoundId.Sfx_Ui_Click);
            });

            // Nút nghe thử một tiếng hiệu ứng SFX mẫu (tiếng bắn đạn muối).
            Button testSfxBtn = CreateButton(card.transform, "TestSfxBtn", activeFont, "NGHE THỬ SFX",
                new Color(0.18f, 0.36f, 0.44f, 1f), Color.white,
                new Vector2(145f, -126f), new Vector2(250f, 46f), out _, out _);
            testSfxBtn.onClick.AddListener(() =>
            {
                // Phát thử hiệu ứng súng bắn muối để người chơi canh mức âm lượng.
                AudioManager.EnsureInstance().PlaySfx(SoundId.Sfx_Gun_ShotSalt);
            });

            // Nút đóng bảng và quay lại màn hình trước.
            Button closeBtn = CreateButton(card.transform, "CloseBtn", activeFont, "QUAY LẠI",
                new Color(0.56f, 0.14f, 0.18f, 1f), Color.white,
                new Vector2(0f, -196f), new Vector2(240f, 48f), out _, out _);
            closeBtn.onClick.AddListener(Hide);

            // Mặc định ẩn bảng sau khi dựng xong.
            panelRoot.SetActive(false);
        }

        // Hiện bảng cài đặt âm thanh và đưa lên trên cùng trong hierarchy UI.
        public void Show(Action closeCallbackOverride = null)
        {
            // Cho phép ghi đè callback đóng bảng theo ngữ cảnh mở (Menu chính hoặc Pause).
            if (closeCallbackOverride != null)
                onClose = closeCallbackOverride;

            // Dừng nếu giao diện chưa được khởi tạo.
            if (panelRoot == null)
                return;

            // Đồng bộ giá trị slider mới nhất rồi bật panel và đẩy lên lớp trên cùng.
            RefreshFromAudioManager();
            panelRoot.SetActive(true);
            panelRoot.transform.SetAsLastSibling();
        }

        // Ẩn bảng, phát tiếng click UI (khi đang Play) và kích hoạt callback đóng bảng.
        public void Hide()
        {
            // Ẩn root nếu tồn tại.
            if (panelRoot != null)
                panelRoot.SetActive(false);
            // Phát âm thanh bấm nút khi đang chạy game.
            if (Application.isPlaying)
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
            // Báo cho caller biết bảng đã đóng.
            onClose?.Invoke();
        }

        // Ẩn bảng im lặng mà không phát SFX hay gọi callback onClose.
        public void HideSilent()
        {
            // Chỉ tắt đối tượng UI nếu đã khởi tạo.
            if (panelRoot != null)
                panelRoot.SetActive(false);
        }

        // Đọc các mức âm lượng từ AudioManager và đồng bộ lên 3 thanh trượt cùng nhãn phần trăm.
        public void RefreshFromAudioManager()
        {
            // Lấy instance AudioManager hiện có (hoặc tạo mới nếu cần).
            AudioManager am = AudioManager.EnsureInstance();
            // Bật cờ isSyncing để việc gán .value không kích hoạt lại setter.
            isSyncing = true;
            if (masterSlider != null) masterSlider.value = am.MasterVolume;
            if (bgmSlider != null) bgmSlider.value = am.BgmVolume;
            if (sfxSlider != null) sfxSlider.value = am.SfxVolume;
            isSyncing = false;
            // Cập nhật lại phần trăm và màu/nhãn nút tắt tiếng.
            RefreshLabels();
        }

        // Cập nhật text phần trăm âm lượng và trạng thái hiển thị của nút tắt tiếng.
        private void RefreshLabels()
        {
            AudioManager am = AudioManager.EnsureInstance();
            // Quy đổi mức [0..1] sang phần trăm nguyên để hiển thị.
            if (masterPctText != null) masterPctText.text = $"{Mathf.RoundToInt(am.MasterVolume * 100f)}%";
            if (bgmPctText != null) bgmPctText.text = $"{Mathf.RoundToInt(am.BgmVolume * 100f)}%";
            if (sfxPctText != null) sfxPctText.text = $"{Mathf.RoundToInt(am.SfxVolume * 100f)}%";

            // Đổi chữ trên nút Mute theo trạng thái đang tắt tiếng hay không.
            if (muteButtonText != null)
            {
                muteButtonText.text = am.IsMuted ? "TẮT TIẾNG: ĐANG BẬT" : "TẮT TIẾNG: KHÔNG";
            }
            // Đổi màu nền nút Mute sang đỏ cảnh báo khi đang tắt tiếng.
            if (muteButtonBg != null)
            {
                muteButtonBg.color = am.IsMuted
                    ? new Color(0.68f, 0.16f, 0.20f, 1f)
                    : new Color(0.24f, 0.22f, 0.30f, 1f);
            }
        }

        // Tạo một hàng gồm nhãn tên, nhãn phần trăm và thanh Slider đầy đủ thành phần.
        private static void CreateSliderRow(
            Transform parent, TMP_FontAsset font, string label, float yPos,
            out Slider slider, out TMP_Text pctText, Action<float> onValueChanged)
        {
            // Tạo nhãn mô tả canh trái ở phía trên thanh trượt.
            TMP_Text lbl = CreateText(parent, "Lbl_" + label, font, 22, new Color(0.92f, 0.90f, 0.84f),
                new Vector2(-45f, yPos + 22f), new Vector2(510f, 28f));
            lbl.alignment = TextAlignmentOptions.Left;
            lbl.text = label;

            // Tạo nhãn phần trăm canh phải tương ứng.
            pctText = CreateText(parent, "Pct_" + label, font, 22, new Color(0.98f, 0.84f, 0.42f),
                new Vector2(252f, yPos + 22f), new Vector2(80f, 28f));
            pctText.alignment = TextAlignmentOptions.Right;

            // Tạo container chính của thanh Slider.
            GameObject slObj = new GameObject("Slider_" + label);
            slObj.transform.SetParent(parent, false);
            RectTransform slRt = slObj.AddComponent<RectTransform>();
            slRt.anchorMin = new Vector2(0.5f, 0.5f);
            slRt.anchorMax = new Vector2(0.5f, 0.5f);
            slRt.anchoredPosition = new Vector2(0f, yPos - 10f);
            slRt.sizeDelta = new Vector2(590f, 24f);

            // Tạo nền rãnh trượt tối màu.
            GameObject bgObj = new GameObject("Background");
            bgObj.transform.SetParent(slObj.transform, false);
            RectTransform bgRt = bgObj.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = new Vector2(0f, 4f);
            bgRt.offsetMax = new Vector2(0f, -4f);
            bgObj.AddComponent<Image>().color = new Color(0.16f, 0.14f, 0.22f, 1f);

            // Tạo vùng chứa thanh tiến trình (Fill Area).
            GameObject fillArea = new GameObject("Fill Area");
            fillArea.transform.SetParent(slObj.transform, false);
            RectTransform faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = Vector2.zero;
            faRt.anchorMax = Vector2.one;
            faRt.offsetMin = new Vector2(4f, 4f);
            faRt.offsetMax = new Vector2(-4f, -4f);

            // Tạo phần vạch màu vàng đồng biểu thị mức âm lượng hiện tại.
            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            RectTransform fRt = fill.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            fill.AddComponent<Image>().color = new Color(0.76f, 0.56f, 0.24f, 1f);

            // Tạo vùng di chuyển cho tay nắm (Handle Slide Area).
            GameObject handleArea = new GameObject("Handle Slide Area");
            handleArea.transform.SetParent(slObj.transform, false);
            RectTransform haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = Vector2.zero;
            haRt.anchorMax = Vector2.one;
            haRt.offsetMin = new Vector2(8f, 0f);
            haRt.offsetMax = new Vector2(-8f, 0f);

            // Tạo tay nắm hình chữ nhật sáng vàng.
            GameObject handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            RectTransform hRt = handle.AddComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(20f, 28f);
            handle.AddComponent<Image>().color = new Color(1.0f, 0.90f, 0.56f, 1f);

            // Gắn component Slider và nối các RectTransform cùng sự kiện thay đổi giá trị.
            slider = slObj.AddComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.fillRect = fRt;
            slider.handleRect = hRt;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.onValueChanged.AddListener(v => onValueChanged?.Invoke(v));
        }

        // Tạo nhanh một phần tử chữ TextMeshProUGUI neo giữa và tắt raycast.
        private static TMP_Text CreateText(
            Transform parent, string name, TMP_FontAsset font, float size,
            Color color, Vector2 pos, Vector2 sizeDelta)
        {
            // Dựng GameObject con và đặt RectTransform theo vị trí/kích thước truyền vào.
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            // Thêm TextMeshProUGUI, gán font, cỡ chữ, căn giữa và màu sắc.
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.raycastTarget = false;
            // Trả về component chữ vừa tạo.
            return tmp;
        }

        // Tạo nhanh một nút bấm UI gồm nền Image, component Button và nhãn chữ ở giữa.
        private static Button CreateButton(
            Transform parent, string name, TMP_FontAsset font, string label,
            Color bgCol, Color txtCol, Vector2 pos, Vector2 size,
            out Image bgImg, out TMP_Text lblTxt)
        {
            // Tạo GameObject nút và định vị theo tọa độ neo giữa.
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            // Gắn ảnh nền và component Button.
            bgImg = go.AddComponent<Image>();
            bgImg.color = bgCol;
            Button btn = go.AddComponent<Button>();
            // Tạo nhãn chữ đặt vừa bên trong nút (trừ lề ngang/dọc).
            lblTxt = CreateText(go.transform, "Label", font, 22, txtCol, Vector2.zero, new Vector2(size.x - 14f, size.y - 6f));
            lblTxt.text = label;
            // Trả về component Button.
            return btn;
        }
    }
}
