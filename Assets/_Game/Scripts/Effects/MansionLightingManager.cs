using UnityEngine;
using UnityEngine.Rendering.Universal;
using HauntedMansion.Player;

namespace HauntedMansion.Effects
{
    /// <summary>
    /// Manages 2D URP lighting across the Haunted Mansion ("Gothic Cân Bằng & Rõ Ràng"):
    /// - Global Light 2D: Eerie night blue-violet at 0.30 intensity for clear silhouettes without losing Gothic dread.
    /// - Player Lantern Point Light 2D: Warm amber hurricane lamp with 8.0m vision radius.
    /// - Library Moonlight: Pale silver-blue light through tall Gothic arched windows.
    /// - Crypt Torches: Flickering sconce torches with TorchFlicker2D.
    /// </summary>
    public class MansionLightingManager : MonoBehaviour // Lớp Singleton quản lý ánh sáng 2D toàn dinh thự và đèn lồng nhân vật
    {
        public static MansionLightingManager Instance { get; private set; } // Thuộc tính truy cập nhanh thực thể ánh sáng duy nhất từ các script khác

        public static void SetInstance(MansionLightingManager instance) // Hàm gán thực thể Instance chủ yếu dùng khi bootstrap hoặc chạy kiểm thử
        {
            Instance = instance; // Lưu tham chiếu của MansionLightingManager vào biến tĩnh Instance dùng chung toàn game
        }

        [Header("Global Ambient Light")] // Tạo tiêu đề nhóm thông số ánh sáng môi trường ban đêm trong Inspector
        [SerializeField] private Color globalNightColor = new Color(0.18f, 0.20f, 0.38f, 1.0f); // Cấu hình màu ánh sáng nền ban đêm tông xanh tím Gothic ma mị
        [SerializeField] private float globalNightIntensity = 0.30f; // Đặt cường độ ánh sáng nền toàn màn hình ở mức tối 0.30 tạo cảm giác rùng rợn

        [Header("Player Lantern (Point Light 2D)")] // Tạo tiêu đề nhóm thông số nguồn sáng đèn lồng đi theo người chơi
        [SerializeField] private Color playerLanternColor = new Color(1.0f, 0.86f, 0.56f, 1.0f); // Cấu hình màu ánh sáng đèn lồng vàng hổ phách ấm quanh nhân vật
        [SerializeField] private float playerLanternIntensity = 1.35f;
        [SerializeField] private float playerLanternOuterRadius = 8.0f; // 8m vision radius
        [SerializeField] private float playerLanternInnerRadius = 2.0f;

        [Header("Library Moonlight")]
        [SerializeField] private Color libraryMoonlightColor = new Color(0.65f, 0.82f, 1.0f, 1.0f); // Pale silver-cyan
        [SerializeField] private float libraryMoonlightIntensity = 0.85f;
        [SerializeField] private float libraryMoonlightRadius = 5.5f;

        [Header("Crypt Torches")]
        [SerializeField] private Color cryptTorchColor = new Color(1.0f, 0.55f, 0.15f, 1.0f); // Fiery orange
        [SerializeField] private float cryptTorchIntensity = 1.0f;
        [SerializeField] private float cryptTorchRadius = 4.0f;

        private Light2D sceneGlobalLight;
        private Light2D playerLanternLight;
        private int lanternDimTurnsRemaining = 0;
        private float activeDimmedOuterRadius = 8.0f;
        private Coroutine lanternAnimCoroutine;

        public Light2D SceneGlobalLight => sceneGlobalLight;
        public Light2D PlayerLanternLight => playerLanternLight;
        public bool IsLanternDimmed => lanternDimTurnsRemaining > 0;
        public int LanternDimTurnsRemaining => lanternDimTurnsRemaining;
        public float BaseLanternOuterRadius => playerLanternOuterRadius;

        public void ApplyTemporaryLanternDim(float dimmedOuterRadius, int durationTurns)
        {
            if (durationTurns <= 0)
                return;

            activeDimmedOuterRadius = Mathf.Clamp(dimmedOuterRadius, 2.5f, playerLanternOuterRadius);
            lanternDimTurnsRemaining = Mathf.Max(lanternDimTurnsRemaining, durationTurns);
            if (playerLanternLight == null)
                SetupPlayerLantern();
            if (playerLanternLight != null)
            {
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
            Debug.LogWarning($"[MansionLightingManager] Player lantern dimmed to {activeDimmedOuterRadius:F1}m for {lanternDimTurnsRemaining} turn(s)!");
        }

        public void TickLanternDimTurn()
        {
            if (lanternDimTurnsRemaining <= 0)
                return;

            lanternDimTurnsRemaining--;
            if (lanternDimTurnsRemaining <= 0)
            {
                ResetLanternDim();
            }
        }

        public void ResetLanternDim()
        {
            lanternDimTurnsRemaining = 0;
            activeDimmedOuterRadius = playerLanternOuterRadius;
            if (playerLanternLight != null)
            {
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

        private System.Collections.IEnumerator AnimateLanternFlickerDim(float targetOuter)
        {
            float startOuter = playerLanternLight != null ? playerLanternLight.pointLightOuterRadius : playerLanternOuterRadius;
            float targetInner = Mathf.Min(playerLanternInnerRadius, targetOuter * 0.35f);
            const float dur = 0.65f;
            float t = 0f;
            while (t < dur && playerLanternLight != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                float flicker = Mathf.Sin(u * Mathf.PI * 6f) * (1f - u) * 0.65f;
                float curOuter = Mathf.Clamp(Mathf.Lerp(startOuter, targetOuter, u) + flicker, 2.0f, playerLanternOuterRadius);
                playerLanternLight.pointLightOuterRadius = curOuter;
                playerLanternLight.pointLightInnerRadius = Mathf.Lerp(playerLanternInnerRadius, targetInner, u);
                yield return null;
            }
            if (playerLanternLight != null)
            {
                playerLanternLight.pointLightOuterRadius = targetOuter;
                playerLanternLight.pointLightInnerRadius = targetInner;
            }
            lanternAnimCoroutine = null;
        }

        private System.Collections.IEnumerator AnimateLanternRestore()
        {
            float startOuter = playerLanternLight != null ? playerLanternLight.pointLightOuterRadius : activeDimmedOuterRadius;
            float startInner = playerLanternLight != null ? playerLanternLight.pointLightInnerRadius : playerLanternInnerRadius;
            const float dur = 0.45f;
            float t = 0f;
            while (t < dur && playerLanternLight != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / dur);
                playerLanternLight.pointLightOuterRadius = Mathf.Lerp(startOuter, playerLanternOuterRadius, u);
                playerLanternLight.pointLightInnerRadius = Mathf.Lerp(startInner, playerLanternInnerRadius, u);
                yield return null;
            }
            if (playerLanternLight != null)
            {
                playerLanternLight.pointLightOuterRadius = playerLanternOuterRadius;
                playerLanternLight.pointLightInnerRadius = playerLanternInnerRadius;
            }
            lanternAnimCoroutine = null;
        }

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

            SetupGlobalLight();
            SetupPlayerLantern();
            SetupExistingRoomsLighting();
        }

        private void Start()
        {
            SetupGlobalLight();
            SetupPlayerLantern();
            SetupExistingRoomsLighting();

            // Listen for future dynamically placed rooms
            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            if (rpm != null)
            {
                rpm.OnRoomPlaced += OnRoomPlacedHandler;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            if (rpm != null)
            {
                rpm.OnRoomPlaced -= OnRoomPlacedHandler;
            }
        }

        public void SetupGlobalLight()
        {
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

            if (sceneGlobalLight == null)
            {
                GameObject globalObj = new GameObject("GlobalLight2D_NightAtmosphere");
                globalObj.transform.SetParent(transform, false);
                sceneGlobalLight = globalObj.AddComponent<Light2D>();
                sceneGlobalLight.lightType = Light2D.LightType.Global;
            }

            sceneGlobalLight.color = globalNightColor;
            sceneGlobalLight.intensity = globalNightIntensity;
            ApplyAllSortingLayers(sceneGlobalLight);
        }

        public void SetupPlayerLantern()
        {
            PlayerMovement player = FindAnyObjectByType<PlayerMovement>();
            GameObject targetObj = player != null ? player.gameObject : GameObject.Find("Player");

            if (targetObj == null) return;

            Transform lanternChild = targetObj.transform.Find("PlayerLantern_Light2D");
            if (lanternChild != null)
            {
                playerLanternLight = lanternChild.GetComponent<Light2D>();
            }

            if (playerLanternLight == null)
            {
                GameObject lanternObj = new GameObject("PlayerLantern_Light2D");
                lanternObj.transform.SetParent(targetObj.transform, false);
                lanternObj.transform.localPosition = Vector3.zero;
                playerLanternLight = lanternObj.AddComponent<Light2D>();
            }

            playerLanternLight.lightType = Light2D.LightType.Point;
            playerLanternLight.color = playerLanternColor;
            playerLanternLight.intensity = playerLanternIntensity;
            playerLanternLight.pointLightInnerRadius = playerLanternInnerRadius;
            playerLanternLight.pointLightOuterRadius = playerLanternOuterRadius;
            playerLanternLight.falloffIntensity = 0.55f;
            playerLanternLight.enabled = true;
            ApplyAllSortingLayers(playerLanternLight);
        }

        public void SetupExistingRoomsLighting()
        {
            RoomPiece[] rooms = FindObjectsByType<RoomPiece>(FindObjectsInactive.Exclude);
            foreach (var r in rooms)
            {
                if (r != null)
                {
                    ApplyRoomLighting(r.gameObject);
                }
            }
        }

        private void OnRoomPlacedHandler(RoomDefinition def, RoomPiece room)
        {
            if (room != null)
            {
                ApplyRoomLighting(room.gameObject);
            }
        }

        public void ApplyRoomLighting(GameObject roomObj)
        {
            if (roomObj == null) return;
            string roomName = roomObj.name.ToLower();

            // 1. Library: Moonlight streaming through window
            if (roomName.Contains("library"))
            {
                Transform existingLight = roomObj.transform.Find("Light_Moonlight_Window");
                if (existingLight == null && roomObj.GetComponentInChildren<Light2D>(true) == null)
                {
                    GameObject moonObj = new GameObject("Light_Moonlight_Window");
                    moonObj.transform.SetParent(roomObj.transform, false);
                    moonObj.transform.localPosition = new Vector3(0f, 3.5f, 0f); // Window area
                    Light2D moonLight = moonObj.AddComponent<Light2D>();
                    moonLight.lightType = Light2D.LightType.Point;
                    moonLight.color = libraryMoonlightColor;
                    moonLight.intensity = libraryMoonlightIntensity;
                    moonLight.pointLightInnerRadius = 1.5f;
                    moonLight.pointLightOuterRadius = libraryMoonlightRadius;
                    moonLight.falloffIntensity = 0.5f;
                }
            }
            // 2. Crypt: Flickering sconce torches
            else if (roomName.Contains("crypt"))
            {
                // Check if torches already exist in prefab or were previously added
                TorchFlicker2D existingTorch = roomObj.GetComponentInChildren<TorchFlicker2D>(true);
                Transform existingLeft = roomObj.transform.Find("Light_Crypt_Torch_Left");
                Transform existingRight = roomObj.transform.Find("Light_Crypt_Torch_Right");

                if (existingTorch == null && existingLeft == null && existingRight == null)
                {
                    // Left and right sconce torches
                    CreateCryptTorch(roomObj.transform, "Torch_Left", new Vector3(-3.5f, 2.0f, 0f));
                    CreateCryptTorch(roomObj.transform, "Torch_Right", new Vector3(3.5f, 2.0f, 0f));
                }
            }
        }

        private void CreateCryptTorch(Transform parent, string name, Vector3 localPos)
        {
            GameObject torchObj = new GameObject($"Light_Crypt_{name}");
            torchObj.transform.SetParent(parent, false);
            torchObj.transform.localPosition = localPos;

            Light2D light = torchObj.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = cryptTorchColor;
            light.intensity = cryptTorchIntensity;
            light.pointLightInnerRadius = 0.8f;
            light.pointLightOuterRadius = cryptTorchRadius;
            light.falloffIntensity = 0.6f;

            TorchFlicker2D flicker = torchObj.AddComponent<TorchFlicker2D>();
            flicker.Configure(cryptTorchIntensity, 0.25f, 9.0f, cryptTorchColor);
            ApplyAllSortingLayers(light);
        }

        private static void ApplyAllSortingLayers(Light2D light)
        {
            if (light == null) return;
            SortingLayer[] layers = SortingLayer.layers;
            if (layers == null || layers.Length == 0) return;
            int[] ids = new int[layers.Length];
            for (int i = 0; i < layers.Length; i++)
                ids[i] = layers[i].id;
            light.targetSortingLayers = ids;
        }
    }
}
