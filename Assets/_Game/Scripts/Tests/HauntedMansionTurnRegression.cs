#if UNITY_EDITOR
using System;
using System.Linq;
using HauntedMansion.Core;
using HauntedMansion.Dice;
using HauntedMansion.Enemy;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HauntedMansion.Tests
{
    public static class HauntedMansionTurnRegression
    {
        private const string GameScenePath = "Assets/_Game/Scenes/Game.unity";
        private const string PendingKey = "HauntedMansion.TurnRegression.Pending";
        private static int exitCode = 1;

        [MenuItem("Tools/Haunted Mansion/Run Turn Regression")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run the turn regression from Edit Mode.");

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            EditorSceneManager.OpenScene(GameScenePath);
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
            if (Application.isBatchMode)
                EditorApplication.Exit(exitCode);
        }

        private static async void RunInPlayMode()
        {
            int speedRolls = 0;
            void CountSpeedRoll(int total, int[] dice, string context)
            {
                if (context == "Speed Movement Roll")
                    speedRolls++;
            }

            DiceSystem.OnDiceRolled += CountSpeedRoll;
            exitCode = 1;
            try
            {
                await Awaitable.NextFrameAsync();
                var game = GameManager.Instance;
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

                exitCode = gameOverStoppedTurn && respawnStoppedTurn && victoryStoppedTurn ? 0 : 1;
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
