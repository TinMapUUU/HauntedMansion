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
    public static class HauntedMansionRestartRegression
    {
        private const string GameScenePath = "Assets/_Game/Scenes/Game.unity";
        private const string PendingKey = "HauntedMansion.RestartRegression.Pending";
        private const string PlayModeBypassKey = "HauntedMansion.PlayModeStartScene.Bypass";
        private static int exitCode = 1;

        [MenuItem("Tools/Haunted Mansion/Run Restart Regression")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run the restart regression from Edit Mode.");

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

        private static async void RunInPlayMode()
        {
            try
            {
                await Awaitable.NextFrameAsync();
                PlayerRoomTracker player = Find<PlayerRoomTracker>();
                PlayerStats initialStats = player.GetComponent<PlayerStats>();
                Check(initialStats != null, "The initial Player is missing PlayerStats.");
                PlayerStatsSnapshot startingStats = initialStats.CreateSnapshot();
                string[] startingCards = Deck(Find<RoomPlacementManager>());
                RequireFreshGame(player, startingStats, startingCards);

                for (int attempt = 1; attempt <= 2; attempt++)
                {
                    GameManager oldGame = GameManager.Instance;
                    TurnManager oldTurns = TurnManager.Instance;
                    InventoryManager oldInventory = InventoryManager.Instance;
                    ScenarioManager oldScenario = ScenarioManager.Instance;
                    HauntSpawnManager oldSpawns = HauntSpawnManager.Instance;
                    MansionGraph oldGraph = MansionGraph.Instance;
                    UIManager oldHud = UIManager.Instance;
                    DiceCombatSystem oldCombat = DiceCombatSystem.Instance;
                    RoomPlacementManager oldPlacement = Find<RoomPlacementManager>();

                    // Change state through gameplay APIs before going through the real scene reload.
                    oldPlacement.GetRoomForDoor(UnityEngine.Object.FindAnyObjectByType<ExplorationDoor>());
                    oldInventory.ConsumeGunAmmo();
                    PlayerStats oldStats = player.GetComponent<PlayerStats>();
                    oldStats.TakeDamage(StatType.Sanity, 1);
                    oldScenario.TriggerHaunt(ScenarioType.Ghost, player.CurrentRoom);
                    Check(oldGame.CurrentPhase == GamePhase.Haunt && oldGame.HasSetpoint &&
                        oldTurns.CurrentPhase == TurnPhase.PlayerTurn && oldTurns.TurnNumber == 1,
                        "The test did not enter an active Haunt with a Setpoint.");

                    oldTurns.EndPlayerTurn();
                    Check(oldTurns.CurrentPhase == TurnPhase.MonsterTurn, "The monster turn did not start.");
                    int oldGameOverNotifications = 0;
                    oldGame.OnGameOverTriggered += _ => oldGameOverNotifications++;
                    oldStats.TakeDamage(StatType.Might, oldStats.Might);
                    Check(oldGame.CurrentPhase == GamePhase.GameOver && oldGameOverNotifications == 1,
                        "Player death did not reach GameManager once.");

                    oldGame.RestartGame();
                    double deadline = Time.realtimeSinceStartupAsDouble + 30;
                    while (player != null && Time.realtimeSinceStartupAsDouble < deadline)
                        await Awaitable.NextFrameAsync();

                    Check(player == null, "Restart did not unload the old Player.");
                    await Awaitable.NextFrameAsync();
                    player = Find<PlayerRoomTracker>();
                    RequireFreshGame(player, startingStats, startingCards);
                    Check(oldGame == null && oldTurns == null && oldInventory == null && oldScenario == null &&
                        oldSpawns == null && oldGraph == null && oldHud == null && oldCombat == null && oldPlacement == null,
                        "A manager from the previous scene survived the reload.");
                    Debug.Log($"[PASS] RestartRegression_Reload{attempt}_FreshGameAndPlayer");
                }

                exitCode = 0;
                Debug.Log("[RESTART REGRESSION] 2 reloads passed.");
            }
            catch (Exception exception)
            {
                exitCode = 1;
                Debug.LogError("[FAIL] RestartRegression " + exception);
            }
            finally
            {
                EditorApplication.ExitPlaymode();
            }
        }

        private static void RequireFreshGame(PlayerRoomTracker player, PlayerStatsSnapshot startingStats, string[] startingCards)
        {
            PlayerStats stats = player.GetComponent<PlayerStats>();
            Check(stats != null && player.GetComponent<PlayerGunCombat>() != null,
                "The reloaded Player is missing PlayerStats or PlayerGunCombat.");
            Check(player.GetComponents<PlayerStats>().Length == 1 && player.GetComponents<PlayerGunCombat>().Length == 1,
                "Player components were duplicated.");
            Check(!stats.IsDead && stats.Might == startingStats.might && stats.Sanity == startingStats.sanity &&
                stats.Speed == startingStats.speed && player.SpeedPoints == player.MaxSpeedPoints &&
                Vector3.Distance(player.transform.position, startingStats.position) < 0.01f,
                "Player did not return to starting position, stats and movement budget.");
            Check(Find<GameManager>().CurrentPhase == GamePhase.Exploration && !GameManager.Instance.HasSetpoint,
                "The game phase or Setpoint leaked across reload.");
            Check(Find<TurnManager>().CurrentPhase == TurnPhase.Exploration && TurnManager.Instance.TurnNumber == 0,
                "The previous turn leaked across reload.");
            Check(!Find<ScenarioManager>().HauntTriggered && ScenarioManager.Instance.ActiveScenario == ScenarioType.None,
                "The previous scenario leaked across reload.");
            Check(Find<HauntSpawnManager>().SpawnedBoss == null && HauntSpawnManager.Instance.SpawnedMinions.Count == 0 &&
                UnityEngine.Object.FindObjectsByType<MonsterStats>().Length == 0, "Haunt monsters survived reload.");
            Check(Find<InventoryManager>().ItemCount == 1 && InventoryManager.Instance.Items[0].itemId == "starting_revolver" &&
                InventoryManager.Instance.GunAmmo == 4, "Starting inventory was not recreated.");
            Check(player.CurrentRoom != null && player.CurrentRoom.IsSafeFoyerZone &&
                Find<MansionGraph>().AllRooms.SequenceEqual(new[] { player.CurrentRoom }), "The starting map was not recreated.");
            RoomPlacementManager placement = Find<RoomPlacementManager>();
            Check(placement.PlacedRoomsCount == 1 && !placement.IsLockdown && !placement.IsPlacing &&
                startingCards.Length == 10 && Deck(placement).SequenceEqual(startingCards), "The starting deck was not restored.");
            Find<UIManager>();
            Find<DiceCombatSystem>();
        }

        private static string[] Deck(RoomPlacementManager placement)
        {
            return placement.RemainingRooms.Select(room => room.roomName).OrderBy(name => name).ToArray();
        }

        private static T Find<T>() where T : MonoBehaviour
        {
            T[] objects = UnityEngine.Object.FindObjectsByType<T>();
            Check(objects.Length == 1, $"Expected one {typeof(T).Name}, found {objects.Length}.");
            return objects[0];
        }

        private static void Check(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
#endif
