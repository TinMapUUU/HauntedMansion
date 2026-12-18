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
    /// <summary>
    /// Unified 3/4 Isometric Pixel-Art Dice Roll Overlay:
    /// - Dims background around a flat-topped isometric stone tray (960x600 enlarged typography).
    /// - Uses chunky 3/4 isometric pixel-art cubes (top + left + right shaded faces) and 8 angled
    ///   3/4 mid-air tumbling frames, plus landing squash-and-stretch and pixel impact dust rings.
    /// - Supports interactive Player Hold-to-Shake & Release manual throw ("GIỮ [Space / CHUỘT] ĐỂ LẮC — THẢ ĐỂ TUNG")
    ///   for player-initiated rolls in PlayMode, while keeping Boss/Minion rolls brisk & automatic.
    /// - Displays the updated face legend: "0 ×3  |  1 ×2  |  2 ×1".
    /// - In EditMode / non-playing mode, resolves synchronously for deterministic unit tests.
    /// </summary>
    public class DiceTrayOverlayView : MonoBehaviour
    {
        private const int MaxDiceSlotsPerSide = 8;
        private const string DiceLegendString = "Mặt xúc xắc chuẩn:  0 ×3  |  1 ×2  |  2 ×1";

        private GameObject overlayRoot;
        private TMP_Text titleText;
        private TMP_Text subtitleText;
        private TMP_Text legendText;
        private TMP_Text leftTotalText;
        private TMP_Text rightTotalText;
        private TMP_Text outcomeText;
        private TMP_Text hintText;
        private Button dismissBackdropButton;

        // Interactive Hold-to-Shake Charge UI
        private GameObject chargeBarRoot;
        private RectTransform chargeFillRect;
        private Image chargeFillImage;
        private TMP_Text chargePromptText;

        private Sprite diceFace0;
        private Sprite diceFace1;
        private Sprite diceFace2;
        private Sprite[] tumbleFrames;

        private readonly List<DieVisualSlot> playerSlots = new List<DieVisualSlot>();
        private readonly List<DieVisualSlot> monsterSlots = new List<DieVisualSlot>();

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

        private int[] activePlayerRolls = Array.Empty<int>();
        private int[] activeMonsterRolls = Array.Empty<int>();
        private int activeFinalPlayerTotal = 0;
        private int activeFinalMonsterTotal = 0;
        private string activeMonsterLabel = "QUÁI";
        private string activeOutcomeSummary = "";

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

        public void Initialize(Transform canvasParent, Sprite face0, Sprite face1, Sprite face2, TMP_FontAsset font)
        {
            // Upgrade to chunky 3/4 isometric pixel-art cubes + 8 angled 3/4 mid-air tumble frames
            diceFace0 = PixelArtUIGenerator.GetIsoDieFaceSprite(0) ?? face0;
            diceFace1 = PixelArtUIGenerator.GetIsoDieFaceSprite(1) ?? face1;
            diceFace2 = PixelArtUIGenerator.GetIsoDieFaceSprite(2) ?? face2;
            tumbleFrames = PixelArtUIGenerator.GetIsoDieTumbleFrames();

            if (overlayRoot != null)
                return;

            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            // Root full-screen dimmer
            overlayRoot = new GameObject("DiceTray25D_Overlay");
            overlayRoot.transform.SetParent(canvasParent, false);
            RectTransform rootRt = overlayRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            Image dimBg = overlayRoot.AddComponent<Image>();
            dimBg.color = new Color(0.02f, 0.02f, 0.05f, 0.80f);

            dismissBackdropButton = overlayRoot.AddComponent<Button>();
            dismissBackdropButton.transition = Selectable.Transition.None;
            dismissBackdropButton.onClick.AddListener(HandleBackdropClick);

            // Center card container (enlarged 960x600 for crisp readable typography)
            GameObject card = new GameObject("TrayContainer");
            card.transform.SetParent(overlayRoot.transform, false);
            RectTransform cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(960f, 600f);
            cardRt.anchoredPosition = Vector2.zero;

            // Header Title
            titleText = CreateText(card.transform, "TitleText", activeFont, 34, TextAlignmentOptions.Center,
                new Color(0.98f, 0.85f, 0.45f), new Vector2(0f, 256f), new Vector2(920f, 48f));
            titleText.enableAutoSizing = true;
            titleText.fontSizeMin = 24;
            titleText.fontSizeMax = 34;
            subtitleText = CreateText(card.transform, "SubtitleText", activeFont, 24, TextAlignmentOptions.Center,
                new Color(0.84f, 0.88f, 0.96f), new Vector2(0f, 212f), new Vector2(920f, 34f));

            // Isometric Pixel Stone Tray (flat top surface)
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

            // Dice face legend pinned below stone rim
            legendText = CreateText(card.transform, "LegendText", activeFont, 22, TextAlignmentOptions.Center,
                new Color(0.78f, 0.84f, 0.94f), new Vector2(0f, -152f), new Vector2(760f, 30f));
            legendText.text = DiceLegendString;

            // Interactive Hold-to-Shake Charge Meter Bar (shown only during WaitingForPlayerThrow)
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

            chargePromptText = CreateText(chargeBarRoot.transform, "ChargePrompt", activeFont, 22, TextAlignmentOptions.Center,
                new Color(1.0f, 0.92f, 0.55f), new Vector2(0f, 28f), new Vector2(760f, 30f));
            chargePromptText.text = "GIỮ [Space / CHUỘT] ĐỂ LẮC — THẢ ĐỂ TUNG";
            chargeBarRoot.SetActive(false);

            // Totals (Left = Player/Single, Right = Monster/Boss)
            leftTotalText = CreateText(card.transform, "LeftTotalText", activeFont, 32, TextAlignmentOptions.Center,
                new Color(0.45f, 0.96f, 0.55f), new Vector2(-220f, 162f), new Vector2(360f, 42f));
            rightTotalText = CreateText(card.transform, "RightTotalText", activeFont, 32, TextAlignmentOptions.Center,
                new Color(0.98f, 0.36f, 0.38f), new Vector2(220f, 162f), new Vector2(360f, 42f));

            // Outcome summary box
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

            outcomeText = CreateText(outBg.transform, "OutcomeText", activeFont, 26, TextAlignmentOptions.Center,
                new Color(0.98f, 0.94f, 0.82f), Vector2.zero, new Vector2(852f, 68f));
            outcomeText.textWrappingMode = TextWrappingModes.Normal;
            outcomeText.enableAutoSizing = true;
            outcomeText.fontSizeMin = 20;
            outcomeText.fontSizeMax = 26;

            hintText = CreateText(card.transform, "HintText", activeFont, 22, TextAlignmentOptions.Center,
                new Color(0.76f, 0.80f, 0.90f, 0.90f), new Vector2(0f, -270f), new Vector2(760f, 30f));
            hintText.text = "[Space / Click] Tua nhanh hoặc Tiếp tục";

            // Build 3/4 isometric dice slots on the flat stone tray
            playerSlots.Clear();
            monsterSlots.Clear();
            for (int i = 0; i < MaxDiceSlotsPerSide; i++)
            {
                playerSlots.Add(CreateDieSlot(trayObj.transform, $"PlayerDie_{i}", activeFont, new Color(0.55f, 1f, 0.62f)));
                monsterSlots.Add(CreateDieSlot(trayObj.transform, $"MonsterDie_{i}", activeFont, new Color(1f, 0.45f, 0.45f)));
            }

            overlayRoot.SetActive(false);
        }

        private DieVisualSlot CreateDieSlot(Transform parent, string name, TMP_FontAsset font, Color popColor)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            RectTransform rootRt = root.AddComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 0.5f);
            rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.sizeDelta = new Vector2(78f, 78f);

            // Impact Dust Ring (flashes on stone tray when die lands!)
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

            // Ground shadow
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

            // 3/4 Isometric Die Cube sprite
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

            // Floating +0/+1/+2 tally pop label
            TMP_Text pop = CreateText(root.transform, "PopValue", font, 26, TextAlignmentOptions.Center,
                popColor, new Vector2(0f, 46f), new Vector2(66f, 30f));
            pop.text = "";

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

        private void Update()
        {
            if (!isShowing)
                return;

            // Ignore the exact key press that opened this overlay (e.g. [Space] from RoomEventLetterView)
            if (Application.isPlaying && openedFrame == Time.frameCount)
                return;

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
            bool enterPressedThisFrame = Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame;
            bool mousePressedThisFrame = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
            bool mouseHeld = Mouse.current != null && Mouse.current.leftButton.isPressed;

            if (enterPressedThisFrame)
            {
                ReleasePlayerThrow(0.55f);
                return;
            }

            if (spacePressedThisFrame || mousePressedThisFrame)
            {
                isHoldingThrowInput = true;
                HauntedMansion.Audio.AudioManager.Instance?.StartLoopSfx(HauntedMansion.Audio.SoundId.Sfx_Dice_ShakeLoop);
            }

            if (isHoldingThrowInput && (spaceHeld || mouseHeld))
            {
                throwChargeNormalized = Mathf.Clamp01(throwChargeNormalized + Time.unscaledDeltaTime * 1.15f);
                UpdateChargeBarVisual();
                AnimateWaitingShake(Time.unscaledTime, 0.25f + throwChargeNormalized * 0.75f);
            }
            else if (isHoldingThrowInput && !spaceHeld && !mouseHeld)
            {
                // Released after holding (or quick tap -> minimum 0.35 power)
                float power = Mathf.Max(0.35f, throwChargeNormalized);
                ReleasePlayerThrow(power);
            }
            else
            {
                // Idle gentle tremble on the stone tray awaiting player's hand
                UpdateChargeBarVisual();
                AnimateWaitingShake(Time.unscaledTime, 0.14f);
            }
        }

        private void UpdateChargeBarVisual()
        {
            if (chargeFillRect == null || chargeBarRoot == null)
                return;

            float maxW = 454f;
            float fillW = Mathf.Lerp(8f, maxW, throwChargeNormalized);
            chargeFillRect.sizeDelta = new Vector2(fillW, -6f);
            if (chargeFillImage != null)
            {
                chargeFillImage.color = Color.Lerp(
                    new Color(0.95f, 0.78f, 0.25f, 1f),
                    new Color(0.95f, 0.24f, 0.26f, 1f),
                    throwChargeNormalized);
            }
        }

        private void AnimateWaitingShake(float time, float intensity)
        {
            float freq = Mathf.Lerp(14f, 44f, intensity);
            float amp = Mathf.Lerp(1.6f, 9.5f, intensity);
            int count = Mathf.Min(activePlayerRolls.Length, playerSlots.Count);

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
                if (intensity > 0.30f && tumbleFrames != null && tumbleFrames.Length > 0)
                {
                    int tf = Mathf.FloorToInt(time * (10f + intensity * 14f) + i) % tumbleFrames.Length;
                    slot.dieImage.sprite = tumbleFrames[tf];
                }
                else
                {
                    slot.dieImage.sprite = GetFaceSprite(i % 3);
                }
                slot.popLabel.text = "";
            }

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

        /// <summary>
        /// Publicly callable for both input release and deterministic unit tests verifying Hold-to-Shake release.
        /// </summary>
        public void ReleasePlayerThrow(float throwPower = 0.5f)
        {
            if (!isWaitingForPlayerThrow)
                return;

            isWaitingForPlayerThrow = false;
            isHoldingThrowInput = false;
            throwReleasedFrame = Time.frameCount;
            HauntedMansion.Audio.AudioManager.Instance?.StopLoopSfx();
            if (Application.isPlaying)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Dice_Throw);
            if (chargeBarRoot != null)
                chargeBarRoot.SetActive(false);

            outcomeText.text = isDuelMode ? "Đang tung xúc xắc hai phe..." : "Đang tung xúc xắc...";
            hintText.text = "[Space / Click] Tua nhanh hoặc Tiếp tục";

            if (!Application.isPlaying || !gameObject.activeInHierarchy)
            {
                ResolveVisualsImmediately();
                Action cb = pendingOnFinished;
                pendingOnFinished = null;
                cb?.Invoke();
                return;
            }

            animCoroutine = StartCoroutine(PlayDiceRollRoutine(pendingAutoDismissSeconds, Mathf.Clamp(throwPower, 0.35f, 1.0f)));
        }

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
            if (overlayRoot == null)
            {
                onFinished?.Invoke();
                return;
            }

            StopCurrentAnimation(invokePending: true);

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

            titleText.text = title ?? "TUNG XÚC XẮC";
            subtitleText.text = subtitle ?? "";
            legendText.text = DiceLegendString;
            leftTotalText.rectTransform.anchoredPosition = new Vector2(0f, 162f);
            leftTotalText.text = "TỔNG: ...";
            rightTotalText.gameObject.SetActive(false);

            PositionSlotsSingle(activePlayerRolls.Length);
            HideSlots(monsterSlots);

            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
            isShowing = true;
            openedFrame = Time.frameCount;
            throwReleasedFrame = -1;

            if (interactivePlayerThrow && (Application.isPlaying || forceWaitInEditModeForTest))
            {
                EnterWaitingForPlayerThrowState();
                if (Application.isPlaying)
                    ModalInputLock.Acquire(ModalInputLock.DiceTray);
                return;
            }

            if (!Application.isPlaying || !gameObject.activeInHierarchy)
            {
                // Synchronous deterministic resolution for EditMode unit tests
                ResolveVisualsImmediately();
                Action cb = pendingOnFinished;
                pendingOnFinished = null;
                cb?.Invoke();
                return;
            }

            outcomeText.text = "Đang tung xúc xắc...";
            hintText.text = "[Space / Click] Tua nhanh hoặc Tiếp tục";
            if (chargeBarRoot != null) chargeBarRoot.SetActive(false);
            ModalInputLock.Acquire(ModalInputLock.DiceTray);
            animCoroutine = StartCoroutine(PlayDiceRollRoutine(autoDismissSeconds, 0.55f));
        }

        public void ShowDuelRoll(
            DuelResult result,
            float autoDismissSeconds = 0f,
            Action onFinished = null,
            bool interactivePlayerThrow = true,
            bool forceWaitInEditModeForTest = false)
        {
            if (overlayRoot == null)
            {
                onFinished?.Invoke();
                return;
            }

            StopCurrentAnimation(invokePending: true);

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

            string monsterVn = VietnameseLocalization.GetMonsterDisplayName(result.monsterType).ToUpperInvariant();
            activeMonsterLabel = monsterVn;
            string modeLabel = result.isAmbush
                ? $"BỊ TẬP KÍCH — {monsterVn}"
                : (result.isRanged ? $"BẮN TẦM XA — {monsterVn}" : $"GIAO TRANH — {monsterVn}");

            titleText.text = modeLabel;
            subtitleText.text = result.monsterType == Enemy.MonsterType.Ghost
                ? "Đấu Xúc Xắc Tinh Thần"
                : "Đấu Xúc Xắc Sức Mạnh";
            legendText.text = DiceLegendString;

            leftTotalText.rectTransform.anchoredPosition = new Vector2(-220f, 162f);
            leftTotalText.text = "BẠN: ...";
            rightTotalText.gameObject.SetActive(true);
            rightTotalText.text = $"{monsterVn}: ...";

            PositionSlotsDuel(activePlayerRolls.Length, activeMonsterRolls.Length);

            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
            isShowing = true;
            openedFrame = Time.frameCount;
            throwReleasedFrame = -1;

            if (interactivePlayerThrow && (Application.isPlaying || forceWaitInEditModeForTest))
            {
                EnterWaitingForPlayerThrowState();
                if (Application.isPlaying)
                    ModalInputLock.Acquire(ModalInputLock.DiceTray);
                return;
            }

            if (!Application.isPlaying || !gameObject.activeInHierarchy)
            {
                ResolveVisualsImmediately();
                Action cb = pendingOnFinished;
                pendingOnFinished = null;
                cb?.Invoke();
                return;
            }

            outcomeText.text = "Đang tung xúc xắc hai phe...";
            hintText.text = "[Space / Click] Tua nhanh hoặc Tiếp tục";
            if (chargeBarRoot != null) chargeBarRoot.SetActive(false);
            ModalInputLock.Acquire(ModalInputLock.DiceTray);
            animCoroutine = StartCoroutine(PlayDiceRollRoutine(autoDismissSeconds, 0.55f));
        }

        private void EnterWaitingForPlayerThrowState()
        {
            isWaitingForPlayerThrow = true;
            isHoldingThrowInput = false;
            throwChargeNormalized = 0f;
            if (chargeBarRoot != null)
            {
                chargeBarRoot.SetActive(true);
                UpdateChargeBarVisual();
            }
            if (chargePromptText != null)
                chargePromptText.text = "GIỮ [Space / CHUỘT] ĐỂ LẮC — THẢ ĐỂ TUNG";
            outcomeText.text = "Giữ [Space] hoặc Giữ Chuột để lắc xúc xắc nạp lực — thả ra để ném lên bệ đá!";
            hintText.text = "GIỮ [Space / CHUỘT] ĐỂ LẮC — THẢ ĐỂ TUNG";
            AnimateWaitingShake(0f, 0.14f);
        }

        public void Hide(bool invokePendingCallback = false)
        {
            HauntedMansion.Audio.AudioManager.Instance?.StopLoopSfx();
            StopCurrentAnimation(invokePendingCallback);
            isShowing = false;
            isWaitingForPlayerThrow = false;
            isHoldingThrowInput = false;
            throwChargeNormalized = 0f;
            animationSettled = false;
            throwReleasedFrame = -1;
            if (chargeBarRoot != null) chargeBarRoot.SetActive(false);
            if (overlayRoot != null)
            {
                overlayRoot.SetActive(false);
            }
            ModalInputLock.Release(ModalInputLock.DiceTray);
        }

        private void StopCurrentAnimation(bool invokePending)
        {
            if (animCoroutine != null)
            {
                StopCoroutine(animCoroutine);
                animCoroutine = null;
            }

            if (invokePending && pendingOnFinished != null)
            {
                Action cb = pendingOnFinished;
                pendingOnFinished = null;
                cb.Invoke();
            }
            else if (!invokePending)
            {
                pendingOnFinished = null;
            }
        }

        public void HandleBackdropClick()
        {
            if (!isShowing || isWaitingForPlayerThrow)
                return;

            // Ignore same-frame Button.onClick fired by the mouse-up release of Hold-to-Shake!
            if (openedFrame == Time.frameCount || throwReleasedFrame == Time.frameCount)
                return;

            HandleSkipOrDismissClick();
        }

        private void HandleSkipOrDismissClick()
        {
            if (!isShowing || isWaitingForPlayerThrow)
                return;

            if (openedFrame == Time.frameCount || throwReleasedFrame == Time.frameCount)
                return;

            if (!animationSettled)
            {
                fastSkipRequested = true;
            }
            else
            {
                DismissAndNotify();
            }
        }

        private void DismissAndNotify()
        {
            Action cb = pendingOnFinished;
            pendingOnFinished = null;
            Hide(invokePendingCallback: false);
            cb?.Invoke();
        }

        private IEnumerator PlayDiceRollRoutine(float autoDismissSeconds, float throwPower)
        {
            float tossDuration = Mathf.Lerp(0.82f, 0.96f, throwPower);
            float peakHeight = Mathf.Lerp(95f, 140f, throwPower);
            float secondBounce = Mathf.Lerp(26f, 44f, throwPower);
            float elapsed = 0f;
            bool playedBounce1 = false;
            bool playedBounce2 = false;

            // Phase 1: Simultaneous 3/4 parabolic toss + 8-frame 3D tumbling + ground shadows + landing squash & dust
            while (elapsed < tossDuration && !fastSkipRequested)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / tossDuration);
                if (!playedBounce1 && t >= 0.63f)
                {
                    playedBounce1 = true;
                    HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Dice_Bounce, 0.92f);
                }
                if (!playedBounce2 && t >= 0.96f)
                {
                    playedBounce2 = true;
                    HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Dice_Bounce, 0.72f);
                }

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

                float dustProgress1 = inImpact1 ? Mathf.Clamp01((t - 0.60f) / 0.14f) : -1f;
                float dustProgress2 = inImpact2 ? Mathf.Clamp01((t - 0.92f) / 0.08f) : -1f;
                float dustT = dustProgress2 >= 0f ? dustProgress2 : dustProgress1;

                AnimateSideToss(playerSlots, activePlayerRolls, t, bounceH, -1f, throwPower, dustT);
                if (isDuelMode)
                {
                    AnimateSideToss(monsterSlots, activeMonsterRolls, t, bounceH, 1f, throwPower, dustT);
                }

                yield return null;
            }

            // Snap all dice onto stone surface with brief landing squash-and-stretch + pixel dust ring
            SnapSideFinal(playerSlots, activePlayerRolls, withLandingSquash: !fastSkipRequested);
            if (isDuelMode)
                SnapSideFinal(monsterSlots, activeMonsterRolls, withLandingSquash: !fastSkipRequested);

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

            SnapSideFinal(playerSlots, activePlayerRolls, withLandingSquash: false);
            if (isDuelMode)
                SnapSideFinal(monsterSlots, activeMonsterRolls, withLandingSquash: false);

            // Phase 2: Fast staggered tally pop-up (~0.11s per die)
            int runningPlayer = 0;
            for (int i = 0; i < activePlayerRolls.Length && i < playerSlots.Count; i++)
            {
                int val = activePlayerRolls[i];
                runningPlayer += val;
                var slot = playerSlots[i];
                slot.popLabel.text = $"+{val}";
                slot.dieRect.localScale = Vector3.one * 1.24f;
                leftTotalText.text = isDuelMode ? $"BẠN: {runningPlayer}" : $"TỔNG: {runningPlayer}";

                if (!fastSkipRequested)
                    yield return new WaitForSecondsRealtime(0.11f);
                slot.dieRect.localScale = Vector3.one;
            }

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

                    if (!fastSkipRequested)
                        yield return new WaitForSecondsRealtime(0.11f);
                    slot.dieRect.localScale = Vector3.one;
                }
            }

            ResolveVisualsImmediately();
            animationSettled = true;
            if (isDuelMode && Application.isPlaying)
            {
                if (activeFinalPlayerTotal > activeFinalMonsterTotal)
                    HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Dice_Win);
                else
                    HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Dice_Lose);
            }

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

        private void ApplySquashAndDust(List<DieVisualSlot> slots, int count, Vector3 scale, float dustU)
        {
            count = Mathf.Min(count, slots.Count);
            for (int i = 0; i < count; i++)
            {
                var slot = slots[i];
                slot.dieRect.localScale = scale;
                if (slot.dustRect != null && slot.dustImage != null)
                {
                    float dScale = Mathf.Lerp(0.65f, 1.45f, dustU);
                    slot.dustRect.localScale = new Vector3(dScale, dScale, 1f);
                    slot.dustImage.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.90f, 0f, dustU));
                }
            }
        }

        private void ResolveVisualsImmediately()
        {
            if (chargeBarRoot != null) chargeBarRoot.SetActive(false);
            SnapSideFinal(playerSlots, activePlayerRolls, withLandingSquash: false);
            for (int i = 0; i < activePlayerRolls.Length && i < playerSlots.Count; i++)
                playerSlots[i].popLabel.text = $"+{activePlayerRolls[i]}";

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
                leftTotalText.text = $"TỔNG: {activeFinalPlayerTotal}";
            }

            outcomeText.text = activeOutcomeSummary;
            animationSettled = true;
        }

        private void AnimateSideToss(
            List<DieVisualSlot> slots,
            int[] rolls,
            float t,
            float bounceH,
            float throwSign,
            float throwPower,
            float dustT)
        {
            int count = Mathf.Min(rolls.Length, slots.Count);
            float easeX = 1f - Mathf.Pow(1f - t, 3f);
            float throwTravel = Mathf.Lerp(145f, 200f, throwPower);
            float tumbleSpeed = Mathf.Lerp(18f, 30f, throwPower);

            for (int i = 0; i < count; i++)
            {
                DieVisualSlot slot = slots[i];
                Vector2 startPos = slot.landingPos + new Vector2(throwSign * throwTravel, 55f);
                Vector2 curGround = Vector2.Lerp(startPos, slot.landingPos, easeX);

                RectTransform rootRt = slot.root.GetComponent<RectTransform>();
                rootRt.anchoredPosition = curGround;

                slot.dieRect.anchoredPosition = new Vector2(0f, bounceH);

                // Subtle tilt wobble combined with real 8-frame 3/4 cube tumbling frames!
                float wobble = Mathf.Sin(t * 24f + i * 1.9f) * (1f - t) * 18f;
                slot.dieRect.localRotation = Quaternion.Euler(0f, 0f, wobble);

                // Stretch slightly at peak height, squash right on bounce contact
                if (bounceH < 6f && t > 0.55f)
                {
                    slot.dieRect.localScale = new Vector3(1.18f, 0.84f, 1f);
                }
                else
                {
                    float stretch = 1f + Mathf.Clamp01(bounceH / 140f) * 0.12f;
                    slot.dieRect.localScale = new Vector3(1f / stretch, stretch, 1f);
                }

                // Cycle 8 angled 3/4 isometric tumble frames while airborne
                if (tumbleFrames != null && tumbleFrames.Length > 0 && t < 0.90f)
                {
                    int tf = Mathf.FloorToInt(t * tumbleSpeed + i * 2) % tumbleFrames.Length;
                    slot.dieImage.sprite = tumbleFrames[tf];
                }
                else
                {
                    slot.dieImage.sprite = GetFaceSprite(rolls[i]);
                }

                // Impact dust ring on stone bounce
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

                // Ground shadow shrinks when die is higher
                float shadowScale = Mathf.Lerp(1.0f, 0.48f, Mathf.Clamp01(bounceH / 120f));
                slot.shadowRect.localScale = new Vector3(shadowScale, shadowScale, 1f);
                slot.popLabel.text = "";
            }
        }

        private void SnapSideFinal(List<DieVisualSlot> slots, int[] rolls, bool withLandingSquash)
        {
            int count = Mathf.Min(rolls.Length, slots.Count);
            for (int i = 0; i < slots.Count; i++)
            {
                DieVisualSlot slot = slots[i];
                if (i < count)
                {
                    slot.root.SetActive(true);
                    slot.root.GetComponent<RectTransform>().anchoredPosition = slot.landingPos;
                    slot.dieRect.anchoredPosition = Vector2.zero;
                    slot.dieRect.localRotation = Quaternion.identity;
                    slot.dieRect.localScale = withLandingSquash ? new Vector3(1.26f, 0.76f, 1f) : Vector3.one;
                    slot.dieImage.sprite = GetFaceSprite(rolls[i]);
                    slot.shadowRect.localScale = Vector3.one;
                    if (slot.dustImage != null && !withLandingSquash)
                        slot.dustImage.color = new Color(1f, 1f, 1f, 0f);
                }
                else
                {
                    slot.root.SetActive(false);
                }
            }
        }

        private void PositionSlotsSingle(int count)
        {
            count = Mathf.Min(count, playerSlots.Count);
            float spacing = 86f;
            float startX = -((count - 1) * spacing) * 0.5f;
            for (int i = 0; i < playerSlots.Count; i++)
            {
                DieVisualSlot slot = playerSlots[i];
                if (i < count)
                {
                    float yWave = (i % 2 == 0) ? 16f : -16f;
                    slot.landingPos = new Vector2(startX + i * spacing, yWave + 14f);
                    playerSlots[i] = slot;
                    slot.root.SetActive(true);
                }
                else
                {
                    slot.root.SetActive(false);
                }
            }
        }

        private void PositionSlotsDuel(int playerCount, int monsterCount)
        {
            LayoutSideCluster(playerSlots, playerCount, centerX: -185f);
            LayoutSideCluster(monsterSlots, monsterCount, centerX: 185f);
        }

        private void LayoutSideCluster(List<DieVisualSlot> slots, int count, float centerX)
        {
            count = Mathf.Min(count, slots.Count);
            int cols = Mathf.Min(3, Mathf.Max(1, count));
            int rows = Mathf.CeilToInt(count / (float)cols);
            float dx = 80f;
            float dy = 78f;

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
                    slot.root.SetActive(false);
                }
            }
        }

        private void HideSlots(List<DieVisualSlot> slots)
        {
            for (int i = 0; i < slots.Count; i++)
                slots[i].root.SetActive(false);
        }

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
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
