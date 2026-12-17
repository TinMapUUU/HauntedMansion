using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using HauntedMansion.Combat;
using HauntedMansion.Effects;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

namespace HauntedMansion.Core
{
    public enum GamePhase
    {
        Exploration,
        Haunt,
        GameOver,
        Victory
    }

    [System.Serializable]
    public class SetpointSnapshot
    {
        public PlayerStatsSnapshot playerStats;
        public InventorySnapshot inventory;
        public ScenarioType scenario;
        public bool isValid;

        public SetpointSnapshot(PlayerStatsSnapshot pStats, InventorySnapshot inv, ScenarioType scen)
        {
            playerStats = pStats;
            inventory = inv;
            scenario = scen;
            isValid = true;
        }
    }

    public class GameManager : MonoBehaviour
    {
        public const string MainMenuSceneName = "MainMenu";
        public const string GameSceneName = "Game";

        public static GameManager Instance { get; private set; }

        public static void SetInstance(GameManager instance)
        {
            Instance = instance;
        }

        [SerializeField] private GamePhase currentPhase = GamePhase.Exploration;

        private SetpointSnapshot setpointSnapshot = null;
        private PlayerStats boundPlayerStats = null;

        public GamePhase CurrentPhase => currentPhase;
        public bool HasSetpoint => setpointSnapshot != null && setpointSnapshot.isValid;
        public float VictoryUiDelaySeconds { get; private set; }

        public event Action<GamePhase> OnGamePhaseChanged;
        public event Action<string> OnGameOverTriggered;
        public event Action<string> OnVictoryTriggered;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void OnDestroy()
        {
            if (boundPlayerStats != null)
            {
                boundPlayerStats.OnPlayerDied -= HandlePlayerDied;
                boundPlayerStats = null;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            SetGamePhase(GamePhase.Exploration);
            BindPlayerEvents();
        }

        public void ResetForNewRun()
        {
            ModalInputLock.ReleaseAll();
            setpointSnapshot = null;
            FindAnyObjectByType<HauntedMansion.Combat.PlayerGunCombat>()?.ResetRangedPromptSuppression();
            HauntedMansion.Events.RandomMansionEventManager.Instance?.ResetForNewRun();
            ItemPickup.ClearAllDroppedItems();
            ItemPickup.ResetStaticInteractState();
            TrapLockingPinPickup.ResetStaticInteractState();
            WineCellarTrap.ResetStaticInteractState();
            MirrorRoomRitual.ResetStaticInteractState();
            HauntedMansion.Events.RoomEventInteractable.ResetStaticInteractState();
            HauntedMansion.Effects.MansionLightingManager.Instance?.ResetLanternDim();
            ScenarioManager.Instance?.ResetManiacTrapPin();
            SetGamePhase(GamePhase.Exploration);
            BindPlayerEvents();
        }

        public void BindPlayerEvents()
        {
            PlayerStats playerStats = FindAnyObjectByType<PlayerStats>();
            if (boundPlayerStats == playerStats)
                return;

            if (boundPlayerStats != null)
            {
                boundPlayerStats.OnPlayerDied -= HandlePlayerDied;
            }

            boundPlayerStats = playerStats;
            if (boundPlayerStats != null)
            {
                boundPlayerStats.OnPlayerDied += HandlePlayerDied;
            }
        }

        private void HandlePlayerDied(StatType cause)
        {
            string statVn = VietnameseLocalization.GetStatDisplayName(cause);
            TriggerGameOver(cause, $"Chỉ số {statVn} đã giảm xuống 0! Bạn đã gục ngã trong dinh thự ma ám.");
        }

        public void SetGamePhase(GamePhase phase)
        {
            currentPhase = phase;
            if (phase != GamePhase.Victory)
            {
                VictoryUiDelaySeconds = 0f;
            }
            Debug.Log($"[GameManager] Game Phase changed to: {phase}");
            OnGamePhaseChanged?.Invoke(phase);
        }

        public void SaveSetpointSnapshot()
        {
            PlayerStats stats = FindAnyObjectByType<PlayerStats>();
            InventoryManager inv = InventoryManager.Instance;
            ScenarioType scenario = ScenarioManager.Instance != null ? ScenarioManager.Instance.ActiveScenario : ScenarioType.None;

            if (stats != null && inv != null)
            {
                setpointSnapshot = new SetpointSnapshot(stats.CreateSnapshot(), inv.CreateSnapshot(), scenario);
                Debug.LogWarning("[GameManager] Setpoint Snapshot successfully saved! Player can Respawn at Setpoint.");
            }
        }

        public void RestoreSetpointSnapshot()
        {
            if (setpointSnapshot == null || !setpointSnapshot.isValid)
            {
                Debug.LogWarning("[GameManager] No valid setpoint snapshot to restore! Restarting game instead.");
                RestartGame();
                return;
            }

            Debug.LogWarning("[GameManager] Restoring Setpoint Snapshot (Respawn at Setpoint)...");
            ModalInputLock.ReleaseAll();
            if (Application.isPlaying)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Setpoint_Rewind);
            FindAnyObjectByType<HauntedMansion.Combat.PlayerGunCombat>()?.ResetRangedPromptSuppression();
            ItemPickup.ClearAllDroppedItems();
            ItemPickup.ResetStaticInteractState();
            TrapLockingPinPickup.ResetStaticInteractState();
            WineCellarTrap.ResetStaticInteractState();
            MirrorRoomRitual.ResetStaticInteractState();
            HauntedMansion.Events.RoomEventInteractable.ResetStaticInteractState();
            HauntedMansion.Effects.MansionLightingManager.Instance?.ResetLanternDim();
            ScenarioManager.Instance?.ResetManiacTrapPin();

            // 1. Restore Player Stats & Position
            PlayerStats stats = FindAnyObjectByType<PlayerStats>();
            PlayerRoomTracker tracker = FindAnyObjectByType<PlayerRoomTracker>();
            if (stats != null)
            {
                stats.RestoreSnapshot(setpointSnapshot.playerStats);
                if (tracker != null)
                {
                    tracker.UpdateCurrentRoomFromPosition(setpointSnapshot.playerStats.position);
                }
            }

            // 2. Restore Inventory
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.RestoreSnapshot(setpointSnapshot.inventory);
            }

            // 3. Reset Monsters in current haunt
            MonsterStats[] monsters = FindObjectsByType<MonsterStats>();
            foreach (var m in monsters)
            {
                m.gameObject.SetActive(false);
                Destroy(m.gameObject);
            }

            // 3b. Reset any triggered Wine Cellar chandelier traps
            WineCellarTrap[] traps = FindObjectsByType<WineCellarTrap>();
            foreach (var trap in traps)
            {
                trap.ResetTrap();
            }

            // 4. Re-spawn Haunt from saved scenario
            if (HauntSpawnManager.Instance != null && tracker != null)
            {
                HauntSpawnManager.Instance.SpawnHaunt(setpointSnapshot.scenario, tracker.CurrentRoom);
            }
            if (setpointSnapshot.scenario == ScenarioType.Maniac && ScenarioManager.Instance != null)
            {
                ScenarioManager.Instance.SpawnManiacTrapPin(tracker != null ? tracker.CurrentRoom : null);
            }

            SetGamePhase(GamePhase.Haunt);

            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.StartHauntTurns();
            }

            PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
            if (movement != null)
            {
                movement.SetMovementLocked(false);
            }
        }

        private static bool ShouldDeferModalReleaseForCombat()
        {
            if (!Application.isPlaying)
                return false;

            if (DiceCombatSystem.Instance != null && DiceCombatSystem.Instance.IsExecutingPlayModeDuel)
                return true;

            if (UIManager.Instance != null && UIManager.Instance.IsCombatEndDeferred)
                return true;

            return false;
        }

        public void TriggerGameOver(StatType cause, string message = "")
        {
            if (currentPhase == GamePhase.GameOver || currentPhase == GamePhase.Victory)
                return;

            if (!ShouldDeferModalReleaseForCombat())
            {
                ModalInputLock.ReleaseAll();
            }
            SetGamePhase(GamePhase.GameOver);

            PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
            if (movement != null)
            {
                movement.SetMovementLocked(true);
            }

            string statVn = VietnameseLocalization.GetStatDisplayName(cause);
            string fullMessage = string.IsNullOrEmpty(message) ? $"Thất bại! Bạn đã gục ngã (Nguyên nhân: {statVn})." : message;
            Debug.LogWarning($"[GameManager] GAME OVER: {fullMessage}");
            OnGameOverTriggered?.Invoke(fullMessage);
        }

        public void TriggerVictory(string message = "", float uiDelaySeconds = 0f)
        {
            if (currentPhase == GamePhase.GameOver || currentPhase == GamePhase.Victory)
                return;

            if (!ShouldDeferModalReleaseForCombat())
            {
                ModalInputLock.ReleaseAll();
            }
            VictoryUiDelaySeconds = Mathf.Max(0f, uiDelaySeconds);
            SetGamePhase(GamePhase.Victory);

            PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
            if (movement != null)
            {
                movement.SetMovementLocked(true);
            }

            string fullMessage = string.IsNullOrEmpty(message) ? "CHIẾN THẮNG! Bạn đã sống sót thoát khỏi Dinh Thự Ma Ám!" : message;
            Debug.LogWarning($"[GameManager] VICTORY: {fullMessage}");
            OnVictoryTriggered?.Invoke(fullMessage);
        }

        public void ReturnToMainMenu()
        {
            Debug.Log("[GameManager] Returning to Main Menu...");
            ModalInputLock.ReleaseAll();
            if (HauntedMansion.Audio.AudioManager.Instance != null)
            {
                HauntedMansion.Audio.AudioManager.Instance.StopHeartbeat();
                HauntedMansion.Audio.AudioManager.Instance.StopLoopSfx();
            }

            if (Application.isPlaying && ScreenFlashOverlay.Instance != null)
            {
                ScreenFlashOverlay.Instance.FadeToBlack(0.32f, LoadMainMenuSceneImmediate);
            }
            else
            {
                LoadMainMenuSceneImmediate();
            }
        }

        private static void LoadMainMenuSceneImmediate()
        {
            if (Application.CanStreamedLevelBeLoaded(MainMenuSceneName))
            {
                SceneManager.LoadScene(MainMenuSceneName);
            }
            else
            {
                SceneManager.LoadScene(0);
            }
        }

        public void RestartGame()
        {
            Debug.Log("[GameManager] Restarting Game...");
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.buildIndex >= 0)
            {
                SceneManager.LoadScene(activeScene.buildIndex);
            }
            else if (!string.IsNullOrEmpty(activeScene.path))
            {
                SceneManager.LoadScene(activeScene.path);
            }
            else
            {
                SceneManager.LoadScene(0);
            }
        }
    }
}
