#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using HauntedMansion.Scenario;

namespace HauntedMansion.Editor
{
    public static class Week3IntegrationSetup
    {
        private static readonly string[] BespokeRoomPaths = new string[]
        {
            "Assets/_Game/Prefabs/Rooms/Room_Conservatory.prefab",
            "Assets/_Game/Prefabs/Rooms/Room_Armory.prefab",
            "Assets/_Game/Prefabs/Rooms/Room_Attic.prefab",
            "Assets/_Game/Prefabs/Rooms/Room_Crypt.prefab",
            "Assets/_Game/Prefabs/Rooms/Room_Laboratory.prefab",
            "Assets/_Game/Prefabs/Rooms/Room_MirrorRoom.prefab",
            "Assets/_Game/Prefabs/Rooms/Room_Library.prefab",
            "Assets/_Game/Prefabs/Rooms/Room_WineCellar.prefab",
            "Assets/_Game/Prefabs/Rooms/Room_Kitchen.prefab",
            "Assets/_Game/Prefabs/Rooms/Room_Foyer.prefab",
            "Assets/_Game/Prefabs/Rooms/Room_Corner.prefab",
            "Assets/_Game/Prefabs/Rooms/Room_Straight.prefab",
            "Assets/_Game/Prefabs/Rooms/Room_T.prefab"
        };

        [MenuItem("Tools/Haunted Mansion/Execute Week 3 Integration Setup")]
        public static void ExecuteIntegrationSetup()
        {
            Debug.Log("[Week3IntegrationSetup] Starting integration setup...");

            // 1. Apply upgraded themed walls, floors, and room-appropriate stationary upright props
            RoomGraphicsUpgradeUtility.UpgradeAllRoomGraphics();

            // 2. Clean duplicate props on Tilemap_Props in all room prefabs
            CleanDuplicatePropsOnTilemaps();

            // 3. Attach MirrorRoomRitual to Room_MirrorRoom.prefab
            SetupMirrorRoomRitual();

            // 4. Generate 10 RoomDataSO assets
            Generate10RoomDataAssets();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Week3IntegrationSetup] Integration setup COMPLETED successfully!");
        }

        public static void CleanDuplicatePropsOnTilemaps()
        {
            foreach (string roomPath in BespokeRoomPaths)
            {
                if (!File.Exists(roomPath))
                {
                    Debug.LogWarning($"[Week3IntegrationSetup] Room prefab not found: {roomPath}");
                    continue;
                }

                GameObject root = PrefabUtility.LoadPrefabContents(roomPath);
                if (root == null) continue;

                Tilemap[] tilemaps = root.GetComponentsInChildren<Tilemap>(true);
                bool modified = false;

                foreach (var tm in tilemaps)
                {
                    if (tm != null && tm.name.Equals("Tilemap_Props", System.StringComparison.OrdinalIgnoreCase))
                    {
                        int countBefore = tm.GetUsedTilesCount();
                        tm.ClearAllTiles();
                        modified = true;
                        Debug.Log($"[Week3IntegrationSetup] Cleared {countBefore} tiles from Tilemap_Props in {Path.GetFileName(roomPath)}");
                    }
                }

                if (modified)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, roomPath);
                }
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void SetupMirrorRoomRitual()
        {
            string mirrorPath = "Assets/_Game/Prefabs/Rooms/Room_MirrorRoom.prefab";
            if (!File.Exists(mirrorPath))
            {
                Debug.LogWarning($"[Week3IntegrationSetup] Mirror room prefab not found: {mirrorPath}");
                return;
            }

            GameObject root = PrefabUtility.LoadPrefabContents(mirrorPath);
            if (root == null) return;

            MirrorRoomRitual ritual = root.GetComponent<MirrorRoomRitual>();
            if (ritual == null)
            {
                ritual = root.AddComponent<MirrorRoomRitual>();
                Debug.Log("[Week3IntegrationSetup] Attached MirrorRoomRitual to Room_MirrorRoom.prefab");
                PrefabUtility.SaveAsPrefabAsset(root, mirrorPath);
            }
            PrefabUtility.UnloadPrefabContents(root);
        }

        public static void Generate10RoomDataAssets()
        {
            string dataDir = "Assets/_Game/Data/Rooms";
            if (!Directory.Exists(dataDir))
            {
                Directory.CreateDirectory(dataDir);
            }

            CreateOrUpdateRoomDataSO("RoomData_Foyer", "Foyer", RoomType.Foyer, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Foyer.prefab",
                "Grand entrance foyer of the haunted mansion. Safe haven.",
                isSafe: true, isGun: false, isWine: false, isLib: false, isMirror: false, itemProb: 0f);

            CreateOrUpdateRoomDataSO("RoomData_Study", "Study", RoomType.Normal, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Conservatory.prefab",
                "Quiet study filled with antique desks and manuscripts.",
                isSafe: false, isGun: false, isWine: false, isLib: false, isMirror: false, itemProb: 0.2f);

            CreateOrUpdateRoomDataSO("RoomData_Armory", "Armory", RoomType.Item, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Armory.prefab",
                "An ancient rack of firearms. An Old Revolver rests here.",
                isSafe: false, isGun: true, isWine: false, isLib: false, isMirror: false, itemProb: 1.0f);

            CreateOrUpdateRoomDataSO("RoomData_Attic", "Attic", RoomType.Normal, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Attic.prefab",
                "Dusty attic under creaking gothic rafters.",
                isSafe: false, isGun: false, isWine: false, isLib: false, isMirror: false, itemProb: 0.3f);

            CreateOrUpdateRoomDataSO("RoomData_Crypt", "Crypt", RoomType.Item, ScenarioType.Ghost,
                "Assets/_Game/Prefabs/Rooms/Room_Crypt.prefab",
                "Chilling whispers echo from cold stone sarcophagi.",
                isSafe: false, isGun: false, isWine: false, isLib: false, isMirror: false, itemProb: 0.8f);

            CreateOrUpdateRoomDataSO("RoomData_Laboratory", "Laboratory", RoomType.Item, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Laboratory.prefab",
                "Alchemy lab containing swift Leather Shoes (+1 Speed).",
                isSafe: false, isGun: false, isWine: false, isLib: false, isMirror: false, itemProb: 1.0f);

            CreateOrUpdateRoomDataSO("RoomData_MirrorRoom", "Mirror Room", RoomType.Event, ScenarioType.Ghost,
                "Assets/_Game/Prefabs/Rooms/Room_MirrorRoom.prefab",
                "A hall of mirrors where dark spirits coalesce. Perform the ritual here.",
                isSafe: false, isGun: false, isWine: false, isLib: false, isMirror: true, itemProb: 0f);

            CreateOrUpdateRoomDataSO("RoomData_Library", "Library", RoomType.Normal, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Library.prefab",
                "Dusty tomes of occult lore line the shelves.",
                isSafe: false, isGun: false, isWine: false, isLib: true, isMirror: false, itemProb: 0.5f);

            CreateOrUpdateRoomDataSO("RoomData_Conservatory", "Conservatory", RoomType.Normal, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Conservatory.prefab",
                "Overgrown conservatory under shattered glass panes.",
                isSafe: false, isGun: false, isWine: false, isLib: false, isMirror: false, itemProb: 0.3f);

            CreateOrUpdateRoomDataSO("RoomData_WineCellar", "Wine Cellar", RoomType.Event, ScenarioType.Maniac,
                "Assets/_Game/Prefabs/Rooms/Room_WineCellar.prefab",
                "Dark damp cellar with an ominous massive iron chandelier overhead.",
                isSafe: false, isGun: false, isWine: true, isLib: false, isMirror: false, itemProb: 0f);
        }

        private static void CreateOrUpdateRoomDataSO(string assetName, string roomName, RoomType type, ScenarioType affinity,
            string prefabPath, string desc, bool isSafe, bool isGun, bool isWine, bool isLib, bool isMirror, float itemProb)
        {
            string path = $"Assets/_Game/Data/Rooms/{assetName}.asset";
            RoomDataSO asset = AssetDatabase.LoadAssetAtPath<RoomDataSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<RoomDataSO>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.roomName = roomName;
            asset.roomType = type;
            asset.scenarioAffinity = affinity;
            asset.roomPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            asset.description = desc;
            asset.isSafeRoom = isSafe;
            asset.isGunRoom = isGun;
            asset.isWineCellar = isWine;
            asset.isLibrary = isLib;
            asset.isMirrorRoom = isMirror;
            asset.itemSpawnProbability = itemProb;

            EditorUtility.SetDirty(asset);
            Debug.Log($"[Week3IntegrationSetup] Created/Updated {path}");
        }
    }
}
#endif
