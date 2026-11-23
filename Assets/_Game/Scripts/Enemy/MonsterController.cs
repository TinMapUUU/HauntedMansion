using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Player;

namespace HauntedMansion.Enemy
{
    [RequireComponent(typeof(MonsterStats))]
    public class MonsterController : MonoBehaviour
    {
        protected MonsterStats stats;

        public MonsterStats Stats
        {
            get
            {
                if (stats == null)
                    stats = GetComponent<MonsterStats>();
                return stats;
            }
        }

        protected virtual void Awake()
        {
            if (stats == null)
                stats = GetComponent<MonsterStats>();
        }

        /// <summary>
        /// Executes monster turn movement and behavior.
        /// Called by TurnManager during Monster Turn.
        /// </summary>
        public virtual void ExecuteTurn(PlayerRoomTracker playerTracker, PlayerStats playerStats)
        {
            if (Stats == null || Stats.Health <= 0)
                return;

            if (Stats.IsStunned)
            {
                Stats.TickStun();
                Debug.Log($"[MonsterController] {Stats.Type} is stunned and skips turn.");
                return;
            }

            if (playerTracker == null || playerTracker.CurrentRoom == null)
                return;

            RoomZone playerRoom = playerTracker.CurrentRoom;

            // Ghost / Maniac movement: move up to 'Speed' rooms towards player if not already in room
            if (Stats.CurrentRoom != playerRoom && MansionGraph.Instance != null)
            {
                int moves = Stats.Speed;
                for (int i = 0; i < moves; i++)
                {
                    if (Stats.CurrentRoom == playerRoom)
                        break;

                    List<RoomZone> path = MansionGraph.Instance.FindShortestPath(Stats.CurrentRoom, playerRoom);
                    if (path != null && path.Count > 1)
                    {
                        // path[0] is current room, path[1] is next room along the path
                        Stats.SetCurrentRoom(path[1]);
                        Debug.Log($"[MonsterController] {Stats.Type} moved to '{path[1].roomName}'");
                    }
                    else
                    {
                        break;
                    }
                }
            }

            // If monster entered or already in player's room, trigger melee ambush / combat
            if (Stats.CurrentRoom == playerRoom)
            {
                OnReachedPlayerRoom(playerStats);
            }
        }

        protected virtual void OnReachedPlayerRoom(PlayerStats playerStats)
        {
            if (playerStats == null || Stats == null)
                return;

            Debug.Log($"[MonsterController] {Stats.Type} is in the same room as the Player! Monster attacks!");
            if (Stats.Type == MonsterType.Maniac)
            {
                // Maniac attacks directly for Might delta or fixed ambush damage
                playerStats.TakeDamage(StatType.Might, 1);
            }
            else if (Stats.Type == MonsterType.Ghost)
            {
                // Ghost attacks player Sanity directly
                playerStats.TakeDamage(StatType.Sanity, 1);
            }
        }
    }
}
