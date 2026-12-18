using UnityEngine;
using UnityEngine.Rendering.Universal;
using HauntedMansion.Player;

namespace HauntedMansion.Effects
{
    // Quản lý hệ thống ánh sáng 2D URP toàn dinh thự ("Gothic Cân Bằng & Rõ Ràng"):
    // - Global Light 2D: Ánh đêm xanh tím ma mị cường độ 0.30 giúp rõ dáng vật thể mà vẫn giữ không khí Gothic.
    // - Đèn lồng người chơi (Point Light 2D): Ánh vàng hổ phách ấm với tầm nhìn bán kính 8.0m.
    // - Ánh trăng Thư viện: Ánh bạc xanh nhạt chiếu qua khung cửa sổ vòm cao kiểu Gothic.
    // - Đuốc Hầm Mộ: Đuốc treo tường lập lòe với component TorchFlicker2D.
    public class MansionLightingManager : MonoBehaviour // Lớp Singleton quản lý ánh sáng 2D toàn dinh thự và đèn lồng nhân vật
    {
        public static MansionLightingManager Instance { get; private set; } // Thuộc tính truy cập nhanh thực thể ánh sáng duy nhất từ các script khác

        // Hàm gán thực thể Instance chủ yếu dùng khi bootstrap hoặc chạy kiểm thử
        public static void SetInstance(MansionLightingManager instance) // Hàm gán thực thể Instance chủ yếu dùng khi bootstrap hoặc chạy kiểm thử
        {
            Instance = instance; // Lưu tham chiếu của MansionLightingManager vào biến tĩnh Instance dùng chung toàn game
        }

        [Header("Global Ambient Light")] // Tạo tiêu đề nhóm thông số ánh sáng môi trường ban đêm trong Inspector
        [SerializeField] private Color globalNightColor = new Color(0.18f, 0.20f, 0.38f, 1.0f); // Cấu hình màu ánh sáng nền ban đêm tông xanh tím Gothic ma mị
        [SerializeField] private float globalNightIntensity = 0.30f; // Đặt cường độ ánh sáng nền toàn màn hình ở mức tối 0.30 tạo cảm giác rùng rợn

        [Header("Player Lantern (Point Light 2D)")] // Tạo tiêu đề nhóm thông số nguồn sáng đèn lồng đi theo người chơi
        [SerializeField] private Color playerLanternColor = new Color(1.0f, 0.86f, 0.56f, 1.0f); // Cấu hình màu ánh sáng đèn lồng vàng hổ phách ấm quanh nhân vật
        [SerializeField] private float playerLanternIntensity = 1.35f; // Cường độ ánh sáng của đèn lồng người chơi
        [SerializeField] private float playerLanternOuterRadius = 8.0f; // Bán kính tầm nhìn ngoài 8m của đèn lồng
        [SerializeField] private float playerLanternInnerRadius = 2.0f; // Bán kính vùng sáng rõ bên trong của đèn lồng

        [Header("Library Moonlight")] // Tạo tiêu đề nhóm thông số ánh trăng trong Thư viện
        [SerializeField] private Color libraryMoonlightColor = new Color(0.65f, 0.82f, 1.0f, 1.0f); // Màu ánh trăng xanh bạc nhạt
        [SerializeField] private float libraryMoonlightIntensity = 0.85f; // Cường độ ánh trăng rọi qua cửa sổ Thư viện
        [SerializeField] private float libraryMoonlightRadius = 5.5f; // Bán kính vùng sáng ánh trăng Thư viện

        [Header("Crypt Torches")] // Tạo tiêu đề nhóm thông số đuốc treo tường Hầm Mộ
        [SerializeField] private Color cryptTorchColor = new Color(1.0f, 0.55f, 0.15f, 1.0f); // Màu cam lửa ấm cho ngọn đuốc
        [SerializeField] private float cryptTorchIntensity = 1.0f; // Cường độ sáng cơ bản của mỗi ngọn đuốc
        [SerializeField] private float cryptTorchRadius = 4.0f; // Bán kính chiếu sáng của mỗi ngọn đuốc

        private Light2D sceneGlobalLight; // Tham chiếu nguồn sáng nền toàn cục (Global Light2D)
        private Light2D playerLanternLight; // Tham chiếu nguồn sáng đèn lồng gắn theo nhân vật
        private int lanternDimTurnsRemaining = 0; // Số lượt còn lại đèn lồng bị làm mờ/thu hẹp tầm nhìn
        private float activeDimmedOuterRadius = 8.0f; // Bán kính ngoài hiện tại khi đèn lồng đang bị suy yếu
        private Coroutine lanternAnimCoroutine; // Tham chiếu coroutine đang diễn hoạt thay đổi độ sáng đèn lồng

        public Light2D SceneGlobalLight => sceneGlobalLight; // Thuộc tính đọc nguồn sáng nền toàn cục
        public Light2D PlayerLanternLight => playerLanternLight; // Thuộc tính đọc nguồn sáng đèn lồng người chơi
        public bool IsLanternDimmed => lanternDimTurnsRemaining > 0; // Cờ cho biết đèn lồng hiện có đang bị mờ tạm thời không
        public int LanternDimTurnsRemaining => lanternDimTurnsRemaining; // Thuộc tính đọc số lượt bị mờ còn lại
        public float BaseLanternOuterRadius => playerLanternOuterRadius; // Thuộc tính đọc bán kính gốc ban đầu của đèn lồng

        // Áp dụng hiệu ứng thu hẹp tầm sáng đèn lồng người chơi tạm thời trong durationTurns lượt
        public void ApplyTemporaryLanternDim(float dimmedOuterRadius, int durationTurns)
        {
            // Bỏ qua nếu số lượt không hợp lệ
            if (durationTurns <= 0)
                return;

            // Kẹp bán kính mờ trong khoảng an toàn [2.5m .. bán kính gốc]
            activeDimmedOuterRadius = Mathf.Clamp(dimmedOuterRadius, 2.5f, playerLanternOuterRadius);
            // Giữ số lượt mờ lớn nhất giữa hiệu ứng cũ và hiệu ứng mới
            lanternDimTurnsRemaining = Mathf.Max(lanternDimTurnsRemaining, durationTurns);
            // Đảm bảo đã tạo nguồn sáng đèn lồng trước khi chỉnh bán kính
            if (playerLanternLight == null)
                SetupPlayerLantern();
            if (playerLanternLight != null)
            {
                // Ở chế độ Play thì chạy coroutine chập chờn thu nhỏ; ngoài Play thì gán trực tiếp
                if (Application.isPlaying && gameObject.activeInHierarchy)
                {
                    if (lanternAnimCoroutine != null) StopCoroutine(lanternAnimCoroutine);
                    lanternAnimCoroutine = StartCoroutine(AnimateLanternFlickerDim(activeDimmedOuterRadius));
                }
                else
                {
                    playerLanternLight.pointLightOuterRadius = activeDimmedOuterRadius;
                    playerLanternLight.pointLightInnerRadius = Mathf.Min(playerLanternInnerRadius, activeDimmedOuterRadius * 0.35f);
                }
            }
            // Ghi cảnh báo để dễ theo dõi trạng thái đèn lồng bị yếu
            Debug.LogWarning($"[MansionLightingManager] Player lantern dimmed to {activeDimmedOuterRadius:F1}m for {lanternDimTurnsRemaining} turn(s)!");
        }

        // Giảm bộ đếm số lượt bị mờ đèn lồng mỗi khi qua lượt mới; hết lượt thì khôi phục sáng như cũ
        public void TickLanternDimTurn()
        {
            // Không làm gì nếu đèn đang sáng bình thường
            if (lanternDimTurnsRemaining <= 0)
                return;

            // Trừ đi 1 lượt bị mờ
            lanternDimTurnsRemaining--;
            // Hết số lượt bị mờ thì gọi khôi phục bán kính sáng gốc
            if (lanternDimTurnsRemaining <= 0)
            {
                ResetLanternDim();
            }
        }

        // Xóa trạng thái mờ và đưa bán kính đèn lồng trở về thông số gốc
        public void ResetLanternDim()
        {
            lanternDimTurnsRemaining = 0; // Đưa bộ đếm lượt mờ về 0
            activeDimmedOuterRadius = playerLanternOuterRadius; // Đặt lại bán kính mục tiêu về gốc
            if (playerLanternLight != null)
            {
                // Trong chế độ Play thì diễn hoạt sáng dần lại mượt mà; ngoài Play thì đặt thẳng thông số
                if (Application.isPlaying && gameObject.activeInHierarchy)
                {
                    if (lanternAnimCoroutine != null) StopCoroutine(lanternAnimCoroutine);
                    lanternAnimCoroutine = StartCoroutine(AnimateLanternRestore());
                }
                else
                {
                    playerLanternLight.pointLightOuterRadius = playerLanternOuterRadius;
                    playerLanternLight.pointLightInnerRadius = playerLanternInnerRadius;
                }
            }
        }

        // Coroutine diễn hoạt ánh đèn lồng chập chờn rồi thu nhỏ dần về targetOuter
        private System.Collections.IEnumerator AnimateLanternFlickerDim(float targetOuter)
        {
            // Lấy bán kính bắt đầu hiện tại và tính bán kính trong mục tiêu tỉ lệ 35%
            float startOuter = playerLanternLight != null ? playerLanternLight.pointLightOuterRadius : playerLanternOuterRadius;
            float targetInner = Mathf.Min(playerLanternInnerRadius, targetOuter * 0.35f);
            const float dur = 0.65f; // Tổng thời lượng hiệu ứng chập chờn (giây)
            float t = 0f;
            // Lặp từng khung hình đến khi đủ 0.65s hoặc nguồn sáng bị hủy
            while (t < dur && playerLanternLight != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                // Tạo sóng sin giảm dần biên độ để mô phỏng ngọn đèn chập chờn trước khi yếu đi
                float flicker = Mathf.Sin(u * Mathf.PI * 6f) * (1f - u) * 0.65f;
                float curOuter = Mathf.Clamp(Mathf.Lerp(startOuter, targetOuter, u) + flicker, 2.0f, playerLanternOuterRadius);
                playerLanternLight.pointLightOuterRadius = curOuter;
                playerLanternLight.pointLightInnerRadius = Mathf.Lerp(playerLanternInnerRadius, targetInner, u);
                // Chờ sang khung hình tiếp theo
                yield return null;
            }
            // Chốt chính xác bán kính cuối cùng sau khi kết thúc hoạt ảnh
            if (playerLanternLight != null)
            {
                playerLanternLight.pointLightOuterRadius = targetOuter;
                playerLanternLight.pointLightInnerRadius = targetInner;
            }
            // Giải phóng tham chiếu coroutine đã chạy xong
            lanternAnimCoroutine = null;
        }

        // Coroutine nội suy khôi phục bán kính sáng đèn lồng về mức bình thường trong 0.45 giây
        private System.Collections.IEnumerator AnimateLanternRestore()
        {
            // Ghi nhận bán kính trong/ngoài lúc bắt đầu khôi phục
            float startOuter = playerLanternLight != null ? playerLanternLight.pointLightOuterRadius : activeDimmedOuterRadius;
            float startInner = playerLanternLight != null ? playerLanternLight.pointLightInnerRadius : playerLanternInnerRadius;
            const float dur = 0.45f; // Thời lượng khôi phục ánh sáng (giây)
            float t = 0f;
            // Nội suy tuyến tính dần về thông số gốc theo thời gian thực
            while (t < dur && playerLanternLight != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                playerLanternLight.pointLightOuterRadius = Mathf.Lerp(startOuter, playerLanternOuterRadius, u);
                playerLanternLight.pointLightInnerRadius = Mathf.Lerp(startInner, playerLanternInnerRadius, u);
                // Chờ sang khung hình kế tiếp
                yield return null;
            }
            // Đảm bảo giá trị kết thúc khớp tuyệt đối với bán kính gốc
            if (playerLanternLight != null)
            {
                playerLanternLight.pointLightOuterRadius = playerLanternOuterRadius;
                playerLanternLight.pointLightInnerRadius = playerLanternInnerRadius;
            }
            // Xóa tham chiếu coroutine khi đã hoàn tất
            lanternAnimCoroutine = null;
        }

        // Thiết lập Singleton và khởi tạo ánh sáng ban đêm, đèn lồng nhân vật cùng ánh sáng các phòng hiện có
        private void Awake()
        {
            // Nếu chưa có Instance thì giữ object này; nếu trùng lặp thì tự hủy ngay
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            // Cài đặt toàn bộ hệ thống đèn ngay khi nạp scene
            SetupGlobalLight();
            SetupPlayerLantern();
            SetupExistingRoomsLighting();
        }

        // Bảo đảm lại ánh sáng khi Start và đăng ký lắng nghe các phòng mới đặt sau này
        private void Start()
        {
            // Đồng bộ lại các nguồn sáng (phòng khi Player hoặc phòng khởi đầu được sinh sau Awake)
            SetupGlobalLight();
            SetupPlayerLantern();
            SetupExistingRoomsLighting();

            // Lắng nghe sự kiện đặt thêm phòng mới để tự gắn ánh sáng đặc trưng cho phòng đó
            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            if (rpm != null)
            {
                rpm.OnRoomPlaced += OnRoomPlacedHandler;
            }
        }

        // Dọn dẹp Singleton và gỡ listener đặt phòng khi object bị hủy
        private void OnDestroy()
        {
            // Nếu object này đang là Instance duy nhất thì trả về null
            if (Instance == this)
            {
                Instance = null;
            }

            // Gỡ handler OnRoomPlaced để tránh rò rỉ tham chiếu
            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            if (rpm != null)
            {
                rpm.OnRoomPlaced -= OnRoomPlacedHandler;
            }
        }

        // Tìm hoặc tạo mới nguồn Global Light 2D ban đêm rồi áp dụng màu, cường độ và toàn bộ Sorting Layer
        public void SetupGlobalLight()
        {
            // Nếu chưa lưu tham chiếu thì quét tất cả Light2D đang hoạt động để tái sử dụng Global Light sẵn có
            if (sceneGlobalLight == null)
            {
                Light2D[] lights = FindObjectsByType<Light2D>(FindObjectsInactive.Exclude);
                foreach (var l in lights)
                {
                    if (l != null && l.lightType == Light2D.LightType.Global)
                    {
                        sceneGlobalLight = l;
                        break;
                    }
                }
            }

            // Nếu trong scene vẫn chưa có Global Light thì tạo mới làm con của manager này
            if (sceneGlobalLight == null)
            {
                GameObject globalObj = new GameObject("GlobalLight2D_NightAtmosphere");
                globalObj.transform.SetParent(transform, false);
                sceneGlobalLight = globalObj.AddComponent<Light2D>();
                sceneGlobalLight.lightType = Light2D.LightType.Global;
            }

            // Áp dụng màu xanh tím ban đêm, cường độ và phủ lên mọi lớp sắp xếp (Sorting Layer)
            sceneGlobalLight.color = globalNightColor;
            sceneGlobalLight.intensity = globalNightIntensity;
            ApplyAllSortingLayers(sceneGlobalLight);
        }

        // Tìm người chơi và gắn/cập nhật đèn lồng Point Light 2D đi theo nhân vật
        public void SetupPlayerLantern()
        {
            // Ưu tiên tìm qua component PlayerMovement, dự phòng bằng tên GameObject "Player"
            PlayerMovement player = FindAnyObjectByType<PlayerMovement>();
            GameObject targetObj = player != null ? player.gameObject : GameObject.Find("Player");

            // Thoát nếu chưa tìm thấy đối tượng người chơi trong scene
            if (targetObj == null) return;

            // Tái sử dụng đèn lồng con nếu đã tồn tại
            Transform lanternChild = targetObj.transform.Find("PlayerLantern_Light2D");
            if (lanternChild != null)
            {
                playerLanternLight = lanternChild.GetComponent<Light2D>();
            }

            // Nếu chưa có thì tạo GameObject con mới ngay tâm người chơi
            if (playerLanternLight == null)
            {
                GameObject lanternObj = new GameObject("PlayerLantern_Light2D");
                lanternObj.transform.SetParent(targetObj.transform, false);
                lanternObj.transform.localPosition = Vector3.zero;
                playerLanternLight = lanternObj.AddComponent<Light2D>();
            }

            // Cấu hình loại đèn điểm, màu vàng ấm, cường độ, bán kính, độ tắt dần và phủ đủ Sorting Layer
            playerLanternLight.lightType = Light2D.LightType.Point;
            playerLanternLight.color = playerLanternColor;
            playerLanternLight.intensity = playerLanternIntensity;
            playerLanternLight.pointLightInnerRadius = playerLanternInnerRadius;
            playerLanternLight.pointLightOuterRadius = playerLanternOuterRadius;
            playerLanternLight.falloffIntensity = 0.55f;
            playerLanternLight.enabled = true;
            ApplyAllSortingLayers(playerLanternLight);
        }

        // Quét tất cả các RoomPiece đang hoạt động và áp dụng ánh sáng đặc trưng tương ứng
        public void SetupExistingRoomsLighting()
        {
            // Lấy toàn bộ phòng đang có trên bản đồ
            RoomPiece[] rooms = FindObjectsByType<RoomPiece>(FindObjectsInactive.Exclude);
            foreach (var r in rooms)
            {
                if (r != null)
                {
                    ApplyRoomLighting(r.gameObject);
                }
            }
        }

        // Callback được gọi khi có phòng mới đặt xuống để tự động gắn ánh sáng cho phòng đó
        private void OnRoomPlacedHandler(RoomDefinition def, RoomPiece room)
        {
            if (room != null)
            {
                ApplyRoomLighting(room.gameObject);
            }
        }

        // Gắn hiệu ứng ánh sáng đặc trưng dựa theo tên phòng (ánh trăng cho Library, cặp đuốc lập lòe cho Crypt)
        public void ApplyRoomLighting(GameObject roomObj)
        {
            // Bỏ qua nếu GameObject phòng null
            if (roomObj == null) return;
            // Chuyển tên về chữ thường để so khớp không phân biệt hoa thường
            string roomName = roomObj.name.ToLower();

            // 1. Thư viện (Library): Ánh trăng rọi qua cửa sổ
            if (roomName.Contains("library"))
            {
                Transform existingLight = roomObj.transform.Find("Light_Moonlight_Window");
                // Chỉ tạo mới nếu chưa có đèn ánh trăng hay bất kỳ Light2D nào khác trong phòng
                if (existingLight == null && roomObj.GetComponentInChildren<Light2D>(true) == null)
                {
                    GameObject moonObj = new GameObject("Light_Moonlight_Window");
                    moonObj.transform.SetParent(roomObj.transform, false);
                    moonObj.transform.localPosition = new Vector3(0f, 3.5f, 0f); // Khu vực cửa sổ phía trên
                    Light2D moonLight = moonObj.AddComponent<Light2D>();
                    moonLight.lightType = Light2D.LightType.Point;
                    moonLight.color = libraryMoonlightColor;
                    moonLight.intensity = libraryMoonlightIntensity;
                    moonLight.pointLightInnerRadius = 1.5f;
                    moonLight.pointLightOuterRadius = libraryMoonlightRadius;
                    moonLight.falloffIntensity = 0.5f;
                }
            }
            // 2. Hầm Mộ (Crypt): Hai ngọn đuốc treo tường lập lòe
            else if (roomName.Contains("crypt"))
            {
                // Kiểm tra xem đuốc đã có sẵn trong prefab hoặc đã được tạo trước đó chưa
                TorchFlicker2D existingTorch = roomObj.GetComponentInChildren<TorchFlicker2D>(true);
                Transform existingLeft = roomObj.transform.Find("Light_Crypt_Torch_Left");
                Transform existingRight = roomObj.transform.Find("Light_Crypt_Torch_Right");

                if (existingTorch == null && existingLeft == null && existingRight == null)
                {
                    // Tạo cặp đuốc treo tường bên trái và bên phải Hầm Mộ
                    CreateCryptTorch(roomObj.transform, "Torch_Left", new Vector3(-3.5f, 2.0f, 0f));
                    CreateCryptTorch(roomObj.transform, "Torch_Right", new Vector3(3.5f, 2.0f, 0f));
                }
            }
        }

        // Tạo một ngọn đuốc treo tường Hầm Mộ kèm component TorchFlicker2D làm lửa nhấp nháy
        private void CreateCryptTorch(Transform parent, string name, Vector3 localPos)
        {
            // Tạo GameObject đèn con tại vị trí cục bộ localPos
            GameObject torchObj = new GameObject($"Light_Crypt_{name}");
            torchObj.transform.SetParent(parent, false);
            torchObj.transform.localPosition = localPos;

            // Gắn và cấu hình Point Light 2D màu cam lửa
            Light2D light = torchObj.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = cryptTorchColor;
            light.intensity = cryptTorchIntensity;
            light.pointLightInnerRadius = 0.8f;
            light.pointLightOuterRadius = cryptTorchRadius;
            light.falloffIntensity = 0.6f;

            // Gắn hiệu ứng lập lòe tự nhiên cho ngọn đuốc và áp dụng lên toàn bộ Sorting Layer
            TorchFlicker2D flicker = torchObj.AddComponent<TorchFlicker2D>();
            flicker.Configure(cryptTorchIntensity, 0.25f, 9.0f, cryptTorchColor);
            ApplyAllSortingLayers(light);
        }

        // Thiết lập targetSortingLayers của đèn bao gồm toàn bộ các Sorting Layer hiện có trong dự án
        private static void ApplyAllSortingLayers(Light2D light)
        {
            // Thoát nếu tham chiếu đèn null
            if (light == null) return;
            // Lấy danh sách tất cả Sorting Layer từ Unity
            SortingLayer[] layers = SortingLayer.layers;
            if (layers == null || layers.Length == 0) return;
            // Sao chép toàn bộ ID của từng layer vào mảng int rồi gán cho đèn
            int[] ids = new int[layers.Length];
            for (int i = 0; i < layers.Length; i++)
                ids[i] = layers[i].id;
            light.targetSortingLayers = ids;
        }
    }
}
