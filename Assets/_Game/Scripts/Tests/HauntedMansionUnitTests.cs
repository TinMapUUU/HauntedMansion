using System;
using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Combat;
using HauntedMansion.Core;
using HauntedMansion.Dice;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.Scenario;

namespace HauntedMansion.Tests
{
    public class HauntedMansionUnitTests : MonoBehaviour
    {
        [Header("Test Configuration")]
        [SerializeField] private bool runTestsOnStart = true;

        private int passedTests = 0;
        private int failedTests = 0;

        private void Start()
        {
            if (runTestsOnStart)
            {
                RunAllTests();
            }
        }

        [ContextMenu("Run All Unit Tests")]
        public void RunAllTests()
        {
            passedTests = 0;
            failedTests = 0;
            Debug.Log("==========================================================");
            Debug.Log(">>> RUNNING HAUNTED MANSION COMPREHENSIVE TEST SUITE <<<");
            Debug.Log("==========================================================");

            Test_DiceSystem_Faces();
            Test_DiceSystem_ExpectedValue();
            Test_DiceSystem_SpeedDiceMinFloor();
            Test_PlayerStats_DamageAndDeath();
            Test_PlayerStats_SnapshotRestore();
            Test_Inventory_ItemCount_Rule();
            Test_Inventory_AmmoAndArmor();
            Test_MonsterStats_HealthSoulPowerAndStun();
            Test_Combat_PlayerWins_DamageAndPushback();
            Test_Combat_MonsterWins_ArmorReduction();
            Test_Maniac_TrapDefeat();
            Test_LibraryClue_SanityInvestigation();
            Test_ScenarioManager_HauntTrigger();
            Test_MansionGraph_BFS_FurthestRoom_And_DeadEndPush();
            Test_StartingSanh_SafeFoyerFlag();
            Test_RoomPlacementManager_WeightedDeck();
#if UNITY_EDITOR
            Test_DeadEndDoors_DeliveredWallSprite();
#endif

            Debug.Log("==========================================================");
            if (failedTests == 0)
            {
                Debug.Log($"<color=green>ALL TESTS PASSED! Total: {passedTests}/{passedTests + failedTests}</color>");
            }
            else
            {
                Debug.LogError($"<color=red>TESTS COMPLETED WITH FAILURES! Passed: {passedTests}, Failed: {failedTests}</color>");
            }
            Debug.Log("==========================================================");
        }

        private void Assert(bool condition, string testName, string failureMessage = "")
        {
            if (condition)
            {
                passedTests++;
                Debug.Log($"[PASS] {testName}");
            }
            else
            {
                failedTests++;
                Debug.LogError($"[FAIL] {testName} - {failureMessage}");
            }
        }

        // 1. Dice System Faces
        private void Test_DiceSystem_Faces()
        {
            bool allValid = true;
            for (int i = 0; i < 500; i++)
            {
                int die = DiceSystem.RollSingleDie();
                if (die != 0 && die != 1 && die != 2)
                {
                    allValid = false;
                    break;
                }
            }
            Assert(allValid, "DiceSystem_AllFacesInSet_0_1_2", "Encountered invalid die face.");
        }

        // 2. Dice System Expected Value (5/6 = 0.833)
        private void Test_DiceSystem_ExpectedValue()
        {
            int total = 0;
            int count = 10000;
            for (int i = 0; i < count; i++)
            {
                total += DiceSystem.RollSingleDie();
            }
            float avg = (float)total / count;
            float expected = 5.0f / 6.0f; // 0.8333...
            bool closeEnough = Mathf.Abs(avg - expected) < 0.05f;
            Assert(closeEnough, "DiceSystem_ExpectedValue_ConvergesTo_0.833", $"Average was {avg:F3}, expected {expected:F3}");
        }

        // 3. Speed Dice Min Floor = 1
        private void Test_DiceSystem_SpeedDiceMinFloor()
        {
            bool neverZero = true;
            for (int i = 0; i < 500; i++)
            {
                int speedResult = DiceSystem.RollSpeedDice(1);
                if (speedResult < 1)
                {
                    neverZero = false;
                    break;
                }
            }
            Assert(neverZero, "DiceSystem_SpeedDice_MinimumFloorOf1", "Speed dice roll returned < 1");
        }

        // 4. Player Stats Damage & Death
        private void Test_PlayerStats_DamageAndDeath()
        {
            GameObject go = new GameObject("Test_PlayerStats");
            PlayerStats stats = go.AddComponent<PlayerStats>();
            stats.ResetStats();

            Assert(stats.Might == 3 && stats.Sanity == 3 && stats.Speed == 3, "PlayerStats_InitialStats_3_3_3");

            stats.TakeDamage(StatType.Might, 2);
            Assert(stats.Might == 1, "PlayerStats_MightDamage_CorrectRemaining");

            bool died = false;
            stats.OnPlayerDied += (cause) => died = true;

            stats.TakeDamage(StatType.Might, 1);
            Assert(stats.Might == 0 && stats.IsDead && died, "PlayerStats_DeathOnZeroStat", "Player did not die on 0 Might.");

            DestroyImmediate(go);
        }

        // 5. Player Stats Snapshot Restore
        private void Test_PlayerStats_SnapshotRestore()
        {
            GameObject go = new GameObject("Test_PlayerSnapshot");
            go.transform.position = new Vector3(5f, 5f, 0f);
            PlayerStats stats = go.AddComponent<PlayerStats>();
            stats.ResetStats();

            PlayerStatsSnapshot snapshot = stats.CreateSnapshot();
            stats.TakeDamage(StatType.Sanity, 2);
            go.transform.position = Vector3.zero;

            stats.RestoreSnapshot(snapshot);
            Assert(stats.Sanity == 3 && go.transform.position == new Vector3(5f, 5f, 0f), "PlayerStats_RestoreSnapshot_RestoresStateAndPosition");

            DestroyImmediate(go);
        }

        // 6. Inventory ItemCount Rule for Minions AI
        private void Test_Inventory_ItemCount_Rule()
        {
            GameObject go = new GameObject("Test_Inventory");
            InventoryManager inv = go.AddComponent<InventoryManager>();
            inv.ResetInventory();

            Assert(inv.ItemCount == 0, "Inventory_InitialItemCount_Zero");

            ItemData gun = new ItemData { itemId = "gun", itemName = "Revolver", itemType = ItemType.Gun, ammo = 3 };
            inv.AddItem(gun);

            Assert(inv.ItemCount == 1, "Inventory_ItemCount_1_MinionsShouldChase");

            ItemData armor = new ItemData { itemId = "armor", itemName = "Heavy Vest", itemType = ItemType.Armor, damageReduction = 1 };
            inv.AddItem(armor);

            Assert(inv.ItemCount == 2, "Inventory_ItemCount_2_MinionsShouldFleeToGhost");

            DestroyImmediate(go);
        }

        // 7. Inventory Ammo & Armor
        private void Test_Inventory_AmmoAndArmor()
        {
            GameObject go = new GameObject("Test_Inventory2");
            InventoryManager inv = go.AddComponent<InventoryManager>();
            inv.ResetInventory();

            ItemData gun = new ItemData { itemId = "gun", itemName = "Revolver", itemType = ItemType.Gun, ammo = 2 };
            inv.AddItem(gun);
            Assert(inv.HasGun && inv.GunAmmo == 2, "Inventory_GunAmmo_Tracking");

            bool consumed = inv.ConsumeGunAmmo(1);
            Assert(consumed && inv.GunAmmo == 1, "Inventory_ConsumeAmmo_Success");

            bool consumed2 = inv.ConsumeGunAmmo(1);
            bool consumedFail = inv.ConsumeGunAmmo(1);
            Assert(consumed2 && !consumedFail && inv.GunAmmo == 0, "Inventory_OutOfAmmo_Handled");

            DestroyImmediate(go);
        }

        // 8. Monster Stats Health, Soul Power, Stun
        private void Test_MonsterStats_HealthSoulPowerAndStun()
        {
            GameObject go = new GameObject("Test_Monster");
            MonsterStats monster = go.AddComponent<MonsterStats>();
            monster.Configure(MonsterType.Ghost, mightVal: 3, speedVal: 2, soulVal: 0, gunImmunity: false);

            monster.AddSoulPower(2);
            Assert(monster.SoulPower == 2, "MonsterStats_SoulPower_Tracking");

            monster.Stun(1);
            Assert(monster.IsStunned && monster.StunTurnsRemaining == 1, "MonsterStats_Stun_Applied");

            monster.TickStun();
            Assert(!monster.IsStunned && monster.StunTurnsRemaining == 0, "MonsterStats_TickStun_Recovers");

            DestroyImmediate(go);
        }

        // 9. Real Combat Test: Player Wins -> BaseDamage (2) + Delta, Pushback & Dead-End Stun
        private void Test_Combat_PlayerWins_DamageAndPushback()
        {
            GameObject combatObj = new GameObject("Test_DiceCombatSystem");
            DiceCombatSystem combatSystem = combatObj.AddComponent<DiceCombatSystem>();

            GameObject playerObj = new GameObject("Test_Player");
            PlayerStats playerStats = playerObj.AddComponent<PlayerStats>();
            playerStats.ResetStats();
            PlayerRoomTracker tracker = playerObj.AddComponent<PlayerRoomTracker>();

            GameObject graphObj = new GameObject("Test_Graph");
            MansionGraph graph = graphObj.AddComponent<MansionGraph>();

            GameObject roomA = new GameObject("RoomA");
            roomA.transform.position = new Vector3(0, 0, 0);
            RoomZone zoneA = roomA.AddComponent<RoomZone>();
            zoneA.roomName = "DuelRoom";

            GameObject roomB = new GameObject("RoomB");
            roomB.transform.position = new Vector3(10, 0, 0);
            RoomZone zoneB = roomB.AddComponent<RoomZone>();
            zoneB.roomName = "Retreat1";

            GameObject roomC = new GameObject("RoomC");
            roomC.transform.position = new Vector3(20, 0, 0);
            RoomZone zoneC = roomC.AddComponent<RoomZone>();
            zoneC.roomName = "Retreat2_DeadEnd";

            graph.RegisterRoom(zoneA);
            graph.RegisterRoom(zoneB);
            graph.RegisterRoom(zoneC);
            graph.AddConnection(zoneA, zoneB);
            graph.AddConnection(zoneB, zoneC);

            tracker.SetCurrentRoom(zoneA);

            GameObject monsterObj = new GameObject("Test_Ghost");
            MonsterStats monster = monsterObj.AddComponent<MonsterStats>();
            monster.Configure(MonsterType.Ghost, mightVal: 3, speedVal: 2, soulVal: 0, gunImmunity: false, healthVal: 6);
            monster.SetCurrentRoom(zoneA);

            // Execute duel with Player Roll = 4, Monster Roll = 1 (Delta = 3, Damage = 2 + 3 = 5)
            DuelResult result = combatSystem.ExecuteDuelWithRolls(playerStats, monster, tracker, null, playerRoll: 4, monsterRoll: 1, null, graph);

            Assert(result.isPlayerWinner, "Combat_PlayerWins_IsPlayerWinner");
            Assert(result.damage == 5, "Combat_PlayerWins_Damage_Is_5");
            Assert(monster.Health == 1, "Combat_PlayerWins_MonsterHealth_ReducedTo_1");
            Assert(result.pushedBackToRoom == zoneC, "Combat_PlayerWins_PushedBack2Rooms_To_ZoneC");
            Assert(result.monsterStunned && monster.IsStunned, "Combat_PlayerWins_MonsterStunned_In_DeadEnd");

            DestroyImmediate(playerObj);
            DestroyImmediate(monsterObj);
            DestroyImmediate(roomA);
            DestroyImmediate(roomB);
            DestroyImmediate(roomC);
            DestroyImmediate(graphObj);
            DestroyImmediate(combatObj);
        }

        // 10. Real Combat Test: Monster Wins -> Delta Damage Reduced By Armor
        private void Test_Combat_MonsterWins_ArmorReduction()
        {
            GameObject combatObj = new GameObject("Test_DiceCombatSystem2");
            DiceCombatSystem combatSystem = combatObj.AddComponent<DiceCombatSystem>();

            GameObject invObj = new GameObject("Test_Inventory_Armor");
            InventoryManager inv = invObj.AddComponent<InventoryManager>();
            inv.ResetInventory();

            ItemData armor = new ItemData
            {
                itemId = "heavy_vest",
                itemName = "Heavy Vest",
                itemType = ItemType.Armor,
                damageReduction = 1
            };
            inv.AddItem(armor);

            GameObject playerObj = new GameObject("Test_Player_Armor");
            PlayerStats playerStats = playerObj.AddComponent<PlayerStats>();
            playerStats.ResetStats(); // Might = 3

            GameObject monsterObj = new GameObject("Test_Monster_Attack");
            MonsterStats monster = monsterObj.AddComponent<MonsterStats>();
            monster.Configure(MonsterType.Ghost, mightVal: 3, speedVal: 2, soulVal: 0, gunImmunity: false);

            // Monster Roll = 4, Player Roll = 1 -> Delta = 3, Armor reduces by 1 -> Final Damage = 2
            DuelResult result = combatSystem.ExecuteDuelWithRolls(playerStats, monster, null, null, playerRoll: 1, monsterRoll: 4, inventory: inv);

            Assert(!result.isPlayerWinner && !result.isTie, "Combat_MonsterWins_Flag");
            Assert(result.damage == 2, "Combat_MonsterWins_Damage_ReducedByArmor_From_3_To_2");
            Assert(playerStats.Might == 1, "Combat_MonsterWins_PlayerMight_ReducedTo_1");

            DestroyImmediate(playerObj);
            DestroyImmediate(monsterObj);
            DestroyImmediate(invObj);
            DestroyImmediate(combatObj);
        }

        // 11. Maniac Gun Immunity & Wine Cellar Trap Instant Kill
        private void Test_Maniac_TrapDefeat()
        {
            GameObject monsterObj = new GameObject("Test_Maniac");
            MonsterStats maniac = monsterObj.AddComponent<MonsterStats>();
            maniac.Configure(MonsterType.Maniac, mightVal: 4, speedVal: 2, soulVal: 0, gunImmunity: true, healthVal: 10);

            // Normal gun damage should be rejected
            maniac.TakeDamage(4);
            Assert(maniac.Health == 10, "Maniac_ImmuneToStandardDamage_HPUnchanged");

            GameObject roomObj = new GameObject("WineCellarRoom");
            RoomZone room = roomObj.AddComponent<RoomZone>();
            room.roomName = "Wine Cellar";

            GameObject playerObj = new GameObject("Test_Player_Trap");
            PlayerStats pStats = playerObj.AddComponent<PlayerStats>();
            pStats.ResetStats(); // Might 3 >= 2
            PlayerRoomTracker tracker = playerObj.AddComponent<PlayerRoomTracker>();
            tracker.SetCurrentRoom(room);

            maniac.SetCurrentRoom(room);

            GameObject trapObj = new GameObject("Trap");
            WineCellarTrap trap = trapObj.AddComponent<WineCellarTrap>();
            trap.Configure(room);

            bool trapSuccess = trap.CheckAndTriggerTrap(tracker, maniac);
            Assert(trapSuccess, "WineCellarTrap_Triggered_Successfully");
            Assert(maniac.Health == 0, "WineCellarTrap_Maniac_Crushed_HPZero");

            DestroyImmediate(monsterObj);
            DestroyImmediate(playerObj);
            DestroyImmediate(roomObj);
            DestroyImmediate(trapObj);
        }

        // 12. Library Clue Sanity Investigation
        private void Test_LibraryClue_SanityInvestigation()
        {
            GameObject libRoomObj = new GameObject("LibraryRoom");
            RoomZone libZone = libRoomObj.AddComponent<RoomZone>();
            libZone.roomName = "Library";

            GameObject playerObj = new GameObject("Test_Player_Lib");
            PlayerStats pStats = playerObj.AddComponent<PlayerStats>();
            pStats.ResetStats(); // Sanity = 3
            PlayerRoomTracker tracker = playerObj.AddComponent<PlayerRoomTracker>();
            tracker.SetCurrentRoom(libZone);

            GameObject libClueObj = new GameObject("LibraryClue");
            LibraryClue libClue = libClueObj.AddComponent<LibraryClue>();
            libClue.Configure(libZone);

            // Test low roll < 2 fails
            bool failedAttempt = libClue.TryInvestigateLibrary(tracker, forcedRoll: 1);
            Assert(!failedAttempt, "LibraryClue_RollUnder2_Fails");
            Assert(pStats.Sanity == 3, "LibraryClue_FailedRoll_NoSanityGranted");

            // Test high roll >= 2 succeeds and grants +1 Sanity
            bool successAttempt = libClue.TryInvestigateLibrary(tracker, forcedRoll: 3);
            Assert(successAttempt, "LibraryClue_Roll2OrHigher_Succeeds");
            Assert(pStats.Sanity == 4, "LibraryClue_Granted_Plus1_Sanity");

            DestroyImmediate(playerObj);
            DestroyImmediate(libRoomObj);
            DestroyImmediate(libClueObj);
        }

        // 13. ScenarioManager Haunt Trigger on 2 Event Rooms
        private void Test_ScenarioManager_HauntTrigger()
        {
            GameObject scenObj = new GameObject("Test_ScenarioManager");
            ScenarioManager scenario = scenObj.AddComponent<ScenarioManager>();
            scenario.ResetScenarios();

            GameObject room1Obj = new GameObject("EventRoom1");
            RoomZone room1 = room1Obj.AddComponent<RoomZone>();
            room1.roomName = "Crypt";

            GameObject room2Obj = new GameObject("EventRoom2");
            RoomZone room2 = room2Obj.AddComponent<RoomZone>();
            room2.roomName = "Ritual Chamber";

            scenario.RegisterEventRoomDiscovery(room1, ScenarioType.Ghost);
            Assert(!scenario.HauntTriggered, "ScenarioManager_1EventRoom_HauntNotTriggered");

            scenario.RegisterEventRoomDiscovery(room2, ScenarioType.Ghost);
            Assert(scenario.HauntTriggered && scenario.ActiveScenario == ScenarioType.Ghost, "ScenarioManager_2EventRooms_HauntTriggered");

            DestroyImmediate(room1Obj);
            DestroyImmediate(room2Obj);
            DestroyImmediate(scenObj);
        }

        // 14. MansionGraph BFS, Furthest Room, Dead-End Push
        private void Test_MansionGraph_BFS_FurthestRoom_And_DeadEndPush()
        {
            GameObject graphObj = new GameObject("Test_Graph");
            MansionGraph graph = graphObj.AddComponent<MansionGraph>();

            GameObject roomAObj = new GameObject("RoomA");
            RoomZone roomA = roomAObj.AddComponent<RoomZone>();
            roomA.roomName = "Foyer";
            roomAObj.transform.position = new Vector3(0, 0, 0);

            GameObject roomBObj = new GameObject("RoomB");
            RoomZone roomB = roomBObj.AddComponent<RoomZone>();
            roomB.roomName = "Hallway";
            roomBObj.transform.position = new Vector3(14, 0, 0);

            GameObject roomCObj = new GameObject("RoomC");
            RoomZone roomC = roomCObj.AddComponent<RoomZone>();
            roomC.roomName = "Kitchen";
            roomCObj.transform.position = new Vector3(28, 0, 0);

            GameObject roomDObj = new GameObject("RoomD");
            RoomZone roomD = roomDObj.AddComponent<RoomZone>();
            roomD.roomName = "Pantry_DeadEnd";
            roomDObj.transform.position = new Vector3(42, 0, 0);

            graph.RegisterRoom(roomA);
            graph.RegisterRoom(roomB);
            graph.RegisterRoom(roomC);
            graph.RegisterRoom(roomD);

            graph.AddConnection(roomA, roomB);
            graph.AddConnection(roomB, roomC);
            graph.AddConnection(roomC, roomD);

            // BFS Shortest Path
            List<RoomZone> path = graph.FindShortestPath(roomA, roomD);
            Assert(path.Count == 4 && path[0] == roomA && path[3] == roomD, "MansionGraph_FindShortestPath_BFS");

            // Furthest Room
            RoomZone furthest = graph.GetFurthestRoom(roomA);
            Assert(furthest == roomD, "MansionGraph_GetFurthestRoom_ReturnsFurthestLeaf");

            // Push Monster Back 2 rooms from B avoiding player in A
            // Path: B -> C -> D
            RoomZone retreat = graph.PushMonsterBack(roomB, roomA, 2, out bool isDeadEnd);
            Assert(retreat == roomD && isDeadEnd, "MansionGraph_PushMonsterBack_DeadEndStunFlag");

            DestroyImmediate(roomAObj);
            DestroyImmediate(roomBObj);
            DestroyImmediate(roomCObj);
            DestroyImmediate(roomDObj);
            DestroyImmediate(graphObj);
        }

        // 15. Starting Sảnh Safe Foyer Flag
        private void Test_StartingSanh_SafeFoyerFlag()
        {
            GameObject foyerObj = new GameObject("FoyerZone");
            RoomZone foyer = foyerObj.AddComponent<RoomZone>();
            foyer.roomName = "Foyer";

            GameObject entranceObj = new GameObject("EntranceHallZone");
            RoomZone entrance = entranceObj.AddComponent<RoomZone>();
            entrance.roomName = "Entrance Hall";

            GameObject normalObj = new GameObject("NormalRoom");
            RoomZone normal = normalObj.AddComponent<RoomZone>();
            normal.roomName = "Attic";

            Assert(foyer.IsSafeFoyerZone, "StartingSanh_Foyer_IsSafeFoyerZone");
            Assert(entrance.IsSafeFoyerZone, "StartingSanh_EntranceHall_IsSafeFoyerZone");
            Assert(!normal.IsSafeFoyerZone, "StartingSanh_Attic_IsNotSafeFoyerZone");

            DestroyImmediate(foyerObj);
            DestroyImmediate(entranceObj);
            DestroyImmediate(normalObj);
        }

#if UNITY_EDITOR
        private void Test_DeadEndDoors_DeliveredWallSprite()
        {
            Sprite wallSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/_Game/Art/Tiles/Wall_DeadEnd_Flat.png");
            Assert(wallSprite != null, "DeadEndWall_DeliveredSprite_Imports");
            if (wallSprite == null)
                return;

            GameObject managerObject = new GameObject("Test_DeadEndWallManager");
            RoomPlacementManager manager = managerObject.AddComponent<RoomPlacementManager>();
            UnityEditor.SerializedObject managerSettings = new UnityEditor.SerializedObject(manager);
            managerSettings.FindProperty("deadEndWallSprite").objectReferenceValue = wallSprite;
            managerSettings.ApplyModifiedPropertiesWithoutUndo();

            try
            {
                foreach (DoorDirection direction in Enum.GetValues(typeof(DoorDirection)))
                {
                    for (int variant = 0; variant < 2; variant++)
                    {
                        string caseName = $"DeadEndWall_{direction}_{(variant == 0 ? "RuntimeHandler" : "ExistingHandler")}";
                        GameObject doorObject = new GameObject(caseName);
                        try
                        {
                            doorObject.transform.position = new Vector3(200f, 200f, 0f);
                            doorObject.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                            doorObject.transform.localScale = new Vector3(1.5f, 0.75f, 1f);
                            BoxCollider2D trigger = doorObject.AddComponent<BoxCollider2D>();
                            trigger.isTrigger = true;
                            ExplorationDoor door = doorObject.AddComponent<ExplorationDoor>();
                            door.Configure(direction, manager);

                            if (variant == 1)
                            {
                                doorObject.AddComponent<DeadEndDoorHandler>();
                                GameObject existingVisual = new GameObject("BrickWallVisual");
                                existingVisual.transform.SetParent(doorObject.transform, false);
                                existingVisual.AddComponent<SpriteRenderer>();
                                existingVisual.SetActive(false);
                            }

                            BoxCollider2D blocker = doorObject.transform.Find("Blocker").GetComponent<BoxCollider2D>();
                            blocker.offset = new Vector2(0.1f, -0.05f);
                            door.SealAsDeadEnd();
                            Physics2D.SyncTransforms();

                            DeadEndDoorHandler handler = doorObject.GetComponent<DeadEndDoorHandler>();
                            SpriteRenderer wall = blocker.GetComponentInChildren<SpriteRenderer>();
                            Assert(handler != null && handler.IsSealed, caseName + "_Sealed");
                            Assert(!door.enabled && !trigger.enabled, caseName + "_ExplorationDisabled");
                            Assert(blocker.enabled && !blocker.isTrigger, caseName + "_SolidBlocker");
                            Assert(wall != null && wall.sprite == wallSprite && wall.color == Color.white,
                                caseName + "_DeliveredSprite");
                            Assert(wall != null
                                && Vector2.Distance(wall.bounds.center, blocker.bounds.center) < 0.001f
                                && Vector2.Distance(wall.bounds.size, blocker.bounds.size) < 0.001f,
                                caseName + "_VisualFitsBlocker");

                            door.SealAsDeadEnd();
                            Assert(doorObject.GetComponentsInChildren<SpriteRenderer>(true).Length == 1
                                && blocker.enabled, caseName + "_RepeatedSealIsStable");
                        }
                        finally
                        {
                            DestroyImmediate(doorObject);
                        }
                    }
                }

                GameObject oldRoom = new GameObject("Test_DeadEnd_OldRoom");
                GameObject newRoom = new GameObject("Test_DeadEnd_NewRoom");
                try
                {
                    oldRoom.transform.position = new Vector3(100f, 100f, 0f);
                    newRoom.transform.position = new Vector3(103f, 100f, 0f);
                    oldRoom.AddComponent<RoomPiece>();
                    RoomPiece newPiece = newRoom.AddComponent<RoomPiece>();
                    oldRoom.AddComponent<RoomZone>();
                    newRoom.AddComponent<RoomZone>();
                    oldRoom.GetComponent<BoxCollider2D>().size = new Vector2(3f, 3f);
                    newRoom.GetComponent<BoxCollider2D>().size = new Vector2(3f, 3f);

                    GameObject oldDoorObject = new GameObject("OldDoorFacingNewWall");
                    oldDoorObject.transform.SetParent(oldRoom.transform, false);
                    oldDoorObject.transform.localPosition = new Vector3(1.5f, -0.75f, 0f);
                    ExplorationDoor oldDoor = oldDoorObject.AddComponent<ExplorationDoor>();
                    oldDoor.Configure(DoorDirection.East, manager);

                    GameObject newDoorObject = new GameObject("NewDoorFacingOldWall");
                    newDoorObject.transform.SetParent(newRoom.transform, false);
                    newDoorObject.transform.localPosition = new Vector3(-1.5f, 0.75f, 0f);
                    ExplorationDoor newDoor = newDoorObject.AddComponent<ExplorationDoor>();
                    newDoor.Configure(DoorDirection.West, manager);

                    manager.ResolveDeadEndDoorsBidirectional(newPiece);
                    Assert(oldDoor.GetComponent<DeadEndDoorHandler>()?.IsSealed == true,
                        "DeadEndWall_OldDoorFacingNewWall_Sealed");
                    Assert(newDoor.GetComponent<DeadEndDoorHandler>()?.IsSealed == true,
                        "DeadEndWall_NewDoorFacingOldWall_Sealed");
                }
                finally
                {
                    DestroyImmediate(oldRoom);
                    DestroyImmediate(newRoom);
                }
            }
            finally
            {
                DestroyImmediate(managerObject);
            }
        }
#endif

        // 16. RoomPlacementManager 9-Room Deck & Early Batch Guarantees
        private void Test_RoomPlacementManager_WeightedDeck()
        {
            GameObject rpmObj = new GameObject("Test_RPM");
            RoomPlacementManager rpm = rpmObj.AddComponent<RoomPlacementManager>();
            rpm.ForceInitializeDeck();

            // Total deck size must be 9 rooms (1 foyer + 9 deck = 10 total mansion rooms)
            Assert(rpm.RemainingRooms.Count == 9, "Deck_TotalRooms_Is_9");

            // Count room types
            int itemCount = 0;
            int eventCount = 0;
            int normalCount = 0;
            bool hasGun = false;

            foreach (var r in rpm.RemainingRooms)
            {
                if (r.roomType == RoomType.Item) itemCount++;
                else if (r.roomType == RoomType.Event) eventCount++;
                else normalCount++;

                if (r.isGunRoom) hasGun = true;
            }

            Assert(itemCount == 3, "Deck_ItemRooms_Count_Is_3");
            Assert(eventCount == 3, "Deck_EventRooms_Count_Is_3");
            Assert(normalCount == 3, "Deck_NormalRooms_Count_Is_3");
            Assert(hasGun, "Deck_Contains_GunRoom");

            // Early batch (slots 0..4) must contain at least 1 Gun/Item room and 2 Event rooms
            bool earlyHasGun = false;
            int earlyEventCount = 0;
            for (int i = 0; i < 5 && i < rpm.RemainingRooms.Count; i++)
            {
                var card = rpm.RemainingRooms[i];
                if (card.isGunRoom || card.roomType == RoomType.Item) earlyHasGun = true;
                if (card.roomType == RoomType.Event) earlyEventCount++;
            }

            Assert(earlyHasGun, "Deck_EarlyBatch_Guarantees_GunOrItem");
            Assert(earlyEventCount >= 2, "Deck_EarlyBatch_Guarantees_2_EventRooms");

            // Test Mansion Lockdown Trigger
            Assert(!rpm.IsLockdown, "Lockdown_InitialState_False");
            rpm.TriggerMansionLockdown();
            Assert(rpm.IsLockdown, "Lockdown_Triggered_True");

            DestroyImmediate(rpmObj);
        }
    }
}
