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
    public enum QuestBookTab
    {
        MainQuest,
        StoryArchive
    }

    /// <summary>
    /// Open Leather Detective Quest Journal Book ([Tab]):
    /// - 2-page spread with 2 top index tabs ("NHIỆM VỤ CHÍNH" & "HỒ SƠ CỐT TRUYỆN").
    /// - Real 2-phase page-turning animation (horizontal fold across central spine + spine shadow).
    /// - Tab 1: Dynamic 4 sections (Cần làm gì, Ở đâu, Cần kiếm gì, Làm như thế nào) adapting to
    ///   Exploration / Maniac Haunt / Ghost Haunt.
    /// - Tab 2: Paginated archive of all discovered 7-Room Event letters & Library clues.
    /// - Auto-opens once at game start and once on Haunt trigger; [Tab] toggles open/close anytime.
    /// </summary>
    public class QuestBookModalView : MonoBehaviour
    {
        private GameObject overlayRoot;
        private Button tabMainButton;
        private Button tabStoryButton;
        private Image tabMainBg;
        private Image tabStoryBg;

        private TMP_Text leftPageHeader;
        private TMP_Text leftPageBody;
        private TMP_Text rightPageHeader;
        private TMP_Text rightPageBody;
        private TMP_Text pageCounterText;
        private Button prevPageButton;
        private Button nextPageButton;
        private Button closeButton;

        // 2-phase page-turning flap overlay
        private RectTransform turnFlapRect;
        private Image turnFlapImage;
        private Coroutine turnAnimCoroutine;

        private QuestBookTab activeTab = QuestBookTab.MainQuest;
        private int storySpreadIndex = 0; // Each spread shows 2 pages (indices 2*s and 2*s+1)
        private bool isShowing = false;
        private bool isTurningPage = false;
        private int openedFrame = -1;
        private Button hudQuickButton;
        private Image hudQuickButtonBg;
        private Coroutine pulseButtonCoroutine;

        public event System.Action OnClosed;

        public bool IsShowing => isShowing && overlayRoot != null && overlayRoot.activeSelf;
        public QuestBookTab ActiveTab => activeTab;
        public int CurrentStorySpreadIndex => storySpreadIndex;
        public bool IsTurningPage => isTurningPage;
        public string LeftPageText => leftPageBody != null ? leftPageBody.text : "";
        public string RightPageText => rightPageBody != null ? rightPageBody.text : "";

        public void Initialize(Transform canvasParent, TMP_FontAsset font)
        {
            if (overlayRoot != null)
                return;

            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            overlayRoot = new GameObject("QuestBook_Overlay");
            overlayRoot.transform.SetParent(canvasParent, false);
            RectTransform rootRt = overlayRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            overlayRoot.AddComponent<Image>().color = new Color(0.03f, 0.02f, 0.05f, 0.78f);

            // Book container (enlarged 1120x680 for comfortable Vietnamese typography)
            GameObject bookRoot = new GameObject("BookRoot");
            bookRoot.transform.SetParent(overlayRoot.transform, false);
            RectTransform bookRt = bookRoot.AddComponent<RectTransform>();
            bookRt.anchorMin = new Vector2(0.5f, 0.5f);
            bookRt.anchorMax = new Vector2(0.5f, 0.5f);
            bookRt.sizeDelta = new Vector2(1120f, 680f);
            bookRt.anchoredPosition = new Vector2(0f, -12f);

            // Top Index Tabs sticking above book cover
            tabMainButton = CreateTabButton(bookRoot.transform, "Tab_MainQuest", activeFont,
                "NHIỆM VỤ CHÍNH", new Vector2(-310f, 358f), new Vector2(280f, 46f), out tabMainBg);
            tabMainButton.onClick.AddListener(() => SwitchTab(QuestBookTab.MainQuest, animate: true));

            tabStoryButton = CreateTabButton(bookRoot.transform, "Tab_StoryArchive", activeFont,
                "HỒ SƠ CỐT TRUYỆN", new Vector2(10f, 358f), new Vector2(310f, 46f), out tabStoryBg);
            tabStoryButton.onClick.AddListener(() => SwitchTab(QuestBookTab.StoryArchive, animate: true));

            // Leather cover backing
            GameObject coverObj = new GameObject("LeatherCover");
            coverObj.transform.SetParent(bookRoot.transform, false);
            RectTransform covRt = coverObj.AddComponent<RectTransform>();
            covRt.anchorMin = Vector2.zero;
            covRt.anchorMax = Vector2.one;
            covRt.offsetMin = Vector2.zero;
            covRt.offsetMax = Vector2.zero;
            coverObj.AddComponent<Image>().color = new Color(0.22f, 0.13f, 0.09f, 1f); // Dark leather #382117

            // Gold cover inner trim
            GameObject trimObj = new GameObject("GoldTrim");
            trimObj.transform.SetParent(coverObj.transform, false);
            RectTransform trimRt = trimObj.AddComponent<RectTransform>();
            trimRt.anchorMin = Vector2.zero;
            trimRt.anchorMax = Vector2.one;
            trimRt.offsetMin = new Vector2(8f, 8f);
            trimRt.offsetMax = new Vector2(-8f, -8f);
            trimObj.AddComponent<Image>().color = new Color(0.75f, 0.58f, 0.25f, 0.85f);

            // Left parchment page
            GameObject leftPage = new GameObject("LeftPage");
            leftPage.transform.SetParent(coverObj.transform, false);
            RectTransform lpRt = leftPage.AddComponent<RectTransform>();
            lpRt.anchorMin = new Vector2(0f, 0f);
            lpRt.anchorMax = new Vector2(0.5f, 1f);
            lpRt.offsetMin = new Vector2(14f, 14f);
            lpRt.offsetMax = new Vector2(-5f, -14f);
            leftPage.AddComponent<Image>().color = new Color(0.94f, 0.88f, 0.76f, 1f);

            // Right parchment page
            GameObject rightPage = new GameObject("RightPage");
            rightPage.transform.SetParent(coverObj.transform, false);
            RectTransform rpRt = rightPage.AddComponent<RectTransform>();
            rpRt.anchorMin = new Vector2(0.5f, 0f);
            rpRt.anchorMax = new Vector2(1f, 1f);
            rpRt.offsetMin = new Vector2(5f, 14f);
            rpRt.offsetMax = new Vector2(-14f, -14f);
            rightPage.AddComponent<Image>().color = new Color(0.92f, 0.86f, 0.73f, 1f);

            // Central book spine crease shadow
            GameObject spineObj = new GameObject("SpineShadow");
            spineObj.transform.SetParent(coverObj.transform, false);
            RectTransform spRt = spineObj.AddComponent<RectTransform>();
            spRt.anchorMin = new Vector2(0.5f, 0f);
            spRt.anchorMax = new Vector2(0.5f, 1f);
            spRt.sizeDelta = new Vector2(16f, -28f);
            spineObj.AddComponent<Image>().color = new Color(0.32f, 0.22f, 0.14f, 0.55f);

            Color inkHeader = new Color(0.54f, 0.11f, 0.15f, 1f);
            Color inkBody = new Color(0.16f, 0.10f, 0.07f, 1f);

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

            // 2-Phase Page-Turning Flap Overlay (pivoted at central spine!)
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
            turnFlapImage.raycastTarget = false;
            flapObj.SetActive(false);

            // Bottom Navigation Bar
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

            overlayRoot.SetActive(false);

            EnsureHudQuickButton(canvasParent, activeFont);
        }

        private void EnsureHudQuickButton(Transform canvasParent, TMP_FontAsset font)
        {
            if (hudQuickButton != null || canvasParent == null)
                return;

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
            hudQuickButton.onClick.AddListener(() =>
            {
                if (!ModalInputLock.IsInputBlocked && !isShowing)
                    Show(activeTab, animateFlip: false);
            });

            TMP_Text lbl = CreateText(go.transform, "Label", font, 20, TextAlignmentOptions.Center,
                new Color(0.98f, 0.88f, 0.58f), Vector2.zero, new Vector2(248f, 32f));
            lbl.text = "[Tab / Q] SỔ NHIỆM VỤ";
        }

        public void PulseOpenButton(float durationSeconds = 3.2f)
        {
            if (hudQuickButtonBg == null || !Application.isPlaying || !gameObject.activeInHierarchy)
                return;

            if (pulseButtonCoroutine != null)
                StopCoroutine(pulseButtonCoroutine);
            pulseButtonCoroutine = StartCoroutine(PulseHudButtonRoutine(durationSeconds));
        }

        private IEnumerator PulseHudButtonRoutine(float duration)
        {
            Color normal = new Color(0.24f, 0.16f, 0.11f, 0.94f);
            Color glow = new Color(0.84f, 0.62f, 0.18f, 1f);
            float t = 0f;
            while (t < duration && hudQuickButtonBg != null)
            {
                t += Time.unscaledDeltaTime;
                float p = 0.5f + 0.5f * Mathf.Sin(t * 7f);
                hudQuickButtonBg.color = Color.Lerp(normal, glow, p);
                yield return null;
            }
            if (hudQuickButtonBg != null)
                hudQuickButtonBg.color = normal;
            pulseButtonCoroutine = null;
        }

        private void Update()
        {
            if (hudQuickButton != null && GameManager.Instance != null)
            {
                bool showQuick = GameManager.Instance.CurrentPhase != GamePhase.Victory &&
                                 GameManager.Instance.CurrentPhase != GamePhase.GameOver;
                if (hudQuickButton.gameObject.activeSelf != showQuick)
                    hudQuickButton.gameObject.SetActive(showQuick);
            }

            if (overlayRoot == null || Keyboard.current == null)
                return;

            // [Tab] or [Q] toggles Quest Book open/close anytime unless blocked by another modal or end screen
            if (Keyboard.current.tabKey.wasPressedThisFrame || Keyboard.current.qKey.wasPressedThisFrame)
            {
                if (isShowing)
                {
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

            if (!isShowing)
                return;

            if (Application.isPlaying && openedFrame == Time.frameCount)
                return;

            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                ModalInputLock.MarkEscapeConsumedThisFrame();
                Hide();
            }
            else if (Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.dKey.wasPressedThisFrame)
            {
                if (activeTab == QuestBookTab.StoryArchive)
                    TurnToNextSpread();
                else
                    SwitchTab(QuestBookTab.StoryArchive, animate: true);
            }
            else if (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.aKey.wasPressedThisFrame)
            {
                if (activeTab == QuestBookTab.StoryArchive && storySpreadIndex > 0)
                    TurnToPreviousSpread();
                else if (activeTab == QuestBookTab.StoryArchive)
                    SwitchTab(QuestBookTab.MainQuest, animate: true);
            }
        }

        public void Show(QuestBookTab tab = QuestBookTab.MainQuest, bool animateFlip = false)
        {
            if (overlayRoot == null)
                return;

            activeTab = tab;
            overlayRoot.SetActive(true);
            overlayRoot.transform.SetAsLastSibling();
            isShowing = true;
            openedFrame = Time.frameCount;
            ModalInputLock.Acquire(ModalInputLock.QuestBook);
            if (Application.isPlaying)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Book_Open);

            if (animateFlip && Application.isPlaying && gameObject.activeInHierarchy)
            {
                StartPageTurnAnimation(forward: true, onMidpoint: RefreshCurrentPages);
            }
            else
            {
                RefreshCurrentPages();
            }
        }

        public void Hide()
        {
            if (turnAnimCoroutine != null)
            {
                StopCoroutine(turnAnimCoroutine);
                turnAnimCoroutine = null;
            }
            isTurningPage = false;
            if (turnFlapRect != null) turnFlapRect.gameObject.SetActive(false);

            bool wasShowing = isShowing;
            isShowing = false;
            if (overlayRoot != null)
                overlayRoot.SetActive(false);
            ModalInputLock.Release(ModalInputLock.QuestBook);
            if (wasShowing)
            {
                OnClosed?.Invoke();
            }
        }

        public void SwitchTab(QuestBookTab newTab, bool animate = true)
        {
            if (activeTab == newTab)
            {
                RefreshCurrentPages();
                return;
            }

            bool forward = newTab == QuestBookTab.StoryArchive;
            activeTab = newTab;
            if (Application.isPlaying)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Book_PageTurn);

            if (animate && Application.isPlaying && gameObject.activeInHierarchy && isShowing)
            {
                StartPageTurnAnimation(forward, RefreshCurrentPages);
            }
            else
            {
                RefreshCurrentPages();
            }
        }

        public int GetTotalStorySpreads()
        {
            List<StoryPageData> pages = BuildStoryPages();
            return Mathf.Max(1, Mathf.CeilToInt(pages.Count / 2f));
        }

        public void TurnToNextSpread()
        {
            if (activeTab != QuestBookTab.StoryArchive)
                return;

            int maxSpread = GetTotalStorySpreads() - 1;
            if (storySpreadIndex >= maxSpread)
                return;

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

        public void TurnToPreviousSpread()
        {
            if (activeTab != QuestBookTab.StoryArchive || storySpreadIndex <= 0)
                return;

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

        public void RefreshCurrentPages()
        {
            if (overlayRoot == null)
                return;

            // Tab styling
            Color activeTabCol = new Color(0.76f, 0.18f, 0.22f, 1f);
            Color inactiveTabCol = new Color(0.32f, 0.24f, 0.19f, 1f);
            if (tabMainBg != null) tabMainBg.color = activeTab == QuestBookTab.MainQuest ? activeTabCol : inactiveTabCol;
            if (tabStoryBg != null) tabStoryBg.color = activeTab == QuestBookTab.StoryArchive ? new Color(0.18f, 0.52f, 0.50f, 1f) : inactiveTabCol;

            if (activeTab == QuestBookTab.MainQuest)
            {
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

                leftPageHeader.text = quest.headerTitleVn;
                leftPageBody.text =
                    $"<b>1. CẦN LÀM GÌ</b>\n{quest.whatToDoVn}\n\n" +
                    $"<b>2. Ở ĐÂU</b>\n{quest.whereToGoVn}";

                rightPageHeader.text = "TIẾN ĐỘ & HƯỚNG DẪN";
                rightPageBody.text =
                    $"<b>3. CẦN KIẾM GÌ</b>\n{quest.whatToFindVn}\n\n" +
                    $"<b>4. LÀM NHƯ THẾ NÀO</b>\n{quest.howToDoItVn}";

                prevPageButton.gameObject.SetActive(false);
                nextPageButton.gameObject.SetActive(false);
                pageCounterText.text = "Trang 1–2 / 2";
            }
            else
            {
                List<StoryPageData> pages = BuildStoryPages();
                int totalSpreads = Mathf.Max(1, Mathf.CeilToInt(pages.Count / 2f));
                storySpreadIndex = Mathf.Clamp(storySpreadIndex, 0, totalSpreads - 1);

                int leftIdx = storySpreadIndex * 2;
                int rightIdx = leftIdx + 1;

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

                prevPageButton.gameObject.SetActive(storySpreadIndex > 0);
                nextPageButton.gameObject.SetActive(storySpreadIndex < totalSpreads - 1);
                pageCounterText.text = $"Trang {leftIdx + 1}–{rightIdx + 1} / {totalSpreads * 2}";
            }
        }

        private struct StoryPageData
        {
            public string header;
            public string body;
        }

        private List<StoryPageData> BuildStoryPages()
        {
            List<StoryPageData> pages = new List<StoryPageData>();
            if (QuestJournalManager.Instance == null)
                return pages;

            foreach (StoryJournalEntry entry in QuestJournalManager.Instance.StoryEntries)
            {
                string header = $"{entry.roomDisplayNameVn.ToUpperInvariant()} — {entry.titleVn}";
                string fullBody =
                    $"{entry.storyBodyVn}\n\n" +
                    $"<b>{entry.diceSummaryVn}</b>\n" +
                    $"Kết quả: {entry.outcomeTextVn}";

                // Automatically paginate long stories across pages if > 420 chars
                if (fullBody.Length <= 440)
                {
                    pages.Add(new StoryPageData { header = header, body = fullBody });
                }
                else
                {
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

            return pages;
        }

        private void StartPageTurnAnimation(bool forward, System.Action onMidpoint)
        {
            if (turnAnimCoroutine != null)
            {
                StopCoroutine(turnAnimCoroutine);
            }
            turnAnimCoroutine = StartCoroutine(PlayTwoPhasePageTurnRoutine(forward, onMidpoint));
        }

        private IEnumerator PlayTwoPhasePageTurnRoutine(bool forward, System.Action onMidpoint)
        {
            isTurningPage = true;
            turnFlapRect.gameObject.SetActive(true);
            turnFlapRect.SetAsLastSibling();

            const float halfDuration = 0.17f;

            // Phase 1: Lift & fold page toward central spine (scale.x 1 -> 0)
            turnFlapRect.pivot = forward ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
            turnFlapRect.anchoredPosition = Vector2.zero;

            float t = 0f;
            while (t < halfDuration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / halfDuration);
                float eased = 1f - (1f - u) * (1f - u);
                turnFlapRect.localScale = new Vector3(Mathf.Lerp(1f, 0.02f, eased), 1f, 1f);
                turnFlapImage.color = Color.Lerp(new Color(0.94f, 0.88f, 0.76f, 0.98f), new Color(0.68f, 0.58f, 0.45f, 0.98f), eased);
                yield return null;
            }

            // Midpoint: swap underlying page spread text
            onMidpoint?.Invoke();

            // Phase 2: Unfold onto opposite side of the spine (scale.x 0 -> 1)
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
                yield return null;
            }

            turnFlapRect.gameObject.SetActive(false);
            turnFlapRect.localScale = Vector3.one;
            isTurningPage = false;
            turnAnimCoroutine = null;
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
