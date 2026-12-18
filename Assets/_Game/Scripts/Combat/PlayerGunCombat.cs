using UnityEngine;
using UnityEngine.InputSystem;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Events;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

namespace HauntedMansion.Combat
{
    // Quản lý chiến đấu cận chiến bằng phím [E] trong cùng phòng và bắn tỉa thẳng hàng từ xa (cách 1–2 phòng qua cửa mở).
    // - Súng có đạn vô hạn (không bao giờ cạn về 0).
    // - Cận chiến [E]: hỗ trợ đánh Ma (Tinh Thần + Súng hoặc chỉ Tinh Thần), quái phụ (Sức Mạnh + Súng),
    //   và Tên Điên (Sức Mạnh + Súng = đấu đẩy lùi 0 sát thương, nhường phím [E] cho bẫy hầm rượu khi bẫy kích hoạt được).
    // - Ngắm bắn thẳng hàng 1–2 phòng tự hiện hộp thoại xác nhận tiếng Việt trong lượt người chơi giai đoạn Haunt;
    //   nếu bỏ qua sẽ tạm ẩn gợi ý cho đến khi người chơi/boss đổi phòng hoặc sang lượt tiếp theo.
    public class PlayerGunCombat : MonoBehaviour
    {
        // Khoảng cách phòng tối đa cho phép bắn xa theo đường thẳng qua các cửa mở.
        public const int MaxRangedRoomDistance = 2;

        // Tham chiếu các component cốt lõi trên cùng GameObject người chơi.
        private PlayerStats playerStats;
        private PlayerRoomTracker roomTracker;
        private PlayerMovement playerMovement;

        // Trạng thái tạm chặn gợi ý bắn xa (tránh hiện lặp lại liên tục sau khi bấm "Bỏ qua" hoặc ngay sau khi đẩy lùi boss).
        private RoomZone suppressedPlayerRoom;
        private RoomZone suppressedBossRoom;
        private int suppressedTurnNumber = -1;

        // Hồi chiêu nạp đạn 1 lượt sau mỗi phát bắn xa (đạn vẫn vô hạn: ĐẠN: VÔ HẠN).
        private bool rangedShotFiredThisTurn = false;
        private int rangedReloadTurnsRemaining = 0;

        // Cho biết súng có đang trong thời gian chờ nạp đạn bắn xa hay không và số lượt chờ còn lại.
        public bool IsRangedOnCooldown => rangedShotFiredThisTurn || rangedReloadTurnsRemaining > 0;
        public int RangedCooldownTurnsRemaining => rangedReloadTurnsRemaining;

        // Kiểm tra xem hộp thoại gợi ý bắn xa có đang bị tạm ẩn với đúng cặp phòng và số lượt này không.
        public bool IsRangedPromptSuppressedFor(RoomZone pRoom, RoomZone bRoom, int turn)
        {
            return suppressedPlayerRoom == pRoom &&
                   suppressedBossRoom == bRoom &&
                   suppressedTurnNumber == turn;
        }

        // Lưu sẵn các tham chiếu component của người chơi khi đối tượng khởi tạo.
        private void Awake()
        {
            playerStats = GetComponent<PlayerStats>();
            roomTracker = GetComponent<PlayerRoomTracker>();
            playerMovement = GetComponent<PlayerMovement>();
        }

        private void Update() // Kiểm tra điều kiện ngắm bắn từ xa và nhận phím E bắn súng mỗi frame.
        {
            if (ModalInputLock.IsInputBlocked) // Kiểm tra bàn phím có đang bị khóa do đang mở giao diện popup không.
                return; // Thoát sớm để người chơi không vô tình bắn súng khi đang xem UI.

            if (Application.isPlaying) // Đảm bảo chỉ kiểm tra tầm ngắm khi game đang chạy ở chế độ Play.
            {
                CheckAndShowRangedLineOfSightPrompt(); // Kiểm tra đường ngắm qua các cửa thẳng hàng và hiện gợi ý bắn xa.
            }

            if (Keyboard.current == null) // Kiểm tra thiết bị bàn phím của Input System đã sẵn sàng nhận lệnh chưa.
                return; // Dừng xử lý nếu không phát hiện được bàn phím kết nối.

            if (Keyboard.current.eKey.wasPressedThisFrame) // Kiểm tra xem người chơi có vừa nhấn phím E trong khung hình này không.
            {
                // Thử tấn công quái vật đang đứng chung phòng với người chơi.
                TryAttackMonsterInRoom();
            }
        }

        // Xóa trạng thái chặn gợi ý bắn xa và reset hồi chiêu nạp đạn về sẵn sàng (dùng khi chơi lại hoặc chuyển pha).
        public void ResetRangedPromptSuppression()
        {
            suppressedPlayerRoom = null;
            suppressedBossRoom = null;
            suppressedTurnNumber = -1;
            rangedShotFiredThisTurn = false;
            rangedReloadTurnsRemaining = 0;
            // Cập nhật lại giao diện túi đồ để bỏ nhãn trạng thái nạp đạn.
            UIManager.Instance?.UpdateInventoryUI();
        }

        // Gọi vào đầu mỗi lượt người chơi trong giai đoạn Haunt để cập nhật hồi chiêu nạp đạn 1 lượt.
        // Bắn ở lượt T -> lượt T+1 là lượt nạp đạn (vẫn đang chờ) -> lượt T+2 bắn tiếp được.
        public void TickRangedCooldownOnNewTurn()
        {
            // Nếu vừa bắn trong lượt trước thì chỉ tắt cờ đã bắn, giữ nguyên 1 lượt nạp cho lượt hiện tại.
            if (rangedShotFiredThisTurn)
            {
                rangedShotFiredThisTurn = false;
            }
            // Nếu đã qua lượt vừa bắn mà vẫn còn số lượt nạp đạn thì giảm dần về 0.
            else if (rangedReloadTurnsRemaining > 0)
            {
                rangedReloadTurnsRemaining--;
            }

            // Đồng bộ lại chữ hiển thị trạng thái đạn/nạp đạn trên HUD túi đồ.
            UIManager.Instance?.UpdateInventoryUI();
        }

        // Kiểm tra người chơi có đủ điều kiện bắn Boss từ cách 1–2 phòng theo đường thẳng ngang/dọc qua các cửa mở không.
        public bool CanRangedShootBoss(
            out MonsterStats boss,
            out int roomDistance,
            MansionGraph graphOverride = null,
            InventoryManager inventoryOverride = null)
        {
            boss = null;
            roomDistance = 0;

            // Đang hồi chiêu nạp đạn bắn xa thì không thể bắn.
            if (IsRangedOnCooldown)
                return false;

            // Chỉ cho phép bắn xa trong giai đoạn Haunt.
            if (GameManager.Instance != null && GameManager.Instance.CurrentPhase != GamePhase.Haunt)
                return false;

            // Chỉ cho phép bắn xa trong lượt của người chơi.
            if (TurnManager.Instance != null && TurnManager.Instance.CurrentPhase != TurnPhase.PlayerTurn)
                return false;

            // Không cho bắn khi bẫy hầm rượu đang thực hiện hoạt ảnh sập.
            if (WineCellarTrap.IsAnyTrapDropping)
                return false;

            // Tự động lấy lại component nếu hàm được gọi sớm trước Awake (ví dụ trong unit test).
            if (playerStats == null) playerStats = GetComponent<PlayerStats>();
            if (roomTracker == null) roomTracker = GetComponent<PlayerRoomTracker>();

            // Người chơi đã chết thì không thể tấn công.
            if (playerStats != null && playerStats.IsDead)
                return false;

            // Cần xác định rõ người chơi đang đứng trong phòng hợp lệ nào.
            if (roomTracker == null || roomTracker.CurrentRoom == null)
                return false;

            // Kiểm tra túi đồ (ưu tiên bản override nếu có) xem người chơi có đang cầm súng không.
            InventoryManager inv = inventoryOverride != null ? inventoryOverride : InventoryManager.Instance;
            if (inv == null || !inv.HasGun)
                return false;

            // Lấy đồ thị kết nối phòng MansionGraph để dò đường ngắm thẳng hàng.
            MansionGraph graph = graphOverride != null ? graphOverride : MansionGraph.Instance;
            if (graph == null)
                return false;

            // Tìm Boss còn sống và có vị trí phòng rõ ràng.
            MonsterStats candidateBoss = FindActiveBoss();
            if (candidateBoss == null || candidateBoss.Health <= 0 || candidateBoss.CurrentRoom == null)
                return false;

            // Bắn xa không áp dụng nếu Boss đang đứng chung phòng (trường hợp đó dùng cận chiến phím [E]).
            if (candidateBoss.CurrentRoom == roomTracker.CurrentRoom)
                return false;

            // Kiểm tra có đường thẳng ngang/dọc nối các cửa mở giữa hai phòng trong phạm vi MaxRangedRoomDistance không.
            if (graph.TryGetStraightLineOfSight(
                roomTracker.CurrentRoom,
                candidateBoss.CurrentRoom,
                MaxRangedRoomDistance,
                out int dist,
                out _))
            {
                boss = candidateBoss;
                roomDistance = dist;
                return true;
            }

            return false;
        }

        // Kiểm tra tầm nhìn thẳng hàng tới Boss và tự mở hộp thoại xác nhận bắn xa nếu chưa bị tạm ẩn.
        private void CheckAndShowRangedLineOfSightPrompt()
        {
            // Bỏ qua nếu không có UIManager.
            if (UIManager.Instance == null)
                return;

            // Không mở chồng nếu popup xác nhận bắn xa đang hiển thị sẵn.
            if (UIManager.Instance.RangedShootPromptView != null && UIManager.Instance.RangedShootPromptView.IsShowing)
                return;

            // Không làm phiền người chơi khi đang ở chế độ xem trước và đặt phòng mới.
            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            if (rpm != null && rpm.IsPlacing)
                return;

            // Thoát sớm nếu hiện không có đường ngắm bắn xa hợp lệ tới Boss.
            if (!CanRangedShootBoss(out MonsterStats boss, out int roomDistance))
                return;

            // Kiểm tra xem tình huống phòng/lượt này đã từng bị bỏ qua hay chưa.
            int currentTurn = TurnManager.Instance != null ? TurnManager.Instance.TurnNumber : 0;
            if (IsRangedPromptSuppressedFor(roomTracker.CurrentRoom, boss.CurrentRoom, currentTurn))
                return;

            // Chụp lại trạng thái phòng hiện tại để truyền an toàn vào callback nút bấm.
            RoomZone pRoomSnapshot = roomTracker.CurrentRoom;
            RoomZone bRoomSnapshot = boss.CurrentRoom;

            // Hiển thị popup xác nhận bắn xa với hai callback: bắn ngay hoặc bỏ qua lượt nhắc này.
            UIManager.Instance.ShowRangedShootPrompt(
                boss,
                roomDistance,
                onConfirmShoot: () =>
                {
                    // Chặn nhắc lại với vị trí cũ rồi thực thi phát bắn xa.
                    SuppressRangedPrompt(pRoomSnapshot, bRoomSnapshot, currentTurn);
                    TryRangedShootBoss();
                    // Cũng chặn luôn vị trí Boss sau phát bắn trong cùng lượt để việc đẩy lùi từ 1 -> 2 phòng
                    // trên cùng hành lang thẳng không kích hoạt lại popup ngay lập tức.
                    RoomZone postBossRoom = boss != null ? boss.CurrentRoom : bRoomSnapshot;
                    RoomZone postPlayerRoom = roomTracker != null ? roomTracker.CurrentRoom : pRoomSnapshot;
                    SuppressRangedPrompt(postPlayerRoom, postBossRoom, currentTurn);
                },
                onDismiss: () =>
                {
                    // Khi bấm bỏ qua thì chặn nhắc lại cho đến khi đổi phòng hoặc qua lượt sau.
                    SuppressRangedPrompt(pRoomSnapshot, bRoomSnapshot, currentTurn);
                });
        }

        // Ghi nhận bộ ba (phòng người chơi, phòng boss, số lượt) cần tạm ẩn popup gợi ý bắn xa.
        public void SuppressRangedPrompt(RoomZone pRoom, RoomZone bRoom, int turn)
        {
            suppressedPlayerRoom = pRoom;
            suppressedBossRoom = bRoom;
            suppressedTurnNumber = turn;
        }

        // Thực hiện phát bắn xa vào Boss nếu đủ điều kiện, áp dụng hồi chiêu nạp đạn 1 lượt và mở đấu xúc xắc.
        public bool TryRangedShootBoss(MansionGraph graphOverride = null, InventoryManager inventoryOverride = null)
        {
            // Xác thực lại toàn bộ điều kiện bắn xa trước khi khai hỏa.
            if (!CanRangedShootBoss(out MonsterStats boss, out int roomDistance, graphOverride, inventoryOverride))
                return false;

            if (playerMovement == null) playerMovement = GetComponent<PlayerMovement>();

            // Gọi ConsumeGunAmmo để giữ đúng luồng kiểm tra súng (đạn vô hạn nên không bị trừ hết).
            InventoryManager inv = inventoryOverride != null ? inventoryOverride : InventoryManager.Instance;
            inv?.ConsumeGunAmmo(1);

            // Tìm hệ thống đấu xúc xắc DiceCombatSystem đang tồn tại trong scene.
            DiceCombatSystem combatSystem = DiceCombatSystem.Instance != null
                ? DiceCombatSystem.Instance
                : FindAnyObjectByType<DiceCombatSystem>();

            // Nếu có hệ thống đấu xúc xắc thì bật hồi chiêu nạp đạn 1 lượt và khởi chạy trận đấu bắn xa.
            if (combatSystem != null)
            {
                // Bật cờ đã bắn trong lượt này và đặt 1 lượt chờ nạp đạn (chữ đạn vẫn là ĐẠN: VÔ HẠN).
                rangedShotFiredThisTurn = true;
                rangedReloadTurnsRemaining = 1;
                UIManager.Instance?.UpdateInventoryUI();

                Debug.Log($"[PlayerGunCombat] Ranged shot at {boss.Type} ({roomDistance} rooms away on straight line)! Reload cooldown = 1 turn.");
                combatSystem.ExecuteDuel(playerStats, boss, roomTracker, playerMovement, inv, usingGun: true, isRanged: true);
                return true;
            }

            return false;
        }

        // Thử tấn công quái vật đang đứng chung phòng với người chơi khi nhấn phím [E].
        public bool TryAttackMonsterInRoom()
        {
            // Không cho tấn công khi trận đấu đã kết thúc (Thua hoặc Thắng).
            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
                return false;

            // Tạm khóa giao chiến khi bẫy hầm rượu đang sập.
            if (WineCellarTrap.IsAnyTrapDropping)
                return false;

            // Đảm bảo các tham chiếu component của người chơi đều sẵn sàng.
            if (playerStats == null) playerStats = GetComponent<PlayerStats>();
            if (roomTracker == null) roomTracker = GetComponent<PlayerRoomTracker>();
            if (playerMovement == null) playerMovement = GetComponent<PlayerMovement>();

            // Người chơi đã chết hoặc chưa xác định được phòng hiện tại thì thoát sớm.
            if (playerStats != null && playerStats.IsDead)
                return false;

            if (roomTracker == null || roomTracker.CurrentRoom == null)
                return false;

            // Quét toàn bộ quái vật trong scene để tìm con đầu tiên còn sống đang ở cùng phòng.
            MonsterStats[] monsters = FindObjectsByType<MonsterStats>();
            MonsterStats targetMonster = null;

            foreach (var monster in monsters)
            {
                if (monster != null && monster.Health > 0 && monster.CurrentRoom == roomTracker.CurrentRoom)
                {
                    targetMonster = monster;
                    break;
                }
            }

            // Không có quái vật nào trong phòng hiện tại thì trả về false.
            if (targetMonster == null)
            {
                return false;
            }

            // Kiểm tra loại mục tiêu và việc người chơi có cầm súng hay không.
            bool isTargetGhost = targetMonster.Type == MonsterType.Ghost;
            bool hasGun = InventoryManager.Instance != null && InventoryManager.Instance.HasGun;

            // Chỉ có thể đấu tay không (bằng Tinh Thần) với Ma; quái thường và Tên Điên bắt buộc phải có súng.
            if (!hasGun && !isTargetGhost)
            {
                return false;
            }

            // Nhường phím [E] cho các tương tác nhiệm vụ/nhặt đồ ưu tiên cao hơn (cần gạt, bàn nghi lễ,
            // chốt bẫy, manh mối thư viện, rương đồ) để tránh bấm [E] làm nhiệm vụ mà lại bắn nhầm quái.
            if (HasHigherPriorityInteractableClaimingE(roomTracker, targetMonster))
            {
                return false;
            }

            // Luật đạn vô hạn: hễ có súng là luôn bắn được (kể cả bắn Tên Điên để đấu đẩy lùi 0 sát thương).
            bool firedGun = false;
            if (hasGun)
            {
                InventoryManager.Instance.ConsumeGunAmmo(1);
                firedGun = true;
            }

            // Tìm hệ thống đấu xúc xắc và thực thi trận đấu cận chiến.
            DiceCombatSystem combatSystem = DiceCombatSystem.Instance != null
                ? DiceCombatSystem.Instance
                : FindAnyObjectByType<DiceCombatSystem>();
            if (combatSystem != null)
            {
                combatSystem.ExecuteDuel(playerStats, targetMonster, roomTracker, playerMovement, null, firedGun, isRanged: false);
                return true;
            }

            return false;
        }

        // Tìm thực thể Boss đang hoạt động (ưu tiên tham chiếu từ HauntSpawnManager, nếu không thì quét scene).
        private static MonsterStats FindActiveBoss()
        {
            if (HauntSpawnManager.Instance != null && HauntSpawnManager.Instance.SpawnedBoss != null)
                return HauntSpawnManager.Instance.SpawnedBoss;

            // Quét các quái đang bật trong scene để tìm Maniac hoặc Ghost còn sống.
            MonsterStats[] all = FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude);
            foreach (var m in all)
            {
                if (m != null && m.Health > 0 && (m.Type == MonsterType.Maniac || m.Type == MonsterType.Ghost))
                    return m;
            }
            return null;
        }

        // Kiểm tra trong cùng khung hình hoặc cùng tầm đứng có tương tác ưu tiên cao hơn giành quyền nhận phím [E] hay không.
        private static bool HasHigherPriorityInteractableClaimingE(PlayerRoomTracker player, MonsterStats targetMonster)
        {
            if (player == null)
                return false;

            // 0. Chặn trùng phím [E] trong cùng 1 frame (Play Mode): nếu vật phẩm/cần gạt/nghi lễ/sự kiện vừa xử lý [E]
            //    trước đó ngay trong frame này thì tuyệt đối không kích hoạt bắn súng.
            if (Application.isPlaying)
            {
                int frame = Time.frameCount;
                if (TrapLockingPinPickup.LastCollectedFrame == frame ||
                    ItemPickup.LastCollectedFrame == frame ||
                    WineCellarTrap.LastInteractedFrame == frame ||
                    MirrorRoomRitual.LastInteractedFrame == frame ||
                    RoomEventInteractable.LastTriggeredFrame == frame)
                {
                    return true;
                }
            }

            // 1. Bẫy hầm rượu (WineCellarTrap): luôn nhường phím [E] khi đứng cạnh cần gạt trong Haunt Tên Điên
            //    (dù đã sẵn sàng kéo, thiếu chốt bẫy hay đang chờ Boss vào vùng sập), nhưng vẫn cho đánh Ma/quái phụ bình thường.
            WineCellarTrap[] traps = FindObjectsByType<WineCellarTrap>(FindObjectsInactive.Exclude);
            for (int i = 0; i < traps.Length; i++)
            {
                WineCellarTrap trap = traps[i];
                if (trap != null && trap.ShouldClaimInteractKeyOverCombat(player, targetMonster))
                {
                    return true;
                }
            }

            // 2. Nghi lễ Phòng Gương (MirrorRoomRitual): nhường phím [E] trong Haunt Hồn Ma khi đủ điều kiện làm nghi lễ
            //    hoặc khi người chơi đang đứng sát cổng nghi lễ.
            MirrorRoomRitual[] rituals = FindObjectsByType<MirrorRoomRitual>(FindObjectsInactive.Exclude);
            for (int i = 0; i < rituals.Length; i++)
            {
                MirrorRoomRitual ritual = rituals[i];
                if (ritual != null && ritual.ShouldClaimInteractKey(player))
                {
                    return true;
                }
            }

            // 3. Chốt khóa bẫy (TrapLockingPinPickup): nhường phím [E] khi người chơi đang ở trong tầm nhặt chốt.
            TrapLockingPinPickup[] pins = FindObjectsByType<TrapLockingPinPickup>(FindObjectsInactive.Exclude);
            for (int i = 0; i < pins.Length; i++)
            {
                TrapLockingPinPickup pin = pins[i];
                if (pin != null && pin.IsPlayerInPickupRange(player))
                {
                    return true;
                }
            }

            // 4. Manh mối Thư viện (LibraryClue): nhường phím [E] khi có thể tương tác trực tiếp hoặc vừa nhặt trong frame này.
            LibraryClue[] clues = FindObjectsByType<LibraryClue>(FindObjectsInactive.Exclude);
            for (int i = 0; i < clues.Length; i++)
            {
                LibraryClue clue = clues[i];
                if (clue != null &&
                    (clue.IsActiveForDirectInteract(player) ||
                     (Application.isPlaying && clue.LastCollectedFrame == Time.frameCount)))
                {
                    return true;
                }
            }

            // 4b. Sự kiện phòng Thư viện (mục tiêu Manh mối Haunt Hồn Ma): nhường phím [E] khi đứng ngay tại ClueVisual
            //     để Ma/quái phụ đứng chặn trong Thư viện không cản người chơi nhặt manh mối.
            RoomEventInteractable[] roomEvents = FindObjectsByType<RoomEventInteractable>(FindObjectsInactive.Exclude);
            for (int i = 0; i < roomEvents.Length; i++)
            {
                RoomEventInteractable evt = roomEvents[i];
                if (evt != null && evt.IsActiveGhostHauntClueObjective(player))
                {
                    return true;
                }
            }

            // 5. Vật phẩm nhặt được (ItemPickup): nhường phím [E] khi người chơi đứng ngay cạnh rương/vật phẩm chưa nhặt trong phòng.
            ItemPickup[] pickups = FindObjectsByType<ItemPickup>(FindObjectsInactive.Exclude);
            for (int i = 0; i < pickups.Length; i++)
            {
                ItemPickup pickup = pickups[i];
                if (pickup != null && pickup.IsPlayerInPickupRange(player))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
