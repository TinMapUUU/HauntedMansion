
using UnityEngine;

namespace HauntedMansion.Dice
{
    public class DiceSystemTest : MonoBehaviour
    {
        [ContextMenu("Run Dice Test")]
        public void RunDiceTest()
        {
            int testCount = 1000;

            int count0 = 0;
            int count1 = 0;
            int count2 = 0;

            int totalValue = 0;

            // Tung 1 viên xúc xắc 1000 lần
            for (int i = 0; i < testCount; i++)
            {
                int result = DiceSystem.RollSingleDie();

                totalValue += result;

                switch (result)
                {
                    case 0:
                        count0++;
                        break;

                    case 1:
                        count1++;
                        break;

                    case 2:
                        count2++;
                        break;

                    default:
                        Debug.LogError(
                            $"Gia tri xuc xac khong hop le: {result}"
                        );
                        return;
                }
            }

            // Tinh gia tri trung binh
            float average = (float)totalValue / testCount;

            Debug.Log("========== DICE SYSTEM TEST ==========");
            Debug.Log($"Tong so lan tung: {testCount}");
            Debug.Log($"Mat 0: {count0} lan ({count0 * 100f / testCount:F2}%)");
            Debug.Log($"Mat 1: {count1} lan ({count1 * 100f / testCount:F2}%)");
            Debug.Log($"Mat 2: {count2} lan ({count2 * 100f / testCount:F2}%)");
            Debug.Log($"Gia tri trung binh: {average:F3}");
            Debug.Log("Gia tri ky vong: 0.833");
            Debug.Log("======================================");
        }
    }
}
