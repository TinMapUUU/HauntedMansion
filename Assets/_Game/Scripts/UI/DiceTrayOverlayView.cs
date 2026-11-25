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
    /// Unified 2.5D Pixel-Art Dice Roll Overlay:
    /// - Dims background around a flat-topped isometric stone tray.
    /// - Launches all N dice simultaneously with 2.5D parabolic bounce arcs, ground shadows,
    ///   and rapid cycling of Dice_Face_0/1/2 sprites settling in ~0.85s, followed by fast staggered
    ///   tally pop-ups (~0.12s/die) to compute the final total.
    /// - Displays the GDD face legend: "0 ×2  |  1 ×3  |  2 ×1".
    /// - Supports both Single-Side Roll (Room Events, Movement) and 2-Side Duel Roll (Combat & Ambush).
    /// - Space / Click fast-resolves or closes; auto-dismiss supported for Monster Turn rolls.
    /// - In EditMode / non-playing mode, resolves synchronously for deterministic unit tests.
    /// </summary>
    public class DiceTrayOverlayView : MonoBehaviour
    {
        private const int MaxDiceSlotsPerSide = 8;

        private GameObject overlayRoot;
        private TMP_Text titleText;
        private TMP_Text subtitleText;
        private TMP_Text legendText;
        private TMP_Text leftTotalText;
        private TMP_Text rightTotalText;
        private TMP_Text outcomeText;
        private TMP_Text hintText;
        private Button dismissBackdropButton;

        private Sprite diceFace0;
        private Sprite diceFace1;
        private Sprite diceFace2;

        private readonly List<DieVisualSlot> playerSlots = new List<DieVisualSlot>();
        private readonly List<DieVisualSlot> monsterSlots = new List<DieVisualSlot>();

        private Coroutine animCoroutine;
        private Action pendingOnFinished;
        private bool isShowing = false;
        private bool animationSettled = false;
        private bool fastSkipRequested = false;
        private bool isDuelMode = false;
        private int openedFrame = -1;

        private int[] activePlayerRolls = Array.Empty<int>();
        private int[] activeMonsterRolls = Array.Empty<int>();
        private int activeFinalPlayerTotal = 0;
        private int activeFinalMonsterTotal = 0;
        private string activeMonsterLabel = "QUÁI";
        private string activeOutcomeSummary = "";

        public bool IsShowing => isShowing && overlayRoot != null && overlayRoot.activeSelf;
        public string LastTitleText => titleText != null ? titleText.text : "";
        public string LastLegendText => legendText != null ? legendText.text : "";
        public string LastOutcomeText => outcomeText != null ? outcomeText.text : "";
        public int ActivePlayerDiceCount => activePlayerRolls != null ? activePlayerRolls.Length : 0;
        public int ActiveMonsterDiceCount => activeMonsterRolls != null ? activeMonsterRolls.Length : 0;

        private struct DieVisualSlot
        {
            public GameObject root;
            public RectTransform dieRect;
            public Image dieImage;
            public RectTransform shadowRect;
            public Image shadowImage;
            public TMP_Text popLabel;
            public Vector2 landingPos;
        }

        public void Initialize(Transform canvasParent, Sprite face0, Sprite face1, Sprite face2, TMP_FontAsset font)
        {
            diceFace0 = face0;
            diceFace1 = face1;
            diceFace2 = face2;

#if UNITY_EDITOR
            if (diceFace0 == null) diceFace0 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/UI/Dice_Face_0.png");
            if (diceFace1 == null) diceFace1 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/UI/Dice_Face_1.png");
            if (diceFace2 == null) diceFace2 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/UI/Dice_Face_2.png");
#endif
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
            dimBg.color = new Color(0.02f, 0.02f, 0.05f, 0.78f);

            dismissBackdropButton = overlayRoot.AddComponent<Button>();
            dismissBackdropButton.transition = Selectable.Transition.None;
            dismissBackdropButton.onClick.AddListener(HandleSkipOrDismissClick);

            // Center card container
            GameObject card = new GameObject("TrayContainer");
            card.transform.SetParent(overlayRoot.transform, false);
            RectTransform cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.pivot = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(760f, 470f);
            cardRt.anchoredPosition = Vector2.zero;

            // Header Title
            titleText = CreateText(card.transform, "TitleText", activeFont, 30, TextAlignmentOptions.Center,
                new Color(0.98f, 0.85f, 0.45f), new Vector2(0f, 198f), new Vector2(720f, 42f));
            titleText.enableAutoSizing = true;
            titleText.fontSizeMin = 20;
            titleText.fontSizeMax = 30;
            subtitleText = CreateText(card.transform, "SubtitleText", activeFont, 20, TextAlignmentOptions.Center,
                new Color(0.82f, 0.86f, 0.94f), new Vector2(0f, 162f), new Vector2(720f, 30f));

            // Isometric Pixel Stone Tray (flat top surface)
            GameObject trayObj = new GameObject("IsometricStoneTray");
            trayObj.transform.SetParent(card.transform, false);
            RectTransform trayRt = trayObj.AddComponent<RectTransform>();
            trayRt.anchorMin = new Vector2(0.5f, 0.5f);
            trayRt.anchorMax = new Vector2(0.5f, 0.5f);
            trayRt.sizeDelta = new Vector2(620f, 270f);
            trayRt.anchoredPosition = new Vector2(0f, 10f);
            Image trayImg = trayObj.AddComponent<Image>();
            trayImg.sprite = PixelArtUIGenerator.GetIsometricStoneTraySprite();
            trayImg.preserveAspect = false;
            trayImg.raycastTarget = false;

            // Dice face legend pinned below stone rim
            legendText = CreateText(card.transform, "LegendText", activeFont, 18, TextAlignmentOptions.Center,
                new Color(0.75f, 0.80f, 0.90f), new Vector2(0f, -122f), new Vector2(560f, 26f));
            legendText.text = "Mặt xúc xắc chuẩn:  0 ×2  |  1 ×3  |  2 ×1";

            // Totals (Left = Player/Single, Right = Monster/Boss)
            leftTotalText = CreateText(card.transform, "LeftTotalText", activeFont, 26, TextAlignmentOptions.Center,
                new Color(0.45f, 0.96f, 0.55f), new Vector2(-175f, 124f), new Vector2(300f, 36f));
            rightTotalText = CreateText(card.transform, "RightTotalText", activeFont, 26, TextAlignmentOptions.Center,
                new Color(0.98f, 0.36f, 0.38f), new Vector2(175f, 124f), new Vector2(300f, 36f));

            // Outcome summary box
            GameObject outBg = new GameObject("OutcomeBox");
            outBg.transform.SetParent(card.transform, false);
            RectTransform outRt = outBg.AddComponent<RectTransform>();
            outRt.anchorMin = new Vector2(0.5f, 0.5f);
            outRt.anchorMax = new Vector2(0.5f, 0.5f);
            outRt.sizeDelta = new Vector2(680f, 58f);
            outRt.anchoredPosition = new Vector2(0f, -168f);
            Image outImg = outBg.AddComponent<Image>();
            outImg.color = new Color(0.08f, 0.07f, 0.13f, 0.92f);
            outImg.raycastTarget = false;

            outcomeText = CreateText(outBg.transform, "OutcomeText", activeFont, 22, TextAlignmentOptions.Center,
                new Color(0.98f, 0.94f, 0.82f), Vector2.zero, new Vector2(656f, 52f));
            outcomeText.textWrappingMode = TextWrappingModes.Normal;
            outcomeText.enableAutoSizing = true;
            outcomeText.fontSizeMin = 15;
            outcomeText.fontSizeMax = 22;

            hintText = CreateText(card.transform, "HintText", activeFont, 18, TextAlignmentOptions.Center,
                new Color(0.72f, 0.76f, 0.86f, 0.85f), new Vector2(0f, -214f), new Vector2(560f, 26f));
            hintText.text = "[Space / Click] Tua nhanh hoặc Tiếp tục";

            // Build 2.5D dice slots on the flat stone tray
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
            rootRt.sizeDelta = new Vector2(64f, 64f);

            // Ground shadow
            GameObject shObj = new GameObject("Shadow");
            shObj.transform.SetParent(root.transform, false);
            RectTransform shRt = shObj.AddComponent<RectTransform>();
            shRt.anchorMin = new Vector2(0.5f, 0.5f);
            shRt.anchorMax = new Vector2(0.5f, 0.5f);
            shRt.sizeDelta = new Vector2(46f, 18f);
            shRt.anchoredPosition = new Vector2(0f, -22f);
            Image shImg = shObj.AddComponent<Image>();
            shImg.sprite = PixelArtUIGenerator.GetDieShadowSprite();
            shImg.raycastTarget = false;

            // Die face sprite
            GameObject dieObj = new GameObject("DieFace");
            dieObj.transform.SetParent(root.transform, false);
            RectTransform dieRt = dieObj.AddComponent<RectTransform>();
            dieRt.anchorMin = new Vector2(0.5f, 0.5f);
            dieRt.anchorMax = new Vector2(0.5f, 0.5f);
            dieRt.sizeDelta = new Vector2(52f, 52f);
            dieRt.anchoredPosition = Vector2.zero;
            Image dieImg = dieObj.AddComponent<Image>();
            dieImg.sprite = diceFace0 != null ? diceFace0 : PixelArtUIGenerator.GetWhitePixelSprite();
            dieImg.preserveAspect = true;
            dieImg.raycastTarget = false;

            // Floating +0/+1/+2 tally pop label
            TMP_Text pop = CreateText(root.transform, "PopValue", font, 22, TextAlignmentOptions.Center,
                popColor, new Vector2(0f, 38f), new Vector2(54f, 26f));
            pop.text = "";

            root.SetActive(false);

            return new DieVisualSlot
            {
                root = root,
                dieRect = dieRt,
                dieImage = dieImg,
                shadowRect = shRt,
                shadowImage = shImg,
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

            if (Keyboard.current != null &&
                (Keyboard.current.spaceKey.wasPressedThisFrame ||
                 Keyboard.current.enterKey.wasPressedThisFrame ||
                 Keyboard.current.escapeKey.wasPressedThisFrame))
            {
                HandleSkipOrDismissClick();
            }
        }

        public void ShowSingleRoll(
            string title,
            string subtitle,
            int[] rolls,
            int total,
            string outcomeSummary,
            float autoDismissSeconds = 0f,
            Action onFinished = null)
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
            animationSettled = false;
            fastSkipRequested = false;

            titleText.text = title ?? "TUNG XÚC XẮC";
            subtitleText.text = subtitle ?? "";
            legendText.text = "Mặt xúc xắc chuẩn:  0 ×2  |  1 ×3  |  2 ×1";
            leftTotalText.rectTransform.anchoredPosition = new Vector2(0f, 124f);
            leftTotalText.text = "TỔNG: ...";
            rightTotalText.gameObject.SetActive(false);
            outcomeText.text = "Đang tung xúc xắc...";

            PositionSlotsSingle(activePlayerRolls.Length);
            HideSlots(monsterSlots);

            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
            isShowing = true;
            openedFrame = Time.frameCount;

            if (!Application.isPlaying || !gameObject.activeInHierarchy)
            {
                // Synchronous deterministic resolution for EditMode unit tests
                ResolveVisualsImmediately();
                Action cb = pendingOnFinished;
                pendingOnFinished = null;
                cb?.Invoke();
                return;
            }

            ModalInputLock.Acquire(ModalInputLock.DiceTray);
            animCoroutine = StartCoroutine(PlayDiceRollRoutine(autoDismissSeconds));
        }

        public void ShowDuelRoll(DuelResult result, float autoDismissSeconds = 0f, Action onFinished = null)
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
            animationSettled = false;
            fastSkipRequested = false;

            string monsterVn = VietnameseLocalization.GetMonsterDisplayName(result.monsterType).ToUpperInvariant();
            activeMonsterLabel = monsterVn;
            string modeLabel = result.isAmbush
                ? $"BỊ TẬP KÍCH — {monsterVn}"
                : (result.isRanged ? $"BẮN TẦM XA — {monsterVn}" : $"GIAO TRANH — {monsterVn}");

            titleText.text = modeLabel;
            subtitleText.text = result.monsterType == Enemy.MonsterType.Ghost
                ? "Đấu Xúc Xắc Tinh Thần"
                : "Đấu Xúc Xắc Sức Mạnh";
            legendText.text = "Mặt xúc xắc chuẩn:  0 ×2  |  1 ×3  |  2 ×1";

            leftTotalText.rectTransform.anchoredPosition = new Vector2(-175f, 124f);
            leftTotalText.text = "BẠN: ...";
            rightTotalText.gameObject.SetActive(true);
            rightTotalText.text = $"{monsterVn}: ...";
            outcomeText.text = "Đang tung xúc xắc hai phe...";

            PositionSlotsDuel(activePlayerRolls.Length, activeMonsterRolls.Length);

            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
            isShowing = true;
            openedFrame = Time.frameCount;

            if (!Application.isPlaying || !gameObject.activeInHierarchy)
            {
                ResolveVisualsImmediately();
                Action cb = pendingOnFinished;
                pendingOnFinished = null;
                cb?.Invoke();
                return;
            }

            ModalInputLock.Acquire(ModalInputLock.DiceTray);
            animCoroutine = StartCoroutine(PlayDiceRollRoutine(autoDismissSeconds));
        }

        public void Hide(bool invokePendingCallback = false)
        {
            StopCurrentAnimation(invokePendingCallback);
            isShowing = false;
            animationSettled = false;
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

        private void HandleSkipOrDismissClick()
        {
            if (!isShowing)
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

        private IEnumerator PlayDiceRollRoutine(float autoDismissSeconds)
        {
            const float tossDuration = 0.85f;
            float elapsed = 0f;

            // Phase 1: Simultaneous 2.5D parabolic toss + shadow scaling + face cycling
            while (elapsed < tossDuration && !fastSkipRequested)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / tossDuration);

                // Two-bounce parabolic height curve
                float bounceH;
                if (t < 0.65f)
                {
                    float u = t / 0.65f;
                    bounceH = Mathf.Sin(u * Mathf.PI) * 95f;
                }
                else
                {
                    float u = (t - 0.65f) / 0.35f;
                    bounceH = Mathf.Sin(u * Mathf.PI) * 28f;
                }

                AnimateSideToss(playerSlots, activePlayerRolls, t, bounceH, -1f);
                if (isDuelMode)
                {
                    AnimateSideToss(monsterSlots, activeMonsterRolls, t, bounceH, 1f);
                }

                yield return null;
            }

            // Snap all dice onto stone surface with final faces
            SnapSideFinal(playerSlots, activePlayerRolls);
            if (isDuelMode)
                SnapSideFinal(monsterSlots, activeMonsterRolls);

            // Phase 2: Fast staggered tally pop-up (~0.12s per die)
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

        private void ResolveVisualsImmediately()
        {
            SnapSideFinal(playerSlots, activePlayerRolls);
            for (int i = 0; i < activePlayerRolls.Length && i < playerSlots.Count; i++)
                playerSlots[i].popLabel.text = $"+{activePlayerRolls[i]}";

            if (isDuelMode)
            {
                SnapSideFinal(monsterSlots, activeMonsterRolls);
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

        private void AnimateSideToss(List<DieVisualSlot> slots, int[] rolls, float t, float bounceH, float throwSign)
        {
            int count = Mathf.Min(rolls.Length, slots.Count);
            float easeX = 1f - Mathf.Pow(1f - t, 3f);
            for (int i = 0; i < count; i++)
            {
                DieVisualSlot slot = slots[i];
                Vector2 startPos = slot.landingPos + new Vector2(throwSign * 130f, 45f);
                Vector2 curGround = Vector2.Lerp(startPos, slot.landingPos, easeX);

                RectTransform rootRt = slot.root.GetComponent<RectTransform>();
                rootRt.anchoredPosition = curGround;

                slot.dieRect.anchoredPosition = new Vector2(0f, bounceH);
                float spinAngle = (1f - t) * (320f + i * 95f) * -throwSign;
                slot.dieRect.localRotation = Quaternion.Euler(0f, 0f, spinAngle);

                // Cycle face sprites while airborne
                int cycleFace = (int)((t * 16f + i * 2) % 3);
                slot.dieImage.sprite = GetFaceSprite(cycleFace);

                // Ground shadow shrinks when die is higher
                float shadowScale = Mathf.Lerp(1.0f, 0.52f, Mathf.Clamp01(bounceH / 95f));
                slot.shadowRect.localScale = new Vector3(shadowScale, shadowScale, 1f);
                slot.popLabel.text = "";
            }
        }

        private void SnapSideFinal(List<DieVisualSlot> slots, int[] rolls)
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
                    slot.dieRect.localScale = Vector3.one;
                    slot.dieImage.sprite = GetFaceSprite(rolls[i]);
                    slot.shadowRect.localScale = Vector3.one;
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
            float spacing = 72f;
            float startX = -((count - 1) * spacing) * 0.5f;
            for (int i = 0; i < playerSlots.Count; i++)
            {
                DieVisualSlot slot = playerSlots[i];
                if (i < count)
                {
                    float yWave = (i % 2 == 0) ? 14f : -14f;
                    slot.landingPos = new Vector2(startX + i * spacing, yWave + 10f);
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
            LayoutSideCluster(playerSlots, playerCount, centerX: -145f);
            LayoutSideCluster(monsterSlots, monsterCount, centerX: 145f);
        }

        private void LayoutSideCluster(List<DieVisualSlot> slots, int count, float centerX)
        {
            count = Mathf.Min(count, slots.Count);
            int cols = Mathf.Min(3, Mathf.Max(1, count));
            int rows = Mathf.CeilToInt(count / (float)cols);
            float dx = 66f;
            float dy = 66f;

            for (int i = 0; i < slots.Count; i++)
            {
                DieVisualSlot slot = slots[i];
                if (i < count)
                {
                    int r = i / cols;
                    int c = i % cols;
                    int colsInRow = (r == rows - 1) ? (count - r * cols) : cols;
                    float x = centerX + (c - (colsInRow - 1) * 0.5f) * dx;
                    float y = 16f + ((rows - 1) * 0.5f - r) * dy;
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
                case 0: return diceFace0 != null ? diceFace0 : PixelArtUIGenerator.GetWhitePixelSprite();
                case 1: return diceFace1 != null ? diceFace1 : PixelArtUIGenerator.GetWhitePixelSprite();
                case 2: return diceFace2 != null ? diceFace2 : PixelArtUIGenerator.GetWhitePixelSprite();
                default: return diceFace0 != null ? diceFace0 : PixelArtUIGenerator.GetWhitePixelSprite();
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
