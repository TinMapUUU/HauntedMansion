using System;
using UnityEngine;

namespace HauntedMansion.Dice
{
    // Hệ thống xúc xắc D6 đặc biệt kiểu Betrayal.
    // Các mặt gồm: [0, 0, 0, 1, 1, 2].
    // Giá trị kỳ vọng = 4/6 ≈ 0.667.
    public static class DiceSystem
    {
        // Mảng cố định 6 mặt điểm của viên xúc xắc đặc biệt (ba mặt 0, hai mặt 1, một mặt 2)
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
            // Nếu số lượng viên xúc xắc không hợp lệ (<= 0) thì trả về mảng rỗng ngay
            if (count <= 0)
                return Array.Empty<int>();

            // Khởi tạo mảng chứa kết quả tương ứng cho từng viên xúc xắc
            int[] results = new int[count];
            // Lặp đủ count lần để tung từng viên xúc xắc độc lập
            for (int i = 0; i < count; i++)
            {
                results[i] = RollSingleDie(); // Gán điểm tung được vào vị trí i trong mảng kết quả
            }
            // Trả về toàn bộ kết quả từng viên xúc xắc
            return results;
        }

        // Tung nhiều viên xúc xắc D6 đặc biệt và trả về tổng điểm (bỏ qua mảng từng viên)
        public static int RollTotal(int count, string rollContext = "")
        {
            // Gọi bản nạp chồng đầy đủ và dùng biến hủy "_" vì nơi gọi không cần danh sách từng viên
            return RollTotal(count, rollContext, out _);
        }

        // Tung nhiều viên xúc xắc D6 đặc biệt, trả về tổng điểm và xuất mảng điểm từng viên qua tham số out
        public static int RollTotal(int count, string rollContext, out int[] rolls)
        {
            // Nếu số xúc xắc <= 0: xuất mảng rỗng, vẫn phát sự kiện với tổng 0 rồi thoát sớm
            if (count <= 0)
            {
                rolls = Array.Empty<int>();
                OnDiceRolled?.Invoke(0, rolls, rollContext); // Báo cho UI/hệ thống lắng nghe biết lượt tung có kết quả 0
                return 0;
            }

            // Tung tất cả các viên xúc xắc và lưu vào tham số out rolls
            rolls = RollDice(count);
            int total = 0; // Biến tích lũy tổng điểm
            // Cộng dồn điểm của từng viên xúc xắc vào total
            for (int i = 0; i < rolls.Length; i++)
            {
                total += rolls[i];
            }

            // Phát sự kiện tung xúc xắc kèm tổng điểm, mảng từng viên và mô tả ngữ cảnh
            OnDiceRolled?.Invoke(total, rolls, rollContext);
            // Trả về tổng điểm sau khi cộng hết các mặt
            return total;
        }

        // Tung xúc xắc Tốc độ cho lượt di chuyển giữa các phòng (tối thiểu 1 bước, không bao giờ bằng 0)
        public static int RollSpeedDice(int speedStat)
        {
            // Gọi bản nạp chồng đầy đủ và bỏ qua mảng chi tiết từng viên
            return RollSpeedDice(speedStat, out _);
        }

        // Tung xúc xắc Tốc độ theo chỉ số speedStat, đảm bảo tối thiểu 1 bước và xuất mảng từng viên
        public static int RollSpeedDice(int speedStat, out int[] rolls)
        {
            // Tung số viên bằng chỉ số Tốc độ với ngữ cảnh "Speed Movement Roll"
            int rawRoll = RollTotal(speedStat, "Speed Movement Roll", out rolls);
            // Kẹp mức sàn tối thiểu là 1 bước để người chơi luôn đi được ít nhất một phòng mỗi lượt
            int finalSteps = Mathf.Max(1, rawRoll);
            // Ghi log giá trị thô và số bước thực tế để tiện kiểm tra cân bằng/gỡ lỗi
            Debug.Log($"[DiceSystem] Rolled {speedStat} Speed dice: Raw={rawRoll}, Final Steps (min floor 1)={finalSteps}");
            // Trả về số bước cuối cùng
            return finalSteps;
        }
    }
}
