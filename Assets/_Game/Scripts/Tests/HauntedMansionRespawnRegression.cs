#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using HauntedMansion.Combat;
using HauntedMansion.Core;
using HauntedMansion.Dice;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace HauntedMansion.Tests
{
    public static class HauntedMansionRespawnRegression
    {
        const string Pending = "HauntedMansion.RespawnRegression.Pending";
        const string Manual = "HauntedMansion.RespawnRegression.Manual";
        static int exitCode = 1;
        static bool manual;
        static int speedRolls, lastSpeedDiceCount, lastSpeedRaw;
        public static string Status { get; private set; } = "";
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [MenuItem("Tools/Haunted Mansion/Run Respawn Spawn Regression")]
        public static void Run() => Begin(false);
        [MenuItem("Tools/Haunted Mansion/Verify Respawn With Game View Buttons")]
        public static void RunInteractive() => Begin(true);
        static void Begin(bool interactive)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Use Edit Mode.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Game.unity");
            SessionState.SetBool(Manual, interactive); SessionState.SetBool(Pending, true);
            EditorApplication.EnterPlaymode();
        }
        [InitializeOnLoadMethod]
        static void Register() => EditorApplication.playModeStateChanged += Changed;
        static void Changed(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
            {
                SessionState.EraseBool(Pending); manual = SessionState.GetBool(Manual, false);
                EditorApplication.playModeStateChanged += ExitBatch;
                RunCases();
            }
        }
        static void ExitBatch(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode) return;
            EditorApplication.playModeStateChanged -= ExitBatch;
            if (Application.isBatchMode) EditorApplication.Exit(exitCode);
        }
        static async void RunCases()
        {
            int passed = 0, failed = 0;
            // Isolate headless keyboard focus handling in a disposable settings clone.
            InputSettings previousSettings = InputSystem.settings;
            HideFlags previousFlags = previousSettings.hideFlags;
            // InputManager deletes settings whose flags equal HideAndDontSave when replacing them.
            // Retain the original object, then restore its exact flags after this test.
            previousSettings.hideFlags |= HideFlags.DontUnloadUnusedAsset | HideFlags.HideInInspector;
            InputSettings testSettings = Object.Instantiate(previousSettings);
            testSettings.hideFlags = HideFlags.HideAndDontSave;
            testSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            testSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings = testSettings;
            Keyboard previous = Keyboard.current;
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>("RespawnRegressionKeyboard");
            keyboard.MakeCurrent();
            int[] originalFaces = (int[])DiceSystem.SpecialFaces.Clone();
            void Count(int total, int[] dice, string context) { if (context == "Speed Movement Roll") { speedRolls++; lastSpeedDiceCount = dice.Length; lastSpeedRaw = total; } }
            DiceSystem.OnDiceRolled += Count; speedRolls = 0;
            try
            {
                await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync();
                foreach (ScenarioType scenario in new[] { ScenarioType.Ghost, ScenarioType.Maniac })
                {
                    try
                    {
                        await ScenarioCase(scenario);
                        passed++; Debug.Log($"[PASS] Respawn_{scenario}_OriginalSpawns_Twice_AndRestart");
                    }
                    catch (Exception error)
                    {
                        failed++; Debug.LogError($"[FAIL] Respawn_{scenario} | {error}");
                        if (manual) break;
                    }
                    if (scenario == ScenarioType.Ghost) await Reload(false);
                }
                exitCode = failed == 0 ? 0 : 1;
                Status = $"Finished: {passed} pass, {failed} fail";
                Debug.Log($"[RESPAWN REGRESSION] {passed} pass, {failed} fail.");
            }
            catch (Exception error) { exitCode = 1; Debug.LogError("[FAIL] RespawnHarness | " + error); }
            finally
            {
                try
                {
                    Array.Copy(originalFaces, DiceSystem.SpecialFaces, originalFaces.Length);
                    DiceSystem.OnDiceRolled -= Count;
                    InputSystem.RemoveDevice(keyboard); if (previous != null && previous.added) previous.MakeCurrent();
                    InputSystem.settings = previousSettings; previousSettings.hideFlags = previousFlags;
                }
                catch (Exception error) { exitCode = 1; Debug.LogError("[FAIL] RespawnHarnessCleanup | " + error); }
                finally { SessionState.EraseBool(Manual); EditorApplication.ExitPlaymode(); }
            }
        }
        static async Task ScenarioCase(ScenarioType scenario)
        {
            var setup = await DiscoverHaunt(scenario, false);
            var game = GameManager.Instance;
            object saved = typeof(GameManager).GetField("setpointSnapshot", Private).GetValue(game);
            PlayerStatsSnapshot playerSpawn = setup.player.CreateSnapshot();
            var initial = Enemies().Select(enemy => new EnemyOrigin(enemy)).ToArray();
            Require(initial.Length == (scenario == ScenarioType.Ghost ? 3 : 1), "Unexpected initial enemy count.");
            Trace("INITIAL " + scenario + " | " + string.Join("; ", initial.Select(origin => origin.Describe())));
            HauntSpawnManager.Instance.SpawnedBoss.GetComponent<MonsterController>().ExecuteTurn(setup.tracker, setup.player);

            // Add genuine deck rooms AFTER Haunt, through placement validation. No affinity or prefab edits.
            RoomPiece library = Place(setup.foyer, "Library");
            RoomPiece lab = Place(library.GetRoomZone(), "Laboratory");
            setup.tracker.SetSpeedPoints(10); // fixture budget, not a change to the movement rule
            await Enter(setup.tracker, lab.GetRoomZone());
            var pickup = lab.GetComponentInChildren<ItemPickup>();
            Require(pickup != null, "Laboratory has no pickup.");
            pickup.Pickup(); // exercise the pickup API without changing its rules
            await Awaitable.NextFrameAsync();
            var inventory = InventoryManager.Instance;
            ItemData[] deathItems = inventory.Items.ToArray();
            Require(inventory.HasShoes && inventory.SpeedBonus == 1 && inventory.GunAmmo == 4, "Expected post-Haunt Shoes and four saved bullets.");
            if (scenario == ScenarioType.Ghost)
            {
                // Simulate encounter position, then use the real gun/duel API three times, with tie rolls.
                HauntSpawnManager.Instance.SpawnedBoss.SetCurrentRoom(setup.tracker.CurrentRoom);
                int dice = setup.player.Might + inventory.GunBonusDice;
                int tieSeed = 0;
                for (; tieSeed < 10000; tieSeed++)
                {
                    UnityEngine.Random.InitState(tieSeed);
                    if (DiceSystem.RollDice(dice).Sum() == DiceSystem.RollDice(HauntSpawnManager.Instance.SpawnedBoss.Might).Sum()) break;
                }
                Require(tieSeed < 10000, "No deterministic tie seed found.");
                for (int shot = 0; shot < 3; shot++)
                {
                    UnityEngine.Random.InitState(tieSeed);
                    Require(setup.tracker.GetComponent<PlayerGunCombat>().TryAttackMonsterInRoom(), "Real gun combat API refused the Ghost shot.");
                }
                Trace("THREE SHOTS via PlayerGunCombat API, encounter position/roll seed controlled");
            }
            else
            {
                // Current Maniac gun-immunity routing is outside this test: consume through the inventory API.
                Require(inventory.ConsumeGunAmmo(3), "Fixture could not spend three pooled bullets.");
                Trace("MANIAC FIXTURE: spent three bullets via InventoryManager API, not a gun combat claim");
            }
            Require(inventory.GunAmmo == 1, "Expected one bullet before death.");
            setup.player.TakeDamage(StatType.Speed, 1);
            Trace($"INVENTORY BEFORE DEATH {scenario}: items={InventoryManager.Instance.ItemCount}, ammo={InventoryManager.Instance.GunAmmo}");
            if (scenario == ScenarioType.Ghost)
            {
                MinionController minion = HauntSpawnManager.Instance.SpawnedMinions[0];
                minion.Stats.SetCurrentRoom(HauntSpawnManager.Instance.SpawnedBoss.CurrentRoom);
                UnityEngine.Random.InitState(11);
                // A positive roll makes the existing >1 item sacrifice path consume this minion.
                while (DiceSystem.RollSingleDie() == 0) { }
                int seed = 0; for (; seed < 1000; seed++) { UnityEngine.Random.InitState(seed); if (DiceSystem.RollSingleDie() > 0) break; }
                UnityEngine.Random.InitState(seed); minion.ExecuteTurn(setup.tracker, setup.player);
                await Awaitable.NextFrameAsync();
                Require(minion == null, "Fixture minion was not absorbed by the existing sacrifice rule.");
                HauntSpawnManager.Instance.SpawnedMinions[1].gameObject.SetActive(false);
            }
            RoomZone recalculated = MansionGraph.Instance.GetFurthestRoom(setup.eventRoom);
            Require(recalculated != initial.First(origin => origin.type != MonsterType.Minion).room,
                "Fixture failed to expose the recalculated-spawn bug.");
            Trace($"GROWTH {scenario}: current BFS choice={recalculated.roomName}; original spawn must remain unchanged");
            RoomZone[] map = MansionGraph.Instance.AllRooms.ToArray();
            var placement = Object.FindAnyObjectByType<RoomPlacementManager>();
            RoomDefinition[] deck = placement.RemainingRooms.ToArray(); int placed = placement.PlacedRoomsCount;
            for (int attempt = 1; attempt <= 2; attempt++)
            {
                var old = Enemies();
                // Start a pending old turn before death; restore must cancel it as well as retire old enemies.
                TurnManager.Instance.EndPlayerTurn();
                setup.player.TakeDamage(StatType.Might, setup.player.Might);
                Require(game.CurrentPhase == GamePhase.GameOver, "Death did not enter GameOver.");
                await Awaitable.NextFrameAsync();
                int rolls = speedRolls;
                int[] facesBefore = (int[])DiceSystem.SpecialFaces.Clone();
                // Force raw zero then a positive total only while the revival roll is made.
                for (int i = 0; i < DiceSystem.SpecialFaces.Length; i++) DiceSystem.SpecialFaces[i] = attempt == 1 ? 0 : 1;
                await ClickRespawn($"{scenario}: Respawn #{attempt}");
                Array.Copy(facesBefore, DiceSystem.SpecialFaces, facesBefore.Length);
                await Awaitable.NextFrameAsync(); await Awaitable.WaitForSecondsAsync(1.5f);
                Require(old.All(enemy => enemy == null), "An old enemy instance survived Respawn (including inactive enemies).");
                Require(ReferenceEquals(saved, typeof(GameManager).GetField("setpointSnapshot", Private).GetValue(game)), "Setpoint was overwritten.");
                Require(MansionGraph.Instance.AllRooms.SequenceEqual(map) && placement.RemainingRooms.SequenceEqual(deck) && placement.PlacedRoomsCount == placed,
                    "Respawn reset the map or deck.");
                Require(TurnManager.Instance.TurnNumber == 1 && TurnManager.Instance.CurrentPhase == TurnPhase.PlayerTurn && speedRolls == rolls + 1,
                    "Old turn/coroutine advanced or duplicated the new PlayerTurn.");
                Require(inventory.Items.SequenceEqual(deathItems) && inventory.ItemCount == 2 && inventory.HasShoes && inventory.GunAmmo == 4,
                    "Respawn must retain the death inventory (same items, no clones/duplicates) and restore four bullets.");
                Require(inventory.SpeedBonus == 1 && setup.player.GetEffectiveSpeed(inventory) == playerSpawn.speed + 1,
                    "Shoe bonus must be applied exactly once on top of Setpoint base Speed.");
                Require(lastSpeedDiceCount == playerSpawn.speed + 1 && lastSpeedRaw == (attempt == 1 ? 0 : lastSpeedDiceCount) &&
                    setup.tracker.SpeedPoints == Mathf.Max(1, lastSpeedRaw), "Revival roll must use effective Speed once, with a minimum of one step.");
                Trace($"REVIVAL ROLL {scenario} #{attempt}: baseSpeed={setup.player.Speed}, shoes={inventory.SpeedBonus}, dice={lastSpeedDiceCount}, raw={lastSpeedRaw}, steps={setup.tracker.SpeedPoints}, items={inventory.ItemCount}, ammo={inventory.GunAmmo}");
                VerifyEnemies(initial);
                Require(setup.player.Might == playerSpawn.might && setup.player.Sanity == playerSpawn.sanity && setup.player.Speed == playerSpawn.speed &&
                    Vector3.Distance(setup.player.transform.position, playerSpawn.position) < .02f && setup.tracker.CurrentRoom == setup.eventRoom,
                    "Player position/stats/tracker did not match Setpoint.");
                Require(!setup.player.IsDead && !setup.tracker.GetComponent<PlayerMovement>().IsMovementLocked && Clear(playerSpawn.position, setup.tracker), "Respawn Player is locked or inside a solid collider.");
                Trace($"RESTORED {scenario} #{attempt}: player={setup.player.transform.position}, room={setup.tracker.CurrentRoom.roomName}, stats={setup.player.Might}/{setup.player.Sanity}/{setup.player.Speed}, items={InventoryManager.Instance.ItemCount}, ammo={InventoryManager.Instance.GunAmmo}, enemies={Enemies().Length}, turn=1");
                await MoveAfterRespawn(setup.tracker);
            }
            var oldSpawner = HauntSpawnManager.Instance;
            await Reload(true);
            Require(oldSpawner == null && !GameManager.Instance.HasSetpoint && Enemies().Length == 0 && HauntSpawnManager.Instance.SpawnedBoss == null && HauntSpawnManager.Instance.SpawnedMinions.Count == 0,
                "Restart retained Setpoint, spawn manager or enemies.");
            var fresh = await DiscoverHaunt(scenario, true);
            var freshOrigins = Enemies().Select(enemy => new EnemyOrigin(enemy)).ToArray();
            Require(HauntSpawnManager.Instance.SpawnedBoss.CurrentRoom != fresh.foyer, "Fresh Haunt did not use the new, longer branch.");
            Require(InventoryManager.Instance.GunAmmo == 2, "New Haunt must save the new run ammo count of two.");
            InventoryManager.Instance.ConsumeGunAmmo();
            fresh.player.TakeDamage(StatType.Might, fresh.player.Might); await Awaitable.NextFrameAsync();
            await ClickRespawn(scenario + ": new run Respawn"); await Awaitable.NextFrameAsync();
            Require(InventoryManager.Instance.GunAmmo == 2 && InventoryManager.Instance.ItemCount == 1 && !InventoryManager.Instance.HasShoes, "New run reused old ammo or inventory snapshot.");
            VerifyEnemies(freshOrigins);
            Trace("NEW RUN " + scenario + " captured/restored new origins successfully");
        }
        static async Task<(PlayerRoomTracker tracker, PlayerStats player, RoomZone foyer, RoomZone eventRoom)> DiscoverHaunt(ScenarioType scenario, bool newLayout)
        {
            var tracker = Object.FindAnyObjectByType<PlayerRoomTracker>(); var player = tracker.GetComponent<PlayerStats>(); RoomZone foyer = tracker.CurrentRoom;
            Require(foyer != null && foyer.IsSafeFoyerZone && !GameManager.Instance.HasSetpoint, "Expected a fresh Foyer.");
            if (newLayout) { InventoryManager.Instance.ConsumeGunAmmo(2); Place(foyer, "Library", DoorDirection.West); }
            RoomPiece first = Place(foyer, scenario == ScenarioType.Ghost ? "Crypt" : "Wine Cellar", newLayout ? DoorDirection.East : DoorDirection.North);
            await Enter(tracker, first.GetRoomZone());
            Require(GameManager.Instance.CurrentPhase == GamePhase.Exploration && !GameManager.Instance.HasSetpoint, "First event triggered Haunt early.");
            if (!newLayout) player.TakeDamage(StatType.Might, 1); // distinguish Setpoint base stats from Restart defaults
            RoomPiece last = Place(first.GetRoomZone(), "Ritual Chamber");
            await Enter(tracker, last.GetRoomZone());
            Require(ScenarioManager.Instance.ActiveScenario == scenario && GameManager.Instance.HasSetpoint && GameManager.Instance.CurrentPhase == GamePhase.Haunt,
                "Haunt was not reached through the two existing Event cards and PlayerRoomTracker.");
            Trace($"DISCOVERY {scenario}: {first.name} -> {last.name}; tracker={tracker.CurrentRoom.roomName}, position={tracker.transform.position}");
            return (tracker, player, foyer, last.GetRoomZone());
        }
        static RoomPiece Place(RoomZone from, string cardName, DoorDirection? preferred = null)
        {
            var manager = Object.FindAnyObjectByType<RoomPlacementManager>();
            var cards = (System.Collections.Generic.List<RoomDefinition>)typeof(RoomPlacementManager).GetField("remainingRooms", Private).GetValue(manager);
            var card = cards.FirstOrDefault(candidate => candidate.roomName == cardName); Require(card != null, "Missing existing card: " + cardName);
            cards.Remove(card); cards.Insert(0, card); // reorder only, never change room data/affinity
            var piece = from.GetComponentInParent<RoomPiece>();
            var doors = piece.GetExplorationDoors().Where(door => door.enabled && !door.IsExplored && door.GetComponent<Collider2D>().enabled)
                .OrderByDescending(door => preferred.HasValue && door.Direction == preferred.Value).ToArray();
            foreach (var door in doors)
            {
                manager.BeginPlacement(door);
                var preview = (RoomPiece)typeof(RoomPlacementManager).GetField("previewRoom", Private).GetValue(manager);
                Require(preview != null, "No placement preview.");
                for (int rotation = 0; rotation < 4; rotation++)
                {
                    bool valid = (bool)typeof(RoomPlacementManager).GetMethod("IsPlacementValid", Private).Invoke(manager, null);
                    if (valid)
                    {
                        typeof(RoomPlacementManager).GetMethod("TryPlaceRoom", Private).Invoke(manager, null);
                        Require(!manager.IsPlacing && preview.GetRoomZone().roomName == cardName, "Validated room did not place."); return preview;
                    }
                    preview.Rotate90Clockwise(); typeof(RoomPlacementManager).GetMethod("SnapPreviewToDoor", Private).Invoke(manager, null);
                }
                manager.CancelPlacement();
                // Cancel retains a reservation; use a different unused card only after releasing this test reservation.
                typeof(RoomPlacementManager).GetMethod("ReleaseReservedRoom", Private).Invoke(manager, new object[] { door });
                cards.Remove(card); cards.Insert(0, card);
            }
            throw new InvalidOperationException("No valid open door for " + cardName + " from " + from.roomName);
        }
        static async Task Enter(PlayerRoomTracker tracker, RoomZone room)
        {
            Vector3 point = Walkable(room, tracker); tracker.transform.position = point;
            var body = tracker.GetComponent<Rigidbody2D>(); body.position = point; body.linearVelocity = Vector2.zero;
            Physics2D.SyncTransforms();
            for (int i = 0; i < 8 && tracker.CurrentRoom != room; i++) await Awaitable.FixedUpdateAsync();
            Require(tracker.CurrentRoom == room, "Physics/tracker did not confirm entry to " + room.roomName);
        }
        static Vector3 Walkable(RoomZone room, PlayerRoomTracker tracker)
        {
            Vector2 center = room.GetCenterPosition();
            for (int y = -4; y <= 4; y++) for (int x = -4; x <= 4; x++)
            { Vector3 p = center + new Vector2(x, y); if (room.ContainsPoint(p) && Clear(p, tracker) && Clear(p + Vector3.right * .7f, tracker)) return p; }
            throw new InvalidOperationException("No walkable point in " + room.roomName);
        }
        static bool Clear(Vector3 point, PlayerRoomTracker tracker) => !Physics2D.OverlapCircleAll(point, .3f).Any(col => !col.isTrigger && col.enabled && !col.transform.IsChildOf(tracker.transform));
        static async Task MoveAfterRespawn(PlayerRoomTracker tracker)
        {
            Vector3 before = tracker.transform.position;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.D));
            InputSystem.Update();
            Trace($"MOVE INPUT: key={Keyboard.current.dKey.isPressed}, locked={tracker.GetComponent<PlayerMovement>().IsMovementLocked}, rb={tracker.GetComponent<Rigidbody2D>().position}");
            await Awaitable.WaitForSecondsAsync(.25f);
            Trace($"MOVE OBSERVE: key={Keyboard.current.dKey.isPressed}, rb={tracker.GetComponent<Rigidbody2D>().position}, velocity={tracker.GetComponent<Rigidbody2D>().linearVelocity}");
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); InputSystem.Update(); await Awaitable.NextFrameAsync();
            Require(Vector3.Distance(before, tracker.transform.position) > .1f, "Player could not move after Respawn.");
            Trace($"MOVEMENT via Input System D: {before}->{tracker.transform.position}, room={tracker.CurrentRoom.roomName}");
        }
        static async Task ClickRespawn(string instruction)
        {
            Status = instruction + " — click real Respawn at Setpoint button"; Debug.Log("[RESPAWN UI] " + Status);
            if (!manual) Object.FindAnyObjectByType<HUDCanvasView>().RespawnSetpointButton.onClick.Invoke();
            double deadline = Time.realtimeSinceStartupAsDouble + 600;
            while (GameManager.Instance.CurrentPhase == GamePhase.GameOver && Time.realtimeSinceStartupAsDouble < deadline) await Awaitable.NextFrameAsync();
            Require(GameManager.Instance.CurrentPhase == GamePhase.Haunt, "Respawn button did not return to Haunt.");
        }
        static async Task Reload(bool throughButton)
        {
            var tracker = Object.FindAnyObjectByType<PlayerRoomTracker>();
            if (throughButton)
            {
                var stats = tracker.GetComponent<PlayerStats>(); stats.TakeDamage(StatType.Might, stats.Might); await Awaitable.NextFrameAsync();
                Status = "Click real Restart Game button"; Debug.Log("[RESPAWN UI] " + Status);
                if (!manual) Object.FindAnyObjectByType<HUDCanvasView>().RestartButton.onClick.Invoke();
            }
            else GameManager.Instance.RestartGame();
            double deadline = Time.realtimeSinceStartupAsDouble + (manual ? 600 : 30);
            while (tracker != null && Time.realtimeSinceStartupAsDouble < deadline) await Awaitable.NextFrameAsync();
            Require(tracker == null, "Restart did not unload old scene.");
            await Awaitable.NextFrameAsync(); await Awaitable.NextFrameAsync();
            var fresh = Object.FindAnyObjectByType<PlayerStats>();
            Require(GameManager.Instance.CurrentPhase == GamePhase.Exploration && !GameManager.Instance.HasSetpoint && fresh.Might == 3 && fresh.Sanity == 3 && fresh.Speed == 3 &&
                Object.FindAnyObjectByType<RoomPlacementManager>().PlacedRoomsCount == 1 && Object.FindAnyObjectByType<RoomPlacementManager>().RemainingRooms.Count == 9, "Fresh game baseline was not restored.");
            Require(InventoryManager.Instance.ItemCount == 1 && InventoryManager.Instance.Items[0].itemId == "starting_revolver" && InventoryManager.Instance.GunAmmo == 4 && !InventoryManager.Instance.HasShoes, "Restart did not recreate the initial inventory.");
        }
        static MonsterStats[] Enemies() => Object.FindObjectsByType<MonsterStats>(FindObjectsInactive.Include);
        static void VerifyEnemies(EnemyOrigin[] expected)
        {
            var enemies = Enemies(); Require(enemies.Length == expected.Length, $"Enemy count {enemies.Length}, expected {expected.Length} (duplicate/missing enemy).");
            foreach (var origin in expected)
            {
                var match = enemies.FirstOrDefault(enemy => origin.Matches(enemy));
                Require(match != null, "Original spawn was not restored: " + origin.Describe() + "; actual=" + string.Join("; ", enemies.Select(enemy => new EnemyOrigin(enemy).Describe())));
                if (match.Type == MonsterType.Minion)
                    Require(ReferenceEquals(typeof(MinionController).GetField("ghostReference", Private).GetValue(match.GetComponent<MinionController>()), HauntSpawnManager.Instance.SpawnedBoss), "Minion still references the old Ghost.");
            }
        }
        sealed class EnemyOrigin
        {
            public RoomZone room; public Vector3 position; public MonsterType type; int health, soul;
            public EnemyOrigin(MonsterStats enemy) { room = enemy.CurrentRoom; position = enemy.transform.position; type = enemy.Type; health = enemy.Health; soul = enemy.SoulPower; }
            public bool Matches(MonsterStats enemy) => enemy.Type == type && enemy.CurrentRoom == room && Vector3.Distance(enemy.transform.position, position) < .01f && enemy.Health == health && enemy.SoulPower == soul && !enemy.IsStunned && enemy.gameObject.activeInHierarchy;
            public string Describe() => $"{type}@{room.roomName}{position}/HP{health}/Soul{soul}";
        }
        static void Trace(string message) => Debug.Log("[RESPAWN TRACE] " + message);
        static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
#endif