#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HauntedMansion.Editor
{
    public static class RoomPropSetupUtility
    {
        private const string ArmoryPath = "Assets/_Game/Prefabs/Rooms/Room_Armory.prefab";
        private const string AtticPath = "Assets/_Game/Prefabs/Rooms/Room_Attic.prefab";
        private const string ConservatoryPath = "Assets/_Game/Prefabs/Rooms/Room_Conservatory.prefab";
        private const string CryptPath = "Assets/_Game/Prefabs/Rooms/Room_Crypt.prefab";
        private const string LabPath = "Assets/_Game/Prefabs/Rooms/Room_Laboratory.prefab";
        private const string MirrorPath = "Assets/_Game/Prefabs/Rooms/Room_MirrorRoom.prefab";
        private const string LibraryPath = "Assets/_Game/Prefabs/Rooms/Room_Library.prefab";
        private const string WineCellarPath = "Assets/_Game/Prefabs/Rooms/Room_WineCellar.prefab";
        private const string KitchenPath = "Assets/_Game/Prefabs/Rooms/Room_Kitchen.prefab";

        private const string TablePrefabPath = "Assets/_Game/Prefabs/Props/BanquetTable.prefab";
        private const string ShelfPrefabPath = "Assets/_Game/Prefabs/Props/Bookshelf.prefab";
        private const string BarrelsPrefabPath = "Assets/_Game/Prefabs/Props/DoubleWineBarrels.prefab";

        [MenuItem("Tools/Haunted Mansion/Setup Week 2 Room Props")]
        public static void SetupAllRoomProps()
        {
            Debug.Log("[RoomPropSetupUtility] Starting Week 2 Room & Prop configuration...");

            // 1. Ensure Props prefabs have UprightPropVisual on visual children
            SetupPropVisuals(TablePrefabPath);
            SetupPropVisuals(ShelfPrefabPath);
            SetupPropVisuals(BarrelsPrefabPath);

            // 2. Load Props prefab assets for instantiation
            GameObject tablePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TablePrefabPath);
            GameObject shelfPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ShelfPrefabPath);
            GameObject barrelsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BarrelsPrefabPath);

            if (tablePrefab == null || shelfPrefab == null || barrelsPrefab == null)
            {
                Debug.LogError("[RoomPropSetupUtility] Failed to load one or more Prop prefabs!");
                return;
            }

            // 3. Configure rooms with corner kiting props ensuring >= 2.5m clearance to all 4 door markers and open cross corridors
            // Corner positions: NW (-3.5, 3.5), NE (3.5, 3.5), SW (-3.5, -3.5), SE (3.5, -3.5)
            // Armory: NW (-3.5, 3.5), NE (3.5, 3.5), SE (3.5, -3.5)
            ConfigureRoom(ArmoryPath, tablePrefab, shelfPrefab, barrelsPrefab,
                new Vector3(-3.5f, 3.5f, 0f),    // Table NW
                new Vector3(3.5f, 3.5f, 0f),     // Shelf NE
                new Vector3(3.5f, -3.5f, 0f));   // Barrels SE

            // Attic: NW (-3.5, 3.5), SW (-3.5, -3.5), NE (3.5, 3.5)
            ConfigureRoom(AtticPath, tablePrefab, shelfPrefab, barrelsPrefab,
                new Vector3(-3.5f, 3.5f, 0f),    // Table NW
                new Vector3(-3.5f, -3.5f, 0f),   // Shelf SW
                new Vector3(3.5f, 3.5f, 0f));    // Barrels NE

            // Conservatory: NE (3.5, 3.5), NW (-3.5, 3.5), SE (3.5, -3.5)
            ConfigureRoom(ConservatoryPath, tablePrefab, shelfPrefab, barrelsPrefab,
                new Vector3(3.5f, 3.5f, 0f),     // Table NE
                new Vector3(-3.5f, 3.5f, 0f),    // Shelf NW
                new Vector3(3.5f, -3.5f, 0f));   // Barrels SE

            // Crypt: SE (3.5, -3.5), SW (-3.5, -3.5), NE (3.5, 3.5)
            ConfigureRoom(CryptPath, tablePrefab, shelfPrefab, barrelsPrefab,
                new Vector3(3.5f, -3.5f, 0f),    // Table SE
                new Vector3(-3.5f, -3.5f, 0f),   // Shelf SW
                new Vector3(3.5f, 3.5f, 0f));    // Barrels NE

            // Laboratory: SW (-3.5, -3.5), NW (-3.5, 3.5), NE (3.5, 3.5)
            ConfigureRoom(LabPath, tablePrefab, shelfPrefab, barrelsPrefab,
                new Vector3(-3.5f, -3.5f, 0f),   // Table SW
                new Vector3(-3.5f, 3.5f, 0f),    // Shelf NW
                new Vector3(3.5f, 3.5f, 0f));    // Barrels NE

            // MirrorRoom: NW (-3.5, 3.5), SW (-3.5, -3.5), SE (3.5, -3.5)
            ConfigureRoom(MirrorPath, tablePrefab, shelfPrefab, barrelsPrefab,
                new Vector3(-3.5f, 3.5f, 0f),    // Table NW
                new Vector3(-3.5f, -3.5f, 0f),   // Shelf SW
                new Vector3(3.5f, -3.5f, 0f));   // Barrels SE

            // Library: NW (-3.5, 3.5), NE (3.5, 3.5), SE (3.5, -3.5)
            ConfigureRoom(LibraryPath, tablePrefab, shelfPrefab, barrelsPrefab,
                new Vector3(-3.5f, 3.5f, 0f),    // Table NW
                new Vector3(3.5f, 3.5f, 0f),     // Shelf NE
                new Vector3(3.5f, -3.5f, 0f));   // Barrels SE

            // WineCellar: NW (-3.5, 3.5), SW (-3.5, -3.5), NE (3.5, 3.5) (clear of lever at 3,0)
            ConfigureRoom(WineCellarPath, tablePrefab, shelfPrefab, barrelsPrefab,
                new Vector3(-3.5f, 3.5f, 0f),    // Table NW
                new Vector3(-3.5f, -3.5f, 0f),   // Shelf SW
                new Vector3(3.5f, 3.5f, 0f));    // Barrels NE

            // Kitchen: NW (-3.5, 3.5), NE (3.5, 3.5), SE (3.5, -3.5)
            ConfigureRoom(KitchenPath, tablePrefab, shelfPrefab, barrelsPrefab,
                new Vector3(-3.5f, 3.5f, 0f),    // Table NW
                new Vector3(3.5f, 3.5f, 0f),     // Shelf NE
                new Vector3(3.5f, -3.5f, 0f));   // Barrels SE

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[RoomPropSetupUtility] All room prefabs successfully configured with props and upright visuals!");
        }

        private static void SetupPropVisuals(string prefabPath)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null)
            {
                Debug.LogError($"[RoomPropSetupUtility] Could not load prop prefab: {prefabPath}");
                return;
            }

            SpriteRenderer[] srs = root.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (var sr in srs)
            {
                if (sr.GetComponent<UprightPropVisual>() == null)
                {
                    sr.gameObject.AddComponent<UprightPropVisual>();
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static void ConfigureRoom(string roomPath, GameObject tablePrefab, GameObject shelfPrefab, GameObject barrelsPrefab,
            Vector3 tablePos, Vector3 shelfPos, Vector3 barrelsPos)
        {
            GameObject roomRoot = PrefabUtility.LoadPrefabContents(roomPath);
            if (roomRoot == null)
            {
                Debug.LogError($"[RoomPropSetupUtility] Could not load room prefab: {roomPath}");
                return;
            }

            // Find or create Props container
            Transform propsRoot = roomRoot.transform.Find("Props");
            if (propsRoot == null)
            {
                GameObject pObj = new GameObject("Props");
                propsRoot = pObj.transform;
                propsRoot.SetParent(roomRoot.transform, false);
                propsRoot.localPosition = Vector3.zero;
                propsRoot.localRotation = Quaternion.identity;
                propsRoot.localScale = Vector3.one;
            }

            // Remove any legacy children under Props
            while (propsRoot.childCount > 0)
            {
                Object.DestroyImmediate(propsRoot.GetChild(0).gameObject);
            }

            // Also remove any direct prop instances on roomRoot
            for (int i = roomRoot.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = roomRoot.transform.GetChild(i);
                if (child.name.Contains("BanquetTable") || child.name.Contains("Bookshelf") || child.name.Contains("DoubleWineBarrels"))
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }

            // Instantiate props under Props
            GameObject t = (GameObject)PrefabUtility.InstantiatePrefab(tablePrefab, propsRoot);
            t.transform.localPosition = tablePos;
            t.transform.localRotation = Quaternion.identity;
            t.transform.localScale = Vector3.one;

            GameObject s = (GameObject)PrefabUtility.InstantiatePrefab(shelfPrefab, propsRoot);
            s.transform.localPosition = shelfPos;
            s.transform.localRotation = Quaternion.identity;
            s.transform.localScale = Vector3.one;

            GameObject b = (GameObject)PrefabUtility.InstantiatePrefab(barrelsPrefab, propsRoot);
            b.transform.localPosition = barrelsPos;
            b.transform.localRotation = Quaternion.identity;
            b.transform.localScale = Vector3.one;

            // Clean any duplicate tiles on Tilemap_Props so only GameObject props exist
            UnityEngine.Tilemaps.Tilemap[] tilemaps = roomRoot.GetComponentsInChildren<UnityEngine.Tilemaps.Tilemap>(true);
            foreach (var tm in tilemaps)
            {
                if (tm != null && tm.name.Equals("Tilemap_Props", System.StringComparison.OrdinalIgnoreCase))
                {
                    tm.ClearAllTiles();
                }
            }

            PrefabUtility.SaveAsPrefabAsset(roomRoot, roomPath);
            PrefabUtility.UnloadPrefabContents(roomRoot);
            Debug.Log($"[RoomPropSetupUtility] Configured props for {Path.GetFileName(roomPath)}");
        }
    }
}
#endif
