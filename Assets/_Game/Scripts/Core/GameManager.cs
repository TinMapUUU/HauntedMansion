using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using HauntedMansion.Combat;
using HauntedMansion.Effects;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

namespace HauntedMansion.Core
{
    public enum GamePhase
    {
        Exploration,
        Haunt,
        GameOver,
        Victory
    }

    [System.Serializable]
    public class SetpointSnapshot
    {
        public PlayerStatsSnapshot playerStats;
        public InventorySnapshot inventory;
        public ScenarioType scenario;
        public bool isValid;

        public SetpointSnapshot(PlayerStatsSnapshot pStats, InventorySnapshot inv, ScenarioType scen) // Hàm khởi tạo bản chụp Setpoint lưu trạng thái người chơi ngay trước pha Haunt.
        {
            playerStats = pStats; // Lưu bản sao chỉ số Might, Sanity, Speed và tọa độ đứng của người chơi.
            inventory = inv; // Lưu danh sách toàn bộ vật phẩm đang có trong túi đồ tại thời điểm Haunt.
            scenario = scen; // Lưu kịch bản boss đã chọn (Maniac hoặc Ghost) để tái sinh đúng boss khi hồi sinh.
            isValid = true; // Đánh dấu bản chụp Setpoint này hợp lệ và sẵn sàng dùng để hồi sinh.
        }
    }

    public class GameManager : MonoBehaviour // Lớp điều phối trung tâm quản lý vòng đời ván chơi, pha game và Setpoint.
    {
        public const string MainMenuSceneName = "MainMenu"; // Tên hằng số của scene Menu chính dùng khi chuyển cảnh bằng code.
        public const string GameSceneName = "Game"; // Tên hằng số của scene chơi chính dùng khi bắt đầu hoặc restart ván.

        public static GameManager Instance { get; private set; } // Thuộc tính Singleton cho phép mọi hệ thống truy cập nhanh GameManager.

        public static void SetInstance(GameManager instance)
        {
            Instance = instance;
        }

        [SerializeField] private GamePhase currentPhase = GamePhase.Exploration;

        private SetpointSnapshot setpointSnapshot = null;
        private PlayerStats boundPlayerStats = null;

        public GamePhase CurrentPhase => currentPhase;
        public bool HasSetpoint => setpointSnapshot != null && setpointSnapshot.isValid;
        public float VictoryUiDelaySeconds { get; private set; }

        public event Action<GamePhase> OnGamePhaseChanged;
        public event Action<string> OnGameOverTriggered;
        public event Action<string> OnVictoryTriggered;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void OnDestroy()
        {
            if (boundPlayerStats != null)
            {
                boundPlayerStats.OnPlayerDied -= HandlePlayerDied;
                boundPlayerStats = null;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            SetGamePhase(GamePhase.Exploration);
            BindPlayerEvents();
        }

        public void ResetForNewRun()
        {
            ModalInputLock.ReleaseAll();
            setpointSnapshot = null;
            FindAnyObjectByType<HauntedMansion.Combat.PlayerGunCombat>()?.ResetRangedPromptSuppression();
            HauntedMansion.Events.RandomMansionEventManager.Instance?.ResetForNewRun();
            ItemPickup.ClearAllDroppedItems();
            ItemPickup.ResetStaticInteractState();
            TrapLockingPinPickup.ResetStaticInteractState();
            WineCellarTrap.ResetStaticInteractState();
            MirrorRoomRitual.ResetStaticInteractState();
            HauntedMansion.Events.RoomEventInteractable.ResetStaticInteractState();
            HauntedMansion.Effects.MansionLightingManager.Instance?.ResetLanternDim();
            ScenarioManager.Instance?.ResetManiacTrapPin();
            SetGamePhase(GamePhase.Exploration);
            BindPlayerEvents();
        }

        public void BindPlayerEvents() // Hàm đăng ký lắng nghe sự kiện tử vong từ đối tượng người chơi hiện tại
        {
            PlayerStats playerStats = FindAnyObjectByType<PlayerStats>(); // Tìm thành phần PlayerStats đang hoạt động trong scene
            if (boundPlayerStats == playerStats) // Kiểm tra nếu đã gắn đúng đối tượng PlayerStats này rồi
                return; // Thoát sớm để tránh hủy rồi đăng ký lại sự kiện trùng lặp

            if (boundPlayerStats != null) // Nếu trước đó đang theo dõi một đối tượng PlayerStats khác
            {
                boundPlayerStats.OnPlayerDied -= HandlePlayerDied; // Gỡ đăng ký sự kiện chết của Player cũ để tránh rò rỉ bộ nhớ
            }

            boundPlayerStats = playerStats; // Cập nhật biến tham chiếu sang PlayerStats mới tìm được
            if (boundPlayerStats != null) // Kiểm tra PlayerStats mới tồn tại trước khi gắn sự kiện
            {
                boundPlayerStats.OnPlayerDied += HandlePlayerDied; // Đăng ký hàm HandlePlayerDied để xử lý thua cuộc khi Player chết
            }
        }

        private void HandlePlayerDied(StatType cause)
        {
            string statVn = VietnameseLocalization.GetStatDisplayName(cause);
            TriggerGameOver(cause, $"Chỉ số {statVn} đã giảm xuống 0! Bạn đã gục ngã trong dinh thự ma ám.");
        }

        public void SetGamePhase(GamePhase phase)
        {
            currentPhase = phase;
            if (phase != GamePhase.Victory)
            {
                VictoryUiDelaySeconds = 0f;
            }
            Debug.Log($"[GameManager] Game Phase changed to: {phase}");
            OnGamePhaseChanged?.Invoke(phase);
        }

        public void SaveSetpointSnapshot() // Hàm chụp ảnh trạng thái lúc kích hoạt Haunt làm điểm hồi sinh Setpoint.
        {
            PlayerStats stats = FindAnyObjectByType<PlayerStats>(); // Tìm bộ quản lý chỉ số và vị trí hiện tại của người chơi.
            InventoryManager inv = InventoryManager.Instance; // Lấy thể hiện singleton quản lý túi đồ và trang bị hiện tại.
            ScenarioType scenario = ScenarioManager.Instance != null ? ScenarioManager.Instance.ActiveScenario : ScenarioType.None; // Lấy kịch bản boss đang chơi (Maniac hoặc Ghost) để lưu kèm snapshot.

            if (stats != null && inv != null) // Đảm bảo cả dữ liệu chỉ số lẫn túi đồ đều tồn tại hợp lệ.
            {
                setpointSnapshot = new SetpointSnapshot(stats.CreateSnapshot(), inv.CreateSnapshot(), scenario); // Đóng gói bản sao chỉ số, túi đồ và kịch bản vào setpointSnapshot.
                Debug.LogWarning("[GameManager] Setpoint Snapshot successfully saved! Player can Respawn at Setpoint."); // Ghi log thông báo đã lưu điểm hồi sinh Setpoint thành công.
            }
        }

        public void RestoreSetpointSnapshot() // Hàm khôi phục trạng thái game về mốc lưu Setpoint lúc mới bắt đầu Haunt
        {
            if (setpointSnapshot == null || !setpointSnapshot.isValid) // Kiểm tra bản lưu Setpoint có tồn tại và còn hợp lệ hay không
            {
                Debug.LogWarning("[GameManager] No valid setpoint snapshot to restore! Restarting game instead."); // Cảnh báo không có Setpoint hợp lệ nên chuyển sang chơi lại từ đầu
                RestartGame(); // Gọi hàm khởi động lại toàn bộ màn chơi mới
                return; // Thoát hàm vì đã chuyển sang luồng RestartGame
            }

            Debug.LogWarning("[GameManager] Restoring Setpoint Snapshot (Respawn at Setpoint)..."); // Ghi log đánh dấu bắt đầu quá trình hồi sinh người chơi về Setpoint
            ModalInputLock.ReleaseAll(); // Giải phóng toàn bộ khóa input từ các hộp thoại modal đang mở
            if (Application.isPlaying) // Chỉ phát hiệu ứng âm thanh khi game đang chạy ở Play Mode
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Setpoint_Rewind); // Phát âm thanh tua ngược thời gian khi hồi sinh tại mốc Setpoint
            FindAnyObjectByType<HauntedMansion.Combat.PlayerGunCombat>()?.ResetRangedPromptSuppression(); // Đặt lại cờ ẩn gợi ý bắn súng tầm xa cho nhân vật người chơi
            ItemPickup.ClearAllDroppedItems(); // Dọn sạch toàn bộ vật phẩm đang rơi trên sàn trước khi nạp snapshot
            ItemPickup.ResetStaticInteractState();
            TrapLockingPinPickup.ResetStaticInteractState();
            WineCellarTrap.ResetStaticInteractState();
            MirrorRoomRitual.ResetStaticInteractState();
            HauntedMansion.Events.RoomEventInteractable.ResetStaticInteractState();
            HauntedMansion.Effects.MansionLightingManager.Instance?.ResetLanternDim();
            ScenarioManager.Instance?.ResetManiacTrapPin();

            // 1. Restore Player Stats & Position
            PlayerStats stats = FindAnyObjectByType<PlayerStats>();
            PlayerRoomTracker tracker = FindAnyObjectByType<PlayerRoomTracker>();
            if (stats != null)
            {
                stats.RestoreSnapshot(setpointSnapshot.playerStats);
                if (tracker != null)
                {
                    tracker.UpdateCurrentRoomFromPosition(setpointSnapshot.playerStats.position);
                }
            }

            // 2. Restore Inventory
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.RestoreSnapshot(setpointSnapshot.inventory);
            }

            // 3. Reset Monsters in current haunt
            MonsterStats[] monsters = FindObjectsByType<MonsterStats>();
            foreach (var m in monsters)
            {
                m.gameObject.SetActive(false);
                Destroy(m.gameObject);
            }

            // 3b. Reset any triggered Wine Cellar chandelier traps
            WineCellarTrap[] traps = FindObjectsByType<WineCellarTrap>();
            foreach (var trap in traps)
            {
                trap.ResetTrap();
            }

            // 4. Re-spawn Haunt from saved scenario
            if (HauntSpawnManager.Instance != null && tracker != null)
            {
                HauntSpawnManager.Instance.SpawnHaunt(setpointSnapshot.scenario, tracker.CurrentRoom);
            }
            if (setpointSnapshot.scenario == ScenarioType.Maniac && ScenarioManager.Instance != null)
            {
                ScenarioManager.Instance.SpawnManiacTrapPin(tracker != null ? tracker.CurrentRoom : null);
            }

            SetGamePhase(GamePhase.Haunt);

            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.StartHauntTurns();
            }

            PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
            if (movement != null)
            {
                movement.SetMovementLocked(false);
            }
        }

        private static bool ShouldDeferModalReleaseForCombat()
        {
            if (!Application.isPlaying)
                return false;

            if (DiceCombatSystem.Instance != null && DiceCombatSystem.Instance.IsExecutingPlayModeDuel)
                return true;

            if (UIManager.Instance != null && UIManager.Instance.IsCombatEndDeferred)
                return true;

            return false;
        }

        public void TriggerGameOver(StatType cause, string message = "") // Hàm kích hoạt trạng thái thua cuộc khi chỉ số về 0 hoặc bị hạ.
        {
            if (currentPhase == GamePhase.GameOver || currentPhase == GamePhase.Victory) // Kiểm tra nếu ván đã kết thúc thắng hoặc thua trước đó.
                return; // Thoát sớm để tránh kích hoạt Game Over lặp lại nhiều lần.

            if (!ShouldDeferModalReleaseForCombat()) // Kiểm tra xem có cần giữ khóa modal cho màn tung xúc xắc chiến đấu không.
            {
                ModalInputLock.ReleaseAll(); // Giải phóng toàn bộ khóa nhập liệu modal đang mở trên màn hình.
            }
            SetGamePhase(GamePhase.GameOver); // Chuyển trạng thái toàn cục của game sang pha GameOver.

            PlayerMovement movement = FindAnyObjectByType<PlayerMovement>(); // Tìm script điều khiển di chuyển của người chơi trong scene.
            if (movement != null) // Đảm bảo tìm thấy thành phần di chuyển trước khi thao tác.
            {
                movement.SetMovementLocked(true); // Khóa hoàn toàn điều khiển WASD của nhân vật khi đã thua.
            }

            string statVn = VietnameseLocalization.GetStatDisplayName(cause);
            string fullMessage = string.IsNullOrEmpty(message) ? $"Thất bại! Bạn đã gục ngã (Nguyên nhân: {statVn})." : message;
            Debug.LogWarning($"[GameManager] GAME OVER: {fullMessage}");
            OnGameOverTriggered?.Invoke(fullMessage);
        }

        public void TriggerVictory(string message = "", float uiDelaySeconds = 0f)
        {
            if (currentPhase == GamePhase.GameOver || currentPhase == GamePhase.Victory)
                return;

            if (!ShouldDeferModalReleaseForCombat())
            {
                ModalInputLock.ReleaseAll();
            }
            VictoryUiDelaySeconds = Mathf.Max(0f, uiDelaySeconds);
            SetGamePhase(GamePhase.Victory);

            PlayerMovement movement = FindAnyObjectByType<PlayerMovement>();
            if (movement != null)
            {
                movement.SetMovementLocked(true);
            }

            string fullMessage = string.IsNullOrEmpty(message) ? "CHIẾN THẮNG! Bạn đã sống sót thoát khỏi Dinh Thự Ma Ám!" : message;
            Debug.LogWarning($"[GameManager] VICTORY: {fullMessage}");
            OnVictoryTriggered?.Invoke(fullMessage);
        }

        public void ReturnToMainMenu()
        {
            Debug.Log("[GameManager] Returning to Main Menu...");
            ModalInputLock.ReleaseAll();
            if (HauntedMansion.Audio.AudioManager.Instance != null)
            {
                HauntedMansion.Audio.AudioManager.Instance.StopHeartbeat();
                HauntedMansion.Audio.AudioManager.Instance.StopLoopSfx();
            }

            if (Application.isPlaying && ScreenFlashOverlay.Instance != null)
            {
                ScreenFlashOverlay.Instance.FadeToBlack(0.32f, LoadMainMenuSceneImmediate);
            }
            else
            {
                LoadMainMenuSceneImmediate();
            }
        }

        private static void LoadMainMenuSceneImmediate()
        {
            if (Application.CanStreamedLevelBeLoaded(MainMenuSceneName))
            {
                SceneManager.LoadScene(MainMenuSceneName);
            }
            else
            {
                SceneManager.LoadScene(0);
            }
        }

        public void RestartGame() // Khởi động lại toàn bộ màn chơi hiện tại về trạng thái ban đầu.
        {
            Debug.Log("[GameManager] Restarting Game..."); // In thông báo ra Console để xác nhận game đang được khởi động lại.
            Scene activeScene = SceneManager.GetActiveScene(); // Lấy thông tin Scene hiện tại đang chạy trên màn hình.
            if (activeScene.buildIndex >= 0) // Kiểm tra xem Scene hiện tại có chỉ số hợp lệ trong Build Settings không.
            {
                SceneManager.LoadScene(activeScene.buildIndex); // Tải lại Scene hiện tại thông qua chỉ số buildIndex của nó.
            }
            else if (!string.IsNullOrEmpty(activeScene.path)) // Nếu chưa có buildIndex, kiểm tra đường dẫn file của Scene có tồn tại không.
            {
                SceneManager.LoadScene(activeScene.path); // Tải lại Scene bằng đường dẫn file để dự phòng khi thiếu buildIndex.
            }
            else // Trường hợp không xác định được chỉ số hay đường dẫn Scene hiện tại.
            {
                SceneManager.LoadScene(0); // Quay về tải Scene mặc định đầu tiên ở vị trí số 0.
            }
        }
    }
}
