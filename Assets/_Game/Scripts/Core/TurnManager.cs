using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using HauntedMansion.Combat;
using HauntedMansion.Dice;
using HauntedMansion.Effects;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

namespace HauntedMansion.Core
{
    public enum TurnPhase
    {
        Exploration,
        PlayerTurn,
        MonsterTurn,
        Waiting
    }

    public class TurnManager : MonoBehaviour
    {
        public static TurnManager Instance { get; private set; }

        public static void SetInstance(TurnManager instance)
        {
            Instance = instance;
        }

        private TurnPhase currentPhase = TurnPhase.Exploration;
        private int turnNumber = 0;
        private int monsterTurnCount = 0;
        private int pendingNextTurnStepPenalty = 0;
        private bool isProcessingTurn = false;

        public TurnPhase CurrentPhase => currentPhase;
        public int TurnNumber => turnNumber;
        public int MonsterTurnCount => monsterTurnCount;
        public int PendingNextTurnStepPenalty => pendingNextTurnStepPenalty;

        private static bool IsHauntActive =>
            GameManager.Instance != null && GameManager.Instance.CurrentPhase == GamePhase.Haunt;

        public event Action<TurnPhase> OnPhaseChanged;
        public event Action<int> OnTurnStarted;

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

        private void Update()
        {
            if (isProcessingTurn || WineCellarTrap.IsAnyTrapDropping || ModalInputLock.IsInputBlocked)
                return;

            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
                return;

            if (Keyboard.current == null || !Keyboard.current.spaceKey.wasPressedThisFrame)
                return;

            // In Haunt PlayerTurn, Space ends player turn and executes monster turn
            if (currentPhase == TurnPhase.PlayerTurn)
            {
                EndPlayerTurn();
            }
            // In Exploration phase, Space allows player to end turn and replenish speed points
            else if (currentPhase == TurnPhase.Exploration)
            {
                PlayerRoomTracker playerTracker = FindAnyObjectByType<PlayerRoomTracker>();
                if (playerTracker != null)
                {
                    playerTracker.StartNewTurn();
                    Debug.Log("[TurnManager] Space pressed in Exploration phase: Replenished speed points.");
                }
            }
        }

        public void ResetForNewRun()
        {
            StopAllCoroutines();
            isProcessingTurn = false;
            turnNumber = 0;
            monsterTurnCount = 0;
            pendingNextTurnStepPenalty = 0;
            currentPhase = TurnPhase.Exploration;
        }

        public void ApplyNextTurnStepPenalty(int amount)
        {
            if (amount > 0)
            {
                pendingNextTurnStepPenalty += amount;
            }
        }

        public void StartHauntTurns()
        {
            if (!IsHauntActive)
                return;

            // Setpoint can be restored before a previous monster turn wakes up.
            StopAllCoroutines();
            turnNumber = 0;
            monsterTurnCount = 0;
            pendingNextTurnStepPenalty = 0;
            StartPlayerTurn();
        }

        public void StartPlayerTurn() // Hàm khởi động lượt của người chơi trước khi tung xúc xắc Speed
        {
            if (!IsHauntActive || WineCellarTrap.IsAnyTrapDropping) // Kiểm tra Haunt chưa bắt đầu hoặc bẫy đèn chùm đang trong pha rơi
                return; // Thoát hàm để không tung xúc xắc lượt mới khi điều kiện chưa sẵn sàng

            if (GameManager.Instance != null && // Kiểm tra GameManager tồn tại nhằm xác nhận trạng thái chung của ván game
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver || // Kiểm tra xem trò chơi có đang ở trạng thái thua cuộc GameOver không
                 GameManager.Instance.CurrentPhase == GamePhase.Victory)) // Hoặc kiểm tra xem người chơi có đang ở trạng thái chiến thắng Victory không
                return; // Ngừng khởi tạo lượt mới vì trận đấu đã kết thúc thắng hoặc thua

            turnNumber++; // Cộng thêm 1 vào tổng số lượt đã trôi qua trong giai đoạn Haunt
            currentPhase = TurnPhase.PlayerTurn; // Đặt pha hiện tại của TurnManager thành lượt của người chơi (PlayerTurn)
            isProcessingTurn = false; // Đặt lại cờ đang xử lý lượt về false để cho phép hành động

            // Giảm thời gian hồi chiêu 1 lượt cho súng bắn tầm xa đầu lượt
            // (Temporary lantern dimming ticks at EndPlayerTurn so Ghost's 1-turn dim lasts the FULL Player Turn!)
            FindAnyObjectByType<PlayerGunCombat>()?.TickRangedCooldownOnNewTurn();

            PlayerRoomTracker playerTracker = FindAnyObjectByType<PlayerRoomTracker>();
            PlayerStats playerStats = FindAnyObjectByType<PlayerStats>();
            PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();

            if (playerMovement != null)
            {
                ModalInputLock.SyncPlayerMovementLock();
            }

            int speedStat = playerStats != null
                ? playerStats.GetEffectiveSpeed(InventoryManager.Instance)
                : 3 + (InventoryManager.Instance != null ? InventoryManager.Instance.SpeedBonus : 0);

            // In Scenario phase, Player rolls Speed dice to determine rooms they can travel.
            // Minimum floor of 1 step (then apply any Maniac Sát Khí Gầm Rú panic penalty).
            int rolledSpeed = DiceSystem.RollSpeedDice(speedStat, out int[] speedRolls);
            int appliedPenalty = pendingNextTurnStepPenalty;
            pendingNextTurnStepPenalty = 0;
            int finalSteps = appliedPenalty > 0 ? Mathf.Max(0, rolledSpeed - appliedPenalty) : rolledSpeed;

            if (playerTracker != null)
            {
                playerTracker.StartNewTurn(rolledSpeed);
                if (appliedPenalty > 0)
                {
                    playerTracker.SetSpeedPoints(finalSteps);
                }
            }

            Debug.Log($"[TurnManager] === TURN {turnNumber}: PLAYER TURN === (Rolled Speed: {rolledSpeed}, Penalty: -{appliedPenalty}, Final Steps: {finalSteps})");
            OnTurnStarted?.Invoke(turnNumber);
            OnPhaseChanged?.Invoke(TurnPhase.PlayerTurn);

            if (Application.isPlaying && UIManager.Instance != null)
            {
                string summary = appliedPenalty > 0
                    ? $"Bạn tung được {rolledSpeed} bước, nhưng bị Hoảng Loạn (-{appliedPenalty}) → còn {finalSteps} bước!"
                    : $"Bạn nhận được {finalSteps} bước di chuyển lượt này!";
                UIManager.Instance.ShowOrDeferPlayerTurnMovementRoll(
                    title: $"LƯỢT {turnNumber} — DI CHUYỂN NGƯỜI CHƠI",
                    subtitle: $"Tung {speedStat} xúc xắc Tốc Độ (tối thiểu 1 bước)",
                    rolls: speedRolls,
                    total: finalSteps,
                    outcomeSummary: summary,
                    autoDismissSeconds: 1.5f);
            }
        }

        public void EndPlayerTurn() // Hàm kết thúc lượt của người chơi để bắt đầu tuần tự lượt quái.
        {
            if (!IsHauntActive || currentPhase != TurnPhase.PlayerTurn || isProcessingTurn || WineCellarTrap.IsAnyTrapDropping) // Chặn kết thúc lượt nếu chưa Haunt, sai pha, đang xử lý hoặc bẫy đang rơi.
                return; // Thoát sớm để bảo vệ thứ tự thực thi các lượt quái vật.

            if (GameManager.Instance != null && // Kiểm tra GameManager xem trận đấu đã đi tới hồi kết chưa:
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver || // Trường hợp người chơi đã bị thua cuộc GameOver,
                 GameManager.Instance.CurrentPhase == GamePhase.Victory)) // Hoặc người chơi đã hoàn thành điều kiện chiến thắng Victory.
                return; // Dừng ngay để không chạy tiếp lượt quái khi game đã kết thúc.

            // Tự động ẩn an toàn khay xúc xắc di chuyển nếu kết thúc lượt từ code.
            if (UIManager.Instance != null && UIManager.Instance.DiceTrayView != null && UIManager.Instance.DiceTrayView.IsShowing) // Kiểm tra xem khay xúc xắc 3D có còn đang hiển thị không.
            {
                UIManager.Instance.DiceTrayView.Hide(invokePendingCallback: false); // Ẩn khay xúc xắc mà không gọi callback chờ để tránh treo lượt.
            }

            // Tick temporary lantern dim at the END of the Player Turn so both Monster-Turn Ghost dims (1 turn)
            // and Player-Turn SwallowingDarkness dims (2 turns) last their full intended turn count!
            MansionLightingManager.Instance?.TickLanternDimTurn();

            StartCoroutine(ExecuteMonsterTurnRoutine());
        }

        public const int ManiacRoarPassThreshold = 3;

        /// <summary>
        /// Boss Active Power (triggered every 2 Monster Turns in Haunt):
        /// - Maniac — Sát Khí Gầm Rú: If within <= 2 rooms of Player, forces a Sanity roll
        ///   (<= 2: Player loses -1 movement step on next turn; >= 3: resists).
        /// - Ghost — Tắt Lửa & Triệu Hồi: Respawns 1 Minion (if < 2) AND if within <= 2 rooms of Player,
        ///   dims Player lantern radius (8m -> 4.5m) for 1 turn.
        /// Public & deterministic for unit testing!
        /// </summary>
        public bool ExecuteBossActivePower(
            MonsterStats boss,
            PlayerRoomTracker playerTracker,
            PlayerStats playerStats,
            MansionGraph graphOverride = null,
            int? forcedSanityRollTotal = null)
        {
            if (boss == null || boss.Health <= 0 || boss.IsStunned)
                return false;

            MansionGraph graph = graphOverride != null ? graphOverride : MansionGraph.Instance;
            int roomDist = (graph != null && playerTracker != null && playerTracker.CurrentRoom != null && boss.CurrentRoom != null)
                ? graph.GetRoomDistance(boss.CurrentRoom, playerTracker.CurrentRoom)
                : (playerTracker != null && playerTracker.CurrentRoom == boss.CurrentRoom && boss.CurrentRoom != null ? 0 : -1);

            if (boss.Type == MonsterType.Maniac)
            {
                if (roomDist < 0 || roomDist > 2 || playerStats == null)
                    return false;

                int sanityDice = Mathf.Max(1, playerStats.Sanity);
                int[] rolls;
                int total;
                if (forcedSanityRollTotal.HasValue)
                {
                    total = Mathf.Max(0, forcedSanityRollTotal.Value);
                    rolls = new[] { total };
                }
                else
                {
                    total = DiceSystem.RollTotal(sanityDice, "Maniac Roar Sanity Roll", out rolls);
                }

                bool panicked = total < ManiacRoarPassThreshold;
                string summary = panicked
                    ? "Bạn hoảng loạn trước tiếng gầm của Kẻ Sát Nhân! Lượt tới bị mất -1 bước di chuyển!"
                    : "Bạn giữ vững tinh thần trước tiếng gầm man rợ của Kẻ Sát Nhân!";

                if (panicked)
                {
                    ApplyNextTurnStepPenalty(1);
                }

                Debug.LogWarning($"[TurnManager] Maniac Active Power 'Sát Khí Gầm Rú' (dist={roomDist}, roll={total}, panicked={panicked}).");
                if (Application.isPlaying)
                {
                    HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Boss_ManiacRoar);
                    HauntedMansion.Effects.GameFeedbackDirector.Instance?.PlayBossRoarShockwave(boss.transform.position);
                }

                if (Application.isPlaying && UIManager.Instance != null && !forcedSanityRollTotal.HasValue)
                {
                    UIManager.Instance.ShowSingleRollDiceTray(
                        title: "KỸ NĂNG BOSS — SÁT KHÍ GẦM RÚ",
                        subtitle: $"Kẻ Sát Nhân gầm vang cách {roomDist} phòng! Tung {sanityDice} xúc xắc Tinh Thần (>= {ManiacRoarPassThreshold} chống hoảng loạn)",
                        rolls: rolls,
                        total: total,
                        outcomeSummary: summary,
                        autoDismissSeconds: 1.4f,
                        onFinished: null,
                        interactivePlayerThrow: true);
                }
                else if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowBanner($"SÁT KHÍ GẦM RÚ! {summary}", 4.2f);
                }

                return true;
            }
            else if (boss.Type == MonsterType.Ghost)
            {
                bool didAction = false;

                // 1. Respawn 1 Minion if active minions < 2 (fixes Ghost 5/5 Soul Power reachability!)
                if (HauntSpawnManager.Instance != null && HauntSpawnManager.Instance.CanSpawnMinion)
                {
                    RoomZone spawnRoom = boss.CurrentRoom;
                    if (spawnRoom == null && graph != null && graph.AllRooms.Count > 0)
                        spawnRoom = graph.AllRooms[0];
                    if (spawnRoom != null)
                    {
                        MinionController spawned = HauntSpawnManager.Instance.SpawnMinion(spawnRoom, boss);
                        if (spawned != null)
                        {
                            didAction = true;
                        }
                    }
                }

                // 2. If within <= 2 rooms of Player, dim Player lantern radius (8m -> 4.5m) for 1 turn!
                bool dimmed = false;
                if (roomDist >= 0 && roomDist <= 2)
                {
                    MansionLightingManager.Instance?.ApplyTemporaryLanternDim(4.5f, 1);
                    dimmed = true;
                    didAction = true;
                }

                if (didAction && Application.isPlaying)
                {
                    HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(
                        dimmed ? HauntedMansion.Audio.SoundId.Sfx_Boss_GhostSnuff : HauntedMansion.Audio.SoundId.Sfx_Minion_Spawn);
                }
                if (didAction && UIManager.Instance != null)
                {
                    string msg = dimmed
                        ? "TẮT LỬA & TRIỆU HỒI! Ác Linh tái sinh Tay Sai và thu hẹp đèn pin của bạn còn 4.5m trong 1 lượt!"
                        : "TRIỆU HỒI ÂM BINH! Ác Linh vừa tái sinh thêm 1 Tay Sai mới trong dinh thự!";
                    UIManager.Instance.ShowBanner(msg, 4.5f);
                }

                Debug.LogWarning($"[TurnManager] Ghost Active Power 'Tắt Lửa & Triệu Hồi' (dist={roomDist}, dimmed={dimmed}, didAction={didAction}).");
                return didAction;
            }

            return false;
        }

        private IEnumerator ExecuteMonsterTurnRoutine()
        {
            isProcessingTurn = true;
            monsterTurnCount++;
            currentPhase = TurnPhase.MonsterTurn;
            OnPhaseChanged?.Invoke(TurnPhase.MonsterTurn);

            PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
            if (playerMovement != null)
            {
                playerMovement.SetMovementLocked(true);
            }

            Debug.Log($"[TurnManager] === TURN {turnNumber}: MONSTER TURN #{monsterTurnCount} ===");

            PlayerRoomTracker playerTracker = FindAnyObjectByType<PlayerRoomTracker>();
            PlayerStats playerStats = FindAnyObjectByType<PlayerStats>();

            yield return new WaitForSeconds(0.4f);
            if (StopIfHauntEnded())
                yield break;

            // 1. Move Boss (Ghost or Maniac) — rolls 3 dice (min 1 step), auto brisk roll
            MonsterStats boss = HauntSpawnManager.Instance?.SpawnedBoss;
            if (boss != null && boss.Health > 0)
            {
                MonsterController bossCtrl = boss.GetComponent<MonsterController>();
                if (bossCtrl != null)
                {
                    bool wasStunned = boss.IsStunned;
                    Vector3 bossStartPos = boss.transform.position;
                    bossCtrl.ExecuteTurn(playerTracker, playerStats);
                    if (Application.isPlaying && !wasStunned && bossCtrl.LastAmbushResult == null && boss.CurrentRoom != null)
                    {
                        HauntedMansion.Effects.GameFeedbackDirector.Instance?.GlideMonsterToPosition(boss, bossStartPos, boss.CurrentRoom.GetCenterPosition(), 0.35f);
                        if (bossCtrl.LastMovementSteps > 0)
                        {
                            HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(
                                boss.Type == MonsterType.Maniac
                                    ? HauntedMansion.Audio.SoundId.Sfx_Boss_ManiacStep
                                    : HauntedMansion.Audio.SoundId.Sfx_Boss_GhostWhisper);
                        }
                    }

                    if (!wasStunned && bossCtrl.LastAmbushResult == null &&
                        Application.isPlaying && UIManager.Instance != null && !StopIfHauntEnded())
                    {
                        string bossVn = VietnameseLocalization.GetMonsterDisplayName(boss.Type);
                        UIManager.Instance.ShowSingleRollDiceTray(
                            title: $"LƯỢT QUÁI VẬT — {bossVn.ToUpperInvariant()}",
                            subtitle: $"Tung {bossCtrl.GetMovementDiceCount()} xúc xắc di chuyển (tối thiểu 1 bước)",
                            rolls: bossCtrl.LastMovementRolls,
                            total: bossCtrl.LastMovementSteps,
                            outcomeSummary: $"{bossVn} di chuyển {bossCtrl.LastMovementSteps} bước!",
                            autoDismissSeconds: 0.9f,
                            onFinished: null,
                            interactivePlayerThrow: false);
                    }

                    // Let the player see the Boss movement dice or Boss Ambush duel tray finish cleanly
                    yield return WaitForDiceTrayOrHauntEnd(6.0f);
                }

                // 1b. Every 2 Monster Turns, trigger Boss Active Power!
                if (!StopIfHauntEnded() && monsterTurnCount % 2 == 0 && boss != null && boss.Health > 0 && !boss.IsStunned)
                {
                    if (ExecuteBossActivePower(boss, playerTracker, playerStats))
                    {
                        yield return WaitForDiceTrayOrHauntEnd(6.0f);
                    }
                }
            }

            yield return new WaitForSeconds(0.25f);

            if (StopIfHauntEnded())
                yield break;

            // 2. Move Minions (auto brisk 1-die roll)
            MinionController[] minions = FindObjectsByType<MinionController>();
            foreach (var minion in minions)
            {
                if (minion != null && minion.Stats.Health > 0)
                {
                    bool wasStunned = minion.Stats.IsStunned;
                    Vector3 minionStartPos = minion.transform.position;
                    minion.ExecuteTurn(playerTracker, playerStats);
                    if (Application.isPlaying && !wasStunned && minion != null && minion.Stats.Health > 0 && minion.Stats.CurrentRoom != null)
                    {
                        HauntedMansion.Effects.GameFeedbackDirector.Instance?.GlideMonsterToPosition(minion.Stats, minionStartPos, minion.Stats.CurrentRoom.GetCenterPosition(), 0.28f);
                    }
                    if (!wasStunned && Application.isPlaying && UIManager.Instance != null && !StopIfHauntEnded())
                    {
                        UIManager.Instance.ShowSingleRollDiceTray(
                            title: "LƯỢT QUÁI VẬT — TAY SAI",
                            subtitle: "Tung 1 xúc xắc di chuyển",
                            rolls: minion.LastMovementRolls,
                            total: minion.LastMovementSteps,
                            outcomeSummary: $"Tay Sai di chuyển {minion.LastMovementSteps} bước.",
                            autoDismissSeconds: 0.75f,
                            onFinished: null,
                            interactivePlayerThrow: false);

                        yield return WaitForDiceTrayOrHauntEnd(4.0f);
                    }
                    yield return new WaitForSeconds(0.15f);
                    if (StopIfHauntEnded())
                        yield break;
                }
            }

            yield return new WaitForSeconds(0.25f);

            while (WineCellarTrap.IsAnyTrapDropping)
            {
                yield return null;
            }

            if (StopIfHauntEnded())
                yield break;

            StartPlayerTurn();
        }

        private IEnumerator WaitForDiceTrayOrHauntEnd(float maxWaitSeconds)
        {
            float waited = 0f;
            while (ModalInputLock.IsModalOpen(ModalInputLock.DiceTray))
            {
                if (StopIfHauntEnded())
                    yield break;

                bool waitingForManualThrow = UIManager.Instance != null &&
                                             UIManager.Instance.DiceTrayView != null &&
                                             UIManager.Instance.DiceTrayView.IsWaitingForPlayerThrow;
                if (!waitingForManualThrow)
                {
                    waited += Time.unscaledDeltaTime;
                    if (waited >= maxWaitSeconds)
                        break;
                }
                yield return null;
            }
        }

        private bool StopIfHauntEnded()
        {
            if (IsHauntActive)
                return false;

            isProcessingTurn = false;
            return true;
        }
    }
}
