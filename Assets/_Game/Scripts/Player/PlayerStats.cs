using System;
using UnityEngine;
using HauntedMansion.Items;

namespace HauntedMansion.Player
{
    // Enum xác định 3 chỉ số sinh tồn cốt lõi của người chơi
    public enum StatType
    {
        Might, // Sức mạnh thể chất
        Sanity, // Sự tỉnh táo tinh thần
        Speed // Tốc độ di chuyển và lượt bước
    }

    // Struct lưu ảnh chụp nhanh trạng thái chỉ số và vị trí người chơi để khôi phục khi quay về điểm lưu
    [System.Serializable]
    public struct PlayerStatsSnapshot
    {
        public int might; // Giá trị Might đã lưu
        public int sanity; // Giá trị Sanity đã lưu
        public int speed; // Giá trị Speed đã lưu
        public Vector3 position; // Tọa độ thế giới của người chơi lúc lưu

        // Hàm khởi tạo gán toàn bộ dữ liệu chỉ số và vị trí vào snapshot
        public PlayerStatsSnapshot(int might, int sanity, int speed, Vector3 position)
        {
            this.might = might;
            this.sanity = sanity;
            this.speed = speed;
            this.position = position;
        }
    }

    // Component quản lý chỉ số Might, Sanity, Speed, trạng thái tử vong và sự kiện cập nhật của người chơi
    public class PlayerStats : MonoBehaviour
    {
        [Header("Starting Stats")]
        // Chỉ số thể lực ban đầu khi bắt đầu ván mới
        [SerializeField] private int initialMight = 3;
        // Chỉ số tinh thần ban đầu khi bắt đầu ván mới
        [SerializeField] private int initialSanity = 3;
        // Chỉ số tốc độ gốc ban đầu khi bắt đầu ván mới
        [SerializeField] private int initialSpeed = 3;

        private int currentMight; // Giá trị Might hiện tại
        private int currentSanity; // Giá trị Sanity hiện tại
        private int currentSpeed; // Giá trị Speed gốc hiện tại (chưa cộng đồ)
        private bool isDead = false; // Cờ đánh dấu người chơi đã tử vong hay chưa
        private InventoryManager boundInventory; // Tham chiếu túi đồ đang lắng nghe thay đổi bonus Speed
        private int lastSpeedBonus = 0; // Lưu mức cộng Speed gần nhất từ túi đồ để tránh phát sự kiện thừa

        public int Might => currentMight; // Thuộc tính chỉ đọc trả về Might hiện tại
        public int Sanity => currentSanity; // Thuộc tính chỉ đọc trả về Sanity hiện tại
        public int Speed => currentSpeed; // Thuộc tính chỉ đọc trả về Speed gốc hiện tại
        public int EffectiveSpeed => GetEffectiveSpeed(InventoryManager.Instance); // Tốc độ thực tế sau khi cộng vật phẩm
        public bool IsDead => isDead; // Thuộc tính chỉ đọc cho biết nhân vật đã chết chưa

        public event Action<int, int, int> OnStatsChanged; // Sự kiện bắn ra khi chỉ số hoặc tốc độ hiệu dụng đổi
        public event Action<StatType> OnPlayerDied; // Sự kiện bắn ra khi một chỉ số tụt về 0 gây tử vong

        // Khởi tạo lại toàn bộ chỉ số ngay khi object được nạp
        private void Awake()
        {
            // Đặt Might, Sanity, Speed về mức khởi đầu hợp lệ
            ResetStats();
        }

        // Gắn kết lắng nghe sự kiện túi đồ khi bắt đầu vòng đời gameplay
        private void Start()
        {
            // Đăng ký theo dõi thay đổi SpeedBonus từ InventoryManager
            BindInventoryEvents();
        }

        // Đảm bảo đăng ký lại sự kiện túi đồ mỗi khi component được kích hoạt
        private void OnEnable()
        {
            // Gắn kết an toàn (tự bỏ qua nếu đã gắn đúng instance)
            BindInventoryEvents();
        }

        // Hủy đăng ký sự kiện túi đồ khi object bị phá hủy để tránh rò rỉ tham chiếu
        private void OnDestroy()
        {
            // Gỡ listener khỏi InventoryManager đang theo dõi
            UnbindInventoryEvents();
        }

        // Tính tốc độ thực tế của người chơi khi cộng thêm bonus từ túi đồ
        public int GetEffectiveSpeed(InventoryManager inventory)
        {
            // Nếu người chơi đã chết thì tốc độ luôn bằng 0
            if (isDead)
                return 0;

            // Lấy điểm cộng tốc độ từ túi đồ nếu có, ngược lại coi là 0
            int bonus = inventory != null ? inventory.SpeedBonus : 0;
            // Đảm bảo tốc độ hiệu dụng không bao giờ âm
            return Mathf.Max(0, currentSpeed + bonus);
        }

        // Gắn kết sự kiện thay đổi túi đồ để tự cập nhật Speed hiệu dụng trên HUD
        public void BindInventoryEvents(InventoryManager inventory = null)
        {
            // Ưu tiên túi đồ được truyền vào, nếu null thì dùng Singleton hiện tại
            InventoryManager target = inventory != null ? inventory : InventoryManager.Instance;
            // Nếu đang lắng nghe đúng túi đồ này rồi thì không làm lại
            if (boundInventory == target)
                return;

            // Hủy gắn kết túi đồ cũ trước khi chuyển sang túi đồ mới
            UnbindInventoryEvents();
            boundInventory = target;
            // Nếu túi đồ đích hợp lệ thì ghi nhận mức bonus hiện tại và đăng ký callback
            if (boundInventory != null)
            {
                lastSpeedBonus = boundInventory.SpeedBonus;
                boundInventory.OnInventoryChanged += HandleInventoryChanged;
            }
        }

        // Hủy lắng nghe sự kiện từ túi đồ hiện đang gắn kết
        private void UnbindInventoryEvents()
        {
            // Chỉ gỡ sự kiện khi đang có tham chiếu túi đồ hợp lệ
            if (boundInventory != null)
            {
                boundInventory.OnInventoryChanged -= HandleInventoryChanged;
                boundInventory = null;
            }
        }

        // Xử lý khi túi đồ thay đổi để thông báo lại UI nếu điểm cộng tốc độ bị biến động
        private void HandleInventoryChanged()
        {
            // Đọc giá trị bonus tốc độ mới nhất từ túi đồ đang theo dõi
            int newBonus = boundInventory != null ? boundInventory.SpeedBonus : 0;
            // Chỉ phát sự kiện cập nhật chỉ số khi bonus tốc độ thực sự thay đổi
            if (newBonus != lastSpeedBonus)
            {
                lastSpeedBonus = newBonus;
                NotifyStatsChanged();
            }
        }

        // Đặt lại toàn bộ 3 chỉ số về mức ban đầu và xóa cờ tử vong
        public void ResetStats()
        {
            // Đảm bảo mỗi chỉ số khởi đầu tối thiểu bằng 1
            currentMight = Mathf.Max(1, initialMight);
            currentSanity = Mathf.Max(1, initialSanity);
            currentSpeed = Mathf.Max(1, initialSpeed);
            // Đưa nhân vật trở về trạng thái còn sống
            isDead = false;
            // Thông báo cho các hệ thống UI biết chỉ số đã được làm mới
            NotifyStatsChanged();
        }

        public void TakeDamage(StatType type, int amount) // Hàm trừ chỉ số Might hoặc Sanity khi nhân vật chịu sát thương
        {
            if (isDead || amount <= 0) // Bỏ qua nếu nhân vật đã chết hoặc lượng sát thương không dương
                return; // Dừng hàm ngay để không trừ chỉ số hay kích hoạt chết lặp lại

            switch (type) // Rẽ nhánh xử lý dựa theo loại chỉ số bị nhận sát thương
            {
                case StatType.Might: // Nhánh xử lý khi sát thương đánh trực tiếp vào chỉ số Might (thể lực)
                    currentMight -= amount; // Trừ thẳng lượng sát thương vào giá trị Might hiện tại của người chơi
                    Debug.Log($"[PlayerStats] Took {amount} Might damage. Remaining Might: {currentMight}"); // In log số Might bị mất và lượng Might còn lại sau va chạm
                    if (currentMight <= 0) // Kiểm tra chỉ số Might đã tụt xuống mức bằng 0 hoặc âm chưa
                    {
                        currentMight = 0; // Chặn giá trị Might tối thiểu bằng 0 để hiển thị UI không bị âm
                        TriggerDeath(StatType.Might); // Kích hoạt trạng thái tử vong do cạn kiệt thể lực Might của nhân vật
                    }
                    break;

                case StatType.Sanity: // Nhánh xử lý khi sát thương đánh vào chỉ số Sanity (tinh thần)
                    currentSanity -= amount; // Trừ lượng sát thương vào Sanity hiện tại
                    Debug.Log($"[PlayerStats] Took {amount} Sanity damage. Remaining Sanity: {currentSanity}"); // Ghi log Sanity bị mất và còn lại
                    if (currentSanity <= 0) // Kiểm tra Sanity đã cạn kiệt về 0 hoặc âm chưa
                    {
                        currentSanity = 0; // Chặn Sanity tối thiểu ở mức 0
                        TriggerDeath(StatType.Sanity); // Kích hoạt tử vong vì sụp đổ tinh thần
                    }
                    break;

                case StatType.Speed: // Nhánh xử lý khi sát thương đánh vào chỉ số Speed (tốc độ)
                    currentSpeed -= amount; // Trừ lượng sát thương vào Speed hiện tại
                    Debug.Log($"[PlayerStats] Took {amount} Speed damage. Remaining Speed: {currentSpeed}"); // Ghi log Speed bị mất và còn lại
                    if (currentSpeed <= 0) // Kiểm tra Speed đã tụt về 0 hoặc âm chưa
                    {
                        currentSpeed = 0; // Chặn Speed tối thiểu ở mức 0
                        TriggerDeath(StatType.Speed); // Kích hoạt tử vong vì mất hết tốc độ
                    }
                    break;
            }

            // Phát sự kiện cập nhật giao diện sau khi chỉ số thay đổi
            NotifyStatsChanged();
        }

        // Hàm hồi phục một lượng chỉ số dương cho người chơi khi còn sống
        public void Heal(StatType type, int amount)
        {
            // Bỏ qua nếu nhân vật đã chết hoặc lượng hồi không lớn hơn 0
            if (isDead || amount <= 0)
                return;

            // Cộng lượng hồi phục vào đúng chỉ số được yêu cầu
            switch (type)
            {
                case StatType.Might:
                    currentMight += amount;
                    break;
                case StatType.Sanity:
                    currentSanity += amount;
                    break;
                case StatType.Speed:
                    currentSpeed += amount;
                    break;
            }

            // Thông báo cho UI cập nhật ngay chỉ số mới
            NotifyStatsChanged();
        }

        // Hàm tiện ích tăng hoặc giảm chỉ số tùy dấu của delta
        public void ModifyStat(StatType type, int delta)
        {
            // Số âm sẽ chuyển thành sát thương, số dương sẽ chuyển thành hồi phục
            if (delta < 0)
                TakeDamage(type, -delta);
            else if (delta > 0)
                Heal(type, delta);
        }

        // Đánh dấu nhân vật tử vong và phát sự kiện báo nguyên nhân
        private void TriggerDeath(StatType cause)
        {
            // Tránh kích hoạt sự kiện chết nhiều lần liên tiếp
            if (isDead)
                return;

            // Khóa trạng thái chết và ghi log cảnh báo nguyên nhân
            isDead = true;
            Debug.LogWarning($"[PlayerStats] Player DIED! Cause: {cause} reached 0.");
            // Gửi sự kiện tử vong kèm loại chỉ số chạm mốc 0
            OnPlayerDied?.Invoke(cause);
        }

        // Phát sự kiện thông báo 3 chỉ số hiện tại tới các listener đang đăng ký
        private void NotifyStatsChanged()
        {
            OnStatsChanged?.Invoke(currentMight, currentSanity, currentSpeed);
        }

        // Tạo ảnh chụp nhanh chỉ số và vị trí hiện tại của người chơi
        public PlayerStatsSnapshot CreateSnapshot()
        {
            // Đóng gói Might, Sanity, Speed và tọa độ hiện tại vào struct
            return new PlayerStatsSnapshot(currentMight, currentSanity, currentSpeed, transform.position);
        }

        // Khôi phục lại chỉ số và vị trí người chơi từ ảnh chụp nhanh đã lưu
        public void RestoreSnapshot(PlayerStatsSnapshot snapshot)
        {
            // Gán lại cả 3 chỉ số gốc từ snapshot
            currentMight = snapshot.might;
            currentSanity = snapshot.sanity;
            currentSpeed = snapshot.speed;
            // Đưa nhân vật về lại tọa độ lúc tạo snapshot
            transform.position = snapshot.position;
            // Đặt lại trạng thái còn sống
            isDead = false;
            // Thông báo UI vẽ lại chỉ số và ghi log xác nhận
            NotifyStatsChanged();
            Debug.Log($"[PlayerStats] Restored snapshot: Might={currentMight}, Sanity={currentSanity}, Speed={currentSpeed}");
        }
    }
}
