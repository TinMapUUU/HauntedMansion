using System;
using UnityEngine;
using HauntedMansion.Dice;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;

namespace HauntedMansion.Combat
{
    [System.Serializable]
    public struct DuelResult
    {
        public bool isPlayerWinner;
        public bool isTie;
        public int playerRoll;
        public int monsterRoll;
        public int[] playerRolls;
        public int[] monsterRolls;
        public int delta;
        public int damage;
        public bool monsterStunned;
        public RoomZone pushedBackToRoom;
        public string message;
    }

    public class DiceCombatSystem : MonoBehaviour
    {
        public static DiceCombatSystem Instance { get; private set; }

        public event Action<DuelResult> OnDuelCompleted;

        public static void SetInstance(DiceCombatSystem instance)
        {
            Instance = instance;
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// Executes a dice duel between Player and Monster.
        /// - If Monster is Ghost: Player duels using SANITY. If player has a gun, salt bullets deal direct damage; otherwise Ghost is pushed back 2 rooms safely.
        /// - If Monster is Maniac/Minion: Player duels using MIGHT.
        /// Resolves damage, pushback (2 rooms avoiding player), dead-end stun, and armor reduction.
        /// </summary>
        public DuelResult ExecuteDuel(PlayerStats player, MonsterStats monster, PlayerRoomTracker playerTracker, PlayerMovement playerMovement, InventoryManager inventory = null, bool? usingGun = null)
        {
            bool isGhost = monster != null && monster.Type == MonsterType.Ghost;
            InventoryManager activeInv = inventory != null ? inventory : InventoryManager.Instance;
            bool gunUsed = usingGun ?? (activeInv != null && activeInv.HasGun && activeInv.GunAmmo > 0);

            // 1. Calculate player dice count (Sanity for Ghost, Might for others + Weapon bonus)
            int playerBonusDice = (activeInv != null && gunUsed) ? activeInv.GunBonusDice : 0;
            int playerBaseStat = isGhost ? (player != null ? player.Sanity : 3) : (player != null ? player.Might : 3);
            int playerDiceCount = Mathf.Max(1, playerBaseStat + playerBonusDice);

            // 2. Monster dice count (Monster Might)
            int monsterDiceCount = Mathf.Max(1, monster != null ? monster.Might : 3);

            // 3. Roll special D6 dice [0, 0, 1, 1, 1, 2]
            string rollLabel = isGhost ? "Player Sanity Combat Roll" : "Player Might Combat Roll";
            int playerRoll = DiceSystem.RollTotal(playerDiceCount, rollLabel, out int[] playerRolls);
            int monsterRoll = DiceSystem.RollTotal(monsterDiceCount, "Monster Combat Roll", out int[] monsterRolls);

            return ExecuteDuelWithRolls(player, monster, playerTracker, playerMovement, playerRoll, monsterRoll, activeInv, null, playerRolls, monsterRolls, gunUsed);
        }

        /// <summary>
        /// Resolves a duel with specified rolls. Used for deterministic testing and duel resolution.
        /// </summary>
        public DuelResult ExecuteDuelWithRolls(
            PlayerStats player, 
            MonsterStats monster, 
            PlayerRoomTracker playerTracker, 
            PlayerMovement playerMovement, 
            int playerRoll, 
            int monsterRoll,
            InventoryManager inventory = null,
            MansionGraph graph = null,
            int[] playerRolls = null,
            int[] monsterRolls = null,
            bool? usingGun = null)
        {
            if (playerMovement != null)
            {
                playerMovement.SetMovementLocked(true);
            }

            DuelResult result = new DuelResult
            {
                playerRoll = playerRoll,
                monsterRoll = monsterRoll,
                playerRolls = playerRolls ?? DecomposeTotalToFaces(playerRoll),
                monsterRolls = monsterRolls ?? DecomposeTotalToFaces(monsterRoll),
                delta = Mathf.Abs(playerRoll - monsterRoll)
            };

            RoomZone playerRoom = playerTracker != null ? playerTracker.CurrentRoom : null;
            MansionGraph activeGraph = graph != null ? graph : MansionGraph.Instance;
            InventoryManager activeInv = inventory != null ? inventory : InventoryManager.Instance;

            bool isGhost = monster != null && monster.Type == MonsterType.Ghost;
            bool gunUsed = usingGun ?? (activeInv != null && activeInv.HasGun && activeInv.GunAmmo > 0);

            if (playerRoll > monsterRoll)
            {
                // PLAYER WINS
                result.isPlayerWinner = true;
                result.isTie = false;

                if (isGhost)
                {
                    // Ghost combat rule:
                    // If player has Gun with ammo (salt bullets) -> damages Ghost directly!
                    // If player has NO Gun or no ammo -> pure Sanity banishment pushback, Ghost takes 0 damage.
                    if (gunUsed)
                    {
                        result.damage = 2 + result.delta; // Base (2) + Delta
                        monster.TakeDamage(result.damage);
                    }
                    else
                    {
                        result.damage = 0;
                    }
                }
                else
                {
                    result.damage = 2 + result.delta; // BaseDamage (2) + Delta
                    monster.TakeDamage(result.damage);
                }

                // If monster survives (or Ghost is banished), push back 2 rooms avoiding player room
                if (monster.Health > 0 && activeGraph != null && playerRoom != null)
                {
                    RoomZone retreatRoom = activeGraph.PushMonsterBack(monster.CurrentRoom, playerRoom, 2, out bool isDeadEnd);
                    result.pushedBackToRoom = retreatRoom;
                    monster.SetCurrentRoom(retreatRoom);

                    if (isDeadEnd)
                    {
                        monster.Stun(1);
                        result.monsterStunned = true;
                    }
                }

                if (isGhost)
                {
                    result.message = $"Player WINS Sanity duel against Ghost! ({playerRoll} vs {monsterRoll}). " +
                                     (gunUsed ? $"Salt bullets inflict {result.damage} damage directly to Ghost!" : "Ghost is warded off without physical damage.") +
                                     (result.monsterStunned ? " Ghost is pushed back 2 rooms and STUNNED in a dead end!" : (result.pushedBackToRoom != null ? " Ghost is pushed back 2 rooms, creating safe space." : "."));
                }
                else
                {
                    result.message = $"Player WINS duel! ({playerRoll} vs {monsterRoll}). Monster takes {result.damage} damage" +
                                     (result.monsterStunned ? " and is STUNNED in a dead end!" : (result.pushedBackToRoom != null ? " and is pushed back 2 rooms." : "."));
                }
            }
            else if (monsterRoll > playerRoll)
            {
                // MONSTER WINS
                result.isPlayerWinner = false;
                result.isTie = false;

                int armorReduction = activeInv != null ? activeInv.ArmorReduction : 0;
                result.damage = Mathf.Max(0, result.delta - armorReduction);

                StatType damageStat = isGhost ? StatType.Sanity : StatType.Might;
                player.TakeDamage(damageStat, result.damage);

                result.message = (isGhost ? "Ghost WINS duel!" : "Monster WINS duel!") +
                                 $" ({monsterRoll} vs {playerRoll}). Player takes {result.damage} damage" +
                                 (armorReduction > 0 ? $" (Armor reduced damage by {armorReduction})." : ".");
            }
            else
            {
                // TIE / STANDOFF
                result.isPlayerWinner = false;
                result.isTie = true;
                result.damage = 0;
                result.message = $"Duel resulted in a TIE! ({playerRoll} vs {monsterRoll}). Both fighters stand off.";
            }

            Debug.Log($"[DiceCombatSystem] {result.message}");

            if (playerMovement != null)
            {
                playerMovement.SetMovementLocked(false);
            }

            OnDuelCompleted?.Invoke(result);
            return result;
        }

        private static int[] DecomposeTotalToFaces(int total)
        {
            if (total <= 0)
                return new[] { 0 };

            int twos = total / 2;
            int ones = total % 2;
            int[] faces = new int[twos + ones];
            for (int i = 0; i < twos; i++) faces[i] = 2;
            if (ones > 0) faces[twos] = 1;
            return faces;
        }
    }
}
