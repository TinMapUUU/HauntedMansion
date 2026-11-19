using System.Collections;
using UnityEngine;
using TMPro;
using HauntedMansion.Combat;
using HauntedMansion.Core;
using HauntedMansion.Dice;
using HauntedMansion.Enemy;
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

        private string lastBannerMessage = "";
        private float bannerTimer = 0f;
        private DuelResult lastDuelResult;
        private bool showDuelResult = false;
        private float duelResultTimer = 0f;
        private string gameOverReason = "";
        private string victoryReason = "";
        private bool victoryOverlayReady = false;
        private Coroutine victoryRevealCoroutine;
        private bool managersSubscribed = false;
        private PlayerStats boundPlayerStats = null;
        private PlayerRoomTracker boundRoomTracker = null;
        private MonsterStats boundGhostBoss = null;
        private HUDCanvasView wiredHudButtons = null;

        public HUDCanvasView HudView => hudView;
        public DiceDuelModalView DuelModalView => diceDuelModalView;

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

            if (GameManager.Instance != null && GameManager.Instance.CurrentPhase == GamePhase.Victory)
            {
                HandleVictoryTriggered(victoryReason);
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
            showDuelResult = false;
            duelResultTimer = 0f;
            gameOverReason = "";
            victoryReason = "";
            victoryOverlayReady = false;

            EnsureUIViews();

            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(false);
            if (hudView != null)
            {
                hudView.SetBanner("");
                hudView.ShowGameOver(false);
                hudView.ShowVictory(false);
            }
            if (diceDuelModalView != null)
            {
                diceDuelModalView.Hide();
            }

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
        }

        private void OnRespawnClicked()
        {
            GameManager.Instance?.RestoreSetpointSnapshot();
        }

        private void OnRestartClicked()
        {
            GameManager.Instance?.RestartGame();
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

            MonsterStats boss = HauntedMansion.Scenario.HauntSpawnManager.Instance != null ? HauntedMansion.Scenario.HauntSpawnManager.Instance.SpawnedBoss : null;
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

            if (boundGhostBoss != boss)
            {
                if (boundGhostBoss != null)
                    boundGhostBoss.OnSoulPowerChanged -= HandleSoulPowerChanged;

                boundGhostBoss = boss;
                if (boundGhostBoss != null && boundGhostBoss.Type == MonsterType.Ghost)
                    boundGhostBoss.OnSoulPowerChanged += HandleSoulPowerChanged;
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

            if (boundGhostBoss != null)
            {
                boundGhostBoss.OnSoulPowerChanged -= HandleSoulPowerChanged;
                boundGhostBoss = null;
            }
        }

        private void HandleSoulPowerChanged(int newPower) => UpdateStatsUI();

        private void HandleStatsChanged(int might, int sanity, int speed) => RefreshAllUI();
        private void HandleInventoryChanged() => RefreshAllUI();
        private void HandleAmmoChanged(int ammo) => RefreshAllUI();
        private void HandleRoomChanged(RoomZone prev, RoomZone next) => UpdateHeaderUI();
        private void HandleSpeedPointsChanged(int points) => UpdateStatsUI();
        private void HandleTurnChanged(TurnPhase phase) => UpdateHeaderUI();
        private void HandleTurnNumberChanged(int turn) => UpdateHeaderUI();

        private void HandleHauntTriggered(ScenarioType scenario)
        {
            ShowBanner($"HAUNT TRIGGERED!\nScenario: {scenario}\nSurvive the mansion!");
            UpdateHeaderUI();
        }

        private void HandleScenarioClueRevealed(string clue) => ShowBanner(clue, 7f);

        private void HandleGameOverTriggered(string msg)
        {
            gameOverReason = msg;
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
            }

            UpdateHeaderUI();
        }

        private void HandleVictoryTriggered(string msg)
        {
            if (!string.IsNullOrEmpty(msg))
            {
                victoryReason = msg;
            }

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
            victoryOverlayReady = true;
            if (victoryPanel != null)
            {
                victoryPanel.SetActive(true);
            }
            if (hudView != null)
            {
                hudView.ShowVictory(true, victoryReason);
            }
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

        private void HandleDuelCompleted(DuelResult result)
        {
            lastDuelResult = result;
            showDuelResult = true;
            duelResultTimer = 4.0f;
            ShowBanner(result.message, 4.0f);

            if (diceDuelModalView != null)
            {
                diceDuelModalView.ShowDuel(result);
            }
        }

        public void RefreshAllUI()
        {
            UpdateHeaderUI();
            UpdateStatsUI();
            UpdateInventoryUI();
        }

        public void UpdateHeaderUI()
        {
            PlayerRoomTracker tracker = boundRoomTracker != null ? boundRoomTracker : FindAnyObjectByType<PlayerRoomTracker>();
            GameManager gm = GameManager.Instance;
            TurnManager tm = TurnManager.Instance;

            string currentRoomName = tracker != null && tracker.CurrentRoom != null ? tracker.CurrentRoom.roomName : "Hallway";
            string phaseText = gm != null ? gm.CurrentPhase.ToString() : "Exploration";
            string turnInfo = tm != null && gm != null && gm.CurrentPhase == GamePhase.Haunt
                ? $"Turn {tm.TurnNumber} ({tm.CurrentPhase}) [Space: End Turn]"
                : "WASD: Move | E: Interact/Attack | R: Rotate Room";

            if (turnText != null)
            {
                turnText.text = $"{phaseText} | {turnInfo}";
            }

            if (hudView != null)
            {
                hudView.RefreshHeader(currentRoomName, $"{phaseText}  |  {turnInfo}");
            }
        }

        public void UpdateStatsUI()
        {
            PlayerStats stats = boundPlayerStats != null ? boundPlayerStats : FindAnyObjectByType<PlayerStats>();
            PlayerRoomTracker tracker = boundRoomTracker != null ? boundRoomTracker : FindAnyObjectByType<PlayerRoomTracker>();
            InventoryManager inv = InventoryManager.Instance;

            if (statsText != null && stats != null)
            {
                statsText.text = $"MIGHT: {stats.Might} | SANITY: {stats.Sanity} | SPEED: {stats.GetEffectiveSpeed(inv)}";
            }

            if (speedText != null && tracker != null)
            {
                speedText.text = $"SPEED: {tracker.SpeedPoints}";
            }

            if (hudView != null)
            {
                hudView.RefreshStats(stats, tracker, inv);

                var boss = HauntedMansion.Scenario.HauntSpawnManager.Instance != null ? HauntedMansion.Scenario.HauntSpawnManager.Instance.SpawnedBoss : null;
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
                    if (boundGhostBoss != boss)
                    {
                        if (boundGhostBoss != null)
                            boundGhostBoss.OnSoulPowerChanged -= HandleSoulPowerChanged;
                        boundGhostBoss = boss;
                        boundGhostBoss.OnSoulPowerChanged += HandleSoulPowerChanged;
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
                inventoryText.text = $"ITEMS: {inv.ItemCount} | AMMO: {inv.GunAmmo}";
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
                MonsterStats ghostBoss = boundGhostBoss != null && boundGhostBoss.Type == MonsterType.Ghost
                    ? boundGhostBoss
                    : (HauntedMansion.Scenario.HauntSpawnManager.Instance != null && HauntedMansion.Scenario.HauntSpawnManager.Instance.SpawnedBoss != null && HauntedMansion.Scenario.HauntSpawnManager.Instance.SpawnedBoss.Type == MonsterType.Ghost
                        ? HauntedMansion.Scenario.HauntSpawnManager.Instance.SpawnedBoss
                        : null);

                int boxHeight = (ghostBoss != null) ? 128 : 105;

                // 1. TOP HUD BAR
                GUI.Box(new Rect(10, 10, 480, boxHeight), "");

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

                string currentRoomName = tracker != null && tracker.CurrentRoom != null ? tracker.CurrentRoom.roomName : "Hallway";
                GUI.Label(new Rect(20, 14, 460, 24), $"HAUNTED MANSION  |  Room: [{currentRoomName}]", titleStyle);

                if (stats != null)
                {
                    GUI.Label(new Rect(20, 38, 460, 22),
                        $"Might: {stats.Might}   Sanity: {stats.Sanity}   Speed Stat: {stats.GetEffectiveSpeed(inv)}   |   Current Speed: {(tracker != null ? tracker.SpeedPoints : 0)}",
                        statStyle);
                }

                int itemsCount = inv != null ? inv.ItemCount : 0;
                int ammo = inv != null ? inv.GunAmmo : 0;
                bool hasGun = inv != null && inv.HasGun;
                bool hasArmor = inv != null && inv.HasArmor;
                bool hasShoes = inv != null && inv.HasShoes;

                GUI.Label(new Rect(20, 60, 460, 22),
                    $"Inventory: {itemsCount} items | Gun: {(hasGun ? $"Yes ({ammo} ammo)" : "No")} | Armor: {(hasArmor ? "Equipped" : "None")} | Boots: {(hasShoes ? "+1 Spd" : "None")}",
                    smallStyle);

                string phaseText = gm != null ? gm.CurrentPhase.ToString() : "Exploration";
                string turnInfo = tm != null && gm != null && gm.CurrentPhase == GamePhase.Haunt
                    ? $"Turn {tm.TurnNumber} ({tm.CurrentPhase}) [Space: End Turn]"
                    : "WASD: Move | E: Interact/Attack | R: Rotate Room";

                GUI.Label(new Rect(20, 82, 460, 22), $"Phase: {phaseText} | {turnInfo}", smallStyle);

                if (ghostBoss != null)
                {
                    int sp = Mathf.Clamp(ghostBoss.SoulPower, 0, 5);
                    string skulls = "";
                    for (int i = 0; i < 5; i++)
                    {
                        skulls += (i < sp) ? "[💀]" : "[ ]";
                    }

                    GUIStyle ghostStyle = new GUIStyle(GUI.skin.label)
                    {
                        fontSize = 11,
                        fontStyle = FontStyle.Bold,
                        normal = { textColor = new Color(0.25f, 0.95f, 1f) } // Spectral cyan
                    };
                    GUI.Label(new Rect(20, 104, 460, 20), $"Ghost Soul Power: {skulls} ({sp}/5)", ghostStyle);
                }

                // 2. HAUNT BANNER / NOTIFICATION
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

            // 3. COMBAT DUEL POPUP (Fallback if DiceDuel_Modal is not present)
            if (diceDuelModalView == null && showDuelResult)
            {
                GUIStyle duelBoxStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 13,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = lastDuelResult.isPlayerWinner ? Color.green : Color.red }
                };
                string duelHeader = lastDuelResult.isPlayerWinner ? "=== DUEL VICTORY ===" : (lastDuelResult.isTie ? "=== STANDOFF ===" : "=== DUEL DEFEAT ===");
                GUI.Box(new Rect(Screen.width * 0.5f - 200, Screen.height * 0.5f - 60, 400, 100),
                    $"{duelHeader}\nPlayer Roll: {lastDuelResult.playerRoll}  vs  Monster Roll: {lastDuelResult.monsterRoll}\nDelta: {lastDuelResult.delta} | Damage: {lastDuelResult.damage}\n{(lastDuelResult.monsterStunned ? "MONSTER STUNNED IN DEAD END!" : "")}",
                    duelBoxStyle);
            }

            // 4. GAME OVER MODAL (Fallback if HUDCanvasView is not present)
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

                GUI.Label(new Rect(Screen.width * 0.5f - 190, Screen.height * 0.5f - 95, 380, 30), "GAME OVER", goTitleStyle);
                GUI.Label(new Rect(Screen.width * 0.5f - 180, Screen.height * 0.5f - 60, 360, 50), gameOverReason, smallStyle);

                if (gm.HasSetpoint)
                {
                    if (GUI.Button(new Rect(Screen.width * 0.5f - 120, Screen.height * 0.5f, 240, 38), "Respawn at Setpoint (Restore)"))
                    {
                        gm.RestoreSetpointSnapshot();
                    }
                }

                if (GUI.Button(new Rect(Screen.width * 0.5f - 120, Screen.height * 0.5f + 48, 240, 38), "Restart Game"))
                {
                    gm.RestartGame();
                }
            }

            // 5. VICTORY MODAL (Fallback if HUDCanvasView is not present)
            if (hudView == null && gm != null && gm.CurrentPhase == GamePhase.Victory && victoryOverlayReady)
            {
                GUI.Box(new Rect(Screen.width * 0.5f - 200, Screen.height * 0.5f - 90, 400, 180), "");

                GUIStyle vicTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 20,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = Color.green }
                };

                GUI.Label(new Rect(Screen.width * 0.5f - 190, Screen.height * 0.5f - 75, 380, 30), "VICTORY!", vicTitleStyle);
                GUI.Label(new Rect(Screen.width * 0.5f - 180, Screen.height * 0.5f - 40, 360, 45), victoryReason, smallStyle);

                if (GUI.Button(new Rect(Screen.width * 0.5f - 120, Screen.height * 0.5f + 15, 240, 38), "Play Again"))
                {
                    gm.RestartGame();
                }
            }
        }
    }
}
