using System;
using UnityEngine;

namespace HauntedMansion.Enemy
{
    // Phân loại các loại quái vật xuất hiện trong dinh thự ma ám.
    public enum MonsterType
    {
        // Boss Ác Linh (Ghost) tấn công Tinh Thần và tích lũy Sức Mạnh Linh Hồn.
        Ghost,
        // Boss Kẻ Sát Nhân (Maniac) miễn nhiễm đạn thường, chỉ bị hạ bởi bẫy đèn chùm.
        Maniac,
        // Tay sai của Ác Linh có 1 máu.
        Minion
    }

    // Lưu trữ chỉ số, vị trí phòng, trạng thái choáng và xử lý sát thương/linh hồn cho một quái vật.
    public class MonsterStats : MonoBehaviour
    {
        [Header("Monster Identity & Stats")]
        [SerializeField] private MonsterType monsterType = MonsterType.Ghost;
        [SerializeField] private int might = 3;
        [SerializeField] private int speed = 2;
        [SerializeField] private int soulPower = 0;
        [SerializeField] private int maxHealth = 6;
        [SerializeField] private bool immuneToGun = false;

        private int currentHealth;
        private int currentSoulPower;
        private bool isStunned = false;
        private int stunTurnsRemaining = 0;
        private RoomZone currentRoom;
        private bool isInitialized = false;
        private bool deferVisualMoveAndDeath = false;
        private bool hasPendingDeathVisualCleanup = false;

        public MonsterType Type => monsterType;
        public int Might => might;
        public int Speed => speed;
        public int InitialSoulPower => soulPower;
        public int SoulPower => isInitialized ? currentSoulPower : soulPower;
        public int Health => isInitialized ? currentHealth : maxHealth;
        public bool ImmuneToGun => immuneToGun;
        public bool IsStunned => isStunned;
        public int StunTurnsRemaining => stunTurnsRemaining;
        public RoomZone CurrentRoom => currentRoom;
        public bool HasPendingDeathVisualCleanup => hasPendingDeathVisualCleanup;

        // Bật hoặc tắt chế độ trì hoãn cập nhật hình ảnh di chuyển và biến mất khi đang diễn hoạt giao tranh.
        public void SetDeferVisualUpdates(bool defer)
        {
            deferVisualMoveAndDeath = defer;
        }

        // Đồng bộ ngay vị trí hiển thị (transform) của quái về chính giữa phòng hiện tại.
        public void SyncVisualToCurrentRoom()
        {
            // Chỉ dịch chuyển khi quái đang gắn với một phòng hợp lệ.
            if (currentRoom != null)
            {
                transform.position = currentRoom.GetCenterPosition();
            }
        }

        // Hoàn tất dọn dẹp hình ảnh sau khi quái chết trong trường hợp trước đó đã trì hoãn visual.
        public void FinalizeDeferredDeathVisuals()
        {
            // Xóa cờ chờ dọn dẹp visual chết.
            hasPendingDeathVisualCleanup = false;
            // Nếu quái vẫn còn máu thì không ẩn hoặc hủy.
            if (currentHealth > 0)
                return;

            // Tay sai (Minion) bị hủy hẳn GameObject; Boss thì tắt va chạm và Renderer.
            if (monsterType == MonsterType.Minion)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
            }
            else
            {
                Collider2D col = GetComponent<Collider2D>();
                if (col != null) col.enabled = false;
                Renderer rend = GetComponent<Renderer>();
                if (rend != null) rend.enabled = false;
            }
        }

        public event Action<int> OnHealthChanged;
        public event Action<int> OnSoulPowerChanged;
        public event Action<bool> OnStunStateChanged;
        public event Action<RoomZone, RoomZone> OnRoomChanged;
        public event Action OnMonsterDied;

        // Khởi tạo máu và sức mạnh linh hồn hiện tại bằng giá trị gốc khi object thức dậy.
        private void Awake()
        {
            currentHealth = maxHealth;
            currentSoulPower = soulPower;
            isInitialized = true;
        }

        // Cấu hình lại toàn bộ loại quái và chỉ số khi sinh quái mới hoặc tái sinh từ kịch bản.
        public void Configure(MonsterType type, int mightVal, int speedVal, int soulVal, bool gunImmunity, int healthVal = -1)
        {
            // Đánh dấu đã khởi tạo và gán toàn bộ chỉ số cơ bản từ tham số.
            isInitialized = true;
            monsterType = type;
            might = mightVal;
            speed = speedVal;
            soulPower = soulVal;
            currentSoulPower = soulVal;
            immuneToGun = gunImmunity;

            // Nếu có truyền mức máu dương thì dùng trực tiếp; ngược lại chọn máu mặc định theo loại quái.
            if (healthVal > 0)
            {
                maxHealth = healthVal;
            }
            else
            {
                switch (type)
                {
                    case MonsterType.Minion:
                        maxHealth = 1;
                        break;
                    case MonsterType.Ghost:
                        maxHealth = 6;
                        break;
                    case MonsterType.Maniac:
                        maxHealth = 10;
                        break;
                    default:
                        maxHealth = 6;
                        break;
                }
            }

            // Nạp đầy máu hiện tại theo mức tối đa mới và thông báo giá trị linh hồn ban đầu.
            currentHealth = maxHealth;
            OnSoulPowerChanged?.Invoke(currentSoulPower);
        }

        // Cập nhật phòng hiện tại của quái, đồng thời dời transform và phát sự kiện đổi phòng nếu khác phòng cũ.
        public void SetCurrentRoom(RoomZone room)
        {
            // Lưu phòng trước đó để so sánh xem quái có thực sự di chuyển sang phòng mới không.
            RoomZone previous = currentRoom;
            currentRoom = room;
            // Di chuyển vị trí thế giới ngay nếu không bị trì hoãn visual trong Play Mode.
            if (room != null && (!Application.isPlaying || !deferVisualMoveAndDeath))
            {
                transform.position = room.GetCenterPosition();
            }
            // Phát sự kiện OnRoomChanged nếu phòng mới khác phòng cũ.
            if (previous != currentRoom)
            {
                OnRoomChanged?.Invoke(previous, currentRoom);
            }
        }

        public void TakeDamage(int amount) // Hàm trừ máu quái vật khi nhận sát thương và kiểm tra miễn nhiễm súng
        {
            if (!isInitialized) // Kiểm tra nếu chỉ số máu và linh hồn của quái chưa được khởi tạo
            {
                currentHealth = maxHealth; // Nạp đầy máu hiện tại bằng mức máu tối đa trước khi trừ
                currentSoulPower = soulPower; // Khởi tạo sức mạnh linh hồn hiện tại bằng giá trị gốc
                isInitialized = true; // Đánh dấu quái đã khởi tạo xong chỉ số để không đặt lại lần sau
            }

            if (amount <= 0 || currentHealth <= 0) // Kiểm tra nếu lượng sát thương không dương hoặc quái đã hết máu
                return; // Thoát sớm vì không thể gây thêm sát thương hợp lệ

            // Maniac miễn nhiễm đạn và đòn thường, chỉ bị hạ bởi bẫy đèn chùm (999 sát thương)
            if (immuneToGun && amount < 999) // Nếu quái miễn nhiễm súng và lượng sát thương nhỏ hơn ngưỡng bẫy (999)
            {
                // Ghi cảnh báo nhắc người chơi dụ Maniac vào bẫy ở Hầm Rượu rồi thoát sớm.
                Debug.LogWarning($"[MonsterStats] {monsterType} shrugs off standard damage! (Immune to Gun). Lure him to the Wine Cellar!");
                return;
            }

            // Trừ máu hiện tại, ghi log và thông báo thay đổi máu cho UI/listener.
            currentHealth -= amount;
            Debug.Log($"[MonsterStats] {monsterType} took {amount} damage! Current HP: {currentHealth}/{maxHealth}");
            OnHealthChanged?.Invoke(currentHealth);

            // Kiểm tra điều kiện quái bị hạ gục khi máu về 0 hoặc âm.
            if (currentHealth <= 0)
            {
                // Kẹp máu về 0 để không hiển thị số âm.
                currentHealth = 0;
                Debug.Log($"[MonsterStats] {monsterType} has been DEFEATED!");
                // Phát sự kiện quái đã chết cho các hệ thống theo dõi kịch bản và chiến thắng.
                OnMonsterDied?.Invoke();

                // Tắt collider ngay để quái không tiếp tục chặn hoặc kích hoạt va chạm.
                Collider2D col = GetComponent<Collider2D>();
                if (col != null) col.enabled = false;

                // Nếu đang trì hoãn visual trong lúc diễn hoạt giao tranh thì chỉ đánh dấu chờ dọn dẹp.
                if (Application.isPlaying && deferVisualMoveAndDeath)
                {
                    hasPendingDeathVisualCleanup = true;
                }
                else if (monsterType == MonsterType.Minion)
                {
                    // Tay sai (Minion) bị tiêu diệt sẽ hủy luôn GameObject.
                    Destroy(gameObject);
                }
                else
                {
                    // Boss bị hạ thì ẩn Renderer ngay để kết thúc hiển thị.
                    Renderer rend = GetComponent<Renderer>();
                    if (rend != null) rend.enabled = false;
                }
            }
        }

        // Cộng thêm Sức Mạnh Linh Hồn cho Ác Linh (tối đa 5) và kích hoạt thua ngay nếu đạt mốc 5.
        public void AddSoulPower(int amount)
        {
            // Bỏ qua nếu giá trị cộng thêm không dương.
            if (amount <= 0)
                return;

            // Đảm bảo các chỉ số hiện tại đã được khởi tạo trước khi cộng.
            if (!isInitialized)
            {
                currentSoulPower = soulPower;
                currentHealth = maxHealth;
                isInitialized = true;
            }

            // Cộng dồn và giới hạn Sức Mạnh Linh Hồn tối đa ở mức 5.
            currentSoulPower += amount;
            currentSoulPower = Mathf.Min(currentSoulPower, 5);
            Debug.Log($"[MonsterStats] Ghost Soul Power increased by {amount}! Current Soul Power: {currentSoulPower}/5");
            // Thông báo thay đổi linh hồn cho UI.
            OnSoulPowerChanged?.Invoke(currentSoulPower);

            // Điều kiện thắng của Boss Ác Linh: nếu chạm mốc 5 Sức Mạnh Linh Hồn thì kích hoạt Game Over ngay.
            if (monsterType == MonsterType.Ghost && currentSoulPower >= 5)
            {
                if (HauntedMansion.Core.GameManager.Instance != null && HauntedMansion.Core.GameManager.Instance.CurrentPhase != HauntedMansion.Core.GamePhase.GameOver)
                {
                    Debug.LogWarning("[MonsterStats] Ghost reached 5 Soul Power! Evil triumphs!");
                    HauntedMansion.Core.GameManager.Instance.TriggerGameOver(Player.StatType.Sanity, "Ác Linh đã hấp thụ đủ 5 Sức Mạnh Linh Hồn để thống trị dinh thự!");
                }
            }
        }

        // Gán trực tiếp Sức Mạnh Linh Hồn (kẹp trong khoảng 0..5) và kiểm tra điều kiện thua nếu Ghost đạt 5.
        public void SetSoulPower(int value)
        {
            // Khởi tạo dữ liệu gốc nếu object chưa chạy qua Awake.
            if (!isInitialized)
            {
                currentSoulPower = soulPower;
                currentHealth = maxHealth;
                isInitialized = true;
            }

            // Kẹp giá trị trong khoảng hợp lệ [0, 5] và phát sự kiện cập nhật.
            currentSoulPower = Mathf.Clamp(value, 0, 5);
            Debug.Log($"[MonsterStats] Ghost Soul Power set to {currentSoulPower}/5");
            OnSoulPowerChanged?.Invoke(currentSoulPower);

            // Điều kiện thắng của Boss Ác Linh: đạt đủ 5 Sức Mạnh Linh Hồn sẽ gây Game Over ngay lập tức.
            if (monsterType == MonsterType.Ghost && currentSoulPower >= 5)
            {
                if (HauntedMansion.Core.GameManager.Instance != null && HauntedMansion.Core.GameManager.Instance.CurrentPhase != HauntedMansion.Core.GamePhase.GameOver)
                {
                    Debug.LogWarning("[MonsterStats] Ghost reached 5 Soul Power! Evil triumphs!");
                    HauntedMansion.Core.GameManager.Instance.TriggerGameOver(Player.StatType.Sanity, "Ác Linh đã hấp thụ đủ 5 Sức Mạnh Linh Hồn để thống trị dinh thự!");
                }
            }
        }

        // Làm choáng quái trong số lượt chỉ định (giữ số lượt lớn hơn nếu đang choáng sẵn).
        public void Stun(int turns = 1)
        {
            isStunned = true;
            // Lấy giá trị lớn nhất để hiệu ứng choáng ngắn hơn không ghi đè mất thời gian choáng dài hơn.
            stunTurnsRemaining = Mathf.Max(stunTurnsRemaining, turns);
            Debug.Log($"[MonsterStats] {monsterType} is STUNNED for {stunTurnsRemaining} turn(s)!");
            // Phát sự kiện báo quái bắt đầu bị choáng.
            OnStunStateChanged?.Invoke(true);
        }

        // Giảm số lượt choáng đi 1 mỗi lượt quái và gỡ trạng thái choáng khi hết lượt.
        public void TickStun()
        {
            // Bỏ qua nếu quái hiện không bị choáng.
            if (!isStunned)
                return;

            // Trừ 1 lượt choáng còn lại.
            stunTurnsRemaining--;
            // Nếu đã hết thời gian choáng thì trả quái về trạng thái bình thường và phát sự kiện.
            if (stunTurnsRemaining <= 0)
            {
                isStunned = false;
                stunTurnsRemaining = 0;
                Debug.Log($"[MonsterStats] {monsterType} is no longer stunned.");
                OnStunStateChanged?.Invoke(false);
            }
            else
            {
                // Ngược lại chỉ ghi log số lượt choáng còn lại.
                Debug.Log($"[MonsterStats] {monsterType} is still stunned. Turns left: {stunTurnsRemaining}");
            }
        }
    }
}
