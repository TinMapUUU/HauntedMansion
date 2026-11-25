#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using HauntedMansion.Effects;
using HauntedMansion.Items;
using HauntedMansion.Map;
using HauntedMansion.Scenario;

namespace HauntedMansion.Editor
{
    /// <summary>
    /// End-to-end Editor pipeline for importing pixel-art room & pack assets (PPU=32, Point, Uncompressed),
    /// generating Floor/Path & Wall Tile assets, creating all 11 WallThemeSO ScriptableObjects,
    /// building prop prefabs with baked URP 2D Light2D + TorchFlicker2D + SpriteFrameAnimator,
    /// upgrading all 11 bespoke Haunted Mansion rooms with Strategy A World-Oriented Wall Reskinning,
    /// layered storytelling props, hazards, interactive chest/lever/portal/scholar visuals, and lighting hygiene.
    /// </summary>
    public static class RoomGraphicsUpgradeUtility
    {
        private const int PropsLayer = 8;
        private const string SpriteLitDefaultGuid = "a97c105638bdf8b4a8650670310a4cd3";

        private const string ImportedPropsArtDir = "Assets/_Game/Art/Props/Imported";
        private const string ExtractedPropsArtDir = "Assets/_Game/Art/Props/Extracted";
        private const string LegacyPropsArtDir = "Assets/_Game/Art/Props";
        private const string PacksArtDir = "Assets/_Game/Art/Packs";
        private const string FloorsArtDir = "Assets/_Game/Art/Themes/Floors";
        private const string WallsArtDir = "Assets/_Game/Art/Themes/Walls";

        private const string FloorTilesDir = "Assets/_Game/Tiles/Themes/Floors";
        private const string WallTilesDir = "Assets/_Game/Tiles/Themes/Walls";
        private const string WallThemesDataDir = "Assets/_Game/Data/WallThemes";
        private const string PropsPrefabsDir = "Assets/_Game/Prefabs/Props";
        private const string RoomsPrefabsDir = "Assets/_Game/Prefabs/Rooms";
        private const string ItemsPrefabsDir = "Assets/_Game/Prefabs/Items";

        private const string LibraryCarpetTilePath = "Assets/_Game/Art/Tiles/Tile_Carpet_Library.asset";
        private const string WineCarpetTilePath = "Assets/_Game/Art/Tiles/Tile_Carpet_Floor_Wine.asset";
        private const string DoubleWineBarrelsPrefabPath = "Assets/_Game/Prefabs/Props/DoubleWineBarrels.prefab";
        private const string ChandelierTrapPrefabPath = "Assets/_Game/Prefabs/Trap_Chandelier.prefab";

        private struct LightSpec
        {
            public bool enabled;
            public Color color;
            public float intensity;
            public float innerRadius;
            public float outerRadius;
            public float falloff;
            public Vector3 localOffset;
            public bool flicker;
            public float flickerRange;
            public float flickerSpeed;

            public static LightSpec Static(Color color, float intensity, float innerR, float outerR, float falloff = 0.55f, float offsetY = 0f)
            {
                return new LightSpec
                {
                    enabled = true,
                    color = color,
                    intensity = intensity,
                    innerRadius = innerR,
                    outerRadius = outerR,
                    falloff = falloff,
                    localOffset = new Vector3(0f, offsetY, 0f),
                    flicker = false
                };
            }

            public static LightSpec Flickering(Color color, float intensity, float innerR, float outerR, float flickerRange = 0.22f, float flickerSpeed = 8.0f, float offsetY = 0.1f)
            {
                return new LightSpec
                {
                    enabled = true,
                    color = color,
                    intensity = intensity,
                    innerRadius = innerR,
                    outerRadius = outerR,
                    falloff = 0.55f,
                    localOffset = new Vector3(0f, offsetY, 0f),
                    flicker = true,
                    flickerRange = flickerRange,
                    flickerSpeed = flickerSpeed
                };
            }
        }

        private struct PropSpec
        {
            public string prefabName;
            public string spritePath;
            public float visualScale;
            public bool hasCollider;
            public bool isTriggerCollider;
            public Vector2 colliderSize;
            public Vector2 colliderOffset;
            public string sortingLayerName;
            public int sortingOrder;
            public LightSpec light;
            public string[] animFramePaths;
            public float animFps;
            public bool enableBob;
            public float bobAmplitude;
            public bool isToxicFlower;

            public static PropSpec Solid(string name, string spritePath, float scale, float colW, float colH, float colOffsetY = -0.2f, LightSpec light = default)
            {
                return new PropSpec
                {
                    prefabName = name,
                    spritePath = spritePath,
                    visualScale = scale,
                    hasCollider = true,
                    isTriggerCollider = false,
                    colliderSize = new Vector2(colW, colH),
                    colliderOffset = new Vector2(0f, colOffsetY),
                    sortingLayerName = "Props",
                    sortingOrder = 0,
                    light = light
                };
            }

            public static PropSpec NonBlocking(string name, string spritePath, float scale, string sortingLayer, int sortingOrder, LightSpec light = default)
            {
                return new PropSpec
                {
                    prefabName = name,
                    spritePath = spritePath,
                    visualScale = scale,
                    hasCollider = false,
                    isTriggerCollider = false,
                    colliderSize = Vector2.zero,
                    colliderOffset = Vector2.zero,
                    sortingLayerName = sortingLayer,
                    sortingOrder = sortingOrder,
                    light = light
                };
            }

            public static PropSpec AnimatedNonBlocking(string name, string[] framePaths, float scale, float fps, string sortingLayer, int sortingOrder, LightSpec light = default, bool bob = false, float bobAmp = 0.08f)
            {
                return new PropSpec
                {
                    prefabName = name,
                    spritePath = framePaths != null && framePaths.Length > 0 ? framePaths[0] : "",
                    visualScale = scale,
                    hasCollider = false,
                    isTriggerCollider = false,
                    sortingLayerName = sortingLayer,
                    sortingOrder = sortingOrder,
                    light = light,
                    animFramePaths = framePaths,
                    animFps = fps,
                    enableBob = bob,
                    bobAmplitude = bobAmp
                };
            }

            public static PropSpec ToxicHazard(string name, string spritePath, float scale)
            {
                return new PropSpec
                {
                    prefabName = name,
                    spritePath = spritePath,
                    visualScale = scale,
                    hasCollider = true,
                    isTriggerCollider = true,
                    colliderSize = new Vector2(1.0f, 1.0f),
                    colliderOffset = Vector2.zero,
                    sortingLayerName = "Props",
                    sortingOrder = -1,
                    isToxicFlower = true,
                    light = LightSpec.Static(new Color(0.95f, 0.22f, 0.35f, 1f), 0.45f, 0.3f, 2.2f, 0.65f)
                };
            }
        }

        private struct PropPlacement
        {
            public string prefabPath;
            public Vector3 localPosition;
            public string loreTitle;
            public string loreText;

            public PropPlacement(string prefabPath, float x, float y, string loreTitle = null, string loreText = null)
            {
                this.prefabPath = prefabPath;
                this.localPosition = new Vector3(x, y, 0f);
                this.loreTitle = loreTitle;
                this.loreText = loreText;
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
            Debug.Log("[RoomGraphicsUpgradeUtility] Starting Room Graphics Upgrade pipeline (11 rooms + Lighting + Packs)...");

            AssetDatabase.Refresh();

            // 1. Configure pixel-art import settings (PPU=32, Point, Uncompressed, FullRect, Center pivot).
            ConfigureArtImportSettings();

            // 2. Ensure Room_Study.prefab exists as a distinct 11th bespoke room.
            EnsureStudyRoomPrefabExists();

            // 3. Generate Floor & Path Tile assets.
            GenerateFloorTileAssets();

            // 4. Generate Wall Tile assets (11 themes x 8 directions) and 11 WallThemeSO assets.
            GenerateWallThemesAndTiles();

            // 5. Generate/update Prop prefabs (13 hero props + fire/light/magic baked Light2Ds + pack prefabs).
            GeneratePropPrefabs();

            // 6. Upgrade ItemPickup prefabs (Pistol, Armor, LeatherShoes) with 5-frame Treasure Chest visual.
            UpgradeItemPickupPrefabsWithChests();

            // 7. Apply distinct WallThemeSO (Strategy A), layered floors/paths, and storytelling props to all 11 bespoke rooms.
            UpgradeAllBespokeRooms();

            // 8. Upgrade room-specific interactive visuals (Spectral Scholar, Moonlit Window, Crypt Torches, WineCellar Lever & CandleLight, Mirror Portal Finale).
            UpgradeRoomSpecialVisuals();

            // 9. Fix CandleLight sorting layers on standalone Trap_Chandelier.prefab.
            FixAllLightsSortingLayersInPrefab(ChandelierTrapPrefabPath);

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
                PacksArtDir,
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

        public static void EnsureStudyRoomPrefabExists()
        {
            string studyPath = $"{RoomsPrefabsDir}/Room_Study.prefab";
            if (!File.Exists(studyPath))
            {
                string templatePath = $"{RoomsPrefabsDir}/Room_T.prefab";
                if (!File.Exists(templatePath))
                {
                    Debug.LogError("[RoomGraphicsUpgradeUtility] Cannot create Room_Study.prefab: missing Room_T.prefab template!");
                    return;
                }

                if (!AssetDatabase.CopyAsset(templatePath, studyPath))
                {
                    Debug.LogError("[RoomGraphicsUpgradeUtility] Failed to copy Room_T.prefab to Room_Study.prefab.");
                    return;
                }
                AssetDatabase.ImportAsset(studyPath, ImportAssetOptions.ForceUpdate);
                Debug.Log("[RoomGraphicsUpgradeUtility] Created new bespoke room prefab: Room_Study.prefab (3-door T layout).");
            }

            GameObject root = PrefabUtility.LoadPrefabContents(studyPath);
            if (root == null) return;
            try
            {
                root.name = "Room_Study";
                RoomZone rz = root.GetComponentInChildren<RoomZone>(true);
                if (rz != null)
                {
                    rz.roomName = "Study";
                    rz.roomType = RoomType.Normal;
                    rz.IsSafeFoyerZone = false;
                }

                // Ensure Tilemap_Props exists (empty) for consistency with other bespoke rooms
                Transform grid = root.transform.Find("Grid");
                if (grid != null && grid.Find("Tilemap_Props") == null)
                {
                    GameObject propsTm = new GameObject("Tilemap_Props");
                    propsTm.transform.SetParent(grid, false);
                    propsTm.AddComponent<Tilemap>();
                    TilemapRenderer tr = propsTm.AddComponent<TilemapRenderer>();
                    tr.sortingLayerName = "Props";
                    Material litMat = ResolveSpriteLitMaterial();
                    if (litMat != null) tr.sharedMaterial = litMat;
                }

                // Ensure Tilemap_Floor and Tilemap_Walls use URP 2D Sprite-Lit-Default
                Material litMaterial = ResolveSpriteLitMaterial();
                if (litMaterial != null)
                {
                    foreach (TilemapRenderer tr in root.GetComponentsInChildren<TilemapRenderer>(true))
                    {
                        tr.sharedMaterial = litMaterial;
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(root, studyPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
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
            tile.flags = TileFlags.LockColor;
            tile.colliderType = colliderType;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        private static string[] FrameSeries(string prefix, int count)
        {
            string[] arr = new string[count];
            for (int i = 0; i < count; i++)
                arr[i] = $"{prefix}{i}.png";
            return arr;
        }

        public static void GeneratePropPrefabs()
        {
            EnsureFolder(PropsPrefabsDir);
            Material litMaterial = ResolveSpriteLitMaterial();

            string[] wallTorchFrames = FrameSeries($"{PacksArtDir}/Fire/Anim_Torch_Wall_", 6);
            string[] largeBrazierFrames = FrameSeries($"{PacksArtDir}/Fire/Anim_Brazier_Large_", 6);
            string[] smallBrazierFrames = FrameSeries($"{PacksArtDir}/Fire/Anim_Brazier_Small_", 6);
            string[] candleFrames = FrameSeries($"{PacksArtDir}/Fire/Anim_Candles_Cluster_", 6);
            string[] voidCrystalFrames = FrameSeries($"{PacksArtDir}/DarkDimension/Anim_VoidCrystal_", 3);
            string[] voidRockFrames = FrameSeries($"{PacksArtDir}/DarkDimension/Anim_VoidRock_", 3);

            Color warmFire = new Color(1.0f, 0.56f, 0.18f, 1f);
            Color warmGold = new Color(1.0f, 0.78f, 0.36f, 1f);
            Color warmStove = new Color(1.0f, 0.44f, 0.16f, 1f);
            Color emeraldAlch = new Color(0.28f, 0.96f, 0.52f, 1f);
            Color cyanCrystal = new Color(0.32f, 0.88f, 1.0f, 1f);
            Color arcanePurple = new Color(0.76f, 0.36f, 1.0f, 1f);
            Color mirrorViolet = new Color(0.68f, 0.55f, 1.0f, 1f);
            Color moonlightBlue = new Color(0.65f, 0.82f, 1.0f, 1f);

            PropSpec[] specs = new[]
            {
                // --- 13 Approved Hero Props (with baked Light2D + TorchFlicker2D on fire/light/magic props) ---
                PropSpec.Solid("Prop_Grandfather_Clock", $"{ImportedPropsArtDir}/Prop_Grandfather_Clock.png", 1.0f, 0.9f, 1.3f, -0.30f),
                PropSpec.Solid("Prop_Stone_Fireplace", $"{ImportedPropsArtDir}/Prop_Stone_Fireplace.png", 1.0f, 2.2f, 1.3f, -0.25f,
                    LightSpec.Flickering(warmFire, 1.55f, 1.4f, 6.2f, 0.24f, 8.5f, -0.1f)),
                PropSpec.Solid("Prop_Gun_Cabinet_1920s", $"{ImportedPropsArtDir}/Prop_Gun_Cabinet_1920s.png", 1.0f, 2.2f, 1.3f, -0.25f),
                PropSpec.Solid("Prop_Vault_SafeDoor", $"{ImportedPropsArtDir}/Prop_Vault_SafeDoor.png", 1.0f, 1.8f, 1.4f, -0.20f),
                PropSpec.Solid("Prop_Brick_Planter", $"{ImportedPropsArtDir}/Prop_Brick_Planter.png", 1.0f, 2.2f, 1.2f, -0.10f),
                PropSpec.NonBlocking("Decal_Shattered_Glass", $"{ImportedPropsArtDir}/Decal_Shattered_Glass.png", 1.0f, "Floor", 1),
                PropSpec.Solid("Prop_Detective_Corkboard", $"{ImportedPropsArtDir}/Prop_Detective_Corkboard.png", 1.0f, 1.8f, 1.4f, -0.20f,
                    LightSpec.Static(warmGold, 0.55f, 0.6f, 3.0f, 0.6f, 0.1f)),
                PropSpec.Solid("Prop_Stone_Sarcophagus", $"{ImportedPropsArtDir}/Prop_Stone_Sarcophagus.png", 1.0f, 2.2f, 1.2f, -0.10f),
                PropSpec.Solid("Prop_Kitchen_Counter", $"{ImportedPropsArtDir}/Prop_Kitchen_Counter.png", 0.90f, 2.4f, 1.3f, -0.20f),
                PropSpec.Solid("Prop_Alchemy_Table", $"{ImportedPropsArtDir}/Prop_Alchemy_Table.png", 0.90f, 2.4f, 1.3f, -0.20f),
                PropSpec.Solid("Prop_Bubbling_Alembic", $"{ImportedPropsArtDir}/Prop_Bubbling_Alembic.png", 1.0f, 1.3f, 1.3f, -0.25f,
                    LightSpec.Flickering(emeraldAlch, 1.25f, 0.9f, 4.8f, 0.16f, 6.0f, 0.1f)),
                PropSpec.Solid("Prop_Haunted_Mirror", $"{ImportedPropsArtDir}/Prop_Haunted_Mirror.png", 0.95f, 1.3f, 1.4f, -0.35f,
                    LightSpec.Static(mirrorViolet, 1.15f, 0.9f, 4.8f, 0.55f, 0.1f)),
                PropSpec.NonBlocking("Prop_WroughtIron_Chandelier", $"{ImportedPropsArtDir}/Prop_WroughtIron_Chandelier.png", 0.90f, "Foreground", 5,
                    LightSpec.Flickering(warmGold, 1.50f, 1.8f, 6.8f, 0.16f, 7.0f, 0f)),

                // --- Valid Existing Props ---
                PropSpec.Solid("Prop_CastIronStove", $"{LegacyPropsArtDir}/Prop_CastIronStove_Front.png", 1.0f, 1.8f, 1.3f, -0.20f,
                    LightSpec.Flickering(warmStove, 1.40f, 1.2f, 5.8f, 0.22f, 7.8f, -0.1f)),
                PropSpec.Solid("Prop_Cabinet", $"{LegacyPropsArtDir}/Prop_Cabinet_Front.png", 1.0f, 1.8f, 1.3f, -0.20f),

                // --- Curated Extracted Pack Props ---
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
                PropSpec.Solid("Prop_Cyan_Crystal", $"{ExtractedPropsArtDir}/Prop_Cyan_Crystal.png", 1.0f, 0.9f, 1.2f, -0.25f,
                    LightSpec.Static(cyanCrystal, 1.25f, 0.9f, 4.8f, 0.55f)),
                PropSpec.Solid("Prop_Green_Flame_Shrine", $"{ExtractedPropsArtDir}/Prop_Green_Flame_Shrine.png", 1.0f, 1.1f, 1.3f, -0.25f,
                    LightSpec.Flickering(emeraldAlch, 1.35f, 1.0f, 5.2f, 0.22f, 8.2f, 0.15f)),
                PropSpec.Solid("Prop_Bookshelf_Tall_A", $"{ExtractedPropsArtDir}/Prop_Bookshelf_Tall_A.png", 0.62f, 1.7f, 1.3f, -0.35f),
                PropSpec.Solid("Prop_Bookshelf_Tall_B", $"{ExtractedPropsArtDir}/Prop_Bookshelf_Tall_B.png", 0.62f, 1.7f, 1.3f, -0.35f),
                PropSpec.Solid("Prop_Wooden_Bench", $"{ExtractedPropsArtDir}/Prop_Wooden_Bench.png", 0.75f, 2.0f, 1.1f, -0.15f),
                PropSpec.Solid("Prop_Gothic_Portal", $"{ExtractedPropsArtDir}/Prop_Gothic_Portal.png", 0.75f, 1.8f, 1.3f, -0.25f,
                    LightSpec.Static(arcanePurple, 1.20f, 1.0f, 5.0f, 0.55f)),
                PropSpec.Solid("Prop_Candle_Cluster", $"{ExtractedPropsArtDir}/Prop_Candle_Cluster.png", 0.75f, 1.2f, 1.1f, -0.15f,
                    LightSpec.Flickering(warmGold, 1.10f, 0.7f, 4.2f, 0.18f, 9.2f, 0.1f)),
                PropSpec.NonBlocking("Prop_Gothic_Banner", $"{ExtractedPropsArtDir}/Prop_Gothic_Banner.png", 0.68f, "Props", 0),
                PropSpec.NonBlocking("Prop_Pentagram_Circle", $"{ExtractedPropsArtDir}/Prop_Pentagram_Circle.png", 0.85f, "Floor", 2,
                    LightSpec.Static(new Color(0.85f, 0.22f, 0.68f, 1f), 0.75f, 1.0f, 4.2f, 0.6f)),
                PropSpec.Solid("Prop_Dungeon_Barrels", $"{ExtractedPropsArtDir}/Prop_Dungeon_Barrels.png", 0.90f, 1.6f, 1.3f, -0.15f),
                PropSpec.Solid("Prop_Dungeon_Torch", $"{PacksArtDir}/Fire/Anim_Brazier_Large_0.png", 1.10f, 1.1f, 1.1f, -0.15f,
                    LightSpec.Flickering(warmFire, 1.45f, 1.1f, 5.6f, 0.24f, 8.8f, 0.1f)),
                PropSpec.Solid("Prop_Trapdoor_Hatch", $"{ExtractedPropsArtDir}/Prop_Trapdoor_Hatch.png", 0.85f, 1.5f, 1.3f, -0.10f),

                // --- NEW Animated Fire & Light Pack Props (fire_animation.png & fire_animation2.png) ---
                PropSpec.AnimatedNonBlocking("Prop_Anim_WallTorch", wallTorchFrames, 1.10f, 8.5f, "Props", 3,
                    LightSpec.Flickering(warmFire, 1.25f, 0.9f, 5.0f, 0.22f, 9.0f, 0.15f)),
                PropSpec.AnimatedNonBlocking("Prop_Anim_Brazier_Large", largeBrazierFrames, 1.05f, 8.5f, "Props", 2,
                    LightSpec.Flickering(warmFire, 1.45f, 1.1f, 5.8f, 0.25f, 8.5f, 0.1f)),
                PropSpec.AnimatedNonBlocking("Prop_Anim_Brazier_Small", smallBrazierFrames, 0.95f, 8.5f, "Props", 2,
                    LightSpec.Flickering(warmFire, 1.15f, 0.8f, 4.5f, 0.20f, 9.2f, 0.1f)),
                PropSpec.AnimatedNonBlocking("Prop_Anim_Candles", candleFrames, 1.00f, 7.5f, "Props", 3,
                    LightSpec.Flickering(warmGold, 1.05f, 0.7f, 4.2f, 0.16f, 8.0f, 0.1f)),

                // --- NEW Gothic Architecture Accents (Walls_interior.png, Windows_doors.png, walls_floor.png) ---
                PropSpec.NonBlocking("Prop_Gothic_ArchedWindow", $"{PacksArtDir}/Architecture/Prop_Gothic_ArchedWindow.png", 1.15f, "Props", 1,
                    LightSpec.Static(moonlightBlue, 0.85f, 1.0f, 4.8f, 0.55f, -0.4f)),
                PropSpec.NonBlocking("Prop_Interior_ArchedDoor", $"{PacksArtDir}/Architecture/Prop_Interior_ArchedDoor.png", 1.0f, "Props", 1),
                PropSpec.NonBlocking("Prop_Dungeon_IronDoor", $"{PacksArtDir}/Architecture/Prop_Dungeon_IronDoor.png", 1.1f, "Props", 1),
                PropSpec.NonBlocking("Prop_Dungeon_Alcove", $"{PacksArtDir}/Architecture/Prop_Dungeon_Alcove.png", 1.1f, "Props", 1),

                // --- NEW Undead Tileset Props (Crypt graves, bones; MirrorRoom Lich Statue; Conservatory Black Thorns) ---
                PropSpec.NonBlocking("Prop_Undead_Grave_A", $"{PacksArtDir}/Undead/Grave_shadow1_1.png", 1.15f, "Props", 0),
                PropSpec.NonBlocking("Prop_Undead_Grave_B", $"{PacksArtDir}/Undead/Grave_shadow2_1.png", 1.15f, "Props", 0),
                PropSpec.NonBlocking("Prop_Undead_Grave_C", $"{PacksArtDir}/Undead/Grave_shadow3_1.png", 1.15f, "Props", 0),
                PropSpec.NonBlocking("Prop_Undead_Bones_A", $"{PacksArtDir}/Undead/Bones_shadow1_1.png", 1.05f, "Floor", 2),
                PropSpec.NonBlocking("Prop_Undead_Bones_B", $"{PacksArtDir}/Undead/Bones_shadow2_1.png", 1.05f, "Floor", 2),
                PropSpec.NonBlocking("Prop_Undead_Bones_C", $"{PacksArtDir}/Undead/Bones_shadow3_1.png", 1.05f, "Floor", 2),
                PropSpec.Solid("Prop_Lich_Statue", $"{PacksArtDir}/Undead/Lich_shadow1.png", 0.40f, 1.6f, 1.2f, -0.15f,
                    LightSpec.Static(arcanePurple, 1.30f, 1.0f, 5.2f, 0.55f, 0.1f)),
                PropSpec.Solid("Prop_Thorn_Obstacle_A", $"{PacksArtDir}/Undead/Thorn_plant_shadow1_1.png", 0.55f, 1.5f, 1.2f, -0.10f),
                PropSpec.Solid("Prop_Thorn_Obstacle_B", $"{PacksArtDir}/Undead/Thorn_plant_shadow3_1.png", 0.55f, 1.5f, 1.2f, -0.10f),

                // --- NEW Dark Dimension Props (Altar, Purple Crystals, Floating Void Crystals & Rocks) ---
                PropSpec.Solid("Prop_Void_Altar", $"{PacksArtDir}/DarkDimension/Prop_Void_Altar.png", 0.72f, 1.8f, 1.4f, -0.15f,
                    LightSpec.Static(arcanePurple, 1.05f, 0.8f, 4.4f, 0.55f)),
                PropSpec.Solid("Prop_Purple_Crystal", $"{PacksArtDir}/DarkDimension/Prop_Purple_Crystal.png", 1.0f, 1.2f, 1.1f, -0.15f,
                    LightSpec.Static(arcanePurple, 1.25f, 0.9f, 4.8f, 0.55f)),
                PropSpec.NonBlocking("Prop_Purple_Crystal_Small", $"{PacksArtDir}/DarkDimension/Prop_Purple_Crystal.png", 0.72f, "Props", 1,
                    LightSpec.Static(arcanePurple, 0.95f, 0.7f, 3.8f, 0.55f)),
                PropSpec.AnimatedNonBlocking("Prop_Anim_VoidCrystal", voidCrystalFrames, 0.80f, 5.5f, "Props", 3,
                    LightSpec.Static(arcanePurple, 1.05f, 0.7f, 4.2f, 0.55f), bob: true, bobAmp: 0.10f),
                PropSpec.AnimatedNonBlocking("Prop_Anim_VoidRock", voidRockFrames, 0.80f, 5.0f, "Props", 2,
                    LightSpec.Static(mirrorViolet, 0.55f, 0.4f, 2.8f, 0.6f), bob: true, bobAmp: 0.12f),

                // --- NEW Conservatory Flora & Hazards (Bushes & Green Forest v2) ---
                PropSpec.ToxicHazard("Prop_Toxic_RedFlower_A", $"{PacksArtDir}/Conservatory/Bush_red_flowers1.png", 0.85f),
                PropSpec.ToxicHazard("Prop_Toxic_RedFlower_B", $"{PacksArtDir}/Conservatory/Bush_red_flowers2.png", 0.85f),
                PropSpec.NonBlocking("Prop_Dark_Fern_A", $"{PacksArtDir}/Conservatory/Fern1_1.png", 0.85f, "Floor", 3),
                PropSpec.NonBlocking("Prop_Dark_Fern_B", $"{PacksArtDir}/Conservatory/Fern2_1.png", 0.85f, "Floor", 3),
                PropSpec.NonBlocking("Prop_Mossy_Boulder", $"{PacksArtDir}/Conservatory/Prop_Mossy_Boulder.png", 0.85f, "Props", 0),

                // --- NEW Attic Wooden Beams, Rotten Log & Sack (Green Forest v2) ---
                PropSpec.Solid("Prop_Attic_WoodBeams", $"{PacksArtDir}/Attic/Prop_Attic_WoodBeams.png", 0.78f, 1.8f, 1.4f, -0.15f),
                PropSpec.NonBlocking("Prop_Attic_RottenLog", $"{PacksArtDir}/Attic/Prop_Attic_RottenLog.png", 0.95f, "Floor", 2),
                PropSpec.NonBlocking("Prop_Attic_Sack", $"{PacksArtDir}/Attic/Prop_Attic_Sack.png", 1.10f, "Props", 0)
            };

            foreach (PropSpec spec in specs)
            {
                CreateOrUpdatePropPrefab(spec, litMaterial);
            }

            // Upgrade Prop_Dungeon_Torch with looping 6-frame brazier animation too!
            AttachSpriteFrameAnimationToPrefab(PropPath("Prop_Dungeon_Torch"), largeBrazierFrames, 8.5f);

            // Composite Conservatory Mossy Stone Fountain (stone basin + 3-frame animated water ripples + moonlit shimmer Light2D)
            CreateOrUpdateConservatoryFountainPrefab(litMaterial);

            // Ready-to-use 5-stage animated Floor Spike Trap prefab (trap_animation.png, stage 0 idle)
            CreateOrUpdateFloorSpikeTrapPrefab(litMaterial);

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
                    col.isTrigger = spec.isTriggerCollider;
                    col.size = spec.colliderSize;
                    col.offset = spec.colliderOffset;
                }

                if (spec.isToxicFlower)
                {
                    root.AddComponent<ToxicFlowerHazard>();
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

                if (spec.animFramePaths != null && spec.animFramePaths.Length > 0)
                {
                    Sprite[] animFrames = LoadSprites(spec.animFramePaths);
                    if (animFrames.Length > 0)
                    {
                        SpriteFrameAnimator anim = visual.AddComponent<SpriteFrameAnimator>();
                        anim.Configure(animFrames, spec.animFps > 0f ? spec.animFps : 8f, shouldLoop: true, autoPlay: true, randomOffset: true, rendererOverride: sr);
                        if (spec.enableBob)
                        {
                            anim.ConfigureBob(true, spec.bobAmplitude, 2.2f);
                        }
                    }
                }

                if (spec.light.enabled)
                {
                    AddBakedLight2D(root.transform, "PropLight2D", spec.light);
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void AttachSpriteFrameAnimationToPrefab(string prefabPath, string[] framePaths, float fps)
        {
            if (!File.Exists(prefabPath)) return;
            Sprite[] frames = LoadSprites(framePaths);
            if (frames.Length == 0) return;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return;
            try
            {
                SpriteRenderer sr = root.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null)
                {
                    SpriteFrameAnimator anim = GetOrAdd<SpriteFrameAnimator>(sr);
                    anim.Configure(frames, fps, shouldLoop: true, autoPlay: true, randomOffset: true, rendererOverride: sr);
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void CreateOrUpdateConservatoryFountainPrefab(Material litMaterial)
        {
            Sprite basinSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{PacksArtDir}/Conservatory/Prop_Fountain_Basin.png");
            Sprite[] waterFrames = LoadSprites(FrameSeries($"{PacksArtDir}/Conservatory/Anim_FountainWater_", 3));
            if (basinSprite == null)
            {
                Debug.LogWarning("[RoomGraphicsUpgradeUtility] Missing Prop_Fountain_Basin.png for Conservatory fountain.");
                return;
            }

            string prefabPath = PropPath("Prop_Conservatory_Fountain");
            GameObject root = new GameObject("Prop_Conservatory_Fountain");
            root.layer = PropsLayer;
            try
            {
                BoxCollider2D col = root.AddComponent<BoxCollider2D>();
                col.isTrigger = false;
                col.size = new Vector2(2.1f, 1.4f);
                col.offset = new Vector2(0f, -0.15f);

                GameObject visual = new GameObject("Visual");
                visual.layer = PropsLayer;
                visual.transform.SetParent(root.transform, false);
                visual.transform.localScale = new Vector3(0.85f, 0.85f, 1f);

                SpriteRenderer basinSr = visual.AddComponent<SpriteRenderer>();
                basinSr.sprite = basinSprite;
                basinSr.sortingLayerName = "Props";
                basinSr.sortingOrder = 0;
                if (litMaterial != null) basinSr.sharedMaterial = litMaterial;
                visual.AddComponent<UprightPropVisual>().LockWorldUpright = true;

                if (waterFrames.Length > 0)
                {
                    GameObject waterObj = new GameObject("WaterRipples");
                    waterObj.layer = PropsLayer;
                    waterObj.transform.SetParent(visual.transform, false);
                    waterObj.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                    waterObj.transform.localScale = new Vector3(0.95f, 0.72f, 1f);

                    SpriteRenderer waterSr = waterObj.AddComponent<SpriteRenderer>();
                    waterSr.sprite = waterFrames[0];
                    waterSr.color = new Color(0.75f, 0.94f, 1.0f, 0.88f);
                    waterSr.sortingLayerName = "Props";
                    waterSr.sortingOrder = 1;
                    if (litMaterial != null) waterSr.sharedMaterial = litMaterial;

                    SpriteFrameAnimator anim = waterObj.AddComponent<SpriteFrameAnimator>();
                    anim.Configure(waterFrames, 5.5f, shouldLoop: true, autoPlay: true, randomOffset: false, rendererOverride: waterSr);
                }

                AddBakedLight2D(root.transform, "FountainShimmerLight2D",
                    LightSpec.Static(new Color(0.50f, 0.88f, 1.0f, 1.0f), 1.05f, 1.1f, 5.2f, 0.55f, 0.1f));

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static void CreateOrUpdateFloorSpikeTrapPrefab(Material litMaterial)
        {
            Sprite[] stageSprites = LoadSprites(FrameSeries($"{PacksArtDir}/Traps/Trap_Spikes_Stage_", 5));
            if (stageSprites.Length == 0)
            {
                Debug.LogWarning("[RoomGraphicsUpgradeUtility] Missing Trap_Spikes_Stage_0..4 sprites.");
                return;
            }

            string prefabPath = PropPath("Prop_Floor_SpikeTrap");
            GameObject root = new GameObject("Prop_Floor_SpikeTrap");
            root.layer = PropsLayer;
            try
            {
                GameObject visual = new GameObject("Visual");
                visual.layer = PropsLayer;
                visual.transform.SetParent(root.transform, false);
                visual.transform.localScale = new Vector3(0.78f, 0.78f, 1f);

                SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
                sr.sprite = stageSprites[0];
                sr.sortingLayerName = "Floor";
                sr.sortingOrder = 2;
                if (litMaterial != null) sr.sharedMaterial = litMaterial;
                visual.AddComponent<UprightPropVisual>().LockWorldUpright = true;

                FloorSpikeTrapVisual trapVis = root.AddComponent<FloorSpikeTrapVisual>();
                trapVis.Configure(sr, stageSprites);

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        public static void UpgradeItemPickupPrefabsWithChests()
        {
            Sprite[] chestFrames = LoadSprites(FrameSeries($"{PacksArtDir}/Chests/Chest_Frame_", 5));
            if (chestFrames.Length == 0)
            {
                Debug.LogWarning("[RoomGraphicsUpgradeUtility] Missing Chest_Frame_0..4 sprites.");
                return;
            }

            Material litMaterial = ResolveSpriteLitMaterial();
            string[] itemPrefabNames = new[] { "Pistol", "Armor", "LeatherShoes" };
            foreach (string itemName in itemPrefabNames)
            {
                string path = $"{ItemsPrefabsDir}/{itemName}.prefab";
                if (!File.Exists(path))
                    continue;

                GameObject root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;
                try
                {
                    ItemPickup pickup = root.GetComponent<ItemPickup>();
                    SpriteRenderer rootSr = root.GetComponent<SpriteRenderer>();
                    if (rootSr != null)
                    {
                        // Preserve root Item_Gun / Item_Armor / Item_Boot sprite (so existing item prefab tests stay 100% green)
                        // Render item badge subtly above the treasure chest!
                        rootSr.sortingLayerName = "Props";
                        rootSr.sortingOrder = 4;
                        if (litMaterial != null) rootSr.sharedMaterial = litMaterial;
                    }

                    Transform chestTr = root.transform.Find("ChestVisual");
                    GameObject chestObj = chestTr != null ? chestTr.gameObject : new GameObject("ChestVisual");
                    chestObj.transform.SetParent(root.transform, false);
                    chestObj.transform.localPosition = new Vector3(0f, -0.18f, 0f);
                    chestObj.transform.localRotation = Quaternion.identity;
                    chestObj.transform.localScale = new Vector3(1.15f, 1.15f, 1f);

                    SpriteRenderer chestSr = GetOrAdd<SpriteRenderer>(chestObj);
                    chestSr.sprite = chestFrames[0];
                    chestSr.color = Color.white;
                    chestSr.sortingLayerName = "Props";
                    chestSr.sortingOrder = 2;
                    if (litMaterial != null) chestSr.sharedMaterial = litMaterial;

                    UprightPropVisual upright = GetOrAdd<UprightPropVisual>(chestObj);
                    upright.LockWorldUpright = true;

                    Transform glowTr = root.transform.Find("ChestGlowLight2D");
                    GameObject glowObj = glowTr != null ? glowTr.gameObject : new GameObject("ChestGlowLight2D");
                    glowObj.transform.SetParent(root.transform, false);
                    glowObj.transform.localPosition = Vector3.zero;
                    Light2D glowLight = GetOrAdd<Light2D>(glowObj);
                    glowLight.lightType = Light2D.LightType.Point;
                    glowLight.color = new Color(1.0f, 0.82f, 0.35f, 1.0f);
                    glowLight.intensity = 1.05f;
                    glowLight.pointLightInnerRadius = 0.4f;
                    glowLight.pointLightOuterRadius = 3.2f;
                    glowLight.falloffIntensity = 0.55f;
                    SetAllSortingLayersOnLight2D(glowLight);

                    if (pickup != null)
                    {
                        pickup.ConfigureChestVisual(chestSr, chestFrames, glowLight);
                    }

                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    Debug.Log($"[RoomGraphicsUpgradeUtility] Upgraded {itemName}.prefab with 5-frame Treasure Chest visual & golden glow.");
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        private static Light2D AddBakedLight2D(Transform parent, string lightName, LightSpec spec)
        {
            GameObject lightObj = new GameObject(lightName);
            lightObj.transform.SetParent(parent, false);
            lightObj.transform.localPosition = spec.localOffset;

            Light2D light = lightObj.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = spec.color;
            light.intensity = spec.intensity;
            light.pointLightInnerRadius = spec.innerRadius;
            light.pointLightOuterRadius = spec.outerRadius;
            light.falloffIntensity = spec.falloff;
            SetAllSortingLayersOnLight2D(light);

            if (spec.flicker)
            {
                TorchFlicker2D flicker = lightObj.AddComponent<TorchFlicker2D>();
                flicker.Configure(spec.intensity, spec.flickerRange, spec.flickerSpeed, spec.color);
            }

            return light;
        }

        public static void SetAllSortingLayersOnLight2D(Light2D light)
        {
            if (light == null) return;
            SerializedObject so = new SerializedObject(light);
            SerializedProperty prop = so.FindProperty("m_ApplyToSortingLayers");
            if (prop != null && prop.isArray)
            {
                SortingLayer[] layers = SortingLayer.layers;
                prop.arraySize = layers.Length;
                for (int i = 0; i < layers.Length; i++)
                {
                    prop.GetArrayElementAtIndex(i).intValue = layers[i].id;
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        public static void FixAllLightsSortingLayersInPrefab(string prefabPath)
        {
            if (!File.Exists(prefabPath)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return;
            try
            {
                Light2D[] lights = root.GetComponentsInChildren<Light2D>(true);
                foreach (Light2D l in lights)
                {
                    SetAllSortingLayersOnLight2D(l);
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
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
            // Load floor & path tiles
            TileBase floorFoyerMahogany = LoadFloorTile("Floor_Foyer_Mahogany");
            TileBase floorFoyerDiamond = LoadFloorTile("Floor_Foyer_Diamond");
            TileBase floorStudyWarmBrick = LoadFloorTile("Floor_Study_WarmBrick");
            TileBase floorArmorySlate = LoadFloorTile("Floor_Armory_Slate");
            TileBase floorDungeonStoneAccent = LoadFloorTile("Floor_Dungeon_StoneAccent");
            TileBase floorVaultSlab = LoadFloorTile("Floor_Vault_DungeonSlab");
            TileBase floorConservatoryFlagstone = LoadFloorTile("Floor_Conservatory_Flagstone");
            TileBase floorConservatoryGrass0 = LoadFloorTile("Floor_Conservatory_Grass_0");
            TileBase floorConservatoryGrass1 = LoadFloorTile("Floor_Conservatory_Grass_1");
            TileBase floorGardenPathSlate = LoadFloorTile("Floor_GardenPath_Slate");
            TileBase floorGardenPathGravel = LoadFloorTile("Floor_GardenPath_Gravel");
            TileBase floorCryptCobble = LoadFloorTile("Floor_Crypt_DarkCobble");
            TileBase floorCryptPath = LoadFloorTile("Floor_CryptPath_Cobble");
            TileBase floorKitchenDiamond = LoadFloorTile("Floor_Kitchen_Diamond");
            TileBase floorLabBlueCobble = LoadFloorTile("Floor_Lab_BlueCobble");
            TileBase floorLibraryWalnut = LoadFloorTile("Floor_Library_Walnut");
            TileBase floorMirrorStarVoid = LoadFloorTile("Floor_MirrorRoom_StarVoid");
            TileBase[] mirrorVoidVariants = new[]
            {
                LoadFloorTile("Floor_MirrorRoom_Void_0"),
                LoadFloorTile("Floor_MirrorRoom_Void_1"),
                LoadFloorTile("Floor_MirrorRoom_Void_2"),
                LoadFloorTile("Floor_MirrorRoom_Void_3")
            };
            TileBase floorWineDampStone = LoadFloorTile("Floor_WineCellar_DampStone");
            TileBase floorWineCracked = LoadFloorTile("Floor_WineCellar_Cracked");

            TileBase libraryCarpetTile = AssetDatabase.LoadAssetAtPath<TileBase>(LibraryCarpetTilePath);
            TileBase wineCarpetTile = AssetDatabase.LoadAssetAtPath<TileBase>(WineCarpetTilePath);

            // 1. Room_Foyer (Mahogany + Diamond inlay + Grandfather Clock, Crackling Fireplace, Foyer Desk, Flower Vase, Chandelier, Candles, Moonlit Arch Window, Grand Entry Door)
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
                    new PropPlacement(PropPath("Prop_WroughtIron_Chandelier"), 0f, 2.5f),
                    new PropPlacement(PropPath("Prop_Anim_Candles"), -2.1f, -3.2f),
                    new PropPlacement(PropPath("Prop_Gothic_ArchedWindow"), -2.25f, 5.2f),
                    new PropPlacement(PropPath("Prop_Interior_ArchedDoor"), 0f, -5.2f)
                }
            );

            // 2. Room_Study (NEW 11th room: WallTheme_Study + WarmBrick floor + Detective Corkboard [E], Vault SafeDoor, Study Desk, Cabinet, Desk Candles, Wall Torch, Moonlit Window)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Study.prefab",
                LoadWallTheme("WallTheme_Study"),
                (x, y) => (x >= -2 && x <= 1 && y >= -2 && y <= 1 && floorLibraryWalnut != null) ? floorLibraryWalnut : floorStudyWarmBrick,
                new[]
                {
                    new PropPlacement(PropPath("Prop_Detective_Corkboard"), -3.6f, 3.6f,
                        "BẢNG HỒ SƠ THÁM TỬ",
                        "Sợi chỉ đỏ nối ba điều tra viên mất tích về Phòng Gương. Dòng ghi chú khoanh tròn: 'Ba vật phẩm sẽ phá giải phong ấn Ác Linh.'"),
                    new PropPlacement(PropPath("Prop_Vault_SafeDoor"), 3.6f, 3.6f),
                    new PropPlacement(PropPath("Prop_Study_Desk"), 3.5f, -3.5f),
                    new PropPlacement(PropPath("Prop_Cabinet"), -3.6f, -3.5f),
                    new PropPlacement(PropPath("Prop_Anim_Candles"), 2.2f, -3.0f),
                    new PropPlacement(PropPath("Prop_Anim_WallTorch"), -4.9f, 2.25f),
                    new PropPlacement(PropPath("Prop_Gothic_ArchedWindow"), 2.25f, 5.2f)
                }
            );

            // 3. Room_Library (Walnut + central Library Carpet + Tall Bookshelves, Cabinet, Bench, Reading Candles, Interior Arch; preserves Moonlight Window & Spectral Scholar ClueVisual)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Library.prefab",
                LoadWallTheme("WallTheme_Library"),
                (x, y) => (x >= -3 && x <= 2 && y >= -3 && y <= 2 && libraryCarpetTile != null) ? libraryCarpetTile : floorLibraryWalnut,
                new[]
                {
                    new PropPlacement(PropPath("Prop_Bookshelf_Tall_A"), -3.6f, 3.8f,
                        "TÀNG THƯ CẤM",
                        "Ghi chú bên lề bằng nét mực run rẩy: 'Vị quản thư chưa bao giờ ngừng lật sách sau nửa đêm — hãy lắng nghe lời cảnh báo của ông ta.'"),
                    new PropPlacement(PropPath("Prop_Bookshelf_Tall_B"), 3.6f, 3.8f),
                    new PropPlacement(PropPath("Prop_Cabinet"), 3.6f, -3.6f),
                    new PropPlacement(PropPath("Prop_Wooden_Bench"), -3.6f, -3.6f),
                    new PropPlacement(PropPath("Prop_Anim_Candles"), -2.2f, -3.2f),
                    new PropPlacement(PropPath("Prop_Interior_ArchedDoor"), 2.35f, 5.1f)
                }
            );

            // 4. Room_Kitchen (Diamond floor + Kitchen Counter, Fiery CastIronStove, Clean Table, Crates & Sacks, Table Candles, Moonlit Window, Pantry Arch)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Kitchen.prefab",
                LoadWallTheme("WallTheme_Kitchen"),
                (x, y) => floorKitchenDiamond,
                new[]
                {
                    new PropPlacement(PropPath("Prop_Kitchen_Counter"), -3.5f, 3.6f),
                    new PropPlacement(PropPath("Prop_CastIronStove"), 3.6f, 3.6f),
                    new PropPlacement(PropPath("Prop_Clean_Table"), 3.5f, -3.5f),
                    new PropPlacement(PropPath("Prop_Crates_Sacks"), -3.6f, -3.5f),
                    new PropPlacement(PropPath("Prop_Anim_Candles"), 2.2f, -3.1f),
                    new PropPlacement(PropPath("Prop_Gothic_ArchedWindow"), -2.3f, 5.2f),
                    new PropPlacement(PropPath("Prop_Interior_ArchedDoor"), 2.3f, 5.1f)
                }
            );

            // 5. Room_Conservatory (Pure Gothic Greenhouse: Grass + Winding Garden Stone Paths + Mossy Fountain centerpiece + Brick Planter + Shattered Glass + Black Thorns + Toxic Red Flowers + Dark Ferns)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Conservatory.prefab",
                LoadWallTheme("WallTheme_Conservatory"),
                (x, y) =>
                {
                    // Winding garden stone path connecting South/West doors around central fountain ring
                    bool isRing = (Mathf.Abs(x) <= 2 && Mathf.Abs(y) <= 2) && (Mathf.Abs(x) >= 1 || Mathf.Abs(y) >= 1);
                    bool isSouthWalk = (x == -1 || x == 0) && y <= 1;
                    bool isWestWalk = (y == -1 || y == 0) && x <= 1;
                    bool isEastSpur = (y == 0 || y == 1) && x >= 1 && x <= 3;
                    if (isRing || isSouthWalk || isWestWalk || isEastSpur)
                    {
                        bool gravelAccent = ((x + y) & 1) == 0;
                        if (gravelAccent && floorGardenPathGravel != null) return floorGardenPathGravel;
                        if (floorGardenPathSlate != null) return floorGardenPathSlate;
                        return floorConservatoryFlagstone;
                    }
                    bool grassAlt = ((x * 5 + y * 11) & 3) == 0;
                    if (grassAlt && floorConservatoryGrass1 != null) return floorConservatoryGrass1;
                    return (floorConservatoryGrass0 != null ? floorConservatoryGrass0 : floorConservatoryFlagstone);
                },
                new[]
                {
                    new PropPlacement(PropPath("Prop_Brick_Planter"), -3.6f, 3.6f),
                    new PropPlacement(PropPath("Prop_Conservatory_Fountain"), 0f, 0f),
                    new PropPlacement(PropPath("Prop_Thorn_Obstacle_A"), 3.6f, 3.6f),
                    new PropPlacement(PropPath("Prop_Thorn_Obstacle_B"), -3.6f, -3.5f),
                    new PropPlacement(PropPath("Prop_Toxic_RedFlower_A"), 3.5f, -3.5f),
                    new PropPlacement(PropPath("Prop_Toxic_RedFlower_B"), -3.1f, 1.8f),
                    new PropPlacement(PropPath("Decal_Shattered_Glass"), 2.1f, -1.7f),
                    new PropPlacement(PropPath("Prop_Dark_Fern_A"), -4.8f, 2.4f),
                    new PropPlacement(PropPath("Prop_Dark_Fern_B"), 4.6f, 2.2f),
                    new PropPlacement(PropPath("Prop_Dark_Fern_A"), 4.5f, -2.0f),
                    new PropPlacement(PropPath("Prop_Mossy_Boulder"), -2.2f, 4.6f)
                }
            );

            // 6. Room_Attic (True dusty wooden Attic: aged wood/slab floor + Wooden Beams/Rafters, Iron Chest, Crates & Sacks, Wood Ladder, Rotten Log, Old Sack, Flickering Candles, Dusty Gable Window)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Attic.prefab",
                LoadWallTheme("WallTheme_Vault"),
                (x, y) =>
                {
                    bool woodPlank = (x >= -4 && x <= 3 && y >= -4 && y <= 3) && floorLibraryWalnut != null;
                    return woodPlank ? floorLibraryWalnut : floorVaultSlab;
                },
                new[]
                {
                    new PropPlacement(PropPath("Prop_Attic_WoodBeams"), -3.6f, 3.6f),
                    new PropPlacement(PropPath("Prop_Iron_Chest"), 3.6f, 3.6f),
                    new PropPlacement(PropPath("Prop_Crates_Sacks"), -3.6f, -3.5f),
                    new PropPlacement(PropPath("Prop_Wood_Ladder"), 3.8f, -3.5f),
                    new PropPlacement(PropPath("Prop_Attic_RottenLog"), -1.8f, -4.4f),
                    new PropPlacement(PropPath("Prop_Attic_Sack"), 2.1f, 4.2f),
                    new PropPlacement(PropPath("Prop_Anim_Candles"), 2.5f, -3.4f),
                    new PropPlacement(PropPath("Prop_Gothic_ArchedWindow"), -2.25f, 5.2f)
                }
            );

            // 7. Room_Armory (Slate + Dungeon Stone border + Gun Cabinet 1920s, Weapon Rack, Armor Stand, Training Dummy, Fire Brazier, Wall Torch, Dungeon Alcove, Stage-0 Floor Spike Trap)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Armory.prefab",
                LoadWallTheme("WallTheme_Armory"),
                (x, y) =>
                {
                    bool isBorder = (x == -6 || x == 5 || y == -6 || y == 5) && floorDungeonStoneAccent != null;
                    return isBorder ? floorDungeonStoneAccent : floorArmorySlate;
                },
                new[]
                {
                    new PropPlacement(PropPath("Prop_Gun_Cabinet_1920s"), -3.5f, 3.6f),
                    new PropPlacement(PropPath("Prop_Weapon_Rack"), 3.6f, 3.6f),
                    new PropPlacement(PropPath("Prop_Armor_Stand"), 3.6f, -3.5f),
                    new PropPlacement(PropPath("Prop_Training_Dummy"), -3.6f, -3.5f),
                    new PropPlacement(PropPath("Prop_Anim_Brazier_Large"), -2.2f, 2.1f),
                    new PropPlacement(PropPath("Prop_Anim_WallTorch"), 3.5f, 5.0f),
                    new PropPlacement(PropPath("Prop_Dungeon_Alcove"), -3.8f, 5.1f),
                    new PropPlacement(PropPath("Prop_Floor_SpikeTrap"), 0f, -2.5f)
                }
            );

            // 8. Room_WineCellar (DampStone + Cracked + Dungeon Stone + central Wine Carpet + DoubleWineBarrels ONLY here, Dungeon Barrels, Animated Fire Brazier, Trapdoor Hatch, Wall Torch, Dungeon Gate)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_WineCellar.prefab",
                LoadWallTheme("WallTheme_WineCellar"),
                (x, y) =>
                {
                    if (x >= -2 && x <= 1 && y >= -2 && y <= 1 && wineCarpetTile != null)
                        return wineCarpetTile;
                    bool isBorder = (x == -6 || x == 5 || y == -6 || y == 5) && floorDungeonStoneAccent != null;
                    if (isBorder) return floorDungeonStoneAccent;
                    bool isCrackedSpot = ((x * 7 + y * 13) & 7) == 0;
                    return (isCrackedSpot && floorWineCracked != null) ? floorWineCracked : floorWineDampStone;
                },
                new[]
                {
                    new PropPlacement(DoubleWineBarrelsPrefabPath, -3.5f, 3.5f),
                    new PropPlacement(PropPath("Prop_Dungeon_Barrels"), -3.5f, -3.5f),
                    new PropPlacement(PropPath("Prop_Dungeon_Torch"), 3.6f, 3.6f),
                    new PropPlacement(PropPath("Prop_Trapdoor_Hatch"), 3.6f, -3.6f),
                    new PropPlacement(PropPath("Prop_Anim_WallTorch"), -3.6f, 5.0f),
                    new PropPlacement(PropPath("Prop_Dungeon_IronDoor"), 3.4f, 5.1f)
                }
            );

            // 9. Room_Laboratory (BlueCobble + Dungeon Stone dais + Alchemy Table, Glowing Bubbling Alembic, Cyan Crystal, Green Flame Shrine, Purple Crystal, Floating Void Crystal, Dungeon Alcove)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Laboratory.prefab",
                LoadWallTheme("WallTheme_Laboratory"),
                (x, y) =>
                {
                    bool isDais = (x >= -2 && x <= 1 && y >= -2 && y <= 1) && floorDungeonStoneAccent != null;
                    return isDais ? floorDungeonStoneAccent : floorLabBlueCobble;
                },
                new[]
                {
                    new PropPlacement(PropPath("Prop_Alchemy_Table"), -3.5f, 3.6f),
                    new PropPlacement(PropPath("Prop_Bubbling_Alembic"), 3.6f, 3.6f),
                    new PropPlacement(PropPath("Prop_Cyan_Crystal"), -3.6f, -3.5f),
                    new PropPlacement(PropPath("Prop_Green_Flame_Shrine"), 3.6f, -3.5f),
                    new PropPlacement(PropPath("Prop_Purple_Crystal_Small"), -2.25f, 4.5f),
                    new PropPlacement(PropPath("Prop_Anim_VoidCrystal"), 2.1f, -4.2f),
                    new PropPlacement(PropPath("Prop_Dungeon_Alcove"), 2.25f, 5.1f)
                }
            );

            // 10. Room_Crypt (DarkCobble + Gothic Cobble Aisle from Road3_ground + Stone Sarcophagus [E], Gargoyle, Ruined Pillar, Grave Cross, Undead Graves & Bones, Stage-0 Spike Trap; preserves EXACTLY 2 Crypt Torches)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Crypt.prefab",
                LoadWallTheme("WallTheme_Crypt"),
                (x, y) =>
                {
                    bool isCobbleAisle = ((x == -1 || x == 0) && y >= -1) || ((y == -1 || y == 0) && x <= 1);
                    if (isCobbleAisle && floorCryptPath != null)
                        return floorCryptPath;
                    return floorCryptCobble;
                },
                new[]
                {
                    new PropPlacement(PropPath("Prop_Stone_Sarcophagus"), -3.5f, 3.6f,
                        "QUAN TÀI ĐÁ GIA TỘC",
                        "Dòng văn bia bị cào xước từ bên trong: 'Khi năm linh hồn hội tụ trong bóng tối, dinh thự sẽ nuốt chửng mọi hơi thở.'"),
                    new PropPlacement(PropPath("Prop_Gargoyle_Statue"), 3.6f, 3.6f),
                    new PropPlacement(PropPath("Prop_Ruined_Pillar"), -3.6f, -3.5f),
                    new PropPlacement(PropPath("Prop_Grave_Cross"), 3.6f, -3.5f),
                    new PropPlacement(PropPath("Prop_Undead_Grave_A"), 2.2f, 4.4f),
                    new PropPlacement(PropPath("Prop_Undead_Grave_B"), -2.2f, -4.4f),
                    new PropPlacement(PropPath("Prop_Undead_Grave_C"), 4.6f, -1.6f),
                    new PropPlacement(PropPath("Prop_Undead_Bones_A"), -1.8f, 1.8f),
                    new PropPlacement(PropPath("Prop_Undead_Bones_B"), 1.9f, -1.9f),
                    new PropPlacement(PropPath("Prop_Undead_Bones_C"), -4.6f, 1.8f),
                    new PropPlacement(PropPath("Prop_Floor_SpikeTrap"), 0f, 0f)
                }
            );

            // 11. Room_MirrorRoom (StarVoid + 4 starry void variations + Haunted Mirror, Gothic Portal, Lich Statue [E], Void Altar, Purple Crystal, Floating Void Crystal & Rock, Candle Cluster, Banner, Pentagram)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_MirrorRoom.prefab",
                LoadWallTheme("WallTheme_MirrorRoom"),
                (x, y) =>
                {
                    int h = Mathf.Abs(x * 17 + y * 31) % 7;
                    if (h < mirrorVoidVariants.Length && mirrorVoidVariants[h] != null)
                        return mirrorVoidVariants[h];
                    return floorMirrorStarVoid;
                },
                new[]
                {
                    new PropPlacement(PropPath("Prop_Haunted_Mirror"), -3.8f, 3.2f),
                    new PropPlacement(PropPath("Prop_Gothic_Portal"), 3.6f, 3.6f),
                    new PropPlacement(PropPath("Prop_Void_Altar"), -3.6f, -3.5f),
                    new PropPlacement(PropPath("Prop_Purple_Crystal"), 3.6f, -3.5f),
                    new PropPlacement(PropPath("Prop_Lich_Statue"), 0f, 2.6f,
                        "TƯỢNG LICH CỔ ĐẠI",
                        "Năng lượng hư không ngân vang qua chiếc sọ đội vương miện. Mang đủ 3 vật phẩm dinh thự tới đây trong giai đoạn Ác Linh và nhấn [E] để mở khe phong ấn."),
                    new PropPlacement(PropPath("Prop_Candle_Cluster"), 2.2f, -2.2f),
                    new PropPlacement(PropPath("Prop_Gothic_Banner"), -4.7f, 1.8f),
                    new PropPlacement(PropPath("Prop_Pentagram_Circle"), 0f, -0.4f),
                    new PropPlacement(PropPath("Prop_Anim_VoidCrystal"), -2.4f, 1.6f),
                    new PropPlacement(PropPath("Prop_Anim_VoidRock"), 2.5f, 1.6f)
                }
            );
        }

        public static void UpgradeRoomSpecialVisuals()
        {
            Material litMaterial = ResolveSpriteLitMaterial();
            UpgradeLibrarySpecialVisuals(litMaterial);
            UpgradeCryptTorchVisuals(litMaterial);
            UpgradeWineCellarLeverAndLightVisuals(litMaterial);
            UpgradeMirrorRoomPortalFinaleVisuals(litMaterial);
        }

        private static void UpgradeLibrarySpecialVisuals(Material litMaterial)
        {
            string libPath = $"{RoomsPrefabsDir}/Room_Library.prefab";
            if (!File.Exists(libPath)) return;

            GameObject root = PrefabUtility.LoadPrefabContents(libPath);
            if (root == null) return;
            try
            {
                // 1. Replace invisible Light_Moonlight_Window with a visible Gothic Arched Window + moonlight Light2D
                // Positioned off-center on the North wall (-2.25, 5.2) so it clears Door_North (x in [-1..1]) in all 4 orientations!
                Transform moonTr = root.transform.Find("Light_Moonlight_Window");
                GameObject moonObj = moonTr != null ? moonTr.gameObject : new GameObject("Light_Moonlight_Window");
                moonObj.transform.SetParent(root.transform, false);
                moonObj.transform.SetAsFirstSibling();
                moonObj.transform.localPosition = new Vector3(-2.25f, 5.2f, 0f);

                Light2D moonLight = GetOrAdd<Light2D>(moonObj);
                moonLight.lightType = Light2D.LightType.Point;
                moonLight.color = new Color(0.65f, 0.82f, 1.0f, 1.0f);
                moonLight.intensity = 1.15f;
                moonLight.pointLightInnerRadius = 1.8f;
                moonLight.pointLightOuterRadius = 6.5f;
                moonLight.falloffIntensity = 0.5f;
                SetAllSortingLayersOnLight2D(moonLight);

                Sprite windowSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{PacksArtDir}/Architecture/Prop_Gothic_ArchedWindow.png");
                if (windowSprite != null)
                {
                    Transform visTr = moonObj.transform.Find("WindowVisual");
                    GameObject visObj = visTr != null ? visTr.gameObject : new GameObject("WindowVisual");
                    visObj.transform.SetParent(moonObj.transform, false);
                    visObj.transform.localPosition = Vector3.zero;
                    visObj.transform.localScale = new Vector3(1.25f, 1.25f, 1f);

                    SpriteRenderer sr = GetOrAdd<SpriteRenderer>(visObj);
                    sr.sprite = windowSprite;
                    sr.color = new Color(0.92f, 0.96f, 1.0f, 1.0f);
                    sr.sortingLayerName = "Props";
                    sr.sortingOrder = 1;
                    if (litMaterial != null) sr.sharedMaterial = litMaterial;

                    UprightPropVisual upright = GetOrAdd<UprightPropVisual>(visObj);
                    upright.LockWorldUpright = true;
                }

                // 2. Replace Square.png on LibraryBookcase_Trigger/ClueVisual with animated 11-frame Spectral Scholar (Reader1.png) + cold cyan Light2D!
                Transform triggerTr = root.transform.Find("LibraryBookcase_Trigger");
                if (triggerTr != null)
                {
                    Transform clueVisTr = triggerTr.Find("ClueVisual");
                    if (clueVisTr != null)
                    {
                        Sprite[] scholarFrames = LoadSprites(FrameSeries($"{PacksArtDir}/Scholar/Scholar_Reader_", 11));
                        SpriteRenderer clueSr = GetOrAdd<SpriteRenderer>(clueVisTr);
                        if (scholarFrames.Length > 0)
                        {
                            clueSr.sprite = scholarFrames[0];
                            clueSr.color = new Color(0.56f, 0.94f, 1.0f, 0.84f); // Translucent ghostly cyan Spectral Scholar
                            clueSr.sortingLayerName = "Props";
                            clueSr.sortingOrder = 3;
                            if (litMaterial != null) clueSr.sharedMaterial = litMaterial;

                            clueVisTr.localScale = new Vector3(1.15f, 1.15f, 1f);

                            SpriteFrameAnimator anim = GetOrAdd<SpriteFrameAnimator>(clueVisTr);
                            anim.Configure(scholarFrames, 6.0f, shouldLoop: true, autoPlay: true, randomOffset: false, rendererOverride: clueSr);
                            anim.ConfigureBob(true, 0.06f, 1.8f);

                            UprightPropVisual upright = GetOrAdd<UprightPropVisual>(clueVisTr);
                            upright.LockWorldUpright = true;

                            HauntedMansion.Events.RoomEventInteractable libEvent = GetOrAdd<HauntedMansion.Events.RoomEventInteractable>(clueVisTr);
                            libEvent.Configure("Library", 2.8f);

                            Transform scholarLightTr = clueVisTr.Find("SpectralScholarLight2D");
                            GameObject scholarLightObj = scholarLightTr != null ? scholarLightTr.gameObject : new GameObject("SpectralScholarLight2D");
                            scholarLightObj.transform.SetParent(clueVisTr, false);
                            scholarLightObj.transform.localPosition = Vector3.zero;
                            Light2D sLight = GetOrAdd<Light2D>(scholarLightObj);
                            sLight.lightType = Light2D.LightType.Point;
                            sLight.color = new Color(0.45f, 0.92f, 1.0f, 1.0f);
                            sLight.intensity = 1.05f;
                            sLight.pointLightInnerRadius = 0.6f;
                            sLight.pointLightOuterRadius = 3.8f;
                            sLight.falloffIntensity = 0.55f;
                            SetAllSortingLayersOnLight2D(sLight);
                        }
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(root, libPath);
                Debug.Log("[RoomGraphicsUpgradeUtility] Upgraded Room_Library with visible Moonlit Window & 11-frame Spectral Scholar.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpgradeCryptTorchVisuals(Material litMaterial)
        {
            string cryptPath = $"{RoomsPrefabsDir}/Room_Crypt.prefab";
            if (!File.Exists(cryptPath)) return;

            Sprite[] torchFrames = LoadSprites(FrameSeries($"{PacksArtDir}/Fire/Anim_Torch_Wall_", 6));
            GameObject root = PrefabUtility.LoadPrefabContents(cryptPath);
            if (root == null) return;
            try
            {
                Color torchColor = new Color(1.0f, 0.55f, 0.16f, 1.0f);
                ConfigureVisibleCryptTorch(root.transform, "Light_Crypt_Torch_Left", new Vector3(-3.5f, 2.0f, 0f), torchColor, torchFrames, litMaterial);
                ConfigureVisibleCryptTorch(root.transform, "Light_Crypt_Torch_Right", new Vector3(3.5f, 2.0f, 0f), torchColor, torchFrames, litMaterial);

                PrefabUtility.SaveAsPrefabAsset(root, cryptPath);
                Debug.Log("[RoomGraphicsUpgradeUtility] Upgraded Room_Crypt with 2 visible animated wall torches (exact TorchFlicker2D count = 2).");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ConfigureVisibleCryptTorch(Transform parent, string objName, Vector3 localPos, Color color, Sprite[] frames, Material litMaterial)
        {
            Transform existing = parent.Find(objName);
            GameObject obj = existing != null ? existing.gameObject : new GameObject(objName);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;

            Light2D light = GetOrAdd<Light2D>(obj);
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = 1.25f;
            light.pointLightInnerRadius = 1.0f;
            light.pointLightOuterRadius = 5.0f;
            light.falloffIntensity = 0.58f;
            SetAllSortingLayersOnLight2D(light);

            TorchFlicker2D flicker = GetOrAdd<TorchFlicker2D>(obj);
            flicker.Configure(1.25f, 0.25f, 8.5f, color);

            if (frames != null && frames.Length > 0)
            {
                Transform visTr = obj.transform.Find("TorchVisual");
                GameObject visObj = visTr != null ? visTr.gameObject : new GameObject("TorchVisual");
                visObj.transform.SetParent(obj.transform, false);
                visObj.transform.localPosition = Vector3.zero;
                visObj.transform.localScale = new Vector3(1.1f, 1.1f, 1f);

                SpriteRenderer sr = GetOrAdd<SpriteRenderer>(visObj);
                sr.sprite = frames[0];
                sr.color = Color.white;
                sr.sortingLayerName = "Props";
                sr.sortingOrder = 3;
                if (litMaterial != null) sr.sharedMaterial = litMaterial;

                SpriteFrameAnimator anim = GetOrAdd<SpriteFrameAnimator>(visObj);
                anim.Configure(frames, 8.5f, shouldLoop: true, autoPlay: true, randomOffset: true, rendererOverride: sr);

                UprightPropVisual upright = GetOrAdd<UprightPropVisual>(visObj);
                upright.LockWorldUpright = true;
            }
        }

        private static void UpgradeWineCellarLeverAndLightVisuals(Material litMaterial)
        {
            string cellarPath = $"{RoomsPrefabsDir}/Room_WineCellar.prefab";
            if (!File.Exists(cellarPath)) return;

            Sprite[] leverFrames = LoadSprites(FrameSeries($"{PacksArtDir}/Levers/Lever_Frame_", 5));
            GameObject root = PrefabUtility.LoadPrefabContents(cellarPath);
            if (root == null) return;
            try
            {
                // 1. Fix CandleLight (and any other Light2D) sorting layers in Room_WineCellar
                foreach (Light2D l in root.GetComponentsInChildren<Light2D>(true))
                {
                    SetAllSortingLayersOnLight2D(l);
                }

                // 2. Wire 5-frame wall lever sprites onto Lever (leverHandle) + keep upright across room rotations
                WineCellarTrap trap = root.GetComponentInChildren<WineCellarTrap>(true);
                if (trap != null && leverFrames.Length > 0)
                {
                    SerializedObject so = new SerializedObject(trap);
                    Transform leverHandle = so.FindProperty("leverHandle")?.objectReferenceValue as Transform;
                    if (leverHandle != null)
                    {
                        leverHandle.localRotation = Quaternion.identity;
                        leverHandle.localScale = new Vector3(1.0f, 1.0f, 1f);

                        SpriteRenderer leverSr = GetOrAdd<SpriteRenderer>(leverHandle);
                        leverSr.sprite = leverFrames[0];
                        leverSr.color = Color.white;
                        leverSr.sortingLayerName = "Props";
                        leverSr.sortingOrder = 3;
                        if (litMaterial != null) leverSr.sharedMaterial = litMaterial;

                        UprightPropVisual upright = GetOrAdd<UprightPropVisual>(leverHandle);
                        upright.LockWorldUpright = true;

                        so.FindProperty("leverRenderer").objectReferenceValue = leverSr;
                        SerializedProperty framesProp = so.FindProperty("leverFrames");
                        framesProp.arraySize = leverFrames.Length;
                        for (int i = 0; i < leverFrames.Length; i++)
                        {
                            framesProp.GetArrayElementAtIndex(i).objectReferenceValue = leverFrames[i];
                        }
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(root, cellarPath);
                Debug.Log("[RoomGraphicsUpgradeUtility] Upgraded Room_WineCellar with 5-frame wall lever & fixed CandleLight sorting layers.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpgradeMirrorRoomPortalFinaleVisuals(Material litMaterial)
        {
            string mirrorPath = $"{RoomsPrefabsDir}/Room_MirrorRoom.prefab";
            if (!File.Exists(mirrorPath)) return;

            Sprite[] doorFrames = LoadSprites(FrameSeries($"{PacksArtDir}/DarkDimension/PortalDoor_Frame_", 4));
            Sprite vortexSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{PacksArtDir}/DarkDimension/FX_Purple_Vortex.png");

            GameObject root = PrefabUtility.LoadPrefabContents(mirrorPath);
            if (root == null) return;
            try
            {
                MirrorRoomRitual ritual = GetOrAdd<MirrorRoomRitual>(root);

                Transform portalTr = root.transform.Find("MirrorPortalFinale");
                GameObject portalObj = portalTr != null ? portalTr.gameObject : new GameObject("MirrorPortalFinale");
                portalObj.transform.SetParent(root.transform, false);
                // Positioned off-center on the North wall (-2.25, 5.15) so it never overlaps rotated doorways in any orientation!
                portalObj.transform.localPosition = new Vector3(-2.25f, 5.15f, 0f);
                portalObj.transform.localRotation = Quaternion.identity;
                portalObj.transform.localScale = Vector3.one;

                // Stone-arched wooden double door (!doorA_2.png)
                Transform doorTr = portalObj.transform.Find("PortalArchDoor");
                GameObject doorObj = doorTr != null ? doorTr.gameObject : new GameObject("PortalArchDoor");
                doorObj.transform.SetParent(portalObj.transform, false);
                doorObj.transform.localPosition = Vector3.zero;
                doorObj.transform.localScale = new Vector3(0.82f, 0.82f, 1f);

                SpriteRenderer doorSr = GetOrAdd<SpriteRenderer>(doorObj);
                if (doorFrames.Length > 0) doorSr.sprite = doorFrames[0];
                doorSr.color = Color.white;
                doorSr.sortingLayerName = "Props";
                doorSr.sortingOrder = 1;
                if (litMaterial != null) doorSr.sharedMaterial = litMaterial;
                (GetOrAdd<UprightPropVisual>(doorObj)).LockWorldUpright = true;

                // Composite glowing purple magic vortex inside the arch (persistent Sprite-Unlit material so it glows cleanly!)
                Material unlitSpriteMat = EnsurePersistentUnlitMaterial("Assets/_Game/Art/Materials/Mat_SpriteUnlit.mat", null);
                Texture2D particleTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PacksArtDir}/DarkDimension/FX_PortalParticle.png");
                Material particleMat = EnsurePersistentUnlitMaterial("Assets/_Game/Art/Materials/Mat_PortalSwirlParticle.mat", particleTex);

                Transform vortexTr = portalObj.transform.Find("PortalPurpleVortex");
                GameObject vortexObj = vortexTr != null ? vortexTr.gameObject : new GameObject("PortalPurpleVortex");
                vortexObj.transform.SetParent(portalObj.transform, false);
                vortexObj.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                vortexObj.transform.localScale = new Vector3(0.75f, 0.75f, 1f);

                SpriteRenderer vortexSr = GetOrAdd<SpriteRenderer>(vortexObj);
                vortexSr.sprite = vortexSprite;
                vortexSr.color = new Color(0.86f, 0.45f, 1.0f, 0.92f);
                vortexSr.sortingLayerName = "Props";
                vortexSr.sortingOrder = 2;
                if (unlitSpriteMat != null) vortexSr.sharedMaterial = unlitSpriteMat;
                vortexSr.enabled = false;

                // Purple arcane Light2D
                Transform pLightTr = portalObj.transform.Find("PortalArcaneLight2D");
                GameObject pLightObj = pLightTr != null ? pLightTr.gameObject : new GameObject("PortalArcaneLight2D");
                pLightObj.transform.SetParent(portalObj.transform, false);
                pLightObj.transform.localPosition = Vector3.zero;
                Light2D pLight = GetOrAdd<Light2D>(pLightObj);
                pLight.lightType = Light2D.LightType.Point;
                pLight.color = new Color(0.76f, 0.34f, 1.0f, 1.0f);
                pLight.intensity = 0.85f;
                pLight.pointLightInnerRadius = 0.8f;
                pLight.pointLightOuterRadius = 4.4f;
                pLight.falloffIntensity = 0.55f;
                SetAllSortingLayersOnLight2D(pLight);

                // Swirling purple particles (persistent unlit soft-particle material asset — never null!)
                Transform psTr = portalObj.transform.Find("PortalSwirlParticles");
                GameObject psObj = psTr != null ? psTr.gameObject : new GameObject("PortalSwirlParticles");
                psObj.transform.SetParent(portalObj.transform, false);
                psObj.transform.localPosition = Vector3.zero;
                ParticleSystem ps = GetOrAdd<ParticleSystem>(psObj);
                var main = ps.main;
                main.playOnAwake = false;
                main.loop = true;
                main.startLifetime = 0.9f;
                main.startSpeed = 1.6f;
                main.startSize = 0.22f;
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.75f, 0.30f, 1.0f, 0.95f),
                    new Color(0.45f, 0.88f, 1.0f, 0.85f));
                var emission = ps.emission;
                emission.rateOverTime = 26f;
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 0.75f;
                ParticleSystemRenderer psr = psObj.GetComponent<ParticleSystemRenderer>();
                if (psr != null)
                {
                    psr.sortingLayerName = "Props";
                    psr.sortingOrder = 4;
                    if (particleMat != null)
                        psr.sharedMaterial = particleMat;
                }

                // Wire serialized portal fields on MirrorRoomRitual
                ritual.ConfigurePortalVisuals(doorSr, doorFrames, vortexSr, pLight, ps);
                SerializedObject so = new SerializedObject(ritual);
                so.FindProperty("portalDoorRenderer").objectReferenceValue = doorSr;
                SerializedProperty dfProp = so.FindProperty("portalDoorFrames");
                dfProp.arraySize = doorFrames.Length;
                for (int i = 0; i < doorFrames.Length; i++)
                    dfProp.GetArrayElementAtIndex(i).objectReferenceValue = doorFrames[i];
                so.FindProperty("portalVortexRenderer").objectReferenceValue = vortexSr;
                so.FindProperty("portalLight").objectReferenceValue = pLight;
                so.FindProperty("portalParticles").objectReferenceValue = ps;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, mirrorPath);
                Debug.Log("[RoomGraphicsUpgradeUtility] Upgraded Room_MirrorRoom with 4-frame !$doorA_2 + purple vortex finale.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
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

                        if (!string.IsNullOrEmpty(p.loreText))
                        {
                            InspectableLoreProp loreProp = GetOrAdd<InspectableLoreProp>(inst);
                            loreProp.Configure(p.loreTitle, p.loreText, 2.6f);
                        }
                    }
                }

                // 5. Wire Betrayal-style RoomEventInteractable onto the themed prop of the 7 Event Rooms
                string prefabFileName = Path.GetFileNameWithoutExtension(roomPrefabPath);
                string roomEventKey = prefabFileName.StartsWith("Room_") ? prefabFileName.Substring(5) : prefabFileName;
                if (HauntedMansion.Events.RoomEventCatalog.TryGetEvent(roomEventKey, out HauntedMansion.Events.RoomEventDefinition evtDef))
                {
                    Transform targetProp = null;
                    foreach (Transform t in roomRoot.GetComponentsInChildren<Transform>(true))
                    {
                        if (t != null && !string.IsNullOrEmpty(evtDef.targetPropName) &&
                            t.name.IndexOf(evtDef.targetPropName, System.StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            targetProp = t;
                            break;
                        }
                    }
                    if (targetProp != null)
                    {
                        HauntedMansion.Events.RoomEventInteractable evtComp = GetOrAdd<HauntedMansion.Events.RoomEventInteractable>(targetProp);
                        evtComp.Configure(evtDef.roomKey, 2.8f);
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

        private static Sprite[] LoadSprites(string[] paths)
        {
            List<Sprite> result = new List<Sprite>();
            if (paths == null) return result.ToArray();
            foreach (string p in paths)
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                if (s != null) result.Add(s);
            }
            return result.ToArray();
        }

        private static string PropPath(string prefabName) => $"{PropsPrefabsDir}/{prefabName}.prefab";

        private static TileBase LoadFloorTile(string tileName) =>
            AssetDatabase.LoadAssetAtPath<TileBase>($"{FloorTilesDir}/{tileName}.asset");

        private static WallThemeSO LoadWallTheme(string themeName) =>
            AssetDatabase.LoadAssetAtPath<WallThemeSO>($"{WallThemesDataDir}/{themeName}.asset");

        private static Material EnsurePersistentUnlitMaterial(string matAssetPath, Texture2D mainTex)
        {
            string dir = Path.GetDirectoryName(matAssetPath)?.Replace("\\", "/");
            if (!string.IsNullOrEmpty(dir))
                EnsureFolder(dir);

            Shader unlitShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                              ?? Shader.Find("Sprites/Default");
            if (unlitShader == null)
                return null;

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matAssetPath);
            if (mat == null)
            {
                mat = new Material(unlitShader);
                AssetDatabase.CreateAsset(mat, matAssetPath);
            }
            else if (mat.shader != unlitShader)
            {
                mat.shader = unlitShader;
            }

            if (mainTex != null)
            {
                mat.mainTexture = mainTex;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material ResolveSpriteLitMaterial()
        {
            string matPath = AssetDatabase.GUIDToAssetPath(SpriteLitDefaultGuid);
            if (!string.IsNullOrEmpty(matPath))
            {
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat != null)
                    return mat;
            }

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

        private static T GetOrAdd<T>(GameObject obj) where T : Component
        {
            T comp = obj.GetComponent<T>();
            if (comp == null) comp = obj.AddComponent<T>();
            return comp;
        }

        private static T GetOrAdd<T>(Component host) where T : Component
        {
            return GetOrAdd<T>(host.gameObject);
        }    }
}
#endif
