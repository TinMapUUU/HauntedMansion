using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using HauntedMansion.Audio;
using HauntedMansion.Core;
using HauntedMansion.Player;

namespace HauntedMansion.UI
{
    public struct PiercingShotResult
    {
        public bool hitMonster1;
        public bool hitMonster2;
        public bool reachedMonster1;
        public bool reachedMonster2;
        public float clampedLength;
        public bool HitBoth => hitMonster1 && hitMonster2;
    }

    /// <summary>
    /// Dedicated Armory ("Kho Vũ Khí") silver pistol unlock screen — 0% dice.
    /// Two haunted wardens patrol vertically in alternating parallel lanes in the left half of the room.
    /// - Move mouse vertically (or W/S / Up/Down) to aim up/down.
    /// - Hold [E] to pull the side lever and stretch the translucent lime-green aim arrow
    ///   (strictly capped at 1/2 room length).
    /// - Release [E] to fire a single piercing shot; align and hit BOTH wardens on the same line to claim Silver Pistol!
    /// </summary>
    public class ArmoryShootingModalView : MonoBehaviour
    {
        public const float ArenaWidth = 700f;
        public const float ArenaHeight = 320f;
        public const float MaxHalfRoomLength = ArenaWidth * 0.5f; // 350px = strictly 1/2 room width
        public const float ShooterX = -324f;
        public const float MuzzleX = -296f;
        public const float Lane1X = -175f;
        public const float Lane2X = -20f;
        public const float HitRadius = 28f;
        public const float TrackHalfHeight = 118f;
        public const float ChargeDurationSeconds = 1.05f;

        private GameObject overlayRoot;
        private RectTransform arenaRect;
        private Canvas rootCanvas;
        private TMP_Text titleText;
        private TMP_Text subtitleText;
        private TMP_Text statusText;
        private TMP_Text shotsLeftText;
        private TMP_Text leverPctText;

        private RectTransform shooterRect;
        private RectTransform aimArrowRect;
        private Image aimArrowImage;
        private RectTransform bulletRect;
        private Image bulletImage;

        private RectTransform leverArmRect;
        private RectTransform leverHandleRect;
        private RectTransform leverFillRect;

        private RectTransform monster1Rect;
        private Image monster1Image;
        private RectTransform monster2Rect;
        private Image monster2Image;

        private Button retryButton;
        private Button closeButton;

        private PlayerStats activeStats;
        private Action<bool> onCompleted;
        private bool isShowing = false;
        private bool isResolvingShot = false;
        private bool isAttemptEnded = false;
        private bool waitForInitialERelease = false;
        private bool isCharging = false;
        private float charge01 = 0f;
        private float shooterY = 0f;
        private float simTime = 0f;
        private float monster1Y = 60f;
        private float monster2Y = -60f;
        private int shotsLeft = 4;
        private int maxShotsPerAttempt = 4;
        private int openedFrame = -1;
        private Coroutine shotRoutine;

        private static Sprite ghostGuardSprite;

        public bool IsShowing => isShowing && overlayRoot != null && overlayRoot.activeSelf;

        public static PiercingShotResult EvaluatePiercingShot(
            float shooterYPos,
            float chargedLength,
            float maxHalfRoomLen,
            float muzzleXPos,
            float l1X,
            float m1Y,
            float l2X,
            float m2Y,
            float hitRad)
        {
            float clamped = Mathf.Clamp(chargedLength, 0f, Mathf.Max(0f, maxHalfRoomLen));
            float tipX = muzzleXPos + clamped;
            bool reach1 = tipX >= l1X - 4f;
            bool reach2 = tipX >= l2X - 4f;
            bool hit1 = reach1 && Mathf.Abs(m1Y - shooterYPos) <= hitRad;
            bool hit2 = reach2 && Mathf.Abs(m2Y - shooterYPos) <= hitRad;

            return new PiercingShotResult
            {
                hitMonster1 = hit1,
                hitMonster2 = hit2,
                reachedMonster1 = reach1,
                reachedMonster2 = reach2,
                clampedLength = clamped
            };
        }

        public void Initialize(Transform canvasParent, TMP_FontAsset font)
        {
            if (overlayRoot != null)
                return;

            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;
            rootCanvas = canvasParent != null ? canvasParent.GetComponentInParent<Canvas>() : null;

            overlayRoot = new GameObject("ArmoryShooting_Overlay");
            overlayRoot.transform.SetParent(canvasParent, false);
            RectTransform rootRt = overlayRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            Image dim = overlayRoot.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.05f, 0.86f);

            // Gothic Frame Card (880 x 560)
            GameObject card = CreatePanel(overlayRoot.transform, "Card", Vector2.zero, new Vector2(880f, 560f), new Color(0.11f, 0.12f, 0.16f, 0.98f));
            AddOutline(card, new Color(0.56f, 0.44f, 0.24f, 1f), 3f);

            titleText = CreateText(card.transform, "Title", activeFont, 32, TextAlignmentOptions.Center,
                new Color(0.96f, 0.84f, 0.48f, 1f), new Vector2(0f, 240f), new Vector2(820f, 42f));
            titleText.text = "THỬ THÁCH KHO VŨ KHÍ — BẮN XUYÊN TÂM KÉP";

            subtitleText = CreateText(card.transform, "Subtitle", activeFont, 21, TextAlignmentOptions.Center,
                new Color(0.84f, 0.86f, 0.90f, 1f), new Vector2(0f, 200f), new Vector2(830f, 40f));
            subtitleText.text = "Di chuyển CHUỘT lên/xuống để nhắm  |  Giữ [E] kéo cần gạt nạp lực (tối đa 1/2 phòng)  |  Thả [E] bắn xuyên cả 2 quái!";

            shotsLeftText = CreateText(card.transform, "ShotsLeft", activeFont, 22, TextAlignmentOptions.Right,
                new Color(0.65f, 0.95f, 0.48f, 1f), new Vector2(280f, 162f), new Vector2(260f, 30f));

            // Side Lever Panel (Left of Arena)
            GameObject leverBox = CreatePanel(card.transform, "LeverPanel", new Vector2(-372f, -6f), new Vector2(102f, 320f), new Color(0.08f, 0.09f, 0.12f, 1f));
            AddOutline(leverBox, new Color(0.36f, 0.38f, 0.46f, 1f), 2f);

            TMP_Text leverTitle = CreateText(leverBox.transform, "LeverTitle", activeFont, 19, TextAlignmentOptions.Center,
                new Color(0.95f, 0.82f, 0.45f, 1f), new Vector2(0f, 134f), new Vector2(96f, 34f));
            leverTitle.text = "CẦN GẠT [E]";

            // Lever track slot
            CreatePanel(leverBox.transform, "Slot", new Vector2(-14f, 0f), new Vector2(12f, 196f), new Color(0.03f, 0.03f, 0.05f, 1f));
            GameObject fillPanel = CreatePanel(leverBox.transform, "LeverFill", new Vector2(-14f, -96f), new Vector2(10f, 0f), new Color(0.55f, 1f, 0.22f, 0.9f));
            leverFillRect = fillPanel.GetComponent<RectTransform>();
            leverFillRect.pivot = new Vector2(0.5f, 0f);
            leverFillRect.anchoredPosition = new Vector2(-14f, -96f);

            // Lever handle arm + crimson knob
            GameObject armGo = CreatePanel(leverBox.transform, "LeverArm", new Vector2(6f, -96f), new Vector2(46f, 8f), new Color(0.62f, 0.66f, 0.74f, 1f));
            leverArmRect = armGo.GetComponent<RectTransform>();
            GameObject knobGo = CreatePanel(leverBox.transform, "LeverKnob", new Vector2(22f, -96f), new Vector2(26f, 22f), new Color(0.84f, 0.20f, 0.22f, 1f));
            AddOutline(knobGo, new Color(0.96f, 0.84f, 0.45f, 1f), 2f);
            leverHandleRect = knobGo.GetComponent<RectTransform>();

            leverPctText = CreateText(leverBox.transform, "LeverPct", activeFont, 19, TextAlignmentOptions.Center,
                new Color(0.75f, 1f, 0.45f, 1f), new Vector2(0f, -132f), new Vector2(96f, 40f));

            // Room Arena Box (700 x 320 -> MaxHalfRoomLength = 350px)
            GameObject arenaGo = CreatePanel(card.transform, "ArenaBox", new Vector2(54f, -6f), new Vector2(ArenaWidth, ArenaHeight), new Color(0.06f, 0.07f, 0.09f, 1f));
            AddOutline(arenaGo, new Color(0.42f, 0.45f, 0.56f, 1f), 2f);
            arenaRect = arenaGo.GetComponent<RectTransform>();

            // Subtle floor tile grid + Left-half highlight zone
            CreatePanel(arenaGo.transform, "LeftHalfZone", new Vector2(-ArenaWidth * 0.25f, 0f), new Vector2(ArenaWidth * 0.5f, ArenaHeight - 4f), new Color(0.10f, 0.14f, 0.12f, 0.45f));

            // Dashed vertical midpoint line at x = 0 (strictly 1/2 room length boundary)
            for (int i = -6; i <= 6; i++)
            {
                if (i % 2 == 0) continue;
                CreatePanel(arenaGo.transform, $"MidDash_{i}", new Vector2(0f, i * 24f), new Vector2(3f, 14f), new Color(0.55f, 1f, 0.22f, 0.35f));
            }
            TMP_Text midCapLabel = CreateText(arenaGo.transform, "MidLabel", activeFont, 16, TextAlignmentOptions.Center,
                new Color(0.65f, 0.95f, 0.45f, 0.72f), new Vector2(0f, 144f), new Vector2(180f, 24f));
            midCapLabel.text = "GIỚI HẠN 1/2 PHÒNG";

            // Parallel vertical rails for the 2 alternating wardens
            CreatePanel(arenaGo.transform, "Rail1", new Vector2(Lane1X, 0f), new Vector2(4f, TrackHalfHeight * 2f + 24f), new Color(0.24f, 0.26f, 0.34f, 0.6f));
            CreatePanel(arenaGo.transform, "Rail2", new Vector2(Lane2X, 0f), new Vector2(4f, TrackHalfHeight * 2f + 24f), new Color(0.24f, 0.26f, 0.34f, 0.6f));

            // Chest reward preview on the right half
            GameObject chestMark = CreatePanel(arenaGo.transform, "ChestGoal", new Vector2(265f, 0f), new Vector2(56f, 56f), new Color(0.45f, 0.32f, 0.14f, 0.9f));
            AddOutline(chestMark, new Color(0.95f, 0.78f, 0.32f, 1f), 2f);
            TMP_Text chestLabel = CreateText(arenaGo.transform, "ChestLabel", activeFont, 18, TextAlignmentOptions.Center,
                new Color(0.96f, 0.84f, 0.46f, 1f), new Vector2(265f, -44f), new Vector2(140f, 28f));
            chestLabel.text = "SÚNG LỤC BẠC";

            // Translucent Lime-Green Aim Arrow attached at muzzle (left-center pivot)
            GameObject arrowGo = new GameObject("LimeAimArrow");
            arrowGo.transform.SetParent(arenaGo.transform, false);
            aimArrowRect = arrowGo.AddComponent<RectTransform>();
            aimArrowRect.pivot = new Vector2(0f, 0.5f);
            aimArrowRect.anchoredPosition = new Vector2(MuzzleX, 0f);
            aimArrowRect.sizeDelta = new Vector2(36f, 26f);
            aimArrowImage = arrowGo.AddComponent<Image>();
            aimArrowImage.sprite = PixelArtUIGenerator.GetLimeAimArrowSprite();
            aimArrowImage.type = Image.Type.Sliced;
            aimArrowImage.raycastTarget = false;

            // Shooter emblem on left edge
            GameObject shooterGo = CreatePanel(arenaGo.transform, "ShooterIcon", new Vector2(ShooterX, 0f), new Vector2(34f, 24f), new Color(0.84f, 0.76f, 0.56f, 1f));
            AddOutline(shooterGo, new Color(0.14f, 0.10f, 0.08f, 1f), 2f);
            shooterRect = shooterGo.GetComponent<RectTransform>();

            // Piercing silver bullet bolt (hidden until fired)
            GameObject bulletGo = CreatePanel(arenaGo.transform, "PiercingBullet", new Vector2(MuzzleX, 0f), new Vector2(26f, 8f), new Color(0.92f, 0.98f, 1f, 1f));
            AddOutline(bulletGo, new Color(0.55f, 1f, 0.22f, 1f), 1.5f);
            bulletRect = bulletGo.GetComponent<RectTransform>();
            bulletImage = bulletGo.GetComponent<Image>();
            bulletGo.SetActive(false);

            // Two alternating ghost wardens in parallel lanes
            Sprite targetSprite = GetGhostGuardSprite();
            GameObject m1Go = new GameObject("MonsterWarden1");
            m1Go.transform.SetParent(arenaGo.transform, false);
            monster1Rect = m1Go.AddComponent<RectTransform>();
            monster1Rect.anchoredPosition = new Vector2(Lane1X, 0f);
            monster1Rect.sizeDelta = new Vector2(46f, 46f);
            monster1Image = m1Go.AddComponent<Image>();
            monster1Image.sprite = targetSprite;
            monster1Image.preserveAspect = true;
            monster1Image.raycastTarget = false;

            GameObject m2Go = new GameObject("MonsterWarden2");
            m2Go.transform.SetParent(arenaGo.transform, false);
            monster2Rect = m2Go.AddComponent<RectTransform>();
            monster2Rect.anchoredPosition = new Vector2(Lane2X, 0f);
            monster2Rect.sizeDelta = new Vector2(46f, 46f);
            monster2Image = m2Go.AddComponent<Image>();
            monster2Image.sprite = targetSprite;
            monster2Image.preserveAspect = true;
            monster2Image.raycastTarget = false;

            statusText = CreateText(card.transform, "Status", activeFont, 23, TextAlignmentOptions.Center,
                new Color(0.95f, 0.92f, 0.85f, 1f), new Vector2(0f, -196f), new Vector2(820f, 38f));

            retryButton = CreateButton(card.transform, "RetryBtn", activeFont,
                "[R] THỬ LẠI", new Color(0.18f, 0.42f, 0.22f, 1f), Color.white,
                new Vector2(-120f, -242f), new Vector2(210f, 44f));
            retryButton.onClick.AddListener(ResetAttempt);

            closeButton = CreateButton(card.transform, "CloseBtn", activeFont,
                "[Esc] ĐỂ SAU", new Color(0.32f, 0.24f, 0.20f, 1f), new Color(0.95f, 0.90f, 0.80f, 1f),
                new Vector2(120f, -242f), new Vector2(210f, 44f));
            closeButton.onClick.AddListener(() => CancelAndClose());

            overlayRoot.SetActive(false);
        }

        public void Show(PlayerStats stats, Action<bool> completedCallback)
        {
            if (overlayRoot == null)
            {
                completedCallback?.Invoke(true);
                return;
            }

            activeStats = stats;
            onCompleted = completedCallback;
            maxShotsPerAttempt = (stats != null && stats.Might >= 4) ? 5 : 4;

            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
            isShowing = true;
            openedFrame = Time.frameCount;
            waitForInitialERelease = Keyboard.current != null && Keyboard.current.eKey.isPressed;
            ModalInputLock.Acquire(ModalInputLock.MicroChallenge);
            ResetAttempt();
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Book_Open);
        }

        public void Hide(bool notifyCancel = false)
        {
            if (shotRoutine != null)
            {
                StopCoroutine(shotRoutine);
                shotRoutine = null;
            }

            bool wasOpen = isShowing;
            isShowing = false;
            isCharging = false;
            isResolvingShot = false;
            Action<bool> cb = notifyCancel ? onCompleted : null;
            onCompleted = null;

            if (overlayRoot != null)
                overlayRoot.SetActive(false);

            ModalInputLock.Release(ModalInputLock.MicroChallenge);
            if (wasOpen && cb != null)
                cb.Invoke(false);
        }

        private void OnDisable()
        {
            if (isShowing)
                Hide(notifyCancel: false);
        }

        private void OnDestroy()
        {
            if (isShowing)
                ModalInputLock.Release(ModalInputLock.MicroChallenge);
        }

        private void CancelAndClose()
        {
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click);
            Hide(notifyCancel: true);
        }

        private void ResetAttempt()
        {
            if (shotRoutine != null)
            {
                StopCoroutine(shotRoutine);
                shotRoutine = null;
            }
            isResolvingShot = false;
            isAttemptEnded = false;
            isCharging = false;
            charge01 = 0f;
            shotsLeft = maxShotsPerAttempt;
            simTime = 0f;
            shooterY = 0f;

            if (bulletRect != null) bulletRect.gameObject.SetActive(false);
            if (monster1Image != null) monster1Image.color = Color.white;
            if (monster2Image != null) monster2Image.color = Color.white;
            if (retryButton != null) retryButton.gameObject.SetActive(false);

            statusText.text = "Rê chuột căn 2 vong hồn thẳng hàng, giữ [E] kéo cần gạt rồi thả [E] để bắn!";
            statusText.color = new Color(0.95f, 0.92f, 0.85f, 1f);
            UpdateHudWidgets();
        }

        private void Update()
        {
            if (!isShowing)
                return;

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !isResolvingShot)
            {
                ModalInputLock.MarkEscapeConsumedThisFrame();
                CancelAndClose();
                return;
            }

            if (Application.isPlaying && openedFrame == Time.frameCount)
                return;

            // Animate 2 alternating parallel monsters unless shot resolution freeze is playing
            if (!isResolvingShot && !isAttemptEnded)
            {
                simTime += Time.unscaledDeltaTime;
                monster1Y = Mathf.Sin(simTime * 2.15f) * TrackHalfHeight;
                monster2Y = Mathf.Sin(-simTime * 1.55f + 0.75f) * TrackHalfHeight;
                if (monster1Rect != null) monster1Rect.anchoredPosition = new Vector2(Lane1X, monster1Y);
                if (monster2Rect != null) monster2Rect.anchoredPosition = new Vector2(Lane2X, monster2Y);

                bool alignedNow = Mathf.Abs(monster1Y - monster2Y) <= HitRadius * 1.25f;
                Color targetTint = alignedNow ? new Color(0.84f, 1f, 0.64f, 1f) : Color.white;
                if (monster1Image != null) monster1Image.color = targetTint;
                if (monster2Image != null) monster2Image.color = targetTint;
            }

            if (isAttemptEnded)
            {
                if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                    ResetAttempt();
                return;
            }

            if (isResolvingShot)
                return;

            UpdateMouseOrKeyVerticalAim();
            HandleLeverAndTriggerInput();
            UpdateHudWidgets();
        }

        private void UpdateMouseOrKeyVerticalAim()
        {
            if (Mouse.current != null && arenaRect != null)
            {
                Vector2 mousePos = Mouse.current.position.ReadValue();
                Camera uiCam = (rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                    ? rootCanvas.worldCamera
                    : null;

                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(arenaRect, mousePos, uiCam, out Vector2 localPt))
                {
                    if (localPt.x >= -ArenaWidth * 0.55f && localPt.x <= ArenaWidth * 0.55f &&
                        localPt.y >= -ArenaHeight * 0.65f && localPt.y <= ArenaHeight * 0.65f)
                    {
                        shooterY = Mathf.Clamp(localPt.y, -TrackHalfHeight - 8f, TrackHalfHeight + 8f);
                    }
                }
            }

            if (Keyboard.current != null)
            {
                float dir = 0f;
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) dir += 1f;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) dir -= 1f;
                if (Mathf.Abs(dir) > 0.01f)
                {
                    shooterY = Mathf.Clamp(shooterY + dir * 260f * Time.unscaledDeltaTime, -TrackHalfHeight - 8f, TrackHalfHeight + 8f);
                }
            }
        }

        private void HandleLeverAndTriggerInput()
        {
            if (Keyboard.current == null)
                return;

            if (waitForInitialERelease)
            {
                if (!Keyboard.current.eKey.isPressed)
                    waitForInitialERelease = false;
                return;
            }

            if (Keyboard.current.eKey.isPressed)
            {
                if (!isCharging)
                {
                    isCharging = true;
                    charge01 = Mathf.Max(charge01, 0.06f);
                    AudioManager.Instance?.PlaySfx(SoundId.Sfx_Trap_LeverPull);
                }
                charge01 = Mathf.Clamp01(charge01 + Time.unscaledDeltaTime / ChargeDurationSeconds);
            }
            else if (isCharging)
            {
                isCharging = false;
                float firedLength = charge01 * MaxHalfRoomLength;
                if (firedLength >= 18f)
                {
                    shotRoutine = StartCoroutine(ResolvePiercingShotRoutine(firedLength));
                }
                else
                {
                    charge01 = 0f;
                }
            }
        }

        private void UpdateHudWidgets()
        {
            if (shooterRect != null)
                shooterRect.anchoredPosition = new Vector2(ShooterX, shooterY);

            if (aimArrowRect != null && aimArrowImage != null)
            {
                aimArrowRect.anchoredPosition = new Vector2(MuzzleX, shooterY);
                float visualLen = isCharging
                    ? Mathf.Max(32f, charge01 * MaxHalfRoomLength)
                    : 44f;
                aimArrowRect.sizeDelta = new Vector2(visualLen, 24f);
                aimArrowImage.color = isCharging
                    ? new Color(1f, 1f, 1f, 0.96f)
                    : new Color(1f, 1f, 1f, 0.52f);
            }

            // Update side lever visual position & fill bar
            float leverY = Mathf.Lerp(-96f, 96f, charge01);
            if (leverHandleRect != null) leverHandleRect.anchoredPosition = new Vector2(20f, leverY);
            if (leverArmRect != null) leverArmRect.anchoredPosition = new Vector2(6f, leverY);
            if (leverFillRect != null) leverFillRect.sizeDelta = new Vector2(10f, charge01 * 192f);
            if (leverPctText != null)
            {
                int pct = Mathf.RoundToInt(charge01 * 100f);
                leverPctText.text = isCharging ? $"{pct}%\nTỐI ĐA 1/2" : "GIỮ [E]\nNẠP LỰC";
            }

            if (shotsLeftText != null)
            {
                shotsLeftText.text = $"Đạn còn lại: {shotsLeft}/{maxShotsPerAttempt}";
                shotsLeftText.color = shotsLeft <= 1
                    ? new Color(1f, 0.45f, 0.42f, 1f)
                    : new Color(0.65f, 0.95f, 0.48f, 1f);
            }
        }

        private IEnumerator ResolvePiercingShotRoutine(float chargedLen)
        {
            isResolvingShot = true;
            float clampedLen = Mathf.Clamp(chargedLen, 0f, MaxHalfRoomLength);
            float endX = MuzzleX + clampedLen;
            float shotY = shooterY;
            float m1Snapshot = monster1Y;
            float m2Snapshot = monster2Y;

            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Gun_ShotSalt);

            if (bulletRect != null)
            {
                bulletRect.gameObject.SetActive(true);
                bulletRect.anchoredPosition = new Vector2(MuzzleX, shotY);
            }

            float travelDuration = 0.13f;
            float elapsed = 0f;
            while (elapsed < travelDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / travelDuration);
                if (bulletRect != null)
                    bulletRect.anchoredPosition = new Vector2(Mathf.Lerp(MuzzleX, endX, u), shotY);
                yield return null;
            }

            if (bulletRect != null)
                bulletRect.gameObject.SetActive(false);

            PiercingShotResult res = EvaluatePiercingShot(
                shotY, chargedLen, MaxHalfRoomLength, MuzzleX,
                Lane1X, m1Snapshot, Lane2X, m2Snapshot, HitRadius);

            charge01 = 0f;

            if (res.HitBoth)
            {
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Hit_SaltGhost);
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Dice_Win);
                if (monster1Image != null) monster1Image.color = new Color(0.55f, 1f, 0.25f, 1f);
                if (monster2Image != null) monster2Image.color = new Color(0.55f, 1f, 0.25f, 1f);
                statusText.text = "CHUẨN XÁC! Một phát xuyên thẳng cả 2 vong hồn — Rương Súng Lục Bạc đã mở!";
                statusText.color = new Color(0.60f, 1f, 0.35f, 1f);

                yield return new WaitForSecondsRealtime(0.75f);

                Action<bool> cb = onCompleted;
                Hide(notifyCancel: false);
                cb?.Invoke(true);
                yield break;
            }

            shotsLeft = Mathf.Max(0, shotsLeft - 1);
            isResolvingShot = false;

            if (shotsLeft > 0)
            {
                if (res.hitMonster1 && !res.reachedMonster2)
                {
                    AudioManager.Instance?.PlaySfx(SoundId.Sfx_Hit_RicochetImmune);
                    statusText.text = "Trúng quái đầu nhưng lực chưa tới quái sau! Hãy giữ [E] lâu hơn gần mức giữa phòng.";
                }
                else if (res.hitMonster1 || res.hitMonster2)
                {
                    AudioManager.Instance?.PlaySfx(SoundId.Sfx_Hit_RicochetImmune);
                    statusText.text = "Mới trúng 1 mục tiêu! Chờ 2 quái giao nhau cùng đường ngang rồi thả [E].";
                }
                else if (!res.reachedMonster1)
                {
                    AudioManager.Instance?.PlaySfx(SoundId.Sfx_Dice_Lose);
                    statusText.text = "Lực kéo cần gạt quá ngắn! Hãy giữ [E] để mũi tên xanh chuối vươn qua cả 2 quái.";
                }
                else
                {
                    AudioManager.Instance?.PlaySfx(SoundId.Sfx_Dice_Lose);
                    statusText.text = "Trượt cả 2 mục tiêu! Di chuột bám theo điểm giao nhau rồi thả [E].";
                }
                statusText.color = new Color(1f, 0.78f, 0.38f, 1f);
            }
            else
            {
                isAttemptEnded = true;
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Event_CurseBad);
                bool hurt = false;
                if (activeStats != null && activeStats.Sanity > 1)
                {
                    activeStats.TakeDamage(StatType.Sanity, 1);
                    hurt = true;
                }
                statusText.text = hurt
                    ? "Hết đạn thử thách! Vong hồn ám ảnh (-1 Tinh Thần). Nhấn [R] thử lại hoặc [Esc] rút lui."
                    : "Hết đạn thử thách! Nhấn [R] thử lại hoặc [Esc] để lùi ra.";
                statusText.color = new Color(1f, 0.42f, 0.38f, 1f);
                if (retryButton != null) retryButton.gameObject.SetActive(true);
            }
        }

        private static Sprite GetGhostGuardSprite()
        {
            if (ghostGuardSprite != null) return ghostGuardSprite;

            const int w = 24;
            const int h = 24;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color clear = Color.clear;
            Color outline = new Color(0.08f, 0.10f, 0.14f, 1f);
            Color body = new Color(0.56f, 0.86f, 0.96f, 0.95f);
            Color rim = new Color(0.32f, 0.54f, 0.76f, 0.95f);
            Color eye = new Color(0.98f, 0.25f, 0.32f, 1f);

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, clear);

            for (int y = 4; y <= 20; y++)
            {
                for (int x = 5; x <= 18; x++)
                {
                    float dx = (x - 11.5f) / 6.5f;
                    float dy = (y - 13f) / 7.2f;
                    bool inHead = (y >= 11 && dx * dx + dy * dy <= 1f);
                    bool inSkirt = (y < 11 && y >= 5 && Mathf.Abs(x - 11.5f) <= 6.2f && ((x % 3 != 0) || y >= 7));
                    if (!inHead && !inSkirt) continue;

                    bool edge = (x == 5 || x == 18 || y == 20 || (y == 5) || (y >= 15 && dx * dx + dy * dy > 0.78f));
                    tex.SetPixel(x, y, edge ? outline : (x > 13 ? rim : body));
                }
            }

            // Glowing crimson eyes
            tex.SetPixel(9, 14, eye); tex.SetPixel(10, 14, eye);
            tex.SetPixel(13, 14, eye); tex.SetPixel(14, 14, eye);

            tex.Apply();
            ghostGuardSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            return ghostGuardSprite;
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
