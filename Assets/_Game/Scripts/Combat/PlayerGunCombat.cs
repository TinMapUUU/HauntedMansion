using UnityEngine;
using UnityEngine.InputSystem;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

namespace HauntedMansion.Combat
{
    /// <summary>
    /// Handles close-room [E] combat and ranged straight-line shooting (1–2 rooms away through open doors).
    /// - Guns have infinite ammo (never deplete to 0).
    /// - Close [E] combat supports Ghost (Sanity + Gun or pure Sanity), Minions (Might + Gun),
    ///   and Maniac (Might + Gun = 0-damage pushback duel, yielding to WineCellarTrap when triggerable).
    /// - Ranged 1–2 room straight-line sight automatically opens a Vietnamese confirmation prompt
    ///   during Haunt Player Turn; dismissing suppresses re-prompting until player/boss changes room or next turn.
    /// </summary>
    public class PlayerGunCombat : MonoBehaviour
    {
        public const int MaxRangedRoomDistance = 2;

        private PlayerStats playerStats;
        private PlayerRoomTracker roomTracker;
        private PlayerMovement playerMovement;

        // Ranged prompt suppression state (prevents spamming after "Bỏ qua" or post-shot pushback)
        private RoomZone suppressedPlayerRoom;
        private RoomZone suppressedBossRoom;
        private int suppressedTurnNumber = -1;

        public bool IsRangedPromptSuppressedFor(RoomZone pRoom, RoomZone bRoom, int turn)
        {
            return suppressedPlayerRoom == pRoom &&
                   suppressedBossRoom == bRoom &&
                   suppressedTurnNumber == turn;
        }

        private void Awake()
        {
            playerStats = GetComponent<PlayerStats>();
            roomTracker = GetComponent<PlayerRoomTracker>();
            playerMovement = GetComponent<PlayerMovement>();
        }

        private void Update()
        {
            if (ModalInputLock.IsInputBlocked)
                return;

            if (Application.isPlaying)
            {
                CheckAndShowRangedLineOfSightPrompt();
            }

            if (Keyboard.current == null)
                return;

            if (Keyboard.current.eKey.wasPressedThisFrame)
            {
                TryAttackMonsterInRoom();
            }
        }

        public void ResetRangedPromptSuppression()
        {
            suppressedPlayerRoom = null;
            suppressedBossRoom = null;
            suppressedTurnNumber = -1;
        }

        /// <summary>
        /// Checks whether Player can shoot Boss from 1–2 rooms away along a straight horizontal/vertical line
        /// of placed rooms connected by open doors during Haunt Player Turn.
        /// </summary>
        public bool CanRangedShootBoss(
            out MonsterStats boss,
            out int roomDistance,
            MansionGraph graphOverride = null,
            InventoryManager inventoryOverride = null)
        {
            boss = null;
            roomDistance = 0;

            if (GameManager.Instance != null && GameManager.Instance.CurrentPhase != GamePhase.Haunt)
                return false;

            if (TurnManager.Instance != null && TurnManager.Instance.CurrentPhase != TurnPhase.PlayerTurn)
                return false;

            if (WineCellarTrap.IsAnyTrapDropping)
                return false;

            if (playerStats == null) playerStats = GetComponent<PlayerStats>();
            if (roomTracker == null) roomTracker = GetComponent<PlayerRoomTracker>();

            if (playerStats != null && playerStats.IsDead)
                return false;

            if (roomTracker == null || roomTracker.CurrentRoom == null)
                return false;

            InventoryManager inv = inventoryOverride != null ? inventoryOverride : InventoryManager.Instance;
            if (inv == null || !inv.HasGun)
                return false;

            MansionGraph graph = graphOverride != null ? graphOverride : MansionGraph.Instance;
            if (graph == null)
                return false;

            MonsterStats candidateBoss = FindActiveBoss();
            if (candidateBoss == null || candidateBoss.Health <= 0 || candidateBoss.CurrentRoom == null)
                return false;

            if (candidateBoss.CurrentRoom == roomTracker.CurrentRoom)
                return false;

            if (graph.TryGetStraightLineOfSight(
                roomTracker.CurrentRoom,
                candidateBoss.CurrentRoom,
                MaxRangedRoomDistance,
                out int dist,
                out _))
            {
                boss = candidateBoss;
                roomDistance = dist;
                return true;
            }

            return false;
        }

        private void CheckAndShowRangedLineOfSightPrompt()
        {
            if (UIManager.Instance == null)
                return;

            if (UIManager.Instance.RangedShootPromptView != null && UIManager.Instance.RangedShootPromptView.IsShowing)
                return;

            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            if (rpm != null && rpm.IsPlacing)
                return;

            if (!CanRangedShootBoss(out MonsterStats boss, out int roomDistance))
                return;

            int currentTurn = TurnManager.Instance != null ? TurnManager.Instance.TurnNumber : 0;
            if (IsRangedPromptSuppressedFor(roomTracker.CurrentRoom, boss.CurrentRoom, currentTurn))
                return;

            RoomZone pRoomSnapshot = roomTracker.CurrentRoom;
            RoomZone bRoomSnapshot = boss.CurrentRoom;

            UIManager.Instance.ShowRangedShootPrompt(
                boss,
                roomDistance,
                onConfirmShoot: () =>
                {
                    SuppressRangedPrompt(pRoomSnapshot, bRoomSnapshot, currentTurn);
                    TryRangedShootBoss();
                    // Also suppress the post-shot Boss room on this same turn so pushing Boss from
                    // dist 1 -> dist 2 along the same straight corridor does not immediately chain-prompt!
                    RoomZone postBossRoom = boss != null ? boss.CurrentRoom : bRoomSnapshot;
                    RoomZone postPlayerRoom = roomTracker != null ? roomTracker.CurrentRoom : pRoomSnapshot;
                    SuppressRangedPrompt(postPlayerRoom, postBossRoom, currentTurn);
                },
                onDismiss: () =>
                {
                    SuppressRangedPrompt(pRoomSnapshot, bRoomSnapshot, currentTurn);
                });
        }

        public void SuppressRangedPrompt(RoomZone pRoom, RoomZone bRoom, int turn)
        {
            suppressedPlayerRoom = pRoom;
            suppressedBossRoom = bRoom;
            suppressedTurnNumber = turn;
        }

        public bool TryRangedShootBoss(MansionGraph graphOverride = null, InventoryManager inventoryOverride = null)
        {
            if (!CanRangedShootBoss(out MonsterStats boss, out int roomDistance, graphOverride, inventoryOverride))
                return false;

            if (playerMovement == null) playerMovement = GetComponent<PlayerMovement>();

            InventoryManager inv = inventoryOverride != null ? inventoryOverride : InventoryManager.Instance;
            inv?.ConsumeGunAmmo(1); // Infinite ammo: always succeeds without depleting

            DiceCombatSystem combatSystem = DiceCombatSystem.Instance != null
                ? DiceCombatSystem.Instance
                : FindAnyObjectByType<DiceCombatSystem>();

            if (combatSystem != null)
            {
                Debug.Log($"[PlayerGunCombat] Ranged shot at {boss.Type} ({roomDistance} rooms away on straight line)!");
                combatSystem.ExecuteDuel(playerStats, boss, roomTracker, playerMovement, inv, usingGun: true, isRanged: true);
                return true;
            }

            return false;
        }

        public bool TryAttackMonsterInRoom()
        {
            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
                return false;

            if (WineCellarTrap.IsAnyTrapDropping)
                return false;

            if (playerStats == null) playerStats = GetComponent<PlayerStats>();
            if (roomTracker == null) roomTracker = GetComponent<PlayerRoomTracker>();
            if (playerMovement == null) playerMovement = GetComponent<PlayerMovement>();

            if (playerStats != null && playerStats.IsDead)
                return false;

            if (roomTracker == null || roomTracker.CurrentRoom == null)
                return false;

            // Find any monster in the current room
            MonsterStats[] monsters = FindObjectsByType<MonsterStats>();
            MonsterStats targetMonster = null;

            foreach (var monster in monsters)
            {
                if (monster != null && monster.Health > 0 && monster.CurrentRoom == roomTracker.CurrentRoom)
                {
                    targetMonster = monster;
                    break;
                }
            }

            if (targetMonster == null)
            {
                return false;
            }

            bool isTargetGhost = targetMonster.Type == MonsterType.Ghost;
            bool hasGun = InventoryManager.Instance != null && InventoryManager.Instance.HasGun;

            if (!hasGun && !isTargetGhost)
            {
                return false;
            }

            // Yield [E] to WineCellarTrap ONLY if the trap can actually trigger right now!
            if (targetMonster.Type == MonsterType.Maniac && IsWineCellarTrapTriggerableNow(roomTracker, targetMonster))
            {
                return false;
            }

            // Infinite ammo rule: if player has a gun, they can ALWAYS shoot (including shooting Maniac for 0-damage pushback duel!)
            bool firedGun = false;
            if (hasGun)
            {
                InventoryManager.Instance.ConsumeGunAmmo(1);
                firedGun = true;
            }

            DiceCombatSystem combatSystem = DiceCombatSystem.Instance != null
                ? DiceCombatSystem.Instance
                : FindAnyObjectByType<DiceCombatSystem>();
            if (combatSystem != null)
            {
                combatSystem.ExecuteDuel(playerStats, targetMonster, roomTracker, playerMovement, null, firedGun, isRanged: false);
                return true;
            }

            return false;
        }

        private static MonsterStats FindActiveBoss()
        {
            if (HauntSpawnManager.Instance != null && HauntSpawnManager.Instance.SpawnedBoss != null)
                return HauntSpawnManager.Instance.SpawnedBoss;

            MonsterStats[] all = FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude);
            foreach (var m in all)
            {
                if (m != null && m.Health > 0 && (m.Type == MonsterType.Maniac || m.Type == MonsterType.Ghost))
                    return m;
            }
            return null;
        }

        private static bool IsWineCellarTrapTriggerableNow(PlayerRoomTracker player, MonsterStats maniac)
        {
            WineCellarTrap[] traps = FindObjectsByType<WineCellarTrap>();
            foreach (var trap in traps)
            {
                if (trap != null && trap.CanTriggerTrapNow(player, maniac))
                    return true;
            }

            return false;
        }
    }
}
