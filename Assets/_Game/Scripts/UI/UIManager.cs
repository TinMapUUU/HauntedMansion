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

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            SubscribeEvents();
        }

        private void SubscribeEvents()
        {
            PlayerStats stats = FindAnyObjectByType<PlayerStats>();
            if (stats != null)
            {
                stats.OnStatsChanged += (m, s, sp) => UpdateStatsUI();
            }

            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.OnInventoryChanged += UpdateInventoryUI;
                InventoryManager.Instance.OnInventoryChanged += UpdateStatsUI;
                InventoryManager.Instance.OnAmmoChanged += (ammo) => UpdateInventoryUI();
            }

            if (ScenarioManager.Instance != null)
            {
                ScenarioManager.Instance.OnHauntTriggered += (scenario) =>
                {
                    ShowBanner($"HAUNT TRIGGERED!\nScenario: {scenario}\nSurvive the mansion!");
                };
                ScenarioManager.Instance.OnScenarioClueRevealed += (clue) =>
                {
                    ShowBanner(clue, 7f);
                };
            }

            if (DiceCombatSystem.Instance != null)
            {
                DiceCombatSystem.Instance.OnDuelCompleted += HandleDuelCompleted;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGameOverTriggered += (msg) =>
                {
                    gameOverReason = msg;
                    if (gameOverPanel != null) gameOverPanel.SetActive(true);
                };
                GameManager.Instance.OnVictoryTriggered += (msg) =>
                {
                    victoryReason = msg;
                    if (victoryPanel != null) victoryPanel.SetActive(true);
                };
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
                }
            }

            if (duelResultTimer > 0f)
            {
                duelResultTimer -= Time.deltaTime;
                if (duelResultTimer <= 0f)
                {
                    showDuelResult = false;
                }
            }
        }

        public void ShowBanner(string message, float duration = 4.5f)
        {
            lastBannerMessage = message;
            bannerTimer = duration;
        }

        private void HandleDuelCompleted(DuelResult result)
        {
            lastDuelResult = result;
            showDuelResult = true;
            duelResultTimer = 4.0f;
            ShowBanner(result.message, 4.0f);
        }

        public void UpdateStatsUI()
        {
            PlayerStats stats = FindAnyObjectByType<PlayerStats>();
            if (statsText != null && stats != null)
            {
                int effectiveSpeed = stats.GetEffectiveSpeed(InventoryManager.Instance);
                statsText.text = $"MIGHT: {stats.Might} | SANITY: {stats.Sanity} | SPEED: {effectiveSpeed}";
            }
        }

        public void UpdateInventoryUI()
        {
            if (inventoryText != null && InventoryManager.Instance != null)
            {
                inventoryText.text = $"ITEMS: {InventoryManager.Instance.ItemCount} | AMMO: {InventoryManager.Instance.GunAmmo}";
            }
        }

        // =========================================================
        // ONGUI RUNTIME HUD (GUARANTEES 100% USABILITY WITHOUT MANUAL CANVAS SETUP)
        // =========================================================

        private void OnGUI()
        {
            PlayerStats stats = FindAnyObjectByType<PlayerStats>();
            PlayerRoomTracker tracker = FindAnyObjectByType<PlayerRoomTracker>();
            InventoryManager inv = InventoryManager.Instance;
            GameManager gm = GameManager.Instance;
            TurnManager tm = TurnManager.Instance;

            // 1. TOP HUD BAR
            GUI.Box(new Rect(10, 10, 480, 105), "");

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

            GUIStyle smallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                normal = { textColor = Color.cyan }
            };

            string currentRoomName = tracker != null && tracker.CurrentRoom != null ? tracker.CurrentRoom.roomName : "Hallway";
            GUI.Label(new Rect(20, 14, 460, 24), $"HAUNTED MANSION  |  Room: [{currentRoomName}]", titleStyle);

            if (stats != null)
            {
                int effectiveSpeed = stats.GetEffectiveSpeed(inv);
                GUI.Label(new Rect(20, 38, 460, 22),
                    $"Might: {stats.Might}   Sanity: {stats.Sanity}   Speed Stat: {effectiveSpeed}   |   Current Speed: {(tracker != null ? tracker.SpeedPoints : 0)}",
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

            // 3. COMBAT DUEL POPUP
            if (showDuelResult)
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

            // 4. GAME OVER MODAL
            if (gm != null && gm.CurrentPhase == GamePhase.GameOver)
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

            // 5. VICTORY MODAL
            if (gm != null && gm.CurrentPhase == GamePhase.Victory)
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
