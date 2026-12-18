#if UNITY_EDITOR
using System;
using System.Linq;
using HauntedMansion.Combat;
using HauntedMansion.Core;
using HauntedMansion.Dice;
using HauntedMansion.Enemy;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace HauntedMansion.Tests
{
    // Bộ kiểm thử hồi quy luồng chuyển lượt (Turn), hủy coroutine và ưu tiên phím [E] trong Play Mode
    public static class HauntedMansionTurnRegression
    {
        // Đường dẫn scene Game chính để chạy kiểm thử
        private const string GameScenePath = "Assets/_Game/Scenes/Game.unity";
        // Khóa SessionState đánh dấu đang chờ kích hoạt bài test sau khi vào Play Mode
        private const string PendingKey = "HauntedMansion.TurnRegression.Pending";
        // Khóa SessionState tạm thời bỏ qua playModeStartScene để mở đúng Game.unity
        private const string PlayModeBypassKey = "HauntedMansion.PlayModeStartScene.Bypass";
        // Mã thoát trả về cho Unity batch mode (0 là đạt, 1 là thất bại)
        private static int exitCode = 1;

        // Mục menu Editor mở scene Game.unity và tự động vào Play Mode để chạy bộ test hồi quy
        [MenuItem("Tools/Haunted Mansion/Run Turn Regression")]
        public static void Run()
        {
            // Bắt buộc phải khởi chạy bài test từ Edit Mode để trạng thái scene sạch sẽ
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run the turn regression from Edit Mode.");

            // Hỏi lưu các scene đang chỉnh sửa; hủy nếu người dùng chọn Cancel
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            // Mở Game.unity, tạm tắt start scene mặc định, đặt cờ chờ test rồi vào Play Mode
            EditorSceneManager.OpenScene(GameScenePath);
            SessionState.SetBool(PlayModeBypassKey, true);
            EditorSceneManager.playModeStartScene = null;
            SessionState.SetBool(PendingKey, true);
            EditorApplication.EnterPlaymode();
        }

        // Đăng ký sự kiện theo dõi chuyển đổi Play Mode mỗi khi Editor nạp lại domain
        [InitializeOnLoadMethod]
        private static void RegisterPlayModeCallback()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        // Tự động bắt đầu hàm kiểm thử ngay khi Unity vừa chuyển xong sang Play Mode
        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            // Chỉ kích hoạt nếu có cờ PendingKey được đặt trước bởi Run()
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(PendingKey, false))
            {
                // Xóa cờ chờ, gắn callback thoát batch mode rồi chạy kiểm thử
                SessionState.EraseBool(PendingKey);
                EditorApplication.playModeStateChanged += ExitBatchMode;
                RunInPlayMode();
            }
        }

        // Khi rời Play Mode về lại Edit Mode thì dọn cờ bypass và thoát process nếu chạy ở batch mode
        private static void ExitBatchMode(PlayModeStateChange state)
        {
            // Bỏ qua các trạng thái chuyển tiếp khác ngoài EnteredEditMode
            if (state != PlayModeStateChange.EnteredEditMode)
                return;

            // Hủy đăng ký sự kiện, xóa khóa bypass và trả mã thoát khi chạy CI/headless
            EditorApplication.playModeStateChanged -= ExitBatchMode;
            SessionState.EraseBool(PlayModeBypassKey);
            if (Application.isBatchMode)
                EditorApplication.Exit(exitCode);
        }

        private static async void RunInPlayMode() // Chạy kịch bản kiểm thử hồi quy tự động luồng lượt đi trong Play Mode.
        {
            int speedRolls = 0; // Biến đếm số lần tung xúc xắc tốc độ diễn ra trong lúc kiểm thử.
            void CountSpeedRoll(int total, int[] dice, string context) // Hàm cục bộ dùng để đếm mỗi khi sự kiện tung xúc xắc di chuyển phát ra.
            {
                if (context == "Speed Movement Roll") // Lọc đúng sự kiện tung xúc xắc dành cho lượt di chuyển tốc độ.
                    speedRolls++; // Tăng biến đếm số lần tung xúc xắc di chuyển thêm một.
            }

            DiceSystem.OnDiceRolled += CountSpeedRoll; // Đăng ký lắng nghe sự kiện OnDiceRolled để theo dõi các lần tung xúc xắc.
            exitCode = 1; // Đặt mã thoát mặc định là 1, chỉ đổi thành 0 nếu toàn bộ test đạt.
            try // Bắt đầu khối try để đảm bảo luôn dọn dẹp và ghi kết quả khi kết thúc.
            {
                await Awaitable.NextFrameAsync(); // Chờ sang khung hình tiếp theo để các thành phần trong Scene khởi tạo xong.
                var game = GameManager.Instance; // Lấy thể hiện của GameManager hiện tại để bắt đầu kiểm tra trạng thái ván đấu.
                // Lấy TurnManager cùng thành phần theo dõi phòng và chỉ số của người chơi
                var turns = TurnManager.Instance;
                var tracker = UnityEngine.Object.FindAnyObjectByType<PlayerRoomTracker>();
                var stats = tracker.GetComponent<PlayerStats>();

                // Kích hoạt thẳng kịch bản Haunt để kiểm thử coroutine lượt chơi; phần khám phá bản đồ đã có test riêng.
                ScenarioManager.Instance.TriggerHaunt(ScenarioType.Ghost, tracker.CurrentRoom);
                Require(game.CurrentPhase == GamePhase.Haunt && game.HasSetpoint && turns.TurnNumber == 1,
                    "The test could not enter a Haunt with a Setpoint.");

                // Test 1: Game Over phải chặn Boss đang chờ hành động và không được mở lượt người chơi mới
                MonsterStats boss = HauntSpawnManager.Instance.SpawnedBoss;
                boss.Stun(1);
                BeginMonsterTurn(turns);
                stats.TakeDamage(StatType.Might, stats.Might);
                Require(game.CurrentPhase == GamePhase.GameOver, "The test Player did not die.");
                int before = speedRolls;
                // Đợi 1.8 giây để chắc chắn coroutine lượt quái cũ không chạy tiếp và không tung xúc xắc
                await Awaitable.WaitForSecondsAsync(1.8f);
                bool gameOverStoppedTurn = boss.IsStunned && game.CurrentPhase == GamePhase.GameOver &&
                    turns.CurrentPhase != TurnPhase.PlayerTurn && speedRolls == before;
                Report("TurnRegression_GameOverStopsPendingBoss", gameOverStoppedTurn,
                    $"stunned={boss.IsStunned}, game={game.CurrentPhase}, turn={turns.CurrentPhase}, rolls={before}->{speedRolls}");

                // Test 2: Hồi sinh tại Setpoint phải hủy coroutine lượt quái cũ và giữ nguyên trạng thái choáng của kẻ địch
                game.RestoreSetpointSnapshot();
                await Awaitable.NextFrameAsync();
                BeginMonsterTurn(turns);
                stats.TakeDamage(StatType.Might, stats.Might);
                game.RestoreSetpointSnapshot();
                // Gom toàn bộ quái con và Boss sau khi khôi phục rồi gây choáng 1 lượt để kiểm chứng coroutine cũ bị hủy
                MonsterStats[] restoredEnemies = HauntSpawnManager.Instance.SpawnedMinions
                    .Select(minion => minion.Stats).Append(HauntSpawnManager.Instance.SpawnedBoss).ToArray();
                foreach (MonsterStats enemy in restoredEnemies)
                    enemy.Stun(1);

                before = speedRolls;
                // Chờ 1.8 giây xem có lần tung xúc xắc ma nào từ coroutine cũ hay không
                await Awaitable.WaitForSecondsAsync(1.8f);
                bool respawnStoppedTurn = game.CurrentPhase == GamePhase.Haunt && turns.CurrentPhase == TurnPhase.PlayerTurn &&
                    turns.TurnNumber == 1 && speedRolls == before && restoredEnemies.All(enemy => enemy.IsStunned);
                Report("TurnRegression_RespawnCancelsOldCoroutine", respawnStoppedTurn,
                    $"game={game.CurrentPhase}, turn={turns.TurnNumber}, rolls={before}->{speedRolls}");

                // Test 3: Chiến thắng (Victory) giữa lượt quái không được tự ý chuyển sang lượt người chơi
                BeginMonsterTurn(turns);
                before = speedRolls;
                boss = HauntSpawnManager.Instance.SpawnedBoss;
                boss.TakeDamage(boss.Health);
                await Awaitable.WaitForSecondsAsync(1.8f);
                bool victoryStoppedTurn = game.CurrentPhase == GamePhase.Victory &&
                    turns.CurrentPhase != TurnPhase.PlayerTurn && speedRolls == before;
                Report("TurnRegression_VictoryDoesNotStartPlayerTurn", victoryStoppedTurn,
                    $"game={game.CurrentPhase}, turn={turns.CurrentPhase}, rolls={before}->{speedRolls}");

                // 4. Kiểm thử phím [E] trực tiếp trong Play Mode: PlayerGunCombat.Update() và WineCellarTrap.Update()
                //    cùng chạy trong Game.unity — đảm bảo không vô tình bắn nhau với Maniac trong Hầm Rượu!
                bool liveKeyELeverOk = false;
                GameObject cellarInst = null;
                // Sao lưu bàn phím và thiết lập Input System hiện tại để hoàn nguyên trong khối finally
                Keyboard prevKbd = Keyboard.current;
                Keyboard virtualKb = null;
                InputSettings.BackgroundBehavior prevBgBehavior = InputSystem.settings.backgroundBehavior;
                InputSettings.EditorInputBehaviorInPlayMode prevEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
                int liveDuels = 0;
                // Hàm đếm cục bộ mỗi khi có giao tranh xúc xắc xảy ra ngoài ý muốn
                void CountLiveDuel(DuelResult _) => liveDuels++;
                if (DiceCombatSystem.Instance != null)
                    DiceCombatSystem.Instance.OnDuelCompleted += CountLiveDuel;
                try
                {
                    // Xóa toàn bộ quái cũ trước khi dựng bối cảnh Hầm Rượu mới
                    foreach (MonsterStats m in UnityEngine.Object.FindObjectsByType<MonsterStats>())
                        UnityEngine.Object.Destroy(m.gameObject);
                    await Awaitable.NextFrameAsync();

                    // Đặt lại toàn bộ các manager và chỉ số người chơi như đầu ván mới
                    game.ResetForNewRun();
                    turns.ResetForNewRun();
                    ScenarioManager.Instance.ResetScenarios();
                    UIManager.Instance?.ResetForNewRun();
                    stats.ResetStats();

                    // Nạp prefab Hầm Rượu, đăng ký vào đồ thị dinh thự và kích hoạt kịch bản Maniac
                    GameObject cellarPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_WineCellar.prefab");
                    Require(cellarPf != null, "Room_WineCellar.prefab not found for live PlayMode [E] test.");
                    cellarInst = UnityEngine.Object.Instantiate(cellarPf, new Vector3(28f, 0f, 0f), Quaternion.identity);
                    RoomZone cellarZone = cellarInst.GetComponent<RoomPiece>().GetRoomZone();
                    MansionGraph.Instance.RegisterRoom(cellarZone);

                    ScenarioManager.Instance.TriggerHaunt(ScenarioType.Maniac, cellarZone);
                    await Awaitable.NextFrameAsync();
                    // Đóng khay xúc xắc nếu đang mở và giải phóng mọi khóa modal để bàn phím ảo đi thẳng vào gameplay
                    if (UIManager.Instance != null && UIManager.Instance.DiceTrayView != null && UIManager.Instance.DiceTrayView.IsShowing)
                        UIManager.Instance.DiceTrayView.Hide(invokePendingCallback: false);
                    ModalInputLock.ReleaseAll();
                    await Awaitable.NextFrameAsync();

                    // Tìm script bẫy đèn chùm và cần gạt, đặt cả Maniac lẫn người chơi vào vị trí tương tác
                    WineCellarTrap trap = cellarInst.GetComponentInChildren<WineCellarTrap>(true);
                    Transform leverTr = cellarInst.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Lever");
                    Require(trap != null && leverTr != null, "WineCellarTrap or Lever transform not found in Room_WineCellar prefab.");
                    MonsterStats maniac = HauntSpawnManager.Instance.SpawnedBoss;
                    maniac.SetCurrentRoom(cellarZone);
                    tracker.SetCurrentRoom(cellarZone);
                    tracker.transform.position = leverTr.position;
                    Physics2D.SyncTransforms();

                    // Cấu hình Input System nhận phím ảo kể cả khi cửa sổ game không được focus
                    InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    virtualKb = InputSystem.AddDevice<Keyboard>("TestKeyboard_TurnRegression");
                    InputSystem.EnableDevice(virtualKb);
                    virtualKb.MakeCurrent();
                    await Awaitable.NextFrameAsync();

                    // Bước A: Nhấn phím [E] thật tại Cần Gạt khi CHƯA có Chốt -> 0 giao tranh, hiện phản hồi tiếng Việt thiếu chốt!
                    InputSystem.QueueStateEvent(virtualKb, new KeyboardState(Key.E));
                    await Awaitable.NextFrameAsync();
                    await Awaitable.NextFrameAsync();
                    bool noPinHandledCleanly = liveDuels == 0 && !trap.IsTriggered &&
                        trap.LastInteractionFeedback.Contains("Chốt Khóa Mồi Bẫy");

                    // Nhả phím [E] gọn gàng qua 2 frame để tránh kẹt sự kiện nhấn giữ
                    InputSystem.QueueStateEvent(virtualKb, new KeyboardState());
                    await Awaitable.NextFrameAsync();
                    await Awaitable.NextFrameAsync();

                    // Bước B: Nhặt Chốt rồi nhấn phím [E] thật tại Cần Gạt khi Maniac đang dưới đèn chùm -> 0 giao tranh, bẫy kích hoạt!
                    ScenarioManager.Instance.MarkManiacTrapPinCollected();
                    InputSystem.QueueStateEvent(virtualKb, new KeyboardState(Key.E));
                    await Awaitable.NextFrameAsync();
                    await Awaitable.NextFrameAsync();
                    bool armedTriggerCleanly = liveDuels == 0 && trap.IsTriggered;

                    // Nhả phím [E] trước khi sang bước kiểm thử tiếp theo
                    InputSystem.QueueStateEvent(virtualKb, new KeyboardState());
                    await Awaitable.NextFrameAsync();

                    // Bước C: Kiểm thử phím [E] thật cho nghi lễ MirrorRoomRitual khi Ghost đang ở trong Phòng Gương!
                    GameObject mirrorPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_MirrorRoom.prefab");
                    Require(mirrorPf != null, "Room_MirrorRoom.prefab not found for live PlayMode [E] test.");
                    GameObject mirrorInst = UnityEngine.Object.Instantiate(mirrorPf, new Vector3(42f, 0f, 0f), Quaternion.identity);
                    bool ritualLiveOk = false;
                    try
                    {
                        // Dọn sạch quái cũ và reset trạng thái game cho kịch bản Phòng Gương
                        foreach (MonsterStats m in UnityEngine.Object.FindObjectsByType<MonsterStats>())
                            UnityEngine.Object.Destroy(m.gameObject);
                        await Awaitable.NextFrameAsync();

                        game.ResetForNewRun();
                        turns.ResetForNewRun();
                        ScenarioManager.Instance.ResetScenarios();
                        QuestJournalManager.Instance?.ResetForNewRun();
                        UIManager.Instance?.ResetForNewRun();
                        stats.ResetStats();

                        // Đăng ký Phòng Gương vào đồ thị và kích hoạt kịch bản Ác Linh (Ghost)
                        RoomZone mirrorZone = mirrorInst.GetComponent<RoomPiece>().GetRoomZone();
                        MansionGraph.Instance.RegisterRoom(mirrorZone);
                        ScenarioManager.Instance.TriggerHaunt(ScenarioType.Ghost, mirrorZone);
                        await Awaitable.NextFrameAsync();
                        // Tắt khay xúc xắc và gỡ khóa input nếu có để mô phỏng phím [E]
                        if (UIManager.Instance != null && UIManager.Instance.DiceTrayView != null && UIManager.Instance.DiceTrayView.IsShowing)
                            UIManager.Instance.DiceTrayView.Hide(invokePendingCallback: false);
                        ModalInputLock.ReleaseAll();
                        await Awaitable.NextFrameAsync();

                        // Đưa cả Ghost lẫn người chơi vào giữa Phòng Gương, nạp đủ manh mối và trang bị để hoàn tất nghi lễ
                        MonsterStats ghost = HauntSpawnManager.Instance.SpawnedBoss;
                        ghost.SetCurrentRoom(mirrorZone);
                        tracker.SetCurrentRoom(mirrorZone);
                        tracker.transform.position = mirrorZone.GetCenterPosition();
                        QuestJournalManager.Instance.RecordLibraryClue(LibraryClue.ClueText);
                        HauntedMansion.Items.InventoryManager.Instance.AddItem(new HauntedMansion.Items.ItemData { itemId = "live_armor", itemName = "Armor", itemType = HauntedMansion.Items.ItemType.Armor });
                        HauntedMansion.Items.InventoryManager.Instance.AddItem(new HauntedMansion.Items.ItemData { itemId = "live_shoes", itemName = "Shoes", itemType = HauntedMansion.Items.ItemType.Shoes });
                        Physics2D.SyncTransforms();

                        // Nhấn phím [E] và xác nhận nghi lễ được ưu tiên thay vì bắn súng, đồng thời thắng game ngay
                        MirrorRoomRitual ritual = mirrorInst.GetComponentInChildren<MirrorRoomRitual>(true);
                        int duelsBeforeRitual = liveDuels;
                        InputSystem.QueueStateEvent(virtualKb, new KeyboardState(Key.E));
                        await Awaitable.NextFrameAsync();
                        await Awaitable.NextFrameAsync();
                        ritualLiveOk = liveDuels == duelsBeforeRitual && ritual.IsRitualCompleted && game.CurrentPhase == GamePhase.Victory;

                        // Nhả phím [E] sau khi hoàn thành kiểm tra
                        InputSystem.QueueStateEvent(virtualKb, new KeyboardState());
                        await Awaitable.NextFrameAsync();
                    }
                    finally
                    {
                        // Luôn hủy instance Phòng Gương tạm dù test đạt hay lỗi
                        UnityEngine.Object.Destroy(mirrorInst);
                    }

                    // Tổng hợp kết quả kiểm thử phím [E] trực tiếp và ghi log báo cáo
                    liveKeyELeverOk = noPinHandledCleanly && armedTriggerCleanly && ritualLiveOk;
                    Report("TurnRegression_LivePlayModeKeyE_LeverAndRitualPrioritizeOverCombat", liveKeyELeverOk,
                        $"noPinOk={noPinHandledCleanly}, armedOk={armedTriggerCleanly}, ritualOk={ritualLiveOk}, duels={liveDuels}, fb='{trap.LastInteractionFeedback}'");
                }
                finally
                {
                    // Hủy đăng ký sự kiện, gỡ bàn phím ảo, khôi phục cài đặt Input System và xóa Hầm Rượu tạm
                    if (DiceCombatSystem.Instance != null)
                        DiceCombatSystem.Instance.OnDuelCompleted -= CountLiveDuel;
                    if (virtualKb != null && virtualKb.added)
                        InputSystem.RemoveDevice(virtualKb);
                    if (prevKbd != null && prevKbd.added)
                        prevKbd.MakeCurrent();
                    InputSystem.settings.backgroundBehavior = prevBgBehavior;
                    InputSystem.settings.editorInputBehaviorInPlayMode = prevEditorBehavior;
                    if (cellarInst != null)
                        UnityEngine.Object.Destroy(cellarInst);
                }

                // Chỉ trả exitCode = 0 khi tất cả 4 bài kiểm thử đều vượt qua
                exitCode = gameOverStoppedTurn && respawnStoppedTurn && victoryStoppedTurn && liveKeyELeverOk ? 0 : 1;
            }
            catch (Exception exception)
            {
                // Ghi log lỗi ngoại lệ nếu bất kỳ bước kiểm thử nào bị văng exception
                Debug.LogError("[FAIL] TurnRegression " + exception);
            }
            finally
            {
                // Luôn gỡ listener xúc xắc và thoát Play Mode khi kết thúc bộ test
                DiceSystem.OnDiceRolled -= CountSpeedRoll;
                EditorApplication.ExitPlaymode();
            }
        }

        // Kết thúc lượt người chơi để chuyển sang lượt quái và kiểm tra bắt buộc đã vào MonsterTurn
        private static void BeginMonsterTurn(TurnManager turns)
        {
            turns.EndPlayerTurn();
            Require(turns.CurrentPhase == TurnPhase.MonsterTurn, "The test did not enter MonsterTurn.");
        }

        // Kiểm tra điều kiện tiên quyết của bài test; ném ngoại lệ nếu sai để dừng test ngay
        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }

        // In kết quả từng bài test theo định dạng [PASS] hoặc [FAIL] ra Console Unity
        private static void Report(string name, bool passed, string result)
        {
            string message = $"[{(passed ? "PASS" : "FAIL")}] {name} | {result}";
            if (passed)
                Debug.Log(message);
            else
                Debug.LogError(message);
        }
    }
}
#endif
