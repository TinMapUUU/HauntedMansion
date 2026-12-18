using System;
using UnityEngine;
using HauntedMansion.Core;
using HauntedMansion.Dice;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;

namespace HauntedMansion.Combat
{
    // Cấu trúc lưu toàn bộ kết quả chi tiết của một pha đấu xúc xắc giữa người chơi và quái vật.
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

    // Hệ thống Singleton xử lý toàn bộ logic giao tranh xúc xắc (cận chiến, bắn tầm xa và phòng thủ tập kích Boss).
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
                // Hủy GameObject trùng lặp để chỉ còn một hệ thống giao tranh duy nhất
                Destroy(gameObject);
            }
        }

        // Xóa tham chiếu Singleton khi chính đối tượng này bị phá hủy.
        private void OnDestroy()
        {
            // Chỉ gán null nếu biến tĩnh đang trỏ tới chính component này
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // Thực hiện một trận đấu xúc xắc giữa người chơi và quái vật (cận chiến hoặc bắn tầm xa 1-2 phòng).
        // - Súng có đạn vô hạn (usingGun mặc định lấy từ activeInv.HasGun).
        // - Ghost: người chơi đấu bằng Tinh Thần (+ thưởng súng); có súng bắn đạn muối gây sát thương trực tiếp, không có súng chỉ đẩy lùi.
        // - Maniac: người chơi đấu bằng Sức Mạnh (+ thưởng súng); miễn nhiễm đạn (0 sát thương) nhưng vẫn bị đẩy lùi 2 phòng khi thua.
        // - Minion: người chơi đấu bằng Sức Mạnh (+ thưởng súng), sát thương cơ bản 2 + độ chênh lệch.
        public DuelResult ExecuteDuel(
            PlayerStats player,
            MonsterStats monster,
            PlayerRoomTracker playerTracker,
            PlayerMovement playerMovement,
            InventoryManager inventory = null,
            bool? usingGun = null,
            bool isRanged = false)
        {
            // Xác định đối thủ có phải Ác Linh (Ghost) để chọn đúng chỉ số đấu (Tinh Thần hay Sức Mạnh)
            bool isGhost = monster != null && monster.Type == MonsterType.Ghost;
            // Lấy túi đồ truyền vào hoặc fallback sang Singleton InventoryManager
            InventoryManager activeInv = inventory != null ? inventory : InventoryManager.Instance;
            // Xác định lượt đánh này có dùng súng hay không (mặc định theo việc túi đồ có súng)
            bool gunUsed = usingGun ?? (activeInv != null && activeInv.HasGun);

            // Cộng thêm xúc xắc thưởng từ súng nếu người chơi thực sự nổ súng
            int playerBonusDice = (activeInv != null && gunUsed) ? activeInv.GunBonusDice : 0;
            // Lấy chỉ số gốc của người chơi (mặc định 3 nếu tham chiếu player null)
            int playerBaseStat = isGhost ? (player != null ? player.Sanity : 3) : (player != null ? player.Might : 3);
            // Đảm bảo người chơi luôn tung ít nhất 1 xúc xắc
            int playerDiceCount = Mathf.Max(1, playerBaseStat + playerBonusDice);

            // Lấy số xúc xắc Sức Mạnh của quái vật (tối thiểu 1 viên)
            int monsterDiceCount = Mathf.Max(1, monster != null ? monster.Might : 3);

            // Gắn nhãn mô tả và tung xúc xắc cho cả hai phe qua DiceSystem
            string rollLabel = isGhost ? "Player Sanity Combat Roll" : "Player Might Combat Roll";
            int playerRoll = DiceSystem.RollTotal(playerDiceCount, rollLabel, out int[] playerRolls);
            int monsterRoll = DiceSystem.RollTotal(monsterDiceCount, "Monster Combat Roll", out int[] monsterRolls);

            // Chuyển sang hàm giải quyết kết quả chung với điểm xúc xắc vừa tung được
            return ExecuteDuelWithRolls(
                player, monster, playerTracker, playerMovement,
                playerRoll, monsterRoll, activeInv, null,
                playerRolls, monsterRolls, gunUsed,
                isRanged: isRanged, isAmbush: false);
        }

        // Trận đấu xúc xắc phòng thủ 2 chiều khi Boss tập kích người chơi trong lượt quái vật:
        // - Maniac: Sức Mạnh đấu Sức Mạnh.
        // - Ghost: Tinh Thần đấu Sức Mạnh Ác Linh.
        // - Boss thắng: người chơi mất Max(1, 1 + độ chênh - giảm sát thương giáp) vào Sức Mạnh (Maniac) hoặc Tinh Thần (Ghost).
        // - Người chơi thắng: hóa giải đòn tập kích (0 sát thương lên Boss, đẩy lùi Boss 2 phòng).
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
            // Kiểm tra Boss tập kích có phải Ác Linh (Ghost) hay không
            bool isGhost = monster != null && monster.Type == MonsterType.Ghost;
            // Lấy túi đồ đang hoạt động để tính giảm sát thương giáp khi phòng thủ
            InventoryManager activeInv = inventory != null ? inventory : InventoryManager.Instance;

            // Khi bị tập kích bất ngờ không được cộng xúc xắc súng; lấy tối thiểu 1 viên cho mỗi bên
            int playerDiceCount = Mathf.Max(1, isGhost ? (player != null ? player.Sanity : 3) : (player != null ? player.Might : 3));
            int monsterDiceCount = Mathf.Max(1, monster != null ? monster.Might : 3);

            // Xác định điểm xúc xắc người chơi (ưu tiên giá trị ép sẵn khi chạy test)
            int[] playerRolls;
            int playerRoll;
            if (forcedPlayerRoll.HasValue)
            {
                playerRoll = Mathf.Max(0, forcedPlayerRoll.Value);
                playerRolls = DecomposeTotalToFaces(playerRoll);
            }
            else
            {
                // Tung ngẫu nhiên xúc xắc phòng thủ tập kích cho người chơi
                string rollLabel = isGhost ? "Player Sanity Ambush Defense Roll" : "Player Might Ambush Defense Roll";
                playerRoll = DiceSystem.RollTotal(playerDiceCount, rollLabel, out playerRolls);
            }

            // Xác định điểm xúc xắc tấn công của Boss (ưu tiên giá trị ép sẵn khi chạy test)
            int[] monsterRolls;
            int monsterRoll;
            if (forcedMonsterRoll.HasValue)
            {
                monsterRoll = Mathf.Max(0, forcedMonsterRoll.Value);
                monsterRolls = DecomposeTotalToFaces(monsterRoll);
            }
            else
            {
                // Tung ngẫu nhiên xúc xắc tấn công tập kích cho Boss
                monsterRoll = DiceSystem.RollTotal(monsterDiceCount, "Boss Ambush Attack Roll", out monsterRolls);
            }

            // Giải quyết kết quả pha tập kích (không dùng súng, không phải tầm xa, bật cờ isAmbush)
            return ExecuteDuelWithRolls(
                player, monster, playerTracker, playerMovement,
                playerRoll, monsterRoll, activeInv, graph,
                playerRolls, monsterRolls, usingGun: false,
                isRanged: false, isAmbush: true);
        }

        // Giải quyết toàn bộ hậu quả giao tranh dựa trên tổng điểm xúc xắc đã biết (dùng chung cho thực tế và test xác định).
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
            // Khóa di chuyển người chơi ngay khi bắt đầu xử lý giao tranh
            if (playerMovement != null)
            {
                playerMovement.SetMovementLocked(true);
            }

            // Xác định loại quái và tên tiếng Việt tương ứng để tạo chuỗi thông báo
            MonsterType mType = monster != null ? monster.Type : MonsterType.Minion;
            string monsterVn = VietnameseLocalization.GetMonsterDisplayName(mType);

            // Khởi tạo cấu trúc kết quả ban đầu với điểm số, độ chênh lệch và ngữ cảnh trận đấu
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

            // Lấy các tham chiếu dùng chung: phòng người chơi, đồ thị dinh thự và túi đồ
            RoomZone playerRoom = playerTracker != null ? playerTracker.CurrentRoom : null;
            MansionGraph activeGraph = graph != null ? graph : MansionGraph.Instance;
            InventoryManager activeInv = inventory != null ? inventory : InventoryManager.Instance;

            // Tính các cờ đặc tính: đối thủ là Ghost, quái miễn nhiễm súng, người chơi có dùng súng
            bool isGhost = mType == MonsterType.Ghost;
            bool isGunImmune = monster != null && monster.ImmuneToGun;
            bool gunUsed = usingGun ?? (activeInv != null && activeInv.HasGun);

            // Chụp lại ảnh chụp tọa độ thế giới TRƯỚC khi gọi bất kỳ hàm SetCurrentRoom / TakeDamage nào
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

            // Trong Play Mode thì tạm hoãn cập nhật hình ảnh quái để hiệu ứng diễn hoạt xúc xắc chạy trước
            bool deferredVisuals = Application.isPlaying && monster != null;
            if (deferredVisuals)
            {
                monster.SetDeferVisualUpdates(true);
                IsExecutingPlayModeDuel = true;
            }

            // Dùng try/finally để đảm bảo luôn nhả cờ hoãn cập nhật hình ảnh dù có ngoại lệ
            try
            {

            // Nhánh 1: NGƯỜI CHƠI THẮNG (tổng xúc xắc người chơi cao hơn)
            if (playerRoll > monsterRoll)
            {
                result.isPlayerWinner = true;
                result.isTie = false;

                // Xét sát thương gây ra tùy ngữ cảnh: tập kích phòng thủ, đấu Ác Linh, miễn nhiễm đạn hay đánh thường
                if (isAmbush)
                {
                    // Đẩy lùi tập kích phòng thủ: gây 0 sát thương, chỉ đẩy Boss lùi 2 phòng
                    result.damage = 0;
                }
                else if (isGhost)
                {
                    // Với Ác Linh: dùng súng (đạn muối) gây sát thương trực tiếp 2 + delta, tay không thì 0 sát thương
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
                    // Maniac miễn nhiễm đạn súng nên nhận 0 sát thương nhưng vẫn bị đẩy lùi 2 phòng
                    result.damage = 0;
                }
                else
                {
                    // Quái thường nhận sát thương 2 + độ chênh lệch xúc xắc
                    result.damage = 2 + result.delta;
                    monster.TakeDamage(result.damage);
                }

                // Nếu quái vẫn còn sống và có đủ đồ thị + phòng người chơi thì xử lý đẩy lùi hoặc làm choáng
                if (monster != null && monster.Health > 0 && activeGraph != null && playerRoom != null)
                {
                    // Bảo vệ cơ chế bẫy Hầm Rượu cho Maniac: nếu người chơi thắng phòng thủ tập kích ngay trong Hầm Rượu
                    // khi bẫy Đèn Chùm đang sẵn sàng thì làm choáng Maniac tại chỗ thay vì đẩy hắn ra ngoài vùng bẫy 2 phòng
                    bool stunManiacInWineCellar = isAmbush &&
                                                  mType == MonsterType.Maniac &&
                                                  VietnameseLocalization.NormalizeRoomKey(playerRoom.roomName) == "winecellar" &&
                                                  HasArmedWineCellarTrapInRoom(playerRoom);

                    if (stunManiacInWineCellar)
                    {
                        // Làm choáng Maniac 1 lượt ngay tại vị trí phòng hiện tại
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
                                                result.pushedBackToRoom == playerRoom; // đồng thời phòng sau đẩy lùi vẫn trùng phòng người chơi

                // Soạn đoạn ghi chú về việc đẩy lùi / làm choáng quái
                string pushNote = stunnedInPlaceWineCellar
                    ? " Hắn bị CHOÁNG TẠI CHỖ ngay dưới Đèn Chùm Hầm Rượu!"
                    : (result.monsterStunned
                        ? $" {monsterVn} bị đẩy lùi 2 phòng vào ngõ cụt và CHOÁNG 1 lượt!"
                        : (result.pushedBackToRoom != null ? $" {monsterVn} bị đẩy lùi 2 phòng!" : ""));

                // Ghép thông báo tiếng Việt tổng hợp cho trường hợp người chơi thắng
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
            // Nhánh 2: QUÁI VẬT THẮNG (tổng xúc xắc quái cao hơn)
            else if (monsterRoll > playerRoll)
            {
                result.isPlayerWinner = false;
                result.isTie = false;

                // Xác định đối thủ có phải Boss và lấy giá trị giảm sát thương từ Áo Giáp (nếu có)
                bool isBoss = mType == MonsterType.Maniac || mType == MonsterType.Ghost;
                int armorReduction = activeInv != null ? activeInv.ArmorReduction : 0;

                // Công thức sát thương Boss: max(1, 1 + delta - Armor) để Boss thắng LUÔN gây ít nhất 1 sát thương
                // Tay sai (Minion) giữ nguyên công thức max(0, delta - Armor)
                result.damage = isBoss
                    ? Mathf.Max(1, 1 + result.delta - armorReduction)
                    : Mathf.Max(0, result.delta - armorReduction);

                // Ghost đánh vào Tinh Thần, Maniac và Minion đánh vào Sức Mạnh
                StatType damageStat = isGhost ? StatType.Sanity : StatType.Might;
                result.playerDamagedStat = damageStat;
                result.armorBlocked = Mathf.Max(0, armorReduction);
                string statVn = VietnameseLocalization.GetStatDisplayName(damageStat);
                // Trừ chỉ số tương ứng trên người chơi
                if (player != null)
                {
                    player.TakeDamage(damageStat, result.damage);
                }

                // Hình phạt bắn trượt tầm xa: nếu người chơi thua pha đấu tầm xa, Boss lao vọt tới gần 1 phòng
                string surgeNote = "";
                if (isRanged && isBoss && monster != null && monster.Health > 0 && activeGraph != null && playerRoom != null && monster.CurrentRoom != null)
                {
                    // Tìm đường ngắn nhất BFS từ Boss đến người chơi và bước 1 ô vào path[1]
                    var path = activeGraph.FindShortestPath(monster.CurrentRoom, playerRoom);
                    if (path != null && path.Count > 1)
                    {
                        monster.SetCurrentRoom(path[1]);
                        result.surgedToRoom = path[1];
                        surgeNote = $" {monsterVn} thừa cơ lao vọt tới gần bạn 1 phòng!";
                    }
                }

                // Ác Linh hút Linh Hồn khi tập kích: mỗi lần thắng pha tập kích sẽ tự hút trực tiếp +1 Sức Mạnh Linh Hồn
                string soulDrainNote = "";
                if (isAmbush && isGhost && monster != null && monster.Health > 0)
                {
                    monster.AddSoulPower(1);
                    result.ghostDrainedSoulPower = true;
                    soulDrainNote = $" Ác Linh hút trực tiếp +1 Linh Hồn ({monster.SoulPower}/5)!";
                }

                // Đòn nặng của Boss (chênh lệch >= 2): hất văng 1 vật phẩm không phải đồ khởi đầu sang phòng khác (không gây soft-lock)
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

                // Ghép thông báo tiếng Việt tổng hợp cho trường hợp quái vật thắng
                string armorNote = armorReduction > 0 ? $" (Áo Giáp giảm {armorReduction} sát thương)." : ".";
                string actionLabel = isAmbush ? $"{monsterVn} tập kích THẮNG!" : $"{monsterVn} THẮNG giao tranh!";
                result.message = $"{actionLabel} ({monsterRoll} vs {playerRoll}). Bạn mất {result.damage} {statVn}{armorNote}{surgeNote}{soulDrainNote}{dropNote}";
            }
            // Nhánh 3: HÒA XÚC XẮC (hai bên giằng co, không ai mất máu hay đổi phòng)
            else
            {
                result.isPlayerWinner = false;
                result.isTie = true;
                result.damage = 0;
                result.message = $"HÒA XÚC XẮC! ({playerRoll} vs {monsterRoll}). Cả hai bên cầm chân nhau, không ai chịu sát thương.";
            }

            // Chốt cờ thắng/thua cuối cùng và vị trí tâm phòng mới của quái sau di chuyển
            result.monsterDefeated = monster != null && monster.Health <= 0;
            result.playerDefeated = (player != null && player.IsDead) || (isGhost && monster != null && monster.SoulPower >= 5);
            if (monster != null && monster.CurrentRoom != null)
            {
                result.monsterWorldPosAfterMove = monster.CurrentRoom.GetCenterPosition();
            }

            // Ghi log kết quả và phát sự kiện cho UI/animation/audio xử lý tiếp
            Debug.Log($"[DiceCombatSystem] {result.message}");

            OnDuelCompleted?.Invoke(result);

            // Đồng bộ lại khóa di chuyển người chơi dựa theo các modal đang mở
            if (playerMovement != null)
            {
                ModalInputLock.SyncPlayerMovementLock();
            }

            // Trả về gói kết quả giao tranh đầy đủ
            return result;
            }
            finally
            {
                // Luôn tắt chế độ hoãn cập nhật hình ảnh của quái và reset cờ Play Mode duel
                if (deferredVisuals && monster != null)
                {
                    monster.SetDeferVisualUpdates(false);
                }
                IsExecutingPlayModeDuel = false;
            }
        }

        // Kiểm tra xem trong phòng chỉ định có bẫy Đèn Chùm Hầm Rượu nào chưa kích hoạt (đang sẵn sàng) hay không.
        private static bool HasArmedWineCellarTrapInRoom(RoomZone room)
        {
            // Trả về false ngay nếu phòng truyền vào bị null
            if (room == null)
                return false;

            // Quét toàn bộ bẫy Hầm Rượu đang hoạt động trong scene
            HauntedMansion.Scenario.WineCellarTrap[] traps = FindObjectsByType<HauntedMansion.Scenario.WineCellarTrap>(FindObjectsInactive.Exclude);
            foreach (var t in traps)
            {
                // Bỏ qua bẫy rỗng hoặc đã bị kích hoạt rồi
                if (t == null || t.IsTriggered)
                    continue;
                // Lấy RoomZone cha của bẫy (qua RoomZone trực tiếp hoặc thông qua RoomPiece)
                RoomZone trapRoom = t.GetComponentInParent<RoomZone>() ?? t.GetComponentInParent<RoomPiece>()?.GetRoomZone();
                // Nếu bẫy thuộc đúng phòng này (hoặc không gắn RoomZone riêng) thì xem như có bẫy sẵn sàng
                if (trapRoom == room || trapRoom == null)
                    return true;
            }
            // Không tìm thấy bẫy nào chưa kích hoạt trong phòng
            return false;
        }

        // Phân rã một tổng điểm ép sẵn thành mảng các mặt xúc xắc (toàn số 2 và tối đa một số 1) để tiện hiển thị.
        private static int[] DecomposeTotalToFaces(int total)
        {
            // Tổng không dương thì trả về mảng một mặt 0
            if (total <= 0)
                return new[] { 0 };

            // Chia lấy phần nguyên cho 2 để tạo tối đa số mặt 2 và phần dư để thêm mặt 1 nếu lẻ
            int twos = total / 2;
            int ones = total % 2;
            int[] faces = new int[twos + ones];
            // Điền các mặt giá trị 2 vào đầu mảng
            for (int i = 0; i < twos; i++) faces[i] = 2;
            // Nếu tổng là số lẻ thì đặt mặt cuối bằng 1
            if (ones > 0) faces[twos] = 1;
            // Trả về mảng mặt xúc xắc đã phân rã
            return faces;
        }
    }
}
