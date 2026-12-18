using UnityEngine;
using UnityEngine.InputSystem;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Events;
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

        // 1-turn reload cooldown after each ranged shot (ammo remains infinite: ĐẠN: VÔ HẠN)
        private bool rangedShotFiredThisTurn = false;
        private int rangedReloadTurnsRemaining = 0;

        public bool IsRangedOnCooldown => rangedShotFiredThisTurn || rangedReloadTurnsRemaining > 0;
        public int RangedCooldownTurnsRemaining => rangedReloadTurnsRemaining;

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

        private void Update() // Kiểm tra điều kiện ngắm bắn từ xa và nhận phím E bắn súng mỗi frame.
        {
            if (ModalInputLock.IsInputBlocked) // Kiểm tra bàn phím có đang bị khóa do đang mở giao diện popup không.
                return; // Thoát sớm để người chơi không vô tình bắn súng khi đang xem UI.

            if (Application.isPlaying) // Đảm bảo chỉ kiểm tra tầm ngắm khi game đang chạy ở chế độ Play.
            {
                CheckAndShowRangedLineOfSightPrompt(); // Kiểm tra đường ngắm qua các cửa thẳng hàng và hiện gợi ý bắn xa.
            }

            if (Keyboard.current == null) // Kiểm tra thiết bị bàn phím của Input System đã sẵn sàng nhận lệnh chưa.
                return; // Dừng xử lý nếu không phát hiện được bàn phím kết nối.

            if (Keyboard.current.eKey.wasPressedThisFrame) // Kiểm tra xem người chơi có vừa nhấn phím E trong khung hình này không.
            {
                TryAttackMonsterInRoom();
            }
        }

        public void ResetRangedPromptSuppression()
        {
            suppressedPlayerRoom = null;
            suppressedBossRoom = null;
            suppressedTurnNumber = -1;
            rangedShotFiredThisTurn = false;
            rangedReloadTurnsRemaining = 0;
            UIManager.Instance?.UpdateInventoryUI();
        }

        /// <summary>
        /// Called at the start of each Haunt Player Turn to advance the 1-turn ranged reload cooldown.
        /// Shot on Turn T -> Turn T+1 is the 1 reload turn (still cooling down) -> Turn T+2 is ready!
        /// </summary>
        public void TickRangedCooldownOnNewTurn()
        {
            if (rangedShotFiredThisTurn)
            {
                rangedShotFiredThisTurn = false;
            }
            else if (rangedReloadTurnsRemaining > 0)
            {
                rangedReloadTurnsRemaining--;
            }

            UIManager.Instance?.UpdateInventoryUI();
        }

        /// <summary>
        /// Checks whether Player can shoot Boss from 1–2 rooms away along a straight horizontal/vertical line
        /// of placed rooms connected by open doors during Haunt Player Turn (respecting 1-turn reload cooldown).
        /// </summary>
        public bool CanRangedShootBoss(
            out MonsterStats boss,
            out int roomDistance,
            MansionGraph graphOverride = null,
            InventoryManager inventoryOverride = null)
        {
            boss = null;
            roomDistance = 0;

            if (IsRangedOnCooldown)
                return false;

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
                // Apply 1-turn reload cooldown after ranged shot (ammo remains ĐẠN: VÔ HẠN)
                rangedShotFiredThisTurn = true;
                rangedReloadTurnsRemaining = 1;
                UIManager.Instance?.UpdateInventoryUI();

                Debug.Log($"[PlayerGunCombat] Ranged shot at {boss.Type} ({roomDistance} rooms away on straight line)! Reload cooldown = 1 turn.");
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

            // Yield [E] to higher-priority scenario objectives & pickups so pressing [E] at a lever,
            // ritual altar/portal, trap pin, library clue, or chest NEVER accidentally shoots a monster!
            if (HasHigherPriorityInteractableClaimingE(roomTracker, targetMonster))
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

        private static bool HasHigherPriorityInteractableClaimingE(PlayerRoomTracker player, MonsterStats targetMonster)
        {
            if (player == null)
                return false;

            // 0. Same-frame [E] consumption guard (PlayMode): if an objective/pickup/lever/ritual/event already handled [E]
            //    earlier in this exact frame, never fire combat!
            if (Application.isPlaying)
            {
                int frame = Time.frameCount;
                if (TrapLockingPinPickup.LastCollectedFrame == frame ||
                    ItemPickup.LastCollectedFrame == frame ||
                    WineCellarTrap.LastInteractedFrame == frame ||
                    MirrorRoomRitual.LastInteractedFrame == frame ||
                    RoomEventInteractable.LastTriggeredFrame == frame)
                {
                    return true;
                }
            }

            // 1. WineCellarTrap: ALWAYS yield during Maniac Haunt (or against Maniac) when the player stands at/near
            //    the lever (whether ready to pull, missing Trap Locking Pin, or waiting for Maniac in drop zone),
            //    while still allowing normal Ghost/Minion combat in Wine Cellar during Ghost Haunt!
            WineCellarTrap[] traps = FindObjectsByType<WineCellarTrap>(FindObjectsInactive.Exclude);
            for (int i = 0; i < traps.Length; i++)
            {
                WineCellarTrap trap = traps[i];
                if (trap != null && trap.ShouldClaimInteractKeyOverCombat(player, targetMonster))
                {
                    return true;
                }
            }

            // 2. MirrorRoomRitual: yield during Ghost Haunt when ritual is ready to complete
            //    OR when player is standing directly at the Mirror Room ritual portal!
            MirrorRoomRitual[] rituals = FindObjectsByType<MirrorRoomRitual>(FindObjectsInactive.Exclude);
            for (int i = 0; i < rituals.Length; i++)
            {
                MirrorRoomRitual ritual = rituals[i];
                if (ritual != null && ritual.ShouldClaimInteractKey(player))
                {
                    return true;
                }
            }

            // 3. TrapLockingPinPickup: yield when player is in pickup range of the blinking Trap Locking Pin
            TrapLockingPinPickup[] pins = FindObjectsByType<TrapLockingPinPickup>(FindObjectsInactive.Exclude);
            for (int i = 0; i < pins.Length; i++)
            {
                TrapLockingPinPickup pin = pins[i];
                if (pin != null && pin.IsPlayerInPickupRange(player))
                {
                    return true;
                }
            }

            // 4. LibraryClue: yield when direct LibraryClue interaction is active (or collected this frame)
            LibraryClue[] clues = FindObjectsByType<LibraryClue>(FindObjectsInactive.Exclude);
            for (int i = 0; i < clues.Length; i++)
            {
                LibraryClue clue = clues[i];
                if (clue != null &&
                    (clue.IsActiveForDirectInteract(player) ||
                     (Application.isPlaying && clue.LastCollectedFrame == Time.frameCount)))
                {
                    return true;
                }
            }

            // 4b. Library Room Event (Ghost Haunt Clue objective): yield when standing right at ClueVisual
            //     so Ghost/Minions camping Library cannot block the player from collecting the Library Clue!
            RoomEventInteractable[] roomEvents = FindObjectsByType<RoomEventInteractable>(FindObjectsInactive.Exclude);
            for (int i = 0; i < roomEvents.Length; i++)
            {
                RoomEventInteractable evt = roomEvents[i];
                if (evt != null && evt.IsActiveGhostHauntClueObjective(player))
                {
                    return true;
                }
            }

            // 5. ItemPickup: yield when player is standing right on an uncollected chest/dropped item in the same room
            ItemPickup[] pickups = FindObjectsByType<ItemPickup>(FindObjectsInactive.Exclude);
            for (int i = 0; i < pickups.Length; i++)
            {
                ItemPickup pickup = pickups[i];
                if (pickup != null && pickup.IsPlayerInPickupRange(player))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
