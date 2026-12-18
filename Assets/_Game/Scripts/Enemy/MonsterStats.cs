using System;
using UnityEngine;

namespace HauntedMansion.Enemy
{
    public enum MonsterType
    {
        Ghost,
        Maniac,
        Minion
    }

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

        public void SetDeferVisualUpdates(bool defer)
        {
            deferVisualMoveAndDeath = defer;
        }

        public void SyncVisualToCurrentRoom()
        {
            if (currentRoom != null)
            {
                transform.position = currentRoom.GetCenterPosition();
            }
        }

        public void FinalizeDeferredDeathVisuals()
        {
            hasPendingDeathVisualCleanup = false;
            if (currentHealth > 0)
                return;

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

        private void Awake()
        {
            currentHealth = maxHealth;
            currentSoulPower = soulPower;
            isInitialized = true;
        }

        public void Configure(MonsterType type, int mightVal, int speedVal, int soulVal, bool gunImmunity, int healthVal = -1)
        {
            isInitialized = true;
            monsterType = type;
            might = mightVal;
            speed = speedVal;
            soulPower = soulVal;
            currentSoulPower = soulVal;
            immuneToGun = gunImmunity;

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

            currentHealth = maxHealth;
            OnSoulPowerChanged?.Invoke(currentSoulPower);
        }

        public void SetCurrentRoom(RoomZone room)
        {
            RoomZone previous = currentRoom;
            currentRoom = room;
            if (room != null && (!Application.isPlaying || !deferVisualMoveAndDeath))
            {
                transform.position = room.GetCenterPosition();
            }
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
                Debug.LogWarning($"[MonsterStats] {monsterType} shrugs off standard damage! (Immune to Gun). Lure him to the Wine Cellar!");
                return;
            }

            currentHealth -= amount;
            Debug.Log($"[MonsterStats] {monsterType} took {amount} damage! Current HP: {currentHealth}/{maxHealth}");
            OnHealthChanged?.Invoke(currentHealth);

            if (currentHealth <= 0)
            {
                currentHealth = 0;
                Debug.Log($"[MonsterStats] {monsterType} has been DEFEATED!");
                OnMonsterDied?.Invoke();

                Collider2D col = GetComponent<Collider2D>();
                if (col != null) col.enabled = false;

                if (Application.isPlaying && deferVisualMoveAndDeath)
                {
                    hasPendingDeathVisualCleanup = true;
                }
                else if (monsterType == MonsterType.Minion)
                {
                    Destroy(gameObject);
                }
                else
                {
                    Renderer rend = GetComponent<Renderer>();
                    if (rend != null) rend.enabled = false;
                }
            }
        }

        public void AddSoulPower(int amount)
        {
            if (amount <= 0)
                return;

            if (!isInitialized)
            {
                currentSoulPower = soulPower;
                currentHealth = maxHealth;
                isInitialized = true;
            }

            currentSoulPower += amount;
            currentSoulPower = Mathf.Min(currentSoulPower, 5);
            Debug.Log($"[MonsterStats] Ghost Soul Power increased by {amount}! Current Soul Power: {currentSoulPower}/5");
            OnSoulPowerChanged?.Invoke(currentSoulPower);

            // Member A condition: If Ghost reaches 5 Soul Power, trigger immediate Game Over
            if (monsterType == MonsterType.Ghost && currentSoulPower >= 5)
            {
                if (HauntedMansion.Core.GameManager.Instance != null && HauntedMansion.Core.GameManager.Instance.CurrentPhase != HauntedMansion.Core.GamePhase.GameOver)
                {
                    Debug.LogWarning("[MonsterStats] Ghost reached 5 Soul Power! Evil triumphs!");
                    HauntedMansion.Core.GameManager.Instance.TriggerGameOver(Player.StatType.Sanity, "Ác Linh đã hấp thụ đủ 5 Sức Mạnh Linh Hồn để thống trị dinh thự!");
                }
            }
        }

        public void SetSoulPower(int value)
        {
            if (!isInitialized)
            {
                currentSoulPower = soulPower;
                currentHealth = maxHealth;
                isInitialized = true;
            }

            currentSoulPower = Mathf.Clamp(value, 0, 5);
            Debug.Log($"[MonsterStats] Ghost Soul Power set to {currentSoulPower}/5");
            OnSoulPowerChanged?.Invoke(currentSoulPower);

            // Member A condition: If Ghost reaches 5 Soul Power, trigger immediate Game Over
            if (monsterType == MonsterType.Ghost && currentSoulPower >= 5)
            {
                if (HauntedMansion.Core.GameManager.Instance != null && HauntedMansion.Core.GameManager.Instance.CurrentPhase != HauntedMansion.Core.GamePhase.GameOver)
                {
                    Debug.LogWarning("[MonsterStats] Ghost reached 5 Soul Power! Evil triumphs!");
                    HauntedMansion.Core.GameManager.Instance.TriggerGameOver(Player.StatType.Sanity, "Ác Linh đã hấp thụ đủ 5 Sức Mạnh Linh Hồn để thống trị dinh thự!");
                }
            }
        }

        public void Stun(int turns = 1)
        {
            isStunned = true;
            stunTurnsRemaining = Mathf.Max(stunTurnsRemaining, turns);
            Debug.Log($"[MonsterStats] {monsterType} is STUNNED for {stunTurnsRemaining} turn(s)!");
            OnStunStateChanged?.Invoke(true);
        }

        public void TickStun()
        {
            if (!isStunned)
                return;

            stunTurnsRemaining--;
            if (stunTurnsRemaining <= 0)
            {
                isStunned = false;
                stunTurnsRemaining = 0;
                Debug.Log($"[MonsterStats] {monsterType} is no longer stunned.");
                OnStunStateChanged?.Invoke(false);
            }
            else
            {
                Debug.Log($"[MonsterStats] {monsterType} is still stunned. Turns left: {stunTurnsRemaining}");
            }
        }
    }
}
