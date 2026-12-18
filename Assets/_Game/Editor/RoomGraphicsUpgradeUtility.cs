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
    // Tiện ích Editor chạy toàn bộ quy trình nâng cấp đồ họa phòng:
    // - Nhập asset pixel-art (PPU=32, Point, Uncompressed) cho phòng và gói asset
    // - Sinh các Tile sàn/lối đi và tường, cùng đủ 11 ScriptableObject WallThemeSO
    // - Tạo prefab đạo cụ có gắn sẵn Light2D (URP 2D), TorchFlicker2D và SpriteFrameAnimator
    // - Nâng cấp cả 11 phòng đặc trưng theo chiến lược A (reskin tường theo hướng thế giới)
    // - Bố trí đạo cụ kể chuyện theo lớp, bẫy, rương/cần gạt/cổng/học giả ma và chuẩn hóa layer ánh sáng
    public static class RoomGraphicsUpgradeUtility
    {
        // Chỉ số layer vật lý dành cho đạo cụ và GUID mặc định của material Sprite-Lit-Default (URP 2D)
        private const int PropsLayer = 8;
        private const string SpriteLitDefaultGuid = "a97c105638bdf8b4a8650670310a4cd3";

        // Đường dẫn thư mục chứa ảnh gốc (đạo cụ, gói asset, sàn, tường)
        private const string ImportedPropsArtDir = "Assets/_Game/Art/Props/Imported";
        private const string ExtractedPropsArtDir = "Assets/_Game/Art/Props/Extracted";
        private const string LegacyPropsArtDir = "Assets/_Game/Art/Props";
        private const string PacksArtDir = "Assets/_Game/Art/Packs";
        private const string FloorsArtDir = "Assets/_Game/Art/Themes/Floors";
        private const string WallsArtDir = "Assets/_Game/Art/Themes/Walls";

        // Đường dẫn thư mục lưu Tile, dữ liệu chủ đề tường và Prefab đầu ra
        private const string FloorTilesDir = "Assets/_Game/Tiles/Themes/Floors";
        private const string WallTilesDir = "Assets/_Game/Tiles/Themes/Walls";
        private const string WallThemesDataDir = "Assets/_Game/Data/WallThemes";
        private const string PropsPrefabsDir = "Assets/_Game/Prefabs/Props";
        private const string RoomsPrefabsDir = "Assets/_Game/Prefabs/Rooms";
        private const string ItemsPrefabsDir = "Assets/_Game/Prefabs/Items";

        // Đường dẫn tới các asset có sẵn dùng riêng cho từng phòng hoặc bẫy
        private const string LibraryCarpetTilePath = "Assets/_Game/Art/Tiles/Tile_Carpet_Library.asset";
        private const string WineCarpetTilePath = "Assets/_Game/Art/Tiles/Tile_Carpet_Floor_Wine.asset";
        private const string DoubleWineBarrelsPrefabPath = "Assets/_Game/Prefabs/Props/DoubleWineBarrels.prefab";
        private const string ChandelierTrapPrefabPath = "Assets/_Game/Prefabs/Trap_Chandelier.prefab";

        // Cấu hình thông số nguồn sáng Light2D gắn kèm lên prefab đạo cụ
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

            // Tạo cấu hình ánh sáng tĩnh (không nhấp nháy)
            public static LightSpec Static(Color color, float intensity, float innerR, float outerR, float falloff = 0.55f, float offsetY = 0f)
            {
                // Trả về cấu hình bật đèn với độ lệch trục Y và tắt hiệu ứng flicker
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

            // Tạo cấu hình ánh sáng nhấp nháy (phù hợp lửa, nến, đuốc, bình giả kim)
            public static LightSpec Flickering(Color color, float intensity, float innerR, float outerR, float flickerRange = 0.22f, float flickerSpeed = 8.0f, float offsetY = 0.1f)
            {
                // Trả về cấu hình bật đèn với falloff mặc định 0.55 và bật thông số flicker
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

        // Cấu hình đầy đủ để sinh một prefab đạo cụ (sprite, collider, sorting, đèn, hoạt ảnh)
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

            // Tạo cấu hình đạo cụ đặc (có BoxCollider2D chặn di chuyển ở layer Props)
            public static PropSpec Solid(string name, string spritePath, float scale, float colW, float colH, float colOffsetY = -0.2f, LightSpec light = default)
            {
                // Khởi tạo collider dạng rắn với offset theo trục Y để chân đế khớp góc nhìn top-down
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

            // Tạo cấu hình đạo cụ trang trí không chặn đường (không gắn collider)
            public static PropSpec NonBlocking(string name, string spritePath, float scale, string sortingLayer, int sortingOrder, LightSpec light = default)
            {
                // Thiết lập sorting layer/order tùy chỉnh (ví dụ Floor, Props hoặc Foreground) và bỏ qua collider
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

            // Tạo cấu hình đạo cụ không chặn đường nhưng có chuỗi frame hoạt ảnh và tùy chọn nhấp nhô (bob)
            public static PropSpec AnimatedNonBlocking(string name, string[] framePaths, float scale, float fps, string sortingLayer, int sortingOrder, LightSpec light = default, bool bob = false, float bobAmp = 0.08f)
            {
                // Lấy frame đầu tiên làm sprite tĩnh mặc định nếu mảng đường dẫn hợp lệ, ngược lại để chuỗi rỗng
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

            // Tạo cấu hình bẫy hoa độc trong Nhà Kính (trigger collider + gắn script ToxicFlowerHazard + ánh sáng đỏ)
            public static PropSpec ToxicHazard(string name, string spritePath, float scale)
            {
                // Trả về đạo cụ dạng trigger 1x1 nằm dưới nhân vật (order -1) kèm ánh sáng cảnh báo màu đỏ hồng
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

        // Mô tả vị trí đặt một đạo cụ trong phòng kèm tiêu đề và nội dung ghi chú lore tùy chọn
        private struct PropPlacement
        {
            public string prefabPath;
            public Vector3 localPosition;
            public string loreTitle;
            public string loreText;

            // Khởi tạo thông tin đặt đạo cụ theo tọa độ cục bộ (x, y) và dữ liệu lore (nếu là vật thể đọc được)
            public PropPlacement(string prefabPath, float x, float y, string loreTitle = null, string loreText = null)
            {
                // Gán đường dẫn prefab, vị trí Z=0 và thông tin lore
                this.prefabPath = prefabPath;
                this.localPosition = new Vector3(x, y, 0f);
                this.loreTitle = loreTitle;
                this.loreText = loreText;
            }
        }

        // Danh sách tên 11 chủ đề tường tương ứng các phòng trong dinh thự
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

        // 8 hướng tường chuẩn (4 cạnh chính và 4 góc) dùng để tạo tile tường xoay theo hướng thế giới
        private static readonly string[] WallDirections = new[]
        {
            "N", "S", "E", "W", "NW", "NE", "SW", "SE"
        };

        // Điểm chạy chính từ menu Unity: thực thi tuần tự toàn bộ pipeline nâng cấp đồ họa 11 phòng
        [MenuItem("Tools/Haunted Mansion/Upgrade Room Graphics (Import + Themes + Props)")]
        public static void UpgradeAllRoomGraphics()
        {
            // Ghi log bắt đầu và làm mới AssetDatabase để nhận diện các file ảnh mới nhất trên ổ đĩa
            Debug.Log("[RoomGraphicsUpgradeUtility] Starting Room Graphics Upgrade pipeline (11 rooms + Lighting + Packs)...");

            AssetDatabase.Refresh();

            // Bước 1: Chuẩn hóa cài đặt import pixel-art (PPU=32, Point, Uncompressed, FullRect, pivot Center)
            ConfigureArtImportSettings();

            // Bước 2: Đảm bảo prefab Room_Study tồn tại làm phòng đặc trưng thứ 11
            EnsureStudyRoomPrefabExists();

            // Bước 3: Sinh các Tile asset cho sàn và lối đi
            GenerateFloorTileAssets();

            // Bước 4: Sinh Tile tường (11 chủ đề x 8 hướng) và 11 asset WallThemeSO
            GenerateWallThemesAndTiles();

            // Bước 5: Sinh hoặc cập nhật toàn bộ prefab đạo cụ (13 hero prop, hiệu ứng lửa/ma thuật, gói asset phụ)
            GeneratePropPrefabs();

            // Bước 6: Nâng cấp các prefab ItemPickup (Pistol, Armor, LeatherShoes) với hình ảnh rương kho báu 5 frame
            UpgradeItemPickupPrefabsWithChests();

            // Bước 7: Áp dụng WallThemeSO (chiến lược A), vẽ sàn/lối đi nhiều lớp và đặt đạo cụ cho 11 phòng
            UpgradeAllBespokeRooms();

            // Bước 8: Nâng cấp hình ảnh tương tác riêng (Học giả ma, cửa sổ trăng, đuốc hầm mộ, cần gạt hầm rượu, cổng Mirror Room)
            UpgradeRoomSpecialVisuals();

            // Bước 9: Đồng bộ sorting layer cho mọi Light2D (như CandleLight) trên prefab bẫy đèn chùm độc lập
            FixAllLightsSortingLayersInPrefab(ChandelierTrapPrefabPath);

            // Lưu toàn bộ thay đổi asset xuống ổ đĩa và làm mới Project view
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[RoomGraphicsUpgradeUtility] Room Graphics Upgrade pipeline COMPLETED successfully!");
        }

        // Quét toàn bộ thư mục art liên quan và chuẩn hóa cài đặt import cho tất cả file PNG
        public static void ConfigureArtImportSettings()
        {
            // Gom danh sách thư mục cần quét đệ quy để chuẩn hóa sprite pixel-art
            string[] folders = new[]
            {
                ImportedPropsArtDir,
                ExtractedPropsArtDir,
                PacksArtDir,
                FloorsArtDir,
                WallsArtDir
            };

            // Biến đếm số lượng texture thực sự cần reimport
            int reimportedCount = 0;
            foreach (string folder in folders)
            {
                // Bỏ qua nếu thư mục chưa tồn tại trong project
                if (!Directory.Exists(folder))
                    continue;

                // Lấy mọi file .png trong thư mục hiện tại và các thư mục con
                string[] pngFiles = Directory.GetFiles(folder, "*.png", SearchOption.AllDirectories);
                foreach (string rawPath in pngFiles)
                {
                    // Đổi dấu phân cách Windows sang '/' theo chuẩn đường dẫn asset của Unity
                    string assetPath = rawPath.Replace("\\", "/");
                    // Tăng biến đếm nếu texture có thay đổi cấu hình và đã được reimport
                    if (ConfigureSingleSpriteImporter(assetPath))
                        reimportedCount++;
                }
            }

            // Cấu hình thêm hai texture đạo cụ cũ còn nằm ngoài thư mục Imported/Extracted
            if (ConfigureSingleSpriteImporter($"{LegacyPropsArtDir}/Prop_CastIronStove_Front.png")) reimportedCount++;
            if (ConfigureSingleSpriteImporter($"{LegacyPropsArtDir}/Prop_Cabinet_Front.png")) reimportedCount++;

            // Chỉ ghi log khi có ít nhất một file được cập nhật lại
            if (reimportedCount > 0)
            {
                Debug.Log($"[RoomGraphicsUpgradeUtility] Configured and reimported {reimportedCount} sprite textures (PPU=32, Point, Uncompressed).");
            }
        }

        // Chuẩn hóa TextureImporter cho một file ảnh PNG đơn lẻ theo chuẩn pixel-art của game
        private static bool ConfigureSingleSpriteImporter(string assetPath)
        {
            // Bỏ qua nếu đường dẫn không tồn tại trên đĩa
            if (!File.Exists(assetPath))
                return false;

            // Lấy TextureImporter; nếu chưa có metadata import thì ép Unity import lại một lần
            TextureImporter ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null)
            {
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                // Vẫn không lấy được importer thì dừng sớm và báo không thay đổi
                if (ti == null)
                    return false;
            }

            // Theo dõi xem có thông số nào khác chuẩn cần ghi lại hay không
            bool changed = false;
            // Ép loại texture về Sprite
            if (ti.textureType != TextureImporterType.Sprite)
            {
                ti.textureType = TextureImporterType.Sprite;
                changed = true;
            }
            // Ép chế độ cắt sprite là Single (một ảnh cho một sprite)
            if (ti.spriteImportMode != SpriteImportMode.Single)
            {
                ti.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }
            // Cố định Pixels Per Unit bằng 32 để đồng bộ kích thước thế giới và ô Tilemap
            if (!Mathf.Approximately(ti.spritePixelsPerUnit, 32f))
            {
                ti.spritePixelsPerUnit = 32f;
                changed = true;
            }
            // Dùng bộ lọc Point (không làm mờ) để giữ sắc nét pixel-art
            if (ti.filterMode != FilterMode.Point)
            {
                ti.filterMode = FilterMode.Point;
                changed = true;
            }
            // Tắt nén ảnh để không phát sinh nhiễu màu trên sprite nhỏ
            if (ti.textureCompression != TextureImporterCompression.Uncompressed)
            {
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                changed = true;
            }
            // Tắt mipmap để sprite 2D không bị mờ khi thu nhỏ camera
            if (ti.mipmapEnabled)
            {
                ti.mipmapEnabled = false;
                changed = true;
            }

            // Đọc cấu hình sprite chi tiết để ép mesh dạng FullRect và tâm pivot giữa ảnh
            TextureImporterSettings settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            // Dùng FullRect tránh sai lệch biên UV/tile khi render Tilemap
            if (settings.spriteMeshType != SpriteMeshType.FullRect)
            {
                settings.spriteMeshType = SpriteMeshType.FullRect;
                changed = true;
            }
            // Đưa pivot về đúng chính giữa (0.5, 0.5) để dễ xoay và căn vị trí đạo cụ
            if (settings.spriteAlignment != (int)SpriteAlignment.Center || settings.spritePivot != new Vector2(0.5f, 0.5f))
            {
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spritePivot = new Vector2(0.5f, 0.5f);
                changed = true;
            }

            // Chỉ lưu và reimport nếu thực sự có thay đổi để tiết kiệm thời gian Editor
            if (changed)
            {
                ti.SetTextureSettings(settings);
                ti.SaveAndReimport();
            }

            // Trả về true nếu file đã bị sửa cấu hình và reimport
            return changed;
        }

        // Đảm bảo prefab Room_Study.prefab tồn tại (sao chép từ Room_T nếu thiếu) và cấu hình đúng RoomZone/Tilemap
        public static void EnsureStudyRoomPrefabExists()
        {
            string studyPath = $"{RoomsPrefabsDir}/Room_Study.prefab";
            // Nếu chưa có Room_Study.prefab thì nhân bản từ mẫu Room_T.prefab (bố cục chữ T 3 cửa)
            if (!File.Exists(studyPath))
            {
                string templatePath = $"{RoomsPrefabsDir}/Room_T.prefab";
                // Báo lỗi và dừng nếu thiếu prefab mẫu
                if (!File.Exists(templatePath))
                {
                    Debug.LogError("[RoomGraphicsUpgradeUtility] Cannot create Room_Study.prefab: missing Room_T.prefab template!");
                    return;
                }

                // Thực hiện sao chép asset; báo lỗi và dừng nếu thất bại
                if (!AssetDatabase.CopyAsset(templatePath, studyPath))
                {
                    Debug.LogError("[RoomGraphicsUpgradeUtility] Failed to copy Room_T.prefab to Room_Study.prefab.");
                    return;
                }
                AssetDatabase.ImportAsset(studyPath, ImportAssetOptions.ForceUpdate);
                Debug.Log("[RoomGraphicsUpgradeUtility] Created new bespoke room prefab: Room_Study.prefab (3-door T layout).");
            }

            // Mở nội dung prefab Room_Study để chỉnh sửa trực tiếp
            GameObject root = PrefabUtility.LoadPrefabContents(studyPath);
            if (root == null) return;
            try
            {
                // Cập nhật tên gốc và thông số vùng phòng (RoomZone) thành phòng Study bình thường
                root.name = "Room_Study";
                RoomZone rz = root.GetComponentInChildren<RoomZone>(true);
                if (rz != null)
                {
                    rz.roomName = "Study";
                    rz.roomType = RoomType.Normal;
                    rz.IsSafeFoyerZone = false;
                }

                // Đảm bảo có sẵn Tilemap_Props (để trống) cho đồng nhất cấu trúc với các phòng đặc trưng khác
                Transform grid = root.transform.Find("Grid");
                if (grid != null && grid.Find("Tilemap_Props") == null)
                {
                    GameObject propsTm = new GameObject("Tilemap_Props");
                    propsTm.transform.SetParent(grid, false);
                    propsTm.AddComponent<Tilemap>();
                    TilemapRenderer tr = propsTm.AddComponent<TilemapRenderer>();
                    tr.sortingLayerName = "Props";
                    Material litMat = ResolveSpriteLitMaterial();
                    // Gán material nhận ánh sáng 2D nếu tìm thấy
                    if (litMat != null) tr.sharedMaterial = litMat;
                }

                // Đảm bảo tất cả TilemapRenderer (sàn, tường, đạo cụ) đều dùng URP 2D Sprite-Lit-Default
                Material litMaterial = ResolveSpriteLitMaterial();
                if (litMaterial != null)
                {
                    foreach (TilemapRenderer tr in root.GetComponentsInChildren<TilemapRenderer>(true))
                    {
                        tr.sharedMaterial = litMaterial;
                    }
                }

                // Lưu thay đổi trở lại file prefab
                PrefabUtility.SaveAsPrefabAsset(root, studyPath);
            }
            finally
            {
                // Giải phóng bản sao prefab tạm trong bộ nhớ dù có lỗi hay không
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Tạo hoặc cập nhật các asset Tile cho toàn bộ ảnh PNG nằm ở cấp đầu thư mục sàn
        public static void GenerateFloorTileAssets()
        {
            // Tạo thư mục đầu ra nếu chưa có; bỏ qua nếu thư mục ảnh sàn không tồn tại
            EnsureFolder(FloorTilesDir);
            if (!Directory.Exists(FloorsArtDir))
                return;

            // Chỉ quét các file .png ở thư mục gốc sàn (không đi sâu vào thư mục con)
            string[] pngs = Directory.GetFiles(FloorsArtDir, "*.png", SearchOption.TopDirectoryOnly);
            foreach (string rawPath in pngs)
            {
                string pngPath = rawPath.Replace("\\", "/");
                string name = Path.GetFileNameWithoutExtension(pngPath);
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
                // Cảnh báo và bỏ qua nếu file PNG chưa được import đúng thành Sprite
                if (sprite == null)
                {
                    Debug.LogWarning($"[RoomGraphicsUpgradeUtility] Missing Sprite at {pngPath}");
                    continue;
                }

                // Tạo tile sàn không có collider vì người chơi đi trên bề mặt này
                string tilePath = $"{FloorTilesDir}/{name}.asset";
                CreateOrUpdateTileAsset(tilePath, sprite, Tile.ColliderType.None);
            }
        }

        // Sinh 8 Tile tường (collider Grid) và 1 asset WallThemeSO cho mỗi chủ đề trong 11 phòng
        public static void GenerateWallThemesAndTiles()
        {
            // Đảm bảo hai thư mục chứa Tile tường và dữ liệu ScriptableObject đã tồn tại
            EnsureFolder(WallTilesDir);
            EnsureFolder(WallThemesDataDir);

            foreach (string themeName in WallThemeNames)
            {
                string artFolder = $"{WallsArtDir}/{themeName}";
                // Cảnh báo và bỏ qua chủ đề này nếu thiếu thư mục ảnh gốc
                if (!Directory.Exists(artFolder))
                {
                    Debug.LogWarning($"[RoomGraphicsUpgradeUtility] Missing wall theme folder: {artFolder}");
                    continue;
                }

                // Chuẩn bị thư mục lưu 8 Tile tương ứng 8 hướng của chủ đề hiện tại
                string tileFolder = $"{WallTilesDir}/{themeName}";
                EnsureFolder(tileFolder);

                // Từ điển ánh xạ mã hướng ("N", "S", ...) sang asset Tile đã tạo
                Dictionary<string, Tile> dirTiles = new Dictionary<string, Tile>();
                foreach (string dir in WallDirections)
                {
                    string pngPath = $"{artFolder}/{themeName}_{dir}.png";
                    Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
                    // Cảnh báo và bỏ qua hướng bị thiếu sprite
                    if (sprite == null)
                    {
                        Debug.LogWarning($"[RoomGraphicsUpgradeUtility] Missing wall sprite: {pngPath}");
                        continue;
                    }

                    // Tạo tile tường với ColliderType.Grid để chặn va chạm đúng theo ô lưới
                    string tilePath = $"{tileFolder}/{themeName}_{dir}.asset";
                    Tile tile = CreateOrUpdateTileAsset(tilePath, sprite, Tile.ColliderType.Grid);
                    dirTiles[dir] = tile;
                }

                // Nạp hoặc khởi tạo mới ScriptableObject WallThemeSO cho chủ đề
                string soPath = $"{WallThemesDataDir}/{themeName}.asset";
                WallThemeSO themeSO = AssetDatabase.LoadAssetAtPath<WallThemeSO>(soPath);
                if (themeSO == null)
                {
                    themeSO = ScriptableObject.CreateInstance<WallThemeSO>();
                    AssetDatabase.CreateAsset(themeSO, soPath);
                }

                // Lấy an toàn 8 tile hướng từ từ điển (null nếu hướng đó bị thiếu)
                dirTiles.TryGetValue("N", out Tile n);
                dirTiles.TryGetValue("S", out Tile s);
                dirTiles.TryGetValue("E", out Tile e);
                dirTiles.TryGetValue("W", out Tile w);
                dirTiles.TryGetValue("NW", out Tile nw);
                dirTiles.TryGetValue("NE", out Tile ne);
                dirTiles.TryGetValue("SW", out Tile sw);
                dirTiles.TryGetValue("SE", out Tile se);

                // Gán đủ 4 cạnh và 4 góc tường vào asset WallThemeSO
                themeSO.northWall = n;
                themeSO.southWall = s;
                themeSO.eastWall = e;
                themeSO.westWall = w;
                themeSO.northWestCorner = nw;
                themeSO.northEastCorner = ne;
                themeSO.southWestCorner = sw;
                themeSO.southEastCorner = se;

                // Đánh dấu bẩn để Unity ghi thay đổi khi gọi SaveAssets
                EditorUtility.SetDirty(themeSO);
            }
        }

        // Tạo mới hoặc cập nhật một asset Tile với sprite, màu trắng mặc định và loại collider chỉ định
        private static Tile CreateOrUpdateTileAsset(string tilePath, Sprite sprite, Tile.ColliderType colliderType)
        {
            // Nạp Tile cũ nếu đã có để giữ nguyên GUID tham chiếu trong các scene/prefab
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                AssetDatabase.CreateAsset(tile, tilePath);
            }

            // Thiết lập sprite, ma trận đơn vị, khóa màu trắng và loại collider
            tile.sprite = sprite;
            tile.color = Color.white;
            tile.transform = Matrix4x4.identity;
            tile.flags = TileFlags.LockColor;
            tile.colliderType = colliderType;
            EditorUtility.SetDirty(tile);
            return tile;
        }

        // Sinh mảng đường dẫn ảnh hoạt ảnh đánh số liên tiếp từ 0 đến count-1 (dạng prefix{i}.png)
        private static string[] FrameSeries(string prefix, int count)
        {
            string[] arr = new string[count];
            for (int i = 0; i < count; i++)
                arr[i] = $"{prefix}{i}.png";
            return arr;
        }

        // Sinh hoặc cập nhật toàn bộ prefab đạo cụ (đạo cụ chính, gói mở rộng, hoạt ảnh, đài phun nước, bẫy gai)
        public static void GeneratePropPrefabs()
        {
            // Đảm bảo thư mục lưu prefab đạo cụ đã tồn tại và tìm material URP Sprite-Lit-Default
            EnsureFolder(PropsPrefabsDir);
            Material litMaterial = ResolveSpriteLitMaterial();

            // Tạo danh sách đường dẫn frame cho các đạo cụ có hoạt ảnh (lửa, nến, tinh thể và đá hư không)
            string[] wallTorchFrames = FrameSeries($"{PacksArtDir}/Fire/Anim_Torch_Wall_", 6);
            string[] largeBrazierFrames = FrameSeries($"{PacksArtDir}/Fire/Anim_Brazier_Large_", 6);
            string[] smallBrazierFrames = FrameSeries($"{PacksArtDir}/Fire/Anim_Brazier_Small_", 6);
            string[] candleFrames = FrameSeries($"{PacksArtDir}/Fire/Anim_Candles_Cluster_", 6);
            string[] voidCrystalFrames = FrameSeries($"{PacksArtDir}/DarkDimension/Anim_VoidCrystal_", 3);
            string[] voidRockFrames = FrameSeries($"{PacksArtDir}/DarkDimension/Anim_VoidRock_", 3);

            // Bảng màu ánh sáng chuẩn dùng chung để giữ tông màu nhất quán giữa các phòng
            Color warmFire = new Color(1.0f, 0.56f, 0.18f, 1f);
            Color warmGold = new Color(1.0f, 0.78f, 0.36f, 1f);
            Color warmStove = new Color(1.0f, 0.44f, 0.16f, 1f);
            Color emeraldAlch = new Color(0.28f, 0.96f, 0.52f, 1f);
            Color cyanCrystal = new Color(0.32f, 0.88f, 1.0f, 1f);
            Color arcanePurple = new Color(0.76f, 0.36f, 1.0f, 1f);
            Color mirrorViolet = new Color(0.68f, 0.55f, 1.0f, 1f);
            Color moonlightBlue = new Color(0.65f, 0.82f, 1.0f, 1f);

            // Bảng khai báo chi tiết cấu hình cho từng prefab đạo cụ
            PropSpec[] specs = new[]
            {
                // --- 13 đạo cụ chính đã duyệt (có sẵn Light2D + TorchFlicker2D cho vật phát sáng/lửa/ma thuật) ---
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

                // --- Các đạo cụ cũ vẫn đang dùng hợp lệ ---
                PropSpec.Solid("Prop_CastIronStove", $"{LegacyPropsArtDir}/Prop_CastIronStove_Front.png", 1.0f, 1.8f, 1.3f, -0.20f,
                    LightSpec.Flickering(warmStove, 1.40f, 1.2f, 5.8f, 0.22f, 7.8f, -0.1f)),
                PropSpec.Solid("Prop_Cabinet", $"{LegacyPropsArtDir}/Prop_Cabinet_Front.png", 1.0f, 1.8f, 1.3f, -0.20f),

                // --- Các đạo cụ chọn lọc trích xuất từ gói asset ---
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

                // --- Đạo cụ lửa và ánh sáng có hoạt ảnh mới (fire_animation.png & fire_animation2.png) ---
                PropSpec.AnimatedNonBlocking("Prop_Anim_WallTorch", wallTorchFrames, 1.10f, 8.5f, "Props", 3,
                    LightSpec.Flickering(warmFire, 1.25f, 0.9f, 5.0f, 0.22f, 9.0f, 0.15f)),
                PropSpec.AnimatedNonBlocking("Prop_Anim_Brazier_Large", largeBrazierFrames, 1.05f, 8.5f, "Props", 2,
                    LightSpec.Flickering(warmFire, 1.45f, 1.1f, 5.8f, 0.25f, 8.5f, 0.1f)),
                PropSpec.AnimatedNonBlocking("Prop_Anim_Brazier_Small", smallBrazierFrames, 0.95f, 8.5f, "Props", 2,
                    LightSpec.Flickering(warmFire, 1.15f, 0.8f, 4.5f, 0.20f, 9.2f, 0.1f)),
                PropSpec.AnimatedNonBlocking("Prop_Anim_Candles", candleFrames, 1.00f, 7.5f, "Props", 3,
                    LightSpec.Flickering(warmGold, 1.05f, 0.7f, 4.2f, 0.16f, 8.0f, 0.1f)),

                // --- Điểm nhấn kiến trúc Gothic mới (cửa sổ vòm ánh trăng, cửa gỗ, cửa sắt, hốc tường) ---
                PropSpec.NonBlocking("Prop_Gothic_ArchedWindow", $"{PacksArtDir}/Architecture/Prop_Gothic_ArchedWindow.png", 1.15f, "Props", 1,
                    LightSpec.Static(moonlightBlue, 0.85f, 1.0f, 4.8f, 0.55f, -0.4f)),
                PropSpec.NonBlocking("Prop_Interior_ArchedDoor", $"{PacksArtDir}/Architecture/Prop_Interior_ArchedDoor.png", 1.0f, "Props", 1),
                PropSpec.NonBlocking("Prop_Dungeon_IronDoor", $"{PacksArtDir}/Architecture/Prop_Dungeon_IronDoor.png", 1.1f, "Props", 1),
                PropSpec.NonBlocking("Prop_Dungeon_Alcove", $"{PacksArtDir}/Architecture/Prop_Dungeon_Alcove.png", 1.1f, "Props", 1),

                // --- Đạo cụ bộ Undead (bia mộ, xương ở Crypt; tượng Lich ở MirrorRoom; bụi gai ở Conservatory) ---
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

                // --- Đạo cụ chiều không gian tối (bàn thờ, pha lê tím, tinh thể & đá lơ lửng) ---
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

                // --- Thực vật và bẫy hoa độc cho Nhà Kính (Conservatory) ---
                PropSpec.ToxicHazard("Prop_Toxic_RedFlower_A", $"{PacksArtDir}/Conservatory/Bush_red_flowers1.png", 0.85f),
                PropSpec.ToxicHazard("Prop_Toxic_RedFlower_B", $"{PacksArtDir}/Conservatory/Bush_red_flowers2.png", 0.85f),
                PropSpec.NonBlocking("Prop_Dark_Fern_A", $"{PacksArtDir}/Conservatory/Fern1_1.png", 0.85f, "Floor", 3),
                PropSpec.NonBlocking("Prop_Dark_Fern_B", $"{PacksArtDir}/Conservatory/Fern2_1.png", 0.85f, "Floor", 3),
                PropSpec.NonBlocking("Prop_Mossy_Boulder", $"{PacksArtDir}/Conservatory/Prop_Mossy_Boulder.png", 0.85f, "Props", 0),

                // --- Đạo cụ gác mái (xà gỗ, khúc gỗ mục, bao tải cũ) ---
                PropSpec.Solid("Prop_Attic_WoodBeams", $"{PacksArtDir}/Attic/Prop_Attic_WoodBeams.png", 0.78f, 1.8f, 1.4f, -0.15f),
                PropSpec.NonBlocking("Prop_Attic_RottenLog", $"{PacksArtDir}/Attic/Prop_Attic_RottenLog.png", 0.95f, "Floor", 2),
                PropSpec.NonBlocking("Prop_Attic_Sack", $"{PacksArtDir}/Attic/Prop_Attic_Sack.png", 1.10f, "Props", 0)
            };

            // Duyệt qua toàn bộ cấu hình và sinh/ghi đè từng prefab đạo cụ
            foreach (PropSpec spec in specs)
            {
                CreateOrUpdatePropPrefab(spec, litMaterial);
            }

            // Gắn thêm hoạt ảnh chậu lửa 6 frame lặp vô hạn cho Prop_Dungeon_Torch
            AttachSpriteFrameAnimationToPrefab(PropPath("Prop_Dungeon_Torch"), largeBrazierFrames, 8.5f);

            // Tạo prefab tổ hợp đài phun nước rêu phong ở Nhà Kính (bồn đá + gợn nước 3 frame + đèn ánh trăng)
            CreateOrUpdateConservatoryFountainPrefab(litMaterial);

            // Tạo prefab bẫy gai sàn 5 giai đoạn (mặc định hiển thị stage 0 ở trạng thái nghỉ)
            CreateOrUpdateFloorSpikeTrapPrefab(litMaterial);

            // Đảm bảo prefab DoubleWineBarrels.prefab có gắn UprightPropVisual để không bị lật ngược khi xoay phòng
            EnsureUprightOnExistingPrefab(DoubleWineBarrelsPrefabPath);
        }

        // Xây dựng cấu trúc GameObject của một prefab đạo cụ theo PropSpec và lưu thành file .prefab
        private static void CreateOrUpdatePropPrefab(PropSpec spec, Material litMaterial)
        {
            // Nạp sprite chính; cảnh báo và bỏ qua nếu không tìm thấy
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spec.spritePath);
            if (sprite == null)
            {
                Debug.LogWarning($"[RoomGraphicsUpgradeUtility] Could not load sprite for prop '{spec.prefabName}' at '{spec.spritePath}'.");
                return;
            }

            // Tạo GameObject gốc tạm trong bộ nhớ ở layer Props
            string prefabPath = $"{PropsPrefabsDir}/{spec.prefabName}.prefab";
            GameObject root = new GameObject(spec.prefabName);
            root.layer = PropsLayer;

            try
            {
                // Gắn BoxCollider2D (dạng đặc hoặc trigger) nếu cấu hình yêu cầu va chạm
                if (spec.hasCollider)
                {
                    BoxCollider2D col = root.AddComponent<BoxCollider2D>();
                    col.isTrigger = spec.isTriggerCollider;
                    col.size = spec.colliderSize;
                    col.offset = spec.colliderOffset;
                }

                // Gắn hành vi gây hại hoa độc nếu đây là prefab bẫy ToxicHazard
                if (spec.isToxicFlower)
                {
                    root.AddComponent<ToxicFlowerHazard>();
                }

                // Tạo node con "Visual" tách riêng phần hình ảnh để dễ scale và giữ thẳng đứng khi phòng xoay
                GameObject visual = new GameObject("Visual");
                visual.layer = PropsLayer;
                visual.transform.SetParent(root.transform, false);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = new Vector3(spec.visualScale, spec.visualScale, 1f);

                // Thiết lập SpriteRenderer với layer/order và material nhận ánh sáng 2D
                SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = Color.white;
                sr.sortingLayerName = spec.sortingLayerName;
                sr.sortingOrder = spec.sortingOrder;
                if (litMaterial != null)
                {
                    sr.sharedMaterial = litMaterial;
                }

                // Khóa hướng thẳng đứng theo trục thế giới để đạo cụ không bị xoay ngược khi phòng xoay 90/180/270 độ
                UprightPropVisual upright = visual.AddComponent<UprightPropVisual>();
                upright.LockWorldUpright = true;

                // Nếu có danh sách frame hoạt ảnh thì nạp sprite và gắn SpriteFrameAnimator (mặc định 8fps nếu animFps <= 0)
                if (spec.animFramePaths != null && spec.animFramePaths.Length > 0)
                {
                    Sprite[] animFrames = LoadSprites(spec.animFramePaths);
                    if (animFrames.Length > 0)
                    {
                        SpriteFrameAnimator anim = visual.AddComponent<SpriteFrameAnimator>();
                        anim.Configure(animFrames, spec.animFps > 0f ? spec.animFps : 8f, shouldLoop: true, autoPlay: true, randomOffset: true, rendererOverride: sr);
                        // Bật chuyển động nhấp nhô lên xuống nhẹ cho vật thể bay lơ lửng (như tinh thể/đá hư không)
                        if (spec.enableBob)
                        {
                            anim.ConfigureBob(true, spec.bobAmplitude, 2.2f);
                        }
                    }
                }

                // Gắn sẵn nguồn sáng Light2D (và nhấp nháy nếu cấu hình có flicker) lên node gốc
                if (spec.light.enabled)
                {
                    AddBakedLight2D(root.transform, "PropLight2D", spec.light);
                }

                // Lưu GameObject tạm thành file prefab trên đĩa
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                // Luôn hủy GameObject tạm để tránh rác còn sót lại trong Scene hiện hành
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // Gắn hoặc cập nhật component SpriteFrameAnimator cho SpriteRenderer đầu tiên bên trong một prefab có sẵn
        private static void AttachSpriteFrameAnimationToPrefab(string prefabPath, string[] framePaths, float fps)
        {
            // Bỏ qua nếu file prefab không tồn tại hoặc không nạp được frame nào
            if (!File.Exists(prefabPath)) return;
            Sprite[] frames = LoadSprites(framePaths);
            if (frames.Length == 0) return;

            // Mở prefab, gắn hoạt ảnh lặp ngẫu nhiên phase (randomOffset) để các ngọn lửa không cháy giống hệt nhau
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
                // Giải phóng prefab đã mở tạm
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Tạo prefab tổ hợp đài phun nước Nhà Kính gồm bồn đá, mặt nước gợn sóng 3 frame và ánh sáng xanh lung linh
        private static void CreateOrUpdateConservatoryFountainPrefab(Material litMaterial)
        {
            // Nạp sprite bồn đá và chuỗi frame nước; dừng nếu thiếu sprite bồn đá gốc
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
                // Gắn collider chắn đường hình chữ nhật ôm gọn chân bồn đá
                BoxCollider2D col = root.AddComponent<BoxCollider2D>();
                col.isTrigger = false;
                col.size = new Vector2(2.1f, 1.4f);
                col.offset = new Vector2(0f, -0.15f);

                // Tạo node Visual hiển thị bồn đá ở layer Props (order 0) và khóa đứng thẳng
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

                // Nếu có frame mặt nước thì tạo node con WaterRipples nằm đè lên trên lòng bồn (order 1)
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

                    // Chạy hoạt ảnh gợn nước lặp liên tục 5.5 fps không lệch pha
                    SpriteFrameAnimator anim = waterObj.AddComponent<SpriteFrameAnimator>();
                    anim.Configure(waterFrames, 5.5f, shouldLoop: true, autoPlay: true, randomOffset: false, rendererOverride: waterSr);
                }

                // Gắn đèn ánh xanh lấp lánh mô phỏng phản chiếu ánh trăng trên mặt nước
                AddBakedLight2D(root.transform, "FountainShimmerLight2D",
                    LightSpec.Static(new Color(0.50f, 0.88f, 1.0f, 1.0f), 1.05f, 1.1f, 5.2f, 0.55f, 0.1f));

                // Lưu prefab xuống đĩa
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                // Hủy GameObject tạm khỏi Scene
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // Tạo prefab bẫy gai sàn dùng 5 sprite giai đoạn (mặc định hiển thị stage 0 ở trạng thái thu gai)
        private static void CreateOrUpdateFloorSpikeTrapPrefab(Material litMaterial)
        {
            // Nạp mảng 5 sprite Trap_Spikes_Stage_0..4; dừng nếu thiếu toàn bộ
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
                // Tạo node Visual nằm ở lớp Floor (order 2) để nằm dưới chân nhân vật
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

                // Gắn script FloorSpikeTrapVisual và nạp sẵn mảng 5 frame giai đoạn hoạt động của bẫy
                FloorSpikeTrapVisual trapVis = root.AddComponent<FloorSpikeTrapVisual>();
                trapVis.Configure(sr, stageSprites);

                // Lưu prefab bẫy gai xuống đĩa
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                // Dọn GameObject tạm trong bộ nhớ
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        // Nâng cấp các prefab vật phẩm nhặt được (Pistol, Armor, LeatherShoes) thêm hình rương 5 frame và ánh sáng vàng
        public static void UpgradeItemPickupPrefabsWithChests()
        {
            // Nạp 5 frame hoạt ảnh mở rương kho báu; dừng nếu thiếu toàn bộ sprite
            Sprite[] chestFrames = LoadSprites(FrameSeries($"{PacksArtDir}/Chests/Chest_Frame_", 5));
            if (chestFrames.Length == 0)
            {
                Debug.LogWarning("[RoomGraphicsUpgradeUtility] Missing Chest_Frame_0..4 sprites.");
                return;
            }

            // Chuẩn bị material nhận ánh sáng 2D và danh sách 3 prefab vật phẩm cần nâng cấp
            Material litMaterial = ResolveSpriteLitMaterial();
            string[] itemPrefabNames = new[] { "Pistol", "Armor", "LeatherShoes" };
            foreach (string itemName in itemPrefabNames)
            {
                string path = $"{ItemsPrefabsDir}/{itemName}.prefab";
                // Bỏ qua nếu chưa có file prefab của vật phẩm này
                if (!File.Exists(path))
                    continue;

                // Mở nội dung prefab để gắn thêm hình ảnh rương và ánh sáng phát quang
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;
                try
                {
                    ItemPickup pickup = root.GetComponent<ItemPickup>();
                    SpriteRenderer rootSr = root.GetComponent<SpriteRenderer>();
                    if (rootSr != null)
                    {
                        // Giữ nguyên sprite gốc (Item_Gun / Item_Armor / Item_Boot) để các bài test prefab hiện có vẫn pass 100%
                        // Hiển thị biểu tượng vật phẩm nổi nhẹ phía trên rương kho báu (sortingOrder 4)
                        rootSr.sortingLayerName = "Props";
                        rootSr.sortingOrder = 4;
                        if (litMaterial != null) rootSr.sharedMaterial = litMaterial;
                    }

                    // Tìm hoặc tạo mới node con ChestVisual hiển thị sprite rương ở layer Props (order 2)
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

                    // Giữ rương luôn đứng thẳng theo thế giới bất kể hướng xoay của phòng
                    UprightPropVisual upright = GetOrAdd<UprightPropVisual>(chestObj);
                    upright.LockWorldUpright = true;

                    // Tìm hoặc tạo nguồn sáng vàng ấm chiếu tỏa xung quanh rương kho báu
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
                    // Áp dụng ánh sáng cho toàn bộ sorting layer để chiếu đều sàn, rương và đạo cụ
                    SetAllSortingLayersOnLight2D(glowLight);

                    // Gắn tham chiếu hình ảnh rương, 5 frame và đèn vàng vào script ItemPickup
                    if (pickup != null)
                    {
                        pickup.ConfigureChestVisual(chestSr, chestFrames, glowLight);
                    }

                    // Lưu thay đổi ngược lại file prefab
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    Debug.Log($"[RoomGraphicsUpgradeUtility] Upgraded {itemName}.prefab with 5-frame Treasure Chest visual & golden glow.");
                }
                finally
                {
                    // Giải phóng bản sao prefab tạm khỏi bộ nhớ
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        // Tạo một node con chứa Point Light2D (và TorchFlicker2D nếu bật nhấp nháy) theo thông số LightSpec
        private static Light2D AddBakedLight2D(Transform parent, string lightName, LightSpec spec)
        {
            // Khởi tạo GameObject con và định vị theo offset cục bộ
            GameObject lightObj = new GameObject(lightName);
            lightObj.transform.SetParent(parent, false);
            lightObj.transform.localPosition = spec.localOffset;

            // Gắn và cấu hình thông số đèn điểm (màu, cường độ, bán kính trong/ngoài, độ suy giảm)
            Light2D light = lightObj.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = spec.color;
            light.intensity = spec.intensity;
            light.pointLightInnerRadius = spec.innerRadius;
            light.pointLightOuterRadius = spec.outerRadius;
            light.falloffIntensity = spec.falloff;
            // Đảm bảo đèn chiếu tác động lên tất cả các sorting layer
            SetAllSortingLayersOnLight2D(light);

            // Nếu bật nhấp nháy thì gắn thêm component TorchFlicker2D
            if (spec.flicker)
            {
                TorchFlicker2D flicker = lightObj.AddComponent<TorchFlicker2D>();
                flicker.Configure(spec.intensity, spec.flickerRange, spec.flickerSpeed, spec.color);
            }

            return light;
        }

        // Ghi lại mảng m_ApplyToSortingLayers của Light2D để đèn chiếu lên toàn bộ SortingLayer hiện có
        public static void SetAllSortingLayersOnLight2D(Light2D light)
        {
            // Bỏ qua nếu đèn null
            if (light == null) return;
            // Chỉnh sửa trực tiếp thuộc tính serialized private m_ApplyToSortingLayers của URP Light2D
            SerializedObject so = new SerializedObject(light);
            SerializedProperty prop = so.FindProperty("m_ApplyToSortingLayers");
            if (prop != null && prop.isArray)
            {
                // Sao chép toàn bộ ID của các SortingLayer trong project vào mảng áp dụng của đèn
                SortingLayer[] layers = SortingLayer.layers;
                prop.arraySize = layers.Length;
                for (int i = 0; i < layers.Length; i++)
                {
                    prop.GetArrayElementAtIndex(i).intValue = layers[i].id;
                }
                // Áp dụng thay đổi không ghi vào lịch sử Undo
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // Mở một prefab bất kỳ và chuẩn hóa sorting layer cho mọi Light2D con bên trong
        public static void FixAllLightsSortingLayersInPrefab(string prefabPath)
        {
            // Bỏ qua nếu file prefab không tồn tại
            if (!File.Exists(prefabPath)) return;
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null) return;
            try
            {
                // Tìm tất cả Light2D kể cả object đang tắt và áp dụng đầy đủ sorting layer
                Light2D[] lights = root.GetComponentsInChildren<Light2D>(true);
                foreach (Light2D l in lights)
                {
                    SetAllSortingLayersOnLight2D(l);
                }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                // Giải phóng prefab tạm
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Đảm bảo mọi SpriteRenderer con bên trong một prefab có sẵn đều có component UprightPropVisual
        private static void EnsureUprightOnExistingPrefab(string prefabPath)
        {
            // Bỏ qua nếu prefab không tồn tại trên đĩa
            if (!File.Exists(prefabPath))
                return;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            if (root == null)
                return;

            try
            {
                // Duyệt qua tất cả SpriteRenderer và gắn bổ sung UprightPropVisual nếu còn thiếu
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
                // Đảm bảo giải phóng bộ nhớ bản sao prefab
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Nâng cấp toàn bộ 11 phòng đặc trưng: nạp Tile sàn/thảm, áp dụng WallThemeSO, vẽ sàn theo công thức và đặt đạo cụ
        public static void UpgradeAllBespokeRooms()
        {
            // Nạp toàn bộ các Tile sàn và lối đi đã được sinh từ bước GenerateFloorTileAssets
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
            // Mảng 4 biến thể nền trời sao hư không dùng để tạo họa tiết sàn không lặp đơn điệu cho Phòng Gương
            TileBase[] mirrorVoidVariants = new[]
            {
                LoadFloorTile("Floor_MirrorRoom_Void_0"),
                LoadFloorTile("Floor_MirrorRoom_Void_1"),
                LoadFloorTile("Floor_MirrorRoom_Void_2"),
                LoadFloorTile("Floor_MirrorRoom_Void_3")
            };
            TileBase floorWineDampStone = LoadFloorTile("Floor_WineCellar_DampStone");
            TileBase floorWineCracked = LoadFloorTile("Floor_WineCellar_Cracked");

            // Nạp 2 Tile thảm đặc biệt có sẵn của Thư Viện và Hầm Rượu
            TileBase libraryCarpetTile = AssetDatabase.LoadAssetAtPath<TileBase>(LibraryCarpetTilePath);
            TileBase wineCarpetTile = AssetDatabase.LoadAssetAtPath<TileBase>(WineCarpetTilePath);

            // 1. Room_Foyer (gỗ gụ + hoa văn kim cương ở giữa [-2..1]x[-2..1], đồng hồ quả lắc, lò sưởi, bàn lễ tân, bình hoa, đèn chùm, nến, cửa sổ ánh trăng, cửa vòm chính)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Foyer.prefab",
                LoadWallTheme("WallTheme_Foyer"),
                // Lát ô vuông kim cương ở tâm 4x4, phần còn lại dùng sàn gỗ gụ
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

            // 2. Room_Study (phòng đặc trưng thứ 11: gạch ấm + gỗ óc chó ở giữa, bảng hồ sơ thám tử có lore [E], két sắt, bàn làm việc, tủ, nến, đuốc tường, cửa sổ ánh trăng)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Study.prefab",
                LoadWallTheme("WallTheme_Study"),
                // Vùng trung tâm 4x4 lát sàn gỗ óc chó làm điểm nhấn, bao quanh là gạch ấm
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

            // 3. Room_Library (gỗ óc chó + thảm Thư Viện ở vùng 6x6 giữa phòng, kệ sách cao có lore [E], tủ, ghế băng, nến đọc sách, cửa vòm; giữ nguyên cửa sổ trăng & Học Giả Ma)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Library.prefab",
                LoadWallTheme("WallTheme_Library"),
                // Vùng [-3..2]x[-3..2] trải thảm thư viện, viền ngoài lát gỗ óc chó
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

            // 4. Room_Kitchen (sàn gạch caro kim cương, quầy bếp, bếp gang rực lửa, bàn sạch, thùng gỗ & bao tải, nến bàn, cửa sổ ánh trăng, cửa vòm kho)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Kitchen.prefab",
                LoadWallTheme("WallTheme_Kitchen"),
                // Toàn bộ phòng bếp lát đồng nhất gạch caro kim cương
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

            // 5. Room_Conservatory (nhà kính Gothic: nền cỏ + lối đá uốn lượn nối các cửa quanh đài phun nước, bồn gạch, kính vỡ, bụi gai, hoa đỏ độc, dương xỉ, tảng đá rêu)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Conservatory.prefab",
                LoadWallTheme("WallTheme_Conservatory"),
                (x, y) =>
                {
                    // Tạo lối đi lát đá quanh vòng đài phun nước ở tâm và vươn ra hướng Nam, Tây, Đông
                    bool isRing = (Mathf.Abs(x) <= 2 && Mathf.Abs(y) <= 2) && (Mathf.Abs(x) >= 1 || Mathf.Abs(y) >= 1);
                    bool isSouthWalk = (x == -1 || x == 0) && y <= 1;
                    bool isWestWalk = (y == -1 || y == 0) && x <= 1;
                    bool isEastSpur = (y == 0 || y == 1) && x >= 1 && x <= 3;
                    if (isRing || isSouthWalk || isWestWalk || isEastSpur)
                    {
                        // Xen kẽ ô sỏi và đá phiến theo kiểu bàn cờ (kiểm tra bit chẵn lẻ của x + y)
                        bool gravelAccent = ((x + y) & 1) == 0;
                        if (gravelAccent && floorGardenPathGravel != null) return floorGardenPathGravel;
                        if (floorGardenPathSlate != null) return floorGardenPathSlate;
                        return floorConservatoryFlagstone;
                    }
                    // Phần còn lại phủ cỏ và rải biến thể Grass_1 theo hàm băm tuyến tính (cứ 4 ô đổi khoảng 1 ô)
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
                    new PropPlacement(PropPath("Prop_Toxic_RedFlower_A"), 2.4f, -2.3f),
                    new PropPlacement(PropPath("Prop_Toxic_RedFlower_B"), -2.3f, 1.6f),
                    new PropPlacement(PropPath("Decal_Shattered_Glass"), 2.1f, -1.7f),
                    new PropPlacement(PropPath("Prop_Dark_Fern_A"), -4.8f, 2.4f),
                    new PropPlacement(PropPath("Prop_Dark_Fern_B"), 4.6f, 2.2f),
                    new PropPlacement(PropPath("Prop_Dark_Fern_A"), 4.5f, -2.0f),
                    new PropPlacement(PropPath("Prop_Mossy_Boulder"), -2.2f, 4.6f)
                }
            );

            // 6. Room_Attic (gác mái gỗ cũ bám bụi: sàn ván gỗ giữa phòng viền đá phiến, xà gỗ, rương sắt, thùng gỗ & bao tải, thang gỗ, khúc gỗ mục, nến, cửa sổ mái)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Attic.prefab",
                LoadWallTheme("WallTheme_Vault"),
                (x, y) =>
                {
                    // Vùng sàn gỗ bên trong [-4..3]x[-4..3], phần rìa sát tường dùng đá phiến hầm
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

            // 7. Room_Armory (đá phiến xám viền đá hầm, tủ súng 1920s, giá vũ khí, giá giáp, bù nhìn tập đánh, chậu lửa, đuốc tường, hốc tường, bẫy gai sàn)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Armory.prefab",
                LoadWallTheme("WallTheme_Armory"),
                (x, y) =>
                {
                    // Vẽ đường viền đá ngục đậm ở sát biên phòng (x hoặc y bằng -6 hoặc 5)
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

            // 8. Room_WineCellar (đá ẩm nứt + viền đá ngục + thảm hầm rượu ở giữa, thùng rượu đôi CHỈ đặt ở phòng này, thùng ngục, chậu lửa, cửa sập, đuốc tường, cổng sắt)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_WineCellar.prefab",
                LoadWallTheme("WallTheme_WineCellar"),
                (x, y) =>
                {
                    // Ưu tiên đặt thảm rượu vang tại vùng trung tâm 4x4
                    if (x >= -2 && x <= 1 && y >= -2 && y <= 1 && wineCarpetTile != null)
                        return wineCarpetTile;
                    // Tiếp theo lát viền đá ngục ở 4 cạnh ngoài cùng
                    bool isBorder = (x == -6 || x == 5 || y == -6 || y == 5) && floorDungeonStoneAccent != null;
                    if (isBorder) return floorDungeonStoneAccent;
                    // Rải rác tile đá nứt bằng phép băm bit (khoảng 1/8 số ô) trên nền đá ẩm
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

            // 9. Room_Laboratory (đá cuội xanh + bục đá ngục trung tâm, bàn giả kim, bình chưng cất sủi bọt, pha lê xanh, điện thờ lửa xanh, pha lê tím, tinh thể hư không, hốc tường)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Laboratory.prefab",
                LoadWallTheme("WallTheme_Laboratory"),
                (x, y) =>
                {
                    // Tạo bục trung tâm 4x4 bằng đá ngục nổi bật trên nền đá cuội xanh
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

            // 10. Room_Crypt (đá cuội tối + lối đi chính giữa, quan tài đá có lore [E], tượng gargoyle, trụ đổ, thánh giá, bia mộ & xương Undead, bẫy gai; giữ ĐÚNG 2 đuốc hầm mộ)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_Crypt.prefab",
                LoadWallTheme("WallTheme_Crypt"),
                (x, y) =>
                {
                    // Tạo hành lang đá cuội hình chữ L nối hướng Bắc (-1..0, y >= -1) và hướng Tây (-1..0, x <= 1)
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

            // 11. Room_MirrorRoom (nền hư không sao + 4 biến thể, gương ma ám, cổng Gothic, tượng Lich có lore [E], bàn thờ hư không, pha lê tím, tinh thể/đá bay, cụm nến, cờ, vòng pentagram)
            UpgradeRoom(
                $"{RoomsPrefabsDir}/Room_MirrorRoom.prefab",
                LoadWallTheme("WallTheme_MirrorRoom"),
                (x, y) =>
                {
                    // Dùng phép băm modulo 7 để rải đều 4 biến thể hư không (chỉ số 0..3) trên nền StarVoid (4..6)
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

        // Nâng cấp các chi tiết hình ảnh và hiệu ứng tương tác riêng của 4 phòng: Thư Viện, Hầm Mộ, Hầm Rượu và Phòng Gương
        public static void UpgradeRoomSpecialVisuals()
        {
            // Dùng chung material Sprite-Lit-Default cho các sprite được gắn thêm
            Material litMaterial = ResolveSpriteLitMaterial();
            UpgradeLibrarySpecialVisuals(litMaterial);
            UpgradeCryptTorchVisuals(litMaterial);
            UpgradeWineCellarLeverAndLightVisuals(litMaterial);
            UpgradeMirrorRoomPortalFinaleVisuals(litMaterial);
        }

        // Nâng cấp Thư Viện: gắn cửa sổ vòm ánh trăng lên tường Bắc và thay hình gợi ý bằng Học Giả Ma 11 frame
        private static void UpgradeLibrarySpecialVisuals(Material litMaterial)
        {
            string libPath = $"{RoomsPrefabsDir}/Room_Library.prefab";
            // Bỏ qua nếu không tìm thấy prefab Room_Library
            if (!File.Exists(libPath)) return;

            GameObject root = PrefabUtility.LoadPrefabContents(libPath);
            if (root == null) return;
            try
            {
                // 1. Thay nguồn sáng vô hình Light_Moonlight_Window bằng cửa sổ vòm Gothic có thật kèm Light2D ánh trăng
                // Đặt lệch khỏi tâm trên tường Bắc (-2.25, 5.2) để không chắn Door_North (x trong [-1..1]) ở cả 4 hướng xoay
                Transform moonTr = root.transform.Find("Light_Moonlight_Window");
                GameObject moonObj = moonTr != null ? moonTr.gameObject : new GameObject("Light_Moonlight_Window");
                moonObj.transform.SetParent(root.transform, false);
                moonObj.transform.SetAsFirstSibling();
                moonObj.transform.localPosition = new Vector3(-2.25f, 5.2f, 0f);

                // Cấu hình đèn ánh trăng xanh dịu với bán kính tỏa lớn 6.5 đơn vị
                Light2D moonLight = GetOrAdd<Light2D>(moonObj);
                moonLight.lightType = Light2D.LightType.Point;
                moonLight.color = new Color(0.65f, 0.82f, 1.0f, 1.0f);
                moonLight.intensity = 1.15f;
                moonLight.pointLightInnerRadius = 1.8f;
                moonLight.pointLightOuterRadius = 6.5f;
                moonLight.falloffIntensity = 0.5f;
                SetAllSortingLayersOnLight2D(moonLight);

                // Gắn hình cửa sổ vòm nếu nạp được sprite gốc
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

                    // Giữ cửa sổ luôn thẳng đứng theo hướng thế giới
                    UprightPropVisual upright = GetOrAdd<UprightPropVisual>(visObj);
                    upright.LockWorldUpright = true;
                }

                // 2. Thay ảnh placeholder Square.png ở LibraryBookcase_Trigger/ClueVisual bằng hoạt ảnh Học Giả Ma 11 frame + đèn xanh lam lạnh
                Transform triggerTr = root.transform.Find("LibraryBookcase_Trigger");
                if (triggerTr != null)
                {
                    Transform clueVisTr = triggerTr.Find("ClueVisual");
                    if (clueVisTr != null)
                    {
                        // Nạp 11 frame hoạt ảnh Học Giả Ma đang đọc sách (Scholar_Reader_0..10)
                        Sprite[] scholarFrames = LoadSprites(FrameSeries($"{PacksArtDir}/Scholar/Scholar_Reader_", 11));
                        SpriteRenderer clueSr = GetOrAdd<SpriteRenderer>(clueVisTr);
                        if (scholarFrames.Length > 0)
                        {
                            // Tông xanh ngọc bán trong suốt tạo cảm giác bóng ma phát sáng
                            clueSr.sprite = scholarFrames[0];
                            clueSr.color = new Color(0.56f, 0.94f, 1.0f, 0.84f);
                            clueSr.sortingLayerName = "Props";
                            clueSr.sortingOrder = 3;
                            if (litMaterial != null) clueSr.sharedMaterial = litMaterial;

                            clueVisTr.localScale = new Vector3(1.15f, 1.15f, 1f);

                            // Phát hoạt ảnh 6 fps lặp vô hạn kèm chuyển động lơ lửng nhẹ (bob 0.06)
                            SpriteFrameAnimator anim = GetOrAdd<SpriteFrameAnimator>(clueVisTr);
                            anim.Configure(scholarFrames, 6.0f, shouldLoop: true, autoPlay: true, randomOffset: false, rendererOverride: clueSr);
                            anim.ConfigureBob(true, 0.06f, 1.8f);

                            // Khóa hướng thẳng đứng khi phòng bị xoay
                            UprightPropVisual upright = GetOrAdd<UprightPropVisual>(clueVisTr);
                            upright.LockWorldUpright = true;

                            // Gắn tương tác sự kiện phòng "Library" trong tầm 2.8 đơn vị
                            HauntedMansion.Events.RoomEventInteractable libEvent = GetOrAdd<HauntedMansion.Events.RoomEventInteractable>(clueVisTr);
                            libEvent.Configure("Library", 2.8f);

                            // Tạo nguồn sáng xanh lạnh bao quanh bóng Học Giả Ma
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

                // Lưu lại prefab Room_Library
                PrefabUtility.SaveAsPrefabAsset(root, libPath);
                Debug.Log("[RoomGraphicsUpgradeUtility] Upgraded Room_Library with visible Moonlit Window & 11-frame Spectral Scholar.");
            }
            finally
            {
                // Giải phóng prefab tạm
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Nâng cấp Hầm Mộ: biến đúng 2 nguồn sáng đuốc thành đuốc treo tường có sprite cháy động 6 frame
        private static void UpgradeCryptTorchVisuals(Material litMaterial)
        {
            string cryptPath = $"{RoomsPrefabsDir}/Room_Crypt.prefab";
            // Dừng sớm nếu thiếu prefab Room_Crypt
            if (!File.Exists(cryptPath)) return;

            // Nạp 6 frame ngọn đuốc tường
            Sprite[] torchFrames = LoadSprites(FrameSeries($"{PacksArtDir}/Fire/Anim_Torch_Wall_", 6));
            GameObject root = PrefabUtility.LoadPrefabContents(cryptPath);
            if (root == null) return;
            try
            {
                // Thiết lập đối xứng đúng 2 đuốc trái và phải (giữ số lượng TorchFlicker2D đúng bằng 2)
                Color torchColor = new Color(1.0f, 0.55f, 0.16f, 1.0f);
                ConfigureVisibleCryptTorch(root.transform, "Light_Crypt_Torch_Left", new Vector3(-3.5f, 2.0f, 0f), torchColor, torchFrames, litMaterial);
                ConfigureVisibleCryptTorch(root.transform, "Light_Crypt_Torch_Right", new Vector3(3.5f, 2.0f, 0f), torchColor, torchFrames, litMaterial);

                PrefabUtility.SaveAsPrefabAsset(root, cryptPath);
                Debug.Log("[RoomGraphicsUpgradeUtility] Upgraded Room_Crypt with 2 visible animated wall torches (exact TorchFlicker2D count = 2).");
            }
            finally
            {
                // Giải phóng bộ nhớ prefab tạm
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Cấu hình một cây đuốc tường hoàn chỉnh trong Hầm Mộ (Light2D + TorchFlicker2D + sprite hoạt ảnh)
        private static void ConfigureVisibleCryptTorch(Transform parent, string objName, Vector3 localPos, Color color, Sprite[] frames, Material litMaterial)
        {
            // Tìm lại object đuốc cũ theo tên để giữ nguyên tham chiếu nếu có, ngược lại tạo mới
            Transform existing = parent.Find(objName);
            GameObject obj = existing != null ? existing.gameObject : new GameObject(objName);
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;

            // Thiết lập đèn điểm ấm bán kính 5.0 và đồng bộ tất cả sorting layer
            Light2D light = GetOrAdd<Light2D>(obj);
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = 1.25f;
            light.pointLightInnerRadius = 1.0f;
            light.pointLightOuterRadius = 5.0f;
            light.falloffIntensity = 0.58f;
            SetAllSortingLayersOnLight2D(light);

            // Gắn hiệu ứng ánh lửa bập bùng với biên độ 0.25 và tốc độ 8.5
            TorchFlicker2D flicker = GetOrAdd<TorchFlicker2D>(obj);
            flicker.Configure(1.25f, 0.25f, 8.5f, color);

            // Nếu có mảng frame thì tạo/cập nhật node hình ảnh TorchVisual kèm hoạt ảnh lặp lệch pha ngẫu nhiên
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

                // Giữ hình đuốc thẳng đứng khi phòng xoay
                UprightPropVisual upright = GetOrAdd<UprightPropVisual>(visObj);
                upright.LockWorldUpright = true;
            }
        }

        // Nâng cấp Hầm Rượu: sửa sorting layer cho mọi đèn (như CandleLight) và gắn 5 frame sprite cho cần gạt WineCellarTrap
        private static void UpgradeWineCellarLeverAndLightVisuals(Material litMaterial)
        {
            string cellarPath = $"{RoomsPrefabsDir}/Room_WineCellar.prefab";
            // Bỏ qua nếu không tồn tại prefab Hầm Rượu
            if (!File.Exists(cellarPath)) return;

            // Nạp 5 trạng thái kéo cần gạt trên tường (Lever_Frame_0..4)
            Sprite[] leverFrames = LoadSprites(FrameSeries($"{PacksArtDir}/Levers/Lever_Frame_", 5));
            GameObject root = PrefabUtility.LoadPrefabContents(cellarPath);
            if (root == null) return;
            try
            {
                // 1. Sửa sorting layer cho CandleLight và mọi Light2D khác trong Room_WineCellar
                foreach (Light2D l in root.GetComponentsInChildren<Light2D>(true))
                {
                    SetAllSortingLayersOnLight2D(l);
                }

                // 2. Gắn bộ sprite cần gạt 5 frame vào leverHandle của WineCellarTrap và giữ thẳng đứng khi xoay phòng
                WineCellarTrap trap = root.GetComponentInChildren<WineCellarTrap>(true);
                if (trap != null && leverFrames.Length > 0)
                {
                    SerializedObject so = new SerializedObject(trap);
                    Transform leverHandle = so.FindProperty("leverHandle")?.objectReferenceValue as Transform;
                    if (leverHandle != null)
                    {
                        // Reset xoay và scale tay gạt về chuẩn trước khi gắn sprite mới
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

                        // Ghi trực tiếp tham chiếu SpriteRenderer và mảng 5 frame vào thuộc tính serialized của WineCellarTrap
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

                // Lưu thay đổi trở lại Room_WineCellar.prefab
                PrefabUtility.SaveAsPrefabAsset(root, cellarPath);
                Debug.Log("[RoomGraphicsUpgradeUtility] Upgraded Room_WineCellar with 5-frame wall lever & fixed CandleLight sorting layers.");
            }
            finally
            {
                // Giải phóng prefab tạm
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Nâng cấp Phòng Gương: dựng cổng vòm 4 frame, xoáy năng lượng tím unlit, đèn tím và hệ hạt xoáy cho nghi thức cuối game
        private static void UpgradeMirrorRoomPortalFinaleVisuals(Material litMaterial)
        {
            string mirrorPath = $"{RoomsPrefabsDir}/Room_MirrorRoom.prefab";
            // Bỏ qua nếu không tồn tại prefab Phòng Gương
            if (!File.Exists(mirrorPath)) return;

            // Nạp 4 frame cửa vòm đóng/mở và sprite xoáy tím bên trong cổng
            Sprite[] doorFrames = LoadSprites(FrameSeries($"{PacksArtDir}/DarkDimension/PortalDoor_Frame_", 4));
            Sprite vortexSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{PacksArtDir}/DarkDimension/FX_Purple_Vortex.png");

            GameObject root = PrefabUtility.LoadPrefabContents(mirrorPath);
            if (root == null) return;
            try
            {
                // Đảm bảo node gốc Phòng Gương có script điều khiển nghi thức MirrorRoomRitual
                MirrorRoomRitual ritual = GetOrAdd<MirrorRoomRitual>(root);

                Transform portalTr = root.transform.Find("MirrorPortalFinale");
                GameObject portalObj = portalTr != null ? portalTr.gameObject : new GameObject("MirrorPortalFinale");
                portalObj.transform.SetParent(root.transform, false);
                // Đặt lệch khỏi tâm trên tường Bắc (-2.25, 5.15) để không đè lên cửa đi dù phòng bị xoay hướng nào
                portalObj.transform.localPosition = new Vector3(-2.25f, 5.15f, 0f);
                portalObj.transform.localRotation = Quaternion.identity;
                portalObj.transform.localScale = Vector3.one;

                // Dựng cửa gỗ đôi vòm đá (!doorA_2.png) ở lớp Props (order 1)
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

                // Tạo hoặc lấy material Unlit dạng asset lưu bền vững để xoáy tím và hạt phát sáng rõ trong bóng tối
                Material unlitSpriteMat = EnsurePersistentUnlitMaterial("Assets/_Game/Art/Materials/Mat_SpriteUnlit.mat", null);
                Texture2D particleTex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{PacksArtDir}/DarkDimension/FX_PortalParticle.png");
                Material particleMat = EnsurePersistentUnlitMaterial("Assets/_Game/Art/Materials/Mat_PortalSwirlParticle.mat", particleTex);

                // Dựng lớp xoáy năng lượng tím bên trong vòm cửa (mặc định tắt, chỉ bật khi mở cổng)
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

                // Gắn đèn Light2D ma thuật màu tím quanh vòm cổng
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

                // Cấu hình hệ hạt tím-xanh xoáy ra quanh cổng (dùng material asset unlit cố định, tránh null khi build)
                Transform psTr = portalObj.transform.Find("PortalSwirlParticles");
                GameObject psObj = psTr != null ? psTr.gameObject : new GameObject("PortalSwirlParticles");
                psObj.transform.SetParent(portalObj.transform, false);
                psObj.transform.localPosition = Vector3.zero;
                ParticleSystem ps = GetOrAdd<ParticleSystem>(psObj);
                // Thông số sống, tốc độ, kích thước và dải màu chuyển giữa tím và xanh cyan
                var main = ps.main;
                main.playOnAwake = false;
                main.loop = true;
                main.startLifetime = 0.9f;
                main.startSpeed = 1.6f;
                main.startSize = 0.22f;
                main.startColor = new ParticleSystem.MinMaxGradient(
                    new Color(0.75f, 0.30f, 1.0f, 0.95f),
                    new Color(0.45f, 0.88f, 1.0f, 0.85f));
                // Tốc độ phát 26 hạt/giây theo hình tròn bán kính 0.75
                var emission = ps.emission;
                emission.rateOverTime = 26f;
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = 0.75f;
                // Đặt renderer hạt trên cùng cửa và xoáy (order 4) với material hạt unlit
                ParticleSystemRenderer psr = psObj.GetComponent<ParticleSystemRenderer>();
                if (psr != null)
                {
                    psr.sortingLayerName = "Props";
                    psr.sortingOrder = 4;
                    if (particleMat != null)
                        psr.sharedMaterial = particleMat;
                }

                // Kết nối các tham chiếu hình ảnh cổng vào MirrorRoomRitual cả qua hàm Configure lẫn SerializedObject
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

                // Lưu thay đổi ngược lại prefab Phòng Gương
                PrefabUtility.SaveAsPrefabAsset(root, mirrorPath);
                Debug.Log("[RoomGraphicsUpgradeUtility] Upgraded Room_MirrorRoom with 4-frame !$doorA_2 + purple vortex finale.");
            }
            finally
            {
                // Giải phóng prefab tạm trong bộ nhớ
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Nâng cấp một phòng đơn lẻ: áp dụng chủ đề tường, vẽ lại sàn & ngưỡng cửa, xóa tile cũ, đặt đạo cụ và gắn sự kiện phòng
        private static void UpgradeRoom(
            string roomPrefabPath,
            WallThemeSO wallTheme,
            Func<int, int, TileBase> floorTileSelector,
            PropPlacement[] placements)
        {
            // Kiểm tra sự tồn tại của file prefab phòng
            if (!File.Exists(roomPrefabPath))
            {
                Debug.LogWarning($"[RoomGraphicsUpgradeUtility] Room prefab not found: {roomPrefabPath}");
                return;
            }

            // Mở nội dung prefab để chỉnh sửa an toàn
            GameObject roomRoot = PrefabUtility.LoadPrefabContents(roomPrefabPath);
            if (roomRoot == null)
            {
                Debug.LogError($"[RoomGraphicsUpgradeUtility] Failed to load prefab contents: {roomPrefabPath}");
                return;
            }

            try
            {
                // Tìm 3 Tilemap chính bên trong phòng (tường, sàn, đạo cụ)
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

                // 1. Gắn & cấu hình WorldOrientedWallReskin (chiến lược A) và bake sẵn hướng xoay 0 lên Tilemap_Walls
                if (wallTheme != null && wallMap != null)
                {
                    WorldOrientedWallReskin wallReskin = roomRoot.GetComponent<WorldOrientedWallReskin>();
                    if (wallReskin == null)
                        wallReskin = roomRoot.AddComponent<WorldOrientedWallReskin>();

                    wallReskin.Configure(wallTheme, wallMap);
                    wallReskin.ApplyForRotationSteps(0);
                }

                // 2. Vẽ kín vùng sàn nội thất 12x12 ([-6..5] x [-6..5]) VÀ vẽ lại các ô ngưỡng cửa đang có tile ở ngoài rìa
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

                    // Thu gọn bounds rồi quét các ô nằm ngoài vùng 12x12 để đồng bộ texture tại các ô ngưỡng cửa
                    floorMap.CompressBounds();
                    BoundsInt floorBounds = floorMap.cellBounds;
                    for (int y = floorBounds.yMin; y < floorBounds.yMax; y++)
                    {
                        for (int x = floorBounds.xMin; x < floorBounds.xMax; x++)
                        {
                            // Bỏ qua các ô nội thất đã vẽ ở vòng lặp trên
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

                // 3. Xóa sạch Tilemap_Props cũ để tránh bị chồng lấp với prefab đạo cụ mới
                if (propsMap != null)
                {
                    propsMap.ClearAllTiles();
                }

                // 4. Tìm hoặc tạo container "Props" rồi xóa toàn bộ đạo cụ cũ để thay bằng bộ đạo cụ theo chủ đề phòng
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

                // Xóa từng con cũ trong Props cho tới khi trống
                while (propsRoot.childCount > 0)
                {
                    UnityEngine.Object.DestroyImmediate(propsRoot.GetChild(0).gameObject);
                }

                // Dọn các đạo cụ cũ đặt trực tiếp ở gốc prefab (bàn tiệc, kệ sách, thùng rượu đôi) bằng vòng lặp ngược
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

                // Sinh từng prefab đạo cụ mới theo danh sách placements truyền vào
                if (placements != null)
                {
                    foreach (PropPlacement p in placements)
                    {
                        GameObject propPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(p.prefabPath);
                        // Cảnh báo và bỏ qua nếu không tìm thấy file prefab đạo cụ
                        if (propPrefab == null)
                        {
                            Debug.LogWarning($"[RoomGraphicsUpgradeUtility] Missing prop prefab '{p.prefabPath}' for {Path.GetFileName(roomPrefabPath)}");
                            continue;
                        }

                        // Instantiate giữ liên kết prefab gốc bên trong Props ở góc xoay và tỷ lệ chuẩn
                        GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(propPrefab, propsRoot);
                        inst.transform.localPosition = p.localPosition;
                        inst.transform.localRotation = Quaternion.identity;
                        inst.transform.localScale = Vector3.one;

                        // Gắn script InspectableLoreProp nếu đạo cụ có kèm nội dung ghi chú lore để người chơi đọc bằng [E]
                        if (!string.IsNullOrEmpty(p.loreText))
                        {
                            InspectableLoreProp loreProp = GetOrAdd<InspectableLoreProp>(inst);
                            loreProp.Configure(p.loreTitle, p.loreText, 2.6f);
                        }
                    }
                }

                // 5. Gắn tương tác sự kiện phòng kiểu Betrayal (RoomEventInteractable) lên đạo cụ mục tiêu của 7 phòng sự kiện
                string prefabFileName = Path.GetFileNameWithoutExtension(roomPrefabPath);
                // Bỏ tiền tố "Room_" để lấy khóa tra cứu trong RoomEventCatalog
                string roomEventKey = prefabFileName.StartsWith("Room_") ? prefabFileName.Substring(5) : prefabFileName;
                if (HauntedMansion.Events.RoomEventCatalog.TryGetEvent(roomEventKey, out HauntedMansion.Events.RoomEventDefinition evtDef))
                {
                    // Tìm transform con đầu tiên có tên chứa targetPropName (không phân biệt hoa/thường)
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
                    // Gắn RoomEventInteractable với bán kính tương tác 2.8 nếu tìm thấy đạo cụ mục tiêu
                    if (targetProp != null)
                    {
                        HauntedMansion.Events.RoomEventInteractable evtComp = GetOrAdd<HauntedMansion.Events.RoomEventInteractable>(targetProp);
                        evtComp.Configure(evtDef.roomKey, 2.8f);
                    }
                }

                // Lưu lại prefab phòng và ghi log tóm tắt
                PrefabUtility.SaveAsPrefabAsset(roomRoot, roomPrefabPath);
                Debug.Log($"[RoomGraphicsUpgradeUtility] Upgraded {Path.GetFileName(roomPrefabPath)} (WallTheme={wallTheme?.name}, Props={placements?.Length ?? 0}).");
            }
            finally
            {
                // Giải phóng prefab tạm khỏi bộ nhớ
                PrefabUtility.UnloadPrefabContents(roomRoot);
            }
        }

        // Nạp mảng Sprite từ danh sách đường dẫn asset, tự động bỏ qua những đường dẫn không hợp lệ hoặc bị thiếu
        private static Sprite[] LoadSprites(string[] paths)
        {
            List<Sprite> result = new List<Sprite>();
            // Trả về mảng rỗng nếu đầu vào null
            if (paths == null) return result.ToArray();
            foreach (string p in paths)
            {
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                if (s != null) result.Add(s);
            }
            return result.ToArray();
        }

        // Trả về đường dẫn đầy đủ tới prefab đạo cụ theo tên
        private static string PropPath(string prefabName) => $"{PropsPrefabsDir}/{prefabName}.prefab";

        // Nạp TileBase sàn theo tên từ thư mục FloorTilesDir
        private static TileBase LoadFloorTile(string tileName) =>
            AssetDatabase.LoadAssetAtPath<TileBase>($"{FloorTilesDir}/{tileName}.asset");

        // Nạp ScriptableObject WallThemeSO theo tên từ thư mục WallThemesDataDir
        private static WallThemeSO LoadWallTheme(string themeName) =>
            AssetDatabase.LoadAssetAtPath<WallThemeSO>($"{WallThemesDataDir}/{themeName}.asset");

        // Đảm bảo có sẵn Material Unlit dạng file asset bền vững (tùy chọn gán texture chính) để dùng cho hiệu ứng phát sáng/hạt
        private static Material EnsurePersistentUnlitMaterial(string matAssetPath, Texture2D mainTex)
        {
            // Tạo thư mục chứa asset material nếu chưa tồn tại
            string dir = Path.GetDirectoryName(matAssetPath)?.Replace("\\", "/");
            if (!string.IsNullOrEmpty(dir))
                EnsureFolder(dir);

            // Ưu tiên shader Sprite-Unlit-Default của URP 2D, dự phòng sang Sprites/Default nếu thiếu
            Shader unlitShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                              ?? Shader.Find("Sprites/Default");
            if (unlitShader == null)
                return null;

            // Nạp material cũ nếu đã có; nếu chưa có thì tạo mới, còn nếu sai shader thì cập nhật lại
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

            // Gán texture chính nếu được truyền vào (ví dụ texture hạt FX_PortalParticle)
            if (mainTex != null)
            {
                mat.mainTexture = mainTex;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // Tìm material URP 2D Sprite-Lit-Default theo GUID chuẩn, nếu lỗi thì lấy dự phòng từ prefab DoubleWineBarrels
        private static Material ResolveSpriteLitMaterial()
        {
            // Thử tra đường dẫn asset theo GUID cố định của gói URP
            string matPath = AssetDatabase.GUIDToAssetPath(SpriteLitDefaultGuid);
            if (!string.IsNullOrEmpty(matPath))
            {
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat != null)
                    return mat;
            }

            // Cách dự phòng: mượn sharedMaterial từ SpriteRenderer bên trong DoubleWineBarrels.prefab
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(DoubleWineBarrelsPrefabPath);
            if (existing != null)
            {
                SpriteRenderer sr = existing.GetComponentInChildren<SpriteRenderer>(true);
                if (sr != null && sr.sharedMaterial != null)
                    return sr.sharedMaterial;
            }

            // Trả về null nếu cả hai cách đều không tìm thấy material phù hợp
            return null;
        }

        // Tạo đệ quy từng cấp thư mục Unity asset nếu đường dẫn chưa tồn tại trong AssetDatabase
        private static void EnsureFolder(string folderPath)
        {
            string normalized = folderPath.Replace("\\", "/");
            // Thoát sớm nếu thư mục đích đã tồn tại hợp lệ
            if (AssetDatabase.IsValidFolder(normalized))
                return;

            // Tách theo dấu '/' và tạo dần từng thư mục con từ gốc trở xuống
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

        // Lấy component T có sẵn trên GameObject; nếu chưa có thì tự động gắn mới rồi trả về
        private static T GetOrAdd<T>(GameObject obj) where T : Component
        {
            T comp = obj.GetComponent<T>();
            if (comp == null) comp = obj.AddComponent<T>();
            return comp;
        }

        // Phiên bản tiện lợi nhận vào Component bất kỳ và gọi sang GetOrAdd<T>(GameObject)
        private static T GetOrAdd<T>(Component host) where T : Component
        {
            return GetOrAdd<T>(host.gameObject);
        }    }
}
#endif
