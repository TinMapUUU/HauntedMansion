using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Player;

namespace HauntedMansion.Enemy
{
    [RequireComponent(typeof(MonsterStats))]
    public class MonsterController : MonoBehaviour
    {
        private MonsterStats stats;

        public MonsterStats Stats => stats;

        private void Awake()
        {
            stats = GetComponent<MonsterStats>();
        }

        /// <summary>
        /// Executes monster turn movement and behavior.
        /// Called by TurnManager during Monster Turn.
        /// </summary>
        public void ExecuteTurn(PlayerRoomTracker playerTracker, PlayerStats playerStats)
        {
            if (stats.Health <= 0)
                return;

            if (stats.IsStunned)
            {
                stats.TickStun();
                Debug.Log($"[MonsterController] {stats.Type} is stunned and skips turn.");
                return;
            }

            if (playerTracker == null || playerTracker.CurrentRoom == null || MansionGraph.Instance == null)
                return;

            RoomZone playerRoom = playerTracker.CurrentRoom;

            // Ghost / Maniac movement: move up to 'Speed' rooms towards player
            int moves = stats.Speed;
            for (int i = 0; i < moves; i++)
            {
                if (stats.CurrentRoom == playerRoom)
                    break;

                List<RoomZone> path = MansionGraph.Instance.FindShortestPath(stats.CurrentRoom, playerRoom);
                if (path != null && path.Count > 1)
                {
                    // path[0] is current room, path[1] is next room along the path
                    stats.SetCurrentRoom(path[1]);
                    Debug.Log($"[MonsterController] {stats.Type} moved to '{path[1].roomName}'");
                }
                else
                {
                    break;
                }
            }

            // If monster entered player's room, trigger melee ambush / combat
            if (stats.CurrentRoom == playerRoom)
            {
                OnReachedPlayerRoom(playerStats);
            }
        }

        private void OnReachedPlayerRoom(PlayerStats playerStats)
        {
            Debug.Log($"[MonsterController] {stats.Type} is in the same room as the Player! Monster attacks!");
            if (stats.Type == MonsterType.Maniac)
            {
                // Maniac attacks directly for Might delta or fixed ambush damage
                playerStats.TakeDamage(StatType.Might, 1);
            }
            else if (stats.Type == MonsterType.Ghost)
            {
                // Ghost attacks player Sanity directly
                playerStats.TakeDamage(StatType.Sanity, 1);
            }
        }
    }
}
