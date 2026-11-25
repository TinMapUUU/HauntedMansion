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
            "Assets/_Game/Prefabs/Rooms/Room_Study.prefab",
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

        [MenuItem("Tools/Haunted Mansion/Execute All Vietnamese Overhaul Setup")]
        public static void ExecuteAllOverhaulSetup()
        {
            GothicFontAssetGenerator.GenerateGothicFontAsset();
            ExecuteIntegrationSetup();
            LightingSetupUtility.SetupWeek3ArtAndLighting();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Week3IntegrationSetup] ALL Vietnamese Overhaul setup COMPLETED!");
        }

        [MenuItem("Tools/Haunted Mansion/Execute Week 3 Integration Setup")]
        public static void ExecuteIntegrationSetup()
        {
            Debug.Log("[Week3IntegrationSetup] Starting integration setup (11 Rooms + Lighting + Storytelling)...");

            // 1. Apply upgraded themed walls, floors, baked prop Light2Ds, packs, and 11 bespoke rooms
            RoomGraphicsUpgradeUtility.UpgradeAllRoomGraphics();

            // 2. Clean duplicate props on Tilemap_Props in all room prefabs
            CleanDuplicatePropsOnTilemaps();

            // 3. Attach MirrorRoomRitual to Room_MirrorRoom.prefab
            SetupMirrorRoomRitual();

            // 4. Generate all 11 RoomDataSO assets with evocative Gothic lore descriptions
            Generate11RoomDataAssets();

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

        public static void Generate10RoomDataAssets() => Generate11RoomDataAssets();

        public static void Generate11RoomDataAssets()
        {
            string dataDir = "Assets/_Game/Data/Rooms";
            if (!Directory.Exists(dataDir))
            {
                Directory.CreateDirectory(dataDir);
            }

            CreateOrUpdateRoomDataSO("RoomData_Foyer", "Foyer", RoomType.Foyer, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Foyer.prefab",
                "Chiếc đồng hồ quả lắc dừng lại lúc 11:47 đêm — ánh lửa lò sưởi giữ ấm nơi ngưỡng cửa trước cơn bão.",
                isSafe: true, isGun: false, isWine: false, isLib: false, isMirror: false, itemProb: 0f);

            CreateOrUpdateRoomDataSO("RoomData_Study", "Study", RoomType.Normal, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Study.prefab",
                "Những sợi chỉ đỏ nối ảnh các điều tra viên mất tích trên bảng ghim bên cạnh chiếc két sắt khóa kín.",
                isSafe: false, isGun: false, isWine: false, isLib: false, isMirror: false, itemProb: 0.2f);

            CreateOrUpdateRoomDataSO("RoomData_Library", "Library", RoomType.Normal, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Library.prefab",
                "Ánh trăng lạnh rọi qua những giá sách cao vút nơi hồn ma vị quản thư vẫn lật giở các trang cổ thư cấm.",
                isSafe: false, isGun: false, isWine: false, isLib: true, isMirror: false, itemProb: 0.5f);

            CreateOrUpdateRoomDataSO("RoomData_Kitchen", "Kitchen", RoomType.Normal, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Kitchen.prefab",
                "Than hồng vẫn cháy rực trong bếp gang dù bữa tiệc nửa đêm đã bị bỏ dở trong hỗn loạn.",
                isSafe: false, isGun: false, isWine: false, isLib: false, isMirror: false, itemProb: 0.2f);

            CreateOrUpdateRoomDataSO("RoomData_Conservatory", "Conservatory", RoomType.Normal, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Conservatory.prefab",
                "Những tấm kính vỡ để mưa bão nuôi lớn bụi gai đen và hoa đỏ độc quanh đài phun nước phủ rêu.",
                isSafe: false, isGun: false, isWine: false, isLib: false, isMirror: false, itemProb: 0.3f);

            CreateOrUpdateRoomDataSO("RoomData_Attic", "Attic", RoomType.Item, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Attic.prefab",
                "Dưới những xà gỗ mục và hòm đồ bỏ quên có giấu một chiếc áo giáp chống đạn gia cố.",
                isSafe: false, isGun: false, isWine: false, isLib: false, isMirror: false, itemProb: 1.0f);

            CreateOrUpdateRoomDataSO("RoomData_Armory", "Armory", RoomType.Item, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Armory.prefab",
                "Ánh lửa lò than phản chiếu trên thanh kiếm gỉ và tủ súng cổ cất giữ khẩu súng lục bạc.",
                isSafe: false, isGun: true, isWine: false, isLib: false, isMirror: false, itemProb: 1.0f);

            CreateOrUpdateRoomDataSO("RoomData_WineCellar", "Wine Cellar", RoomType.Event, ScenarioType.Maniac,
                "Assets/_Game/Prefabs/Rooms/Room_WineCellar.prefab",
                "Những thùng rượu ẩm mốc bốc mùi rượu chua dưới chiếc đèn chùm sắt khổng lồ treo bằng sợi cáp sờn.",
                isSafe: false, isGun: false, isWine: true, isLib: false, isMirror: false, itemProb: 0f);

            CreateOrUpdateRoomDataSO("RoomData_Laboratory", "Laboratory", RoomType.Item, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Laboratory.prefab",
                "Bình chưng cất sủi bọt xanh bên cạnh tinh thể tím — nhà giả kim đã bỏ lại đôi giày da nhẹ.",
                isSafe: false, isGun: false, isWine: false, isLib: false, isMirror: false, itemProb: 1.0f);

            CreateOrUpdateRoomDataSO("RoomData_Crypt", "Crypt", RoomType.Event, ScenarioType.Ghost,
                "Assets/_Game/Prefabs/Rooms/Room_Crypt.prefab",
                "Ánh đuốc chập chờn soi rọi những bia mộ cổ và chiếc quan tài đá bị cào xước từ bên trong.",
                isSafe: false, isGun: false, isWine: false, isLib: false, isMirror: false, itemProb: 0.8f);

            CreateOrUpdateRoomDataSO("RoomData_MirrorRoom", "Mirror Room", RoomType.Event, ScenarioType.Ghost,
                "Assets/_Game/Prefabs/Rooms/Room_MirrorRoom.prefab",
                "Những tấm gương hư không phản chiếu bầu trời sao quanh tượng Lich cổ — mang 3 vật phẩm tới đây để mở khe phong ấn.",
                isSafe: false, isGun: false, isWine: false, isLib: false, isMirror: true, itemProb: 0f);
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
