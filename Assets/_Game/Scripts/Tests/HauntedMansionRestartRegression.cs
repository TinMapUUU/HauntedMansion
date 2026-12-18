#if UNITY_EDITOR
using System;
using System.Linq;
using HauntedMansion.Combat;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HauntedMansion.Tests
{
    // Bộ kiểm thử hồi quy tự động xác minh việc tải lại màn chơi (RestartGame) làm sạch hoàn toàn mọi trạng thái và manager.
    public static class HauntedMansionRestartRegression
    {
        // Đường dẫn scene chính của trò chơi.
        private const string GameScenePath = "Assets/_Game/Scenes/Game.unity";
        // Khóa SessionState báo hiệu đang chờ chạy kiểm thử sau khi vào Play Mode.
        private const string PendingKey = "HauntedMansion.RestartRegression.Pending";
        // Khóa SessionState bỏ qua scene khởi đầu mặc định của Play Mode.
        private const string PlayModeBypassKey = "HauntedMansion.PlayModeStartScene.Bypass";
        // Mã thoát tiến trình khi chạy batch mode (0 = thành công, 1 = thất bại).
        private static int exitCode = 1;

        // Mục menu trong Unity Editor để mở scene game và bắt đầu kiểm thử hồi quy khởi động lại.
        [MenuItem("Tools/Haunted Mansion/Run Restart Regression")]
        public static void Run()
        {
            // Bắt buộc phải khởi chạy từ Edit Mode để quản lý chuyển đổi trạng thái sạch sẽ.
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run the restart regression from Edit Mode.");

            // Hỏi người dùng lưu các scene đang chỉnh sửa; dừng lại nếu người dùng chọn hủy.
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            // Mở scene Game.unity và tắt cấu hình playModeStartScene để vào trực tiếp scene cần test.
            EditorSceneManager.OpenScene(GameScenePath);
            SessionState.SetBool(PlayModeBypassKey, true);
            EditorSceneManager.playModeStartScene = null;
            // Đánh dấu cờ chờ chạy kiểm thử rồi chuyển Editor sang Play Mode.
            SessionState.SetBool(PendingKey, true);
            EditorApplication.EnterPlaymode();
        }

        // Đăng ký callback theo dõi chuyển đổi trạng thái Play Mode mỗi khi domain reload trong Editor.
        [InitializeOnLoadMethod]
        private static void RegisterPlayModeCallback()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        // Kích hoạt bài test ngay khi Editor vừa bước vào Play Mode nếu có cờ PendingKey đang bật.
        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(PendingKey, false))
            {
                // Xóa cờ để tránh chạy lặp lại ở các lần vào Play Mode tiếp theo.
                SessionState.EraseBool(PendingKey);
                // Đăng ký hàm dọn dẹp và thoát batch mode sau khi quay lại Edit Mode.
                EditorApplication.playModeStateChanged += ExitBatchMode;
                // Thực thi toàn bộ kịch bản kiểm thử bất đồng bộ trong Play Mode.
                RunInPlayMode();
            }
        }

        // Dọn cờ tạm và thoát Unity batch mode kèm exitCode sau khi bài test rời Play Mode về Edit Mode.
        private static void ExitBatchMode(PlayModeStateChange state)
        {
            // Chỉ xử lý đúng thời điểm đã quay về Edit Mode.
            if (state != PlayModeStateChange.EnteredEditMode)
                return;

            // Hủy đăng ký sự kiện và xóa cờ bỏ qua scene khởi đầu.
            EditorApplication.playModeStateChanged -= ExitBatchMode;
            SessionState.EraseBool(PlayModeBypassKey);
            // Nếu đang chạy CI/batch mode thì thoát Editor với mã kết quả tương ứng.
            if (Application.isBatchMode)
                EditorApplication.Exit(exitCode);
        }

        // Thực hiện 2 vòng làm bẩn trạng thái -> chết -> gọi RestartGame -> xác nhận scene mới hoàn toàn sạch.
        private static async void RunInPlayMode()
        {
            try
            {
                // Chờ 1 frame để Awake/Start của toàn bộ object trong scene chạy xong.
                await Awaitable.NextFrameAsync();
                // Lấy người chơi ban đầu và kiểm tra thành phần PlayerStats.
                PlayerRoomTracker player = Find<PlayerRoomTracker>();
                PlayerStats initialStats = player.GetComponent<PlayerStats>();
                Check(initialStats != null, "The initial Player is missing PlayerStats.");
                // Lưu lại chỉ số và bộ thẻ phòng ban đầu để đối chiếu sau mỗi lần reload.
                PlayerStatsSnapshot startingStats = initialStats.CreateSnapshot();
                string[] startingCards = Deck(Find<RoomPlacementManager>());
                // Xác nhận trạng thái khởi đầu của ván game là hoàn toàn mới.
                RequireFreshGame(player, startingStats, startingCards);

                // Lặp 2 lần liên tiếp để bắt cả lỗi rò rỉ tích lũy qua nhiều lần restart.
                for (int attempt = 1; attempt <= 2; attempt++)
                {
                    // Giữ tham chiếu tới tất cả manager cũ để sau reload xác nhận chúng đều đã bị hủy.
                    GameManager oldGame = GameManager.Instance;
                    TurnManager oldTurns = TurnManager.Instance;
                    InventoryManager oldInventory = InventoryManager.Instance;
                    ScenarioManager oldScenario = ScenarioManager.Instance;
                    HauntSpawnManager oldSpawns = HauntSpawnManager.Instance;
                    MansionGraph oldGraph = MansionGraph.Instance;
                    UIManager oldHud = UIManager.Instance;
                    DiceCombatSystem oldCombat = DiceCombatSystem.Instance;
                    RoomPlacementManager oldPlacement = Find<RoomPlacementManager>();

                    // Thay đổi trạng thái game thông qua các API gameplay thật trước khi tải lại scene.
                    oldPlacement.GetRoomForDoor(UnityEngine.Object.FindAnyObjectByType<ExplorationDoor>());
                    oldInventory.ConsumeGunAmmo();
                    PlayerStats oldStats = player.GetComponent<PlayerStats>();
                    oldStats.TakeDamage(StatType.Sanity, 1);
                    // Kích hoạt Haunt kịch bản Ghost và kiểm tra phase, Setpoint và lượt chơi đầu tiên.
                    oldScenario.TriggerHaunt(ScenarioType.Ghost, player.CurrentRoom);
                    Check(oldGame.CurrentPhase == GamePhase.Haunt && oldGame.HasSetpoint &&
                        oldTurns.CurrentPhase == TurnPhase.PlayerTurn && oldTurns.TurnNumber == 1,
                        "The test did not enter an active Haunt with a Setpoint.");

                    // Kết thúc lượt người chơi để xác nhận chuyển sang lượt quái vật.
                    oldTurns.EndPlayerTurn();
                    Check(oldTurns.CurrentPhase == TurnPhase.MonsterTurn, "The monster turn did not start.");
                    // Đếm số lần phát sự kiện Game Over và gây sát thương chết người để kiểm tra thông báo đúng 1 lần.
                    int oldGameOverNotifications = 0;
                    oldGame.OnGameOverTriggered += _ => oldGameOverNotifications++;
                    oldStats.TakeDamage(StatType.Might, oldStats.Might);
                    Check(oldGame.CurrentPhase == GamePhase.GameOver && oldGameOverNotifications == 1,
                        "Player death did not reach GameManager once.");

                    // Gọi RestartGame và chờ tối đa 30 giây cho đối tượng Player cũ bị gỡ bỏ sau reload scene.
                    oldGame.RestartGame();
                    double deadline = Time.realtimeSinceStartupAsDouble + 30;
                    while (player != null && Time.realtimeSinceStartupAsDouble < deadline)
                        await Awaitable.NextFrameAsync();

                    // Xác nhận Player cũ đã thực sự bị hủy, rồi đợi thêm 1 frame để scene mới khởi tạo xong.
                    Check(player == null, "Restart did not unload the old Player.");
                    await Awaitable.NextFrameAsync();
                    // Tìm Player mới và kiểm tra lại toàn bộ trạng thái ban đầu.
                    player = Find<PlayerRoomTracker>();
                    RequireFreshGame(player, startingStats, startingCards);
                    // Xác nhận không có manager nào của scene cũ còn sót lại sau reload.
                    Check(oldGame == null && oldTurns == null && oldInventory == null && oldScenario == null &&
                        oldSpawns == null && oldGraph == null && oldHud == null && oldCombat == null && oldPlacement == null,
                        "A manager from the previous scene survived the reload.");
                    // Ghi log thành công cho lần reload hiện tại.
                    Debug.Log($"[PASS] RestartRegression_Reload{attempt}_FreshGameAndPlayer");
                }

                // Cả 2 lần reload đều đạt yêu cầu, đặt exitCode = 0.
                exitCode = 0;
                Debug.Log("[RESTART REGRESSION] 2 reloads passed.");
            }
            catch (Exception exception)
            {
                // Bắt mọi ngoại lệ kiểm thử, đặt exitCode lỗi và in chi tiết ra Console.
                exitCode = 1;
                Debug.LogError("[FAIL] RestartRegression " + exception);
            }
            finally
            {
                // Luôn thoát Play Mode sau khi chạy xong (dù đạt hay lỗi).
                EditorApplication.ExitPlaymode();
            }
        }

        // Kiểm tra toàn diện rằng người chơi, chỉ số, manager, quái vật, túi đồ, bản đồ và bộ thẻ phòng đều về trạng thái khởi đầu.
        private static void RequireFreshGame(PlayerRoomTracker player, PlayerStatsSnapshot startingStats, string[] startingCards)
        {
            // Kiểm tra sự tồn tại và không bị nhân bản các component cốt lõi trên Player.
            PlayerStats stats = player.GetComponent<PlayerStats>();
            Check(stats != null && player.GetComponent<PlayerGunCombat>() != null,
                "The reloaded Player is missing PlayerStats or PlayerGunCombat.");
            Check(player.GetComponents<PlayerStats>().Length == 1 && player.GetComponents<PlayerGunCombat>().Length == 1,
                "Player components were duplicated.");
            // Kiểm tra người chơi còn sống, đúng vị trí xuất phát, chỉ số và điểm di chuyển ban đầu.
            Check(!stats.IsDead && stats.Might == startingStats.might && stats.Sanity == startingStats.sanity &&
                stats.Speed == startingStats.speed && player.SpeedPoints == player.MaxSpeedPoints &&
                Vector3.Distance(player.transform.position, startingStats.position) < 0.01f,
                "Player did not return to starting position, stats and movement budget.");
            // Kiểm tra GameManager quay về Exploration và không còn Setpoint cũ.
            Check(Find<GameManager>().CurrentPhase == GamePhase.Exploration && !GameManager.Instance.HasSetpoint,
                "The game phase or Setpoint leaked across reload.");
            // Kiểm tra TurnManager quay về Exploration và số lượt về 0.
            Check(Find<TurnManager>().CurrentPhase == TurnPhase.Exploration && TurnManager.Instance.TurnNumber == 0,
                "The previous turn leaked across reload.");
            // Kiểm tra ScenarioManager chưa kích hoạt Haunt và không giữ kịch bản cũ.
            Check(!Find<ScenarioManager>().HauntTriggered && ScenarioManager.Instance.ActiveScenario == ScenarioType.None,
                "The previous scenario leaked across reload.");
            // Kiểm tra không còn boss, tay sai hay đối tượng MonsterStats nào sống sót sau reload.
            Check(Find<HauntSpawnManager>().SpawnedBoss == null && HauntSpawnManager.Instance.SpawnedMinions.Count == 0 &&
                UnityEngine.Object.FindObjectsByType<MonsterStats>().Length == 0, "Haunt monsters survived reload.");
            // Kiểm tra túi đồ khởi đầu chỉ có súng lục ổ quay với 4 viên đạn.
            Check(Find<InventoryManager>().ItemCount == 1 && InventoryManager.Instance.Items[0].itemId == "starting_revolver" &&
                InventoryManager.Instance.GunAmmo == 4, "Starting inventory was not recreated.");
            // Kiểm tra người chơi đang ở sảnh Foyer an toàn và đồ thị phòng chỉ gồm đúng 1 phòng này.
            Check(player.CurrentRoom != null && player.CurrentRoom.IsSafeFoyerZone &&
                Find<MansionGraph>().AllRooms.SequenceEqual(new[] { player.CurrentRoom }), "The starting map was not recreated.");
            // Kiểm tra số phòng đã đặt, cờ khóa/đặt phòng và toàn bộ bộ bài 10 phòng còn lại khớp ban đầu.
            RoomPlacementManager placement = Find<RoomPlacementManager>();
            Check(placement.PlacedRoomsCount == 1 && !placement.IsLockdown && !placement.IsPlacing &&
                startingCards.Length == 10 && Deck(placement).SequenceEqual(startingCards), "The starting deck was not restored.");
            // Đảm bảo UIManager và DiceCombatSystem đều tồn tại duy nhất trong scene mới.
            Find<UIManager>();
            Find<DiceCombatSystem>();
        }

        // Trả về danh sách tên các phòng còn lại trong bộ bài đã sắp xếp để so sánh độc lập thứ tự.
        private static string[] Deck(RoomPlacementManager placement)
        {
            return placement.RemainingRooms.Select(room => room.roomName).OrderBy(name => name).ToArray();
        }

        // Tìm đúng một instance của MonoBehaviour kiểu T trong scene; báo lỗi nếu thiếu hoặc bị trùng.
        private static T Find<T>() where T : MonoBehaviour
        {
            // Quét toàn bộ object đang tồn tại thuộc kiểu T.
            T[] objects = UnityEngine.Object.FindObjectsByType<T>();
            // Xác nhận số lượng đúng bằng 1.
            Check(objects.Length == 1, $"Expected one {typeof(T).Name}, found {objects.Length}.");
            // Trả về instance duy nhất tìm được.
            return objects[0];
        }

        // Kiểm tra điều kiện khẳng định; ném InvalidOperationException kèm thông báo nếu sai.
        private static void Check(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
#endif
