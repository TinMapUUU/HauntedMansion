using UnityEngine;
using HauntedMansion.Player;

namespace HauntedMansion.Enemy
{
    /// <summary>
    /// Ghost Controller (Haunt Scenario — Ác Linh)
    /// Might/Attack: 4, Speed: 3 (rolls 3 movement dice, min 1 step), Soul Power: 2 (max 5).
    /// On reaching Player's room, triggers a 2-sided Sanity Ambush Dice Duel (drains +1 Soul Power on Boss win).
    /// </summary>
    public class GhostController : MonsterController // Lớp điều khiển Boss Ghost kế thừa hành vi và chỉ số chung từ MonsterController.
    {
        public const int MaxSoulPower = 5; // Hằng số quy định mức năng lượng linh hồn tối đa của Ghost là 5.
        public const int DefaultMight = 4; // Hằng số chỉ số sức mạnh mặc định của Ghost là 4.
        public const int DefaultSpeed = 3; // Hằng số chỉ số tốc độ mặc định của Ghost là 3.
        public const int DefaultSoulPower = 2; // Hằng số chỉ số SoulPower khởi điểm của Ghost là 2.

        public int CurrentSoulPower => Stats != null ? Stats.SoulPower : DefaultSoulPower; // Lấy giá trị SoulPower hiện tại của Ghost hoặc dùng mức mặc định nếu thiếu Stats.

        protected override void Awake() // Ghi đè hàm Awake để khởi tạo chỉ số riêng cho Ghost khi xuất hiện.
        {
            base.Awake(); // Gọi hàm Awake của lớp cha MonsterController để thiết lập nền tảng chung.
            InitializeGhostStats(); // Khởi tạo các chỉ số đặc trưng của Ghost như Might, Speed và SoulPower.
        }

        public void InitializeGhostStats()
        {
            if (Stats != null)
            {
                Stats.Configure(MonsterType.Ghost, mightVal: DefaultMight, speedVal: DefaultSpeed, soulVal: DefaultSoulPower, gunImmunity: false);
            }
        }

        public override int GetMovementDiceCount()
        {
            return 3; // 3 dice, min 1 step (balanced for [0,0,0,1,1,2] faces)
        }
    }
}
