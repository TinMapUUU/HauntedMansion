using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Dice;
using HauntedMansion.Items;
using HauntedMansion.Player;

namespace HauntedMansion.Enemy
{
    [RequireComponent(typeof(MonsterStats))]
    public class MinionController : MonoBehaviour
    {
        private MonsterStats stats;
        private MonsterStats ghostReference;

        public MonsterStats Stats => stats;

        private void Awake()
        {
            stats = GetComponent<MonsterStats>();
            stats.Configure(MonsterType.Minion, mightVal: 1, speedVal: 1, soulVal: 0, gunImmunity: false);
        }

        public void SetGhostReference(MonsterStats ghost)
        {
            ghostReference = ghost;
        }

        /// <summary>
        /// Executes minion turn using 1 special D6 die [0, 0, 1, 1, 1, 2].
        /// Evaluates player item count to determine whether to CHASE Player or FLEE to Ghost.
        /// </summary>
        public void ExecuteTurn(PlayerRoomTracker playerTracker, PlayerStats playerStats)
        {
            if (stats.Health <= 0)
                return;

            if (stats.IsStunned)
            {
                stats.TickStun();
                return;
            }

            if (MansionGraph.Instance == null || playerTracker == null || playerTracker.CurrentRoom == null)
                return;

            // Roll 1 special D6 for movement steps [0, 0, 1, 1, 1, 2]
            int steps = DiceSystem.RollSingleDie();
            Debug.Log($"[MinionController] Minion rolled {steps} movement steps.");
            if (steps <= 0)
                return;

            int itemCount = InventoryManager.Instance != null ? InventoryManager.Instance.ItemCount : 0;
            bool shouldChasePlayer = itemCount <= 1;

            if (ghostReference == null)
            {
                MonsterStats[] allMonsters = FindObjectsByType<MonsterStats>();
                foreach (var m in allMonsters)
                {
                    if (m.Type == MonsterType.Ghost && m.Health > 0)
                    {
                        ghostReference = m;
                        break;
                    }
                }
            }

            RoomZone targetRoom = shouldChasePlayer || ghostReference == null || ghostReference.CurrentRoom == null
                ? playerTracker.CurrentRoom
                : ghostReference.CurrentRoom;

            Debug.Log($"[MinionController] Minion AI: Player has {itemCount} items -> {(shouldChasePlayer ? "CHASING Player" : "FLEEING to Ghost")}. Target room: '{targetRoom.roomName}'.");

            for (int i = 0; i < steps; i++)
            {
                if (stats.CurrentRoom == targetRoom)
                    break;

                List<RoomZone> path = MansionGraph.Instance.FindShortestPath(stats.CurrentRoom, targetRoom);
                if (path != null && path.Count > 1)
                {
                    stats.SetCurrentRoom(path[1]);
                }
                else
                {
                    break;
                }
            }

            // Check contact at end of movement
            if (shouldChasePlayer && stats.CurrentRoom == playerTracker.CurrentRoom)
            {
                // -1 stat to player on room end
                Debug.LogWarning("[MinionController] Minion caught Player! Inflicting -1 Sanity.");
                playerStats.TakeDamage(StatType.Sanity, 1);
            }
            else if (!shouldChasePlayer && ghostReference != null && stats.CurrentRoom == ghostReference.CurrentRoom)
            {
                // +1 Soul Power to Ghost on contact!
                Debug.LogWarning("[MinionController] Minion returned to Ghost! Ghost gains +1 Soul Power.");
                ghostReference.AddSoulPower(1);

                // Minion is absorbed
                Destroy(gameObject);
            }
        }
    }
}
