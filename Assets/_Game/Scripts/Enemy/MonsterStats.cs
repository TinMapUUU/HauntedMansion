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

        public MonsterType Type => monsterType;
        public int Might => might;
        public int Speed => speed;
        public int SoulPower => currentSoulPower;
        public int Health => currentHealth;
        public bool ImmuneToGun => immuneToGun;
        public bool IsStunned => isStunned;
        public int StunTurnsRemaining => stunTurnsRemaining;
        public RoomZone CurrentRoom => currentRoom;

        public event Action<int> OnHealthChanged;
        public event Action<int> OnSoulPowerChanged;
        public event Action<bool> OnStunStateChanged;
        public event Action OnMonsterDied;

        private void Awake()
        {
            currentHealth = maxHealth;
            currentSoulPower = soulPower;
        }

        public void Configure(MonsterType type, int mightVal, int speedVal, int soulVal, bool gunImmunity, int healthVal = -1)
        {
            monsterType = type;
            might = mightVal;
            speed = speedVal;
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
        }

        public void SetCurrentRoom(RoomZone room)
        {
            currentRoom = room;
            if (room != null)
            {
                transform.position = room.GetCenterPosition();
            }
        }

        public void TakeDamage(int amount)
        {
            if (amount <= 0 || currentHealth <= 0)
                return;

            // Maniac is immune to standard bullets/attacks (can only be defeated by chandelier trap = 999 damage)
            if (immuneToGun && amount < 999)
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

                if (monsterType == MonsterType.Minion)
                {
                    Destroy(gameObject);
                }
                else
                {
                    // For boss, deactivate collider and visual so it doesn't block player
                    Collider2D col = GetComponent<Collider2D>();
                    if (col != null) col.enabled = false;
                    Renderer rend = GetComponent<Renderer>();
                    if (rend != null) rend.enabled = false;
                }
            }
        }

        public void AddSoulPower(int amount)
        {
            if (amount <= 0)
                return;

            currentSoulPower += amount;
            Debug.Log($"[MonsterStats] Ghost Soul Power increased by {amount}! Current Soul Power: {currentSoulPower}/5");
            OnSoulPowerChanged?.Invoke(currentSoulPower);

            if (currentSoulPower >= 5)
            {
                Debug.LogWarning("[MonsterStats] Ghost reached 5 Soul Power! Ghost wins, triggering Game Over.");
                if (HauntedMansion.Core.GameManager.Instance != null)
                {
                    HauntedMansion.Core.GameManager.Instance.TriggerGameOver(
                        HauntedMansion.Player.StatType.Sanity,
                        "Ghost đã hấp thụ đủ 5 linh hồn để thống trị dinh thự!");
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
