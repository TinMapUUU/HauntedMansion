using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using HauntedMansion.Effects;
using HauntedMansion.UI;

namespace HauntedMansion.Editor
{
    // Lớp công cụ Editor tự động dựng cảnh MainMenu.unity gồm:
    // - Main Camera (có AudioListener và GothicBackdropController)
    // - EventSystem dùng InputSystemUIInputModule (bắt buộc khi activeInputHandler = 1)
    // - Canvas kiểu ScreenSpaceOverlay (1920x1080, Match 0.5) kèm MainMenuController đã gán sẵn tài nguyên
    // - Sao chép ảnh chân dung dùng an toàn khi build standalone vào Assets/_Game/Resources/Portraits/
    // - Cấu hình EditorBuildSettings: [0] MainMenu.unity, [1] Game.unity
    public static class MainMenuSceneBuilder
    {
        // Đường dẫn file scene Menu chính được sinh ra
        public const string MainMenuScenePath = "Assets/_Game/Scenes/MainMenu.unity";
        // Đường dẫn file scene gameplay chính
        public const string GameScenePath = "Assets/_Game/Scenes/Game.unity";
        // Thư mục đích trong Resources để nạp ảnh chân dung Boss khi chạy bản build
        private const string ResourcesPortraitsDir = "Assets/_Game/Resources/Portraits";

        // Hàm chính tạo mới cảnh MainMenu, gán tài nguyên và cập nhật thứ tự scene trong Build Settings
        [MenuItem("Tools/Haunted Mansion/Build MainMenu Scene & Setup Build Settings")]
        public static void BuildMainMenuScene()
        {
            // Đảm bảo ảnh chân dung đã được sao chép vào thư mục Resources trước khi dựng scene
            EnsureStandalonePortraits();

            // Lưu lại đường dẫn scene đang mở để lát nữa mở lại cho người dùng
            string prevScenePath = SceneManager.GetActiveScene().path;
            // Tạo một scene trống mới hoàn toàn và chuyển sang làm scene hiện tại
            Scene menuScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Tạo Main Camera kèm AudioListener và GothicBackdropController
            GameObject camObj = new GameObject("Main Camera");
            // Gắn tag MainCamera để Camera.main nhận diện đúng
            camObj.tag = "MainCamera";
            // Đặt camera lùi về trục Z = -10 để quan sát mặt phẳng 2D tại Z = 0
            camObj.transform.position = new Vector3(0f, 0f, -10f);
            // Thêm thành phần Camera và cấu hình chế độ trực giao (Orthographic)
            Camera cam = camObj.AddComponent<Camera>();
            cam.orthographic = true;
            // Thiết lập tầm nhìn dọc của camera là 8 đơn vị thế giới
            cam.orthographicSize = 8f;
            // Xóa màn hình bằng màu nền đơn sắc thay vì skybox
            cam.clearFlags = CameraClearFlags.SolidColor;
            // Chọn màu nền xanh đen tối kiểu gothic
            cam.backgroundColor = new Color(0.031f, 0.031f, 0.063f, 1f);
            // Thêm AudioListener để nghe âm thanh và nhạc nền trong menu
            camObj.AddComponent<AudioListener>();
            // Thêm controller điều khiển phông nền dinh thự gothic
            camObj.AddComponent<GothicBackdropController>();

            // 2. Tạo EventSystem dùng InputSystemUIInputModule (quan trọng: dự án chỉ dùng New Input System)
            GameObject evtObj = new GameObject("EventSystem");
            // Thêm thành phần EventSystem quản lý tương tác chuột/bàn phím trên UI
            evtObj.AddComponent<EventSystem>();
            // Dùng module nhập liệu của Input System mới thay vì StandaloneInputModule cũ
            evtObj.AddComponent<InputSystemUIInputModule>();

            // 3. Tạo Canvas của MainMenu và gắn MainMenuController
            GameObject canvasObj = new GameObject("MainMenu_Canvas");
            // Thêm Canvas vẽ UI trực tiếp lên màn hình và đặt thứ tự hiển thị là 10
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;

            // Thêm CanvasScaler để UI tự co giãn theo độ phân giải chuẩn Full HD
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            // Cân bằng mức độ co giãn giữa chiều rộng và chiều cao
            scaler.matchWidthOrHeight = 0.5f;

            // Thêm GraphicRaycaster để các nút UI nhận được sự kiện click chuột
            canvasObj.AddComponent<GraphicRaycaster>();

            // Gắn script điều khiển logic và dựng giao diện Main Menu
            MainMenuController controller = canvasObj.AddComponent<MainMenuController>();

            // Nạp font chữ pixel gothic và các sprite kiến trúc cần dùng từ AssetDatabase
            TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Game/Art/Fonts/PixelGothic_SDF.asset");
            Sprite doubleDoor = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Packs/Architecture/Prop_Gothic_DoubleDoor.png");
            Sprite archedWindow = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Packs/Architecture/Prop_Gothic_ArchedWindow.png");

            // Thu thập danh sách 6 khung hình sprite hoạt ảnh ngọn đuốc treo tường
            List<Sprite> torches = new List<Sprite>();
            for (int i = 0; i < 6; i++)
            {
                // Nạp từng khung hình thứ i theo đường dẫn cố định
                Sprite t = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Game/Art/Packs/Fire/Anim_Torch_Wall_{i}.png");
                // Chỉ thêm vào danh sách nếu sprite tồn tại hợp lệ
                if (t != null) torches.Add(t);
            }

            // Truyền toàn bộ tài nguyên đã nạp vào controller để lưu serialized
            controller.ConfigureAssets(font, doubleDoor, archedWindow, torches.ToArray());
            // Đánh dấu controller đã thay đổi để Unity chắc chắn ghi dữ liệu khi lưu scene
            EditorUtility.SetDirty(controller);

            // Tạo thư mục Scenes nếu chưa có và lưu scene MainMenu xuống đĩa
            Directory.CreateDirectory("Assets/_Game/Scenes");
            EditorSceneManager.SaveScene(menuScene, MainMenuScenePath);

            // 4. Cấu hình danh sách scene trong Build Settings: [0] MainMenu.unity, [1] Game.unity
            List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true)
            };
            EditorBuildSettings.scenes = buildScenes.ToArray();

            // Lưu tất cả asset thay đổi và làm mới AssetDatabase
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Áp dụng cấu hình scene khởi động mặc định khi bấm Play trong Editor
            PlayModeStartSceneConfigurator.ApplyConfiguration();

            // Mở lại scene trước đó (ví dụ Game.unity) nếu có và khác với MainMenu
            if (!string.IsNullOrEmpty(prevScenePath) && File.Exists(prevScenePath) && prevScenePath != MainMenuScenePath)
            {
                EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
            }

            // Ghi log xác nhận đã dựng xong scene và cập nhật Build Settings thành công
            Debug.Log($"[MainMenuSceneBuilder] Built {MainMenuScenePath} and set Build Settings ([0] MainMenu, [1] Game).");
        }

        // Hàm đảm bảo các ảnh chân dung Boss có mặt trong thư mục Resources cho bản build độc lập
        private static void EnsureStandalonePortraits()
        {
            // Tạo thư mục Resources/Portraits nếu chưa tồn tại
            Directory.CreateDirectory(ResourcesPortraitsDir);
            // Sao chép sprite chân dung Maniac vào Resources
            CopySpriteToResources("Assets/_Game/Art/Characters/Char_Maniac.png", $"{ResourcesPortraitsDir}/Char_Maniac.png");
            // Sao chép sprite chân dung Ghost vào Resources
            CopySpriteToResources("Assets/_Game/Art/Characters/Char_Ghost.png", $"{ResourcesPortraitsDir}/Char_Ghost.png");
            // Làm mới AssetDatabase đồng bộ để Unity nhận diện ngay file mới
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        // Hàm sao chép một file sprite từ thư mục Art sang Resources và cấu hình import pixel art sắc nét
        private static void CopySpriteToResources(string srcPath, string dstPath)
        {
            // Thoát sớm nếu không tìm thấy file ảnh nguồn
            if (!File.Exists(srcPath))
                return;

            // Ghi đè file ảnh đích bằng file nguồn và bắt Unity import đồng bộ ngay lập tức
            File.Copy(srcPath, dstPath, overwrite: true);
            AssetDatabase.ImportAsset(dstPath, ImportAssetOptions.ForceSynchronousImport);

            // Lấy TextureImporter của file đích để chỉnh các thông số nhập ảnh
            TextureImporter imp = AssetImporter.GetAtPath(dstPath) as TextureImporter;
            if (imp != null)
            {
                // Đặt kiểu texture là Sprite đơn
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                // Dùng bộ lọc Point để giữ nét pixel art không bị mờ
                imp.filterMode = FilterMode.Point;
                // Tắt nén ảnh để đảm bảo chất lượng màu gốc
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                // Lưu cấu hình importer và reimport lại texture
                imp.SaveAndReimport();
            }
        }
    }
}
