using System;
using UnityEngine;

namespace HauntedMansion.Dice
{
    /// <summary>
    /// Betrayal-style special D6 dice system.
    /// Faces: [0, 0, 1, 1, 1, 2].
    /// Expected value = 5/6 = 0.833.
    /// </summary>
    public static class DiceSystem
    {
        public static readonly int[] SpecialFaces = new int[] { 0, 0, 1, 1, 1, 2 };

        public static event Action<int, int[], string> OnDiceRolled;

        /// <summary>
        /// Rolls a single special D6 die [0, 0, 1, 1, 1, 2].
        /// </summary>
        public static int RollSingleDie()
        {
            int index = UnityEngine.Random.Range(0, SpecialFaces.Length);
            return SpecialFaces[index];
        }

        /// <summary>
        /// Rolls multiple special D6 dice and returns individual face results.
        /// </summary>
        public static int[] RollDice(int count)
        {
            if (count <= 0)
                return Array.Empty<int>();

            int[] results = new int[count];
            for (int i = 0; i < count; i++)
            {
                results[i] = RollSingleDie();
            }
            return results;
        }

        /// <summary>
        /// Rolls multiple special D6 dice and returns the total sum.
        /// </summary>
        public static int RollTotal(int count, string rollContext = "")
        {
            return RollTotal(count, rollContext, out _);
        }

        public static int RollTotal(int count, string rollContext, out int[] rolls)
        {
            if (count <= 0)
            {
                rolls = Array.Empty<int>();
                OnDiceRolled?.Invoke(0, rolls, rollContext);
                return 0;
            }

            rolls = RollDice(count);
            int total = 0;
            for (int i = 0; i < rolls.Length; i++)
            {
                total += rolls[i];
            }

            OnDiceRolled?.Invoke(total, rolls, rollContext);
            return total;
        }

        /// <summary>
        /// Speed dice roll for turn-based room movement.
        /// Minimum floor of 1 step (cannot get 0 steps).
        /// </summary>
        public static int RollSpeedDice(int speedStat)
        {
            return RollSpeedDice(speedStat, out _);
        }

        public static int RollSpeedDice(int speedStat, out int[] rolls)
        {
            int rawRoll = RollTotal(speedStat, "Speed Movement Roll", out rolls);
            int finalSteps = Mathf.Max(1, rawRoll);
            Debug.Log($"[DiceSystem] Rolled {speedStat} Speed dice: Raw={rawRoll}, Final Steps (min floor 1)={finalSteps}");
            return finalSteps;
        }
    }
}
