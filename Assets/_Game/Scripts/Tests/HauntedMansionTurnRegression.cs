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
    public static class HauntedMansionTurnRegression
    {
        private const string GameScenePath = "Assets/_Game/Scenes/Game.unity";
        private const string PendingKey = "HauntedMansion.TurnRegression.Pending";
        private const string PlayModeBypassKey = "HauntedMansion.PlayModeStartScene.Bypass";
        private static int exitCode = 1;

        [MenuItem("Tools/Haunted Mansion/Run Turn Regression")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run the turn regression from Edit Mode.");

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EditorSceneManager.OpenScene(GameScenePath);
            SessionState.SetBool(PlayModeBypassKey, true);
            EditorSceneManager.playModeStartScene = null;
            SessionState.SetBool(PendingKey, true);
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void RegisterPlayModeCallback()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(PendingKey, false))
            {
                SessionState.EraseBool(PendingKey);
                EditorApplication.playModeStateChanged += ExitBatchMode;
                RunInPlayMode();
            }
        }

        private static void ExitBatchMode(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode)
                return;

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
                var turns = TurnManager.Instance;
                var tracker = UnityEngine.Object.FindAnyObjectByType<PlayerRoomTracker>();
                var stats = tracker.GetComponent<PlayerStats>();

                // Set up a Haunt directly for the coroutine regression. Map discovery has its own tests.
                ScenarioManager.Instance.TriggerHaunt(ScenarioType.Ghost, tracker.CurrentRoom);
                Require(game.CurrentPhase == GamePhase.Haunt && game.HasSetpoint && turns.TurnNumber == 1,
                    "The test could not enter a Haunt with a Setpoint.");

                MonsterStats boss = HauntSpawnManager.Instance.SpawnedBoss;
                boss.Stun(1);
                BeginMonsterTurn(turns);
                stats.TakeDamage(StatType.Might, stats.Might);
                Require(game.CurrentPhase == GamePhase.GameOver, "The test Player did not die.");
                int before = speedRolls;
                await Awaitable.WaitForSecondsAsync(1.8f);
                bool gameOverStoppedTurn = boss.IsStunned && game.CurrentPhase == GamePhase.GameOver &&
                    turns.CurrentPhase != TurnPhase.PlayerTurn && speedRolls == before;
                Report("TurnRegression_GameOverStopsPendingBoss", gameOverStoppedTurn,
                    $"stunned={boss.IsStunned}, game={game.CurrentPhase}, turn={turns.CurrentPhase}, rolls={before}->{speedRolls}");

                game.RestoreSetpointSnapshot();
                await Awaitable.NextFrameAsync();
                BeginMonsterTurn(turns);
                stats.TakeDamage(StatType.Might, stats.Might);
                game.RestoreSetpointSnapshot();
                MonsterStats[] restoredEnemies = HauntSpawnManager.Instance.SpawnedMinions
                    .Select(minion => minion.Stats).Append(HauntSpawnManager.Instance.SpawnedBoss).ToArray();
                foreach (MonsterStats enemy in restoredEnemies)
                    enemy.Stun(1);

                before = speedRolls;
                await Awaitable.WaitForSecondsAsync(1.8f);
                bool respawnStoppedTurn = game.CurrentPhase == GamePhase.Haunt && turns.CurrentPhase == TurnPhase.PlayerTurn &&
                    turns.TurnNumber == 1 && speedRolls == before && restoredEnemies.All(enemy => enemy.IsStunned);
                Report("TurnRegression_RespawnCancelsOldCoroutine", respawnStoppedTurn,
                    $"game={game.CurrentPhase}, turn={turns.TurnNumber}, rolls={before}->{speedRolls}");

                BeginMonsterTurn(turns);
                before = speedRolls;
                boss = HauntSpawnManager.Instance.SpawnedBoss;
                boss.TakeDamage(boss.Health);
                await Awaitable.WaitForSecondsAsync(1.8f);
                bool victoryStoppedTurn = game.CurrentPhase == GamePhase.Victory &&
                    turns.CurrentPhase != TurnPhase.PlayerTurn && speedRolls == before;
                Report("TurnRegression_VictoryDoesNotStartPlayerTurn", victoryStoppedTurn,
                    $"game={game.CurrentPhase}, turn={turns.CurrentPhase}, rolls={before}->{speedRolls}");

                // 4. Live PlayMode Keyboard [E] frame test: real PlayerGunCombat.Update() + WineCellarTrap.Update()
                //    running together in Game.unity — zero accidental gun duels with Maniac in Wine Cellar!
                bool liveKeyELeverOk = false;
                GameObject cellarInst = null;
                Keyboard prevKbd = Keyboard.current;
                Keyboard virtualKb = null;
                InputSettings.BackgroundBehavior prevBgBehavior = InputSystem.settings.backgroundBehavior;
                InputSettings.EditorInputBehaviorInPlayMode prevEditorBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
                int liveDuels = 0;
                void CountLiveDuel(DuelResult _) => liveDuels++;
                if (DiceCombatSystem.Instance != null)
                    DiceCombatSystem.Instance.OnDuelCompleted += CountLiveDuel;
                try
                {
                    foreach (MonsterStats m in UnityEngine.Object.FindObjectsByType<MonsterStats>())
                        UnityEngine.Object.Destroy(m.gameObject);
                    await Awaitable.NextFrameAsync();

                    game.ResetForNewRun();
                    turns.ResetForNewRun();
                    ScenarioManager.Instance.ResetScenarios();
                    UIManager.Instance?.ResetForNewRun();
                    stats.ResetStats();

                    GameObject cellarPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_WineCellar.prefab");
                    Require(cellarPf != null, "Room_WineCellar.prefab not found for live PlayMode [E] test.");
                    cellarInst = UnityEngine.Object.Instantiate(cellarPf, new Vector3(28f, 0f, 0f), Quaternion.identity);
                    RoomZone cellarZone = cellarInst.GetComponent<RoomPiece>().GetRoomZone();
                    MansionGraph.Instance.RegisterRoom(cellarZone);

                    ScenarioManager.Instance.TriggerHaunt(ScenarioType.Maniac, cellarZone);
                    await Awaitable.NextFrameAsync();
                    if (UIManager.Instance != null && UIManager.Instance.DiceTrayView != null && UIManager.Instance.DiceTrayView.IsShowing)
                        UIManager.Instance.DiceTrayView.Hide(invokePendingCallback: false);
                    ModalInputLock.ReleaseAll();
                    await Awaitable.NextFrameAsync();

                    WineCellarTrap trap = cellarInst.GetComponentInChildren<WineCellarTrap>(true);
                    Transform leverTr = cellarInst.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Lever");
                    Require(trap != null && leverTr != null, "WineCellarTrap or Lever transform not found in Room_WineCellar prefab.");
                    MonsterStats maniac = HauntSpawnManager.Instance.SpawnedBoss;
                    maniac.SetCurrentRoom(cellarZone);
                    tracker.SetCurrentRoom(cellarZone);
                    tracker.transform.position = leverTr.position;
                    Physics2D.SyncTransforms();

                    InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    virtualKb = InputSystem.AddDevice<Keyboard>("TestKeyboard_TurnRegression");
                    InputSystem.EnableDevice(virtualKb);
                    virtualKb.MakeCurrent();
                    await Awaitable.NextFrameAsync();

                    // Step A: Press real [E] at Lever WITHOUT Pin -> 0 duels, missing-pin Vietnamese feedback!
                    InputSystem.QueueStateEvent(virtualKb, new KeyboardState(Key.E));
                    await Awaitable.NextFrameAsync();
                    await Awaitable.NextFrameAsync();
                    bool noPinHandledCleanly = liveDuels == 0 && !trap.IsTriggered &&
                        trap.LastInteractionFeedback.Contains("Chốt Khóa Mồi Bẫy");

                    // Release [E] cleanly across frames
                    InputSystem.QueueStateEvent(virtualKb, new KeyboardState());
                    await Awaitable.NextFrameAsync();
                    await Awaitable.NextFrameAsync();

                    // Step B: Collect Pin, press real [E] at Lever WITH Maniac under chandelier -> 0 duels, trap triggers!
                    ScenarioManager.Instance.MarkManiacTrapPinCollected();
                    InputSystem.QueueStateEvent(virtualKb, new KeyboardState(Key.E));
                    await Awaitable.NextFrameAsync();
                    await Awaitable.NextFrameAsync();
                    bool armedTriggerCleanly = liveDuels == 0 && trap.IsTriggered;

                    InputSystem.QueueStateEvent(virtualKb, new KeyboardState());
                    await Awaitable.NextFrameAsync();

                    // Step C: Live PlayMode Keyboard [E] test for MirrorRoomRitual with Ghost in Mirror Room!
                    GameObject mirrorPf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Rooms/Room_MirrorRoom.prefab");
                    Require(mirrorPf != null, "Room_MirrorRoom.prefab not found for live PlayMode [E] test.");
                    GameObject mirrorInst = UnityEngine.Object.Instantiate(mirrorPf, new Vector3(42f, 0f, 0f), Quaternion.identity);
                    bool ritualLiveOk = false;
                    try
                    {
                        foreach (MonsterStats m in UnityEngine.Object.FindObjectsByType<MonsterStats>())
                            UnityEngine.Object.Destroy(m.gameObject);
                        await Awaitable.NextFrameAsync();

                        game.ResetForNewRun();
                        turns.ResetForNewRun();
                        ScenarioManager.Instance.ResetScenarios();
                        QuestJournalManager.Instance?.ResetForNewRun();
                        UIManager.Instance?.ResetForNewRun();
                        stats.ResetStats();

                        RoomZone mirrorZone = mirrorInst.GetComponent<RoomPiece>().GetRoomZone();
                        MansionGraph.Instance.RegisterRoom(mirrorZone);
                        ScenarioManager.Instance.TriggerHaunt(ScenarioType.Ghost, mirrorZone);
                        await Awaitable.NextFrameAsync();
                        if (UIManager.Instance != null && UIManager.Instance.DiceTrayView != null && UIManager.Instance.DiceTrayView.IsShowing)
                            UIManager.Instance.DiceTrayView.Hide(invokePendingCallback: false);
                        ModalInputLock.ReleaseAll();
                        await Awaitable.NextFrameAsync();

                        MonsterStats ghost = HauntSpawnManager.Instance.SpawnedBoss;
                        ghost.SetCurrentRoom(mirrorZone);
                        tracker.SetCurrentRoom(mirrorZone);
                        tracker.transform.position = mirrorZone.GetCenterPosition();
                        QuestJournalManager.Instance.RecordLibraryClue(LibraryClue.ClueText);
                        HauntedMansion.Items.InventoryManager.Instance.AddItem(new HauntedMansion.Items.ItemData { itemId = "live_armor", itemName = "Armor", itemType = HauntedMansion.Items.ItemType.Armor });
                        HauntedMansion.Items.InventoryManager.Instance.AddItem(new HauntedMansion.Items.ItemData { itemId = "live_shoes", itemName = "Shoes", itemType = HauntedMansion.Items.ItemType.Shoes });
                        Physics2D.SyncTransforms();

                        MirrorRoomRitual ritual = mirrorInst.GetComponentInChildren<MirrorRoomRitual>(true);
                        int duelsBeforeRitual = liveDuels;
                        InputSystem.QueueStateEvent(virtualKb, new KeyboardState(Key.E));
                        await Awaitable.NextFrameAsync();
                        await Awaitable.NextFrameAsync();
                        ritualLiveOk = liveDuels == duelsBeforeRitual && ritual.IsRitualCompleted && game.CurrentPhase == GamePhase.Victory;

                        InputSystem.QueueStateEvent(virtualKb, new KeyboardState());
                        await Awaitable.NextFrameAsync();
                    }
                    finally
                    {
                        UnityEngine.Object.Destroy(mirrorInst);
                    }

                    liveKeyELeverOk = noPinHandledCleanly && armedTriggerCleanly && ritualLiveOk;
                    Report("TurnRegression_LivePlayModeKeyE_LeverAndRitualPrioritizeOverCombat", liveKeyELeverOk,
                        $"noPinOk={noPinHandledCleanly}, armedOk={armedTriggerCleanly}, ritualOk={ritualLiveOk}, duels={liveDuels}, fb='{trap.LastInteractionFeedback}'");
                }
                finally
                {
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

                exitCode = gameOverStoppedTurn && respawnStoppedTurn && victoryStoppedTurn && liveKeyELeverOk ? 0 : 1;
            }
            catch (Exception exception)
            {
                Debug.LogError("[FAIL] TurnRegression " + exception);
            }
            finally
            {
                DiceSystem.OnDiceRolled -= CountSpeedRoll;
                EditorApplication.ExitPlaymode();
            }
        }

        private static void BeginMonsterTurn(TurnManager turns)
        {
            turns.EndPlayerTurn();
            Require(turns.CurrentPhase == TurnPhase.MonsterTurn, "The test did not enter MonsterTurn.");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }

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
