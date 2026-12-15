using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Combat;
using HauntedMansion.Dice;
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

        public int[] LastMovementRolls { get; protected set; } = System.Array.Empty<int>();
        public int LastMovementSteps { get; protected set; } = 0;
        public DuelResult? LastAmbushResult { get; protected set; }

        protected virtual void Awake()
        {
            if (stats == null)
                stats = GetComponent<MonsterStats>();
        }

        /// <summary>
        /// Movement dice count on Monster Turn:
        /// - Maniac rolls 3 dice (min 1 step) — balanced for [0,0,0,1,1,2] faces (~2.1 rooms/turn).
        /// - Ghost rolls 3 dice (min 1 step).
        /// - Other monsters default to Speed.
        /// </summary>
        public virtual int GetMovementDiceCount()
        {
            if (Stats == null)
                return 3;

            switch (Stats.Type)
            {
                case MonsterType.Maniac:
                    return 3;
                case MonsterType.Ghost:
                    return 3;
                default:
                    return Mathf.Max(1, Stats.Speed);
            }
        }

        public virtual int RollMovementSteps(out int[] rolls)
        {
            int diceCount = GetMovementDiceCount();
            string context = Stats != null ? $"{Stats.Type} Movement Roll" : "Monster Movement Roll";
            int raw = DiceSystem.RollTotal(diceCount, context, out rolls);
            int steps = Mathf.Max(1, raw);
            LastMovementRolls = rolls;
            LastMovementSteps = steps;
            return steps;
        }

        /// <summary>
        /// Executes monster turn movement and ambush combat.
        /// Called by TurnManager during Monster Turn.
        /// </summary>
        public virtual void ExecuteTurn(
            PlayerRoomTracker playerTracker,
            PlayerStats playerStats,
            int? forcedMoveSteps = null,
            int? forcedAmbushPlayerRoll = null,
            int? forcedAmbushMonsterRoll = null)
        {
            LastAmbushResult = null;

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

            // Roll movement dice (Maniac: 2 dice min 1; Ghost: 2 dice min 1)
            int moves;
            if (forcedMoveSteps.HasValue)
            {
                moves = Mathf.Max(0, forcedMoveSteps.Value);
                LastMovementSteps = moves;
                LastMovementRolls = new[] { moves };
            }
            else
            {
                moves = RollMovementSteps(out _);
            }

            if (Stats.CurrentRoom != playerRoom && MansionGraph.Instance != null)
            {
                for (int i = 0; i < moves; i++)
                {
                    if (Stats.CurrentRoom == playerRoom)
                        break;

                    List<RoomZone> path = MansionGraph.Instance.FindShortestPath(Stats.CurrentRoom, playerRoom);
                    if (path != null && path.Count > 1)
                    {
                        Stats.SetCurrentRoom(path[1]);
                        Debug.Log($"[MonsterController] {Stats.Type} moved to '{path[1].roomName}' ({i + 1}/{moves})");
                    }
                    else
                    {
                        break;
                    }
                }
            }

            // If Boss entered or is in player's room -> trigger 2-sided Boss Ambush Dice Duel!
            if (Stats.CurrentRoom == playerRoom)
            {
                OnReachedPlayerRoom(playerTracker, playerStats, forcedAmbushPlayerRoll, forcedAmbushMonsterRoll);
            }
        }

        protected virtual void OnReachedPlayerRoom(
            PlayerRoomTracker playerTracker,
            PlayerStats playerStats,
            int? forcedPlayerRoll = null,
            int? forcedMonsterRoll = null)
        {
            if (playerStats == null || Stats == null)
                return;

            Debug.Log($"[MonsterController] {Stats.Type} reached Player's room! Launching Boss Ambush Dice Duel.");
            DiceCombatSystem combat = DiceCombatSystem.Instance != null
                ? DiceCombatSystem.Instance
                : FindAnyObjectByType<DiceCombatSystem>();

            PlayerMovement playerMovement = playerTracker != null
                ? playerTracker.GetComponent<PlayerMovement>()
                : null;

            if (combat != null)
            {
                LastAmbushResult = combat.ExecuteBossAmbushDuel(
                    playerStats, Stats, playerTracker, playerMovement,
                    null, MansionGraph.Instance,
                    forcedPlayerRoll, forcedMonsterRoll);
            }
            else
            {
                // Headless fallback if no DiceCombatSystem exists in isolated unit tests
                GameObject tempHost = new GameObject("_TempAmbushCombat");
                DiceCombatSystem tempCombat = tempHost.AddComponent<DiceCombatSystem>();
                LastAmbushResult = tempCombat.ExecuteBossAmbushDuel(
                    playerStats, Stats, playerTracker, playerMovement,
                    null, MansionGraph.Instance,
                    forcedPlayerRoll, forcedMonsterRoll);
                if (Application.isPlaying) Destroy(tempHost);
                else DestroyImmediate(tempHost);
            }
        }
    }
}
