using System;
using UnityEngine;
using HauntedMansion.Core;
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
        public MonsterType monsterType;
        public bool isRanged;
        public bool isAmbush;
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
        /// Executes a dice duel between Player and Monster (close or ranged 1–2 rooms).
        /// - Guns have infinite ammo (usingGun defaults to activeInv.HasGun).
        /// - Ghost: Player duels using SANITY (+ gun bonus). With gun, salt bullets deal direct damage; without gun, 0 damage pushback.
        /// - Maniac: Player duels using MIGHT (+ gun bonus). Maniac is immune to bullets (0 damage), pushed back 2 rooms on player win!
        /// - Minion: Player duels using MIGHT (+ gun bonus), BaseDamage (2) + Delta.
        /// </summary>
        public DuelResult ExecuteDuel(
            PlayerStats player,
            MonsterStats monster,
            PlayerRoomTracker playerTracker,
            PlayerMovement playerMovement,
            InventoryManager inventory = null,
            bool? usingGun = null,
            bool isRanged = false)
        {
            bool isGhost = monster != null && monster.Type == MonsterType.Ghost;
            InventoryManager activeInv = inventory != null ? inventory : InventoryManager.Instance;
            bool gunUsed = usingGun ?? (activeInv != null && activeInv.HasGun);

            int playerBonusDice = (activeInv != null && gunUsed) ? activeInv.GunBonusDice : 0;
            int playerBaseStat = isGhost ? (player != null ? player.Sanity : 3) : (player != null ? player.Might : 3);
            int playerDiceCount = Mathf.Max(1, playerBaseStat + playerBonusDice);

            int monsterDiceCount = Mathf.Max(1, monster != null ? monster.Might : 3);

            string rollLabel = isGhost ? "Player Sanity Combat Roll" : "Player Might Combat Roll";
            int playerRoll = DiceSystem.RollTotal(playerDiceCount, rollLabel, out int[] playerRolls);
            int monsterRoll = DiceSystem.RollTotal(monsterDiceCount, "Monster Combat Roll", out int[] monsterRolls);

            return ExecuteDuelWithRolls(
                player, monster, playerTracker, playerMovement,
                playerRoll, monsterRoll, activeInv, null,
                playerRolls, monsterRolls, gunUsed,
                isRanged: isRanged, isAmbush: false);
        }

        /// <summary>
        /// Boss Ambush 2-sided Dice Duel (when Boss catches Player on Monster Turn):
        /// - Maniac: Might vs Might
        /// - Ghost: Sanity vs Ghost Might (Sanity duel)
        /// - If Boss wins: Player takes Max(0, Delta - ArmorReduction) to Might (Maniac) or Sanity (Ghost).
        /// - If Player wins: Player fends off the ambush (0 damage to Boss, Boss pushed back 2 rooms).
        /// </summary>
        public DuelResult ExecuteBossAmbushDuel(
            PlayerStats player,
            MonsterStats monster,
            PlayerRoomTracker playerTracker,
            PlayerMovement playerMovement = null,
            InventoryManager inventory = null,
            MansionGraph graph = null,
            int? forcedPlayerRoll = null,
            int? forcedMonsterRoll = null)
        {
            bool isGhost = monster != null && monster.Type == MonsterType.Ghost;
            InventoryManager activeInv = inventory != null ? inventory : InventoryManager.Instance;

            int playerDiceCount = Mathf.Max(1, isGhost ? (player != null ? player.Sanity : 3) : (player != null ? player.Might : 3));
            int monsterDiceCount = Mathf.Max(1, monster != null ? monster.Might : 3);

            int[] playerRolls;
            int playerRoll;
            if (forcedPlayerRoll.HasValue)
            {
                playerRoll = Mathf.Max(0, forcedPlayerRoll.Value);
                playerRolls = DecomposeTotalToFaces(playerRoll);
            }
            else
            {
                string rollLabel = isGhost ? "Player Sanity Ambush Defense Roll" : "Player Might Ambush Defense Roll";
                playerRoll = DiceSystem.RollTotal(playerDiceCount, rollLabel, out playerRolls);
            }

            int[] monsterRolls;
            int monsterRoll;
            if (forcedMonsterRoll.HasValue)
            {
                monsterRoll = Mathf.Max(0, forcedMonsterRoll.Value);
                monsterRolls = DecomposeTotalToFaces(monsterRoll);
            }
            else
            {
                monsterRoll = DiceSystem.RollTotal(monsterDiceCount, "Boss Ambush Attack Roll", out monsterRolls);
            }

            return ExecuteDuelWithRolls(
                player, monster, playerTracker, playerMovement,
                playerRoll, monsterRoll, activeInv, graph,
                playerRolls, monsterRolls, usingGun: false,
                isRanged: false, isAmbush: true);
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
            bool? usingGun = null,
            bool isRanged = false,
            bool isAmbush = false)
        {
            if (playerMovement != null)
            {
                playerMovement.SetMovementLocked(true);
            }

            MonsterType mType = monster != null ? monster.Type : MonsterType.Minion;
            string monsterVn = VietnameseLocalization.GetMonsterDisplayName(mType);

            DuelResult result = new DuelResult
            {
                playerRoll = playerRoll,
                monsterRoll = monsterRoll,
                playerRolls = playerRolls ?? DecomposeTotalToFaces(playerRoll),
                monsterRolls = monsterRolls ?? DecomposeTotalToFaces(monsterRoll),
                delta = Mathf.Abs(playerRoll - monsterRoll),
                monsterType = mType,
                isRanged = isRanged,
                isAmbush = isAmbush
            };

            RoomZone playerRoom = playerTracker != null ? playerTracker.CurrentRoom : null;
            MansionGraph activeGraph = graph != null ? graph : MansionGraph.Instance;
            InventoryManager activeInv = inventory != null ? inventory : InventoryManager.Instance;

            bool isGhost = mType == MonsterType.Ghost;
            bool isGunImmune = monster != null && monster.ImmuneToGun;
            bool gunUsed = usingGun ?? (activeInv != null && activeInv.HasGun);

            if (playerRoll > monsterRoll)
            {
                // PLAYER WINS
                result.isPlayerWinner = true;
                result.isTie = false;

                if (isAmbush)
                {
                    // Defensive ambush repel: 0 damage, push Boss back 2 rooms
                    result.damage = 0;
                }
                else if (isGhost)
                {
                    if (gunUsed)
                    {
                        result.damage = 2 + result.delta;
                        monster.TakeDamage(result.damage);
                    }
                    else
                    {
                        result.damage = 0;
                    }
                }
                else if (isGunImmune)
                {
                    // Maniac is immune to bullets -> 0 damage, but pushed back 2 rooms!
                    result.damage = 0;
                }
                else
                {
                    result.damage = 2 + result.delta;
                    monster.TakeDamage(result.damage);
                }

                if (monster != null && monster.Health > 0 && activeGraph != null && playerRoom != null)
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

                string pushNote = result.monsterStunned
                    ? $" {monsterVn} bị đẩy lùi 2 phòng vào ngõ cụt và CHOÁNG 1 lượt!"
                    : (result.pushedBackToRoom != null ? $" {monsterVn} bị đẩy lùi 2 phòng!" : "");

                if (isAmbush)
                {
                    result.message = $"Đẩy lùi tập kích của {monsterVn}! ({playerRoll} vs {monsterRoll}).{pushNote}";
                }
                else if (isGhost)
                {
                    string dmgNote = gunUsed
                        ? $"Đạn muối gây {result.damage} sát thương trực tiếp lên Ác Linh!"
                        : "Đẩy lùi Ác Linh bằng Tinh Thần (0 sát thương).";
                    result.message = $"{(isRanged ? "Bắn tầm xa THẮNG" : "Đấu Tinh Thần THẮNG")}! ({playerRoll} vs {monsterRoll}). {dmgNote}{pushNote}";
                }
                else if (isGunImmune)
                {
                    result.message = $"{(isRanged ? "Bắn tầm xa" : "Nổ súng")} trúng {monsterVn} ({playerRoll} vs {monsterRoll})! Đạn gây 0 sát thương — hãy nhử hắn vào Hầm Rượu!{pushNote}";
                }
                else
                {
                    result.message = $"Người chơi THẮNG giao tranh! ({playerRoll} vs {monsterRoll}). {monsterVn} nhận {result.damage} sát thương.{pushNote}";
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
                string statVn = VietnameseLocalization.GetStatDisplayName(damageStat);
                if (player != null)
                {
                    player.TakeDamage(damageStat, result.damage);
                }

                string armorNote = armorReduction > 0 ? $" (Áo Giáp giảm {armorReduction} sát thương)." : ".";
                string actionLabel = isAmbush ? $"{monsterVn} tập kích THẮNG!" : $"{monsterVn} THẮNG giao tranh!";
                result.message = $"{actionLabel} ({monsterRoll} vs {playerRoll}). Bạn mất {result.damage} {statVn}{armorNote}";
            }
            else
            {
                // TIE / STANDOFF
                result.isPlayerWinner = false;
                result.isTie = true;
                result.damage = 0;
                result.message = $"HÒA XÚC XẮC! ({playerRoll} vs {monsterRoll}). Cả hai bên cầm chân nhau, không ai chịu sát thương.";
            }

            Debug.Log($"[DiceCombatSystem] {result.message}");

            OnDuelCompleted?.Invoke(result);

            if (playerMovement != null)
            {
                ModalInputLock.SyncPlayerMovementLock();
            }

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
