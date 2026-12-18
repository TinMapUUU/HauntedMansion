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
    /// <summary>
    /// Unified 0-dice Micro-Challenge modal view for:
    /// - Attic Armor Chest: 4-Node Lights-Out Rune Lock
    /// - Lab Shoes Chest: 4-Vial Potion Sequence Memory Puzzle
    /// - All 4 Random Mansion Ambush Cards:
    ///   * ShadowHand: Mash [Space]/[E] struggle bar
    ///   * SwallowingDarkness: Sweet-spot timing bar (2 hits)
    ///   * CryptScream: 3-key W/A/S/D reflex sequence
    ///   * RottenFloorboards: Pick the safe solid plank [1/2/3] under timer
    /// </summary>
    public class MicroChallengeModalView : MonoBehaviour
    {
        private enum ChallengeMode
        {
            None,
            AtticLightsOut,
            LabPotionSequence,
            AmbushShadowHand,
            AmbushSwallowingDarkness,
            AmbushCryptScream,
            AmbushRottenFloorboards
        }

        private static readonly string[] VialNames = { "1. LAM", "2. LỤC", "3. VÀNG", "4. ĐỎ" };
        private static readonly Color[] VialColorsDim =
        {
            new Color(0.14f, 0.28f, 0.48f, 1f),
            new Color(0.14f, 0.42f, 0.22f, 1f),
            new Color(0.46f, 0.36f, 0.12f, 1f),
            new Color(0.48f, 0.14f, 0.18f, 1f)
        };
        private static readonly Color[] VialColorsBright =
        {
            new Color(0.35f, 0.72f, 1.00f, 1f),
            new Color(0.50f, 1.00f, 0.36f, 1f),
            new Color(1.00f, 0.86f, 0.32f, 1f),
            new Color(1.00f, 0.36f, 0.40f, 1f)
        };

        private static readonly char[] DirectionKeys = { 'W', 'A', 'S', 'D' };

        private GameObject overlayRoot;
        private TMP_Text titleText;
        private TMP_Text subtitleText;
        private TMP_Text statusText;
        private TMP_Text counterText;

        // Shared 4-slot grid (LightsOut / PotionVials / KeySequence)
        private GameObject slotsContainer;
        private readonly Button[] slotButtons = new Button[4];
        private readonly Image[] slotImages = new Image[4];
        private readonly TMP_Text[] slotLabels = new TMP_Text[4];

        // 3-slot grid (RottenFloorboards)
        private GameObject plankContainer;
        private readonly Button[] plankButtons = new Button[3];
        private readonly Image[] plankImages = new Image[3];
        private readonly TMP_Text[] plankLabels = new TMP_Text[3];

        // Progress / Timing Bar container (ShadowHand / SwallowingDarkness / Timers)
        private GameObject barContainer;
        private RectTransform barTrackRect;
        private RectTransform barFillRect;
        private Image barFillImage;
        private RectTransform barZoneRect;
        private RectTransform barMarkerRect;
        private Button barActionButton;
        private TMP_Text barActionLabel;

        private Button retryButton;
        private Button cancelButton;

        private ChallengeMode currentMode = ChallengeMode.None;
        private PlayerStats activeStats;
        private InventoryManager activeInv;
        private Action<bool> onCompleted;
        private bool isShowing = false;
        private bool isMandatory = false;
        private bool isResolvingEnd = false;
        private bool isFailedWaitRetry = false;
        private int openedFrame = -1;
        private Coroutine activeCoroutine;

        // Lights-out state
        private readonly bool[] runeLit = new bool[4];
        private int movesLeft = 6;
        private int maxMoves = 6;

        // Potion sequence state
        private readonly int[] potionSequence = new int[4];
        private int potionInputIndex = 0;
        private bool isPlayingSequence = false;
        private float stepDuration = 0.46f;
        private bool labPenalizedThisAttempt = false;

        // Ambush states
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

        private readonly int[] keySeqTargets = new int[3];
        private int keySeqIdx = 0;
        private int safePlankIdx = 0;

        public bool IsShowing => isShowing && overlayRoot != null && overlayRoot.activeSelf;

        public static void ToggleLightsOut(bool[] state, int index)
        {
            if (state == null || index < 0 || index >= state.Length)
                return;

            state[index] = !state[index];
            if (index - 1 >= 0) state[index - 1] = !state[index - 1];
            if (index + 1 < state.Length) state[index + 1] = !state[index + 1];
        }

        public static bool AreAllLit(bool[] state)
        {
            if (state == null || state.Length == 0)
                return false;

            for (int i = 0; i < state.Length; i++)
            {
                if (!state[i]) return false;
            }
            return true;
        }

        public void Initialize(Transform canvasParent, TMP_FontAsset font)
        {
            if (overlayRoot != null)
                return;

            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            overlayRoot = new GameObject("MicroChallenge_Overlay");
            overlayRoot.transform.SetParent(canvasParent, false);
            RectTransform rootRt = overlayRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            Image dim = overlayRoot.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.05f, 0.85f);

            GameObject card = CreatePanel(overlayRoot.transform, "Card", Vector2.zero, new Vector2(780f, 470f), new Color(0.11f, 0.12f, 0.16f, 0.98f));
            AddOutline(card, new Color(0.58f, 0.44f, 0.24f, 1f), 3f);

            titleText = CreateText(card.transform, "Title", activeFont, 31, TextAlignmentOptions.Center,
                new Color(0.96f, 0.84f, 0.48f, 1f), new Vector2(0f, 194f), new Vector2(720f, 40f));

            subtitleText = CreateText(card.transform, "Subtitle", activeFont, 21, TextAlignmentOptions.Center,
                new Color(0.86f, 0.88f, 0.92f, 1f), new Vector2(0f, 146f), new Vector2(720f, 48f));

            counterText = CreateText(card.transform, "Counter", activeFont, 22, TextAlignmentOptions.Center,
                new Color(0.65f, 0.95f, 0.55f, 1f), new Vector2(0f, 102f), new Vector2(680f, 30f));

            // 4-Slot Row (used by LightsOut, LabPotions, CryptScream keys)
            slotsContainer = new GameObject("Slots4Container");
            slotsContainer.transform.SetParent(card.transform, false);
            RectTransform scRt = slotsContainer.AddComponent<RectTransform>();
            scRt.anchoredPosition = new Vector2(0f, 10f);
            scRt.sizeDelta = new Vector2(680f, 140f);

            for (int i = 0; i < 4; i++)
            {
                int idx = i;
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

            // 3-Plank Row (RottenFloorboards)
            plankContainer = new GameObject("Planks3Container");
            plankContainer.transform.SetParent(card.transform, false);
            RectTransform pcRt = plankContainer.AddComponent<RectTransform>();
            pcRt.anchoredPosition = new Vector2(0f, 10f);
            pcRt.sizeDelta = new Vector2(680f, 140f);

            for (int i = 0; i < 3; i++)
            {
                int idx = i;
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

            // Progress / Timing Bar Container
            barContainer = new GameObject("BarContainer");
            barContainer.transform.SetParent(card.transform, false);
            RectTransform bcRt = barContainer.AddComponent<RectTransform>();
            bcRt.anchoredPosition = new Vector2(0f, -6f);
            bcRt.sizeDelta = new Vector2(660f, 170f);

            GameObject trackGo = CreatePanel(barContainer.transform, "Track", new Vector2(0f, 24f), new Vector2(580f, 40f), new Color(0.05f, 0.05f, 0.08f, 1f));
            AddOutline(trackGo, new Color(0.45f, 0.48f, 0.58f, 1f), 2f);
            barTrackRect = trackGo.GetComponent<RectTransform>();

            GameObject fillGo = CreatePanel(trackGo.transform, "Fill", new Vector2(-286f, 0f), new Vector2(0f, 32f), new Color(0.55f, 1f, 0.25f, 0.9f));
            barFillRect = fillGo.GetComponent<RectTransform>();
            barFillRect.pivot = new Vector2(0f, 0.5f);
            barFillRect.anchoredPosition = new Vector2(-286f, 0f);
            barFillImage = fillGo.GetComponent<Image>();

            GameObject zoneGo = CreatePanel(trackGo.transform, "SweetZone", Vector2.zero, new Vector2(140f, 36f), new Color(0.98f, 0.80f, 0.22f, 0.55f));
            AddOutline(zoneGo, new Color(1f, 0.92f, 0.45f, 1f), 1.5f);
            barZoneRect = zoneGo.GetComponent<RectTransform>();

            GameObject markerGo = CreatePanel(trackGo.transform, "Marker", Vector2.zero, new Vector2(12f, 48f), new Color(0.55f, 1f, 0.25f, 1f));
            AddOutline(markerGo, Color.black, 1.5f);
            barMarkerRect = markerGo.GetComponent<RectTransform>();

            barActionButton = CreateButton(barContainer.transform, "ActionBtn", activeFont,
                "[Space / CHUỘT]", new Color(0.68f, 0.16f, 0.20f, 1f), Color.white,
                new Vector2(0f, -46f), new Vector2(320f, 52f));
            barActionButton.onClick.AddListener(HandleBarActionTrigger);
            barActionLabel = barActionButton.GetComponentInChildren<TMP_Text>();

            statusText = CreateText(card.transform, "Status", activeFont, 22, TextAlignmentOptions.Center,
                new Color(0.94f, 0.90f, 0.82f, 1f), new Vector2(0f, -138f), new Vector2(720f, 44f));

            retryButton = CreateButton(card.transform, "RetryBtn", activeFont,
                "[R] THỬ LẠI", new Color(0.18f, 0.42f, 0.22f, 1f), Color.white,
                new Vector2(-120f, -194f), new Vector2(210f, 44f));
            retryButton.onClick.AddListener(HandleRetryClicked);

            cancelButton = CreateButton(card.transform, "CancelBtn", activeFont,
                "[Esc] ĐỂ SAU", new Color(0.32f, 0.24f, 0.20f, 1f), new Color(0.95f, 0.90f, 0.80f, 1f),
                new Vector2(120f, -194f), new Vector2(210f, 44f));
            cancelButton.onClick.AddListener(() => CancelAndClose());

            overlayRoot.SetActive(false);
        }

        public void ShowAtticLightsOut(PlayerStats stats, Action<bool> completedCallback)
        {
            if (overlayRoot == null)
            {
                completedCallback?.Invoke(true);
                return;
            }

            PrepareShow(ChallengeMode.AtticLightsOut, stats, null, mandatory: false, completedCallback);
            maxMoves = (stats != null && stats.Sanity >= 4) ? 8 : 6;
            SetupAtticAttempt();
        }

        public void ShowLabPotionSequence(PlayerStats stats, Action<bool> completedCallback)
        {
            if (overlayRoot == null)
            {
                completedCallback?.Invoke(true);
                return;
            }

            PrepareShow(ChallengeMode.LabPotionSequence, stats, null, mandatory: false, completedCallback);
            stepDuration = (stats != null && stats.Sanity >= 4) ? 0.62f : 0.46f;
            labPenalizedThisAttempt = false;
            SetupLabAttempt();
        }

        public void ShowAmbushChallenge(
            RandomMansionCardDefinition def,
            PlayerStats stats,
            InventoryManager inv,
            Action<bool> completedCallback)
        {
            if (overlayRoot == null)
            {
                completedCallback?.Invoke(false);
                return;
            }

            ChallengeMode mode = def.cardId switch
            {
                RandomMansionCardId.ShadowHand => ChallengeMode.AmbushShadowHand,
                RandomMansionCardId.SwallowingDarkness => ChallengeMode.AmbushSwallowingDarkness,
                RandomMansionCardId.CryptScream => ChallengeMode.AmbushCryptScream,
                _ => ChallengeMode.AmbushRottenFloorboards
            };

            PrepareShow(mode, stats, inv, mandatory: true, completedCallback);
            SetupAmbushAttempt(def);
        }

        public void Hide(bool invokeCancel = false)
        {
            if (activeCoroutine != null)
            {
                StopCoroutine(activeCoroutine);
                activeCoroutine = null;
            }

            bool wasShowing = isShowing;
            isShowing = false;
            isResolvingEnd = false;
            isPlayingSequence = false;
            currentMode = ChallengeMode.None;

            Action<bool> cb = invokeCancel ? onCompleted : null;
            onCompleted = null;

            if (overlayRoot != null)
                overlayRoot.SetActive(false);

            ModalInputLock.Release(ModalInputLock.MicroChallenge);
            if (wasShowing && cb != null)
                cb.Invoke(false);
        }

        private void OnDisable()
        {
            if (isShowing)
                Hide(invokeCancel: false);
        }

        private void OnDestroy()
        {
            if (isShowing)
                ModalInputLock.Release(ModalInputLock.MicroChallenge);
        }

        private void PrepareShow(
            ChallengeMode mode,
            PlayerStats stats,
            InventoryManager inv,
            bool mandatory,
            Action<bool> callback)
        {
            if (activeCoroutine != null)
            {
                StopCoroutine(activeCoroutine);
                activeCoroutine = null;
            }

            currentMode = mode;
            activeStats = stats;
            activeInv = inv;
            isMandatory = mandatory;
            onCompleted = callback;
            isShowing = true;
            isResolvingEnd = false;
            isFailedWaitRetry = false;
            openedFrame = Time.frameCount;

            slotsContainer.SetActive(false);
            for (int i = 0; i < 4; i++)
            {
                if (slotButtons[i] != null)
                    slotButtons[i].gameObject.SetActive(true);
            }
            plankContainer.SetActive(false);
            barContainer.SetActive(false);
            retryButton.gameObject.SetActive(false);
            cancelButton.gameObject.SetActive(!mandatory);

            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
            ModalInputLock.Acquire(ModalInputLock.MicroChallenge);
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Book_Open);
        }

        private void CancelAndClose()
        {
            if (isMandatory)
                return;
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
            Hide(invokeCancel: true);
        }

        private void HandleRetryClicked()
        {
            if (!isFailedWaitRetry || isResolvingEnd)
                return;

            isFailedWaitRetry = false;
            retryButton.gameObject.SetActive(false);
            if (currentMode == ChallengeMode.AtticLightsOut)
                SetupAtticAttempt();
            else if (currentMode == ChallengeMode.LabPotionSequence)
                SetupLabAttempt();
        }

        private void SetupAtticAttempt()
        {
            titleText.text = "KHÓA CỔ TỰ GÁC MÁI — ÁO GIÁP GIA CỐ";
            subtitleText.text = "Thắp sáng cả 4 ấn ký cổ tự! Bấm ô [1–4] sẽ đảo trạng thái chính nó và các ô kề bên.";
            movesLeft = maxMoves;
            isFailedWaitRetry = false;
            retryButton.gameObject.SetActive(false);

            for (int i = 0; i < 4; i++) runeLit[i] = true;
            int first = UnityEngine.Random.Range(0, 4);
            int second = (first + UnityEngine.Random.Range(1, 4)) % 4;
            ToggleLightsOut(runeLit, first);
            ToggleLightsOut(runeLit, second);
            if (UnityEngine.Random.value < 0.5f)
            {
                int third = (second + UnityEngine.Random.Range(1, 3)) % 4;
                ToggleLightsOut(runeLit, third);
            }
            if (AreAllLit(runeLit)) ToggleLightsOut(runeLit, 0);

            slotsContainer.SetActive(true);
            statusText.text = "Nhấn phím [1–4] hoặc nhấp chuột vào các ấn ký để thắp sáng đủ 4 ô!";
            statusText.color = new Color(0.94f, 0.90f, 0.82f, 1f);
            RefreshAtticVisuals();
        }

        private void RefreshAtticVisuals()
        {
            counterText.text = $"Lượt còn lại: {movesLeft}/{maxMoves}";
            counterText.color = movesLeft <= 2 ? new Color(1f, 0.45f, 0.42f, 1f) : new Color(0.65f, 0.95f, 0.55f, 1f);

            for (int i = 0; i < 4; i++)
            {
                bool on = runeLit[i];
                slotButtons[i].interactable = !isFailedWaitRetry && !isResolvingEnd;
                slotImages[i].color = on
                    ? new Color(0.84f, 0.64f, 0.22f, 1f)
                    : new Color(0.16f, 0.17f, 0.22f, 1f);
                slotLabels[i].text = on ? $"[{i + 1}]\nSÁNG" : $"[{i + 1}]\nTẮT";
                slotLabels[i].color = on ? new Color(0.10f, 0.08f, 0.04f, 1f) : new Color(0.75f, 0.78f, 0.84f, 1f);
            }
        }

        private void SetupLabAttempt()
        {
            titleText.text = "BÀN BÌNH ĐỘC PHÒNG THÍ NGHIỆM — GIÀY DA";
            subtitleText.text = "Ghi nhớ chuỗi 4 bình thuốc phát sáng rồi lặp lại đúng thứ tự bằng chuột hoặc phím [1–4]!";
            isFailedWaitRetry = false;
            retryButton.gameObject.SetActive(false);

            for (int i = 0; i < 4; i++)
                potionSequence[i] = UnityEngine.Random.Range(0, 4);

            potionInputIndex = 0;
            slotsContainer.SetActive(true);
            activeCoroutine = StartCoroutine(PlayPotionSequenceRoutine());
        }

        private IEnumerator PlayPotionSequenceRoutine()
        {
            isPlayingSequence = true;
            counterText.text = "Hãy quan sát thứ tự bình phát sáng...";
            counterText.color = new Color(0.95f, 0.84f, 0.45f, 1f);
            statusText.text = "Đang trình chiếu chuỗi giả kim...";
            statusText.color = new Color(0.86f, 0.88f, 0.92f, 1f);
            SetLabButtonsDim(interactable: false);

            yield return new WaitForSecondsRealtime(0.45f);

            for (int step = 0; step < 4; step++)
            {
                int vialIdx = potionSequence[step];
                slotImages[vialIdx].color = VialColorsBright[vialIdx];
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Hover);
                yield return new WaitForSecondsRealtime(stepDuration);
                slotImages[vialIdx].color = VialColorsDim[vialIdx];
                yield return new WaitForSecondsRealtime(0.18f);
            }

            isPlayingSequence = false;
            SetLabButtonsDim(interactable: true);
            counterText.text = $"Bước nhập: 0/4";
            counterText.color = new Color(0.65f, 0.95f, 0.55f, 1f);
            statusText.text = "Đến lượt bạn! Nhấn đúng chuỗi 4 bình thuốc theo thứ tự vừa thấy.";
            statusText.color = new Color(0.94f, 0.90f, 0.82f, 1f);
        }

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

        private void SetupAmbushAttempt(RandomMansionCardDefinition def)
        {
            titleText.text = $"ĐỐI PHÓ: {def.titleVn}";
            int might = activeStats != null ? activeStats.Might : 3;
            int sanity = activeStats != null ? activeStats.Sanity : 3;
            int speed = activeStats != null ? activeStats.GetEffectiveSpeed(activeInv) : 3;

            switch (currentMode)
            {
                case ChallengeMode.AmbushShadowHand:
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
                    subtitleText.text = "Nhấn đúng chuỗi 3 phím định tâm [W / A / S / D] trước khi hết giờ!";
                    maxTimer = 3.6f + 0.35f * Mathf.Clamp(sanity - 2, 0, 4);
                    timerRemaining = maxTimer;
                    keySeqIdx = 0;
                    for (int i = 0; i < 3; i++)
                        keySeqTargets[i] = UnityEngine.Random.Range(0, 4);

                    slotsContainer.SetActive(true);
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
                    subtitleText.text = "Sàn đang sập! Bấm phím [1 / 2 / 3] hoặc nhấp chọn đúng tấm VÁN CHẮC màu xanh!";
                    maxTimer = 2.6f + 0.30f * Mathf.Clamp(speed - 2, 0, 4);
                    timerRemaining = maxTimer;
                    safePlankIdx = UnityEngine.Random.Range(0, 3);
                    plankContainer.SetActive(true);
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

            statusText.color = new Color(0.94f, 0.90f, 0.82f, 1f);
        }

        private void Update()
        {
            if (!isShowing)
                return;

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !isMandatory && !isResolvingEnd)
            {
                ModalInputLock.MarkEscapeConsumedThisFrame();
                CancelAndClose();
                return;
            }

            if (Application.isPlaying && openedFrame == Time.frameCount)
                return;

            if (isResolvingEnd)
                return;

            if (isFailedWaitRetry)
            {
                if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                    HandleRetryClicked();
                return;
            }

            switch (currentMode)
            {
                case ChallengeMode.AtticLightsOut:
                    HandleDigitHotkeys(OnSlotClicked);
                    break;

                case ChallengeMode.LabPotionSequence:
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

        private void HandleDigitHotkeys(Action<int> onDigitIdx)
        {
            if (Keyboard.current == null) return;
            if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame) onDigitIdx(0);
            else if (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame) onDigitIdx(1);
            else if (Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame) onDigitIdx(2);
            else if (Keyboard.current.digit4Key.wasPressedThisFrame || Keyboard.current.numpad4Key.wasPressedThisFrame) onDigitIdx(3);
        }

        private void OnSlotClicked(int idx)
        {
            if (isResolvingEnd || isFailedWaitRetry)
                return;

            if (currentMode == ChallengeMode.AtticLightsOut)
            {
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
                ToggleLightsOut(runeLit, idx);
                movesLeft = Mathf.Max(0, movesLeft - 1);
                RefreshAtticVisuals();

                if (AreAllLit(runeLit))
                {
                    StartCoroutine(ResolveChallengeWinRoutine("TOÀN BỘ 4 ẤN KÝ ĐÃ SÁNG! Khóa rương Gác Mái bật mở — Nhận Áo Giáp Gia Cố!"));
                }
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
                StartCoroutine(HandleLabPotionClickRoutine(idx));
            }
            else if (currentMode == ChallengeMode.AmbushCryptScream && idx < 3)
            {
                if (idx == keySeqIdx)
                    AdvanceCryptKeyStep();
            }
        }

        private IEnumerator HandleLabPotionClickRoutine(int idx)
        {
            slotImages[idx].color = VialColorsBright[idx];
            bool expectedMatch = (idx == potionSequence[potionInputIndex]);
            if (expectedMatch)
            {
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
                potionInputIndex++;
                counterText.text = $"Bước nhập: {potionInputIndex}/4";
                yield return new WaitForSecondsRealtime(0.16f);
                slotImages[idx].color = VialColorsDim[idx];

                if (potionInputIndex >= 4)
                {
                    StartCoroutine(ResolveChallengeWinRoutine("CHUỖI GIẢ KIM CHÍNH XÁC! Nhận ngay Giày Da tăng Tốc Độ!"));
                }
            }
            else
            {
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

        private void UpdateShadowHand()
        {
            timerRemaining -= Time.unscaledDeltaTime;
            struggle01 = Mathf.Clamp01(struggle01 - 0.24f * Time.unscaledDeltaTime);

            if (Keyboard.current != null &&
                (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame))
            {
                HandleBarActionTrigger();
            }

            barFillRect.sizeDelta = new Vector2(572f * struggle01, 32f);
            counterText.text = $"Thời gian: {Mathf.Max(0f, timerRemaining):0.0}s   |   Lực kéo: {Mathf.RoundToInt(struggle01 * 100f)}%";

            if (struggle01 >= 0.99f)
            {
                StartCoroutine(ResolveChallengeWinRoutine("GIẬT LẠI THÀNH CÔNG! Bàn tay bóng tối rút lui!"));
            }
            else if (timerRemaining <= 0f)
            {
                StartCoroutine(ResolveChallengeFailRoutine("Hết giờ! Bàn tay bóng tối kéo giật túi đồ của bạn!"));
            }
        }

        private void UpdateSwallowingDarkness()
        {
            timerRemaining -= Time.unscaledDeltaTime;
            marker01 += markerDir * 1.38f * Time.unscaledDeltaTime;
            if (marker01 >= 1f) { marker01 = 1f; markerDir = -1f; }
            else if (marker01 <= 0f) { marker01 = 0f; markerDir = 1f; }

            barMarkerRect.anchoredPosition = new Vector2((marker01 - 0.5f) * 572f, 0f);
            counterText.text = $"Thời gian: {Mathf.Max(0f, timerRemaining):0.0}s   |   Đạt chuẩn: {timingHitsGot}/{timingHitsNeeded}   |   Trượt còn: {timingMissesLeft}";

            if (Keyboard.current != null &&
                (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.eKey.wasPressedThisFrame))
            {
                HandleBarActionTrigger();
            }

            if (timerRemaining <= 0f)
            {
                StartCoroutine(ResolveChallengeFailRoutine("Hết giờ! Màn sương đen nuốt chửng ánh đèn!"));
            }
        }

        private void HandleBarActionTrigger()
        {
            if (isResolvingEnd) return;

            if (currentMode == ChallengeMode.AmbushShadowHand)
            {
                int might = activeStats != null ? activeStats.Might : 3;
                float boost = 0.115f + 0.015f * Mathf.Clamp(might - 2, 0, 5);
                struggle01 = Mathf.Clamp01(struggle01 + boost);
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
            }
            else if (currentMode == ChallengeMode.AmbushSwallowingDarkness)
            {
                if (marker01 >= zoneMin01 && marker01 <= zoneMax01)
                {
                    timingHitsGot++;
                    AudioManager.Instance?.PlaySfx(SoundId.Sfx_Event_BuffGood);
                    statusText.text = timingHitsGot >= timingHitsNeeded
                        ? "CHUẨN XÁC! Ánh đèn bùng sáng đẩy lùi sương đen!"
                        : "Tốt! Canh thêm 1 nhịp nữa!";
                    if (timingHitsGot >= timingHitsNeeded)
                        StartCoroutine(ResolveChallengeWinRoutine("GIỮ VỮNG NGỌN ĐÈN! Làn sương đen tan biến!"));
                }
                else
                {
                    timingMissesLeft--;
                    AudioManager.Instance?.PlaySfx(SoundId.Sfx_Mirror_Fail);
                    statusText.text = "Trượt nhịp! Canh vạch xanh chuối trong vùng vàng!";
                    if (timingMissesLeft <= 0)
                        StartCoroutine(ResolveChallengeFailRoutine("Lệch nhịp liên tiếp! Bóng tối siết chặt tầm nhìn!"));
                }
            }
        }

        private void UpdateCryptScream()
        {
            timerRemaining -= Time.unscaledDeltaTime;
            counterText.text = $"Thời gian: {Mathf.Max(0f, timerRemaining):0.0}s   |   Đã định tâm: {keySeqIdx}/3";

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
                        AdvanceCryptKeyStep();
                    }
                    else
                    {
                        keySeqIdx = 0;
                        AudioManager.Instance?.PlaySfx(SoundId.Sfx_Mirror_Fail);
                        statusText.text = "Nhầm phím! Hãy bấm lại từ Bước 1 thật nhanh!";
                        statusText.color = new Color(1f, 0.55f, 0.38f, 1f);
                        RefreshCryptKeyVisuals();
                    }
                }
            }

            if (timerRemaining <= 0f && !isResolvingEnd)
            {
                StartCoroutine(ResolveChallengeFailRoutine("Hết giờ! Tiếng thét hầm mộ làm tinh thần bạn chao đảo!"));
            }
        }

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

        private void UpdateRottenFloorboards()
        {
            timerRemaining -= Time.unscaledDeltaTime;
            counterText.text = $"Nhảy ngay trong: {Mathf.Max(0f, timerRemaining):0.0}s";

            if (Keyboard.current != null)
            {
                if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame) OnPlankClicked(0);
                else if (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame) OnPlankClicked(1);
                else if (Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame) OnPlankClicked(2);
            }

            if (timerRemaining <= 0f && !isResolvingEnd)
            {
                StartCoroutine(ResolveChallengeFailRoutine("Quá chậm! Sàn gỗ mục sập ngay dưới chân bạn!"));
            }
        }

        private void OnPlankClicked(int idx)
        {
            if (currentMode != ChallengeMode.AmbushRottenFloorboards || isResolvingEnd)
                return;

            if (idx == safePlankIdx)
            {
                StartCoroutine(ResolveChallengeWinRoutine("BẬT NHẢY CHÍNH XÁC! Bạn đáp gọn sang tấm ván chắc!"));
            }
            else
            {
                StartCoroutine(ResolveChallengeFailRoutine("Giẫm nhầm tấm ván mục nát và sụt xuống hố!"));
            }
        }

        private IEnumerator ResolveChallengeWinRoutine(string message)
        {
            isResolvingEnd = true;
            slotButtons[3].gameObject.SetActive(true);
            statusText.text = message;
            statusText.color = new Color(0.58f, 1f, 0.35f, 1f);
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Dice_Win);
            yield return new WaitForSecondsRealtime(0.70f);

            Action<bool> cb = onCompleted;
            Hide(invokeCancel: false);
            cb?.Invoke(true);
        }

        private IEnumerator ResolveChallengeFailRoutine(string message)
        {
            isResolvingEnd = true;
            slotButtons[3].gameObject.SetActive(true);
            statusText.text = message;
            statusText.color = new Color(1f, 0.40f, 0.36f, 1f);
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Dice_Lose);
            yield return new WaitForSecondsRealtime(0.70f);

            Action<bool> cb = onCompleted;
            Hide(invokeCancel: false);
            cb?.Invoke(false);
        }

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

        private static void AddOutline(GameObject go, Color col, float width)
        {
            Outline ol = go.AddComponent<Outline>();
            ol.effectColor = col;
            ol.effectDistance = new Vector2(width, -width);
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
            TMP_Text txt = go.AddComponent<TextMeshProUGUI>();
            if (font != null) txt.font = font;
            txt.fontSize = size;
            txt.alignment = align;
            txt.color = color;
            txt.textWrappingMode = TextWrappingModes.Normal;
            txt.raycastTarget = false;
            return txt;
        }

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
