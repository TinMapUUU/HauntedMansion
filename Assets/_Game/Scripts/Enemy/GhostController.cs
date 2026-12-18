using UnityEngine;
using HauntedMansion.Player;

namespace HauntedMansion.Enemy
{
    // Bộ điều khiển Boss Ác Linh (Ghost) trong kịch bản Haunt.
    // Chỉ số mặc định: Sức mạnh 4, Tốc độ 3 (tung 3 xúc xắc di chuyển, tối thiểu 1 bước), Linh lực 2 (tối đa 5).
    // Khi tiếp cận phòng của người chơi, Ghost kích hoạt trận đấu xúc xắc Phục Kích Tinh Thần (+1 Soul Power nếu Boss thắng).
    public class GhostController : MonsterController // Lớp điều khiển Boss Ghost kế thừa hành vi và chỉ số chung từ MonsterController.
    {
        public const int MaxSoulPower = 5; // Hằng số quy định mức năng lượng linh hồn tối đa của Ghost là 5.
        public const int DefaultMight = 4; // Hằng số chỉ số sức mạnh mặc định của Ghost là 4.
        public const int DefaultSpeed = 3; // Hằng số chỉ số tốc độ mặc định của Ghost là 3.
        public const int DefaultSoulPower = 2; // Hằng số chỉ số SoulPower khởi điểm của Ghost là 2.

        // Lấy giá trị SoulPower hiện tại của Ghost hoặc dùng mức mặc định nếu thiếu Stats.
        public int CurrentSoulPower => Stats != null ? Stats.SoulPower : DefaultSoulPower; // Lấy giá trị SoulPower hiện tại của Ghost hoặc dùng mức mặc định nếu thiếu Stats.

        // Ghi đè hàm Awake để khởi tạo thành phần nền và chỉ số riêng cho Ghost khi xuất hiện.
        protected override void Awake() // Ghi đè hàm Awake để khởi tạo chỉ số riêng cho Ghost khi xuất hiện.
        {
            base.Awake(); // Gọi hàm Awake của lớp cha MonsterController để thiết lập nền tảng chung.
            InitializeGhostStats(); // Khởi tạo các chỉ số đặc trưng của Ghost như Might, Speed và SoulPower.
        }

        // Thiết lập bộ chỉ số mặc định cho Ghost (không miễn nhiễm với súng).
        public void InitializeGhostStats()
        {
            // Chỉ cấu hình khi component MonsterStats đã sẵn sàng.
            if (Stats != null)
            {
                // Nạp loại quái Ghost cùng các chỉ số Might, Speed, SoulPower mặc định và tắt miễn nhiễm súng.
                Stats.Configure(MonsterType.Ghost, mightVal: DefaultMight, speedVal: DefaultSpeed, soulVal: DefaultSoulPower, gunImmunity: false);
            }
        }

        // Trả về số lượng xúc xắc di chuyển cố định mà Ghost tung mỗi lượt.
        public override int GetMovementDiceCount()
        {
            // Ghost luôn tung 3 viên xúc xắc (kết quả tối thiểu 1 bước, cân bằng cho mặt [0,0,0,1,1,2]).
            return 3;
        }
    }
}
