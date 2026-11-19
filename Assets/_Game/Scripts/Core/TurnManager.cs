using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using HauntedMansion.Dice;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.Scenario;

namespace HauntedMansion.Core
{
    public enum TurnPhase
    {
        Exploration,
        PlayerTurn,
        MonsterTurn,
        Waiting
    }

    public class TurnManager : MonoBehaviour
    {
        public static TurnManager Instance { get; private set; }

        private TurnPhase currentPhase = TurnPhase.Exploration;
        private int turnNumber = 0;
        private bool isProcessingTurn = false;

        public TurnPhase CurrentPhase => currentPhase;
        public int TurnNumber => turnNumber;

        private static bool IsHauntActive =>
            GameManager.Instance != null && GameManager.Instance.CurrentPhase == GamePhase.Haunt;

        public event Action<TurnPhase> OnPhaseChanged;
        public event Action<int> OnTurnStarted;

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

        private void Update()
        {
            if (isProcessingTurn || WineCellarTrap.IsAnyTrapDropping)
                return;

            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
                return;

            if (Keyboard.current == null || !Keyboard.current.spaceKey.wasPressedThisFrame)
                return;

            // In Haunt PlayerTurn, Space ends player turn and executes monster turn
            if (currentPhase == TurnPhase.PlayerTurn)
            {
                EndPlayerTurn();
            }
            // In Exploration phase, Space allows player to end turn and replenish speed points
            else if (currentPhase == TurnPhase.Exploration)
            {
                PlayerRoomTracker playerTracker = FindAnyObjectByType<PlayerRoomTracker>();
                if (playerTracker != null)
                {
                    playerTracker.StartNewTurn();
                    Debug.Log("[TurnManager] Space pressed in Exploration phase: Replenished speed points.");
                }
            }
        }

        public void ResetForNewRun()
        {
            StopAllCoroutines();
            isProcessingTurn = false;
            turnNumber = 0;
            currentPhase = TurnPhase.Exploration;
        }

        public void StartHauntTurns()
        {
            if (!IsHauntActive)
                return;

            // Setpoint can be restored before a previous monster turn wakes up.
            StopAllCoroutines();
            turnNumber = 0;
            StartPlayerTurn();
        }

        public void StartPlayerTurn()
        {
            if (!IsHauntActive || WineCellarTrap.IsAnyTrapDropping)
                return;

            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
                return;

            turnNumber++;
            currentPhase = TurnPhase.PlayerTurn;
            isProcessingTurn = false;

            PlayerRoomTracker playerTracker = FindAnyObjectByType<PlayerRoomTracker>();
            PlayerStats playerStats = FindAnyObjectByType<PlayerStats>();
            PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();

            if (playerMovement != null)
            {
                playerMovement.SetMovementLocked(false);
            }

            int speedStat = playerStats != null
                ? playerStats.GetEffectiveSpeed(InventoryManager.Instance)
                : 3 + (InventoryManager.Instance != null ? InventoryManager.Instance.SpeedBonus : 0);

            // In Scenario phase, Player rolls Speed dice to determine rooms they can travel.
            // Minimum floor of 1 step (cannot get 0 steps).
            int rolledSpeed = DiceSystem.RollSpeedDice(speedStat);

            if (playerTracker != null)
            {
                playerTracker.StartNewTurn(rolledSpeed);
            }

            Debug.Log($"[TurnManager] === TURN {turnNumber}: PLAYER TURN === (Rolled Speed: {rolledSpeed})");
            OnTurnStarted?.Invoke(turnNumber);
            OnPhaseChanged?.Invoke(TurnPhase.PlayerTurn);
        }

        public void EndPlayerTurn()
        {
            if (!IsHauntActive || currentPhase != TurnPhase.PlayerTurn || isProcessingTurn || WineCellarTrap.IsAnyTrapDropping)
                return;

            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
                return;

            StartCoroutine(ExecuteMonsterTurnRoutine());
        }

        private IEnumerator ExecuteMonsterTurnRoutine()
        {
            isProcessingTurn = true;
            currentPhase = TurnPhase.MonsterTurn;
            OnPhaseChanged?.Invoke(TurnPhase.MonsterTurn);

            PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
            if (playerMovement != null)
            {
                playerMovement.SetMovementLocked(true);
            }

            Debug.Log($"[TurnManager] === TURN {turnNumber}: MONSTER TURN ===");

            PlayerRoomTracker playerTracker = FindAnyObjectByType<PlayerRoomTracker>();
            PlayerStats playerStats = FindAnyObjectByType<PlayerStats>();

            yield return new WaitForSeconds(0.4f);
            if (StopIfHauntEnded())
                yield break;

            // 1. Move Boss (Ghost or Maniac)
            MonsterStats boss = HauntSpawnManager.Instance?.SpawnedBoss;
            if (boss != null && boss.Health > 0)
            {
                MonsterController bossCtrl = boss.GetComponent<MonsterController>();
                if (bossCtrl != null)
                {
                    bossCtrl.ExecuteTurn(playerTracker, playerStats);
                }
            }

            yield return new WaitForSeconds(0.3f);

            if (StopIfHauntEnded())
                yield break;

            // 2. Move Minions (Minions roll 1 D6, chase player if items <= 1, flee to ghost if items > 1)
            MinionController[] minions = FindObjectsByType<MinionController>();
            foreach (var minion in minions)
            {
                if (minion != null && minion.Stats.Health > 0)
                {
                    minion.ExecuteTurn(playerTracker, playerStats);
                    yield return new WaitForSeconds(0.2f);
                    if (StopIfHauntEnded())
                        yield break;
                }
            }

            yield return new WaitForSeconds(0.3f);

            while (WineCellarTrap.IsAnyTrapDropping)
            {
                yield return null;
            }

            if (StopIfHauntEnded())
                yield break;

            StartPlayerTurn();
        }

        private bool StopIfHauntEnded()
        {
            if (IsHauntActive)
                return false;

            isProcessingTurn = false;
            return true;
        }
    }
}
