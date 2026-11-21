#if UNITY_EDITOR
using System;
using HauntedMansion.Combat;
using HauntedMansion.Enemy;
using HauntedMansion.Player;
using UnityEditor;
using UnityEngine;

namespace HauntedMansion.Tests
{
    // Small deterministic fixtures; no saved scene, prefab, inventory or dice-rule changes.
    public static class HauntedMansionPushbackRegression
    {
        [MenuItem("Tools/Haunted Mansion/Run Pushback Regression")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Run from Edit Mode.");

            int passed = 0, failed = 0;
            Check("EarlyLeaf_StopsAfterOneEdge", f =>
            {
                RoomZone p = f.Room("Player", 0), a = f.Room("A", 14), b = f.Room("B_DeadEnd", 28);
                f.Connect(p, a); f.Connect(a, b);
                RoomZone end = f.Graph.PushMonsterBack(a, p, 2, out bool deadEnd);
                Require(end == b && deadEnd, $"Expected A->B and stop/stun; got {Name(end)}, deadEnd={deadEnd}");
            }, ref passed, ref failed);
            Check("TwoEdges_UsesExistingBranchChoiceAndCapsAtTwo", f =>
            {
                RoomZone p = f.Room("Player", 0), a = f.Room("A", 14), b = f.Room("B", 28),
                    c = f.Room("C", 42), d = f.Room("D", 56);
                f.Connect(p, a); f.Connect(a, b); f.Connect(b, c); f.Connect(c, d);
                Require(f.Graph.PushMonsterBack(a, p, 2, out bool deadEnd) == c && !deadEnd,
                    "A two-edge retreat must end at C with an exit remaining.");
                Require(f.Graph.PushMonsterBack(a, p, 3, out _) == c,
                    "A push must not exceed two edges even when a larger step count is supplied.");
            }, ref passed, ref failed);
            Check("BranchAndCycle_AvoidPlayerAndPreviousRoom", f =>
            {
                RoomZone p = f.Room("Player", 0), a = f.Room("A", 14), b = f.Room("B", 28),
                    c = f.Room("C", 42), side = f.Room("Side", 7, 7);
                f.Connect(p, a); f.Connect(a, b); f.Connect(b, c); f.Connect(c, a);
                f.Connect(b, p); f.Connect(a, side); f.Connect(b, side);
                Require(f.Graph.PushMonsterBack(a, p, 1, out _) == c,
                    "Keep the existing farthest-center branch choice (A->C).");
                Require(f.Graph.PushMonsterBack(a, p, 2, out _) == b,
                    "Cycle retreat must use A->C->B, excluding Player and the previous room.");
            }, ref passed, ref failed);
            Check("NoLegalEdge_StaysPutWithoutTeleport", f =>
            {
                RoomZone p = f.Room("Player", 0), a = f.Room("A", 14);
                f.Room("DisconnectedFarRoom", 100);
                f.Connect(p, a);
                Require(f.Graph.PushMonsterBack(a, p, 2, out _) == a,
                    "Only neighbor is Player: stay at A. Zero-step stun policy is deliberately not asserted.");
            }, ref passed, ref failed);
            Check("Combat_OneEdgeDeadEnd_SkipsExactlyOneTurn", f => CombatAndTurns(f, 1), ref passed, ref failed);
            Check("Combat_TwoEdgeDeadEnd_SkipsExactlyOneTurn", f => CombatAndTurns(f, 2), ref passed, ref failed);
            Check("Combat_LethalHit_NoPushStunOrLaterAction", f =>
            {
                RoomZone p = f.Room("Player", 0), b = f.Room("Retreat", 14);
                f.Connect(p, b); f.PlayerAt(p); f.MonsterAt(p, 1);
                DuelResult result = f.Combat.ExecuteDuelWithRolls(f.Player, f.Monster, f.Tracker, null, 4, 1, graph: f.Graph);
                Require(f.Monster.Health == 0 && f.Monster.CurrentRoom == p &&
                    result.pushedBackToRoom == null && !result.monsterStunned && !f.Monster.IsStunned,
                    "A lethal duel must not push or stun its victim.");
                int sanity = f.Player.Sanity;
                f.Controller.ExecuteTurn(f.Tracker, f.Player);
                f.Controller.ExecuteTurn(f.Tracker, f.Player);
                Require(f.Monster.CurrentRoom == p && f.Player.Sanity == sanity,
                    "A dead monster must not move or attack on subsequent turns.");
            }, ref passed, ref failed);

            Debug.Log($"[PUSHBACK REGRESSION] {passed} pass, {failed} fail.");
            if (Application.isBatchMode)
                EditorApplication.Exit(failed == 0 ? 0 : 1);
        }

        private static void CombatAndTurns(Fixture f, int length)
        {
            RoomZone p = f.Room("Player", 0), end = p;
            for (int i = 1; i <= length; i++)
            {
                RoomZone next = f.Room("Retreat" + i, i * 14);
                f.Connect(end, next); end = next;
            }
            f.PlayerAt(p); f.MonsterAt(p, 6);
            int notifications = 0;
            f.Combat.OnDuelCompleted += _ => notifications++;
            DuelResult result = f.Combat.ExecuteDuelWithRolls(f.Player, f.Monster, f.Tracker, null, 4, 1, graph: f.Graph);
            Require(notifications == 1 && result.isPlayerWinner && f.Monster.Health == 1 &&
                result.pushedBackToRoom == end && f.Monster.CurrentRoom == end &&
                result.monsterStunned && f.Monster.StunTurnsRemaining == 1,
                "A surviving Ghost must retreat to the leaf and receive exactly Stun(1).");
            int sanity = f.Player.Sanity;
            f.Controller.ExecuteTurn(f.Tracker, f.Player);
            Require(f.Monster.CurrentRoom == end && f.Player.Sanity == sanity && !f.Monster.IsStunned,
                "Monster turn #1 must consume Stun without moving or attacking.");
            f.Controller.ExecuteTurn(f.Tracker, f.Player);
            Require(f.Monster.CurrentRoom == p && f.Player.Sanity == sanity - 1,
                "Monster turn #2 must resume movement and the Ghost attack.");
            Debug.Log($"[PUSHBACK TRACE] Ghost: {length} edge(s), final={end.roomName}; turn1=skip, turn2=Player/attack");
        }

        private static void Check(string name, Action<Fixture> test, ref int passed, ref int failed)
        {
            try
            {
                using (var fixture = new Fixture()) test(fixture);
                passed++;
                Debug.Log("[PASS] Pushback_" + name);
            }
            catch (Exception error)
            {
                failed++;
                Debug.LogError("[FAIL] Pushback_" + name + " | " + error.Message);
            }
        }

        private static string Name(RoomZone room) => room != null ? room.roomName : "null";
        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        private sealed class Fixture : IDisposable
        {
            private readonly GameObject root = new GameObject("PushbackRegression_Fixture");
            private readonly MansionGraph previousGraph = MansionGraph.Instance;
            private readonly DiceCombatSystem previousCombat = DiceCombatSystem.Instance;
            public MansionGraph Graph { get; }
            public DiceCombatSystem Combat { get; }
            public PlayerStats Player { get; private set; }
            public PlayerRoomTracker Tracker { get; private set; }
            public MonsterStats Monster { get; private set; }
            public MonsterController Controller { get; private set; }

            public Fixture()
            {
                MansionGraph.SetInstance(null); DiceCombatSystem.SetInstance(null);
                Graph = Child("Graph").AddComponent<MansionGraph>(); MansionGraph.SetInstance(Graph);
                Combat = Child("Combat").AddComponent<DiceCombatSystem>(); DiceCombatSystem.SetInstance(Combat);
            }
            private GameObject Child(string name)
            {
                var obj = new GameObject(name); obj.transform.SetParent(root.transform); return obj;
            }
            public RoomZone Room(string name, float x, float y = 0)
            {
                GameObject obj = Child(name); obj.transform.position = new Vector3(x, y, 0);
                RoomZone zone = obj.AddComponent<RoomZone>(); zone.roomName = name;
                zone.ZoneCollider.isTrigger = true; Graph.RegisterRoom(zone); return zone;
            }
            public void Connect(RoomZone a, RoomZone b) => Graph.AddConnection(a, b);
            public void PlayerAt(RoomZone room)
            {
                GameObject obj = Child("Player"); obj.transform.position = room.GetCenterPosition();
                Player = obj.AddComponent<PlayerStats>(); Player.ResetStats();
                Tracker = obj.AddComponent<PlayerRoomTracker>(); Tracker.SetCurrentRoom(room);
            }
            public void MonsterAt(RoomZone room, int health)
            {
                GameObject obj = Child("Ghost"); Monster = obj.AddComponent<MonsterStats>();
                Monster.Configure(MonsterType.Ghost, 3, 2, 0, false, health); Monster.SetCurrentRoom(room);
                Controller = obj.AddComponent<MonsterController>();
                // Edit-mode fixtures do not receive normal Play Mode Awake callbacks.
                Controller.SendMessage("Awake", SendMessageOptions.RequireReceiver);
            }
            public void Dispose()
            {
                UnityEngine.Object.DestroyImmediate(root);
                MansionGraph.SetInstance(previousGraph); DiceCombatSystem.SetInstance(previousCombat);
            }
        }
    }
}
#endif