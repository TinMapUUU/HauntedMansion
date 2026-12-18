
using UnityEngine;

namespace HauntedMansion.Dice
{
    // Lớp kiểm thử xác suất phân phối kết quả của hệ thống xúc xắc trong Unity.
    public class DiceSystemTest : MonoBehaviour
    {
        // Chạy mô phỏng tung xúc xắc nhiều lần từ Context Menu để kiểm tra tỷ lệ ra từng mặt và giá trị trung bình.
        [ContextMenu("Run Dice Test")]
        public void RunDiceTest()
        {
            // Tổng số lần tung thử nghiệm để thống kê đủ tin cậy.
            int testCount = 1000;

            // Các biến đếm số lần xuất hiện của từng mặt xúc xắc (0, 1, 2).
            int count0 = 0;
            int count1 = 0;
            int count2 = 0;

            // Biến cộng dồn tổng giá trị của tất cả các lần tung.
            int totalValue = 0;

            // Tung 1 viên xúc xắc 1000 lần
            for (int i = 0; i < testCount; i++)
            {
                // Gọi hệ thống xúc xắc để lấy kết quả của một viên ngẫu nhiên.
                int result = DiceSystem.RollSingleDie();

                // Cộng giá trị vừa tung được vào tổng điểm tích lũy.
                totalValue += result;

                // Phân loại kết quả vừa tung để tăng bộ đếm tương ứng.
                switch (result)
                {
                    case 0:
                        // Tăng số lần xuất hiện mặt 0.
                        count0++;
                        break;

                    case 1:
                        // Tăng số lần xuất hiện mặt 1.
                        count1++;
                        break;

                    case 2:
                        // Tăng số lần xuất hiện mặt 2.
                        count2++;
                        break;

                    default:
                        // Báo lỗi và dừng sớm nếu giá trị trả về nằm ngoài tập mặt hợp lệ {0, 1, 2}.
                        Debug.LogError(
                            $"Gia tri xuc xac khong hop le: {result}"
                        );
                        return;
                }
            }

            // Tính giá trị trung bình của tất cả các lần tung (ép kiểu float để tránh chia nguyên).
            float average = (float)totalValue / testCount;

            // In toàn bộ kết quả thống kê và giá trị kỳ vọng ra Console của Unity.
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
