using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using HauntedMansion.Dice;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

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
            if (isProcessingTurn || WineCellarTrap.IsAnyTrapDropping || ModalInputLock.IsInputBlocked)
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
                ModalInputLock.SyncPlayerMovementLock();
            }

            int speedStat = playerStats != null
                ? playerStats.GetEffectiveSpeed(InventoryManager.Instance)
                : 3 + (InventoryManager.Instance != null ? InventoryManager.Instance.SpeedBonus : 0);

            // In Scenario phase, Player rolls Speed dice to determine rooms they can travel.
            // Minimum floor of 1 step (cannot get 0 steps).
            int rolledSpeed = DiceSystem.RollSpeedDice(speedStat, out int[] speedRolls);

            if (playerTracker != null)
            {
                playerTracker.StartNewTurn(rolledSpeed);
            }

            Debug.Log($"[TurnManager] === TURN {turnNumber}: PLAYER TURN === (Rolled Speed: {rolledSpeed})");
            OnTurnStarted?.Invoke(turnNumber);
            OnPhaseChanged?.Invoke(TurnPhase.PlayerTurn);

            if (Application.isPlaying && UIManager.Instance != null)
            {
                UIManager.Instance.ShowOrDeferPlayerTurnMovementRoll(
                    title: $"LƯỢT {turnNumber} — DI CHUYỂN NGƯỜI CHƠI",
                    subtitle: $"Tung {speedStat} xúc xắc Tốc Độ (tối thiểu 1 bước)",
                    rolls: speedRolls,
                    total: rolledSpeed,
                    outcomeSummary: $"Bạn nhận được {rolledSpeed} bước di chuyển lượt này!",
                    autoDismissSeconds: 1.6f);
            }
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

            // 1. Move Boss (Ghost or Maniac) — rolls 2 dice (min 1 step)
            MonsterStats boss = HauntSpawnManager.Instance?.SpawnedBoss;
            if (boss != null && boss.Health > 0)
            {
                MonsterController bossCtrl = boss.GetComponent<MonsterController>();
                if (bossCtrl != null)
                {
                    bool wasStunned = boss.IsStunned;
                    bossCtrl.ExecuteTurn(playerTracker, playerStats);

                    if (!wasStunned && bossCtrl.LastAmbushResult == null &&
                        Application.isPlaying && UIManager.Instance != null && !StopIfHauntEnded())
                    {
                        string bossVn = VietnameseLocalization.GetMonsterDisplayName(boss.Type);
                        UIManager.Instance.ShowSingleRollDiceTray(
                            title: $"LƯỢT QUÁI VẬT — {bossVn.ToUpperInvariant()}",
                            subtitle: $"Tung {bossCtrl.GetMovementDiceCount()} xúc xắc di chuyển (tối thiểu 1 bước)",
                            rolls: bossCtrl.LastMovementRolls,
                            total: bossCtrl.LastMovementSteps,
                            outcomeSummary: $"{bossVn} di chuyển {bossCtrl.LastMovementSteps} bước!",
                            autoDismissSeconds: 0.9f);
                    }

                    // Let the player see the Boss movement dice or Boss Ambush duel tray finish cleanly
                    yield return WaitForDiceTrayOrHauntEnd(6.0f);
                }
            }

            yield return new WaitForSeconds(0.25f);

            if (StopIfHauntEnded())
                yield break;

            // 2. Move Minions (Minions roll 1 D6, chase player if items <= 1, flee to ghost if items > 1)
            MinionController[] minions = FindObjectsByType<MinionController>();
            foreach (var minion in minions)
            {
                if (minion != null && minion.Stats.Health > 0)
                {
                    bool wasStunned = minion.Stats.IsStunned;
                    minion.ExecuteTurn(playerTracker, playerStats);
                    if (!wasStunned && Application.isPlaying && UIManager.Instance != null && !StopIfHauntEnded())
                    {
                        UIManager.Instance.ShowSingleRollDiceTray(
                            title: "LƯỢT QUÁI VẬT — TAY SAI",
                            subtitle: "Tung 1 xúc xắc di chuyển",
                            rolls: minion.LastMovementRolls,
                            total: minion.LastMovementSteps,
                            outcomeSummary: $"Tay Sai di chuyển {minion.LastMovementSteps} bước.",
                            autoDismissSeconds: 0.75f);

                        yield return WaitForDiceTrayOrHauntEnd(4.0f);
                    }
                    yield return new WaitForSeconds(0.15f);
                    if (StopIfHauntEnded())
                        yield break;
                }
            }

            yield return new WaitForSeconds(0.25f);

            while (WineCellarTrap.IsAnyTrapDropping)
            {
                yield return null;
            }

            if (StopIfHauntEnded())
                yield break;

            StartPlayerTurn();
        }

        private IEnumerator WaitForDiceTrayOrHauntEnd(float maxWaitSeconds)
        {
            float waited = 0f;
            while (ModalInputLock.IsModalOpen(ModalInputLock.DiceTray) && waited < maxWaitSeconds)
            {
                if (StopIfHauntEnded())
                    yield break;
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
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
