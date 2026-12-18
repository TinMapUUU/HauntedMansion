using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using HauntedMansion.Audio;
using HauntedMansion.Core;
using HauntedMansion.Scenario;

namespace HauntedMansion.UI
{
    // Giao diện Menu Tạm Dừng trong trận [Esc] với cơ chế kiểm soát ưu tiên phím Escape nghiêm ngặt:
    // - Không bao giờ cướp phím [Esc] khi đang hủy đặt phòng hoặc đóng QuestBook, Minimap, EventLetter, DiceTray hay RangedPrompt.
    // - Nhúng sẵn AudioSettingsPanelView, nút chơi lại và nút quay về màn hình chính.
    public class PauseMenuView : MonoBehaviour // Lớp quản lý giao diện Menu Tạm Dừng (Esc) và các nút điều hướng trong trận.
    {
        public const string PauseModalId = "PauseMenu"; // Định danh duy nhất để đăng ký khóa nhập liệu với ModalInputLock.

        private GameObject overlayRoot; // Gốc lớp phủ nền tối làm mờ toàn màn hình khi tạm dừng.
        private GameObject menuCardRoot; // Khung thẻ chứa các nút Tiếp tục, Cài đặt âm thanh, Chơi lại và Menu chính.
        private AudioSettingsPanelView audioSettingsView; // Panel chỉnh âm lượng Master, nhạc nền BGM và hiệu ứng SFX lồng bên trong.
        private Button hudMenuButton; // Nút bấm nhỏ trên góc HUD giúp mở Pause Menu bằng chuột.

        private Action onRestart; // Hàm callback gọi lại khi người chơi chọn chơi lại ván mới.
        private Action onReturnToMainMenu; // Hàm callback gọi lại khi người chơi chọn thoát về màn hình chính.
        private bool isOpen = false; // Biến cờ theo dõi trạng thái Pause Menu hiện đang đóng hay mở.

        public bool IsOpen => isOpen && overlayRoot != null && overlayRoot.activeSelf; // Kiểm tra chính xác menu có vừa mở cờ logic vừa đang hiển thị thật không.

        // Khởi tạo toàn bộ giao diện overlay Pause Menu, các nút chức năng và panel cài đặt âm thanh
        public void Initialize(Transform canvasParent, TMP_FontAsset font, Action restartCb, Action returnMainMenuCb)
        {
            // Lưu callback chơi lại và quay về màn hình chính
            onRestart = restartCb;
            onReturnToMainMenu = returnMainMenuCb;
            // Nếu overlay đã được tạo trước đó thì bỏ qua để tránh dựng trùng UI
            if (overlayRoot != null)
                return;

            // Chọn font chữ được truyền vào, fallback về font mặc định của TextMeshPro nếu bị null
            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            // Tạo lớp phủ nền tối phủ kín toàn màn hình
            overlayRoot = new GameObject("PauseMenu_Overlay");
            overlayRoot.transform.SetParent(canvasParent, false);
            RectTransform ovRt = overlayRoot.AddComponent<RectTransform>();
            ovRt.anchorMin = Vector2.zero;
            ovRt.anchorMax = Vector2.one;
            ovRt.offsetMin = Vector2.zero;
            ovRt.offsetMax = Vector2.zero;
            // Tô màu nền đen bán trong suốt để làm nổi bật thẻ menu chính giữa
            overlayRoot.AddComponent<Image>().color = new Color(0.02f, 0.02f, 0.04f, 0.84f);

            // Tạo khung viền màu đồng vàng nằm chính giữa màn hình
            GameObject frame = new GameObject("Frame");
            frame.transform.SetParent(overlayRoot.transform, false);
            RectTransform frRt = frame.AddComponent<RectTransform>();
            frRt.anchorMin = new Vector2(0.5f, 0.5f);
            frRt.anchorMax = new Vector2(0.5f, 0.5f);
            frRt.sizeDelta = new Vector2(460f, 440f);
            frame.AddComponent<Image>().color = new Color(0.76f, 0.56f, 0.24f, 1f);

            // Tạo phần thẻ nền tối bên trong viền 5px để chứa tiêu đề và các nút
            menuCardRoot = new GameObject("Card");
            menuCardRoot.transform.SetParent(frame.transform, false);
            RectTransform cRt = menuCardRoot.AddComponent<RectTransform>();
            cRt.anchorMin = Vector2.zero;
            cRt.anchorMax = Vector2.one;
            cRt.offsetMin = new Vector2(5f, 5f);
            cRt.offsetMax = new Vector2(-5f, -5f);
            menuCardRoot.AddComponent<Image>().color = new Color(0.08f, 0.07f, 0.12f, 0.98f);

            // Tạo tiêu đề "TẠM DỪNG" ở phía trên thẻ
            CreateText(menuCardRoot.transform, "Title", activeFont, 34, new Color(0.96f, 0.84f, 0.45f),
                new Vector2(0f, 158f), new Vector2(420f, 46f)).text = "TẠM DỪNG";

            // Tạo nút tiếp tục chơi và gắn sự kiện đóng menu
            Button resumeBtn = CreateButton(menuCardRoot.transform, "ResumeBtn", activeFont, "TIẾP TỤC KHÁM PHÁ",
                new Color(0.20f, 0.46f, 0.30f, 1f), Color.white, new Vector2(0f, 76f), new Vector2(340f, 52f));
            resumeBtn.onClick.AddListener(Close);

            // Tạo nút mở giao diện cài đặt âm thanh
            Button audioBtn = CreateButton(menuCardRoot.transform, "AudioBtn", activeFont, "CÀI ĐẶT ÂM THANH",
                new Color(0.24f, 0.22f, 0.32f, 1f), Color.white, new Vector2(0f, 10f), new Vector2(340f, 52f));
            audioBtn.onClick.AddListener(OpenAudioSettings);

            // Tạo nút chơi lại từ đầu, phát tiếng click, đóng menu rồi gọi callback
            Button restartBtn = CreateButton(menuCardRoot.transform, "RestartBtn", activeFont, "CHƠI LẠI TỪ ĐẦU",
                new Color(0.54f, 0.20f, 0.18f, 1f), Color.white, new Vector2(0f, -56f), new Vector2(340f, 52f));
            restartBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
                Close();
                onRestart?.Invoke();
            });

            // Tạo nút quay về màn hình chính, phát tiếng click, đóng menu rồi gọi callback
            Button mainMenuBtn = CreateButton(menuCardRoot.transform, "MainMenuBtn", activeFont, "VỀ MÀN HÌNH CHÍNH",
                new Color(0.18f, 0.26f, 0.38f, 1f), Color.white, new Vector2(0f, -122f), new Vector2(340f, 52f));
            mainMenuBtn.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
                Close();
                onReturnToMainMenu?.Invoke();
            });

            // Tạo và khởi tạo panel chỉnh âm thanh con nằm bên trong cùng lớp phủ overlay
            audioSettingsView = gameObject.AddComponent<AudioSettingsPanelView>();
            audioSettingsView.Initialize(overlayRoot.transform, activeFont, () =>
            {
                // Khi đóng bảng âm thanh thì hiển thị lại khung thẻ Pause Menu
                if (menuCardRoot != null) menuCardRoot.transform.parent.gameObject.SetActive(true);
            });

            // Ẩn menu ngay sau khi khởi tạo xong
            overlayRoot.SetActive(false);

            // Tạo thêm nút bấm nhỏ trên góc HUD để mở Pause Menu bằng chuột
            EnsureHudMenuButton(canvasParent, activeFont);
        }

        // Tạo nút tắt nhỏ ở góc phải trên màn hình HUD để người chơi mở nhanh menu bằng chuột
        private void EnsureHudMenuButton(Transform canvasParent, TMP_FontAsset font)
        {
            // Bỏ qua nếu nút đã tồn tại hoặc chưa có Canvas cha
            if (hudMenuButton != null || canvasParent == null)
                return;

            // Tạo GameObject nút và neo vào góc trên bên phải màn hình
            GameObject go = new GameObject("HudPauseMenuBtn");
            go.transform.SetParent(canvasParent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-16f, -338f);
            rt.sizeDelta = new Vector2(260f, 34f);

            // Gắn ảnh nền tối và component Button xử lý click
            go.AddComponent<Image>().color = new Color(0.14f, 0.14f, 0.22f, 0.92f);
            hudMenuButton = go.AddComponent<Button>();
            hudMenuButton.onClick.AddListener(() =>
            {
                // Chỉ mở menu khi hiện chưa mở và không bị các modal ưu tiên khác chặn
                if (!isOpen && CanOpenPauseMenu())
                    Open();
            });

            // Thêm nhãn văn bản hướng dẫn phím tắt trên nút
            CreateText(go.transform, "Label", font, 19, new Color(0.86f, 0.90f, 0.98f),
                Vector2.zero, new Vector2(248f, 30f)).text = "[Esc] TẠM DỪNG / ÂM THANH";
        }

        // Giải phóng khóa nhập liệu khi object bị hủy để không kẹt input toàn game
        private void OnDestroy()
        {
            ModalInputLock.Release(PauseModalId);
        }

        // Cập nhật trạng thái hiển thị nút HUD và xử lý phím Esc theo thứ tự ưu tiên mỗi khung hình
        private void Update()
        {
            // Ẩn nút Pause trên HUD khi game đã kết thúc (Thắng hoặc Thua)
            if (hudMenuButton != null && GameManager.Instance != null)
            {
                bool showBtn = GameManager.Instance.CurrentPhase != GamePhase.Victory &&
                               GameManager.Instance.CurrentPhase != GamePhase.GameOver;
                if (hudMenuButton.gameObject.activeSelf != showBtn)
                    hudMenuButton.gameObject.SetActive(showBtn);
            }

            // Chỉ tiếp tục nếu bàn phím khả dụng và phím Escape vừa được nhấn trong khung hình này
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
                return;

            // Nếu Pause Menu đang mở thì ưu tiên đóng bảng âm thanh trước, sau đó mới đóng menu
            if (isOpen)
            {
                if (audioSettingsView != null && audioSettingsView.IsShowing)
                {
                    audioSettingsView.Hide();
                }
                else
                {
                    Close();
                }
                return;
            }

            // Nếu menu đang đóng và điều kiện cho phép thì mở Pause Menu
            if (CanOpenPauseMenu())
            {
                Open();
            }
        }

        // Kiểm tra xem hiện tại có được phép mở Pause Menu hay đang vướng thao tác ưu tiên khác
        public bool CanOpenPauseMenu()
        {
            // Không mở nếu Esc đã bị modal khác xử lý hoặc đầu vào đang bị khóa
            if (ModalInputLock.WasEscapeConsumedThisFrame || ModalInputLock.IsInputBlocked)
                return false;

            // Không mở khi đang ở màn hình Thắng hoặc Thua
            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.Victory ||
                 GameManager.Instance.CurrentPhase == GamePhase.GameOver))
                return false;

            // Không mở khi bẫy đèn chùm hầm rượu đang trong hoạt ảnh rơi
            if (WineCellarTrap.IsAnyTrapDropping)
                return false;

            // Không mở khi người chơi đang cầm phòng ở chế độ đặt phòng (Esc để hủy đặt phòng)
            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            if (rpm != null && rpm.IsPlacing)
                return false;

            // Mọi điều kiện đều hợp lệ, cho phép mở menu
            return true;
        }

        // Mở giao diện Pause Menu, khóa nhập liệu nền và phát tiếng click
        public void Open()
        {
            // Bỏ qua nếu UI chưa khởi tạo hoặc menu vốn đã mở
            if (overlayRoot == null || isOpen)
                return;

            // Bật cờ mở, hiện overlay và đưa lên lớp vẽ trên cùng
            isOpen = true;
            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
            // Đảm bảo thẻ menu chính hiện và bảng âm thanh con đang ẩn
            if (menuCardRoot != null) menuCardRoot.transform.parent.gameObject.SetActive(true);
            if (audioSettingsView != null) audioSettingsView.HideSilent();

            // Đăng ký khóa nhập liệu và phát hiệu ứng âm thanh khi đang chạy game
            ModalInputLock.Acquire(PauseModalId);
            if (Application.isPlaying)
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
        }

        // Đóng giao diện Pause Menu, mở khóa nhập liệu và phát tiếng click
        public void Close()
        {
            // Bỏ qua nếu menu đã đóng rồi
            if (!isOpen)
                return;

            // Tắt cờ mở, ẩn bảng âm thanh con và ẩn toàn bộ overlay
            isOpen = false;
            if (audioSettingsView != null) audioSettingsView.HideSilent();
            if (overlayRoot != null) overlayRoot.SetActive(false);
            // Giải phóng khóa nhập liệu và phát âm thanh nhấn nút khi đang ở Play Mode
            ModalInputLock.Release(PauseModalId);
            if (Application.isPlaying)
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
        }

        // Ẩn khung nút chính của Pause Menu và chuyển sang hiển thị panel cài đặt âm thanh
        private void OpenAudioSettings()
        {
            // Phát tiếng click khi ở chế độ chơi thật
            if (Application.isPlaying)
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
            // Ẩn tạm khung thẻ Pause Menu để tránh chồng hình
            if (menuCardRoot != null) menuCardRoot.transform.parent.gameObject.SetActive(false);
            // Mở panel âm thanh và truyền callback bật lại thẻ menu chính khi quay về
            if (audioSettingsView != null)
            {
                audioSettingsView.Show(() =>
                {
                    if (menuCardRoot != null) menuCardRoot.transform.parent.gameObject.SetActive(true);
                });
            }
        }

        // Hàm hỗ trợ tạo đối tượng TextMeshPro căn giữa dùng chung cho menu
        private static TMP_Text CreateText(
            Transform parent, string name, TMP_FontAsset font, float size,
            Color color, Vector2 pos, Vector2 sizeDelta)
        {
            // Tạo object con gắn vào parent và căn neo chính giữa
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            // Thêm TextMeshProUGUI và cấu hình font, cỡ chữ, căn giữa, màu và tắt raycast
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        // Hàm hỗ trợ tạo nút bấm UI có nền màu và nhãn văn bản căn giữa
        private static Button CreateButton(
            Transform parent, string name, TMP_FontAsset font, string label,
            Color bgCol, Color txtCol, Vector2 pos, Vector2 size)
        {
            // Tạo object nút bấm gắn vào parent với vị trí và kích thước chỉ định
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            // Thêm ảnh nền và component Button tương tác được
            go.AddComponent<Image>().color = bgCol;
            Button btn = go.AddComponent<Button>();
            // Tạo chữ nhãn nằm gọn bên trong nút với khoảng đệm nhỏ quanh viền
            CreateText(go.transform, "Label", font, 23, txtCol, Vector2.zero, new Vector2(size.x - 14f, size.y - 6f)).text = label;
            return btn;
        }
    }
}
