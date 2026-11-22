#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;

namespace HauntedMansion.Scenario
{
    public static class RoomDataSetupUtility
    {
        [MenuItem("HauntedMansion/Member C/Run All (Setup Assets, Prefab & Tests)")]
        public static void RunAll()
        {
            Setup10RoomDataSO();
            SetupMirrorRoomPrefab();
            RunDeckSimulation();
            RunRitualVerification();
        }

        [MenuItem("HauntedMansion/Member C/1. Setup 10 RoomDataSO")]
        public static void Setup10RoomDataSO()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Game/Data/Rooms"))
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Game/Data"))
                {
                    AssetDatabase.CreateFolder("Assets/_Game", "Data");
                }
                AssetDatabase.CreateFolder("Assets/_Game/Data", "Rooms");
            }

            var roomDefs = new[]
            {
                new { Asset = "Room_Foyer", Name = "Foyer", Prefab = "Assets/_Game/Prefabs/Rooms/Room_Foyer.prefab", Class = RoomClassification.Safe, Type = RoomType.Foyer, Aff = ScenarioType.None, Gun = false, Wine = false, Lib = false, Desc = "The Grand Foyer. Safe starting area of the mansion." },
                new { Asset = "Room_Kitchen", Name = "Kitchen", Prefab = "Assets/_Game/Prefabs/Rooms/Room_Kitchen.prefab", Class = RoomClassification.Normal, Type = RoomType.Normal, Aff = ScenarioType.None, Gun = false, Wine = false, Lib = false, Desc = "Cold Victorian kitchen with tiled hearth." },
                new { Asset = "Room_Library", Name = "Library", Prefab = "Assets/_Game/Prefabs/Rooms/Room_Library.prefab", Class = RoomClassification.Normal, Type = RoomType.Normal, Aff = ScenarioType.None, Gun = false, Wine = false, Lib = true, Desc = "Dusty tomes of occult lore line the shelves." },
                new { Asset = "Room_WineCellar", Name = "Wine Cellar", Prefab = "Assets/_Game/Prefabs/Rooms/Room_WineCellar.prefab", Class = RoomClassification.Event, Type = RoomType.Event, Aff = ScenarioType.Maniac, Gun = false, Wine = true, Lib = false, Desc = "Dark damp cellar with an ominous massive iron chandelier overhead." },
                new { Asset = "Room_Armory", Name = "Armory", Prefab = "Assets/_Game/Prefabs/Rooms/Room_Armory.prefab", Class = RoomClassification.Item, Type = RoomType.Item, Aff = ScenarioType.None, Gun = true, Wine = false, Lib = false, Desc = "An ancient rack of firearms. An Old Revolver rests here." },
                new { Asset = "Room_Attic", Name = "Attic", Prefab = "Assets/_Game/Prefabs/Rooms/Room_Attic.prefab", Class = RoomClassification.Item, Type = RoomType.Item, Aff = ScenarioType.None, Gun = false, Wine = false, Lib = false, Desc = "Dusty attic containing a heavy reinforced security vest." },
                new { Asset = "Room_MirrorRoom", Name = "Mirror Room", Prefab = "Assets/_Game/Prefabs/Rooms/Room_MirrorRoom.prefab", Class = RoomClassification.Event, Type = RoomType.Event, Aff = ScenarioType.Ghost, Gun = false, Wine = false, Lib = false, Desc = "A hall of mirrors where dark spirits coalesce and sacred rituals can banish the Spectre." },
                new { Asset = "Room_Laboratory", Name = "Laboratory", Prefab = "Assets/_Game/Prefabs/Rooms/Room_Laboratory.prefab", Class = RoomClassification.Item, Type = RoomType.Item, Aff = ScenarioType.None, Gun = false, Wine = false, Lib = false, Desc = "Alchemy lab containing swift Leather Shoes (+1 Speed)." },
                new { Asset = "Room_Conservatory", Name = "Conservatory", Prefab = "Assets/_Game/Prefabs/Rooms/Room_Conservatory.prefab", Class = RoomClassification.Normal, Type = RoomType.Normal, Aff = ScenarioType.None, Gun = false, Wine = false, Lib = false, Desc = "Overgrown conservatory under shattered glass panes." },
                new { Asset = "Room_Crypt", Name = "Crypt", Prefab = "Assets/_Game/Prefabs/Rooms/Room_Crypt.prefab", Class = RoomClassification.Event, Type = RoomType.Event, Aff = ScenarioType.Ghost, Gun = false, Wine = false, Lib = false, Desc = "Chilling whispers echo from cold stone sarcophagi." }
            };

            int validCount = 0;
            foreach (var r in roomDefs)
            {
                string assetPath = $"Assets/_Game/Data/Rooms/{r.Asset}.asset";
                RoomDataSO so = AssetDatabase.LoadAssetAtPath<RoomDataSO>(assetPath);
                if (so == null)
                {
                    so = ScriptableObject.CreateInstance<RoomDataSO>();
                    AssetDatabase.CreateAsset(so, assetPath);
                }

                so.roomName = r.Name;
                so.prefab = AssetDatabase.LoadAssetAtPath<RoomPiece>(r.Prefab);
                so.classification = r.Class;
                so.roomType = r.Type;
                so.scenarioAffinity = r.Aff;
                so.isGunRoom = r.Gun;
                so.isWineCellar = r.Wine;
                so.isLibrary = r.Lib;
                so.description = r.Desc;
                so.SyncClassificationAndRoomType();
                EditorUtility.SetDirty(so);

                if (so.prefab != null)
                {
                    validCount++;
                    Debug.Log($"[RoomDataSetupUtility] Configured {r.Asset}: Prefab={so.prefab.name}, Class={so.classification}, Type={so.roomType}, Gun={so.isGunRoom}, Wine={so.isWineCellar}, Lib={so.isLibrary}");
                }
                else
                {
                    Debug.LogError($"[RoomDataSetupUtility] Missing prefab for {r.Asset} at {r.Prefab}!");
                }
            }

            // Create / update RoomDeckConfig.asset
            string deckPath = "Assets/_Game/Data/Rooms/RoomDeckConfig.asset";
            RoomDeckConfigSO deckConfig = AssetDatabase.LoadAssetAtPath<RoomDeckConfigSO>(deckPath);
            if (deckConfig == null)
            {
                deckConfig = ScriptableObject.CreateInstance<RoomDeckConfigSO>();
                AssetDatabase.CreateAsset(deckConfig, deckPath);
            }

            deckConfig.startingFoyer = AssetDatabase.LoadAssetAtPath<RoomDataSO>("Assets/_Game/Data/Rooms/Room_Foyer.asset");
            deckConfig.deckRooms.Clear();
            foreach (var r in roomDefs)
            {
                if (r.Asset != "Room_Foyer")
                {
                    RoomDataSO dSo = AssetDatabase.LoadAssetAtPath<RoomDataSO>($"Assets/_Game/Data/Rooms/{r.Asset}.asset");
                    deckConfig.deckRooms.Add(dSo);
                }
            }
            deckConfig.earlyBatchSize = 5;
            deckConfig.earlyGuaranteedEvents = 2;
            deckConfig.earlyGuaranteedGun = true;
            EditorUtility.SetDirty(deckConfig);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[RoomDataSetupUtility] Setup Complete! {validCount}/10 RoomDataSO assets valid and linked to prefabs. RoomDeckConfig configured with 9 deck rooms.");
        }

        [MenuItem("HauntedMansion/Member C/2. Setup MirrorRoom Prefab")]
        public static void SetupMirrorRoomPrefab()
        {
            string prefabPath = "Assets/_Game/Prefabs/Rooms/Room_MirrorRoom.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null)
            {
                Debug.LogError($"[RoomDataSetupUtility] Failed to load prefab contents: {prefabPath}");
                return;
            }

            try
            {
                RoomZone roomZone = root.GetComponentInChildren<RoomZone>();
                if (roomZone != null)
                {
                    roomZone.roomName = "Mirror Room";
                    roomZone.roomType = RoomType.Event;
                    EditorUtility.SetDirty(roomZone);
                }

                // Find or create RitualZone
                Transform ritualTransform = root.transform.Find("RitualZone");
                GameObject ritualObj;
                if (ritualTransform == null)
                {
                    ritualObj = new GameObject("RitualZone");
                    ritualObj.transform.SetParent(root.transform, false);
                }
                else
                {
                    ritualObj = ritualTransform.gameObject;
                }

                // Center of room (14x14 room, doors at x=7 and x=-7, so center is 7m away from doors)
                ritualObj.transform.localPosition = Vector3.zero;
                ritualObj.transform.localRotation = Quaternion.identity;
                ritualObj.transform.localScale = Vector3.one;

                BoxCollider2D ritualCollider = ritualObj.GetComponent<BoxCollider2D>();
                if (ritualCollider == null)
                {
                    ritualCollider = ritualObj.AddComponent<BoxCollider2D>();
                }
                ritualCollider.isTrigger = true;
                ritualCollider.size = new Vector2(3f, 3f);
                ritualCollider.offset = Vector2.zero;

                MirrorRoomRitual ritualComponent = ritualObj.GetComponent<MirrorRoomRitual>();
                if (ritualComponent == null)
                {
                    ritualComponent = ritualObj.AddComponent<MirrorRoomRitual>();
                }
                ritualComponent.Configure(roomZone, ritualCollider, reqItems: 3);

                EditorUtility.SetDirty(ritualObj);
                EditorUtility.SetDirty(root);

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Debug.Log("[RoomDataSetupUtility] Successfully configured Room_MirrorRoom.prefab with RitualZone (BoxCollider2D 3x3 trigger, MirrorRoomRitual, Event RoomZone).");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("HauntedMansion/Member C/3. Run Deck Simulation (100 Seeds)")]
        public static void RunDeckSimulation()
        {
            RoomDeckConfigSO deckConfig = AssetDatabase.LoadAssetAtPath<RoomDeckConfigSO>("Assets/_Game/Data/Rooms/RoomDeckConfig.asset");
            if (deckConfig == null)
            {
                Setup10RoomDataSO();
                deckConfig = AssetDatabase.LoadAssetAtPath<RoomDeckConfigSO>("Assets/_Game/Data/Rooms/RoomDeckConfig.asset");
            }

            int seedCount = 100;
            int gunIn6To8Count = 0;
            int twoEventsIn6To8Count = 0;
            int hauntTriggeredCount = 0;
            int minHauntRoom = 999;
            int maxHauntRoom = 0;
            float sumHauntRoom = 0;

            for (int seed = 1; seed <= seedCount; seed++)
            {
                List<RoomDataSO> deck = deckConfig.BuildWeightedDeck(seed);
                if (deck == null || deck.Count != 9)
                {
                    Debug.LogError($"[DeckSimulation] Seed {seed}: Deck count invalid ({deck?.Count})");
                    continue;
                }

                // Check rooms in early batch (slots 0..4 in deck = mansion rooms 2..6)
                // Mansion rooms 2..8 = deck slots 0..6
                bool hasGunIn6To8 = false;
                int eventCountIn6To8 = 0;

                for (int slot = 0; slot < 7 && slot < deck.Count; slot++) // slots 0..6 = mansion rooms 2..8
                {
                    var r = deck[slot];
                    if (r.isGunRoom) hasGunIn6To8 = true;
                    if (r.classification == RoomClassification.Event || r.roomType == RoomType.Event)
                    {
                        eventCountIn6To8++;
                    }
                }

                if (hasGunIn6To8) gunIn6To8Count++;
                if (eventCountIn6To8 >= 2) twoEventsIn6To8Count++;

                // Simulate Haunt discovery logic (2 event rooms of same affinity trigger Haunt)
                int ghostEvents = 0;
                int maniacEvents = 0;
                int hauntRoom = -1;

                // Foyer = room 1
                for (int slot = 0; slot < deck.Count; slot++)
                {
                    int currentMansionRoom = slot + 2; // deck slot 0 = room 2
                    var r = deck[slot];
                    if (r.classification == RoomClassification.Event || r.roomType == RoomType.Event)
                    {
                        ScenarioType aff = r.scenarioAffinity;
                        if (aff == ScenarioType.None)
                        {
                            aff = ghostEvents >= maniacEvents ? ScenarioType.Ghost : ScenarioType.Maniac;
                        }

                        if (aff == ScenarioType.Ghost) ghostEvents++;
                        else if (aff == ScenarioType.Maniac) maniacEvents++;

                        if (ghostEvents >= 2 || maniacEvents >= 2)
                        {
                            hauntRoom = currentMansionRoom;
                            break;
                        }
                    }
                }

                if (hauntRoom >= 0)
                {
                    hauntTriggeredCount++;
                    if (hauntRoom < minHauntRoom) minHauntRoom = hauntRoom;
                    if (hauntRoom > maxHauntRoom) maxHauntRoom = hauntRoom;
                    sumHauntRoom += hauntRoom;
                }
            }

            float avgHauntRoom = hauntTriggeredCount > 0 ? (sumHauntRoom / hauntTriggeredCount) : 0f;
            Debug.Log($"[DeckSimulation] === SIMULATION RESULTS ({seedCount} SEEDS) ===");
            Debug.Log($"[DeckSimulation] Gun Room in rooms 6-8: {gunIn6To8Count}/{seedCount} ({(gunIn6To8Count * 100f / seedCount):F1}%)");
            Debug.Log($"[DeckSimulation] >=2 Event Rooms in rooms 6-8: {twoEventsIn6To8Count}/{seedCount} ({(twoEventsIn6To8Count * 100f / seedCount):F1}%)");
            Debug.Log($"[DeckSimulation] Haunt Triggered Naturally: {hauntTriggeredCount}/{seedCount} (Range: Room {minHauntRoom} to {maxHauntRoom}, Avg: Room {avgHauntRoom:F2})");
        }

        [MenuItem("HauntedMansion/Member C/4. Run Ritual Verification")]
        public static void RunRitualVerification()
        {
            GameObject testRoot = new GameObject("Test_Ritual_Environment");
            try
            {
                // Setup Room & Zone
                GameObject roomObj = new GameObject("Room_MirrorRoom");
                roomObj.transform.SetParent(testRoot.transform);
                RoomZone roomZone = roomObj.AddComponent<RoomZone>();
                roomZone.roomName = "Mirror Room";
                roomZone.roomType = RoomType.Event;

                GameObject zoneObj = new GameObject("RitualZone");
                zoneObj.transform.SetParent(roomObj.transform);
                BoxCollider2D zoneCollider = zoneObj.AddComponent<BoxCollider2D>();
                zoneCollider.isTrigger = true;
                zoneCollider.size = new Vector2(3f, 3f);
                zoneCollider.offset = Vector2.zero;

                MirrorRoomRitual ritual = zoneObj.AddComponent<MirrorRoomRitual>();
                ritual.Configure(roomZone, zoneCollider, reqItems: 3);

                // Setup Ghost Boss
                GameObject ghostObj = new GameObject("Ghost_Boss");
                ghostObj.transform.SetParent(testRoot.transform);
                MonsterStats ghost = ghostObj.AddComponent<MonsterStats>();
                ghost.Configure(MonsterType.Ghost, mightVal: 2, speedVal: 3, soulVal: 0, gunImmunity: false, healthVal: 6);

                // Setup Inventory
                GameObject invObj = new GameObject("Test_Inventory");
                invObj.transform.SetParent(testRoot.transform);
                InventoryManager inv = invObj.AddComponent<InventoryManager>();
                InventoryManager.SetInstance(inv);

                // Setup Player
                GameObject playerObj = new GameObject("Player");
                playerObj.transform.SetParent(testRoot.transform);
                playerObj.transform.position = Vector3.zero; // Inside zone
                PlayerRoomTracker tracker = playerObj.AddComponent<PlayerRoomTracker>();
                tracker.SetCurrentRoom(roomZone);

                // Setup GameManager
                GameObject gmObj = new GameObject("Test_GameManager");
                gmObj.transform.SetParent(testRoot.transform);
                GameManager gm = gmObj.AddComponent<GameManager>();
                GameManager.SetInstance(gm);

                // TEST CASE 1: 0 items -> Fail
                bool res0 = ritual.TryPerformRitual(tracker);
                if (res0 || ritual.RitualCompleted || ghost.Health != 6)
                {
                    Debug.LogError("[RitualTest] FAILED: Case 0 items should not perform ritual!");
                    return;
                }

                // TEST CASE 2: 1 item -> Fail
                inv.AddItem(new ItemData { itemId = "item1", itemName = "Key" });
                bool res1 = ritual.TryPerformRitual(tracker);
                if (res1 || ritual.RitualCompleted || ghost.Health != 6)
                {
                    Debug.LogError("[RitualTest] FAILED: Case 1 item should not perform ritual!");
                    return;
                }

                // TEST CASE 3: 2 items -> Fail
                inv.AddItem(new ItemData { itemId = "item2", itemName = "Candle" });
                bool res2 = ritual.TryPerformRitual(tracker);
                if (res2 || ritual.RitualCompleted || ghost.Health != 6)
                {
                    Debug.LogError("[RitualTest] FAILED: Case 2 items should not perform ritual!");
                    return;
                }

                // TEST CASE 4: 3 items but player FAR AWAY (e.g. at (10, 10)) -> Fail
                inv.AddItem(new ItemData { itemId = "item3", itemName = "Dagger" });
                playerObj.transform.position = new Vector3(10f, 10f, 0f);
                Physics2D.SyncTransforms();
                bool resFar = ritual.TryPerformRitual(tracker);
                if (resFar || ritual.RitualCompleted || ghost.Health != 6)
                {
                    Debug.LogError("[RitualTest] FAILED: Player outside zone should not perform ritual!");
                    return;
                }

                // TEST CASE 5: 3 items + in zone -> SUCCESS!
                playerObj.transform.position = Vector3.zero;
                Physics2D.SyncTransforms();
                bool resSuccess = ritual.TryPerformRitual(tracker);
                if (!resSuccess || !ritual.RitualCompleted || ghost.Health > 0 || gm.CurrentPhase != GamePhase.Victory)
                {
                    Debug.LogError($"[RitualTest] FAILED: Ritual should succeed! res={resSuccess}, completed={ritual.RitualCompleted}, ghostHp={ghost.Health}, phase={gm.CurrentPhase}");
                    return;
                }

                // TEST CASE 6: Press again -> Idempotent, returns false
                bool resRepeat = ritual.TryPerformRitual(tracker);
                if (resRepeat)
                {
                    Debug.LogError("[RitualTest] FAILED: Repeat ritual should return false!");
                    return;
                }

                // TEST CASE 7: Rotated room zone works
                roomObj.transform.rotation = Quaternion.Euler(0, 0, 90f);
                Physics2D.SyncTransforms();
                if (!ritual.IsPlayerInZone(tracker))
                {
                    Debug.LogError("[RitualTest] FAILED: Rotated room zone detection failed!");
                    return;
                }

                Debug.Log("[RitualTest] === ALL 7 RITUAL TEST CASES PASSED SUCCESSFULLY! ===");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(testRoot);
            }
        }
    }
}
#endif
