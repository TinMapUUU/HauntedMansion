using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using HauntedMansion.Core;
using HauntedMansion.Scenario;

namespace HauntedMansion.UI
{
    // Hai thẻ (tab) chính của sổ nhiệm vụ thám tử.
    public enum QuestBookTab
    {
        MainQuest,      // Thẻ Nhiệm Vụ Chính (cập nhật động theo giai đoạn và kịch bản)
        StoryArchive    // Thẻ Hồ Sơ Cốt Truyện (lưu lại các thư sự kiện đã khám phá)
    }

    // Giao diện Sổ Nhiệm Vụ bìa da mở đôi của thám tử (phím [Tab] hoặc [Q]):
    // - Gồm 2 trang mở liền nhau với 2 tai thẻ trên cùng ("NHIỆM VỤ CHÍNH" và "HỒ SƠ CỐT TRUYỆN").
    // - Hiệu ứng lật trang 2 pha thật (gấp ngang vào gáy giữa sách kèm bóng tối gáy).
    // - Tab 1: 4 mục động (Cần làm gì, Ở đâu, Cần kiếm gì, Làm như thế nào) tự đổi theo Khám Phá / Maniac Haunt / Ghost Haunt.
    // - Tab 2: Lưu trữ phân trang toàn bộ thư sự kiện 7 phòng và manh mối Thư Viện đã đọc.
    // - Tự động mở một lần khi bắt đầu ván và khi kích hoạt Haunt; nhấn [Tab]/[Q] để bật/tắt bất kỳ lúc nào.
    public class QuestBookModalView : MonoBehaviour
    {
        private GameObject overlayRoot;     // Lớp nền tối phủ màn hình chứa toàn bộ cuốn sổ
        private Button tabMainButton;       // Nút chuyển sang tab Nhiệm Vụ Chính
        private Button tabStoryButton;      // Nút chuyển sang tab Hồ Sơ Cốt Truyện
        private Image tabMainBg;            // Nền tai thẻ Nhiệm Vụ Chính để đổi màu active
        private Image tabStoryBg;           // Nền tai thẻ Hồ Sơ Cốt Truyện để đổi màu active

        private TMP_Text leftPageHeader;    // Tiêu đề trang bên trái
        private TMP_Text leftPageBody;      // Nội dung trang bên trái
        private TMP_Text rightPageHeader;   // Tiêu đề trang bên phải
        private TMP_Text rightPageBody;     // Nội dung trang bên phải
        private TMP_Text pageCounterText;   // Nhãn hiển thị số trang hiện tại ở cạnh dưới
        private Button prevPageButton;      // Nút lật về cặp trang trước
        private Button nextPageButton;      // Nút lật sang cặp trang sau
        private Button closeButton;         // Nút đóng sổ ở góc trên phải

        // Lớp tấm giấy giả lập hiệu ứng lật trang 2 pha quanh gáy sách giữa
        private RectTransform turnFlapRect;
        private Image turnFlapImage;
        private Coroutine turnAnimCoroutine;

        private QuestBookTab activeTab = QuestBookTab.MainQuest; // Tab đang được chọn
        private int storySpreadIndex = 0; // Chỉ số cặp trang (mỗi cặp hiện 2 trang: 2*s và 2*s+1)
        private bool isShowing = false; // Cờ theo dõi sổ có đang mở không
        private bool isTurningPage = false; // Cờ theo dõi hiệu ứng lật trang có đang chạy không
        private int openedFrame = -1; // Frame vừa mở sổ để tránh phím mở lập tức đóng lại cùng frame
        private Button hudQuickButton; // Nút tắt nhỏ trên góc HUD để mở nhanh sổ nhiệm vụ
        private Image hudQuickButtonBg; // Ảnh nền của nút tắt để tạo hiệu ứng nhấp nháy gọi chú ý
        private Coroutine pulseButtonCoroutine; // Coroutine đang chạy hiệu ứng nhấp nháy nút mở sổ

        // Sự kiện phát ra sau khi người chơi đóng sổ (ví dụ để tiếp tục hướng dẫn hoặc luồng game).
        public event System.Action OnClosed;

        // Các thuộc tính chỉ đọc phục vụ kiểm tra trạng thái và nội dung sổ từ code ngoài / unit test.
        public bool IsShowing => isShowing && overlayRoot != null && overlayRoot.activeSelf;
        public QuestBookTab ActiveTab => activeTab;
        public int CurrentStorySpreadIndex => storySpreadIndex;
        public bool IsTurningPage => isTurningPage;
        public string LeftPageText => leftPageBody != null ? leftPageBody.text : "";
        public string RightPageText => rightPageBody != null ? rightPageBody.text : "";

        // Dựng toàn bộ cây UI cuốn sổ bìa da 2 trang, các tai thẻ, nút điều hướng và nút tắt HUD.
        public void Initialize(Transform canvasParent, TMP_FontAsset font)
        {
            // Bỏ qua nếu sổ đã được dựng sẵn trước đó.
            if (overlayRoot != null)
                return;

            // Ưu tiên font truyền vào; nếu thiếu thì lấy font mặc định từ TMP_Settings.
            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            // Tạo nền phủ mờ toàn màn hình phía sau cuốn sổ.
            overlayRoot = new GameObject("QuestBook_Overlay");
            overlayRoot.transform.SetParent(canvasParent, false);
            RectTransform rootRt = overlayRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            overlayRoot.AddComponent<Image>().color = new Color(0.03f, 0.02f, 0.05f, 0.78f);

            // Tạo khung chứa cuốn sổ (phóng to 1120x680 để hiển thị chữ tiếng Việt rõ ràng).
            GameObject bookRoot = new GameObject("BookRoot");
            bookRoot.transform.SetParent(overlayRoot.transform, false);
            RectTransform bookRt = bookRoot.AddComponent<RectTransform>();
            bookRt.anchorMin = new Vector2(0.5f, 0.5f);
            bookRt.anchorMax = new Vector2(0.5f, 0.5f);
            bookRt.sizeDelta = new Vector2(1120f, 680f);
            bookRt.anchoredPosition = new Vector2(0f, -12f);

            // Hai tai thẻ đánh dấu nhô lên phía trên bìa sổ.
            tabMainButton = CreateTabButton(bookRoot.transform, "Tab_MainQuest", activeFont,
                "NHIỆM VỤ CHÍNH", new Vector2(-310f, 358f), new Vector2(280f, 46f), out tabMainBg);
            tabMainButton.onClick.AddListener(() => SwitchTab(QuestBookTab.MainQuest, animate: true));

            tabStoryButton = CreateTabButton(bookRoot.transform, "Tab_StoryArchive", activeFont,
                "HỒ SƠ CỐT TRUYỆN", new Vector2(10f, 358f), new Vector2(310f, 46f), out tabStoryBg);
            tabStoryButton.onClick.AddListener(() => SwitchTab(QuestBookTab.StoryArchive, animate: true));

            // Lớp bìa da nâu sẫm làm nền ngoài cuốn sổ.
            GameObject coverObj = new GameObject("LeatherCover");
            coverObj.transform.SetParent(bookRoot.transform, false);
            RectTransform covRt = coverObj.AddComponent<RectTransform>();
            covRt.anchorMin = Vector2.zero;
            covRt.anchorMax = Vector2.one;
            covRt.offsetMin = Vector2.zero;
            covRt.offsetMax = Vector2.zero;
            coverObj.AddComponent<Image>().color = new Color(0.22f, 0.13f, 0.09f, 1f); // Bìa da tối màu (#382117)

            // Đường viền mạ vàng nằm phía trong bìa da.
            GameObject trimObj = new GameObject("GoldTrim");
            trimObj.transform.SetParent(coverObj.transform, false);
            RectTransform trimRt = trimObj.AddComponent<RectTransform>();
            trimRt.anchorMin = Vector2.zero;
            trimRt.anchorMax = Vector2.one;
            trimRt.offsetMin = new Vector2(8f, 8f);
            trimRt.offsetMax = new Vector2(-8f, -8f);
            trimObj.AddComponent<Image>().color = new Color(0.75f, 0.58f, 0.25f, 0.85f);

            // Trang giấy da bên trái (chiếm nửa trái khung sách).
            GameObject leftPage = new GameObject("LeftPage");
            leftPage.transform.SetParent(coverObj.transform, false);
            RectTransform lpRt = leftPage.AddComponent<RectTransform>();
            lpRt.anchorMin = new Vector2(0f, 0f);
            lpRt.anchorMax = new Vector2(0.5f, 1f);
            lpRt.offsetMin = new Vector2(14f, 14f);
            lpRt.offsetMax = new Vector2(-5f, -14f);
            leftPage.AddComponent<Image>().color = new Color(0.94f, 0.88f, 0.76f, 1f);

            // Trang giấy da bên phải (sẫm nhẹ hơn trang trái để tạo chiều sâu).
            GameObject rightPage = new GameObject("RightPage");
            rightPage.transform.SetParent(coverObj.transform, false);
            RectTransform rpRt = rightPage.AddComponent<RectTransform>();
            rpRt.anchorMin = new Vector2(0.5f, 0f);
            rpRt.anchorMax = new Vector2(1f, 1f);
            rpRt.offsetMin = new Vector2(5f, 14f);
            rpRt.offsetMax = new Vector2(-14f, -14f);
            rightPage.AddComponent<Image>().color = new Color(0.92f, 0.86f, 0.73f, 1f);

            // Bóng rãnh gáy sách chạy dọc ở chính giữa hai trang.
            GameObject spineObj = new GameObject("SpineShadow");
            spineObj.transform.SetParent(coverObj.transform, false);
            RectTransform spRt = spineObj.AddComponent<RectTransform>();
            spRt.anchorMin = new Vector2(0.5f, 0f);
            spRt.anchorMax = new Vector2(0.5f, 1f);
            spRt.sizeDelta = new Vector2(16f, -28f);
            spineObj.AddComponent<Image>().color = new Color(0.32f, 0.22f, 0.14f, 0.55f);

            // Màu mực tiêu đề (đỏ rượu) và nội dung (nâu mực cổ).
            Color inkHeader = new Color(0.54f, 0.11f, 0.15f, 1f);
            Color inkBody = new Color(0.16f, 0.10f, 0.07f, 1f);

            // Tạo tiêu đề và thân chữ cho trang trái (bật auto-size để không tràn trang).
            leftPageHeader = CreateText(leftPage.transform, "LeftHeader", activeFont, 28, TextAlignmentOptions.TopLeft,
                inkHeader, new Vector2(0f, 266f), new Vector2(486f, 46f));
            leftPageHeader.enableAutoSizing = true;
            leftPageHeader.fontSizeMin = 20;
            leftPageHeader.fontSizeMax = 28;
            leftPageBody = CreateText(leftPage.transform, "LeftBody", activeFont, 24, TextAlignmentOptions.TopLeft,
                inkBody, new Vector2(0f, -16f), new Vector2(486f, 496f));
            leftPageBody.textWrappingMode = TextWrappingModes.Normal;
            leftPageBody.enableAutoSizing = true;
            leftPageBody.fontSizeMin = 18;
            leftPageBody.fontSizeMax = 24;

            // Tạo tiêu đề và thân chữ cho trang phải (bật auto-size để không tràn trang).
            rightPageHeader = CreateText(rightPage.transform, "RightHeader", activeFont, 28, TextAlignmentOptions.TopLeft,
                inkHeader, new Vector2(0f, 266f), new Vector2(486f, 46f));
            rightPageHeader.enableAutoSizing = true;
            rightPageHeader.fontSizeMin = 20;
            rightPageHeader.fontSizeMax = 28;
            rightPageBody = CreateText(rightPage.transform, "RightBody", activeFont, 24, TextAlignmentOptions.TopLeft,
                inkBody, new Vector2(0f, -16f), new Vector2(486f, 496f));
            rightPageBody.textWrappingMode = TextWrappingModes.Normal;
            rightPageBody.enableAutoSizing = true;
            rightPageBody.fontSizeMin = 18;
            rightPageBody.fontSizeMax = 24;

            // Tấm lật trang 2 pha đặt trục xoay (pivot) ngay tại gáy giữa cuốn sổ.
            GameObject flapObj = new GameObject("PageTurnFlap");
            flapObj.transform.SetParent(coverObj.transform, false);
            turnFlapRect = flapObj.AddComponent<RectTransform>();
            turnFlapRect.anchorMin = new Vector2(0.5f, 0.5f);
            turnFlapRect.anchorMax = new Vector2(0.5f, 0.5f);
            turnFlapRect.pivot = new Vector2(0f, 0.5f);
            turnFlapRect.anchoredPosition = Vector2.zero;
            turnFlapRect.sizeDelta = new Vector2(540f, 650f);
            turnFlapImage = flapObj.AddComponent<Image>();
            turnFlapImage.color = new Color(0.95f, 0.89f, 0.77f, 0.98f);
            turnFlapImage.raycastTarget = false; // Không chặn thao tác chuột bên dưới
            flapObj.SetActive(false);

            // Thanh điều hướng dưới đáy cuốn sổ (nút lùi trang, tiến trang, số trang và nút đóng trên cùng).
            prevPageButton = CreateNavButton(bookRoot.transform, "PrevPageBtn", activeFont,
                "< Trang Trước", new Vector2(-380f, -304f), new Vector2(220f, 42f));
            prevPageButton.onClick.AddListener(TurnToPreviousSpread);

            nextPageButton = CreateNavButton(bookRoot.transform, "NextPageBtn", activeFont,
                "Trang Sau >", new Vector2(380f, -304f), new Vector2(220f, 42f));
            nextPageButton.onClick.AddListener(TurnToNextSpread);

            pageCounterText = CreateText(bookRoot.transform, "PageCounter", activeFont, 24, TextAlignmentOptions.Center,
                new Color(0.32f, 0.22f, 0.14f, 1f), new Vector2(0f, -304f), new Vector2(260f, 34f));

            closeButton = CreateNavButton(bookRoot.transform, "CloseBookBtn", activeFont,
                "[Tab / Esc] Đóng Sổ", new Vector2(415f, 358f), new Vector2(240f, 44f));
            closeButton.onClick.AddListener(Hide);

            // Mặc định ẩn sổ sau khi khởi tạo xong.
            overlayRoot.SetActive(false);

            // Tạo thêm nút tắt mở nhanh sổ nhiệm vụ ở góc trên phải HUD.
            EnsureHudQuickButton(canvasParent, activeFont);
        }

        // Tạo nút mở nhanh "[Tab / Q] SỔ NHIỆM VỤ" ghim trên HUD nếu chưa có.
        private void EnsureHudQuickButton(Transform canvasParent, TMP_FontAsset font)
        {
            // Bỏ qua nếu nút đã tồn tại hoặc thiếu canvas cha.
            if (hudQuickButton != null || canvasParent == null)
                return;

            // Neo nút vào góc trên bên phải màn hình, dưới khung chỉ số.
            GameObject go = new GameObject("QuestBook_HudQuickBtn");
            go.transform.SetParent(canvasParent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-16f, -294f);
            rt.sizeDelta = new Vector2(260f, 36f);

            hudQuickButtonBg = go.AddComponent<Image>();
            hudQuickButtonBg.color = new Color(0.24f, 0.16f, 0.11f, 0.94f);
            hudQuickButton = go.AddComponent<Button>();
            // Khi bấm nút nhanh, mở sổ nếu không bị modal khác khóa input và sổ đang đóng.
            hudQuickButton.onClick.AddListener(() =>
            {
                if (!ModalInputLock.IsInputBlocked && !isShowing)
                    Show(activeTab, animateFlip: false);
            });

            // Gắn nhãn phím tắt tiếng Việt lên nút HUD.
            TMP_Text lbl = CreateText(go.transform, "Label", font, 20, TextAlignmentOptions.Center,
                new Color(0.98f, 0.88f, 0.58f), Vector2.zero, new Vector2(248f, 32f));
            lbl.text = "[Tab / Q] SỔ NHIỆM VỤ";
        }

        // Làm nút mở sổ trên HUD phát sáng nhấp nháy trong khoảng thời gian chỉ định để nhắc người chơi.
        public void PulseOpenButton(float durationSeconds = 3.2f)
        {
            // Bỏ qua nếu thiếu ảnh nền nút, đang không Play mode hoặc object đang tắt.
            if (hudQuickButtonBg == null || !Application.isPlaying || !gameObject.activeInHierarchy)
                return;

            // Khởi động lại coroutine nếu hiệu ứng nhấp nháy trước đó vẫn còn chạy.
            if (pulseButtonCoroutine != null)
                StopCoroutine(pulseButtonCoroutine);
            pulseButtonCoroutine = StartCoroutine(PulseHudButtonRoutine(durationSeconds));
        }

        // Coroutine đổi màu nền nút mở sổ giữa nâu tối và vàng rực theo sóng sin.
        private IEnumerator PulseHudButtonRoutine(float duration)
        {
            Color normal = new Color(0.24f, 0.16f, 0.11f, 0.94f); // Màu nền bình thường của nút
            Color glow = new Color(0.84f, 0.62f, 0.18f, 1f); // Màu vàng nhấn khi phát sáng
            float t = 0f;
            // Lặp theo thời gian thực (unscaledDeltaTime) cho tới khi hết duration.
            while (t < duration && hudQuickButtonBg != null)
            {
                t += Time.unscaledDeltaTime;
                float p = 0.5f + 0.5f * Mathf.Sin(t * 7f);
                hudQuickButtonBg.color = Color.Lerp(normal, glow, p);
                // Chờ sang khung hình kế tiếp.
                yield return null;
            }
            // Trả màu nút về trạng thái mặc định và xóa tham chiếu coroutine.
            if (hudQuickButtonBg != null)
                hudQuickButtonBg.color = normal;
            pulseButtonCoroutine = null;
        }

        // Ẩn/hiện nút nhanh HUD theo pha game và lắng nghe phím tắt [Tab], [Q], [Esc], mũi tên/A/D.
        private void Update()
        {
            // Ẩn nút mở sổ trên màn hình Victory/GameOver để giao diện kết thúc gọn gàng.
            if (hudQuickButton != null && GameManager.Instance != null)
            {
                bool showQuick = GameManager.Instance.CurrentPhase != GamePhase.Victory &&
                                 GameManager.Instance.CurrentPhase != GamePhase.GameOver;
                if (hudQuickButton.gameObject.activeSelf != showQuick)
                    hudQuickButton.gameObject.SetActive(showQuick);
            }

            // Bỏ qua xử lý phím nếu chưa dựng UI hoặc không có thiết bị bàn phím.
            if (overlayRoot == null || Keyboard.current == null)
                return;

            // [Tab] hoặc [Q] bật/tắt Sổ Nhiệm Vụ bất cứ lúc nào trừ khi bị modal khác chặn hoặc đã kết thúc game.
            if (Keyboard.current.tabKey.wasPressedThisFrame || Keyboard.current.qKey.wasPressedThisFrame)
            {
                if (isShowing)
                {
                    // Tránh đóng ngay trong đúng frame vừa mở.
                    if (!Application.isPlaying || openedFrame != Time.frameCount)
                        Hide();
                }
                else if (!ModalInputLock.IsInputBlocked &&
                         (GameManager.Instance == null ||
                          (GameManager.Instance.CurrentPhase != GamePhase.GameOver &&
                           GameManager.Instance.CurrentPhase != GamePhase.Victory)))
                {
                    Show(activeTab, animateFlip: false);
                }
                return;
            }

            // Chỉ xử lý Esc và phím lật trang khi sổ đang mở.
            if (!isShowing)
                return;

            // Bỏ qua input phụ trong đúng frame sổ vừa mở.
            if (Application.isPlaying && openedFrame == Time.frameCount)
                return;

            // [Esc] đánh dấu đã tiêu thụ phím Escape trong frame rồi đóng sổ.
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                ModalInputLock.MarkEscapeConsumedThisFrame();
                Hide();
            }
            // Mũi tên phải / [D]: sang cặp trang hồ sơ kế tiếp, hoặc từ tab chính chuyển sang tab hồ sơ.
            else if (Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame)
            {
                if (activeTab == QuestBookTab.StoryArchive)
                    TurnToNextSpread();
                else
                    SwitchTab(QuestBookTab.StoryArchive, animate: true);
            }
            // Mũi tên trái / [A]: lùi về cặp trang trước, hoặc đang ở trang đầu hồ sơ thì quay về tab chính.
            else if (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame)
            {
                if (activeTab == QuestBookTab.StoryArchive && storySpreadIndex > 0)
                    TurnToPreviousSpread();
                else if (activeTab == QuestBookTab.StoryArchive)
                    SwitchTab(QuestBookTab.MainQuest, animate: true);
            }
        }

        // Mở sổ nhiệm vụ ở tab chỉ định, khóa input game qua ModalInputLock và phát âm mở sách.
        public void Show(QuestBookTab tab = QuestBookTab.MainQuest, bool animateFlip = false)
        {
            // Bỏ qua nếu UI sổ chưa khởi tạo.
            if (overlayRoot == null)
                return;

            // Chọn tab, bật hiển thị và đưa overlay lên lớp trên cùng của Canvas.
            activeTab = tab;
            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
            isShowing = true;
            openedFrame = Time.frameCount;
            // Chiếm khóa modal để tạm dừng di chuyển/tương tác thế giới phía sau.
            ModalInputLock.Acquire(ModalInputLock.QuestBook);
            if (Application.isPlaying)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Book_Open);

            // Nếu yêu cầu hiệu ứng lật trang thì chạy animation trước khi đổi nội dung ở giữa pha.
            if (animateFlip && Application.isPlaying && gameObject.activeInHierarchy)
            {
                StartPageTurnAnimation(forward: true, onMidpoint: RefreshCurrentPages);
            }
            else
            {
                // Cập nhật thẳng nội dung 2 trang.
                RefreshCurrentPages();
            }
        }

        // Đóng sổ, dừng hoạt ảnh lật trang đang chạy, nhả khóa modal và bắn sự kiện OnClosed.
        public void Hide()
        {
            // Hủy coroutine lật trang nếu đang dở dang và ẩn tấm giấy lật.
            if (turnAnimCoroutine != null)
            {
                StopCoroutine(turnAnimCoroutine);
                turnAnimCoroutine = null;
            }
            isTurningPage = false;
            if (turnFlapRect != null) turnFlapRect.gameObject.SetActive(false);

            // Ghi nhớ trạng thái cũ để chỉ bắn OnClosed khi thực sự chuyển từ mở sang đóng.
            bool wasShowing = isShowing;
            isShowing = false;
            if (overlayRoot != null)
                overlayRoot.SetActive(false);
            // Giải phóng khóa modal để người chơi điều khiển lại nhân vật.
            ModalInputLock.Release(ModalInputLock.QuestBook);
            if (wasShowing)
            {
                OnClosed?.Invoke();
            }
        }

        // Chuyển đổi giữa tab Nhiệm Vụ Chính và Hồ Sơ Cốt Truyện (có thể kèm hiệu ứng lật trang).
        public void SwitchTab(QuestBookTab newTab, bool animate = true)
        {
            // Nếu bấm lại đúng tab đang mở thì chỉ cần làm mới nội dung.
            if (activeTab == newTab)
            {
                RefreshCurrentPages();
                return;
            }

            // Chuyển sang StoryArchive là lật tới (forward), ngược lại là lật lùi.
            bool forward = newTab == QuestBookTab.StoryArchive;
            activeTab = newTab;
            if (Application.isPlaying)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Book_PageTurn);

            // Chạy hoạt ảnh lật nếu đang mở trong Play mode; nếu không thì đổi nội dung ngay.
            if (animate && Application.isPlaying && gameObject.activeInHierarchy && isShowing)
            {
                StartPageTurnAnimation(forward, RefreshCurrentPages);
            }
            else
            {
                RefreshCurrentPages();
            }
        }

        // Tính tổng số cặp trang (spread) của tab Hồ Sơ Cốt Truyện (tối thiểu luôn là 1 cặp).
        public int GetTotalStorySpreads()
        {
            List<StoryPageData> pages = BuildStoryPages();
            return Mathf.Max(1, Mathf.CeilToInt(pages.Count / 2f));
        }

        // Lật sang cặp trang hồ sơ kế tiếp nếu đang ở tab StoryArchive và chưa chạm trang cuối.
        public void TurnToNextSpread()
        {
            if (activeTab != QuestBookTab.StoryArchive)
                return;

            // Tính chỉ số cặp trang tối đa hợp lệ.
            int maxSpread = GetTotalStorySpreads() - 1;
            if (storySpreadIndex >= maxSpread)
                return;

            // Tăng chỉ số cặp trang, phát tiếng lật giấy và chạy hoạt ảnh lật tới.
            storySpreadIndex++;
            if (Application.isPlaying)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Book_PageTurn);
            if (Application.isPlaying && gameObject.activeInHierarchy && isShowing)
            {
                StartPageTurnAnimation(forward: true, onMidpoint: RefreshCurrentPages);
            }
            else
            {
                RefreshCurrentPages();
            }
        }

        // Lật về cặp trang hồ sơ trước đó nếu đang ở tab StoryArchive và không ở cặp trang đầu.
        public void TurnToPreviousSpread()
        {
            if (activeTab != QuestBookTab.StoryArchive || storySpreadIndex <= 0)
                return;

            // Giảm chỉ số cặp trang, phát tiếng lật giấy và chạy hoạt ảnh lật ngược.
            storySpreadIndex--;
            if (Application.isPlaying)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Book_PageTurn);
            if (Application.isPlaying && gameObject.activeInHierarchy && isShowing)
            {
                StartPageTurnAnimation(forward: false, onMidpoint: RefreshCurrentPages);
            }
            else
            {
                RefreshCurrentPages();
            }
        }

        // Làm mới màu tai thẻ, nội dung 2 trang giấy, trạng thái nút lật trang và bộ đếm số trang.
        public void RefreshCurrentPages()
        {
            // Bỏ qua nếu UI chưa được khởi tạo.
            if (overlayRoot == null)
                return;

            // Đổi màu tai thẻ theo tab đang chọn (đỏ cho Nhiệm Vụ Chính, xanh ngọc cho Hồ Sơ).
            Color activeTabCol = new Color(0.76f, 0.18f, 0.22f, 1f);
            Color inactiveTabCol = new Color(0.32f, 0.24f, 0.19f, 1f);
            if (tabMainBg != null) tabMainBg.color = activeTab == QuestBookTab.MainQuest ? activeTabCol : inactiveTabCol;
            if (tabStoryBg != null) tabStoryBg.color = activeTab == QuestBookTab.StoryArchive ? new Color(0.18f, 0.52f, 0.50f, 1f) : inactiveTabCol;

            if (activeTab == QuestBookTab.MainQuest)
            {
                // Lấy nội dung nhiệm vụ động từ QuestJournalManager (hoặc dùng nội dung mặc định nếu thiếu).
                MainQuestContent quest = QuestJournalManager.Instance != null
                    ? QuestJournalManager.Instance.BuildMainQuestContent()
                    : new MainQuestContent
                    {
                        headerTitleVn = "NHIỆM VỤ KHÁM PHÁ DINH THỰ",
                        whatToDoVn = "Khám phá các phòng và tìm trang bị sinh tồn.",
                        whereToGoVn = "Đi qua các cánh cửa từ Sảnh Chính.",
                        whatToFindVn = "Súng Lục, Áo Giáp, Giày Da.",
                        howToDoItVn = "WASD: Di chuyển | [E]: Tương tác | [Tab]: Mở sổ."
                    };

                // Điền mục 1 & 2 vào trang trái, mục 3 & 4 vào trang phải.
                leftPageHeader.text = quest.headerTitleVn;
                leftPageBody.text =
                    $"<b>1. CẦN LÀM GÌ</b>\n{quest.whatToDoVn}\n\n" +
                    $"<b>2. Ở ĐÂU</b>\n{quest.whereToGoVn}";

                rightPageHeader.text = "TIẾN ĐỘ & HƯỚNG DẪN";
                rightPageBody.text =
                    $"<b>3. CẦN KIẾM GÌ</b>\n{quest.whatToFindVn}\n\n" +
                    $"<b>4. LÀM NHƯ THẾ NÀO</b>\n{quest.howToDoItVn}";

                // Tab Nhiệm Vụ Chính chỉ có 2 trang nên ẩn nút lật trang.
                prevPageButton.gameObject.SetActive(false);
                nextPageButton.gameObject.SetActive(false);
                pageCounterText.text = "Trang 1–2 / 2";
            }
            else
            {
                // Dựng danh sách trang hồ sơ và giới hạn chỉ số spread trong phạm vi hợp lệ.
                List<StoryPageData> pages = BuildStoryPages();
                int totalSpreads = Mathf.Max(1, Mathf.CeilToInt(pages.Count / 2f));
                storySpreadIndex = Mathf.Clamp(storySpreadIndex, 0, totalSpreads - 1);

                // Tính chỉ số trang trái và trang phải của cặp trang hiện tại.
                int leftIdx = storySpreadIndex * 2;
                int rightIdx = leftIdx + 1;

                // Điền nội dung trang trái (hoặc gợi ý khám phá khi chưa có hồ sơ nào).
                if (leftIdx < pages.Count)
                {
                    leftPageHeader.text = pages[leftIdx].header;
                    leftPageBody.text = pages[leftIdx].body;
                }
                else
                {
                    leftPageHeader.text = "HỒ SƠ CỐT TRUYỆN";
                    leftPageBody.text = "Chưa có thư sự kiện nào được ghi nhận.\n\nHãy tìm các vật thể nhấp nháy màu vàng trong 7 Phòng Sự Kiện và nhấn [E] để đọc cốt truyện và tung xúc xắc!";
                }

                // Điền nội dung trang phải (hoặc ghi chú trống nếu tổng số trang là lẻ/0).
                if (rightIdx < pages.Count)
                {
                    rightPageHeader.text = pages[rightIdx].header;
                    rightPageBody.text = pages[rightIdx].body;
                }
                else
                {
                    rightPageHeader.text = "GHI CHÉP TRỐNG";
                    rightPageBody.text = pages.Count == 0
                        ? "Mọi câu chuyện phòng và kết quả tung xúc xắc sẽ được lưu trữ đầy đủ tại đây để bạn lật trang xem lại bất cứ lúc nào."
                        : "Tiếp tục khám phá các phòng còn lại để mở khóa trọn bộ 7 hồ sơ bí mật của dinh thự.";
                }

                // Bật/tắt nút lùi trang, tiến trang theo vị trí spread và cập nhật bộ đếm số trang.
                prevPageButton.gameObject.SetActive(storySpreadIndex > 0);
                nextPageButton.gameObject.SetActive(storySpreadIndex < totalSpreads - 1);
                pageCounterText.text = $"Trang {leftIdx + 1}–{rightIdx + 1} / {totalSpreads * 2}";
            }
        }

        // Cấu trúc gọn chứa tiêu đề và nội dung cho một trang hồ sơ đơn lẻ.
        private struct StoryPageData
        {
            public string header;
            public string body;
        }

        // Chuyển các mục StoryJournalEntry đã lưu thành danh sách trang, tự tách đôi nếu nội dung quá dài.
        private List<StoryPageData> BuildStoryPages()
        {
            List<StoryPageData> pages = new List<StoryPageData>();
            // Trả về danh sách rỗng nếu chưa có QuestJournalManager.
            if (QuestJournalManager.Instance == null)
                return pages;

            // Duyệt qua toàn bộ thư sự kiện đã được người chơi thu thập.
            foreach (StoryJournalEntry entry in QuestJournalManager.Instance.StoryEntries)
            {
                string header = $"{entry.roomDisplayNameVn.ToUpperInvariant()} — {entry.titleVn}";
                string fullBody =
                    $"{entry.storyBodyVn}\n\n" +
                    $"<b>{entry.diceSummaryVn}</b>\n" +
                    $"Kết quả: {entry.outcomeTextVn}";

                // Tự động chia đôi sang trang tiếp theo nếu câu chuyện dài hơn 440 ký tự.
                if (fullBody.Length <= 440)
                {
                    pages.Add(new StoryPageData { header = header, body = fullBody });
                }
                else
                {
                    // Tìm dấu cách gần mốc 360 để không cắt giữa một từ.
                    int splitAt = fullBody.LastIndexOf(' ', 360);
                    if (splitAt <= 120) splitAt = 360;
                    pages.Add(new StoryPageData
                    {
                        header = header,
                        body = fullBody.Substring(0, splitAt).Trim() + "..."
                    });
                    pages.Add(new StoryPageData
                    {
                        header = header + " (Tiếp)",
                        body = "..." + fullBody.Substring(splitAt).Trim()
                    });
                }
            }

            // Trả về toàn bộ các trang hồ sơ đã đóng gói.
            return pages;
        }

        // Khởi động coroutine hiệu ứng lật trang 2 pha (hủy hoạt ảnh cũ nếu đang chạy).
        private void StartPageTurnAnimation(bool forward, System.Action onMidpoint)
        {
            if (turnAnimCoroutine != null)
            {
                StopCoroutine(turnAnimCoroutine);
            }
            turnAnimCoroutine = StartCoroutine(PlayTwoPhasePageTurnRoutine(forward, onMidpoint));
        }

        // Coroutine giả lập tờ giấy lật qua gáy sách giữa: pha 1 gấp vào, giữa pha đổi chữ, pha 2 mở ra.
        private IEnumerator PlayTwoPhasePageTurnRoutine(bool forward, System.Action onMidpoint)
        {
            isTurningPage = true;
            // Bật tấm lật và đưa lên trên cùng nội dung hai trang.
            turnFlapRect.gameObject.SetActive(true);
            turnFlapRect.SetAsLastSibling();

            const float halfDuration = 0.17f; // Thời lượng mỗi nửa pha lật trang

            // Pha 1: Nhấc và gấp trang hướng về gáy sách ở giữa (scale.x từ 1 về gần 0).
            turnFlapRect.pivot = forward ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
            turnFlapRect.anchoredPosition = Vector2.zero;

            float t = 0f;
            while (t < halfDuration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / halfDuration);
                float eased = 1f - (1f - u) * (1f - u); // Đường cong giảm tốc mượt (ease-out)
                turnFlapRect.localScale = new Vector3(Mathf.Lerp(1f, 0.02f, eased), 1f, 1f);
                turnFlapImage.color = Color.Lerp(new Color(0.94f, 0.88f, 0.76f, 0.98f), new Color(0.68f, 0.58f, 0.45f, 0.98f), eased);
                // Chờ khung hình kế tiếp.
                yield return null;
            }

            // Điểm giữa: tráo nội dung văn bản hai trang phía dưới khi tấm giấy đang khép sát gáy.
            onMidpoint?.Invoke();

            // Pha 2: Trải tấm giấy sang phía đối diện của gáy sách (scale.x từ gần 0 lên 1).
            turnFlapRect.pivot = forward ? new Vector2(1f, 0.5f) : new Vector2(0f, 0.5f);
            turnFlapRect.anchoredPosition = Vector2.zero;

            t = 0f;
            while (t < halfDuration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / halfDuration);
                float eased = 1f - (1f - u) * (1f - u);
                turnFlapRect.localScale = new Vector3(Mathf.Lerp(0.02f, 1f, eased), 1f, 1f);
                turnFlapImage.color = Color.Lerp(new Color(0.68f, 0.58f, 0.45f, 0.98f), new Color(0.94f, 0.88f, 0.76f, 0.98f), eased);
                // Chờ khung hình kế tiếp.
                yield return null;
            }

            // Ẩn tấm lật, đặt lại tỷ lệ và xóa cờ trạng thái.
            turnFlapRect.gameObject.SetActive(false);
            turnFlapRect.localScale = Vector3.one;
            isTurningPage = false;
            turnAnimCoroutine = null;
        }

        // Helper tạo nhãn TextMeshProUGUI căn giữa neo, không nhận raycast chuột.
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
            // Gán font nếu tồn tại để giữ font Gothic thống nhất.
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        // Helper tạo nút tai thẻ phía trên bìa sổ và xuất ra Image nền để đổi màu active/inactive.
        private static Button CreateTabButton(
            Transform parent, string name, TMP_FontAsset font, string label,
            Vector2 pos, Vector2 sizeDelta, out Image bgImage)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            bgImage = go.AddComponent<Image>();
            bgImage.color = new Color(0.32f, 0.24f, 0.19f, 1f);
            Button btn = go.AddComponent<Button>();
            TMP_Text txt = CreateText(go.transform, "Label", font, 24, TextAlignmentOptions.Center,
                new Color(0.98f, 0.93f, 0.82f), Vector2.zero, sizeDelta);
            txt.text = label;
            return btn;
        }

        // Helper tạo nút điều hướng (Trang Trước / Trang Sau / Đóng Sổ) trên khung cuốn sổ.
        private static Button CreateNavButton(
            Transform parent, string name, TMP_FontAsset font, string label,
            Vector2 pos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            go.AddComponent<Image>().color = new Color(0.28f, 0.18f, 0.12f, 0.95f);
            Button btn = go.AddComponent<Button>();
            TMP_Text txt = CreateText(go.transform, "Label", font, 22, TextAlignmentOptions.Center,
                new Color(0.98f, 0.90f, 0.72f), Vector2.zero, sizeDelta);
            txt.text = label;
            return btn;
        }
    }
}
