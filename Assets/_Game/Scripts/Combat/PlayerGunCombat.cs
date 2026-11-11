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

            // Check if player has a gun and ammo
            if (InventoryManager.Instance == null || !InventoryManager.Instance.HasGun)
            {
                // Player does not have a gun
                return false;
            }

            // Find any monster in the current room
            MonsterStats[] monsters = FindObjectsByType<MonsterStats>();
            MonsterStats targetMonster = null;

            foreach (var monster in monsters)
            {
                if (monster.Health > 0 && monster.CurrentRoom == roomTracker.CurrentRoom)
                {
                    targetMonster = monster;
                    break;
                }
            }

            if (targetMonster == null)
            {
                return false;
            }

            // Check if monster is immune to guns (e.g. Maniac)
            if (targetMonster.ImmuneToGun)
            {
                if (targetMonster.Type == MonsterType.Maniac && IsInArmedWineCellar(roomTracker.CurrentRoom))
                {
                    return false;
                }

                Debug.LogWarning("[PlayerGunCombat] The Maniac is IMMUNE to standard bullets! Lure him to the Wine Cellar to crush him with the chandelier!");
                return false;
            }

            // Check ammo
            if (InventoryManager.Instance.GunAmmo <= 0)
            {
                Debug.LogWarning("[PlayerGunCombat] Click! Out of ammo!");
                return false;
            }

            // Consume 1 ammo and initiate duel
            InventoryManager.Instance.ConsumeGunAmmo(1);

            if (DiceCombatSystem.Instance != null)
            {
                DiceCombatSystem.Instance.ExecuteDuel(playerStats, targetMonster, roomTracker, playerMovement);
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
