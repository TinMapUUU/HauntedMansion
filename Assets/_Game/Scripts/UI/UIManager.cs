using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using HauntedMansion.Audio;
using HauntedMansion.Combat;
using HauntedMansion.Core;
using HauntedMansion.Dice;
using HauntedMansion.Effects;
using HauntedMansion.Enemy;
using HauntedMansion.Events;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.Scenario;

namespace HauntedMansion.UI
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [Header("Optional Canvas UI References")]
        [SerializeField] private HUDCanvasView hudView;
        [SerializeField] private DiceDuelModalView diceDuelModalView;
        [SerializeField] private HUDCanvasView hudPrefab;
        [SerializeField] private DiceDuelModalView diceDuelModalPrefab;

        [Header("Legacy TMP References (Optional)")]
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private TMP_Text speedText;
        [SerializeField] private TMP_Text inventoryText;
        [SerializeField] private TMP_Text turnText;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject victoryPanel;

        [Header("Room Lore Catalog (All 11 RoomDataSOs)")]
        [SerializeField] private RoomDataSO[] roomLoreCatalog;

        // Modular Overhaul UI Views (auto-constructed on HUD_Canvas)
        private DiceTrayOverlayView diceTrayView;
        private RoomEventLetterView eventLetterView;
        private RangedShootPromptView rangedShootPromptView;
        private BossProximityIndicatorView bossProximityView;
        private QuestBookModalView questBookView;
        private VictoryBossModalView victoryBossModalView;
        private RoomDiscoveryDialogueView roomDiscoveryDialogueView;
        private MinimapUIView minimapView;
        private PauseMenuView pauseMenuView;
        private ArmoryShootingModalView armoryShootingView;
        private MicroChallengeModalView microChallengeView;
        private Transform initializedOverlaysCanvas;

        private string lastBannerMessage = "";
        private float bannerTimer = 0f;
        private string lastLoreToastTitle = "";
        private string lastLoreToastBody = "";
        private float loreToastTimer = 0f;
        private float loreToastDuration = 4.0f;
        private readonly HashSet<string> visitedLoreRooms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private DuelResult lastDuelResult;
        private bool showDuelResult = false;
        private float duelResultTimer = 0f;
        private string gameOverReason = "";
        private string victoryReason = "";
        private bool victoryOverlayReady = false;
        private Coroutine victoryRevealCoroutine;
        private bool deferEndModalForCombatBeat = false;
        private bool pendingVictoryRevealAfterCombat = false;
        private bool pendingGameOverRevealAfterCombat = false;
        private bool managersSubscribed = false;
        private PlayerStats boundPlayerStats = null;
        private PlayerRoomTracker boundRoomTracker = null;
        private MonsterStats boundBoss = null;
        private RoomPlacementManager boundPlacementManager = null;
        private MansionGraph boundGraph = null;
        private HUDCanvasView wiredHudButtons = null;
        private bool hasAutoOpenedStartQuest = false;
        private bool hasAutoOpenedHauntQuest = false;

        private struct DeferredSingleRoll
        {
            public bool hasPending;
            public string title;
            public string subtitle;
            public int[] rolls;
            public int total;
            public string outcomeSummary;
            public float autoDismissSeconds;
        }
        private DeferredSingleRoll pendingTurnMovementRoll;

        public HUDCanvasView HudView => hudView;
        public DiceDuelModalView DuelModalView => diceDuelModalView;
        public DiceTrayOverlayView DiceTrayView => diceTrayView;
        public RoomEventLetterView EventLetterView => eventLetterView;
        public RangedShootPromptView RangedShootPromptView => rangedShootPromptView;
        public BossProximityIndicatorView BossProximityView => bossProximityView;
        public QuestBookModalView QuestBookView => questBookView;
        public VictoryBossModalView VictoryBossModalView => victoryBossModalView;
        public RoomDiscoveryDialogueView RoomDiscoveryDialogueView => roomDiscoveryDialogueView;
        public MinimapUIView MinimapView => minimapView;
        public PauseMenuView PauseMenuView => pauseMenuView;
        public ArmoryShootingModalView ArmoryShootingView => armoryShootingView;
        public MicroChallengeModalView MicroChallengeView => microChallengeView;
        public bool IsCombatEndDeferred =>
            deferEndModalForCombatBeat ||
            (diceTrayView != null && diceTrayView.IsShowing) ||
            (CombatFeedbackController.Instance != null && CombatFeedbackController.Instance.IsPlayingBeat);
        public string LastLoreToastTitle => lastLoreToastTitle;
        public string LastLoreToastBody => lastLoreToastBody;
        public int VisitedLoreRoomsCount => visitedLoreRooms.Count;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            EnsureUIViews();
            SubscribeEvents();
            RefreshAllUI();

            // Catch starting room lore even if PlayerRoomTracker.Start() executed before UIManager.Start()
            if (boundRoomTracker != null && boundRoomTracker.CurrentRoom != null)
            {
                TryShowFirstVisitRoomLore(boundRoomTracker.CurrentRoom.roomName);
            }

            if (GameManager.Instance != null && GameManager.Instance.CurrentPhase == GamePhase.Victory)
            {
                HandleVictoryTriggered(victoryReason);
            }
            else if (Application.isPlaying && !hasAutoOpenedStartQuest && questBookView != null &&
                     (GameManager.Instance == null || GameManager.Instance.CurrentPhase == GamePhase.Exploration))
            {
                ScreenFlashOverlay.EnsureInstance().FadeFromBlack(0.55f);
                hasAutoOpenedStartQuest = true;
                if (!BossCodexProgress.HasSeenIntroQuestBook)
                {
                    // Auto-open Quest Book once on the very first run to brief the player
                    BossCodexProgress.MarkIntroQuestBookSeen();
                    questBookView.Show(QuestBookTab.MainQuest, animateFlip: false);
                }
                else
                {
                    ShowBanner("Bước vào Dinh Thự Blackford — Mở cửa khám phá phòng & tìm manh mối! Nhấn [Tab] xem Sổ Nhiệm Vụ.", 4.8f);
                    questBookView.PulseOpenButton(3.2f);
                }
            }
        }

        private void OnDisable()
        {
            if (victoryRevealCoroutine != null)
            {
                StopCoroutine(victoryRevealCoroutine);
                victoryRevealCoroutine = null;
            }
        }

        private void OnDestroy()
        {
            UnbindPlayerEvents();
            UnsubscribeManagerEvents();

            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void ResetForNewRun()
        {
            if (victoryRevealCoroutine != null)
            {
                StopCoroutine(victoryRevealCoroutine);
                victoryRevealCoroutine = null;
            }

            lastBannerMessage = "";
            bannerTimer = 0f;
            lastLoreToastTitle = "";
            lastLoreToastBody = "";
            loreToastTimer = 0f;
            visitedLoreRooms.Clear();
            showDuelResult = false;
            duelResultTimer = 0f;
            gameOverReason = "";
            victoryReason = "";
            victoryOverlayReady = false;
            deferEndModalForCombatBeat = false;
            pendingVictoryRevealAfterCombat = false;
            pendingGameOverRevealAfterCombat = false;
            hasAutoOpenedStartQuest = false;
            hasAutoOpenedHauntQuest = false;
            pendingTurnMovementRoll = default;

            EnsureUIViews();
            CloseAllInteractiveModals();
            if (pauseMenuView != null) pauseMenuView.Close();

            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (hudView != null)
            {
                hudView.SetBanner("");
                hudView.HideLoreToast();
                hudView.ShowGameOver(false);
                hudView.ShowVictory(false);
            }
            if (diceDuelModalView != null) diceDuelModalView.Hide();
            if (victoryBossModalView != null) victoryBossModalView.HideAll();
            if (bossProximityView != null) bossProximityView.HideAll();
            if (roomDiscoveryDialogueView != null) roomDiscoveryDialogueView.Hide();

            SubscribeEvents();
            RefreshAllUI();
        }

        public void EnsureUIViews()
        {
            if (hudView == null)
            {
                hudView = FindAnyObjectByType<HUDCanvasView>();
                if (hudView == null && hudPrefab != null)
                {
                    hudView = Instantiate(hudPrefab);
                }
            }

            if (diceDuelModalView == null)
            {
                diceDuelModalView = FindAnyObjectByType<DiceDuelModalView>();
                if (diceDuelModalView == null && diceDuelModalPrefab != null)
                {
                    diceDuelModalView = Instantiate(diceDuelModalPrefab);
                }
            }

            if (hudView != null && wiredHudButtons != hudView)
            {
                wiredHudButtons = hudView;
                if (hudView.RespawnSetpointButton != null)
                {
                    hudView.RespawnSetpointButton.onClick.RemoveListener(OnRespawnClicked);
                    hudView.RespawnSetpointButton.onClick.AddListener(OnRespawnClicked);
                }
                if (hudView.RestartButton != null)
                {
                    hudView.RestartButton.onClick.RemoveListener(OnRestartClicked);
                    hudView.RestartButton.onClick.AddListener(OnRestartClicked);
                }
                if (hudView.PlayAgainButton != null)
                {
                    hudView.PlayAgainButton.onClick.RemoveListener(OnRestartClicked);
                    hudView.PlayAgainButton.onClick.AddListener(OnRestartClicked);
                }
            }

            if (hudView != null && initializedOverlaysCanvas != hudView.transform)
            {
                EnsureOverlayViewsOnCanvas(hudView.transform);
            }
        }

        /// <summary>
        /// Initializes all overhaul UI overlays (Minimap, Discovery Dialogue, Boss Arrow/Distance,
        /// 2.5D Dice Tray, Event Letter, Ranged Prompt, Quest Book, Boss Victory Artwork) on the given Canvas.
        /// </summary>
        public void EnsureOverlayViewsOnCanvas(Transform canvasRoot)
        {
            if (canvasRoot == null || initializedOverlaysCanvas == canvasRoot)
                return;

            initializedOverlaysCanvas = canvasRoot;
            TMP_FontAsset font = ResolvePixelVietnameseFont();

            Sprite f0 = diceDuelModalView != null ? diceDuelModalView.DiceFace0 : null;
            Sprite f1 = diceDuelModalView != null ? diceDuelModalView.DiceFace1 : null;
            Sprite f2 = diceDuelModalView != null ? diceDuelModalView.DiceFace2 : null;

            minimapView = GetOrAddView<MinimapUIView>(canvasRoot.gameObject);
            minimapView.Initialize(canvasRoot, font);

            roomDiscoveryDialogueView = GetOrAddView<RoomDiscoveryDialogueView>(canvasRoot.gameObject);
            roomDiscoveryDialogueView.Initialize(canvasRoot, font);

            bossProximityView = GetOrAddView<BossProximityIndicatorView>(canvasRoot.gameObject);
            bossProximityView.Initialize(canvasRoot, font);

            rangedShootPromptView = GetOrAddView<RangedShootPromptView>(canvasRoot.gameObject);
            rangedShootPromptView.Initialize(canvasRoot, font);

            eventLetterView = GetOrAddView<RoomEventLetterView>(canvasRoot.gameObject);
            eventLetterView.Initialize(canvasRoot, font);

            diceTrayView = GetOrAddView<DiceTrayOverlayView>(canvasRoot.gameObject);
            diceTrayView.Initialize(canvasRoot, f0, f1, f2, font);

            questBookView = GetOrAddView<QuestBookModalView>(canvasRoot.gameObject);
            questBookView.Initialize(canvasRoot, font);
            questBookView.OnClosed -= HandleQuestBookClosed;
            questBookView.OnClosed += HandleQuestBookClosed;

            victoryBossModalView = GetOrAddView<VictoryBossModalView>(canvasRoot.gameObject);
            victoryBossModalView.Initialize(canvasRoot, font, OnRestartClicked, OnReturnToMainMenuClicked);

            pauseMenuView = GetOrAddView<PauseMenuView>(canvasRoot.gameObject);
            pauseMenuView.Initialize(canvasRoot, font, OnRestartClicked, OnReturnToMainMenuClicked);

            armoryShootingView = GetOrAddView<ArmoryShootingModalView>(canvasRoot.gameObject);
            armoryShootingView.Initialize(canvasRoot, font);

            microChallengeView = GetOrAddView<MicroChallengeModalView>(canvasRoot.gameObject);
            microChallengeView.Initialize(canvasRoot, font);

            if (hudView != null)
            {
                hudView.EnsureGameOverMainMenuButton(font, OnReturnToMainMenuClicked);
            }
        }

        private static T GetOrAddView<T>(GameObject host) where T : Component
        {
            T existing = host.GetComponent<T>();
            return existing != null ? existing : host.AddComponent<T>();
        }

        private static TMP_FontAsset ResolvePixelVietnameseFont()
        {
            if (TMP_Settings.defaultFontAsset != null)
                return TMP_Settings.defaultFontAsset;
#if UNITY_EDITOR
            return UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Game/Art/Fonts/PixelGothic_SDF.asset");
#else
            return null;
#endif
        }

        private void CloseAllInteractiveModals()
        {
            if (diceTrayView != null) diceTrayView.Hide(invokePendingCallback: false);
            if (eventLetterView != null) eventLetterView.Hide();
            if (rangedShootPromptView != null) rangedShootPromptView.HideSilently();
            if (questBookView != null) questBookView.Hide();
            if (minimapView != null) minimapView.CloseExpanded();
            if (armoryShootingView != null) armoryShootingView.Hide(notifyCancel: false);
            if (microChallengeView != null) microChallengeView.Hide(invokeCancel: false);
            ModalInputLock.ReleaseAll();
        }

        private void OnRespawnClicked()
        {
            GameManager.Instance?.RestoreSetpointSnapshot();
        }

        private void OnRestartClicked()
        {
            GameManager.Instance?.RestartGame();
        }

        private void OnReturnToMainMenuClicked()
        {
            GameManager.Instance?.ReturnToMainMenu();
        }

        private void SubscribeEvents()
        {
            BindPlayerEvents();

            if (managersSubscribed)
                return;

            managersSubscribed = true;

            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.OnInventoryChanged += HandleInventoryChanged;
                InventoryManager.Instance.OnAmmoChanged += HandleAmmoChanged;
            }

            if (ScenarioManager.Instance != null)
            {
                ScenarioManager.Instance.OnHauntTriggered += HandleHauntTriggered;
                ScenarioManager.Instance.OnScenarioClueRevealed += HandleScenarioClueRevealed;
            }

            if (DiceCombatSystem.Instance != null)
            {
                DiceCombatSystem.Instance.OnDuelCompleted += HandleDuelCompleted;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGamePhaseChanged += HandleGamePhaseChanged;
                GameManager.Instance.OnGameOverTriggered += HandleGameOverTriggered;
                GameManager.Instance.OnVictoryTriggered += HandleVictoryTriggered;
            }

            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.OnPhaseChanged += HandleTurnChanged;
                TurnManager.Instance.OnTurnStarted += HandleTurnNumberChanged;
            }

            if (QuestJournalManager.Instance != null)
            {
                QuestJournalManager.Instance.OnJournalUpdated += HandleJournalUpdated;
            }
        }

        private void UnsubscribeManagerEvents()
        {
            if (!managersSubscribed)
                return;

            managersSubscribed = false;

            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.OnInventoryChanged -= HandleInventoryChanged;
                InventoryManager.Instance.OnAmmoChanged -= HandleAmmoChanged;
            }

            if (ScenarioManager.Instance != null)
            {
                ScenarioManager.Instance.OnHauntTriggered -= HandleHauntTriggered;
                ScenarioManager.Instance.OnScenarioClueRevealed -= HandleScenarioClueRevealed;
            }

            if (DiceCombatSystem.Instance != null)
            {
                DiceCombatSystem.Instance.OnDuelCompleted -= HandleDuelCompleted;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGamePhaseChanged -= HandleGamePhaseChanged;
                GameManager.Instance.OnGameOverTriggered -= HandleGameOverTriggered;
                GameManager.Instance.OnVictoryTriggered -= HandleVictoryTriggered;
            }

            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.OnPhaseChanged -= HandleTurnChanged;
                TurnManager.Instance.OnTurnStarted -= HandleTurnNumberChanged;
            }

            if (QuestJournalManager.Instance != null)
            {
                QuestJournalManager.Instance.OnJournalUpdated -= HandleJournalUpdated;
            }
        }

        private void BindPlayerEvents()
        {
            PlayerStats stats = FindAnyObjectByType<PlayerStats>();
            if (boundPlayerStats != stats)
            {
                if (boundPlayerStats != null)
                    boundPlayerStats.OnStatsChanged -= HandleStatsChanged;

                boundPlayerStats = stats;
                if (boundPlayerStats != null)
                    boundPlayerStats.OnStatsChanged += HandleStatsChanged;
            }

            PlayerRoomTracker tracker = FindAnyObjectByType<PlayerRoomTracker>();
            if (boundRoomTracker != tracker)
            {
                if (boundRoomTracker != null)
                {
                    boundRoomTracker.OnRoomChanged -= HandleRoomChanged;
                    boundRoomTracker.OnSpeedChanged -= HandleSpeedPointsChanged;
                }

                boundRoomTracker = tracker;
                if (boundRoomTracker != null)
                {
                    boundRoomTracker.OnRoomChanged += HandleRoomChanged;
                    boundRoomTracker.OnSpeedChanged += HandleSpeedPointsChanged;
                }
            }

            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            if (boundPlacementManager != rpm)
            {
                if (boundPlacementManager != null)
                    boundPlacementManager.OnRoomPlaced -= HandleRoomPlaced;
                boundPlacementManager = rpm;
                if (boundPlacementManager != null)
                    boundPlacementManager.OnRoomPlaced += HandleRoomPlaced;
            }

            MansionGraph graph = MansionGraph.Instance;
            if (boundGraph != graph)
            {
                if (boundGraph != null)
                    boundGraph.OnGraphChanged -= HandleGraphChanged;
                boundGraph = graph;
                if (boundGraph != null)
                    boundGraph.OnGraphChanged += HandleGraphChanged;
            }

            BindActiveBossEvents();
        }

        private void BindActiveBossEvents()
        {
            MonsterStats boss = HauntSpawnManager.Instance != null ? HauntSpawnManager.Instance.SpawnedBoss : null;
            if (boss == null)
            {
                foreach (var m in FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude))
                {
                    if (m != null && (m.Type == MonsterType.Ghost || m.Type == MonsterType.Maniac))
                    {
                        boss = m;
                        break;
                    }
                }
            }

            if (boundBoss != boss)
            {
                if (boundBoss != null)
                {
                    boundBoss.OnSoulPowerChanged -= HandleSoulPowerChanged;
                    boundBoss.OnRoomChanged -= HandleBossRoomChanged;
                }

                boundBoss = boss;
                if (boundBoss != null)
                {
                    if (boundBoss.Type == MonsterType.Ghost)
                        boundBoss.OnSoulPowerChanged += HandleSoulPowerChanged;
                    boundBoss.OnRoomChanged += HandleBossRoomChanged;
                }
            }
        }

        private void UnbindPlayerEvents()
        {
            if (boundPlayerStats != null)
            {
                boundPlayerStats.OnStatsChanged -= HandleStatsChanged;
                boundPlayerStats = null;
            }

            if (boundRoomTracker != null)
            {
                boundRoomTracker.OnRoomChanged -= HandleRoomChanged;
                boundRoomTracker.OnSpeedChanged -= HandleSpeedPointsChanged;
                boundRoomTracker = null;
            }

            if (boundPlacementManager != null)
            {
                boundPlacementManager.OnRoomPlaced -= HandleRoomPlaced;
                boundPlacementManager = null;
            }

            if (boundGraph != null)
            {
                boundGraph.OnGraphChanged -= HandleGraphChanged;
                boundGraph = null;
            }

            if (boundBoss != null)
            {
                boundBoss.OnSoulPowerChanged -= HandleSoulPowerChanged;
                boundBoss.OnRoomChanged -= HandleBossRoomChanged;
                boundBoss = null;
            }
        }

        private void HandleSoulPowerChanged(int newPower) => UpdateStatsUI();
        private void HandleStatsChanged(int might, int sanity, int speed) => RefreshAllUI();
        private void HandleInventoryChanged()
        {
            RefreshAllUI();
            if (questBookView != null && questBookView.IsShowing)
                questBookView.RefreshCurrentPages();
        }
        private void HandleAmmoChanged(int ammo) => RefreshAllUI();
        private void HandleJournalUpdated()
        {
            if (questBookView != null && questBookView.IsShowing)
                questBookView.RefreshCurrentPages();
        }

        private void HandleGraphChanged()
        {
            if (minimapView != null)
                minimapView.RefreshMinimap();
            if (bossProximityView != null)
                bossProximityView.RefreshIndicator();
        }

        private void HandleRoomPlaced(RoomDefinition def, RoomPiece piece)
        {
            if (def == null)
                return;

            int placed = boundPlacementManager != null ? boundPlacementManager.PlacedRoomsCount : 1;
            int maxRooms = boundPlacementManager != null ? boundPlacementManager.MaxTotalRooms : 11;

            string loreLine = ResolveRoomLoreDescription(def.roomName);
            if (string.IsNullOrWhiteSpace(loreLine))
                loreLine = def.description;

            // Avoid overlapping LoreToastPanel with RoomDiscoveryDialogueView at bottom-center:
            // Discovery Dialogue already presents the room's name & atmospheric line upon placement.
            loreToastTimer = 0f;
            if (hudView != null) hudView.HideLoreToast();
            string placedNormKey = NormalizeRoomKey(def.roomName);
            if (!string.IsNullOrEmpty(placedNormKey))
                visitedLoreRooms.Add(placedNormKey);

            if (roomDiscoveryDialogueView != null)
            {
                roomDiscoveryDialogueView.ShowRoomDiscovered(def.roomName, loreLine, placed, maxRooms);
            }

            if (minimapView != null)
                minimapView.RefreshMinimap();

            if (questBookView != null && questBookView.IsShowing)
                questBookView.RefreshCurrentPages();
        }

        private void HandleBossRoomChanged(RoomZone prev, RoomZone next)
        {
            if (bossProximityView != null)
                bossProximityView.RefreshIndicator();
            if (minimapView != null)
                minimapView.RefreshMinimap();
        }

        private void HandleRoomChanged(RoomZone prev, RoomZone next)
        {
            UpdateHeaderUI();
            if (next != null)
            {
                TryShowFirstVisitRoomLore(next.roomName);
            }
            if (bossProximityView != null)
                bossProximityView.RefreshIndicator();
            if (minimapView != null)
                minimapView.RefreshMinimap();
        }

        // =========================================================
        // PUBLIC API FOR OVERHAUL MODALS
        // =========================================================

        public void ShowOrDeferPlayerTurnMovementRoll(
            string title,
            string subtitle,
            int[] rolls,
            int total,
            string outcomeSummary,
            float autoDismissSeconds = 1.6f)
        {
            DeferredSingleRoll roll = new DeferredSingleRoll
            {
                hasPending = false,
                title = title,
                subtitle = subtitle,
                rolls = rolls,
                total = total,
                outcomeSummary = outcomeSummary,
                autoDismissSeconds = autoDismissSeconds
            };

            if (ModalInputLock.IsModalOpen(ModalInputLock.QuestBook))
            {
                // Keep pending until player closes the Quest Book!
                roll.hasPending = true;
                pendingTurnMovementRoll = roll;
                return;
            }

            // Store without hasPending; HandleHauntTriggered marks it pending if it immediately interrupts Turn 1 tray
            pendingTurnMovementRoll = roll;
            ShowSingleRollDiceTray(title, subtitle, rolls, total, outcomeSummary, autoDismissSeconds);
        }

        private void HandleQuestBookClosed()
        {
            if (!pendingTurnMovementRoll.hasPending)
                return;

            DeferredSingleRoll roll = pendingTurnMovementRoll;
            pendingTurnMovementRoll = default;

            if (Application.isPlaying &&
                !ModalInputLock.IsAnyModalOpen &&
                GameManager.Instance != null && GameManager.Instance.CurrentPhase == GamePhase.Haunt &&
                TurnManager.Instance != null && TurnManager.Instance.CurrentPhase == TurnPhase.PlayerTurn)
            {
                ShowSingleRollDiceTray(
                    roll.title,
                    roll.subtitle,
                    roll.rolls,
                    roll.total,
                    roll.outcomeSummary,
                    roll.autoDismissSeconds);
            }
        }

        public void ShowSingleRollDiceTray(
            string title,
            string subtitle,
            int[] rolls,
            int total,
            string outcomeSummary,
            float autoDismissSeconds = 0f,
            Action onFinished = null,
            bool interactivePlayerThrow = true)
        {
            EnsureUIViews();
            if (diceTrayView != null)
            {
                diceTrayView.ShowSingleRoll(
                    title, subtitle, rolls, total, outcomeSummary,
                    autoDismissSeconds, onFinished, interactivePlayerThrow);
            }
            else
            {
                ShowBanner($"{title}: {outcomeSummary}", 3.5f);
                onFinished?.Invoke();
            }
        }

        public void ShowRoomEventLetter(RoomEventDefinition def, int diceCount, Action onRollConfirmed)
        {
            EnsureUIViews();
            if (eventLetterView != null)
            {
                eventLetterView.Show(def, diceCount, onRollConfirmed);
            }
            else
            {
                onRollConfirmed?.Invoke();
            }
        }

        public void ShowRangedShootPrompt(MonsterStats boss, int roomDistance, Action onConfirmShoot, Action onDismiss)
        {
            EnsureUIViews();
            if (rangedShootPromptView != null)
            {
                rangedShootPromptView.Show(boss, roomDistance, onConfirmShoot, onDismiss);
            }
            else
            {
                onDismiss?.Invoke();
            }
        }

        public bool TryShowFirstVisitRoomLore(string roomName)
        {
            if (string.IsNullOrWhiteSpace(roomName))
                return false;

            string normalized = NormalizeRoomKey(roomName);
            if (visitedLoreRooms.Contains(normalized))
                return false;

            string desc = ResolveRoomLoreDescription(roomName);
            if (string.IsNullOrEmpty(desc))
                return false;

            visitedLoreRooms.Add(normalized);
            string vnTitle = VietnameseLocalization.GetRoomDisplayName(roomName).ToUpperInvariant();
            ShowLoreToast(vnTitle, desc, 4.2f);
            return true;
        }

        public void SetRoomLoreCatalog(RoomDataSO[] catalog)
        {
            roomLoreCatalog = catalog;
        }

        public string ResolveRoomLoreDescription(string roomName)
        {
            if (string.IsNullOrWhiteSpace(roomName))
                return "";

            string targetKey = NormalizeRoomKey(roomName);
            if (roomLoreCatalog != null)
            {
                foreach (RoomDataSO data in roomLoreCatalog)
                {
                    if (data == null || string.IsNullOrWhiteSpace(data.roomName))
                        continue;

                    if (NormalizeRoomKey(data.roomName) == targetKey && !string.IsNullOrWhiteSpace(data.description))
                        return data.description;
                }
            }

#if UNITY_EDITOR
            string[] guids = UnityEditor.AssetDatabase.FindAssets("t:RoomDataSO", new[] { "Assets/_Game/Data/Rooms" });
            foreach (string guid in guids)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                RoomDataSO data = UnityEditor.AssetDatabase.LoadAssetAtPath<RoomDataSO>(path);
                if (data != null && !string.IsNullOrWhiteSpace(data.roomName) &&
                    NormalizeRoomKey(data.roomName) == targetKey && !string.IsNullOrWhiteSpace(data.description))
                {
                    return data.description;
                }
            }
#endif
            return "";
        }

        private static string NormalizeRoomKey(string name)
        {
            return VietnameseLocalization.NormalizeRoomKey(name);
        }

        private void HandleSpeedPointsChanged(int points) => UpdateStatsUI();
        private void HandleTurnChanged(TurnPhase phase) => UpdateHeaderUI();
        private void HandleTurnNumberChanged(int turn) => UpdateHeaderUI();

        private void HandleHauntTriggered(ScenarioType scenario)
        {
            BindActiveBossEvents();
            string scenVn = VietnameseLocalization.GetScenarioDisplayName(scenario);
            ShowBanner($"ÁM ẢNH BÙNG PHÁT!\nKịch bản: {scenVn}\nHãy sống sót và hoàn thành nhiệm vụ!", 5.5f);
            UpdateHeaderUI();
            UpdateStatsUI();

            if (bossProximityView != null)
                bossProximityView.RefreshIndicator();
            if (minimapView != null)
                minimapView.RefreshMinimap();

            // Auto-open Quest Book once on Haunt transition with page-turning flip to new Boss scenario quest!
            // Any Turn 1 Player Movement dice tray opened just before OnHauntTriggered remains saved in
            // pendingTurnMovementRoll and plays immediately after the player closes the Quest Book.
            if (Application.isPlaying && !hasAutoOpenedHauntQuest && questBookView != null)
            {
                hasAutoOpenedHauntQuest = true;
                if (diceTrayView != null && diceTrayView.IsShowing && !string.IsNullOrEmpty(pendingTurnMovementRoll.title))
                {
                    pendingTurnMovementRoll.hasPending = true;
                }
                if (diceTrayView != null) diceTrayView.Hide(invokePendingCallback: false);
                questBookView.Show(QuestBookTab.MainQuest, animateFlip: true);
            }
        }

        private void HandleScenarioClueRevealed(string clue)
        {
            ShowBanner(clue, 6.5f);
            QuestJournalManager.Instance?.RecordLibraryClue(clue);
        }

        private bool ShouldDeferEndRevealForCombat()
        {
            if (!Application.isPlaying)
                return false;

            if (DiceCombatSystem.Instance != null && DiceCombatSystem.Instance.IsExecutingPlayModeDuel)
                return true;

            if (deferEndModalForCombatBeat)
                return true;

            if (diceTrayView != null && diceTrayView.IsShowing)
                return true;

            if (CombatFeedbackController.Instance != null && CombatFeedbackController.Instance.IsPlayingBeat)
                return true;

            return false;
        }

        private void HandleGameOverTriggered(string msg)
        {
            pendingTurnMovementRoll = default;
            gameOverReason = msg;

            if (ShouldDeferEndRevealForCombat())
            {
                pendingGameOverRevealAfterCombat = true;
                return;
            }

            RevealGameOverOverlayNow();
        }

        private void RevealGameOverOverlayNow()
        {
            pendingGameOverRevealAfterCombat = false;
            CloseAllInteractiveModals();
            if (pauseMenuView != null) pauseMenuView.Close();
            if (bossProximityView != null) bossProximityView.HideAll();

            // STRICT RULE: On Game Over (Loss), NEVER show Boss Victory artwork panels!
            if (victoryBossModalView != null) victoryBossModalView.HideAll();

            if (Application.isPlaying)
            {
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_GameOver_Sting);
            }

            if (gameOverPanel != null) gameOverPanel.SetActive(true);
            if (hudView != null)
            {
                bool hasSetpoint = GameManager.Instance != null && GameManager.Instance.HasSetpoint;
                hudView.ShowGameOver(true, gameOverReason, hasSetpoint);
            }
        }

        private void HandleGamePhaseChanged(GamePhase phase)
        {
            if (phase == GamePhase.Exploration || phase == GamePhase.Haunt)
            {
                showDuelResult = false;
                duelResultTimer = 0f;
                if (diceDuelModalView != null) diceDuelModalView.Hide();
                if (diceTrayView != null) diceTrayView.Hide(invokePendingCallback: false);
                if (rangedShootPromptView != null) rangedShootPromptView.HideSilently();
            }

            if (phase != GamePhase.GameOver)
            {
                if (gameOverPanel != null) gameOverPanel.SetActive(false);
                if (hudView != null) hudView.ShowGameOver(false);
            }

            if (phase != GamePhase.Victory)
            {
                if (victoryRevealCoroutine != null)
                {
                    StopCoroutine(victoryRevealCoroutine);
                    victoryRevealCoroutine = null;
                }
                victoryOverlayReady = false;
                if (victoryPanel != null) victoryPanel.SetActive(false);
                if (hudView != null) hudView.ShowVictory(false);
                if (victoryBossModalView != null) victoryBossModalView.HideAll();
            }

            if (phase == GamePhase.Haunt)
            {
                BindActiveBossEvents();
                if (bossProximityView != null) bossProximityView.RefreshIndicator();
            }
            else if (bossProximityView != null)
            {
                bossProximityView.HideAll();
            }

            UpdateHeaderUI();
        }

        private void HandleVictoryTriggered(string msg)
        {
            pendingTurnMovementRoll = default;
            if (!string.IsNullOrEmpty(msg))
            {
                victoryReason = msg;
            }

            if (ShouldDeferEndRevealForCombat())
            {
                pendingVictoryRevealAfterCombat = true;
                return;
            }

            CloseAllInteractiveModals();
            if (pauseMenuView != null) pauseMenuView.Close();
            if (bossProximityView != null) bossProximityView.HideAll();

            float delay = GameManager.Instance != null ? GameManager.Instance.VictoryUiDelaySeconds : 0f;

            if (victoryRevealCoroutine != null)
            {
                StopCoroutine(victoryRevealCoroutine);
                victoryRevealCoroutine = null;
            }

            if (delay > 0f && Application.isPlaying && gameObject.activeInHierarchy)
            {
                victoryOverlayReady = false;
                if (!string.IsNullOrEmpty(victoryReason))
                {
                    ShowBanner(victoryReason, Mathf.Max(4.5f, delay + 2.5f));
                }
                victoryRevealCoroutine = StartCoroutine(RevealVictoryOverlayAfterDelay(delay));
            }
            else
            {
                RevealVictoryOverlayNow();
            }
        }

        private IEnumerator RevealVictoryOverlayAfterDelay(float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            victoryRevealCoroutine = null;
            if (GameManager.Instance != null && GameManager.Instance.CurrentPhase == GamePhase.Victory)
            {
                RevealVictoryOverlayNow();
            }
        }

        private void RevealVictoryOverlayNow()
        {
            pendingVictoryRevealAfterCombat = false;
            victoryOverlayReady = true;
            ScenarioType activeScenario = ResolveVictoryScenario();

            if (Application.isPlaying)
            {
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Victory_Sting);
            }

            if (victoryBossModalView != null)
            {
                if (hudView != null) hudView.ShowVictory(false);
                if (victoryPanel != null) victoryPanel.SetActive(false);
                victoryBossModalView.ShowForScenario(activeScenario, victoryReason);
            }
            else
            {
                if (victoryPanel != null) victoryPanel.SetActive(true);
                if (hudView != null) hudView.ShowVictory(true, victoryReason);
            }
        }

        private ScenarioType ResolveVictoryScenario()
        {
            if (ScenarioManager.Instance != null && ScenarioManager.Instance.ActiveScenario != ScenarioType.None)
                return ScenarioManager.Instance.ActiveScenario;

            if (HauntSpawnManager.Instance != null && HauntSpawnManager.Instance.SpawnedBoss != null)
            {
                return HauntSpawnManager.Instance.SpawnedBoss.Type == MonsterType.Ghost
                    ? ScenarioType.Ghost
                    : ScenarioType.Maniac;
            }

            if (!string.IsNullOrEmpty(victoryReason) &&
                (victoryReason.IndexOf("Ác Linh", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 victoryReason.IndexOf("Phòng Gương", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 victoryReason.IndexOf("Ghost", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return ScenarioType.Ghost;
            }

            return ScenarioType.Maniac;
        }

        private void Update()
        {
            if (bannerTimer > 0f)
            {
                bannerTimer -= Time.deltaTime;
                if (bannerTimer <= 0f)
                {
                    lastBannerMessage = "";
                    if (hudView != null) hudView.SetBanner("");
                }
            }

            if (loreToastTimer > 0f)
            {
                loreToastTimer -= Time.deltaTime;
                if (loreToastTimer <= 0f)
                {
                    lastLoreToastTitle = "";
                    lastLoreToastBody = "";
                    if (hudView != null) hudView.HideLoreToast();
                }
                else if (hudView != null)
                {
                    float elapsed = loreToastDuration - loreToastTimer;
                    float fadeIn = Mathf.Clamp01(elapsed / 0.30f);
                    float fadeOut = Mathf.Clamp01(loreToastTimer / 0.55f);
                    float alpha = Mathf.Min(fadeIn, fadeOut);
                    hudView.SetLoreToast(lastLoreToastTitle, lastLoreToastBody, alpha);
                }
            }

            if (duelResultTimer > 0f)
            {
                duelResultTimer -= Time.deltaTime;
                if (duelResultTimer <= 0f)
                {
                    showDuelResult = false;
                    if (diceDuelModalView != null) diceDuelModalView.Hide();
                }
            }
        }

        public void ShowBanner(string message, float duration = 4.5f)
        {
            lastBannerMessage = message;
            bannerTimer = duration;
            if (hudView != null)
            {
                hudView.SetBanner(message);
            }
        }

        public void ShowLoreToast(string title, string body, float duration = 4.2f)
        {
            // Keep bottom-center clean: never overlap RoomDiscoveryDialogueView with LoreToastPanel
            if (roomDiscoveryDialogueView != null && roomDiscoveryDialogueView.IsShowing)
            {
                roomDiscoveryDialogueView.Hide();
            }

            lastLoreToastTitle = title ?? "";
            lastLoreToastBody = body ?? "";
            loreToastDuration = Mathf.Max(1.0f, duration);
            loreToastTimer = loreToastDuration;
            if (hudView != null)
            {
                hudView.SetLoreToast(lastLoreToastTitle, lastLoreToastBody, 1f);
            }
        }

        private void HandleDuelCompleted(DuelResult result) // Xử lý hiển thị kết quả và thông báo sau khi kết thúc một pha giao chiến.
        {
            lastDuelResult = result; // Lưu kết quả trận đấu vừa diễn ra để giao diện có thể vẽ lại.
            showDuelResult = true; // Bật cờ cho phép hiển thị bảng tóm tắt kết quả giao chiến.
            duelResultTimer = 4.0f; // Đặt thời gian đếm ngược hiển thị thông báo kết quả là 4 giây.

            bool lethalOutcome = result.monsterDefeated || result.playerDefeated; // Kiểm tra xem trận giao chiến vừa rồi có làm quái hoặc người chơi gục không.
            bool gameEnded = GameManager.Instance != null && // Bắt đầu kiểm tra xem ván chơi đã kết thúc hẳn hay chưa.
                             (GameManager.Instance.CurrentPhase == GamePhase.GameOver || // Kiểm tra trạng thái hiện tại của game có phải là Thua cuộc (GameOver) không.
                              GameManager.Instance.CurrentPhase == GamePhase.Victory); // Hoặc trạng thái game đã chuyển sang Chiến thắng (Victory) hay chưa.

            if (!gameEnded || lethalOutcome) // Chỉ hiện banner kết quả nếu game chưa kết thúc hoặc có bên bị hạ gục.
            {
                ShowBanner(result.message, 4.0f); // Hiện thanh banner thông báo diễn biến trận đấu lên màn hình trong 4 giây.
            }

            // 2-Beat Combat Flow:
            // Beat 1: Show 3/4 Isometric Dice Tray (even on lethal kills so final roll is never cut off!)
            // Beat 2: When Dice Tray closes, run Action Beat on the map (bullet tracer/slash/knockback/dissolve), then reveal Victory/Game Over if lethal!
            if (diceTrayView != null && Application.isPlaying && (!gameEnded || lethalOutcome))
            {
                deferEndModalForCombatBeat = lethalOutcome;
                float autoDismiss = (result.isAmbush || lethalOutcome) ? 1.45f : 0f;
                diceTrayView.ShowDuelRoll(
                    result,
                    autoDismissSeconds: autoDismiss,
                    onFinished: () => OnDuelTrayClosedPlayActionBeat(result),
                    interactivePlayerThrow: true);
                return;
            }

            if (!gameEnded && diceDuelModalView != null && (!Application.isPlaying || diceTrayView == null))
            {
                diceDuelModalView.ShowDuel(result);
            }
        }

        private void OnDuelTrayClosedPlayActionBeat(DuelResult result)
        {
            if (CombatFeedbackController.Instance != null && Application.isPlaying)
            {
                CombatFeedbackController.Instance.PlayDuelActionBeat(result, () => FinishDuelPresentation(result));
            }
            else
            {
                FinishDuelPresentation(result);
            }
        }

        private void FinishDuelPresentation(DuelResult result)
        {
            deferEndModalForCombatBeat = false;
            GamePhase curPhase = GameManager.Instance != null ? GameManager.Instance.CurrentPhase : GamePhase.Exploration;

            if (pendingVictoryRevealAfterCombat || (curPhase == GamePhase.Victory && !victoryOverlayReady))
            {
                CloseAllInteractiveModals();
                if (pauseMenuView != null) pauseMenuView.Close();
                if (bossProximityView != null) bossProximityView.HideAll();
                RevealVictoryOverlayNow();
            }
            else if (pendingGameOverRevealAfterCombat || curPhase == GamePhase.GameOver)
            {
                RevealGameOverOverlayNow();
            }
        }

        public void RefreshAllUI()
        {
            UpdateHeaderUI();
            UpdateStatsUI();
            UpdateInventoryUI();
            if (minimapView != null) minimapView.RefreshMinimap();
            if (bossProximityView != null) bossProximityView.RefreshIndicator();
        }

        public void UpdateHeaderUI()
        {
            PlayerRoomTracker tracker = boundRoomTracker != null ? boundRoomTracker : FindAnyObjectByType<PlayerRoomTracker>();
            GameManager gm = GameManager.Instance;
            TurnManager tm = TurnManager.Instance;

            string currentRoomKey = tracker != null && tracker.CurrentRoom != null ? tracker.CurrentRoom.roomName : "Foyer";
            string phaseVn = gm != null ? VietnameseLocalization.GetGamePhaseDisplayName(gm.CurrentPhase) : "Khám Phá";
            string turnInfo = tm != null && gm != null && gm.CurrentPhase == GamePhase.Haunt
                ? $"Lượt {tm.TurnNumber} ({VietnameseLocalization.GetTurnPhaseDisplayName(tm.CurrentPhase)}) [Space: Qua Lượt | Tab: Sổ | M: Map]"
                : "WASD: Đi | E: Tương tác | R: Xoay | Tab: Sổ | M: Map";

            if (turnText != null)
            {
                turnText.text = $"{phaseVn} | {turnInfo}";
            }

            if (hudView != null)
            {
                hudView.RefreshHeader(currentRoomKey, $"{phaseVn}  |  {turnInfo}");
            }
        }

        public void UpdateStatsUI()
        {
            PlayerStats stats = boundPlayerStats != null ? boundPlayerStats : FindAnyObjectByType<PlayerStats>();
            PlayerRoomTracker tracker = boundRoomTracker != null ? boundRoomTracker : FindAnyObjectByType<PlayerRoomTracker>();
            InventoryManager inv = InventoryManager.Instance;

            if (statsText != null && stats != null)
            {
                statsText.text = $"SỨC MẠNH: {stats.Might} | TINH THẦN: {stats.Sanity} | TỐC ĐỘ: {stats.GetEffectiveSpeed(inv)}";
            }

            if (speedText != null && tracker != null)
            {
                speedText.text = $"TỐC ĐỘ: {tracker.SpeedPoints}";
            }

            if (hudView != null)
            {
                hudView.RefreshStats(stats, tracker, inv);

                var boss = HauntSpawnManager.Instance != null ? HauntSpawnManager.Instance.SpawnedBoss : null;
                if (boss == null)
                {
                    foreach (var m in FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude))
                    {
                        if (m != null && m.Type == MonsterType.Ghost)
                        {
                            boss = m;
                            break;
                        }
                    }
                }

                if (boss != null && boss.Type == MonsterType.Ghost)
                {
                    if (boundBoss != boss)
                    {
                        if (boundBoss != null)
                        {
                            boundBoss.OnSoulPowerChanged -= HandleSoulPowerChanged;
                            boundBoss.OnRoomChanged -= HandleBossRoomChanged;
                        }
                        boundBoss = boss;
                        boundBoss.OnSoulPowerChanged += HandleSoulPowerChanged;
                        boundBoss.OnRoomChanged += HandleBossRoomChanged;
                    }

                    hudView.RefreshGhostSoulPower(boss.SoulPower, 5);
                }
                else
                {
                    hudView.SetGhostSoulPowerVisible(false);
                }
            }
        }

        public void UpdateInventoryUI()
        {
            InventoryManager inv = InventoryManager.Instance;
            if (inventoryText != null && inv != null)
            {
                string ammoLabel = inv.HasGun ? "VÔ HẠN" : "0";
                inventoryText.text = $"VẬT PHẨM: {inv.ItemCount} | ĐẠN: {ammoLabel}";
            }

            if (hudView != null)
            {
                hudView.RefreshInventory(inv);
            }
        }

        // =========================================================
        // ONGUI FALLBACK RUNTIME HUD (USED WHEN CANVAS PREFABS ARE NOT IN SCENE)
        // =========================================================

        private void OnGUI()
        {
            PlayerStats stats = boundPlayerStats != null ? boundPlayerStats : FindAnyObjectByType<PlayerStats>();
            PlayerRoomTracker tracker = boundRoomTracker != null ? boundRoomTracker : FindAnyObjectByType<PlayerRoomTracker>();
            InventoryManager inv = InventoryManager.Instance;
            GameManager gm = GameManager.Instance;
            TurnManager tm = TurnManager.Instance;

            GUIStyle smallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                normal = { textColor = Color.cyan }
            };

            if (hudView == null)
            {
                MonsterStats ghostBoss = boundBoss != null && boundBoss.Type == MonsterType.Ghost
                    ? boundBoss
                    : (HauntSpawnManager.Instance != null && HauntSpawnManager.Instance.SpawnedBoss != null && HauntSpawnManager.Instance.SpawnedBoss.Type == MonsterType.Ghost
                        ? HauntSpawnManager.Instance.SpawnedBoss
                        : null);

                int boxHeight = (ghostBoss != null) ? 128 : 105;

                GUI.Box(new Rect(10, 10, 500, boxHeight), "");

                GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = Color.yellow }
                };

                GUIStyle statStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = Color.white }
                };

                string currentRoomName = tracker != null && tracker.CurrentRoom != null
                    ? VietnameseLocalization.GetRoomDisplayName(tracker.CurrentRoom.roomName)
                    : "Sảnh Chính";
                GUI.Label(new Rect(20, 14, 480, 24), $"DINH THỰ MA ÁM  |  Phòng: [{currentRoomName}]", titleStyle);

                if (stats != null)
                {
                    GUI.Label(new Rect(20, 38, 480, 22),
                        $"Sức Mạnh: {stats.Might}   Tinh Thần: {stats.Sanity}   Tốc Độ: {stats.GetEffectiveSpeed(inv)}   |   Bước còn: {(tracker != null ? tracker.SpeedPoints : 0)}",
                        statStyle);
                }

                int itemsCount = inv != null ? inv.ItemCount : 0;
                bool hasGun = inv != null && inv.HasGun;
                bool hasArmor = inv != null && inv.HasArmor;
                bool hasShoes = inv != null && inv.HasShoes;

                GUI.Label(new Rect(20, 60, 480, 22),
                    $"Túi đồ: {itemsCount} món | Súng: {(hasGun ? "ĐẠN: VÔ HẠN" : "Không")} | Giáp: {(hasArmor ? "Có" : "Không")} | Giày: {(hasShoes ? "+1 TĐ" : "Không")}",
                    smallStyle);

                string phaseText = gm != null ? VietnameseLocalization.GetGamePhaseDisplayName(gm.CurrentPhase) : "Khám Phá";
                string turnInfo = tm != null && gm != null && gm.CurrentPhase == GamePhase.Haunt
                    ? $"Lượt {tm.TurnNumber} ({VietnameseLocalization.GetTurnPhaseDisplayName(tm.CurrentPhase)}) [Space: Qua Lượt]"
                    : "WASD: Đi | E: Tương tác | R: Xoay | Tab: Sổ | M: Map";

                GUI.Label(new Rect(20, 82, 480, 22), $"Giai đoạn: {phaseText} | {turnInfo}", smallStyle);

                if (ghostBoss != null)
                {
                    int sp = Mathf.Clamp(ghostBoss.SoulPower, 0, 5);
                    GUIStyle ghostStyle = new GUIStyle(GUI.skin.label)
                    {
                        fontSize = 11,
                        fontStyle = FontStyle.Bold,
                        normal = { textColor = new Color(0.25f, 0.95f, 1f) }
                    };
                    GUI.Label(new Rect(20, 104, 480, 20), $"Sức Mạnh Linh Hồn Ác Linh: ({sp}/5)", ghostStyle);
                }

                if (!string.IsNullOrEmpty(lastBannerMessage))
                {
                    GUIStyle bannerStyle = new GUIStyle(GUI.skin.box)
                    {
                        fontSize = 14,
                        fontStyle = FontStyle.Bold,
                        alignment = TextAnchor.MiddleCenter,
                        normal = { textColor = Color.yellow }
                    };
                    GUI.Box(new Rect(Screen.width * 0.5f - 250, 120, 500, 70), lastBannerMessage, bannerStyle);
                }
            }

            if (diceDuelModalView == null && diceTrayView == null && showDuelResult)
            {
                GUIStyle duelBoxStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 13,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = lastDuelResult.isPlayerWinner ? Color.green : Color.red }
                };
                string duelHeader = lastDuelResult.isPlayerWinner ? "=== THẮNG GIAO TRANH ===" : (lastDuelResult.isTie ? "=== HÒA XÚC XẮC ===" : "=== THUA GIAO TRANH ===");
                GUI.Box(new Rect(Screen.width * 0.5f - 200, Screen.height * 0.5f - 60, 400, 100),
                    $"{duelHeader}\nBạn: {lastDuelResult.playerRoll}  vs  Quái: {lastDuelResult.monsterRoll}\nChênh lệch: {lastDuelResult.delta} | Sát thương: {lastDuelResult.damage}\n{(lastDuelResult.monsterStunned ? "QUÁI BỊ CHOÁNG TRONG NGÕ CỤT!" : "")}",
                    duelBoxStyle);
            }

            if (hudView == null && gm != null && gm.CurrentPhase == GamePhase.GameOver)
            {
                GUI.Box(new Rect(Screen.width * 0.5f - 200, Screen.height * 0.5f - 110, 400, 220), "");

                GUIStyle goTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 20,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = Color.red }
                };

                GUI.Label(new Rect(Screen.width * 0.5f - 190, Screen.height * 0.5f - 95, 380, 30), "BẠN ĐÃ THẤT BẠI", goTitleStyle);
                GUI.Label(new Rect(Screen.width * 0.5f - 180, Screen.height * 0.5f - 60, 360, 50), gameOverReason, smallStyle);

                if (gm.HasSetpoint)
                {
                    if (GUI.Button(new Rect(Screen.width * 0.5f - 120, Screen.height * 0.5f, 240, 38), "Hồi Sinh Tại Điểm Lưu"))
                    {
                        gm.RestoreSetpointSnapshot();
                    }
                }

                if (GUI.Button(new Rect(Screen.width * 0.5f - 120, Screen.height * 0.5f + 48, 240, 38), "Chơi Lại Từ Đầu"))
                {
                    gm.RestartGame();
                }

                if (GUI.Button(new Rect(Screen.width * 0.5f - 120, Screen.height * 0.5f + 92, 240, 34), "Về Màn Hình Chính"))
                {
                    gm.ReturnToMainMenu();
                }
            }

            if (hudView == null && gm != null && gm.CurrentPhase == GamePhase.Victory && victoryOverlayReady)
            {
                GUI.Box(new Rect(Screen.width * 0.5f - 200, Screen.height * 0.5f - 90, 400, 215), "");

                GUIStyle vicTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 20,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = Color.green }
                };

                GUI.Label(new Rect(Screen.width * 0.5f - 190, Screen.height * 0.5f - 75, 380, 30), "CHIẾN THẮNG!", vicTitleStyle);
                GUI.Label(new Rect(Screen.width * 0.5f - 180, Screen.height * 0.5f - 40, 360, 45), victoryReason, smallStyle);

                if (GUI.Button(new Rect(Screen.width * 0.5f - 120, Screen.height * 0.5f + 15, 240, 38), "Chơi Lại"))
                {
                    gm.RestartGame();
                }

                if (GUI.Button(new Rect(Screen.width * 0.5f - 120, Screen.height * 0.5f + 60, 240, 34), "Về Màn Hình Chính"))
                {
                    gm.ReturnToMainMenu();
                }
            }
        }
    }
}
