using System;
using UnityEngine;
using HauntedMansion.Items;

namespace HauntedMansion.Player
{
    public enum StatType
    {
        Might,
        Sanity,
        Speed
    }

    [System.Serializable]
    public struct PlayerStatsSnapshot
    {
        public int might;
        public int sanity;
        public int speed;
        public Vector3 position;

        public PlayerStatsSnapshot(int might, int sanity, int speed, Vector3 position)
        {
            this.might = might;
            this.sanity = sanity;
            this.speed = speed;
            this.position = position;
        }
    }

    public class PlayerStats : MonoBehaviour
    {
        [Header("Starting Stats")]
        [SerializeField] private int initialMight = 3;
        [SerializeField] private int initialSanity = 3;
        [SerializeField] private int initialSpeed = 3;

        private int currentMight;
        private int currentSanity;
        private int currentSpeed;
        private bool isDead = false;
        private InventoryManager boundInventory;
        private int lastSpeedBonus = 0;

        public int Might => currentMight;
        public int Sanity => currentSanity;
        public int Speed => currentSpeed;
        public int EffectiveSpeed => GetEffectiveSpeed(InventoryManager.Instance);
        public bool IsDead => isDead;

        public event Action<int, int, int> OnStatsChanged;
        public event Action<StatType> OnPlayerDied;

        private void Awake()
        {
            ResetStats();
        }

        private void Start()
        {
            BindInventoryEvents();
        }

        private void OnEnable()
        {
            BindInventoryEvents();
        }

        private void OnDestroy()
        {
            UnbindInventoryEvents();
        }

        public int GetEffectiveSpeed(InventoryManager inventory)
        {
            if (isDead)
                return 0;

            int bonus = inventory != null ? inventory.SpeedBonus : 0;
            return Mathf.Max(0, currentSpeed + bonus);
        }

        public void BindInventoryEvents(InventoryManager inventory = null)
        {
            InventoryManager target = inventory != null ? inventory : InventoryManager.Instance;
            if (boundInventory == target)
                return;

            UnbindInventoryEvents();
            boundInventory = target;
            if (boundInventory != null)
            {
                lastSpeedBonus = boundInventory.SpeedBonus;
                boundInventory.OnInventoryChanged += HandleInventoryChanged;
            }
        }

        private void UnbindInventoryEvents()
        {
            if (boundInventory != null)
            {
                boundInventory.OnInventoryChanged -= HandleInventoryChanged;
                boundInventory = null;
            }
        }

        private void HandleInventoryChanged()
        {
            int newBonus = boundInventory != null ? boundInventory.SpeedBonus : 0;
            if (newBonus != lastSpeedBonus)
            {
                lastSpeedBonus = newBonus;
                NotifyStatsChanged();
            }
        }

        public void ResetStats()
        {
            currentMight = Mathf.Max(1, initialMight);
            currentSanity = Mathf.Max(1, initialSanity);
            currentSpeed = Mathf.Max(1, initialSpeed);
            isDead = false;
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

                case StatType.Sanity:
                    currentSanity -= amount;
                    Debug.Log($"[PlayerStats] Took {amount} Sanity damage. Remaining Sanity: {currentSanity}");
                    if (currentSanity <= 0)
                    {
                        currentSanity = 0;
                        TriggerDeath(StatType.Sanity);
                    }
                    break;

                case StatType.Speed:
                    currentSpeed -= amount;
                    Debug.Log($"[PlayerStats] Took {amount} Speed damage. Remaining Speed: {currentSpeed}");
                    if (currentSpeed <= 0)
                    {
                        currentSpeed = 0;
                        TriggerDeath(StatType.Speed);
                    }
                    break;
            }

            NotifyStatsChanged();
        }

        public void Heal(StatType type, int amount)
        {
            if (isDead || amount <= 0)
                return;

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

            NotifyStatsChanged();
        }

        public void ModifyStat(StatType type, int delta)
        {
            if (delta < 0)
                TakeDamage(type, -delta);
            else if (delta > 0)
                Heal(type, delta);
        }

        private void TriggerDeath(StatType cause)
        {
            if (isDead)
                return;

            isDead = true;
            Debug.LogWarning($"[PlayerStats] Player DIED! Cause: {cause} reached 0.");
            OnPlayerDied?.Invoke(cause);
        }

        private void NotifyStatsChanged()
        {
            OnStatsChanged?.Invoke(currentMight, currentSanity, currentSpeed);
        }

        public PlayerStatsSnapshot CreateSnapshot()
        {
            return new PlayerStatsSnapshot(currentMight, currentSanity, currentSpeed, transform.position);
        }

        public void RestoreSnapshot(PlayerStatsSnapshot snapshot)
        {
            currentMight = snapshot.might;
            currentSanity = snapshot.sanity;
            currentSpeed = snapshot.speed;
            transform.position = snapshot.position;
            isDead = false;
            NotifyStatsChanged();
            Debug.Log($"[PlayerStats] Restored snapshot: Might={currentMight}, Sanity={currentSanity}, Speed={currentSpeed}");
        }
    }
}
