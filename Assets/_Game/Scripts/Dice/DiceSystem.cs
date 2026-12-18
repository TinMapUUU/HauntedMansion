using System;
using UnityEngine;

namespace HauntedMansion.Dice
{
    /// <summary>
    /// Betrayal-style special D6 dice system.
    /// Faces: [0, 0, 0, 1, 1, 2].
    /// Expected value = 4/6 = 0.667.
    /// </summary>
    public static class DiceSystem
    {
        public static readonly int[] SpecialFaces = new int[] { 0, 0, 0, 1, 1, 2 };

        public static event Action<int, int[], string> OnDiceRolled; // Sự kiện tĩnh phát đi tổng điểm, mảng mặt xúc xắc và ngữ cảnh mỗi lần tung

        /// <summary>
        /// Tung một viên xúc xắc D6 đặc biệt có các mặt [0, 0, 0, 1, 1, 2]
        /// </summary>
        public static int RollSingleDie() // Hàm tung và trả về giá trị ngẫu nhiên của 1 viên xúc xắc
        {
            int index = UnityEngine.Random.Range(0, SpecialFaces.Length); // Chọn ngẫu nhiên một chỉ số từ 0 đến 5 trong mảng 6 mặt xúc xắc
            return SpecialFaces[index]; // Trả về giá trị điểm (0, 1 hoặc 2) ở mặt xúc xắc vừa quay trúng
        }

        /// <summary>
        /// Tung nhiều viên xúc xắc D6 đặc biệt và trả về kết quả từng viên
        /// </summary>
        public static int[] RollDice(int count) // Hàm tung count viên xúc xắc và trả về mảng điểm của từng viên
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
