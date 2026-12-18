#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;
using HauntedMansion.Scenario;

namespace HauntedMansion.Editor
{
    // Công cụ Editor tự động chạy toàn bộ thiết lập tích hợp Tuần 3 (đồ họa phòng, dọn prop trùng, nghi thức phòng gương và dữ liệu phòng)
    public static class Week3IntegrationSetup
    {
        // Danh sách đường dẫn tất cả prefab phòng cần dọn dẹp tile trùng lặp trên Tilemap_Props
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

        // Menu chạy trọn bộ thiết lập Việt hóa: tạo font Gothic, tích hợp phòng và thiết lập ánh sáng
        [MenuItem("Tools/Haunted Mansion/Execute All Vietnamese Overhaul Setup")]
        public static void ExecuteAllOverhaulSetup()
        {
            // Bước 1: Tạo tài nguyên TMP Font Asset phong cách Gothic hỗ trợ tiếng Việt
            GothicFontAssetGenerator.GenerateGothicFontAsset();
            // Bước 2: Chạy quy trình tích hợp phòng, dọn tile trùng và tạo dữ liệu RoomDataSO
            ExecuteIntegrationSetup();
            // Bước 3: Áp dụng nâng cấp nghệ thuật và ánh sáng của Tuần 3
            LightingSetupUtility.SetupWeek3ArtAndLighting();
            // Lưu toàn bộ thay đổi tài nguyên xuống ổ đĩa
            AssetDatabase.SaveAssets();
            // Làm mới cơ sở dữ liệu tài nguyên của Unity Editor
            AssetDatabase.Refresh();
            // Ghi log xác nhận đã hoàn tất toàn bộ thiết lập
            Debug.Log("[Week3IntegrationSetup] ALL Vietnamese Overhaul setup COMPLETED!");
        }

        // Menu thực hiện quy trình tích hợp Tuần 3 cho 11 phòng, ánh sáng và nội dung cốt truyện
        [MenuItem("Tools/Haunted Mansion/Execute Week 3 Integration Setup")]
        public static void ExecuteIntegrationSetup()
        {
            // Ghi log bắt đầu quá trình tích hợp
            Debug.Log("[Week3IntegrationSetup] Starting integration setup (11 Rooms + Lighting + Storytelling)...");

            // 1. Áp dụng nâng cấp tường, sàn theo chủ đề, Light2D gắn sẵn cho prop và 11 phòng thiết kế riêng
            RoomGraphicsUpgradeUtility.UpgradeAllRoomGraphics();

            // 2. Xóa các prop bị vẽ trùng trên Tilemap_Props trong tất cả prefab phòng
            CleanDuplicatePropsOnTilemaps();

            // 3. Gắn component MirrorRoomRitual vào prefab phòng gương Room_MirrorRoom.prefab
            SetupMirrorRoomRitual();

            // 4. Sinh toàn bộ 11 asset RoomDataSO kèm mô tả cốt truyện Gothic
            Generate11RoomDataAssets();

            // Lưu toàn bộ asset vừa tạo hoặc cập nhật
            AssetDatabase.SaveAssets();
            // Làm mới AssetDatabase để Editor nhận diện thay đổi ngay
            AssetDatabase.Refresh();

            // Ghi log thông báo hoàn tất tích hợp
            Debug.Log("[Week3IntegrationSetup] Integration setup COMPLETED successfully!");
        }

        // Duyệt qua toàn bộ prefab phòng và xóa sạch tile trên lớp Tilemap_Props để tránh trùng lặp đồ vật
        public static void CleanDuplicatePropsOnTilemaps()
        {
            // Lặp qua từng đường dẫn prefab trong danh sách
            foreach (string roomPath in BespokeRoomPaths)
            {
                // Bỏ qua và cảnh báo nếu file prefab không tồn tại
                if (!File.Exists(roomPath))
                {
                    Debug.LogWarning($"[Week3IntegrationSetup] Room prefab not found: {roomPath}");
                    continue;
                }

                // Tải nội dung prefab vào scene tạm để chỉnh sửa an toàn
                GameObject root = PrefabUtility.LoadPrefabContents(roomPath);
                // Bỏ qua nếu không thể tải prefab
                if (root == null) continue;

                // Lấy tất cả Tilemap con, kể cả object đang bị tắt
                Tilemap[] tilemaps = root.GetComponentsInChildren<Tilemap>(true);
                // Cờ đánh dấu prefab có bị thay đổi hay không để chỉ lưu khi cần
                bool modified = false;

                // Kiểm tra từng Tilemap tìm thấy trong prefab
                foreach (var tm in tilemaps)
                {
                    // Nếu tên Tilemap trùng "Tilemap_Props" (không phân biệt hoa thường) thì xóa toàn bộ tile
                    if (tm != null && tm.name.Equals("Tilemap_Props", System.StringComparison.OrdinalIgnoreCase))
                    {
                        // Đếm số tile hiện có trước khi xóa để ghi log đối chiếu
                        int countBefore = tm.GetUsedTilesCount();
                        // Xóa sạch tất cả tile trên lớp này
                        tm.ClearAllTiles();
                        // Đánh dấu prefab đã được chỉnh sửa
                        modified = true;
                        // Ghi log số tile đã dọn và tên file prefab
                        Debug.Log($"[Week3IntegrationSetup] Cleared {countBefore} tiles from Tilemap_Props in {Path.GetFileName(roomPath)}");
                    }
                }

                // Lưu lại prefab nếu có ít nhất một Tilemap_Props được dọn sạch
                if (modified)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, roomPath);
                }
                // Giải phóng bộ nhớ scene tạm của prefab sau khi xử lý xong
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Gắn script nghi thức MirrorRoomRitual vào prefab phòng gương nếu chưa có
        public static void SetupMirrorRoomRitual()
        {
            // Đường dẫn cố định tới prefab phòng gương
            string mirrorPath = "Assets/_Game/Prefabs/Rooms/Room_MirrorRoom.prefab";
            // Nếu file prefab không tồn tại thì cảnh báo rồi thoát sớm
            if (!File.Exists(mirrorPath))
            {
                Debug.LogWarning($"[Week3IntegrationSetup] Mirror room prefab not found: {mirrorPath}");
                return;
            }

            // Mở nội dung prefab phòng gương để chỉnh sửa
            GameObject root = PrefabUtility.LoadPrefabContents(mirrorPath);
            // Thoát nếu việc tải prefab thất bại
            if (root == null) return;

            // Kiểm tra xem object gốc đã có component MirrorRoomRitual chưa
            MirrorRoomRitual ritual = root.GetComponent<MirrorRoomRitual>();
            // Chỉ gắn mới và lưu lại prefab khi component chưa tồn tại
            if (ritual == null)
            {
                // Thêm component nghi thức phòng gương vào gốc prefab
                ritual = root.AddComponent<MirrorRoomRitual>();
                // Ghi log xác nhận đã gắn script thành công
                Debug.Log("[Week3IntegrationSetup] Attached MirrorRoomRitual to Room_MirrorRoom.prefab");
                // Lưu prefab đã chỉnh sửa
                PrefabUtility.SaveAsPrefabAsset(root, mirrorPath);
            }
            // Giải phóng nội dung prefab đã tải tạm
            PrefabUtility.UnloadPrefabContents(root);
        }

        // Hàm giữ tương thích tên cũ, chuyển tiếp sang hàm sinh 11 asset phòng hiện tại
        public static void Generate10RoomDataAssets() => Generate11RoomDataAssets();

        // Tạo hoặc cập nhật toàn bộ 11 asset RoomDataSO với cấu hình loại phòng, kịch bản và mô tả tiếng Việt
        public static void Generate11RoomDataAssets()
        {
            // Thư mục đích chứa các asset RoomDataSO
            string dataDir = "Assets/_Game/Data/Rooms";
            // Tự động tạo thư mục nếu chưa tồn tại
            if (!Directory.Exists(dataDir))
            {
                Directory.CreateDirectory(dataDir);
            }

            // Phòng Sảnh Chính (Foyer): phòng an toàn khởi đầu, không sinh vật phẩm ngẫu nhiên
            CreateOrUpdateRoomDataSO("RoomData_Foyer", "Foyer", RoomType.Foyer, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Foyer.prefab",
                "Chiếc đồng hồ quả lắc dừng lại lúc 11:47 đêm — ánh lửa lò sưởi giữ ấm nơi ngưỡng cửa trước cơn bão.",
                isSafe: true, isGun: false, isWine: false, isLib: false, isMirror: false, itemProb: 0f);

            // Phòng Làm Việc (Study): phòng thường, tỷ lệ rơi vật phẩm thấp
            CreateOrUpdateRoomDataSO("RoomData_Study", "Study", RoomType.Normal, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Study.prefab",
                "Những sợi chỉ đỏ nối ảnh các điều tra viên mất tích trên bảng ghim bên cạnh chiếc két sắt khóa kín.",
                isSafe: false, isGun: false, isWine: false, isLib: false, isMirror: false, itemProb: 0.2f);

            // Phòng Thư Viện (Library): phòng thường đặc biệt (isLib = true), tỷ lệ vật phẩm 50%
            CreateOrUpdateRoomDataSO("RoomData_Library", "Library", RoomType.Normal, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Library.prefab",
                "Ánh trăng lạnh rọi qua những giá sách cao vút nơi hồn ma vị quản thư vẫn lật giở các trang cổ thư cấm.",
                isSafe: false, isGun: false, isWine: false, isLib: true, isMirror: false, itemProb: 0.5f);

            // Nhà Bếp (Kitchen): phòng thường, tỷ lệ vật phẩm 20%
            CreateOrUpdateRoomDataSO("RoomData_Kitchen", "Kitchen", RoomType.Normal, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Kitchen.prefab",
                "Than hồng vẫn cháy rực trong bếp gang dù bữa tiệc nửa đêm đã bị bỏ dở trong hỗn loạn.",
                isSafe: false, isGun: false, isWine: false, isLib: false, isMirror: false, itemProb: 0.2f);

            // Nhà Kính (Conservatory): phòng thường, tỷ lệ vật phẩm 30%
            CreateOrUpdateRoomDataSO("RoomData_Conservatory", "Conservatory", RoomType.Normal, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Conservatory.prefab",
                "Những tấm kính vỡ để mưa bão nuôi lớn bụi gai đen và hoa đỏ độc quanh đài phun nước phủ rêu.",
                isSafe: false, isGun: false, isWine: false, isLib: false, isMirror: false, itemProb: 0.3f);

            // Gác Mái (Attic): phòng vật phẩm chứa áo giáp, chắc chắn có đồ (100%)
            CreateOrUpdateRoomDataSO("RoomData_Attic", "Attic", RoomType.Item, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Attic.prefab",
                "Dưới những xà gỗ mục và hòm đồ bỏ quên có giấu một chiếc áo giáp chống đạn gia cố.",
                isSafe: false, isGun: false, isWine: false, isLib: false, isMirror: false, itemProb: 1.0f);

            // Kho Vũ Khí (Armory): phòng súng (isGun = true), chắc chắn có vật phẩm (100%)
            CreateOrUpdateRoomDataSO("RoomData_Armory", "Armory", RoomType.Item, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Armory.prefab",
                "Ánh lửa lò than phản chiếu trên thanh kiếm gỉ và tủ súng cổ cất giữ khẩu súng lục bạc.",
                isSafe: false, isGun: true, isWine: false, isLib: false, isMirror: false, itemProb: 1.0f);

            // Hầm Rượu (Wine Cellar): phòng sự kiện gắn với kịch bản Kẻ Sát Nhân (Maniac)
            CreateOrUpdateRoomDataSO("RoomData_WineCellar", "Wine Cellar", RoomType.Event, ScenarioType.Maniac,
                "Assets/_Game/Prefabs/Rooms/Room_WineCellar.prefab",
                "Những thùng rượu ẩm mốc bốc mùi rượu chua dưới chiếc đèn chùm sắt khổng lồ treo bằng sợi cáp sờn.",
                isSafe: false, isGun: false, isWine: true, isLib: false, isMirror: false, itemProb: 0f);

            // Phòng Thí Nghiệm (Laboratory): phòng vật phẩm chứa giày da nhẹ, chắc chắn có đồ (100%)
            CreateOrUpdateRoomDataSO("RoomData_Laboratory", "Laboratory", RoomType.Item, ScenarioType.None,
                "Assets/_Game/Prefabs/Rooms/Room_Laboratory.prefab",
                "Bình chưng cất sủi bọt xanh bên cạnh tinh thể tím — nhà giả kim đã bỏ lại đôi giày da nhẹ.",
                isSafe: false, isGun: false, isWine: false, isLib: false, isMirror: false, itemProb: 1.0f);

            // Hầm Mộ (Crypt): phòng sự kiện gắn với kịch bản Ác Linh (Ghost), tỷ lệ vật phẩm 80%
            CreateOrUpdateRoomDataSO("RoomData_Crypt", "Crypt", RoomType.Event, ScenarioType.Ghost,
                "Assets/_Game/Prefabs/Rooms/Room_Crypt.prefab",
                "Ánh đuốc chập chờn soi rọi những bia mộ cổ và chiếc quan tài đá bị cào xước từ bên trong.",
                isSafe: false, isGun: false, isWine: false, isLib: false, isMirror: false, itemProb: 0.8f);

            // Phòng Gương (Mirror Room): phòng nghi thức đặc biệt gắn với kịch bản Ác Linh (Ghost)
            CreateOrUpdateRoomDataSO("RoomData_MirrorRoom", "Mirror Room", RoomType.Event, ScenarioType.Ghost,
                "Assets/_Game/Prefabs/Rooms/Room_MirrorRoom.prefab",
                "Những tấm gương hư không phản chiếu bầu trời sao quanh tượng Lich cổ — mang 3 vật phẩm tới đây để mở khe phong ấn.",
                isSafe: false, isGun: false, isWine: false, isLib: false, isMirror: true, itemProb: 0f);
        }

        // Tạo mới hoặc cập nhật thông số cho một file asset RoomDataSO theo đường dẫn cho trước
        private static void CreateOrUpdateRoomDataSO(string assetName, string roomName, RoomType type, ScenarioType affinity,
            string prefabPath, string desc, bool isSafe, bool isGun, bool isWine, bool isLib, bool isMirror, float itemProb)
        {
            // Ghép đường dẫn đầy đủ của file asset đích
            string path = $"Assets/_Game/Data/Rooms/{assetName}.asset";
            // Thử tải asset đã có sẵn trên ổ đĩa
            RoomDataSO asset = AssetDatabase.LoadAssetAtPath<RoomDataSO>(path);
            // Nếu chưa tồn tại thì khởi tạo ScriptableObject mới và lưu thành file asset
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<RoomDataSO>();
                AssetDatabase.CreateAsset(asset, path);
            }

            // Gán tên phòng hiển thị nội bộ
            asset.roomName = roomName;
            // Gán loại phòng (Foyer, Normal, Item, Event)
            asset.roomType = type;
            // Gán thiên hướng kịch bản Boss liên quan tới phòng
            asset.scenarioAffinity = affinity;
            // Tải và gán tham chiếu prefab tương ứng với phòng
            asset.roomPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            // Gán đoạn mô tả không khí và cốt truyện của phòng
            asset.description = desc;
            // Gán cờ phòng an toàn (Sảnh Chính)
            asset.isSafeRoom = isSafe;
            // Gán cờ phòng vũ khí/súng
            asset.isGunRoom = isGun;
            // Gán cờ hầm rượu chứa bẫy đèn chùm
            asset.isWineCellar = isWine;
            // Gán cờ thư viện
            asset.isLibrary = isLib;
            // Gán cờ phòng gương dùng cho nghi thức phong ấn
            asset.isMirrorRoom = isMirror;
            // Gán xác suất sinh vật phẩm trong phòng
            asset.itemSpawnProbability = itemProb;

            // Đánh dấu asset đã thay đổi để AssetDatabase.SaveAssets ghi xuống đĩa
            EditorUtility.SetDirty(asset);
            // Ghi log xác nhận đã tạo hoặc cập nhật asset
            Debug.Log($"[Week3IntegrationSetup] Created/Updated {path}");
        }
    }
}
#endif
