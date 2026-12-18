using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using HauntedMansion.Audio;
using HauntedMansion.Core;
using HauntedMansion.Events;
using HauntedMansion.Items;
using HauntedMansion.Player;

namespace HauntedMansion.UI
{
    // Giao diện hộp thoại thử thách nhanh không dùng xúc xắc (Micro-Challenge) dùng chung cho:
    // - Rương Áo Giáp Gác Mái: Khóa cổ tự 4 ô Lights-Out
    // - Rương Giày Phòng Thí Nghiệm: Ghi nhớ chuỗi 4 bình thuốc phát sáng
    // - Cả 4 Thẻ phục kích bất ngờ trong dinh thự:
    //   * ShadowHand: Bấm liên tục [Space]/[E] kéo đầy thanh giằng co
    //   * SwallowingDarkness: Canh thời điểm vạch rơi đúng vùng vàng (2 lần)
    //   * CryptScream: Bấm đúng chuỗi 3 phím phản xạ W/A/S/D
    //   * RottenFloorboards: Chọn nhanh tấm ván chắc [1/2/3] trước khi hết giờ
    public class MicroChallengeModalView : MonoBehaviour
    {
        // Liệt kê các chế độ thử thách mà hộp thoại có thể vận hành.
        private enum ChallengeMode
        {
            None, // Không chạy thử thách nào
            AtticLightsOut, // Giải đố bật sáng 4 ấn ký cổ tự ở Gác Mái
            LabPotionSequence, // Ghi nhớ thứ tự 4 bình thuốc ở Phòng Thí Nghiệm
            AmbushShadowHand, // Bấm nhanh [Space]/[E] chống bàn tay bóng tối
            AmbushSwallowingDarkness, // Canh nhịp vùng vàng trước bóng tối nuốt chửng
            AmbushCryptScream, // Nhấn chuỗi 3 phím W/A/S/D định tâm trước tiếng thét
            AmbushRottenFloorboards // Chọn nhanh tấm ván an toàn trên sàn mục
        }

        private static readonly string[] VialNames = { "1. LAM", "2. LỤC", "3. VÀNG", "4. ĐỎ" }; // Nhãn tên 4 bình thuốc
        private static readonly Color[] VialColorsDim = // Màu dịu khi bình thuốc đang tắt
        {
            new Color(0.14f, 0.28f, 0.48f, 1f),
            new Color(0.14f, 0.42f, 0.22f, 1f),
            new Color(0.46f, 0.36f, 0.12f, 1f),
            new Color(0.48f, 0.14f, 0.18f, 1f)
        };
        private static readonly Color[] VialColorsBright = // Màu sáng rực khi bình thuốc phát sáng hoặc được bấm
        {
            new Color(0.35f, 0.72f, 1.00f, 1f),
            new Color(0.50f, 1.00f, 0.36f, 1f),
            new Color(1.00f, 0.86f, 0.32f, 1f),
            new Color(1.00f, 0.36f, 0.40f, 1f)
        };

        private static readonly char[] DirectionKeys = { 'W', 'A', 'S', 'D' }; // Bộ 4 phím hướng dùng cho CryptScream

        private GameObject overlayRoot; // Panel phủ toàn màn hình làm gốc của modal
        private TMP_Text titleText; // Tiêu đề chính của thử thách
        private TMP_Text subtitleText; // Mô tả ngắn hướng dẫn cách chơi
        private TMP_Text statusText; // Thông báo trạng thái, gợi ý hoặc kết quả thắng/thua
        private TMP_Text counterText; // Dòng đếm lượt, bước nhập hoặc thời gian còn lại

        // Hàng 4 ô dùng chung (LightsOut / Bình thuốc / Chuỗi phím CryptScream)
        private GameObject slotsContainer;
        private readonly Button[] slotButtons = new Button[4];
        private readonly Image[] slotImages = new Image[4];
        private readonly TMP_Text[] slotLabels = new TMP_Text[4];

        // Hàng 3 tấm ván (RottenFloorboards)
        private GameObject plankContainer;
        private readonly Button[] plankButtons = new Button[3];
        private readonly Image[] plankImages = new Image[3];
        private readonly TMP_Text[] plankLabels = new TMP_Text[3];

        // Khung thanh tiến trình / thanh canh nhịp (ShadowHand / SwallowingDarkness / Bộ đếm giờ)
        private GameObject barContainer;
        private RectTransform barTrackRect;
        private RectTransform barFillRect;
        private Image barFillImage;
        private RectTransform barZoneRect;
        private RectTransform barMarkerRect;
        private Button barActionButton;
        private TMP_Text barActionLabel;

        private Button retryButton; // Nút thử lại khi thua ở thử thách mở rương tùy chọn
        private Button cancelButton; // Nút để sau (chỉ hiện với thử thách không bắt buộc)

        private ChallengeMode currentMode = ChallengeMode.None; // Chế độ thử thách đang chạy
        private PlayerStats activeStats; // Chỉ số người chơi dùng để tính độ khó hoặc trừ sát thương
        private InventoryManager activeInv; // Kho đồ người chơi (phục vụ tính tốc độ hiệu dụng)
        private Action<bool> onCompleted; // Callback trả về true nếu thắng, false nếu thua hoặc hủy
        private bool isShowing = false; // Cờ cho biết modal đang mở
        private bool isMandatory = false; // True nếu là thẻ phục kích bắt buộc không được nhấn Esc hủy
        private bool isResolvingEnd = false; // True khi đang chạy hiệu ứng chờ kết thúc thắng/thua để khóa input
        private bool isFailedWaitRetry = false; // True khi đã thất bại ở rương tùy chọn và chờ bấm thử lại
        private int openedFrame = -1; // Frame mở modal để không nhận phím sót lại từ frame trước
        private Coroutine activeCoroutine; // Tham chiếu coroutine đang chạy (ví dụ chiếu chuỗi bình thuốc)

        // Trạng thái giải đố Lights-Out ở Gác Mái
        private readonly bool[] runeLit = new bool[4];
        private int movesLeft = 6;
        private int maxMoves = 6;

        // Trạng thái chuỗi bình thuốc ở Phòng Thí Nghiệm
        private readonly int[] potionSequence = new int[4];
        private int potionInputIndex = 0;
        private bool isPlayingSequence = false;
        private float stepDuration = 0.46f;
        private bool labPenalizedThisAttempt = false;

        // Trạng thái các thẻ phục kích ngẫu nhiên
        private float timerRemaining = 0f;
        private float maxTimer = 3.8f;
        private float struggle01 = 0.35f;
        private float marker01 = 0f;
        private float markerDir = 1f;
        private float zoneMin01 = 0.36f;
        private float zoneMax01 = 0.64f;
        private int timingHitsNeeded = 2;
        private int timingHitsGot = 0;
        private int timingMissesLeft = 3;

        private readonly int[] keySeqTargets = new int[3]; // Chỉ số 3 phím hướng mục tiêu của CryptScream
        private int keySeqIdx = 0; // Bước hiện tại người chơi đang cần nhấn
        private int safePlankIdx = 0; // Chỉ số tấm ván chắc an toàn (0..2)

        public bool IsShowing => isShowing && overlayRoot != null && overlayRoot.activeSelf; // Trả về true khi hộp thoại đang mở và active

        // Đảo trạng thái đèn của ô index và hai ô kề bên trái/phải theo luật Lights-Out.
        public static void ToggleLightsOut(bool[] state, int index)
        {
            // Kiểm tra an toàn mảng null hoặc chỉ số nằm ngoài biên.
            if (state == null || index < 0 || index >= state.Length)
                return;

            // Đảo ô được chọn và hai ô lân cận nếu nằm trong mảng.
            state[index] = !state[index];
            if (index - 1 >= 0) state[index - 1] = !state[index - 1];
            if (index + 1 < state.Length) state[index + 1] = !state[index + 1];
        }

        // Kiểm tra toàn bộ các ô trong mảng trạng thái Lights-Out đã sáng hết chưa.
        public static bool AreAllLit(bool[] state)
        {
            // Mảng null hoặc rỗng được coi là chưa hoàn thành.
            if (state == null || state.Length == 0)
                return false;

            // Chỉ cần gặp một ô đang tắt (false) thì trả về false ngay.
            for (int i = 0; i < state.Length; i++)
            {
                if (!state[i]) return false;
            }
            // Tất cả đều sáng -> trả về true.
            return true;
        }

        // Khởi tạo toàn bộ khung UI dùng chung cho cả 6 loại Micro-Challenge (chỉ tạo 1 lần).
        public void Initialize(Transform canvasParent, TMP_FontAsset font)
        {
            // Đã dựng sẵn UI thì thoát sớm để tránh nhân đôi object.
            if (overlayRoot != null)
                return;

            // Ưu tiên font truyền vào, nếu null thì dùng font mặc định của TMP.
            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            // Tạo lớp phủ tối toàn màn hình.
            overlayRoot = new GameObject("MicroChallenge_Overlay");
            overlayRoot.transform.SetParent(canvasParent, false);
            RectTransform rootRt = overlayRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // Nền đen xanh bán trong suốt làm nổi bật hộp thoại trung tâm.
            Image dim = overlayRoot.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.05f, 0.85f);

            // Tạo khung thẻ trung tâm kích thước 780x470 kèm viền vàng đồng.
            GameObject card = CreatePanel(overlayRoot.transform, "Card", Vector2.zero, new Vector2(780f, 470f), new Color(0.11f, 0.12f, 0.16f, 0.98f));
            AddOutline(card, new Color(0.58f, 0.44f, 0.24f, 1f), 3f);

            // Tạo 3 dòng chữ phần đầu thẻ: Tiêu đề, Hướng dẫn và Bộ đếm.
            titleText = CreateText(card.transform, "Title", activeFont, 31, TextAlignmentOptions.Center,
                new Color(0.96f, 0.84f, 0.48f, 1f), new Vector2(0f, 194f), new Vector2(720f, 40f));

            subtitleText = CreateText(card.transform, "Subtitle", activeFont, 21, TextAlignmentOptions.Center,
                new Color(0.86f, 0.88f, 0.92f, 1f), new Vector2(0f, 146f), new Vector2(720f, 48f));

            counterText = CreateText(card.transform, "Counter", activeFont, 22, TextAlignmentOptions.Center,
                new Color(0.65f, 0.95f, 0.55f, 1f), new Vector2(0f, 102f), new Vector2(680f, 30f));

            // Hàng 4 ô vuông (dùng cho LightsOut, Bình thuốc Phòng thí nghiệm, chuỗi phím CryptScream).
            slotsContainer = new GameObject("Slots4Container");
            slotsContainer.transform.SetParent(card.transform, false);
            RectTransform scRt = slotsContainer.AddComponent<RectTransform>();
            scRt.anchoredPosition = new Vector2(0f, 10f);
            scRt.sizeDelta = new Vector2(680f, 140f);

            // Vòng lặp dựng 4 nút ô cách đều nhau theo trục X.
            for (int i = 0; i < 4; i++)
            {
                int idx = i; // Chụp giá trị biến cục bộ cho lambda onClick
                float xPos = -225f + i * 150f;
                GameObject sGo = new GameObject($"Slot_{i}");
                sGo.transform.SetParent(slotsContainer.transform, false);
                RectTransform rt = sGo.AddComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(xPos, 0f);
                rt.sizeDelta = new Vector2(128f, 120f);
                Image img = sGo.AddComponent<Image>();
                img.color = new Color(0.20f, 0.22f, 0.28f, 1f);
                AddOutline(sGo, new Color(0.55f, 0.50f, 0.40f, 1f), 2f);
                Button btn = sGo.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() => OnSlotClicked(idx));

                TMP_Text lbl = CreateText(sGo.transform, "Label", activeFont, 24, TextAlignmentOptions.Center,
                    Color.white, Vector2.zero, new Vector2(118f, 104f));

                slotButtons[i] = btn;
                slotImages[i] = img;
                slotLabels[i] = lbl;
            }

            // Hàng 3 tấm ván (dùng cho thẻ RottenFloorboards).
            plankContainer = new GameObject("Planks3Container");
            plankContainer.transform.SetParent(card.transform, false);
            RectTransform pcRt = plankContainer.AddComponent<RectTransform>();
            pcRt.anchoredPosition = new Vector2(0f, 10f);
            pcRt.sizeDelta = new Vector2(680f, 140f);

            // Vòng lặp dựng 3 nút tấm ván cách đều nhau theo trục X.
            for (int i = 0; i < 3; i++)
            {
                int idx = i; // Chụp biến cục bộ tránh closure bắt nhầm giá trị cuối
                float xPos = -205f + i * 205f;
                GameObject pGo = new GameObject($"Plank_{i}");
                pGo.transform.SetParent(plankContainer.transform, false);
                RectTransform rt = pGo.AddComponent<RectTransform>();
                rt.anchoredPosition = new Vector2(xPos, 0f);
                rt.sizeDelta = new Vector2(174f, 118f);
                Image img = pGo.AddComponent<Image>();
                img.color = new Color(0.32f, 0.20f, 0.14f, 1f);
                AddOutline(pGo, new Color(0.60f, 0.45f, 0.28f, 1f), 2f);
                Button btn = pGo.AddComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(() => OnPlankClicked(idx));

                TMP_Text lbl = CreateText(pGo.transform, "Label", activeFont, 23, TextAlignmentOptions.Center,
                    Color.white, Vector2.zero, new Vector2(160f, 104f));

                plankButtons[i] = btn;
                plankImages[i] = img;
                plankLabels[i] = lbl;
            }

            // Khung chứa thanh tiến trình / thanh canh nhịp và nút hành động.
            barContainer = new GameObject("BarContainer");
            barContainer.transform.SetParent(card.transform, false);
            RectTransform bcRt = barContainer.AddComponent<RectTransform>();
            bcRt.anchoredPosition = new Vector2(0f, -6f);
            bcRt.sizeDelta = new Vector2(660f, 170f);

            // Đường ray nền của thanh.
            GameObject trackGo = CreatePanel(barContainer.transform, "Track", new Vector2(0f, 24f), new Vector2(580f, 40f), new Color(0.05f, 0.05f, 0.08f, 1f));
            AddOutline(trackGo, new Color(0.45f, 0.48f, 0.58f, 1f), 2f);
            barTrackRect = trackGo.GetComponent<RectTransform>();

            // Phần fill xanh lá neo pivot bên trái để giãn ngang theo tỉ lệ lực kéo.
            GameObject fillGo = CreatePanel(trackGo.transform, "Fill", new Vector2(-286f, 0f), new Vector2(0f, 32f), new Color(0.55f, 1f, 0.25f, 0.9f));
            barFillRect = fillGo.GetComponent<RectTransform>();
            barFillRect.pivot = new Vector2(0f, 0.5f);
            barFillRect.anchoredPosition = new Vector2(-286f, 0f);
            barFillImage = fillGo.GetComponent<Image>();

            // Vùng vàng chuẩn (sweet-spot) dùng cho SwallowingDarkness.
            GameObject zoneGo = CreatePanel(trackGo.transform, "SweetZone", Vector2.zero, new Vector2(140f, 36f), new Color(0.98f, 0.80f, 0.22f, 0.55f));
            AddOutline(zoneGo, new Color(1f, 0.92f, 0.45f, 1f), 1.5f);
            barZoneRect = zoneGo.GetComponent<RectTransform>();

            // Vạch con trỏ di chuyển qua lại trên thanh canh nhịp.
            GameObject markerGo = CreatePanel(trackGo.transform, "Marker", Vector2.zero, new Vector2(12f, 48f), new Color(0.55f, 1f, 0.25f, 1f));
            AddOutline(markerGo, Color.black, 1.5f);
            barMarkerRect = markerGo.GetComponent<RectTransform>();

            // Nút bấm tương tác tương đương phím [Space / E] cho ShadowHand và SwallowingDarkness.
            barActionButton = CreateButton(barContainer.transform, "ActionBtn", activeFont,
                "[Space / CHUỘT]", new Color(0.68f, 0.16f, 0.20f, 1f), Color.white,
                new Vector2(0f, -46f), new Vector2(320f, 52f));
            barActionButton.onClick.AddListener(HandleBarActionTrigger);
            barActionLabel = barActionButton.GetComponentInChildren<TMP_Text>();

            // Dòng trạng thái phản hồi ở gần đáy thẻ.
            statusText = CreateText(card.transform, "Status", activeFont, 22, TextAlignmentOptions.Center,
                new Color(0.94f, 0.90f, 0.82f, 1f), new Vector2(0f, -138f), new Vector2(720f, 44f));

            // Nút thử lại (màu xanh lá) và nút để sau (màu nâu xám).
            retryButton = CreateButton(card.transform, "RetryBtn", activeFont,
                "[R] THỬ LẠI", new Color(0.18f, 0.42f, 0.22f, 1f), Color.white,
                new Vector2(-120f, -194f), new Vector2(210f, 44f));
            retryButton.onClick.AddListener(HandleRetryClicked);

            cancelButton = CreateButton(card.transform, "CancelBtn", activeFont,
                "[Esc] ĐỂ SAU", new Color(0.32f, 0.24f, 0.20f, 1f), new Color(0.95f, 0.90f, 0.80f, 1f),
                new Vector2(120f, -194f), new Vector2(210f, 44f));
            cancelButton.onClick.AddListener(() => CancelAndClose());

            // Mặc định ẩn modal khi chưa sử dụng.
            overlayRoot.SetActive(false);
        }

        // Mở thử thách giải đố Lights-Out cho rương Áo Giáp ở Gác Mái (có thể hủy và thử lại).
        public void ShowAtticLightsOut(PlayerStats stats, Action<bool> completedCallback)
        {
            // Nếu UI chưa được khởi tạo thì trả thắng ngay để không khóa tiến trình chơi.
            if (overlayRoot == null)
            {
                completedCallback?.Invoke(true);
                return;
            }

            // Chuẩn bị giao diện không bắt buộc; Tinh Thần >= 4 sẽ được cho 8 lượt thay vì 6 lượt.
            PrepareShow(ChallengeMode.AtticLightsOut, stats, null, mandatory: false, completedCallback);
            maxMoves = (stats != null && stats.Sanity >= 4) ? 8 : 6;
            SetupAtticAttempt();
        }

        // Mở thử thách ghi nhớ chuỗi 4 bình thuốc cho rương Giày Da ở Phòng Thí Nghiệm.
        public void ShowLabPotionSequence(PlayerStats stats, Action<bool> completedCallback)
        {
            // Nếu UI chưa sẵn sàng thì cho qua để tránh kẹt game.
            if (overlayRoot == null)
            {
                completedCallback?.Invoke(true);
                return;
            }

            // Chuẩn bị giao diện không bắt buộc; Tinh Thần >= 4 làm đèn chớp chậm hơn cho dễ nhớ.
            PrepareShow(ChallengeMode.LabPotionSequence, stats, null, mandatory: false, completedCallback);
            stepDuration = (stats != null && stats.Sanity >= 4) ? 0.62f : 0.46f;
            labPenalizedThisAttempt = false; // Mỗi lần mở rương chỉ phạt tối đa 1 lần nếu nhập sai
            SetupLabAttempt();
        }

        // Mở thử thách bắt buộc ứng với một thẻ phục kích ngẫu nhiên trong dinh thự.
        public void ShowAmbushChallenge(
            RandomMansionCardDefinition def,
            PlayerStats stats,
            InventoryManager inv,
            Action<bool> completedCallback)
        {
            // Nếu chưa khởi tạo UI thì trả thất bại (false) để caller xử lý mặc định.
            if (overlayRoot == null)
            {
                completedCallback?.Invoke(false);
                return;
            }

            // Ánh xạ mã thẻ phục kích sang chế độ Micro-Challenge tương ứng.
            ChallengeMode mode = def.cardId switch
            {
                RandomMansionCardId.ShadowHand => ChallengeMode.AmbushShadowHand,
                RandomMansionCardId.SwallowingDarkness => ChallengeMode.AmbushSwallowingDarkness,
                RandomMansionCardId.CryptScream => ChallengeMode.AmbushCryptScream,
                _ => ChallengeMode.AmbushRottenFloorboards
            };

            // Đánh dấu bắt buộc (mandatory: true) để người chơi không thể nhấn Esc né thẻ phục kích.
            PrepareShow(mode, stats, inv, mandatory: true, completedCallback);
            SetupAmbushAttempt(def);
        }

        // Đóng hộp thoại, dừng coroutine đang chạy, gỡ khóa modal và tùy chọn gọi callback hủy.
        public void Hide(bool invokeCancel = false)
        {
            // Dừng ngay coroutine còn đang chạy (nếu có) để tránh callback muộn sau khi đóng.
            if (activeCoroutine != null)
            {
                StopCoroutine(activeCoroutine);
                activeCoroutine = null;
            }

            // Lưu lại trạng thái đang hiển thị cũ rồi đặt lại các cờ nội bộ.
            bool wasShowing = isShowing;
            isShowing = false;
            isResolvingEnd = false;
            isPlayingSequence = false;
            currentMode = ChallengeMode.None;

            // Chỉ giữ callback để báo hủy (false) khi invokeCancel được bật.
            Action<bool> cb = invokeCancel ? onCompleted : null;
            onCompleted = null;

            // Ẩn overlay và gỡ khóa input toàn cục.
            if (overlayRoot != null)
                overlayRoot.SetActive(false);

            ModalInputLock.Release(ModalInputLock.MicroChallenge);
            // Báo về caller nếu trước đó hộp thoại đang mở và có callback hủy.
            if (wasShowing && cb != null)
                cb.Invoke(false);
        }

        // Đảm bảo đóng sạch và gỡ khóa input nếu component bị vô hiệu hóa khi đang mở.
        private void OnDisable()
        {
            if (isShowing)
                Hide(invokeCancel: false);
        }

        // Đảm bảo gỡ khóa modal nếu object bị hủy khi đang hiển thị.
        private void OnDestroy()
        {
            if (isShowing)
                ModalInputLock.Release(ModalInputLock.MicroChallenge);
        }

        // Dọn dẹp trạng thái hiển thị cũ, bật overlay lên trên cùng, khóa input và phát tiếng mở sách.
        private void PrepareShow(
            ChallengeMode mode,
            PlayerStats stats,
            InventoryManager inv,
            bool mandatory,
            Action<bool> callback)
        {
            // Hủy coroutine của phiên trước nếu vẫn còn chạy.
            if (activeCoroutine != null)
            {
                StopCoroutine(activeCoroutine);
                activeCoroutine = null;
            }

            // Lưu ngữ cảnh của thử thách mới và đặt lại các cờ điều khiển.
            currentMode = mode;
            activeStats = stats;
            activeInv = inv;
            isMandatory = mandatory;
            onCompleted = callback;
            isShowing = true;
            isResolvingEnd = false;
            isFailedWaitRetry = false;
            openedFrame = Time.frameCount;

            // Ẩn toàn bộ nhóm điều khiển con và bật lại 4 slot phòng trường hợp trước đó slot[3] bị ẩn.
            slotsContainer.SetActive(false);
            for (int i = 0; i < 4; i++)
            {
                if (slotButtons[i] != null)
                    slotButtons[i].gameObject.SetActive(true);
            }
            plankContainer.SetActive(false);
            barContainer.SetActive(false);
            retryButton.gameObject.SetActive(false);
            cancelButton.gameObject.SetActive(!mandatory); // Chỉ cho nút Để sau khi không bắt buộc

            // Đưa overlay lên lớp hiển thị trên cùng, đăng ký khóa input và phát SFX mở sách.
            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
            ModalInputLock.Acquire(ModalInputLock.MicroChallenge);
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Book_Open);
        }

        // Xử lý người chơi chủ động đóng thử thách tùy chọn để giải quyết sau.
        private void CancelAndClose()
        {
            // Thử thách phục kích bắt buộc không cho phép đóng bỏ qua.
            if (isMandatory)
                return;
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
            Hide(invokeCancel: true);
        }

        // Xử lý nhấn nút hoặc phím [R] thử lại sau khi thất bại ở rương Gác Mái hoặc Phòng Thí Nghiệm.
        private void HandleRetryClicked()
        {
            // Chỉ nhận thử lại khi thực sự đang ở trạng thái chờ thử lại và chưa chốt kết thúc.
            if (!isFailedWaitRetry || isResolvingEnd)
                return;

            isFailedWaitRetry = false;
            retryButton.gameObject.SetActive(false);
            // Khởi tạo lại màn chơi tương ứng với chế độ hiện tại.
            if (currentMode == ChallengeMode.AtticLightsOut)
                SetupAtticAttempt();
            else if (currentMode == ChallengeMode.LabPotionSequence)
                SetupLabAttempt();
        }

        // Sinh một thế cờ Lights-Out luôn giải được bằng cách bắt đầu từ cả 4 đèn sáng rồi đảo ngẫu nhiên 2–3 bước.
        private void SetupAtticAttempt()
        {
            titleText.text = "KHÓA CỔ TỰ GÁC MÁI — ÁO GIÁP GIA CỐ";
            subtitleText.text = "Thắp sáng cả 4 ấn ký cổ tự! Bấm ô [1–4] sẽ đảo trạng thái chính nó và các ô kề bên.";
            movesLeft = maxMoves;
            isFailedWaitRetry = false;
            retryButton.gameObject.SetActive(false);

            // Bắt đầu từ trạng thái đích (tất cả sáng) rồi xáo ngược để bảo đảm luôn có lời giải.
            for (int i = 0; i < 4; i++) runeLit[i] = true;
            int first = UnityEngine.Random.Range(0, 4);
            int second = (first + UnityEngine.Random.Range(1, 4)) % 4;
            ToggleLightsOut(runeLit, first);
            ToggleLightsOut(runeLit, second);
            // Xác suất 50% đảo thêm bước thứ 3 để thế cờ đa dạng hơn.
            if (UnityEngine.Random.value < 0.5f)
            {
                int third = (second + UnityEngine.Random.Range(1, 3)) % 4;
                ToggleLightsOut(runeLit, third);
            }
            // Nếu vô tình quay lại cả 4 đèn sáng thì đảo ô 0 để người chơi luôn phải giải ít nhất 1 bước.
            if (AreAllLit(runeLit)) ToggleLightsOut(runeLit, 0);

            slotsContainer.SetActive(true);
            statusText.text = "Nhấn phím [1–4] hoặc nhấp chuột vào các ấn ký để thắp sáng đủ 4 ô!";
            statusText.color = new Color(0.94f, 0.90f, 0.82f, 1f);
            RefreshAtticVisuals();
        }

        // Cập nhật bộ đếm lượt, màu sắc, chữ và khả năng tương tác của 4 ô ấn ký cổ tự.
        private void RefreshAtticVisuals()
        {
            counterText.text = $"Lượt còn lại: {movesLeft}/{maxMoves}";
            // Đổi màu chữ bộ đếm sang đỏ cảnh báo khi chỉ còn <= 2 lượt.
            counterText.color = movesLeft <= 2 ? new Color(1f, 0.45f, 0.42f, 1f) : new Color(0.65f, 0.95f, 0.55f, 1f);

            for (int i = 0; i < 4; i++)
            {
                bool on = runeLit[i];
                // Khóa nút khi đang chờ thử lại hoặc đang chạy hiệu ứng kết thúc.
                slotButtons[i].interactable = !isFailedWaitRetry && !isResolvingEnd;
                slotImages[i].color = on
                    ? new Color(0.84f, 0.64f, 0.22f, 1f)
                    : new Color(0.16f, 0.17f, 0.22f, 1f);
                slotLabels[i].text = on ? $"[{i + 1}]\nSÁNG" : $"[{i + 1}]\nTẮT";
                slotLabels[i].color = on ? new Color(0.10f, 0.08f, 0.04f, 1f) : new Color(0.75f, 0.78f, 0.84f, 1f);
            }
        }

        // Sinh ngẫu nhiên chuỗi 4 bình thuốc mới và bắt đầu coroutine trình chiếu để người chơi ghi nhớ.
        private void SetupLabAttempt()
        {
            titleText.text = "BÀN BÌNH ĐỘC PHÒNG THÍ NGHIỆM — GIÀY DA";
            subtitleText.text = "Ghi nhớ chuỗi 4 bình thuốc phát sáng rồi lặp lại đúng thứ tự bằng chuột hoặc phím [1–4]!";
            isFailedWaitRetry = false;
            retryButton.gameObject.SetActive(false);

            // Chọn ngẫu nhiên 4 bước từ 4 bình (có thể lặp lại cùng một bình).
            for (int i = 0; i < 4; i++)
                potionSequence[i] = UnityEngine.Random.Range(0, 4);

            potionInputIndex = 0;
            slotsContainer.SetActive(true);
            activeCoroutine = StartCoroutine(PlayPotionSequenceRoutine());
        }

        // Coroutine lần lượt làm sáng 4 bình theo thứ tự potionSequence bằng thời gian thực (unscaled).
        private IEnumerator PlayPotionSequenceRoutine()
        {
            // Khóa nút bấm trong lúc đang trình chiếu chuỗi mẫu.
            isPlayingSequence = true;
            counterText.text = "Hãy quan sát thứ tự bình phát sáng...";
            counterText.color = new Color(0.95f, 0.84f, 0.45f, 1f);
            statusText.text = "Đang trình chiếu chuỗi giả kim...";
            statusText.color = new Color(0.86f, 0.88f, 0.92f, 1f);
            SetLabButtonsDim(interactable: false);

            // Nghỉ ngắn 0.45s để người chơi kịp nhìn lên bàn bình thuốc.
            yield return new WaitForSecondsRealtime(0.45f);

            // Chớp sáng lần lượt từng bình trong chuỗi 4 bước.
            for (int step = 0; step < 4; step++)
            {
                int vialIdx = potionSequence[step];
                slotImages[vialIdx].color = VialColorsBright[vialIdx];
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Hover);
                yield return new WaitForSecondsRealtime(stepDuration);
                slotImages[vialIdx].color = VialColorsDim[vialIdx];
                yield return new WaitForSecondsRealtime(0.18f);
            }

            // Mở khóa các nút để người chơi bắt đầu nhập lại chuỗi.
            isPlayingSequence = false;
            SetLabButtonsDim(interactable: true);
            counterText.text = $"Bước nhập: 0/4";
            counterText.color = new Color(0.65f, 0.95f, 0.55f, 1f);
            statusText.text = "Đến lượt bạn! Nhấn đúng chuỗi 4 bình thuốc theo thứ tự vừa thấy.";
            statusText.color = new Color(0.94f, 0.90f, 0.82f, 1f);
        }

        // Đưa toàn bộ 4 nút bình thuốc về màu tối mặc định và bật/tắt khả năng bấm.
        private void SetLabButtonsDim(bool interactable)
        {
            for (int i = 0; i < 4; i++)
            {
                slotButtons[i].interactable = interactable;
                slotImages[i].color = VialColorsDim[i];
                slotLabels[i].text = VialNames[i];
                slotLabels[i].color = Color.white;
            }
        }

        // Cấu hình thông số, độ khó theo chỉ số nhân vật và giao diện cho từng thẻ phục kích.
        private void SetupAmbushAttempt(RandomMansionCardDefinition def)
        {
            titleText.text = $"ĐỐI PHÓ: {def.titleVn}";
            // Lấy các chỉ số liên quan (mặc định là 3 nếu thiếu PlayerStats).
            int might = activeStats != null ? activeStats.Might : 3;
            int sanity = activeStats != null ? activeStats.Sanity : 3;
            int speed = activeStats != null ? activeStats.GetEffectiveSpeed(activeInv) : 3;

            switch (currentMode)
            {
                case ChallengeMode.AmbushShadowHand:
                    // Chế độ bấm nhanh kéo đầy thanh giằng co trong 3.8 giây.
                    subtitleText.text = "Nhấn [Space / E] hoặc bấm nút liên tục trong 3.8 giây để giật lại túi đồ!";
                    maxTimer = 3.8f;
                    timerRemaining = maxTimer;
                    struggle01 = 0.34f;
                    barContainer.SetActive(true);
                    barZoneRect.gameObject.SetActive(false);
                    barMarkerRect.gameObject.SetActive(false);
                    barFillRect.gameObject.SetActive(true);
                    barFillImage.color = new Color(0.55f, 1f, 0.25f, 0.95f);
                    barActionButton.gameObject.SetActive(true);
                    barActionLabel.text = "GIẰNG LẠI! [Space / E]";
                    statusText.text = "Bấm thật nhanh cho tới khi thanh kéo đầy 100%!";
                    break;

                case ChallengeMode.AmbushSwallowingDarkness:
                    // Chế độ canh vạch rơi đúng vùng vàng 2 lần; Tinh Thần càng cao thì vùng vàng càng rộng.
                    subtitleText.text = "Nhấn [Space / E] đúng vùng vàng trên thanh sáng 2 lần trước khi hết giờ!";
                    maxTimer = 8.0f;
                    timerRemaining = maxTimer;
                    timingHitsNeeded = 2;
                    timingHitsGot = 0;
                    timingMissesLeft = 3;
                    marker01 = 0.1f;
                    markerDir = 1f;
                    float zoneHalfWidth = Mathf.Clamp(0.11f + 0.015f * Mathf.Clamp(sanity - 2, 0, 4), 0.10f, 0.20f);
                    zoneMin01 = 0.5f - zoneHalfWidth;
                    zoneMax01 = 0.5f + zoneHalfWidth;

                    barContainer.SetActive(true);
                    barFillRect.gameObject.SetActive(false);
                    barZoneRect.gameObject.SetActive(true);
                    barMarkerRect.gameObject.SetActive(true);
                    barZoneRect.sizeDelta = new Vector2(572f * (zoneMax01 - zoneMin01), 36f);
                    barZoneRect.anchoredPosition = Vector2.zero;
                    barActionButton.gameObject.SetActive(true);
                    barActionLabel.text = "GIỮ ĐÈN! [Space / E]";
                    statusText.text = "Canh vạch xanh chuối rơi vào vùng vàng!";
                    break;

                case ChallengeMode.AmbushCryptScream:
                    // Chế độ bấm đúng chuỗi 3 phím W/A/S/D; Tinh Thần càng cao thì thời gian càng dư dả.
                    subtitleText.text = "Nhấn đúng chuỗi 3 phím định tâm [W / A / S / D] trước khi hết giờ!";
                    maxTimer = 3.6f + 0.35f * Mathf.Clamp(sanity - 2, 0, 4);
                    timerRemaining = maxTimer;
                    keySeqIdx = 0;
                    for (int i = 0; i < 3; i++)
                        keySeqTargets[i] = UnityEngine.Random.Range(0, 4);

                    slotsContainer.SetActive(true);
                    // Hiện 3 ô đầu làm 3 bước phím và ẩn ô thứ 4.
                    for (int i = 0; i < 3; i++)
                    {
                        slotButtons[i].gameObject.SetActive(true);
                        slotButtons[i].interactable = true;
                        char ch = DirectionKeys[keySeqTargets[i]];
                        slotLabels[i].text = $"BƯỚC {i + 1}\n[ {ch} ]";
                    }
                    slotButtons[3].gameObject.SetActive(false);
                    RefreshCryptKeyVisuals();
                    statusText.text = "Nhấn tuần tự 3 phím mũi tên/chữ cái hiển thị ở trên!";
                    break;

                case ChallengeMode.AmbushRottenFloorboards:
                    // Chế độ chọn tấm ván an toàn duy nhất trong 3 tấm; Tốc Độ cao cộng thêm thời gian phản ứng.
                    subtitleText.text = "Sàn đang sập! Bấm phím [1 / 2 / 3] hoặc nhấp chọn đúng tấm VÁN CHẮC màu xanh!";
                    maxTimer = 2.6f + 0.30f * Mathf.Clamp(speed - 2, 0, 4);
                    timerRemaining = maxTimer;
                    safePlankIdx = UnityEngine.Random.Range(0, 3);
                    plankContainer.SetActive(true);
                    // Tô màu xanh cho ván chắc và đỏ sẫm cho hai tấm ván mục.
                    for (int i = 0; i < 3; i++)
                    {
                        bool isSafe = (i == safePlankIdx);
                        plankButtons[i].interactable = true;
                        plankImages[i].color = isSafe
                            ? new Color(0.20f, 0.56f, 0.24f, 1f)
                            : new Color(0.55f, 0.14f, 0.16f, 1f);
                        plankLabels[i].text = isSafe
                            ? $"[{i + 1}]\nVÁN CHẮC!"
                            : $"[{i + 1}]\nMỤC NÁT!";
                    }
                    statusText.text = "Chọn nhanh tấm ván chắc trước khi rơi xuống hố!";
                    break;
            }

            // Đặt lại màu chữ trạng thái mặc định cho đầu mỗi lượt thử thách.
            statusText.color = new Color(0.94f, 0.90f, 0.82f, 1f);
        }

        // Điều phối input bàn phím và cập nhật thời gian thực cho từng loại thử thách mỗi frame.
        private void Update()
        {
            // Bỏ qua khi hộp thoại chưa mở.
            if (!isShowing)
                return;

            // Cho phép nhấn Esc hủy đối với thử thách không bắt buộc khi chưa chốt kết thúc.
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !isMandatory && !isResolvingEnd)
            {
                ModalInputLock.MarkEscapeConsumedThisFrame(); // Tránh bật nhầm menu Pause cùng frame
                CancelAndClose();
                return;
            }

            // Chặn nhận input trong chính frame vừa mở modal.
            if (Application.isPlaying && openedFrame == Time.frameCount)
                return;

            // Khi đang chờ hiệu ứng thắng/thua kết thúc thì không xử lý thêm thao tác.
            if (isResolvingEnd)
                return;

            // Khi đang ở màn hình chờ thử lại thì chỉ nhận phím [R].
            if (isFailedWaitRetry)
            {
                if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                    HandleRetryClicked();
                return;
            }

            // Rẽ nhánh xử lý input/timer theo chế độ hiện tại.
            switch (currentMode)
            {
                case ChallengeMode.AtticLightsOut:
                    HandleDigitHotkeys(OnSlotClicked);
                    break;

                case ChallengeMode.LabPotionSequence:
                    // Chỉ nhận phím số 1–4 sau khi đã chiếu xong chuỗi mẫu.
                    if (!isPlayingSequence)
                        HandleDigitHotkeys(OnSlotClicked);
                    break;

                case ChallengeMode.AmbushShadowHand:
                    UpdateShadowHand();
                    break;

                case ChallengeMode.AmbushSwallowingDarkness:
                    UpdateSwallowingDarkness();
                    break;

                case ChallengeMode.AmbushCryptScream:
                    UpdateCryptScream();
                    break;

                case ChallengeMode.AmbushRottenFloorboards:
                    UpdateRottenFloorboards();
                    break;
            }
        }

        // Bắt phím số 1–4 (cả hàng trên và bàn phím phụ numpad) rồi chuyển thành chỉ số 0–3.
        private void HandleDigitHotkeys(Action<int> onDigitIdx)
        {
            if (Keyboard.current == null) return;
            if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame) onDigitIdx(0);
            else if (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame) onDigitIdx(1);
            else if (Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame) onDigitIdx(2);
            else if (Keyboard.current.digit4Key.wasPressedThisFrame || Keyboard.current.numpad4Key.wasPressedThisFrame) onDigitIdx(3);
        }

        // Xử lý click hoặc phím số vào một trong 4 ô dùng chung.
        private void OnSlotClicked(int idx)
        {
            // Bỏ qua khi đang kết thúc hoặc đang chờ người chơi nhấn thử lại.
            if (isResolvingEnd || isFailedWaitRetry)
                return;

            if (currentMode == ChallengeMode.AtticLightsOut)
            {
                // Đảo đèn ô idx cùng ô lân cận và trừ 1 lượt đi.
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
                ToggleLightsOut(runeLit, idx);
                movesLeft = Mathf.Max(0, movesLeft - 1);
                RefreshAtticVisuals();

                // Kiểm tra thắng khi cả 4 ấn ký đều sáng.
                if (AreAllLit(runeLit))
                {
                    StartCoroutine(ResolveChallengeWinRoutine("TOÀN BỘ 4 ẤN KÝ ĐÃ SÁNG! Khóa rương Gác Mái bật mở — Nhận Áo Giáp Gia Cố!"));
                }
                // Hết lượt mà chưa giải xong -> phạt tối đa 1 Sức Mạnh (giữ lại ít nhất 1) và hiện nút thử lại.
                else if (movesLeft <= 0)
                {
                    isFailedWaitRetry = true;
                    AudioManager.Instance?.PlaySfx(SoundId.Sfx_Hazard_SpikeTrap);
                    bool hurt = false;
                    if (activeStats != null && activeStats.Might > 1)
                    {
                        activeStats.TakeDamage(StatType.Might, 1);
                        hurt = true;
                    }
                    statusText.text = hurt
                        ? "Hết lượt! Lò xo bẫy bật ra (-1 Sức Mạnh). Nhấn [R] thử lại hoặc [Esc] để sau."
                        : "Hết lượt mở khóa! Nhấn [R] thử lại hoặc [Esc] để sau.";
                    statusText.color = new Color(1f, 0.42f, 0.38f, 1f);
                    retryButton.gameObject.SetActive(true);
                    RefreshAtticVisuals();
                }
            }
            else if (currentMode == ChallengeMode.LabPotionSequence && !isPlayingSequence)
            {
                // Xử lý chớp sáng và kiểm tra thứ tự bình thuốc vừa bấm.
                StartCoroutine(HandleLabPotionClickRoutine(idx));
            }
            else if (currentMode == ChallengeMode.AmbushCryptScream && idx < 3)
            {
                // Cho phép nhấp trực tiếp vào đúng ô bước hiện tại trong CryptScream.
                if (idx == keySeqIdx)
                    AdvanceCryptKeyStep();
            }
        }

        // Coroutine phản hồi khi người chơi chọn một bình thuốc ở Phòng Thí Nghiệm.
        private IEnumerator HandleLabPotionClickRoutine(int idx)
        {
            // Bật sáng bình vừa chọn để tạo phản hồi thị giác ngay lập tức.
            slotImages[idx].color = VialColorsBright[idx];
            bool expectedMatch = (idx == potionSequence[potionInputIndex]);
            if (expectedMatch)
            {
                // Chọn đúng bình: tăng chỉ số bước, đợi 0.16s rồi tắt sáng bình.
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
                potionInputIndex++;
                counterText.text = $"Bước nhập: {potionInputIndex}/4";
                yield return new WaitForSecondsRealtime(0.16f);
                slotImages[idx].color = VialColorsDim[idx];

                // Đã nhập đúng đủ cả 4 bình -> thắng và mở rương Giày Da.
                if (potionInputIndex >= 4)
                {
                    StartCoroutine(ResolveChallengeWinRoutine("CHUỖI GIẢ KIM CHÍNH XÁC! Nhận ngay Giày Da tăng Tốc Độ!"));
                }
            }
            else
            {
                // Chọn sai bình: chuyển sang chờ thử lại và chỉ phạt -1 Tinh Thần tối đa 1 lần trong lượt mở này.
                isFailedWaitRetry = true;
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Hazard_ToxicFlower);
                bool hurt = false;
                if (!labPenalizedThisAttempt && activeStats != null && activeStats.Sanity > 1)
                {
                    labPenalizedThisAttempt = true;
                    activeStats.TakeDamage(StatType.Sanity, 1);
                    hurt = true;
                }
                statusText.text = hurt
                    ? "Sai bình thuốc! Hơi độc xì ra (-1 Tinh Thần). Nhấn [R] thử lại hoặc [Esc] để sau."
                    : "Sai thứ tự bình thuốc! Nhấn [R] thử lại hoặc [Esc] để sau.";
                statusText.color = new Color(1f, 0.42f, 0.38f, 1f);
                retryButton.gameObject.SetActive(true);
                SetLabButtonsDim(interactable: false);
            }
        }

        // Cập nhật đếm ngược, độ tụt lực kéo và kiểm tra bấm phím Space/E trong thử thách ShadowHand.
        private void UpdateShadowHand()
        {
            // Trừ thời gian thực và kéo tụt thanh lực theo tốc độ 0.24 mỗi giây.
            timerRemaining -= Time.unscaledDeltaTime;
            struggle01 = Mathf.Clamp01(struggle01 - 0.24f * Time.unscaledDeltaTime);

            // Nhận phím Space hoặc E tương đương bấm nút trên màn hình.
            if (Keyboard.current != null &&
                (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame))
            {
                HandleBarActionTrigger();
            }

            // Cập nhật độ dài thanh lực và dòng đếm thời gian / phần trăm.
            barFillRect.sizeDelta = new Vector2(572f * struggle01, 32f);
            counterText.text = $"Thời gian: {Mathf.Max(0f, timerRemaining):0.0}s   |   Lực kéo: {Mathf.RoundToInt(struggle01 * 100f)}%";

            // Kéo đạt >= 99% thì thắng; hết giờ thì thua.
            if (struggle01 >= 0.99f)
            {
                StartCoroutine(ResolveChallengeWinRoutine("GIẬT LẠI THÀNH CÔNG! Bàn tay bóng tối rút lui!"));
            }
            else if (timerRemaining <= 0f)
            {
                StartCoroutine(ResolveChallengeFailRoutine("Hết giờ! Bàn tay bóng tối kéo giật túi đồ của bạn!"));
            }
        }

        // Cập nhật con trỏ chạy qua lại trên thanh sáng và kiểm tra hết giờ trong SwallowingDarkness.
        private void UpdateSwallowingDarkness()
        {
            // Trừ thời gian còn lại và dịch vạch marker qua lại giữa [0, 1].
            timerRemaining -= Time.unscaledDeltaTime;
            marker01 += markerDir * 1.38f * Time.unscaledDeltaTime;
            if (marker01 >= 1f) { marker01 = 1f; markerDir = -1f; }
            else if (marker01 <= 0f) { marker01 = 0f; markerDir = 1f; }

            // Quy đổi vị trí chuẩn hóa [0,1] sang tọa độ ngang của thanh dài 572px.
            barMarkerRect.anchoredPosition = new Vector2((marker01 - 0.5f) * 572f, 0f);
            counterText.text = $"Thời gian: {Mathf.Max(0f, timerRemaining):0.0}s   |   Đạt chuẩn: {timingHitsGot}/{timingHitsNeeded}   |   Trượt còn: {timingMissesLeft}";

            // Kiểm tra người chơi bấm Space/E chốt nhịp.
            if (Keyboard.current != null &&
                (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame))
            {
                HandleBarActionTrigger();
            }

            // Hết giờ mà chưa đủ số lần trúng chuẩn -> thất bại.
            if (timerRemaining <= 0f)
            {
                StartCoroutine(ResolveChallengeFailRoutine("Hết giờ! Màn sương đen nuốt chửng ánh đèn!"));
            }
        }

        // Xử lý nhấn nút hành động hoặc Space/E cho cả ShadowHand (tăng lực kéo) và SwallowingDarkness (chấm vùng vàng).
        private void HandleBarActionTrigger()
        {
            if (isResolvingEnd) return;

            if (currentMode == ChallengeMode.AmbushShadowHand)
            {
                // Sức Mạnh càng cao thì mỗi lần bấm kéo tăng thanh càng nhiều.
                int might = activeStats != null ? activeStats.Might : 3;
                float boost = 0.115f + 0.015f * Mathf.Clamp(might - 2, 0, 5);
                struggle01 = Mathf.Clamp01(struggle01 + boost);
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
            }
            else if (currentMode == ChallengeMode.AmbushSwallowingDarkness)
            {
                // Kiểm tra vị trí vạch con trỏ có nằm trong vùng vàng [zoneMin01, zoneMax01] không.
                if (marker01 >= zoneMin01 && marker01 <= zoneMax01)
                {
                    timingHitsGot++;
                    AudioManager.Instance?.PlaySfx(SoundId.Sfx_Event_BuffGood);
                    statusText.text = timingHitsGot >= timingHitsNeeded
                        ? "CHUẨN XÁC! Ánh đèn bùng sáng đẩy lùi sương đen!"
                        : "Tốt! Canh thêm 1 nhịp nữa!";
                    // Đủ 2 lần trúng chuẩn -> thắng thử thách.
                    if (timingHitsGot >= timingHitsNeeded)
                        StartCoroutine(ResolveChallengeWinRoutine("GIỮ VỮNG NGỌN ĐÈN! Làn sương đen tan biến!"));
                }
                else
                {
                    // Trượt nhịp -> trừ số lần được phép trượt; về 0 thì thua.
                    timingMissesLeft--;
                    AudioManager.Instance?.PlaySfx(SoundId.Sfx_Mirror_Fail);
                    statusText.text = "Trượt nhịp! Canh vạch xanh chuối trong vùng vàng!";
                    if (timingMissesLeft <= 0)
                        StartCoroutine(ResolveChallengeFailRoutine("Lệch nhịp liên tiếp! Bóng tối siết chặt tầm nhìn!"));
                }
            }
        }

        // Cập nhật đồng hồ đếm ngược và kiểm tra chuỗi 3 phím W/A/S/D (hoặc phím mũi tên) trong CryptScream.
        private void UpdateCryptScream()
        {
            timerRemaining -= Time.unscaledDeltaTime;
            counterText.text = $"Thời gian: {Mathf.Max(0f, timerRemaining):0.0}s   |   Đã định tâm: {keySeqIdx}/3";

            // Đọc phím hướng người chơi vừa bấm trong frame này.
            if (Keyboard.current != null)
            {
                char pressed = '\0';
                if (Keyboard.current.wKey.wasPressedThisFrame || Keyboard.current.upArrowKey.wasPressedThisFrame) pressed = 'W';
                else if (Keyboard.current.aKey.wasPressedThisFrame || Keyboard.current.leftArrowKey.wasPressedThisFrame) pressed = 'A';
                else if (Keyboard.current.sKey.wasPressedThisFrame || Keyboard.current.downArrowKey.wasPressedThisFrame) pressed = 'S';
                else if (Keyboard.current.dKey.wasPressedThisFrame || Keyboard.current.rightArrowKey.wasPressedThisFrame) pressed = 'D';

                if (pressed != '\0')
                {
                    char expected = DirectionKeys[keySeqTargets[keySeqIdx]];
                    if (pressed == expected)
                    {
                        // Bấm đúng phím yêu cầu -> tiến sang bước tiếp theo.
                        AdvanceCryptKeyStep();
                    }
                    else
                    {
                        // Bấm nhầm phím -> reset về Bước 1 và cảnh báo người chơi.
                        keySeqIdx = 0;
                        AudioManager.Instance?.PlaySfx(SoundId.Sfx_Mirror_Fail);
                        statusText.text = "Nhầm phím! Hãy bấm lại từ Bước 1 thật nhanh!";
                        statusText.color = new Color(1f, 0.55f, 0.38f, 1f);
                        RefreshCryptKeyVisuals();
                    }
                }
            }

            // Hết giờ mà chưa xong -> thất bại.
            if (timerRemaining <= 0f && !isResolvingEnd)
            {
                StartCoroutine(ResolveChallengeFailRoutine("Hết giờ! Tiếng thét hầm mộ làm tinh thần bạn chao đảo!"));
            }
        }

        // Tăng tiến độ chuỗi phím CryptScream và kích hoạt thắng nếu đã hoàn thành cả 3 bước.
        private void AdvanceCryptKeyStep()
        {
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
            keySeqIdx++;
            RefreshCryptKeyVisuals();
            if (keySeqIdx >= 3)
            {
                StartCoroutine(ResolveChallengeWinRoutine("ĐỊNH TÂM VỮNG VÀNG! Tiếng thét hầm mộ tan biến!"));
            }
        }

        // Tô màu 3 ô phím CryptScream: xanh lá (xong), vàng cam (đang chờ), xám (chưa tới).
        private void RefreshCryptKeyVisuals()
        {
            for (int i = 0; i < 3; i++)
            {
                bool done = i < keySeqIdx;
                bool active = i == keySeqIdx;
                slotImages[i].color = done
                    ? new Color(0.22f, 0.62f, 0.28f, 1f)
                    : (active ? new Color(0.76f, 0.54f, 0.16f, 1f) : new Color(0.18f, 0.20f, 0.26f, 1f));
            }
        }

        // Cập nhật đồng hồ đếm ngược và nhận phím số 1–3 chọn tấm ván trong RottenFloorboards.
        private void UpdateRottenFloorboards()
        {
            timerRemaining -= Time.unscaledDeltaTime;
            counterText.text = $"Nhảy ngay trong: {Mathf.Max(0f, timerRemaining):0.0}s";

            // Bắt phím số 1, 2 hoặc 3 (cả numpad) để chọn nhanh tấm ván.
            if (Keyboard.current != null)
            {
                if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame) OnPlankClicked(0);
                else if (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame) OnPlankClicked(1);
                else if (Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame) OnPlankClicked(2);
            }

            // Hết giờ mà chưa chọn -> sập sàn thất bại.
            if (timerRemaining <= 0f && !isResolvingEnd)
            {
                StartCoroutine(ResolveChallengeFailRoutine("Quá chậm! Sàn gỗ mục sập ngay dưới chân bạn!"));
            }
        }

        // Kiểm tra tấm ván người chơi vừa bấm có phải tấm ván chắc an toàn duy nhất hay không.
        private void OnPlankClicked(int idx)
        {
            if (currentMode != ChallengeMode.AmbushRottenFloorboards || isResolvingEnd)
                return;

            // Chọn trúng tấm chắc thì thắng, chọn nhầm tấm mục thì thua ngay.
            if (idx == safePlankIdx)
            {
                StartCoroutine(ResolveChallengeWinRoutine("BẬT NHẢY CHÍNH XÁC! Bạn đáp gọn sang tấm ván chắc!"));
            }
            else
            {
                StartCoroutine(ResolveChallengeFailRoutine("Giẫm nhầm tấm ván mục nát và sụt xuống hố!"));
            }
        }

        // Coroutine hiển thị thông báo thắng 0.7s, phát SFX chiến thắng, đóng modal rồi báo callback(true).
        private IEnumerator ResolveChallengeWinRoutine(string message)
        {
            isResolvingEnd = true;
            slotButtons[3].gameObject.SetActive(true); // Khôi phục trạng thái hiển thị mặc định cho ô thứ 4
            statusText.text = message;
            statusText.color = new Color(0.58f, 1f, 0.35f, 1f);
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Dice_Win);
            yield return new WaitForSecondsRealtime(0.70f); // Chờ người chơi kịp đọc thông báo kết quả

            // Đóng modal trước khi gọi callback để không khóa input hoặc chồng popup mới.
            Action<bool> cb = onCompleted;
            Hide(invokeCancel: false);
            cb?.Invoke(true);
        }

        // Coroutine hiển thị thông báo thua 0.7s, phát SFX thất bại, đóng modal rồi báo callback(false).
        private IEnumerator ResolveChallengeFailRoutine(string message)
        {
            isResolvingEnd = true;
            slotButtons[3].gameObject.SetActive(true); // Khôi phục hiển thị ô thứ 4 cho lần mở sau
            statusText.text = message;
            statusText.color = new Color(1f, 0.40f, 0.36f, 1f);
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Dice_Lose);
            yield return new WaitForSecondsRealtime(0.70f); // Chờ người chơi kịp đọc kết quả trước khi đóng

            // Đóng modal trước rồi mới gọi callback(false) để xử lý hình phạt ở caller.
            Action<bool> cb = onCompleted;
            Hide(invokeCancel: false);
            cb?.Invoke(false);
        }

        // Hàm tiện ích tạo panel nền UI căn neo giữa (tắt raycastTarget để không chặn click vào nút khác).
        private static GameObject CreatePanel(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return go;
        }

        // Hàm tiện ích thêm viền Outline đồng đều quanh một GameObject UI.
        private static void AddOutline(GameObject go, Color col, float width)
        {
            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = col;
            ol.effectDistance = new Vector2(width, -width);
        }

        // Hàm tiện ích tạo TextMeshProUGUI căn giữa, hỗ trợ xuống dòng tự động và không chặn raycast.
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
            TMP_Text txt = go.AddComponent<TextMeshProUGUI>();
            if (font != null) txt.font = font; // Chỉ gán font nếu có tham chiếu hợp lệ
            txt.fontSize = size;
            txt.alignment = align;
            txt.color = color;
            txt.textWrappingMode = TextWrappingModes.Normal;
            txt.raycastTarget = false;
            return txt;
        }

        // Hàm tiện ích tạo Button UI có ảnh nền màu và nhãn chữ căn chính giữa.
        private static Button CreateButton(
            Transform parent, string name, TMP_FontAsset font,
            string label, Color bgColor, Color txtColor, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.color = bgColor;
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            TMP_Text t = CreateText(go.transform, "Label", font, 21, TextAlignmentOptions.Center, txtColor, Vector2.zero, size);
            t.text = label;
            return btn;
        }
    }
}
