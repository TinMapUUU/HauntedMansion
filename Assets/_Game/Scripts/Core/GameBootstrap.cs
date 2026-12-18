using UnityEngine;
using UnityEngine.SceneManagement;
using HauntedMansion.Combat;
using HauntedMansion.Enemy;
using HauntedMansion.Events;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

namespace HauntedMansion.Core
{
    // Lớp tĩnh chịu trách nhiệm tự động khởi tạo các hệ thống quản lý và component của Player mỗi khi tải scene gameplay.
    public static class GameBootstrap
    {
        // Tự động chạy sau khi scene đầu tiên được tải xong để đăng ký sự kiện chuyển cảnh và dựng các manager cần thiết.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitializeGame()
        {
            // Hủy đăng ký trước rồi đăng ký lại để tránh gắn trùng sự kiện khi chạy Play Mode mà tắt domain reload.
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            // Khởi tạo ngay cho scene hiện tại đang mở.
            InitializeScene();
        }

        // Xử lý sự kiện mỗi khi Unity tải xong một scene mới.
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Chỉ khởi tạo lại hệ thống khi scene được tải theo chế độ Single (thay thế hoàn toàn scene cũ).
            if (mode == LoadSceneMode.Single)
                InitializeScene();
        }

        // Dọn khóa input modal, đảm bảo AudioManager tồn tại và dựng toàn bộ hệ thống gameplay nếu không phải menu chính.
        private static void InitializeScene()
        {
            // Giải phóng toàn bộ khóa nhập liệu modal còn sót lại từ scene trước.
            ModalInputLock.ReleaseAll();
            // Đảm bảo hệ thống âm thanh tồn tại xuyên suốt cả MainMenu lẫn Game.
            HauntedMansion.Audio.AudioManager.EnsureInstance();
            // Nếu scene hiện tại là menu chính (không phải scene chơi) thì dừng sớm, không dựng manager gameplay.
            if (!IsGameplayScene(SceneManager.GetActiveScene()))
                return;

            // Khởi tạo đầy đủ các đối tượng quản lý trong scene gameplay.
            EnsureManagers();
            // Gắn các component còn thiếu cho nhân vật Player.
            EnsurePlayerComponents();
        }

        // Kiểm tra một scene có phải là scene gameplay hay không (trả về false nếu là màn hình menu chính).
        public static bool IsGameplayScene(Scene scene)
        {
            // So sánh tên scene không phân biệt hoa thường với tên scene menu chính.
            if (scene.IsValid() &&
                string.Equals(scene.name, GameManager.MainMenuSceneName, System.StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            // Kiểm tra dự phòng xem trong scene có tồn tại MainMenuController hay không.
            if (Object.FindAnyObjectByType<MainMenuController>() != null)
            {
                return false;
            }

            // Không thuộc menu chính nên coi là scene gameplay hợp lệ.
            return true;
        }

        // Tìm hoặc tạo đối tượng gốc [System_Managers] và đảm bảo toàn bộ manager cốt lõi đều có mặt trong scene.
        public static void EnsureManagers()
        {
            // Tìm GameObject gốc chứa các hệ thống quản lý; nếu chưa có thì tạo mới để scene tự sở hữu toàn bộ vòng đời ván chơi.
            GameObject managersRoot = GameObject.Find("[System_Managers]");
            if (managersRoot == null)
            {
                managersRoot = new GameObject("[System_Managers]");
            }

            // Đảm bảo đồ thị phòng dinh thự (MansionGraph) tồn tại.
            if (MansionGraph.Instance == null)
            {
                GameObject obj = new GameObject("MansionGraph");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<MansionGraph>();
            }

            // Đảm bảo bộ điều phối vòng đời game (GameManager) tồn tại.
            if (GameManager.Instance == null)
            {
                GameObject obj = new GameObject("GameManager");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<GameManager>();
            }

            // Đảm bảo bộ quản lý lượt chơi (TurnManager) tồn tại.
            if (TurnManager.Instance == null)
            {
                GameObject obj = new GameObject("TurnManager");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<TurnManager>();
            }

            // Đảm bảo bộ quản lý kịch bản boss (ScenarioManager) tồn tại.
            if (ScenarioManager.Instance == null)
            {
                GameObject obj = new GameObject("ScenarioManager");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<ScenarioManager>();
            }

            // Đảm bảo bộ triệu hồi quái pha Haunt (HauntSpawnManager) tồn tại.
            if (HauntSpawnManager.Instance == null)
            {
                GameObject obj = new GameObject("HauntSpawnManager");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<HauntSpawnManager>();
            }

            // Đảm bảo hệ thống chiến đấu bằng xúc xắc (DiceCombatSystem) tồn tại.
            if (DiceCombatSystem.Instance == null)
            {
                GameObject obj = new GameObject("DiceCombatSystem");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<DiceCombatSystem>();
            }

            // Đảm bảo bộ quản lý túi đồ tồn tại và luôn cấp súng lục khởi đầu khi túi đồ trống.
            if (InventoryManager.Instance == null)
            {
                GameObject obj = new GameObject("InventoryManager");
                obj.transform.SetParent(managersRoot.transform);
                InventoryManager inv = obj.AddComponent<InventoryManager>();
                // Túi đồ mới tạo nên cấp ngay vũ khí khởi đầu cho người chơi.
                GrantStartingRevolver(inv);
            }
            else if (InventoryManager.Instance.ItemCount == 0)
            {
                // Nếu đã có InventoryManager nhưng chưa có vật phẩm nào thì vẫn cấp súng lục khởi đầu.
                GrantStartingRevolver(InventoryManager.Instance);
            }

            // Đảm bảo bộ quản lý sự kiện phòng (RoomEventManager) tồn tại.
            if (RoomEventManager.Instance == null)
            {
                GameObject obj = new GameObject("RoomEventManager");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<RoomEventManager>();
            }

            // Đảm bảo bộ quản lý sự kiện ngẫu nhiên trong dinh thự (RandomMansionEventManager) tồn tại.
            if (RandomMansionEventManager.Instance == null)
            {
                GameObject obj = new GameObject("RandomMansionEventManager");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<RandomMansionEventManager>();
            }

            // Đảm bảo sổ tay nhiệm vụ (QuestJournalManager) tồn tại.
            if (QuestJournalManager.Instance == null)
            {
                GameObject obj = new GameObject("QuestJournalManager");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<QuestJournalManager>();
            }

            // Đảm bảo bộ quản lý giao diện (UIManager) tồn tại.
            if (UIManager.Instance == null)
            {
                GameObject obj = new GameObject("UIManager");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<UIManager>();
            }

            // Đảm bảo bộ quản lý ánh sáng dinh thự (MansionLightingManager) tồn tại.
            if (HauntedMansion.Effects.MansionLightingManager.Instance == null)
            {
                GameObject obj = new GameObject("MansionLightingManager");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<HauntedMansion.Effects.MansionLightingManager>();
            }

            // Đảm bảo bộ đạo diễn âm thanh theo tình huống (GameAudioDirector) tồn tại.
            if (HauntedMansion.Audio.GameAudioDirector.Instance == null)
            {
                GameObject obj = new GameObject("GameAudioDirector");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<HauntedMansion.Audio.GameAudioDirector>();
            }

            // Đảm bảo bộ điều khiển phản hồi chiến đấu (CombatFeedbackController) tồn tại.
            if (HauntedMansion.Effects.CombatFeedbackController.Instance == null)
            {
                GameObject obj = new GameObject("CombatFeedbackController");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<HauntedMansion.Effects.CombatFeedbackController>();
            }

            // Đảm bảo bộ đạo diễn hiệu ứng tổng hợp (GameFeedbackDirector) tồn tại.
            if (HauntedMansion.Effects.GameFeedbackDirector.Instance == null)
            {
                GameObject obj = new GameObject("GameFeedbackDirector");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<HauntedMansion.Effects.GameFeedbackDirector>();
            }

            // Ghi log xác nhận toàn bộ hệ thống cốt lõi và HUD runtime đã sẵn sàng.
            Debug.Log("[GameBootstrap] All Haunted Mansion core systems and runtime HUD bootstrapped successfully.");
        }

        // Đảm bảo GameObject người chơi có đầy đủ các component chỉ số và bắn súng khi vào game.
        public static void EnsurePlayerComponents()
        {
            // Tìm nhân vật Player thông qua component theo dõi phòng hiện tại.
            PlayerRoomTracker tracker = Object.FindAnyObjectByType<PlayerRoomTracker>();
            // Nếu scene chưa có Player thì thoát sớm để tránh lỗi tham chiếu null.
            if (tracker == null)
                return;

            // Lấy GameObject chứa Player để kiểm tra và bổ sung component còn thiếu.
            GameObject playerObj = tracker.gameObject;

            if (playerObj.GetComponent<PlayerStats>() == null) // Kiểm tra đối tượng Player đã có component PlayerStats quản lý chỉ số hay chưa
            {
                playerObj.AddComponent<PlayerStats>(); // Nếu chưa có, tự động gắn thêm component PlayerStats vào nhân vật Player
                Debug.Log("[GameBootstrap] Added PlayerStats to Player GameObject."); // Ghi log ra Console xác nhận đã gắn PlayerStats thành công lúc khởi tạo
            }

            if (playerObj.GetComponent<PlayerGunCombat>() == null) // Kiểm tra Player đã được gắn component PlayerGunCombat xử lý bắn súng chưa
            {
                playerObj.AddComponent<PlayerGunCombat>(); // Nếu thiếu, tự động gắn PlayerGunCombat để nhân vật dùng súng khi vào game
                Debug.Log("[GameBootstrap] Added PlayerGunCombat to Player GameObject."); // Ghi log xác nhận đã bổ sung component PlayerGunCombat cho Player
            }
        }

        private static void GrantStartingRevolver(InventoryManager inv) // Hàm cấp cho người chơi khẩu súng lục khởi đầu nếu kho đồ trống
        {
            // Bỏ qua nếu tham chiếu InventoryManager truyền vào bị null.
            if (inv == null)
                return;

            // Tạo dữ liệu vật phẩm súng lục cổ mặc định với +1 xúc xắc giao tranh và khả năng bắn tầm xa.
            ItemData startingGun = new ItemData
            {
                itemId = "starting_revolver",
                itemName = "Old Revolver",
                itemType = ItemType.Gun,
                ammo = 4,
                bonusDice = 1,
                description = "Súng lục cổ đạn VÔ HẠN. Cộng +1 viên xúc xắc khi giao tranh và cho phép bắn tầm xa 1–2 phòng (hồi chiêu 1 lượt)."
            };
            // Thêm khẩu súng khởi đầu vào túi đồ người chơi.
            inv.AddItem(startingGun);
        }
    }
}
