using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using HauntedMansion.Combat;
using HauntedMansion.Core;

namespace HauntedMansion.UI
{
    // Lớp phủ khay xúc xắc pixel-art góc nhìn isometric 3/4 dùng chung cho mọi lượt tung:
    // - Làm tối nền xung quanh bệ đá phẳng isometric (bố cục phóng lớn 960x600 để chữ sắc nét, dễ đọc).
    // - Dùng khối lập phương pixel-art 3/4 (3 mặt đổ bóng trên/trái/phải) và 8 khung hình lộn nhào trên không,
    //   kèm hiệu ứng nén-giãn khi tiếp đất và vòng bụi va chạm.
    // - Hỗ trợ người chơi giữ phím/chuột để lắc và thả để tung ("GIỮ [Space / CHUỘT] ĐỂ LẮC — THẢ ĐỂ TUNG")
    //   trong Play Mode, còn lượt của Boss/tay sai chạy nhanh tự động.
    // - Hiển thị chú giải mặt xúc xắc cập nhật: "0 ×3  |  1 ×2  |  2 ×1".
    // - Ở EditMode / ngoài Play Mode, giải quyết đồng bộ để phục vụ unit test tất định.
    public class DiceTrayOverlayView : MonoBehaviour
    {
        // Số khe hiển thị xúc xắc tối đa cho mỗi bên trên bệ đá.
        private const int MaxDiceSlotsPerSide = 8;
        // Chuỗi chú giải phân bố mặt của xúc xắc Betrayal hiển thị bên dưới khay đá.
        private const string DiceLegendString = "Mặt xúc xắc chuẩn:  0 ×3  |  1 ×2  |  2 ×1";

        // Tham chiếu các thành phần UI chính của lớp phủ khay xúc xắc.
        private GameObject overlayRoot;
        private TMP_Text titleText;
        private TMP_Text subtitleText;
        private TMP_Text legendText;
        private TMP_Text leftTotalText;
        private TMP_Text rightTotalText;
        private TMP_Text outcomeText;
        private TMP_Text hintText;
        private Button dismissBackdropButton;

        // Các thành phần UI của thanh tích lực khi người chơi giữ để lắc xúc xắc.
        private GameObject chargeBarRoot;
        private RectTransform chargeFillRect;
        private Image chargeFillImage;
        private TMP_Text chargePromptText;

        // Bộ sprite các mặt xúc xắc (0, 1, 2) và mảng khung hình xoay lộn nhào khi bay.
        private Sprite diceFace0;
        private Sprite diceFace1;
        private Sprite diceFace2;
        private Sprite[] tumbleFrames;

        // Danh sách khe hiển thị xúc xắc của phe người chơi và phe quái vật.
        private readonly List<DieVisualSlot> playerSlots = new List<DieVisualSlot>();
        private readonly List<DieVisualSlot> monsterSlots = new List<DieVisualSlot>();

        // Biến điều khiển coroutine hoạt ảnh, callback hoàn tất và các cờ trạng thái tương tác.
        private Coroutine animCoroutine;
        private Action pendingOnFinished;
        private bool isShowing = false;
        private bool isWaitingForPlayerThrow = false;
        private bool isHoldingThrowInput = false;
        private float throwChargeNormalized = 0f;
        private float pendingAutoDismissSeconds = 0f;
        private bool animationSettled = false;
        private bool fastSkipRequested = false;
        private bool isDuelMode = false;
        private int openedFrame = -1;
        private int throwReleasedFrame = -1;

        // Dữ liệu kết quả của lượt tung hiện tại (được tính sẵn trước khi chạy hoạt ảnh).
        private int[] activePlayerRolls = Array.Empty<int>();
        private int[] activeMonsterRolls = Array.Empty<int>();
        private int activeFinalPlayerTotal = 0;
        private int activeFinalMonsterTotal = 0;
        private string activeMonsterLabel = "QUÁI";
        private string activeOutcomeSummary = "";

        // Các thuộc tính chỉ đọc để UIManager và bộ test kiểm tra trạng thái lớp phủ xúc xắc.
        public bool IsShowing => isShowing && overlayRoot != null && overlayRoot.activeSelf;
        public bool IsWaitingForPlayerThrow => isWaitingForPlayerThrow;
        public bool IsFastSkipRequested => fastSkipRequested;
        public float ThrowChargeNormalized => throwChargeNormalized;
        public string LastTitleText => titleText != null ? titleText.text : "";
        public string LastLegendText => legendText != null ? legendText.text : "";
        public string LastOutcomeText => outcomeText != null ? outcomeText.text : "";
        public int ActivePlayerDiceCount => activePlayerRolls != null ? activePlayerRolls.Length : 0;
        public int ActiveMonsterDiceCount => activeMonsterRolls != null ? activeMonsterRolls.Length : 0;
        public bool HasIsometric34DiceVisuals =>
            PixelArtUIGenerator.GetIsoDieFaceSprite(0) != null &&
            PixelArtUIGenerator.GetIsoDieFaceSprite(1) != null &&
            PixelArtUIGenerator.GetIsoDieFaceSprite(2) != null &&
            PixelArtUIGenerator.GetIsoDieTumbleFrames().Length >= 6;

        // Cấu trúc gom nhóm các tham chiếu hiển thị của một viên xúc xắc (khối hộp, bóng, vòng bụi, nhãn điểm và tọa độ đáp).
        private struct DieVisualSlot
        {
            public GameObject root;
            public RectTransform dieRect;
            public Image dieImage;
            public RectTransform shadowRect;
            public Image shadowImage;
            public RectTransform dustRect;
            public Image dustImage;
            public TMP_Text popLabel;
            public Vector2 landingPos;
        }

        // Khởi tạo toàn bộ cây giao diện lớp phủ khay xúc xắc, nạp sprite isometric 3/4 và tạo sẵn các khe xúc xắc.
        public void Initialize(Transform canvasParent, Sprite face0, Sprite face1, Sprite face2, TMP_FontAsset font)
        {
            // Nâng cấp sang khối pixel-art isometric 3/4 cùng 8 khung hình xoay lộn nhào trên không.
            diceFace0 = PixelArtUIGenerator.GetIsoDieFaceSprite(0) ?? face0;
            diceFace1 = PixelArtUIGenerator.GetIsoDieFaceSprite(1) ?? face1;
            diceFace2 = PixelArtUIGenerator.GetIsoDieFaceSprite(2) ?? face2;
            tumbleFrames = PixelArtUIGenerator.GetIsoDieTumbleFrames();

            // Tránh dựng lại cây UI nếu đối tượng gốc đã được khởi tạo trước đó.
            if (overlayRoot != null)
                return;

            // Chọn font được truyền vào, dự phòng font mặc định của TextMeshPro nếu null.
            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            // Tạo nền phủ tối toàn màn hình kéo giãn theo toàn bộ Canvas cha.
            overlayRoot = new GameObject("DiceTray25D_Overlay");
            overlayRoot.transform.SetParent(canvasParent, false);
            RectTransform rootRt = overlayRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // Tô màu nền mờ tối để làm nổi bật khay đá ở trung tâm.
            Image dimBg = overlayRoot.AddComponent<Image>();
            dimBg.color = new Color(0.02f, 0.02f, 0.05f, 0.80f);

            // Biến nền tối thành nút vô hình để người chơi bấm chuột tua nhanh hoặc đóng khay.
            dismissBackdropButton = overlayRoot.AddComponent<Button>();
            dismissBackdropButton.transition = Selectable.Transition.None;
            dismissBackdropButton.onClick.AddListener(HandleBackdropClick);

            // Tạo khung chứa chính ở giữa màn hình (kích thước 960x600 để chữ to rõ).
            GameObject card = new GameObject("TrayContainer");
            card.transform.SetParent(overlayRoot.transform, false);
            RectTransform cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(960f, 600f);
            cardRt.anchoredPosition = Vector2.zero;

            // Tạo tiêu đề lớn và phụ đề phía trên khay xúc xắc.
            titleText = CreateText(card.transform, "TitleText", activeFont, 34, TextAlignmentOptions.Center,
                new Color(0.98f, 0.85f, 0.45f), new Vector2(0f, 256f), new Vector2(920f, 48f));
            titleText.enableAutoSizing = true;
            titleText.fontSizeMin = 24;
            titleText.fontSizeMax = 34;
            subtitleText = CreateText(card.transform, "SubtitleText", activeFont, 24, TextAlignmentOptions.Center,
                new Color(0.84f, 0.88f, 0.96f), new Vector2(0f, 212f), new Vector2(920f, 34f));

            // Tạo hình nền bệ đá pixel-art isometric mặt phẳng ở trung tâm khung.
            GameObject trayObj = new GameObject("IsometricStoneTray");
            trayObj.transform.SetParent(card.transform, false);
            RectTransform trayRt = trayObj.AddComponent<RectTransform>();
            trayRt.anchorMin = new Vector2(0.5f, 0.5f);
            trayRt.anchorMax = new Vector2(0.5f, 0.5f);
            trayRt.sizeDelta = new Vector2(780f, 330f);
            trayRt.anchoredPosition = new Vector2(0f, 16f);
            Image trayImg = trayObj.AddComponent<Image>();
            trayImg.sprite = PixelArtUIGenerator.GetIsometricStoneTraySprite();
            trayImg.preserveAspect = false;
            trayImg.raycastTarget = false;

            // Gắn dòng chú giải tỷ lệ mặt xúc xắc ngay dưới viền bệ đá.
            legendText = CreateText(card.transform, "LegendText", activeFont, 22, TextAlignmentOptions.Center,
                new Color(0.78f, 0.84f, 0.94f), new Vector2(0f, -152f), new Vector2(760f, 30f));
            legendText.text = DiceLegendString;

            // Tạo thanh tích lực giữ-để-lắc (chỉ hiển thị trong trạng thái chờ người chơi tung).
            chargeBarRoot = new GameObject("ThrowChargeMeter");
            chargeBarRoot.transform.SetParent(card.transform, false);
            RectTransform chRootRt = chargeBarRoot.AddComponent<RectTransform>();
            chRootRt.anchorMin = new Vector2(0.5f, 0.5f);
            chRootRt.anchorMax = new Vector2(0.5f, 0.5f);
            chRootRt.anchoredPosition = new Vector2(0f, -112f);
            chRootRt.sizeDelta = new Vector2(460f, 24f);
            Image chBg = chargeBarRoot.AddComponent<Image>();
            chBg.color = new Color(0.10f, 0.08f, 0.14f, 0.95f);
            chBg.raycastTarget = false;

            // Tạo phần thanh màu bên trong chạy dần theo mức lực nạp.
            GameObject chFill = new GameObject("Fill");
            chFill.transform.SetParent(chargeBarRoot.transform, false);
            chargeFillRect = chFill.AddComponent<RectTransform>();
            chargeFillRect.anchorMin = new Vector2(0f, 0f);
            chargeFillRect.anchorMax = new Vector2(0f, 1f);
            chargeFillRect.pivot = new Vector2(0f, 0.5f);
            chargeFillRect.offsetMin = new Vector2(3f, 3f);
            chargeFillRect.offsetMax = new Vector2(3f, -3f);
            chargeFillImage = chFill.AddComponent<Image>();
            chargeFillImage.color = new Color(0.95f, 0.78f, 0.25f, 1f);
            chargeFillImage.raycastTarget = false;

            // Tạo dòng nhắc phím ngay phía trên thanh tích lực rồi ẩn mặc định.
            chargePromptText = CreateText(chargeBarRoot.transform, "ChargePrompt", activeFont, 22, TextAlignmentOptions.Center,
                new Color(1.0f, 0.92f, 0.55f), new Vector2(0f, 28f), new Vector2(760f, 30f));
            chargePromptText.text = "GIỮ [Space / CHUỘT] ĐỂ LẮC — THẢ ĐỂ TUNG";
            chargeBarRoot.SetActive(false);

            // Tạo nhãn tổng điểm cho bên trái (người chơi / tung đơn) và bên phải (quái vật / Boss).
            leftTotalText = CreateText(card.transform, "LeftTotalText", activeFont, 32, TextAlignmentOptions.Center,
                new Color(0.45f, 0.96f, 0.55f), new Vector2(-220f, 162f), new Vector2(360f, 42f));
            rightTotalText = CreateText(card.transform, "RightTotalText", activeFont, 32, TextAlignmentOptions.Center,
                new Color(0.98f, 0.36f, 0.38f), new Vector2(220f, 162f), new Vector2(360f, 42f));

            // Tạo hộp nền tóm tắt kết quả phía dưới bệ đá.
            GameObject outBg = new GameObject("OutcomeBox");
            outBg.transform.SetParent(card.transform, false);
            RectTransform outRt = outBg.AddComponent<RectTransform>();
            outRt.anchorMin = new Vector2(0.5f, 0.5f);
            outRt.anchorMax = new Vector2(0.5f, 0.5f);
            outRt.sizeDelta = new Vector2(880f, 76f);
            outRt.anchoredPosition = new Vector2(0f, -214f);
            Image outImg = outBg.AddComponent<Image>();
            outImg.color = new Color(0.08f, 0.07f, 0.13f, 0.94f);
            outImg.raycastTarget = false;

            // Tạo đoạn văn bản hiển thị kết quả chung có tự động co giãn font khi nội dung dài.
            outcomeText = CreateText(outBg.transform, "OutcomeText", activeFont, 26, TextAlignmentOptions.Center,
                new Color(0.98f, 0.94f, 0.82f), Vector2.zero, new Vector2(852f, 68f));
            outcomeText.textWrappingMode = TextWrappingModes.Normal;
            outcomeText.enableAutoSizing = true;
            outcomeText.fontSizeMin = 20;
            outcomeText.fontSizeMax = 26;

            // Tạo dòng gợi ý thao tác cuối khung hình.
            hintText = CreateText(card.transform, "HintText", activeFont, 22, TextAlignmentOptions.Center,
                new Color(0.76f, 0.80f, 0.90f, 0.90f), new Vector2(0f, -270f), new Vector2(760f, 30f));
            hintText.text = "[Space / Click] Tua nhanh hoặc Tiếp tục";

            // Dựng sẵn tối đa 8 khe xúc xắc isometric 3/4 cho mỗi bên trên mặt bệ đá.
            playerSlots.Clear();
            monsterSlots.Clear();
            for (int i = 0; i < MaxDiceSlotsPerSide; i++)
            {
                playerSlots.Add(CreateDieSlot(trayObj.transform, $"PlayerDie_{i}", activeFont, new Color(0.55f, 1f, 0.62f)));
                monsterSlots.Add(CreateDieSlot(trayObj.transform, $"MonsterDie_{i}", activeFont, new Color(1f, 0.45f, 0.45f)));
            }

            // Ẩn lớp phủ cho tới khi có yêu cầu tung xúc xắc.
            overlayRoot.SetActive(false);
        }

        // Tạo một khe hiển thị viên xúc xắc gồm vòng bụi va chạm, bóng đổ, hình khối xúc xắc và nhãn điểm nổi.
        private DieVisualSlot CreateDieSlot(Transform parent, string name, TMP_FontAsset font, Color popColor)
        {
            // Tạo GameObject gốc giữ toàn bộ lớp hiển thị của viên xúc xắc.
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            RectTransform rootRt = root.AddComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 0.5f);
            rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.sizeDelta = new Vector2(78f, 78f);

            // Tạo vòng bụi va chạm (lòe lên trên mặt đá khi viên xúc xắc chạm sàn).
            GameObject dustObj = new GameObject("ImpactDustRing");
            dustObj.transform.SetParent(root.transform, false);
            RectTransform dustRt = dustObj.AddComponent<RectTransform>();
            dustRt.anchorMin = new Vector2(0.5f, 0.5f);
            dustRt.anchorMax = new Vector2(0.5f, 0.5f);
            dustRt.sizeDelta = new Vector2(74f, 36f);
            dustRt.anchoredPosition = new Vector2(0f, -22f);
            Image dustImg = dustObj.AddComponent<Image>();
            dustImg.sprite = PixelArtUIGenerator.GetDustRingSprite();
            dustImg.color = new Color(1f, 1f, 1f, 0f);
            dustImg.raycastTarget = false;

            // Tạo bóng đổ dưới mặt đá để tạo chiều sâu độ cao khi xúc xắc nảy lên.
            GameObject shObj = new GameObject("Shadow");
            shObj.transform.SetParent(root.transform, false);
            RectTransform shRt = shObj.AddComponent<RectTransform>();
            shRt.anchorMin = new Vector2(0.5f, 0.5f);
            shRt.anchorMax = new Vector2(0.5f, 0.5f);
            shRt.sizeDelta = new Vector2(56f, 22f);
            shRt.anchoredPosition = new Vector2(0f, -26f);
            Image shImg = shObj.AddComponent<Image>();
            shImg.sprite = PixelArtUIGenerator.GetDieShadowSprite();
            shImg.raycastTarget = false;

            // Tạo hình sprite khối lập phương xúc xắc isometric 3/4.
            GameObject dieObj = new GameObject("DieFace");
            dieObj.transform.SetParent(root.transform, false);
            RectTransform dieRt = dieObj.AddComponent<RectTransform>();
            dieRt.anchorMin = new Vector2(0.5f, 0.5f);
            dieRt.anchorMax = new Vector2(0.5f, 0.5f);
            dieRt.sizeDelta = new Vector2(64f, 64f);
            dieRt.anchoredPosition = Vector2.zero;
            Image dieImg = dieObj.AddComponent<Image>();
            dieImg.sprite = diceFace0 != null ? diceFace0 : PixelArtUIGenerator.GetWhitePixelSprite();
            dieImg.preserveAspect = true;
            dieImg.raycastTarget = false;

            // Tạo nhãn nổi +0/+1/+2 phía trên viên xúc xắc khi tính tổng điểm.
            TMP_Text pop = CreateText(root.transform, "PopValue", font, 26, TextAlignmentOptions.Center,
                popColor, new Vector2(0f, 46f), new Vector2(66f, 30f));
            pop.text = "";

            // Ẩn khe mặc định và trả về struct chứa đủ tham chiếu cần cập nhật trong hoạt ảnh.
            root.SetActive(false);

            return new DieVisualSlot
            {
                root = root,
                dieRect = dieRt,
                dieImage = dieImg,
                shadowRect = shRt,
                shadowImage = shImg,
                dustRect = dustRt,
                dustImage = dustImg,
                popLabel = pop,
                landingPos = Vector2.zero
            };
        }

        // Cập nhật đầu vào mỗi khung hình: xử lý giữ-để-lắc khi chờ ném hoặc tua nhanh/đóng khay khi đang chạy/xong.
        private void Update()
        {
            // Bỏ qua hoàn toàn nếu khay xúc xắc chưa mở.
            if (!isShowing)
                return;

            // Bỏ qua đúng cú bấm phím vừa mở lớp phủ này (ví dụ phím [Space] từ thư sự kiện phòng).
            if (Application.isPlaying && openedFrame == Time.frameCount)
                return;

            // Nếu đang chờ người chơi giữ để lắc và thả để tung thì chuyển sang hàm xử lý lực ném.
            if (isWaitingForPlayerThrow)
            {
                UpdateHoldToShakeInput();
                return;
            }

            if (Keyboard.current != null && // Kiểm tra bàn phím khả dụng qua Unity Input System mới để xử lý skip:
                (Keyboard.current.spaceKey.wasPressedThisFrame || // Khi người chơi vừa nhấn phím Space trong khung hình này,
                 Keyboard.current.enterKey.wasPressedThisFrame || // Hoặc vừa nhấn phím Enter để xác nhận nhanh,
                 Keyboard.current.escapeKey.wasPressedThisFrame)) // Hoặc vừa nhấn phím Escape để đóng khay xúc xắc.
            {
                if (Keyboard.current.escapeKey.wasPressedThisFrame) // Kiểm tra riêng trường hợp người chơi dùng phím Escape để đóng.
                    ModalInputLock.MarkEscapeConsumedThisFrame(); // Đánh dấu phím Esc đã được tiêu thụ để Pause Menu không mở đè cùng frame.
                HandleSkipOrDismissClick(); // Thực thi logic tua nhanh kết quả tung hoặc đóng bảng xúc xắc.
            }
        }

        private void UpdateHoldToShakeInput() // Hàm đọc thao tác giữ chuột/Space để lắc và thả ra để ném xúc xắc.
        {
            bool spacePressedThisFrame = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame; // Ghi nhận khoảnh khắc người chơi bắt đầu nhấn giữ phím Space.
            bool spaceHeld = Keyboard.current != null && Keyboard.current.spaceKey.isPressed; // Theo dõi trạng thái phím Space đang được giữ liên tục để tích lực lắc.
            // Đọc thêm trạng thái nhấn phím Enter và nhấn/giữ chuột trái từ Input System mới.
            bool enterPressedThisFrame = Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame;
            bool mousePressedThisFrame = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            bool mouseHeld = Mouse.current != null && Mouse.current.leftButton.isPressed;

            // Bấm Enter cho phép tung nhanh ngay với mức lực trung bình 0.55.
            if (enterPressedThisFrame)
            {
                ReleasePlayerThrow(0.55f);
                return;
            }

            // Khi bắt đầu nhấn giữ Space hoặc chuột trái thì bật cờ giữ và phát tiếng lắc lặp.
            if (spacePressedThisFrame || mousePressedThisFrame)
            {
                isHoldingThrowInput = true;
                HauntedMansion.Audio.AudioManager.Instance?.StartLoopSfx(HauntedMansion.Audio.SoundId.Sfx_Dice_ShakeLoop);
            }

            // Đang giữ phím/chuột: tăng dần lực ném, cập nhật thanh lực và rung xúc xắc mạnh dần.
            if (isHoldingThrowInput && (spaceHeld || mouseHeld))
            {
                throwChargeNormalized = Mathf.Clamp01(throwChargeNormalized + Time.unscaledDeltaTime * 1.15f);
                UpdateChargeBarVisual();
                AnimateWaitingShake(Time.unscaledTime, 0.25f + throwChargeNormalized * 0.75f);
            }
            // Vừa thả phím/chuột sau khi giữ: ném xúc xắc với lực tối thiểu 0.35 (kể cả khi bấm nhanh).
            else if (isHoldingThrowInput && !spaceHeld && !mouseHeld)
            {
                float power = Mathf.Max(0.35f, throwChargeNormalized);
                ReleasePlayerThrow(power);
            }
            // Chưa nhấn giữ: giữ rung nhẹ chờ người chơi tương tác.
            else
            {
                UpdateChargeBarVisual();
                AnimateWaitingShake(Time.unscaledTime, 0.14f);
            }
        }

        // Cập nhật chiều rộng và màu chuyển sắc (vàng -> đỏ) của thanh lực theo giá trị throwChargeNormalized.
        private void UpdateChargeBarVisual()
        {
            // Bỏ qua nếu thanh tích lực chưa được khởi tạo.
            if (chargeFillRect == null || chargeBarRoot == null)
                return;

            // Nội suy độ rộng thanh màu từ 8px đến 454px theo mức lực 0..1.
            float maxW = 454f;
            float fillW = Mathf.Lerp(8f, maxW, throwChargeNormalized);
            chargeFillRect.sizeDelta = new Vector2(fillW, -6f);
            // Đổi dần màu từ vàng sang đỏ khi lực ném tăng cao.
            if (chargeFillImage != null)
            {
                chargeFillImage.color = Color.Lerp(
                    new Color(0.95f, 0.78f, 0.25f, 1f),
                    new Color(0.95f, 0.24f, 0.26f, 1f),
                    throwChargeNormalized);
            }
        }

        // Diễn hoạt các viên xúc xắc rung/lắc tại chỗ trên bệ đá theo cường độ khi chờ người chơi thả tay.
        private void AnimateWaitingShake(float time, float intensity)
        {
            // Tăng tần số và biên độ rung tỷ lệ theo cường độ lực tích tụ.
            float freq = Mathf.Lerp(14f, 44f, intensity);
            float amp = Mathf.Lerp(1.6f, 9.5f, intensity);
            int count = Mathf.Min(activePlayerRolls.Length, playerSlots.Count);

            // Rung từng viên xúc xắc bên phía người chơi với độ lệch pha để chuyển động tự nhiên.
            for (int i = 0; i < count; i++)
            {
                DieVisualSlot slot = playerSlots[i];
                slot.root.SetActive(true);
                float ox = Mathf.Sin(time * freq + i * 2.1f) * amp;
                float oy = Mathf.Cos(time * freq * 1.3f + i * 1.7f) * (amp * 0.65f);
                slot.root.GetComponent<RectTransform>().anchoredPosition = slot.landingPos + new Vector2(ox, oy);
                slot.dieRect.anchoredPosition = new Vector2(0f, intensity * 6f);
                slot.dieRect.localScale = Vector3.one;
                slot.dieRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * freq + i) * intensity * 14f);
                // Khi lực lắc đủ lớn thì xoay vòng các khung hình tumble để tạo cảm giác lắc mạnh trong tay.
                if (intensity > 0.30f && tumbleFrames != null && tumbleFrames.Length > 0)
                {
                    int tf = Mathf.FloorToInt(time * (10f + intensity * 14f) + i) % tumbleFrames.Length;
                    slot.dieImage.sprite = tumbleFrames[tf];
                }
                else
                {
                    // Khi rung nhẹ thì hiển thị các mặt tĩnh luân phiên theo chỉ số viên.
                    slot.dieImage.sprite = GetFaceSprite(i % 3);
                }
                slot.popLabel.text = "";
            }

            // Nếu đang ở chế độ đấu đối kháng thì giữ các viên xúc xắc của quái vật đứng yên chờ đối mặt.
            if (isDuelMode)
            {
                int mCount = Mathf.Min(activeMonsterRolls.Length, monsterSlots.Count);
                for (int i = 0; i < mCount; i++)
                {
                    DieVisualSlot slot = monsterSlots[i];
                    slot.root.SetActive(true);
                    slot.root.GetComponent<RectTransform>().anchoredPosition = slot.landingPos;
                    slot.dieRect.anchoredPosition = Vector2.zero;
                    slot.dieRect.localRotation = Quaternion.identity;
                    slot.dieRect.localScale = Vector3.one;
                    slot.dieImage.sprite = GetFaceSprite((i + 1) % 3);
                    slot.popLabel.text = "";
                }
            }
        }

        // Gọi công khai để vừa phục vụ thao tác thả input vừa cho phép unit test xác minh cơ chế giữ-để-lắc rồi thả.
        public void ReleasePlayerThrow(float throwPower = 0.5f)
        {
            // Bỏ qua nếu hiện không ở trạng thái chờ người chơi tung.
            if (!isWaitingForPlayerThrow)
                return;

            // Tắt trạng thái chờ/giữ, ghi lại frame thả tay để tránh click nền đóng nhầm ngay cùng frame.
            isWaitingForPlayerThrow = false;
            isHoldingThrowInput = false;
            throwReleasedFrame = Time.frameCount;
            // Dừng tiếng lắc lặp và phát hiệu ứng âm thanh ném xúc xắc trong Play Mode.
            HauntedMansion.Audio.AudioManager.Instance?.StopLoopSfx();
            if (Application.isPlaying)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Dice_Throw);
            // Ẩn thanh tích lực sau khi đã thả tay.
            if (chargeBarRoot != null)
                chargeBarRoot.SetActive(false);

            // Cập nhật thông báo trạng thái và gợi ý tua nhanh.
            outcomeText.text = isDuelMode ? "Đang tung xúc xắc hai phe..." : "Đang tung xúc xắc...";
            hintText.text = "[Space / Click] Tua nhanh hoặc Tiếp tục";

            // Ở EditMode hoặc khi GameObject đang ẩn thì chốt ngay kết quả đồng bộ và gọi callback.
            if (!Application.isPlaying || !gameObject.activeInHierarchy)
            {
                ResolveVisualsImmediately();
                Action cb = pendingOnFinished;
                pendingOnFinished = null;
                cb?.Invoke();
                return;
            }

            // Bắt đầu coroutine hoạt ảnh tung xúc xắc với lực đã kẹp trong khoảng [0.35, 1.0].
            animCoroutine = StartCoroutine(PlayDiceRollRoutine(pendingAutoDismissSeconds, Mathf.Clamp(throwPower, 0.35f, 1.0f)));
        }

        // Mở khay xúc xắc ở chế độ tung đơn (sự kiện phòng / kiểm tra chỉ số) và tùy chọn cho người chơi giữ để lắc.
        public void ShowSingleRoll(
            string title,
            string subtitle,
            int[] rolls,
            int total,
            string outcomeSummary,
            float autoDismissSeconds = 0f,
            Action onFinished = null,
            bool interactivePlayerThrow = true,
            bool forceWaitInEditModeForTest = false)
        {
            // Nếu UI chưa được khởi tạo thì gọi callback ngay để không làm kẹt luồng game.
            if (overlayRoot == null)
            {
                onFinished?.Invoke();
                return;
            }

            // Dừng mọi hoạt ảnh đang chạy dở trước đó và kết thúc callback cũ nếu còn.
            StopCurrentAnimation(invokePending: true);

            // Lưu dữ liệu lượt tung đơn và reset toàn bộ cờ trạng thái.
            isDuelMode = false;
            activePlayerRolls = rolls != null && rolls.Length > 0 ? rolls : new[] { 0 };
            activeMonsterRolls = Array.Empty<int>();
            activeFinalPlayerTotal = total;
            activeFinalMonsterTotal = 0;
            activeOutcomeSummary = outcomeSummary ?? "";
            pendingOnFinished = onFinished;
            pendingAutoDismissSeconds = autoDismissSeconds;
            animationSettled = false;
            fastSkipRequested = false;
            isWaitingForPlayerThrow = false;
            isHoldingThrowInput = false;
            throwChargeNormalized = 0f;

            // Cập nhật tiêu đề, phụ đề, chú giải và căn giữa nhãn tổng điểm.
            titleText.text = title ?? "TUNG XÚC XẮC";
            subtitleText.text = subtitle ?? "";
            legendText.text = DiceLegendString;
            leftTotalText.rectTransform.anchoredPosition = new Vector2(0f, 162f);
            leftTotalText.text = "TỔNG: ...";
            rightTotalText.gameObject.SetActive(false);

            // Sắp xếp vị trí các viên xúc xắc của người chơi và ẩn toàn bộ khe phía quái vật.
            PositionSlotsSingle(activePlayerRolls.Length);
            HideSlots(monsterSlots);

            // Hiển thị lớp phủ lên trên cùng trong Hierarchy và ghi lại frame mở.
            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
            isShowing = true;
            openedFrame = Time.frameCount;
            throwReleasedFrame = -1;

            // Nếu bật chế độ tung tương tác thì vào trạng thái chờ giữ-để-lắc và khóa input nền khi đang Play Mode.
            if (interactivePlayerThrow && (Application.isPlaying || forceWaitInEditModeForTest))
            {
                EnterWaitingForPlayerThrowState();
                if (Application.isPlaying)
                    ModalInputLock.Acquire(ModalInputLock.DiceTray);
                return;
            }

            // Ở EditMode hoặc object bị ẩn: giải quyết đồng bộ tất định để phục vụ unit test.
            if (!Application.isPlaying || !gameObject.activeInHierarchy)
            {
                ResolveVisualsImmediately();
                Action cb = pendingOnFinished;
                pendingOnFinished = null;
                cb?.Invoke();
                return;
            }

            // Chạy tung tự động (không chờ người chơi giữ phím), khóa input nền và bắt đầu coroutine hoạt ảnh.
            outcomeText.text = "Đang tung xúc xắc...";
            hintText.text = "[Space / Click] Tua nhanh hoặc Tiếp tục";
            if (chargeBarRoot != null) chargeBarRoot.SetActive(false);
            ModalInputLock.Acquire(ModalInputLock.DiceTray);
            animCoroutine = StartCoroutine(PlayDiceRollRoutine(autoDismissSeconds, 0.55f));
        }

        // Mở khay xúc xắc ở chế độ đấu đối kháng giữa người chơi và quái vật/Boss (cận chiến, bắn xa hoặc tập kích).
        public void ShowDuelRoll(
            DuelResult result,
            float autoDismissSeconds = 0f,
            Action onFinished = null,
            bool interactivePlayerThrow = true,
            bool forceWaitInEditModeForTest = false)
        {
            // Nếu lớp phủ chưa khởi tạo thì gọi callback ngay để không làm treo lượt chiến đấu.
            if (overlayRoot == null)
            {
                onFinished?.Invoke();
                return;
            }

            // Dừng hoạt ảnh cũ (nếu có) và gọi callback còn treo trước khi bắt đầu lượt mới.
            StopCurrentAnimation(invokePending: true);

            // Ghi nhận dữ liệu kết quả hai phe và reset các cờ điều khiển hoạt ảnh.
            isDuelMode = true;
            activePlayerRolls = result.playerRolls != null && result.playerRolls.Length > 0 ? result.playerRolls : new[] { 0 };
            activeMonsterRolls = result.monsterRolls != null && result.monsterRolls.Length > 0 ? result.monsterRolls : new[] { 0 };
            activeFinalPlayerTotal = result.playerRoll;
            activeFinalMonsterTotal = result.monsterRoll;
            activeOutcomeSummary = result.message ?? "";
            pendingOnFinished = onFinished;
            pendingAutoDismissSeconds = autoDismissSeconds;
            animationSettled = false;
            fastSkipRequested = false;
            isWaitingForPlayerThrow = false;
            isHoldingThrowInput = false;
            throwChargeNormalized = 0f;

            // Dựng tiêu đề theo loại quái vật và hình thức giao tranh (tập kích / bắn xa / cận chiến).
            string monsterVn = VietnameseLocalization.GetMonsterDisplayName(result.monsterType).ToUpperInvariant();
            activeMonsterLabel = monsterVn;
            string modeLabel = result.isAmbush
                ? $"BỊ TẬP KÍCH — {monsterVn}"
                : (result.isRanged ? $"BẮN TẦM XA — {monsterVn}" : $"GIAO TRANH — {monsterVn}");

            // Cập nhật tiêu đề, phụ đề chỉ số đối kháng (Tinh Thần với Ghost, Sức Mạnh với quái còn lại) và chú giải.
            titleText.text = modeLabel;
            subtitleText.text = result.monsterType == Enemy.MonsterType.Ghost
                ? "Đấu Xúc Xắc Tinh Thần"
                : "Đấu Xúc Xắc Sức Mạnh";
            legendText.text = DiceLegendString;

            // Tách hai nhãn tổng điểm sang trái (người chơi) và phải (quái vật).
            leftTotalText.rectTransform.anchoredPosition = new Vector2(-220f, 162f);
            leftTotalText.text = "BẠN: ...";
            rightTotalText.gameObject.SetActive(true);
            rightTotalText.text = $"{monsterVn}: ...";

            // Sắp xếp cụm xúc xắc của hai phe lên hai nửa bệ đá.
            PositionSlotsDuel(activePlayerRolls.Length, activeMonsterRolls.Length);

            // Bật lớp phủ lên trên cùng và ghi nhận frame mở để tránh nuốt nhầm phím/click.
            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
            isShowing = true;
            openedFrame = Time.frameCount;
            throwReleasedFrame = -1;

            // Nếu bật chế độ tung tương tác thì vào pha chờ giữ-để-lắc và khóa input nền trong Play Mode.
            if (interactivePlayerThrow && (Application.isPlaying || forceWaitInEditModeForTest))
            {
                EnterWaitingForPlayerThrowState();
                if (Application.isPlaying)
                    ModalInputLock.Acquire(ModalInputLock.DiceTray);
                return;
            }

            // Ở EditMode hoặc khi GameObject đang tắt: giải quyết đồng bộ và gọi callback ngay.
            if (!Application.isPlaying || !gameObject.activeInHierarchy)
            {
                ResolveVisualsImmediately();
                Action cb = pendingOnFinished;
                pendingOnFinished = null;
                cb?.Invoke();
                return;
            }

            // Bắt đầu tung tự động cho hai phe (ví dụ khi quái vật chủ động tấn công).
            outcomeText.text = "Đang tung xúc xắc hai phe...";
            hintText.text = "[Space / Click] Tua nhanh hoặc Tiếp tục";
            if (chargeBarRoot != null) chargeBarRoot.SetActive(false);
            ModalInputLock.Acquire(ModalInputLock.DiceTray);
            animCoroutine = StartCoroutine(PlayDiceRollRoutine(autoDismissSeconds, 0.55f));
        }

        // Chuyển giao diện sang trạng thái chờ người chơi giữ [Space / Chuột] để lắc xúc xắc trước khi tung.
        private void EnterWaitingForPlayerThrowState()
        {
            // Bật cờ chờ tung và đặt lực tích về 0.
            isWaitingForPlayerThrow = true;
            isHoldingThrowInput = false;
            throwChargeNormalized = 0f;
            // Hiện thanh tích lực và cập nhật mức hiển thị ban đầu.
            if (chargeBarRoot != null)
            {
                chargeBarRoot.SetActive(true);
                UpdateChargeBarVisual();
            }
            // Cập nhật toàn bộ dòng nhắc thao tác cho người chơi.
            if (chargePromptText != null)
                chargePromptText.text = "GIỮ [Space / CHUỘT] ĐỂ LẮC — THẢ ĐỂ TUNG";
            outcomeText.text = "Giữ [Space] hoặc Giữ Chuột để lắc xúc xắc nạp lực — thả ra để ném lên bệ đá!";
            hintText.text = "GIỮ [Space / CHUỘT] ĐỂ LẮC — THẢ ĐỂ TUNG";
            // Cho các viên xúc xắc rung nhẹ ngay từ lúc vừa mở khay.
            AnimateWaitingShake(0f, 0.14f);
        }

        // Đóng khay xúc xắc, dừng âm thanh lặp/hoạt ảnh, đặt lại cờ trạng thái và mở khóa input nền.
        public void Hide(bool invokePendingCallback = false)
        {
            // Dừng tiếng lắc xúc xắc lặp nếu đang phát.
            HauntedMansion.Audio.AudioManager.Instance?.StopLoopSfx();
            // Dừng coroutine hoạt ảnh và tùy chọn gọi callback còn treo.
            StopCurrentAnimation(invokePendingCallback);
            // Reset toàn bộ trạng thái nội bộ về mặc định.
            isShowing = false;
            isWaitingForPlayerThrow = false;
            isHoldingThrowInput = false;
            throwChargeNormalized = 0f;
            animationSettled = false;
            throwReleasedFrame = -1;
            // Ẩn thanh lực và toàn bộ lớp phủ khay xúc xắc.
            if (chargeBarRoot != null) chargeBarRoot.SetActive(false);
            if (overlayRoot != null)
            {
                overlayRoot.SetActive(false);
            }
            // Trả lại quyền nhận input cho gameplay nền.
            ModalInputLock.Release(ModalInputLock.DiceTray);
        }

        // Dừng coroutine hoạt ảnh hiện tại và xử lý callback hoàn tất (gọi ngay hoặc hủy bỏ).
        private void StopCurrentAnimation(bool invokePending)
        {
            // Ngắt coroutine nếu đang chạy.
            if (animCoroutine != null)
            {
                StopCoroutine(animCoroutine);
                animCoroutine = null;
            }

            // Nếu được yêu cầu hoàn tất callback còn treo thì lấy ra biến tạm rồi gọi sau khi xóa tham chiếu.
            if (invokePending && pendingOnFinished != null)
            {
                Action cb = pendingOnFinished;
                pendingOnFinished = null;
                cb.Invoke();
            }
            // Ngược lại chỉ xóa tham chiếu để tránh rò rỉ hoặc gọi lại nhầm.
            else if (!invokePending)
            {
                pendingOnFinished = null;
            }
        }

        // Xử lý sự kiện click lên nền tối xung quanh khay để tua nhanh hoạt ảnh hoặc đóng bảng kết quả.
        public void HandleBackdropClick()
        {
            // Bỏ qua nếu khay đang ẩn hoặc đang trong bước giữ-để-lắc.
            if (!isShowing || isWaitingForPlayerThrow)
                return;

            // Bỏ qua cú click Button.onClick phát sinh đúng cùng frame khi người chơi nhả chuột sau khi giữ-để-lắc!
            if (openedFrame == Time.frameCount || throwReleasedFrame == Time.frameCount)
                return;

            // Chuyển sang logic chung cho tua nhanh / đóng bảng.
            HandleSkipOrDismissClick();
        }

        // Tua nhanh hoạt ảnh nếu xúc xắc chưa dừng hẳn, ngược lại đóng khay và báo callback hoàn tất.
        private void HandleSkipOrDismissClick()
        {
            // Không phản hồi nếu khay không mở hoặc vẫn chờ người chơi ném.
            if (!isShowing || isWaitingForPlayerThrow)
                return;

            // Chặn nhấn đúp ngay trong frame mở khay hoặc frame vừa thả tay tung xúc xắc.
            if (openedFrame == Time.frameCount || throwReleasedFrame == Time.frameCount)
                return;

            // Nếu hoạt ảnh đang chạy dở thì bật cờ tua nhanh; nếu đã xong thì đóng khay.
            if (!animationSettled)
            {
                fastSkipRequested = true;
            }
            else
            {
                DismissAndNotify();
            }
        }

        // Lấy callback đang chờ, ẩn khay xúc xắc rồi gọi callback thông báo hoàn tất.
        private void DismissAndNotify()
        {
            // Tách callback trước khi gọi Hide để tránh vòng lặp hoặc gọi trùng.
            Action cb = pendingOnFinished;
            pendingOnFinished = null;
            Hide(invokePendingCallback: false);
            cb?.Invoke();
        }

        // Coroutine điều phối toàn bộ hoạt ảnh tung xúc xắc: bay parabol 3/4, nảy/bụi, nén-giãn tiếp đất, nhảy tổng điểm và tự đóng.
        private IEnumerator PlayDiceRollRoutine(float autoDismissSeconds, float throwPower)
        {
            // Tính thời lượng bay, độ cao đỉnh thứ nhất và độ nảy thứ hai dựa trên lực ném.
            float tossDuration = Mathf.Lerp(0.82f, 0.96f, throwPower);
            float peakHeight = Mathf.Lerp(95f, 140f, throwPower);
            float secondBounce = Mathf.Lerp(26f, 44f, throwPower);
            float elapsed = 0f;
            bool playedBounce1 = false;
            bool playedBounce2 = false;

            // Giai đoạn 1: Ném parabol góc 3/4 đồng thời + xoay lộn nhào 8 frame + bóng dưới sàn + nén/bụi khi nảy.
            while (elapsed < tossDuration && !fastSkipRequested)
            {
                // Dùng unscaledDeltaTime để hoạt ảnh vẫn mượt dù game đang tạm dừng thời gian.
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / tossDuration);
                // Phát âm thanh va chạm mặt đá ở lần tiếp đất thứ nhất (63% quãng thời gian).
                if (!playedBounce1 && t >= 0.63f)
                {
                    playedBounce1 = true;
                    HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Dice_Bounce, 0.92f);
                }
                // Phát âm thanh va chạm nhẹ hơn ở lần tiếp đất thứ hai (96% quãng thời gian).
                if (!playedBounce2 && t >= 0.96f)
                {
                    playedBounce2 = true;
                    HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Dice_Bounce, 0.72f);
                }

                // Tính độ cao nảy parabol hai nhịp (nhịp chính cao rồi nảy phụ thấp).
                float bounceH;
                bool inImpact1 = t >= 0.60f && t <= 0.69f;
                bool inImpact2 = t >= 0.92f;
                if (t < 0.63f)
                {
                    float u = t / 0.63f;
                    bounceH = Mathf.Sin(u * Mathf.PI) * peakHeight;
                }
                else
                {
                    float u = (t - 0.63f) / 0.37f;
                    bounceH = Mathf.Sin(u * Mathf.PI) * secondBounce;
                }

                // Tính tiến độ vòng bụi lan ra ở khoảnh khắc va chạm nhịp 1 hoặc nhịp 2.
                float dustProgress1 = inImpact1 ? Mathf.Clamp01((t - 0.60f) / 0.14f) : -1f;
                float dustProgress2 = inImpact2 ? Mathf.Clamp01((t - 0.92f) / 0.08f) : -1f;
                float dustT = dustProgress2 >= 0f ? dustProgress2 : dustProgress1;

                // Diễn hoạt nhóm xúc xắc người chơi từ bên trái vào (-1) và quái vật từ bên phải vào (+1).
                AnimateSideToss(playerSlots, activePlayerRolls, t, bounceH, -1f, throwPower, dustT);
                if (isDuelMode)
                {
                    AnimateSideToss(monsterSlots, activeMonsterRolls, t, bounceH, 1f, throwPower, dustT);
                }

                // Chờ sang khung hình kế tiếp.
                yield return null;
            }

            // Chốt toàn bộ xúc xắc xuống mặt đá kèm hiệu ứng nén nhẹ khi vừa tiếp đất (nếu không tua nhanh).
            SnapSideFinal(playerSlots, activePlayerRolls, withLandingSquash: !fastSkipRequested);
            if (isDuelMode)
                SnapSideFinal(monsterSlots, activeMonsterRolls, withLandingSquash: !fastSkipRequested);

            // Chạy hoạt ảnh hồi phục từ trạng thái nén (1.26, 0.76) về kích thước chuẩn trong 0.16 giây.
            if (!fastSkipRequested)
            {
                float sqTime = 0f;
                const float sqDur = 0.16f;
                while (sqTime < sqDur && !fastSkipRequested)
                {
                    sqTime += Time.unscaledDeltaTime;
                    float u = Mathf.Clamp01(sqTime / sqDur);
                    Vector3 sqScale = Vector3.Lerp(new Vector3(1.26f, 0.76f, 1f), Vector3.one, u);
                    ApplySquashAndDust(playerSlots, activePlayerRolls.Length, sqScale, u);
                    if (isDuelMode)
                        ApplySquashAndDust(monsterSlots, activeMonsterRolls.Length, sqScale, u);
                    yield return null;
                }
            }

            // Đưa tất cả viên xúc xắc về trạng thái chuẩn phẳng, không còn nén.
            SnapSideFinal(playerSlots, activePlayerRolls, withLandingSquash: false);
            if (isDuelMode)
                SnapSideFinal(monsterSlots, activeMonsterRolls, withLandingSquash: false);

            // Giai đoạn 2: Cộng dồn và bật nhãn +điểm lần lượt từng viên (~0.11s mỗi viên).
            int runningPlayer = 0;
            for (int i = 0; i < activePlayerRolls.Length && i < playerSlots.Count; i++)
            {
                int val = activePlayerRolls[i];
                runningPlayer += val;
                var slot = playerSlots[i];
                slot.popLabel.text = $"+{val}";
                slot.dieRect.localScale = Vector3.one * 1.24f;
                leftTotalText.text = isDuelMode ? $"BẠN: {runningPlayer}" : $"TỔNG: {runningPlayer}";

                // Tạm nghỉ theo thời gian thực để người chơi kịp nhìn từng viên nhảy điểm (bỏ qua nếu tua nhanh).
                if (!fastSkipRequested)
                    yield return new WaitForSecondsRealtime(0.11f);
                slot.dieRect.localScale = Vector3.one;
            }

            // Nếu là chế độ đấu đối kháng thì tiếp tục cộng dồn điểm từng viên của phe quái vật.
            int runningMonster = 0;
            if (isDuelMode)
            {
                for (int i = 0; i < activeMonsterRolls.Length && i < monsterSlots.Count; i++)
                {
                    int val = activeMonsterRolls[i];
                    runningMonster += val;
                    var slot = monsterSlots[i];
                    slot.popLabel.text = $"+{val}";
                    slot.dieRect.localScale = Vector3.one * 1.24f;
                    rightTotalText.text = $"{activeMonsterLabel}: {runningMonster}";

                    // Nghỉ ngắn giữa mỗi viên quái vật (bỏ qua nếu đã yêu cầu tua nhanh).
                    if (!fastSkipRequested)
                        yield return new WaitForSecondsRealtime(0.11f);
                    slot.dieRect.localScale = Vector3.one;
                }
            }

            // Hiển thị toàn bộ kết quả cuối cùng, đánh dấu hoạt ảnh hoàn tất và phát âm thanh thắng/thua khi đấu.
            ResolveVisualsImmediately();
            animationSettled = true;
            if (isDuelMode && Application.isPlaying)
            {
                if (activeFinalPlayerTotal > activeFinalMonsterTotal)
                    HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Dice_Win);
                else
                    HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Dice_Lose);
            }

            // Nếu có cấu hình tự đóng thì đếm ngược theo thời gian thực rồi đóng khay và gọi callback.
            if (autoDismissSeconds > 0f)
            {
                float wait = 0f;
                while (wait < autoDismissSeconds && isShowing)
                {
                    wait += Time.unscaledDeltaTime;
                    yield return null;
                }
                if (isShowing)
                {
                    DismissAndNotify();
                }
            }
        }

        // Áp dụng độ nén/giãn và lan mờ vòng bụi va chạm cho một nhóm khe xúc xắc.
        private void ApplySquashAndDust(List<DieVisualSlot> slots, int count, Vector3 scale, float dustU)
        {
            // Giới hạn số khe cần cập nhật không vượt quá danh sách sẵn có.
            count = Mathf.Min(count, slots.Count);
            for (int i = 0; i < count; i++)
            {
                var slot = slots[i];
                slot.dieRect.localScale = scale;
                // Phóng to vòng bụi đồng thời giảm độ mờ dần về 0.
                if (slot.dustRect != null && slot.dustImage != null)
                {
                    float dScale = Mathf.Lerp(0.65f, 1.45f, dustU);
                    slot.dustRect.localScale = new Vector3(dScale, dScale, 1f);
                    slot.dustImage.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.90f, 0f, dustU));
                }
            }
        }

        // Đặt tức thời toàn bộ giao diện, mặt xúc xắc, nhãn cộng điểm và tổng kết về kết quả cuối cùng.
        private void ResolveVisualsImmediately()
        {
            // Ẩn thanh tích lực nếu vẫn đang mở.
            if (chargeBarRoot != null) chargeBarRoot.SetActive(false);
            // Chốt vị trí và điền nhãn điểm cho toàn bộ xúc xắc người chơi.
            SnapSideFinal(playerSlots, activePlayerRolls, withLandingSquash: false);
            for (int i = 0; i < activePlayerRolls.Length && i < playerSlots.Count; i++)
                playerSlots[i].popLabel.text = $"+{activePlayerRolls[i]}";

            // Với chế độ đấu đối kháng thì chốt thêm phía quái vật và cập nhật cả hai nhãn tổng điểm.
            if (isDuelMode)
            {
                SnapSideFinal(monsterSlots, activeMonsterRolls, withLandingSquash: false);
                for (int i = 0; i < activeMonsterRolls.Length && i < monsterSlots.Count; i++)
                    monsterSlots[i].popLabel.text = $"+{activeMonsterRolls[i]}";

                leftTotalText.text = $"BẠN: {activeFinalPlayerTotal}";
                rightTotalText.text = $"{activeMonsterLabel}: {activeFinalMonsterTotal}";
            }
            else
            {
                // Chế độ tung đơn chỉ hiển thị một tổng điểm ở giữa.
                leftTotalText.text = $"TỔNG: {activeFinalPlayerTotal}";
            }

            // Hiển thị tóm tắt kết quả và đánh dấu hoạt ảnh đã dừng hoàn toàn.
            outcomeText.text = activeOutcomeSummary;
            animationSettled = true;
        }

        // Cập nhật vị trí bay parabol, độ xoay, biến dạng nén-giãn, frame tumble, vòng bụi và bóng đổ cho một phe trong pha tung.
        private void AnimateSideToss(
            List<DieVisualSlot> slots,
            int[] rolls,
            float t,
            float bounceH,
            float throwSign,
            float throwPower,
            float dustT)
        {
            // Tính đường cong giảm tốc bậc 3 theo phương ngang, quãng đường ném và tốc độ lộn nhào theo lực.
            int count = Mathf.Min(rolls.Length, slots.Count);
            float easeX = 1f - Mathf.Pow(1f - t, 3f);
            float throwTravel = Mathf.Lerp(145f, 200f, throwPower);
            float tumbleSpeed = Mathf.Lerp(18f, 30f, throwPower);

            // Duyệt cập nhật từng viên xúc xắc thuộc phe đang xét.
            for (int i = 0; i < count; i++)
            {
                DieVisualSlot slot = slots[i];
                // Nội suy tọa độ tiếp đất trên mặt phẳng đá từ điểm ném vào vị trí đích.
                Vector2 startPos = slot.landingPos + new Vector2(throwSign * throwTravel, 55f);
                Vector2 curGround = Vector2.Lerp(startPos, slot.landingPos, easeX);

                RectTransform rootRt = slot.root.GetComponent<RectTransform>();
                rootRt.anchoredPosition = curGround;

                // Nâng khối xúc xắc lên theo độ cao nảy bounceH tách biệt khỏi bóng trên mặt sàn.
                slot.dieRect.anchoredPosition = new Vector2(0f, bounceH);

                // Rung nghiêng nhẹ kết hợp cùng bộ 8 khung hình lập phương 3/4 đang xoay.
                float wobble = Mathf.Sin(t * 24f + i * 1.9f) * (1f - t) * 18f;
                slot.dieRect.localRotation = Quaternion.Euler(0f, 0f, wobble);

                // Kéo giãn nhẹ khi lên đỉnh cao, ép dẹp lại đúng lúc chạm mặt đá.
                if (bounceH < 6f && t > 0.55f)
                {
                    slot.dieRect.localScale = new Vector3(1.18f, 0.84f, 1f);
                }
                else
                {
                    float stretch = 1f + Mathf.Clamp01(bounceH / 140f) * 0.12f;
                    slot.dieRect.localScale = new Vector3(1f / stretch, stretch, 1f);
                }

                // Lặp qua 8 khung hình xoay isometric 3/4 khi còn trên không; sau 90% thời gian thì hiện mặt kết quả thật.
                if (tumbleFrames != null && tumbleFrames.Length > 0 && t < 0.90f)
                {
                    int tf = Mathf.FloorToInt(t * tumbleSpeed + i * 2) % tumbleFrames.Length;
                    slot.dieImage.sprite = tumbleFrames[tf];
                }
                else
                {
                    slot.dieImage.sprite = GetFaceSprite(rolls[i]);
                }

                // Cập nhật vòng bụi va chạm khi xúc xắc vừa nảy xuống bệ đá.
                if (slot.dustRect != null && slot.dustImage != null)
                {
                    if (dustT >= 0f)
                    {
                        float ds = Mathf.Lerp(0.6f, 1.35f, dustT);
                        slot.dustRect.localScale = new Vector3(ds, ds, 1f);
                        slot.dustImage.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.75f, 0f, dustT));
                    }
                    else
                    {
                        slot.dustImage.color = new Color(1f, 1f, 1f, 0f);
                    }
                }

                // Thu nhỏ bóng đổ khi viên xúc xắc bay càng cao để tạo cảm giác chiều sâu.
                float shadowScale = Mathf.Lerp(1.0f, 0.48f, Mathf.Clamp01(bounceH / 120f));
                slot.shadowRect.localScale = new Vector3(shadowScale, shadowScale, 1f);
                slot.popLabel.text = "";
            }
        }

        // Đặt tất cả xúc xắc của một phe về đúng vị trí đáp cuối cùng, mặt kết quả chính xác và ẩn các khe thừa.
        private void SnapSideFinal(List<DieVisualSlot> slots, int[] rolls, bool withLandingSquash)
        {
            int count = Mathf.Min(rolls.Length, slots.Count);
            for (int i = 0; i < slots.Count; i++)
            {
                DieVisualSlot slot = slots[i];
                if (i < count)
                {
                    // Bật khe đang dùng, đặt về đúng landingPos, trả góc xoay về 0 và hiện đúng mặt số.
                    slot.root.SetActive(true);
                    slot.root.GetComponent<RectTransform>().anchoredPosition = slot.landingPos;
                    slot.dieRect.anchoredPosition = Vector2.zero;
                    slot.dieRect.localRotation = Quaternion.identity;
                    slot.dieRect.localScale = withLandingSquash ? new Vector3(1.26f, 0.76f, 1f) : Vector3.one;
                    slot.dieImage.sprite = GetFaceSprite(rolls[i]);
                    slot.shadowRect.localScale = Vector3.one;
                    // Xóa vòng bụi nếu không còn ở khung hình nén tiếp đất.
                    if (slot.dustImage != null && !withLandingSquash)
                        slot.dustImage.color = new Color(1f, 1f, 1f, 0f);
                }
                else
                {
                    // Ẩn các khe không sử dụng.
                    slot.root.SetActive(false);
                }
            }
        }

        // Sắp xếp vị trí các viên xúc xắc thành một hàng so le nhẹ ở giữa khay cho chế độ tung đơn.
        private void PositionSlotsSingle(int count)
        {
            // Giới hạn theo số khe tối đa và tính tọa độ X bắt đầu để căn giữa hàng.
            count = Mathf.Min(count, playerSlots.Count);
            float spacing = 86f;
            float startX = -((count - 1) * spacing) * 0.5f;
            for (int i = 0; i < playerSlots.Count; i++)
            {
                DieVisualSlot slot = playerSlots[i];
                if (i < count)
                {
                    // So le cao/thấp giữa các viên chẵn lẻ để bố cục tự nhiên hơn.
                    float yWave = (i % 2 == 0) ? 16f : -16f;
                    slot.landingPos = new Vector2(startX + i * spacing, yWave + 14f);
                    playerSlots[i] = slot;
                    slot.root.SetActive(true);
                }
                else
                {
                    // Ẩn các khe dư thừa.
                    slot.root.SetActive(false);
                }
            }
        }

        // Chia đều vị trí xúc xắc sang cụm trái (người chơi) và cụm phải (quái vật) cho chế độ đấu đối kháng.
        private void PositionSlotsDuel(int playerCount, int monsterCount)
        {
            LayoutSideCluster(playerSlots, playerCount, centerX: -185f);
            LayoutSideCluster(monsterSlots, monsterCount, centerX: 185f);
        }

        // Dàn đều một cụm xúc xắc thành lưới tối đa 3 cột căn giữa quanh tọa độ centerX.
        private void LayoutSideCluster(List<DieVisualSlot> slots, int count, float centerX)
        {
            // Tính số cột, số hàng và khoảng cách ô giữa các viên xúc xắc.
            count = Mathf.Min(count, slots.Count);
            int cols = Mathf.Min(3, Mathf.Max(1, count));
            int rows = Mathf.CeilToInt(count / (float)cols);
            float dx = 80f;
            float dy = 78f;

            // Gán tọa độ lưới căn giữa từng hàng (kể cả hàng cuối nếu không đầy cột).
            for (int i = 0; i < slots.Count; i++)
            {
                DieVisualSlot slot = slots[i];
                if (i < count)
                {
                    int r = i / cols;
                    int c = i % cols;
                    int colsInRow = (r == rows - 1) ? (count - r * cols) : cols;
                    float x = centerX + (c - (colsInRow - 1) * 0.5f) * dx;
                    float y = 20f + ((rows - 1) * 0.5f - r) * dy;
                    slot.landingPos = new Vector2(x, y);
                    slots[i] = slot;
                    slot.root.SetActive(true);
                }
                else
                {
                    // Ẩn các khe không dùng tới.
                    slot.root.SetActive(false);
                }
            }
        }

        // Ẩn toàn bộ GameObject của danh sách khe xúc xắc được truyền vào.
        private void HideSlots(List<DieVisualSlot> slots)
        {
            for (int i = 0; i < slots.Count; i++)
                slots[i].root.SetActive(false);
        }

        // Trả về sprite mặt xúc xắc tương ứng với giá trị 0, 1 hoặc 2 (có dự phòng sinh lại từ PixelArtUIGenerator).
        private Sprite GetFaceSprite(int face)
        {
            switch (face)
            {
                case 0: return diceFace0 != null ? diceFace0 : PixelArtUIGenerator.GetIsoDieFaceSprite(0);
                case 1: return diceFace1 != null ? diceFace1 : PixelArtUIGenerator.GetIsoDieFaceSprite(1);
                case 2: return diceFace2 != null ? diceFace2 : PixelArtUIGenerator.GetIsoDieFaceSprite(2);
                default: return diceFace0 != null ? diceFace0 : PixelArtUIGenerator.GetIsoDieFaceSprite(0);
            }
        }

        // Hàm tiện ích tạo nhanh một đối tượng TextMeshProUGUI căn giữa anchor với cấu hình font, cỡ chữ, màu và kích thước cho trước.
        private static TMP_Text CreateText(
            Transform parent, string name, TMP_FontAsset font, float size,
            TextAlignmentOptions align, Color color, Vector2 pos, Vector2 sizeDelta)
        {
            // Tạo GameObject con và cấu hình RectTransform theo tâm cha.
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;

            // Gắn TextMeshProUGUI, tắt raycastTarget để không chặn thao tác click nền rồi trả về.
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
