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
        public RoomZone surgedToRoom;
        public bool ghostDrainedSoulPower;
        public string droppedItemName;
        public RoomZone droppedToRoom;
        public MonsterType monsterType;
        public bool isRanged;
        public bool isAmbush;
        public string message;
        public Vector3 playerWorldPos;
        public Vector3 monsterWorldPosBeforeMove;
        public Vector3 monsterWorldPosAfterMove;
        public MonsterStats monsterRef;
        public bool usedGun;
        public bool gunWasImmune;
        public int armorBlocked;
        public StatType playerDamagedStat;
        public bool monsterDefeated;
        public bool playerDefeated;
    }

    public class DiceCombatSystem : MonoBehaviour
    {
        public static DiceCombatSystem Instance { get; private set; }

        public bool IsExecutingPlayModeDuel { get; private set; }

        public event Action<DuelResult> OnDuelCompleted; // Sự kiện phát ra kết quả chi tiết sau khi kết thúc một pha đấu xúc xắc

        public static void SetInstance(DiceCombatSystem instance) // Hàm cho phép gán lại Singleton Instance từ ngoài để hỗ trợ test
        {
            Instance = instance; // Cập nhật biến tĩnh Instance trỏ tới đối tượng DiceCombatSystem chỉ định
        }

        private void Awake() // Hàm vòng đời Unity chạy lúc khởi tạo để thiết lập mẫu Singleton
        {
            if (Instance == null) // Kiểm tra nếu chưa có thực thể DiceCombatSystem nào được gán
            {
                Instance = this; // Gán chính component này làm Singleton duy nhất quản lý giao tranh
            }
            else if (Instance != this) // Ngược lại, nếu đã tồn tại một Singleton khác không phải đối tượng này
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

            // Capture spatial snapshot BEFORE any SetCurrentRoom / TakeDamage mutation!
            result.playerWorldPos = playerTracker != null
                ? playerTracker.transform.position
                : (player != null ? player.transform.position : (playerRoom != null ? (Vector3)playerRoom.GetCenterPosition() : Vector3.zero));
            result.monsterWorldPosBeforeMove = monster != null
                ? monster.transform.position
                : (playerRoom != null ? (Vector3)playerRoom.GetCenterPosition() : Vector3.zero);
            result.monsterWorldPosAfterMove = result.monsterWorldPosBeforeMove;
            result.monsterRef = monster;
            result.usedGun = gunUsed;
            result.gunWasImmune = gunUsed && isGunImmune;

            bool deferredVisuals = Application.isPlaying && monster != null;
            if (deferredVisuals)
            {
                monster.SetDeferVisualUpdates(true);
                IsExecutingPlayModeDuel = true;
            }

            try
            {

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
                    // Maniac Wine Cellar Trap protection: if Player wins an Ambush defense inside Wine Cellar
                    // while a Chandelier Trap is armed in that room, stun Maniac in place instead of pushing him
                    // 2 rooms out of the trap zone!
                    bool stunManiacInWineCellar = isAmbush &&
                                                  mType == MonsterType.Maniac &&
                                                  VietnameseLocalization.NormalizeRoomKey(playerRoom.roomName) == "winecellar" &&
                                                  HasArmedWineCellarTrapInRoom(playerRoom);

                    if (stunManiacInWineCellar)
                    {
                        monster.Stun(1);
                        result.monsterStunned = true;
                        result.pushedBackToRoom = monster.CurrentRoom;
                    }
                    else
                    {
                        RoomZone retreatRoom = activeGraph.PushMonsterBack(monster.CurrentRoom, playerRoom, 2, out bool isDeadEnd); // Dùng đồ thị BFS đẩy lùi quái xa Player 2 phòng và kiểm tra ngõ cụt
                        result.pushedBackToRoom = retreatRoom; // Lưu lại phòng đích mà quái bị đẩy tới vào kết quả giao tranh
                        monster.SetCurrentRoom(retreatRoom); // Cập nhật vị trí phòng hiện tại của quái sang phòng vừa bị đẩy lùi

                        if (isDeadEnd) // Kiểm tra quái có bị ép lùi vào đường cụt không thể lùi tiếp không
                        {
                            monster.Stun(1); // Làm choáng quái 1 lượt vì bị đẩy lùi đụng tường ngõ cụt
                            result.monsterStunned = true; // Đánh dấu cờ quái bị choáng vào kết quả để thông báo cho người chơi
                        }
                    }
                }

                bool stunnedInPlaceWineCellar = isAmbush && // Xác định trường hợp đẩy lùi pha tập kích làm Maniac choáng ngay tại Hầm Rượu
                                                mType == MonsterType.Maniac && // kiểm tra đúng là đối thủ Boss Maniac (Kẻ Sát Nhân)
                                                result.monsterStunned && // và kết quả giao tranh vừa làm quái rơi vào trạng thái bị choáng
                                                result.pushedBackToRoom == playerRoom;

                string pushNote = stunnedInPlaceWineCellar
                    ? " Hắn bị CHOÁNG TẠI CHỖ ngay dưới Đèn Chùm Hầm Rượu!"
                    : (result.monsterStunned
                        ? $" {monsterVn} bị đẩy lùi 2 phòng vào ngõ cụt và CHOÁNG 1 lượt!"
                        : (result.pushedBackToRoom != null ? $" {monsterVn} bị đẩy lùi 2 phòng!" : ""));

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

                bool isBoss = mType == MonsterType.Maniac || mType == MonsterType.Ghost;
                int armorReduction = activeInv != null ? activeInv.ArmorReduction : 0;

                // Boss damage formula: max(1, 1 + delta - Armor) so Boss wins ALWAYS deal at least 1 damage!
                // Minion keeps max(0, delta - Armor).
                result.damage = isBoss
                    ? Mathf.Max(1, 1 + result.delta - armorReduction)
                    : Mathf.Max(0, result.delta - armorReduction);

                StatType damageStat = isGhost ? StatType.Sanity : StatType.Might;
                result.playerDamagedStat = damageStat;
                result.armorBlocked = Mathf.Max(0, armorReduction);
                string statVn = VietnameseLocalization.GetStatDisplayName(damageStat);
                if (player != null)
                {
                    player.TakeDamage(damageStat, result.damage);
                }

                // Ranged Miss Penalty: if Player loses a ranged Dice Duel, Boss surges 1 room closer!
                string surgeNote = "";
                if (isRanged && isBoss && monster != null && monster.Health > 0 && activeGraph != null && playerRoom != null && monster.CurrentRoom != null)
                {
                    var path = activeGraph.FindShortestPath(monster.CurrentRoom, playerRoom);
                    if (path != null && path.Count > 1)
                    {
                        monster.SetCurrentRoom(path[1]);
                        result.surgedToRoom = path[1];
                        surgeNote = $" {monsterVn} thừa cơ lao vọt tới gần bạn 1 phòng!";
                    }
                }

                // Ghost Ambush Soul Drain: Ghost drains +1 Soul Power directly whenever winning an Ambush duel!
                string soulDrainNote = "";
                if (isAmbush && isGhost && monster != null && monster.Health > 0)
                {
                    monster.AddSoulPower(1);
                    result.ghostDrainedSoulPower = true;
                    soulDrainNote = $" Ác Linh hút trực tiếp +1 Linh Hồn ({monster.SoulPower}/5)!";
                }

                // Heavy Boss Hit (delta >= 2): strip 1 non-starting item and drop it in another placed room (0% soft-lock)
                string dropNote = "";
                if (isBoss && result.delta >= 2 && activeInv != null && (player == null || !player.IsDead))
                {
                    if (activeInv.TryDropRandomNonStartingItem(playerRoom, out ItemData dropped, out RoomZone dropRoom, activeGraph))
                    {
                        string vnItem = VietnameseLocalization.GetItemDisplayName(dropped);
                        string vnRoom = dropRoom != null ? VietnameseLocalization.GetRoomDisplayName(dropRoom.roomName) : "Dinh Thự";
                        result.droppedItemName = vnItem;
                        result.droppedToRoom = dropRoom;
                        dropNote = $" Đòn chí mạng hất văng {vnItem} sang phòng {vnRoom}!";
                    }
                }

                string armorNote = armorReduction > 0 ? $" (Áo Giáp giảm {armorReduction} sát thương)." : ".";
                string actionLabel = isAmbush ? $"{monsterVn} tập kích THẮNG!" : $"{monsterVn} THẮNG giao tranh!";
                result.message = $"{actionLabel} ({monsterRoll} vs {playerRoll}). Bạn mất {result.damage} {statVn}{armorNote}{surgeNote}{soulDrainNote}{dropNote}";
            }
            else
            {
                // TIE / STANDOFF
                result.isPlayerWinner = false;
                result.isTie = true;
                result.damage = 0;
                result.message = $"HÒA XÚC XẮC! ({playerRoll} vs {monsterRoll}). Cả hai bên cầm chân nhau, không ai chịu sát thương.";
            }

            result.monsterDefeated = monster != null && monster.Health <= 0;
            result.playerDefeated = (player != null && player.IsDead) || (isGhost && monster != null && monster.SoulPower >= 5);
            if (monster != null && monster.CurrentRoom != null)
            {
                result.monsterWorldPosAfterMove = monster.CurrentRoom.GetCenterPosition();
            }

            Debug.Log($"[DiceCombatSystem] {result.message}");

            OnDuelCompleted?.Invoke(result);

            if (playerMovement != null)
            {
                ModalInputLock.SyncPlayerMovementLock();
            }

            return result;
            }
            finally
            {
                if (deferredVisuals && monster != null)
                {
                    monster.SetDeferVisualUpdates(false);
                }
                IsExecutingPlayModeDuel = false;
            }
        }

        private static bool HasArmedWineCellarTrapInRoom(RoomZone room)
        {
            if (room == null)
                return false;

            HauntedMansion.Scenario.WineCellarTrap[] traps = FindObjectsByType<HauntedMansion.Scenario.WineCellarTrap>(FindObjectsInactive.Exclude);
            foreach (var t in traps)
            {
                if (t == null || t.IsTriggered)
                    continue;
                RoomZone trapRoom = t.GetComponentInParent<RoomZone>() ?? t.GetComponentInParent<RoomPiece>()?.GetRoomZone();
                if (trapRoom == room || trapRoom == null)
                    return true;
            }
            return false;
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
