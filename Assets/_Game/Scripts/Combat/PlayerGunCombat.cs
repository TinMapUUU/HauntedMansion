using UnityEngine;
using UnityEngine.InputSystem;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.Scenario;

namespace HauntedMansion.Combat
{
    public class PlayerGunCombat : MonoBehaviour
    {
        private PlayerStats playerStats;
        private PlayerRoomTracker roomTracker;
        private PlayerMovement playerMovement;

        private void Awake()
        {
            playerStats = GetComponent<PlayerStats>();
            roomTracker = GetComponent<PlayerRoomTracker>();
            playerMovement = GetComponent<PlayerMovement>();
        }

        private void Update()
        {
            if (Keyboard.current == null)
                return;

            if (Keyboard.current.eKey.wasPressedThisFrame)
            {
                TryAttackMonsterInRoom();
            }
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
                // Player does not have a gun and target is not Ghost
                return false;
            }

            // Check if monster is immune to guns (e.g. Maniac)
            if (targetMonster.ImmuneToGun && !isTargetGhost)
            {
                if (targetMonster.Type == MonsterType.Maniac && IsInArmedWineCellar(roomTracker.CurrentRoom))
                {
                    return false;
                }

                Debug.LogWarning("[PlayerGunCombat] The Maniac is IMMUNE to standard bullets! Lure him to the Wine Cellar to crush him with the chandelier!");
                return false;
            }

            // Check ammo if using gun
            bool firedGun = false;
            if (hasGun)
            {
                if (InventoryManager.Instance.GunAmmo <= 0)
                {
                    if (!isTargetGhost)
                    {
                        Debug.LogWarning("[PlayerGunCombat] Click! Out of ammo!");
                        return false;
                    }
                    // For Ghost, player can still duel using Sanity even with 0 ammo (pure Sanity duel, no salt bullets)
                    firedGun = false;
                }
                else
                {
                    // Consume 1 ammo for salt bullets
                    InventoryManager.Instance.ConsumeGunAmmo(1);
                    firedGun = true;
                }
            }

            DiceCombatSystem combatSystem = DiceCombatSystem.Instance != null ? DiceCombatSystem.Instance : FindAnyObjectByType<DiceCombatSystem>();
            if (combatSystem != null)
            {
                combatSystem.ExecuteDuel(playerStats, targetMonster, roomTracker, playerMovement, null, firedGun);
                return true;
            }

            return false;
        }

        private static bool IsInArmedWineCellar(RoomZone room)
        {
            if (room == null || string.IsNullOrEmpty(room.roomName) ||
                !room.roomName.ToLowerInvariant().Contains("wine"))
                return false;

            WineCellarTrap[] traps = FindObjectsByType<WineCellarTrap>();
            foreach (var trap in traps)
            {
                if (trap != null && !trap.IsTriggered)
                    return true;
            }

            return false;
        }
    }
}
