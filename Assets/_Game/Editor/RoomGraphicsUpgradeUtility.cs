#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace HauntedMansion.Editor
{
    /// <summary>
    /// End-to-end Editor pipeline for importing the new room art assets (PPU=32, Point, Uncompressed),
    /// generating Floor & Wall Tile assets, creating all 11 WallThemeSO ScriptableObjects,
    /// building prop prefabs (all 13 approved hero props + valid existing props + curated extracted props),
    /// and upgrading all 10 bespoke Haunted Mansion room prefabs with Strategy A World-Oriented Wall Reskinning,
    /// themed floors, and room-appropriate stationary upright props.
    /// </summary>
    public static class RoomGraphicsUpgradeUtility
    {
        private const int PropsLayer = 8;
        private const string SpriteLitDefaultGuid = "a97c105638bdf8b4a8650670310a4cd3";

        private const string ImportedPropsArtDir = "Assets/_Game/Art/Props/Imported";
        private const string ExtractedPropsArtDir = "Assets/_Game/Art/Props/Extracted";
        private const string LegacyPropsArtDir = "Assets/_Game/Art/Props";
        private const string FloorsArtDir = "Assets/_Game/Art/Themes/Floors";
        private const string WallsArtDir = "Assets/_Game/Art/Themes/Walls";

        private const string FloorTilesDir = "Assets/_Game/Tiles/Themes/Floors";
        private const string WallTilesDir = "Assets/_Game/Tiles/Themes/Walls";
        private const string WallThemesDataDir = "Assets/_Game/Data/WallThemes";
        private const string PropsPrefabsDir = "Assets/_Game/Prefabs/Props";
        private const string RoomsPrefabsDir = "Assets/_Game/Prefabs/Rooms";

        private const string LibraryCarpetTilePath = "Assets/_Game/Art/Tiles/Tile_Carpet_Library.asset";
        private const string WineCarpetTilePath = "Assets/_Game/Art/Tiles/Tile_Carpet_Floor_Wine.asset";
        private const string DoubleWineBarrelsPrefabPath = "Assets/_Game/Prefabs/Props/DoubleWineBarrels.prefab";

        private struct PropSpec
        {
            public string prefabName;
            public string spritePath;
            public float visualScale;
            public bool hasCollider;
            public Vector2 colliderSize;
            public Vector2 colliderOffset;
            public string sortingLayerName;
            public int sortingOrder;

            public static PropSpec Solid(string name, string spritePath, float scale, float colW, float colH, float colOffsetY = -0.2f)
            {
                return new PropSpec
                {
                    prefabName = name,
                    spritePath = spritePath,
                    visualScale = scale,
                    hasCollider = true,
                    colliderSize = new Vector2(colW, colH),
                    colliderOffset = new Vector2(0f, colOffsetY),
                    sortingLayerName = "Props",
                    sortingOrder = 0
                };
            }

            public static PropSpec NonBlocking(string name, string spritePath, float scale, string sortingLayer, int sortingOrder)
            {
                return new PropSpec
                {
                    prefabName = name,
                    spritePath = spritePath,
                    visualScale = scale,
                    hasCollider = false,
                    colliderSize = Vector2.zero,
                    colliderOffset = Vector2.zero,
                    sortingLayerName = sortingLayer,
                    sortingOrder = sortingOrder
                };
            }
        }

        private struct PropPlacement
        {
            public string prefabPath;
            public Vector3 localPosition;

            public PropPlacement(string prefabPath, float x, float y)
            {
                this.prefabPath = prefabPath;
                this.localPosition = new Vector3(x, y, 0f);
            }
        }

        private static readonly string[] WallThemeNames = new[]
        {
            "WallTheme_Armory",
            "WallTheme_Conservatory",
            "WallTheme_Crypt",
            "WallTheme_Foyer",
            "WallTheme_Kitchen",
            "WallTheme_Laboratory",
            "WallTheme_Library",
            "WallTheme_MirrorRoom",
            "WallTheme_Study",
            "WallTheme_Vault",
            "WallTheme_WineCellar"
        };

        private static readonly string[] WallDirections = new[]
        {
            "N", "S", "E", "W", "NW", "NE", "SW", "SE"
        };

        [MenuItem("Tools/Haunted Mansion/Upgrade Room Graphics (Import + Themes + Props)")]
        public static void UpgradeAllRoomGraphics()
        {
            Debug.Log("[RoomGraphicsUpgradeUtility] Starting Room Graphics Upgrade pipeline...");

            // Ensure newly added PNG files on disk are registered in AssetDatabase before configuring importers.
            AssetDatabase.Refresh();

            // 1. Configure pixel-art import settings (PPU=32, Point, Uncompressed, FullRect, Center pivot).
            ConfigureArtImportSettings();

            // 2. Generate Floor Tile assets (13 floor themes).
            GenerateFloorTileAssets();

            // 3. Generate Wall Tile assets (11 themes x 8 directions) and 11 WallThemeSO assets.
            GenerateWallThemesAndTiles();

            // 4. Generate/update Prop prefabs (13 approved hero props + valid existing props + curated extracted props).
            GeneratePropPrefabs();

            // 5. Apply distinct WallThemeSO (Strategy A), themed Floor tiles, and themed Props to all 10 bespoke rooms.
            UpgradeAllBespokeRooms();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[RoomGraphicsUpgradeUtility] Room Graphics Upgrade pipeline COMPLETED successfully!");
        }

        public static void ConfigureArtImportSettings()
        {
            string[] folders = new[]
            {
                ImportedPropsArtDir,
                ExtractedPropsArtDir,
                FloorsArtDir,
                WallsArtDir
            };

            int reimportedCount = 0;
            foreach (string folder in folders)
            {
                if (!Directory.Exists(folder))
                    continue;

                string[] pngFiles = Directory.GetFiles(folder, "*.png", SearchOption.AllDirectories);
                foreach (string rawPath in pngFiles)
                {
                    string assetPath = rawPath.Replace("\\", "/");
                    if (ConfigureSingleSpriteImporter(assetPath))
                        reimportedCount++;
                }
            }

            // Ensure valid existing legacy prop sprites we keep are also clean PPU=32 Point Uncompressed.
            if (ConfigureSingleSpriteImporter($"{LegacyPropsArtDir}/Prop_CastIronStove_Front.png")) reimportedCount++;
            if (ConfigureSingleSpriteImporter($"{LegacyPropsArtDir}/Prop_Cabinet_Front.png")) reimportedCount++;

            if (reimportedCount > 0)
            {
                Debug.Log($"[RoomGraphicsUpgradeUtility] Configured and reimported {reimportedCount} sprite textures (PPU=32, Point, Uncompressed).");
            }
        }

        private static bool ConfigureSingleSpriteImporter(string assetPath)
        {
            if (!File.Exists(assetPath))
                return false;

            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (ti == null)
                    return false;
            }

            bool changed = false;
            if (ti.textureType != TextureImporterType.Sprite)
            {
                ti.textureType = TextureImporterType.Sprite;
                changed = true;
            }
            if (ti.spriteImportMode != SpriteImportMode.Single)
            {
                ti.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }
            if (!Mathf.Approximately(ti.spritePixelsPerUnit, 32f))
            {
                ti.spritePixelsPerUnit = 32f;
                changed = true;
            }
            if (ti.filterMode != FilterMode.Point)
            {
                ti.filterMode = FilterMode.Point;
                changed = true;
            }
            if (ti.textureCompression != TextureImporterCompression.Uncompressed)
            {
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                changed = true;
            }
            if (ti.mipmapEnabled)
            {
                ti.mipmapEnabled = false;
                changed = true;
            }

            TextureImporterSettings settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            if (settings.spriteMeshType != SpriteMeshType.FullRect)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                changed = true;
            }
            if (settings.spriteAlignment != (int)SpriteAlignment.Center || settings.spritePivot != new Vector2(0.5f, 0.5f))
            {
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spritePivot = new Vector2(0.5f, 0.5f);
                changed = true;
            }

            if (changed)
            {
                ti.SetTextureSettings(settings);
                ti.SaveAndReimport();
            }

            return changed;
        }

        public static void GenerateFloorTileAssets()
        {
            EnsureFolder(FloorTilesDir);
            if (!Directory.Exists(FloorsArtDir))
                return;

            string[] pngs = Directory.GetFiles(FloorsArtDir, "*.png", SearchOption.TopDirectoryOnly);
            foreach (string rawPath in pngs)
            {
                string pngPath = rawPath.Replace("\\", "/");
                string name = Path.GetFileNameWithoutExtension(pngPath);
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
                if (sprite == null)
                {
                    Debug.LogWarning($"[RoomGraphicsUpgradeUtility] Missing Sprite at {pngPath}");
                    continue;
                }

                string tilePath = $"{FloorTilesDir}/{name}.asset";
                CreateOrUpdateTileAsset(tilePath, sprite, Tile.ColliderType.None);
            }
        }

        public static void GenerateWallThemesAndTiles()
        {
            EnsureFolder(WallTilesDir);
            EnsureFolder(WallThemesDataDir);

            foreach (string themeName in WallThemeNames)
            {
                string artFolder = $"{WallsArtDir}/{themeName}";
                if (!Directory.Exists(artFolder))
                {
                    Debug.LogWarning($"[RoomGraphicsUpgradeUtility] Missing wall theme folder: {artFolder}");
                    continue;
                }

                string tileFolder = $"{WallTilesDir}/{themeName}";
                EnsureFolder(tileFolder);

                Dictionary<string, Tile> dirTiles = new Dictionary<string, Tile>();
                foreach (string dir in WallDirections)
                {
                    string pngPath = $"{artFolder}/{themeName}_{dir}.png";
                    Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
                    if (sprite == null)
                    {
                        Debug.LogWarning($"[RoomGraphicsUpgradeUtility] Missing wall sprite: {pngPath}");
                        continue;
                    }

                    string tilePath = $"{tileFolder}/{themeName}_{dir}.asset";
                    Tile tile = CreateOrUpdateTileAsset(tilePath, sprite, Tile.ColliderType.Grid);
                    dirTiles[dir] = tile;
                }

                string soPath = $"{WallThemesDataDir}/{themeName}.asset";
                WallThemeSO themeSO = AssetDatabase.LoadAssetAtPath<WallThemeSO>(soPath);
                if (themeSO == null)
                {
                    themeSO = ScriptableObject.CreateInstance<WallThemeSO>();
                    AssetDatabase.CreateAsset(themeSO, soPath);
                }

                dirTiles.TryGetValue("N", out Tile n);
                dirTiles.TryGetValue("S", out Tile s);
                dirTiles.TryGetValue("E", out Tile e);
                dirTiles.TryGetValue("W", out Tile w);
                dirTiles.TryGetValue("NW", out Tile nw);
                dirTiles.TryGetValue("NE", out Tile ne);
                dirTiles.TryGetValue("SW", out Tile sw);
                dirTiles.TryGetValue("SE", out Tile se);

                themeSO.northWall = n;
                themeSO.southWall = s;
                themeSO.eastWall = e;
                themeSO.westWall = w;
                themeSO.northWestCorner = nw;
                themeSO.northEastCorner = ne;
                themeSO.southWestCorner = sw;
                themeSO.southEastCorner = se;

                EditorUtility.SetDirty(themeSO);
            }
        }

        private static Tile CreateOrUpdateTileAsset(string tilePath, Sprite sprite, Tile.ColliderType colliderType)
        {
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, tilePath);
            }

            tile.sprite = sprite;
            tile.color = Color.white;
            tile.transform = Matrix4x4.identity;
            tile.flags = TileFlags.LockColor; // Keep LockTransform OFF so WorldOrientedWallReskin can counter-rotate tiles.
            tile.colliderType = colliderType;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        public static void GeneratePropPrefabs()
        {
            EnsureFolder(PropsPrefabsDir);
            Material litMaterial = ResolveSpriteLitMaterial();

            PropSpec[] specs = new[]
            {
                // --- 13 Approved Hero Props (Assets/_Game/Art/Props/Imported/) ---
                PropSpec.Solid("Prop_Grandfather_Clock", $"{ImportedPropsArtDir}/Prop_Grandfather_Clock.png", 1.0f, 0.9f, 1.3f, -0.30f),
                PropSpec.Solid("Prop_Stone_Fireplace", $"{ImportedPropsArtDir}/Prop_Stone_Fireplace.png", 1.0f, 2.2f, 1.3f, -0.25f),
                PropSpec.Solid("Prop_Gun_Cabinet_1920s", $"{ImportedPropsArtDir}/Prop_Gun_Cabinet_1920s.png", 1.0f, 2.2f, 1.3f, -0.25f),
                PropSpec.Solid("Prop_Vault_SafeDoor", $"{ImportedPropsArtDir}/Prop_Vault_SafeDoor.png", 1.0f, 1.8f, 1.4f, -0.20f),
                PropSpec.Solid("Prop_Brick_Planter", $"{ImportedPropsArtDir}/Prop_Brick_Planter.png", 1.0f, 2.2f, 1.2f, -0.10f),
                PropSpec.NonBlocking("Decal_Shattered_Glass", $"{ImportedPropsArtDir}/Decal_Shattered_Glass.png", 1.0f, "Floor", 1),
                PropSpec.Solid("Prop_Detective_Corkboard", $"{ImportedPropsArtDir}/Prop_Detective_Corkboard.png", 1.0f, 1.8f, 1.4f, -0.20f),
                PropSpec.Solid("Prop_Stone_Sarcophagus", $"{ImportedPropsArtDir}/Prop_Stone_Sarcophagus.png", 1.0f, 2.2f, 1.2f, -0.10f),
                PropSpec.Solid("Prop_Kitchen_Counter", $"{ImportedPropsArtDir}/Prop_Kitchen_Counter.png", 0.90f, 2.4f, 1.3f, -0.20f),
                PropSpec.Solid("Prop_Alchemy_Table", $"{ImportedPropsArtDir}/Prop_Alchemy_Table.png", 0.90f, 2.4f, 1.3f, -0.20f),
                PropSpec.Solid("Prop_Bubbling_Alembic", $"{ImportedPropsArtDir}/Prop_Bubbling_Alembic.png", 1.0f, 1.3f, 1.3f, -0.25f),
                PropSpec.Solid("Prop_Haunted_Mirror", $"{ImportedPropsArtDir}/Prop_Haunted_Mirror.png", 0.95f, 1.3f, 1.4f, -0.35f),
                PropSpec.NonBlocking("Prop_WroughtIron_Chandelier", $"{ImportedPropsArtDir}/Prop_WroughtIron_Chandelier.png", 0.90f, "Foreground", 5),

                // --- Valid Existing Props ---
                PropSpec.Solid("Prop_CastIronStove", $"{LegacyPropsArtDir}/Prop_CastIronStove_Front.png", 1.0f, 1.8f, 1.3f, -0.20f),
                PropSpec.Solid("Prop_Cabinet", $"{LegacyPropsArtDir}/Prop_Cabinet_Front.png", 1.0f, 1.8f, 1.3f, -0.20f),

                // --- Curated Extracted Pack Props (Assets/_Game/Art/Props/Extracted/) ---
                PropSpec.Solid("Prop_Foyer_Desk", $"{ExtractedPropsArtDir}/Prop_Foyer_Desk.png", 0.65f, 2.3f, 1.1f, -0.10f),
                PropSpec.Solid("Prop_Flower_Vase", $"{ExtractedPropsArtDir}/Prop_Flower_Vase.png", 0.65f, 1.0f, 1.1f, -0.25f),
                PropSpec.Solid("Prop_Weapon_Rack", $"{ExtractedPropsArtDir}/Prop_Weapon_Rack.png", 0.70f, 1.8f, 1.3f, -0.25f),
                PropSpec.Solid("Prop_Armor_Stand", $"{ExtractedPropsArtDir}/Prop_Armor_Stand.png", 0.65f, 1.2f, 1.2f, -0.25f),
                PropSpec.Solid("Prop_Training_Dummy", $"{ExtractedPropsArtDir}/Prop_Training_Dummy.png", 1.0f, 1.1f, 1.2f, -0.20f),
                PropSpec.Solid("Prop_Iron_Chest", $"{ExtractedPropsArtDir}/Prop_Iron_Chest.png", 0.85f, 1.5f, 1.2f, -0.15f),
                PropSpec.Solid("Prop_Crates_Sacks", $"{ExtractedPropsArtDir}/Prop_Crates_Sacks.png", 0.70f, 1.3f, 1.3f, -0.25f),
                PropSpec.Solid("Prop_Wood_Ladder", $"{ExtractedPropsArtDir}/Prop_Wood_Ladder.png", 0.75f, 0.8f, 1.5f, -0.20f),
                PropSpec.Solid("Prop_Study_Desk", $"{ExtractedPropsArtDir}/Prop_Study_Desk.png", 0.65f, 2.3f, 1.1f, -0.10f),
                PropSpec.Solid("Prop_Gargoyle_Statue", $"{ExtractedPropsArtDir}/Prop_Gargoyle_Statue.png", 0.70f, 1.2f, 1.3f, -0.25f),
                PropSpec.Solid("Prop_Ruined_Pillar", $"{ExtractedPropsArtDir}/Prop_Ruined_Pillar.png", 1.0f, 1.5f, 1.2f, -0.10f),
                PropSpec.Solid("Prop_Grave_Cross", $"{ExtractedPropsArtDir}/Prop_Grave_Cross.png", 1.25f, 0.9f, 1.0f, -0.15f),
                PropSpec.Solid("Prop_Clean_Table", $"{ExtractedPropsArtDir}/Prop_Clean_Table.png", 0.80f, 2.2f, 1.2f, -0.15f),
                PropSpec.Solid("Prop_Cyan_Crystal", $"{ExtractedPropsArtDir}/Prop_Cyan_Crystal.png", 1.0f, 0.9f, 1.2f, -0.25f),
                PropSpec.Solid("Prop_Green_Flame_Shrine", $"{ExtractedPropsArtDir}/Prop_Green_Flame_Shrine.png", 1.0f, 1.1f, 1.3f, -0.25f),
                PropSpec.Solid("Prop_Bookshelf_Tall_A", $"{ExtractedPropsArtDir}/Prop_Bookshelf_Tall_A.png", 0.62f, 1.7f, 1.3f, -0.35f),
                PropSpec.Solid("Prop_Bookshelf_Tall_B", $"{ExtractedPropsArtDir}/Prop_Bookshelf_Tall_B.png", 0.62f, 1.7f, 1.3f, -0.35f),
                PropSpec.Solid("Prop_Wooden_Bench", $"{ExtractedPropsArtDir}/Prop_Wooden_Bench.png", 0.75f, 2.0f, 1.1f, -0.15f),
                PropSpec.Solid("Prop_Gothic_Portal", $"{ExtractedPropsArtDir}/Prop_Gothic_Portal.png", 0.75f, 1.8f, 1.3f, -0.25f),
                PropSpec.Solid("Prop_Candle_Cluster", $"{ExtractedPropsArtDir}/Prop_Candle_Cluster.png", 0.75f, 1.2f, 1.1f, -0.15f),
                PropSpec.Solid("Prop_Gothic_Banner", $"{ExtractedPropsArtDir}/Prop_Gothic_Banner.png", 0.70f, 1.1f, 1.2f, -0.25f),
                PropSpec.NonBlocking("Prop_Pentagram_Circle", $"{ExtractedPropsArtDir}/Prop_Pentagram_Circle.png", 0.80f, "Floor", 1),
                PropSpec.Solid("Prop_Dungeon_Barrels", $"{ExtractedPropsArtDir}/Prop_Dungeon_Barrels.png", 0.90f, 1.6f, 1.3f, -0.15f),
                PropSpec.Solid("Prop_Dungeon_Torch", $"{ExtractedPropsArtDir}/Prop_Dungeon_Torch.png", 0.70f, 1.0f, 1.2f, -0.25f),
                PropSpec.Solid("Prop_Trapdoor_Hatch", $"{ExtractedPropsArtDir}/Prop_Trapdoor_Hatch.png", 0.85f, 1.5f, 1.3f, -0.10f)
            };

            foreach (PropSpec spec in specs)
            {
                CreateOrUpdatePropPrefab(spec, litMaterial);
            }

            // Ensure DoubleWineBarrels.prefab keeps UprightPropVisual on its visual children.
            EnsureUprightOnExistingPrefab(DoubleWineBarrelsPrefabPath);
        }

        private static void CreateOrUpdatePropPrefab(PropSpec spec, Material litMaterial)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spec.spritePath);
            if (sprite == null)
            {
                Debug.LogWarning($"[RoomGraphicsUpgradeUtility] Could not load sprite for prop '{spec.prefabName}' at '{spec.spritePath}'.");
                return;
            }

            string prefabPath = $"{PropsPrefabsDir}/{spec.prefabName}.prefab";
            GameObject root = new GameObject(spec.prefabName);
            root.layer = PropsLayer;

            try
            {
                if (spec.hasCollider)
                {
                    BoxCollider2D col = root.AddComponent<BoxCollider2D>();
                    col.isTrigger = false;
                    col.size = spec.colliderSize;
                    col.offset = spec.colliderOffset;
                }

                GameObject visual = new GameObject("Visual");
                visual.layer = PropsLayer;
                visual.transform.SetParent(root.transform, false);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = new Vector3(spec.visualScale, spec.visualScale, 1f);

                SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = Color.white;
                sr.sortingLayerName = spec.sortingLayerName;
                sr.sortingOrder = spec.sortingOrder;
                if (litMaterial != null)
                {
                    sr.sharedMaterial = litMaterial;
                }

                UprightPropVisual upright = visual.AddComponent<UprightPropVisual>();
                upright.LockWorldUpright = true;

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void EnsureUprightOnExistingPrefab(string prefabPath)
        {
            if (!File.Exists(prefabPath))
                return;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null)
                return;

            try
            {
                SpriteRenderer[] srs = root.GetComponentsInChildren<SpriteRenderer>(true);
                foreach (SpriteRenderer sr in srs)
                {
                    if (sr.GetComponent<UprightPropVisual>() == null)
                    {
                        sr.gameObject.AddComponent<UprightPropVisual>();
                    }
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        public static void UpgradeAllBespokeRooms()
        {
            // Load floor tiles
            TileBase floorFoyerMahogany = LoadFloorTile("Floor_Foyer_Mahogany");
            TileBase floorFoyerDiamond = LoadFloorTile("Floor_Foyer_Diamond");
            TileBase floorArmorySlate = LoadFloorTile("Floor_Armory_Slate");
            TileBase floorVaultSlab = LoadFloorTile("Floor_Vault_DungeonSlab");
            TileBase floorConservatoryFlagstone = LoadFloorTile("Floor_Conservatory_Flagstone");
            TileBase floorCryptCobble = LoadFloorTile("Floor_Crypt_DarkCobble");
            TileBase floorKitchenDiamond = LoadFloorTile("Floor_Kitchen_Diamond");
            TileBase floorLabBlueCobble = LoadFloorTile("Floor_Lab_BlueCobble");
            TileBase floorLibraryWalnut = LoadFloorTile("Floor_Library_Walnut");
            TileBase floorMirrorStarVoid = LoadFloorTile("Floor_MirrorRoom_StarVoid");
            TileBase floorWineDampStone = LoadFloorTile("Floor_WineCellar_DampStone");
            TileBase floorWineCracked = LoadFloorTile("Floor_WineCellar_Cracked");

            TileBase libraryCarpetTile = AssetDatabase.LoadAssetAtPath<TileBase>(LibraryCarpetTilePath);
            TileBase wineCarpetTile = AssetDatabase.LoadAssetAtPath<TileBase>(WineCarpetTilePath);

            // 1. Room_Foyer (Mahogany floor + Diamond central inlay + Grandfather Clock, Fireplace, Foyer Desk, Flower Vase, Overhead Chandelier)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Foyer.prefab",
                LoadWallTheme("WallTheme_Foyer"),
                (x, y) => (x >= -2 && x <= 1 && y >= -2 && y <= 1 && floorFoyerDiamond != null) ? floorFoyerDiamond : floorFoyerMahogany,
                new[]
                {
                    new PropPlacement(PropPath("Prop_Grandfather_Clock"), -3.8f, 3.6f),
                    new PropPlacement(PropPath("Prop_Stone_Fireplace"), 3.5f, 3.6f),
                    new PropPlacement(PropPath("Prop_Foyer_Desk"), -3.5f, -3.5f),
                    new PropPlacement(PropPath("Prop_Flower_Vase"), 3.8f, -3.5f),
                    new PropPlacement(PropPath("Prop_WroughtIron_Chandelier"), 0f, 2.5f)
                }
            );

            // 2. Room_Armory (Slate floor + Gun Cabinet 1920s, Weapon Rack, Armor Stand, Training Dummy)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Armory.prefab",
                LoadWallTheme("WallTheme_Armory"),
                (x, y) => floorArmorySlate,
                new[]
                {
                    new PropPlacement(PropPath("Prop_Gun_Cabinet_1920s"), -3.5f, 3.6f),
                    new PropPlacement(PropPath("Prop_Weapon_Rack"), 3.6f, 3.6f),
                    new PropPlacement(PropPath("Prop_Armor_Stand"), 3.6f, -3.5f),
                    new PropPlacement(PropPath("Prop_Training_Dummy"), -3.6f, -3.5f)
                }
            );

            // 3. Room_Attic (Vault/Attic: DungeonSlab floor + Vault SafeDoor, Iron Chest, Crates & Sacks, Wood Ladder)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Attic.prefab",
                LoadWallTheme("WallTheme_Vault"),
                (x, y) => floorVaultSlab,
                new[]
                {
                    new PropPlacement(PropPath("Prop_Vault_SafeDoor"), -3.6f, 3.6f),
                    new PropPlacement(PropPath("Prop_Iron_Chest"), 3.6f, 3.6f),
                    new PropPlacement(PropPath("Prop_Crates_Sacks"), -3.6f, -3.5f),
                    new PropPlacement(PropPath("Prop_Wood_Ladder"), 3.8f, -3.5f)
                }
            );

            // 4. Room_Conservatory (Conservatory/Study: Flagstone floor + Brick Planter, Detective Corkboard, Study Desk, Cabinet, Shattered Glass decal)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Conservatory.prefab",
                LoadWallTheme("WallTheme_Conservatory"),
                (x, y) => floorConservatoryFlagstone,
                new[]
                {
                    new PropPlacement(PropPath("Prop_Brick_Planter"), -3.5f, 3.6f),
                    new PropPlacement(PropPath("Prop_Detective_Corkboard"), 3.6f, 3.6f),
                    new PropPlacement(PropPath("Prop_Study_Desk"), 3.5f, -3.5f),
                    new PropPlacement(PropPath("Prop_Cabinet"), -3.6f, -3.5f),
                    new PropPlacement(PropPath("Decal_Shattered_Glass"), 1.5f, -1.2f)
                }
            );

            // 5. Room_Crypt (DarkCobble floor + Stone Sarcophagus, Gargoyle Statue, Ruined Pillar, Grave Cross; preserves Light_Crypt_Torch_Left/Right)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Crypt.prefab",
                LoadWallTheme("WallTheme_Crypt"),
                (x, y) => floorCryptCobble,
                new[]
                {
                    new PropPlacement(PropPath("Prop_Stone_Sarcophagus"), -3.5f, 3.6f),
                    new PropPlacement(PropPath("Prop_Gargoyle_Statue"), 3.6f, 3.6f),
                    new PropPlacement(PropPath("Prop_Ruined_Pillar"), -3.6f, -3.5f),
                    new PropPlacement(PropPath("Prop_Grave_Cross"), 3.6f, -3.5f)
                }
            );

            // 6. Room_Kitchen (Diamond floor + Kitchen Counter, valid existing CastIronStove, Clean Table, Crates & Sacks)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Kitchen.prefab",
                LoadWallTheme("WallTheme_Kitchen"),
                (x, y) => floorKitchenDiamond,
                new[]
                {
                    new PropPlacement(PropPath("Prop_Kitchen_Counter"), -3.5f, 3.6f),
                    new PropPlacement(PropPath("Prop_CastIronStove"), 3.6f, 3.6f),
                    new PropPlacement(PropPath("Prop_Clean_Table"), 3.5f, -3.5f),
                    new PropPlacement(PropPath("Prop_Crates_Sacks"), -3.6f, -3.5f)
                }
            );

            // 7. Room_Laboratory (BlueCobble floor + Alchemy Table, Bubbling Alembic, Cyan Crystal, Green Flame Shrine)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Laboratory.prefab",
                LoadWallTheme("WallTheme_Laboratory"),
                (x, y) => floorLabBlueCobble,
                new[]
                {
                    new PropPlacement(PropPath("Prop_Alchemy_Table"), -3.5f, 3.6f),
                    new PropPlacement(PropPath("Prop_Bubbling_Alembic"), 3.6f, 3.6f),
                    new PropPlacement(PropPath("Prop_Cyan_Crystal"), -3.6f, -3.5f),
                    new PropPlacement(PropPath("Prop_Green_Flame_Shrine"), 3.6f, -3.5f)
                }
            );

            // 8. Room_Library (Walnut floor + central Library Carpet rug preserving Week2_RoomLibrary_UsesLibraryCarpetTile + Tall Bookshelves, Cabinet, Wooden Bench; preserves Moonlight & LibraryBookcase_Trigger)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Library.prefab",
                LoadWallTheme("WallTheme_Library"),
                (x, y) => (x >= -3 && x <= 2 && y >= -3 && y <= 2 && libraryCarpetTile != null) ? libraryCarpetTile : floorLibraryWalnut,
                new[]
                {
                    new PropPlacement(PropPath("Prop_Bookshelf_Tall_A"), -3.6f, 3.8f),
                    new PropPlacement(PropPath("Prop_Bookshelf_Tall_B"), 3.6f, 3.8f),
                    new PropPlacement(PropPath("Prop_Cabinet"), 3.6f, -3.6f),
                    new PropPlacement(PropPath("Prop_Wooden_Bench"), -3.6f, -3.6f)
                }
            );

            // 9. Room_MirrorRoom (StarVoid floor + Haunted Mirror, Gothic Portal, Candle Cluster, Gothic Banner, Pentagram floor decal; preserves MirrorRoomRitual)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_MirrorRoom.prefab",
                LoadWallTheme("WallTheme_MirrorRoom"),
                (x, y) => floorMirrorStarVoid,
                new[]
                {
                    new PropPlacement(PropPath("Prop_Haunted_Mirror"), -3.6f, 3.6f),
                    new PropPlacement(PropPath("Prop_Gothic_Portal"), 3.6f, 3.6f),
                    new PropPlacement(PropPath("Prop_Candle_Cluster"), 3.6f, -3.5f),
                    new PropPlacement(PropPath("Prop_Gothic_Banner"), -3.6f, -3.5f),
                    new PropPlacement(PropPath("Prop_Pentagram_Circle"), 0f, 0f)
                }
            );

            // 10. Room_WineCellar (DampStone + Cracked accents + central Wine Carpet rug preserving Week2_RoomWineCellar_UsesWineCarpetTile + DoubleWineBarrels ONLY here, Dungeon Barrels, Dungeon Torch, Trapdoor Hatch; preserves ChandelierTrap & Lever at (3,0))
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_WineCellar.prefab",
                LoadWallTheme("WallTheme_WineCellar"),
                (x, y) =>
                {
                    if (x >= -2 && x <= 1 && y >= -2 && y <= 1 && wineCarpetTile != null)
                        return wineCarpetTile;
                    bool isCrackedSpot = ((x * 7 + y * 13) & 7) == 0;
                    return (isCrackedSpot && floorWineCracked != null) ? floorWineCracked : floorWineDampStone;
                },
                new[]
                {
                    new PropPlacement(DoubleWineBarrelsPrefabPath, -3.5f, 3.5f),
                    new PropPlacement(PropPath("Prop_Dungeon_Barrels"), -3.5f, -3.5f),
                    new PropPlacement(PropPath("Prop_Dungeon_Torch"), 3.6f, 3.6f),
                    new PropPlacement(PropPath("Prop_Trapdoor_Hatch"), 3.6f, -3.6f)
                }
            );
        }

        private static void UpgradeRoom(
            string roomPrefabPath,
            WallThemeSO wallTheme,
            Func<int, int, TileBase> floorTileSelector,
            PropPlacement[] placements)
        {
            if (!File.Exists(roomPrefabPath))
            {
                Debug.LogWarning($"[RoomGraphicsUpgradeUtility] Room prefab not found: {roomPrefabPath}");
                return;
            }

            GameObject roomRoot = PrefabUtility.LoadPrefabContents(roomPrefabPath);
            if (roomRoot == null)
            {
                Debug.LogError($"[RoomGraphicsUpgradeUtility] Failed to load prefab contents: {roomPrefabPath}");
                return;
            }

            try
            {
                Tilemap wallMap = null;
                Tilemap floorMap = null;
                Tilemap propsMap = null;

                foreach (Tilemap tm in roomRoot.GetComponentsInChildren<Tilemap>(true))
                {
                    if (tm == null) continue;
                    if (tm.name == "Tilemap_Walls") wallMap = tm;
                    else if (tm.name == "Tilemap_Floor") floorMap = tm;
                    else if (tm.name.Equals("Tilemap_Props", StringComparison.OrdinalIgnoreCase)) propsMap = tm;
                }

                // 1. Attach & configure Strategy A WorldOrientedWallReskin and bake rotationSteps = 0 onto Tilemap_Walls
                if (wallTheme != null && wallMap != null)
                {
                    WorldOrientedWallReskin wallReskin = roomRoot.GetComponent<WorldOrientedWallReskin>();
                    if (wallReskin == null)
                        wallReskin = roomRoot.AddComponent<WorldOrientedWallReskin>();

                    wallReskin.Configure(wallTheme, wallMap);
                    wallReskin.ApplyForRotationSteps(0);
                }

                // 2. Paint full 12x12 interior Tilemap_Floor ([-6..5] x [-6..5]) AND repaint any occupied doorway threshold cells
                if (floorMap != null && floorTileSelector != null)
                {
                    for (int y = -6; y <= 5; y++)
                    {
                        for (int x = -6; x <= 5; x++)
                        {
                            TileBase chosenTile = floorTileSelector(x, y);
                            if (chosenTile != null)
                            {
                                floorMap.SetTile(new Vector3Int(x, y, 0), chosenTile);
                            }
                        }
                    }

                    // Also repaint occupied doorway threshold cells outside [-6..5] so no legacy Floor_Wood_Dark tiles remain in corridors.
                    floorMap.CompressBounds();
                    BoundsInt floorBounds = floorMap.cellBounds;
                    for (int y = floorBounds.yMin; y < floorBounds.yMax; y++)
                    {
                        for (int x = floorBounds.xMin; x < floorBounds.xMax; x++)
                        {
                            if (x >= -6 && x <= 5 && y >= -6 && y <= 5)
                                continue;

                            Vector3Int cellPos = new Vector3Int(x, y, 0);
                            if (floorMap.GetTile(cellPos) != null)
                            {
                                TileBase thresholdTile = floorTileSelector(x, y);
                                if (thresholdTile != null)
                                {
                                    floorMap.SetTile(cellPos, thresholdTile);
                                }
                            }
                        }
                    }
                }

                // 3. Clear Tilemap_Props to prevent duplicate/overlapping tile props
                if (propsMap != null)
                {
                    propsMap.ClearAllTiles();
                }

                // 4. Replace Props container contents with room-themed stationary upright props
                Transform propsRoot = roomRoot.transform.Find("Props");
                if (propsRoot == null)
                {
                    GameObject propsObj = new GameObject("Props");
                    propsRoot = propsObj.transform;
                    propsRoot.SetParent(roomRoot.transform, false);
                    propsRoot.localPosition = Vector3.zero;
                    propsRoot.localRotation = Quaternion.identity;
                    propsRoot.localScale = Vector3.one;
                }

                while (propsRoot.childCount > 0)
                {
                    UnityEngine.Object.DestroyImmediate(propsRoot.GetChild(0).gameObject);
                }

                // Remove any stray legacy prop instances directly under roomRoot (without touching traps/lights/triggers)
                for (int i = roomRoot.transform.childCount - 1; i >= 0; i--)
                {
                    Transform child = roomRoot.transform.GetChild(i);
                    if (child.name.Contains("BanquetTable") ||
                        child.name.Contains("Bookshelf") ||
                        child.name.Contains("DoubleWineBarrels"))
                    {
                        UnityEngine.Object.DestroyImmediate(child.gameObject);
                    }
                }

                if (placements != null)
                {
                    foreach (PropPlacement p in placements)
                    {
                        GameObject propPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(p.prefabPath);
                        if (propPrefab == null)
                        {
                            Debug.LogWarning($"[RoomGraphicsUpgradeUtility] Missing prop prefab '{p.prefabPath}' for {Path.GetFileName(roomPrefabPath)}");
                            continue;
                        }

                        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(propPrefab, propsRoot);
                        inst.transform.localPosition = p.localPosition;
                        inst.transform.localRotation = Quaternion.identity;
                        inst.transform.localScale = Vector3.one;
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(roomRoot, roomPrefabPath);
                Debug.Log($"[RoomGraphicsUpgradeUtility] Upgraded {Path.GetFileName(roomPrefabPath)} (WallTheme={wallTheme?.name}, Props={placements?.Length ?? 0}).");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(roomRoot);
            }
        }

        private static string PropPath(string prefabName) => $"{PropsPrefabsDir}/{prefabName}.prefab";

        private static TileBase LoadFloorTile(string tileName) =>
            AssetDatabase.LoadAssetAtPath<TileBase>($"{FloorTilesDir}/{tileName}.asset");

        private static WallThemeSO LoadWallTheme(string themeName) =>
            AssetDatabase.LoadAssetAtPath<WallThemeSO>($"{WallThemesDataDir}/{themeName}.asset");

        private static Material ResolveSpriteLitMaterial()
        {
            string matPath = AssetDatabase.GUIDToAssetPath(SpriteLitDefaultGuid);
            if (!string.IsNullOrEmpty(matPath))
            {
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat != null)
                    return mat;
            }

            // Fallback: borrow from existing DoubleWineBarrels or Bookshelf prefab
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(DoubleWineBarrelsPrefabPath);
            if (existing != null)
            {
                SpriteRenderer sr = existing.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null && sr.sharedMaterial != null)
                    return sr.sharedMaterial;
            }

            return null;
        }

        private static void EnsureFolder(string folderPath)
        {
            string normalized = folderPath.Replace("\\", "/");
            if (AssetDatabase.IsValidFolder(normalized))
                return;

            string[] parts = normalized.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
#endif
