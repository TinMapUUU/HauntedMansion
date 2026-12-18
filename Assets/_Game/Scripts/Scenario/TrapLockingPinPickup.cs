using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using HauntedMansion.Core;
using HauntedMansion.UI;

namespace HauntedMansion.Scenario
{
    /// <summary>
    /// Maniac Haunt Multi-Step Objective:
    /// Blinking Trap Locking Pin ("Chốt Khóa Mồi Bẫy") spawned in Armory or Kitchen when Maniac Haunt starts.
    /// Player MUST collect this pin before pulling the Wine Cellar chandelier lever!
    /// </summary>
    [RequireComponent(typeof(Collider2D))] // Bắt buộc vật phẩm Chốt Khóa Bẫy phải có Collider2D để nhận diện phạm vi nhặt.
    public class TrapLockingPinPickup : MonoBehaviour // Lớp xử lý nhặt Chốt Khóa Đèn Chùm dùng kích hoạt bẫy Hầm Rượu.
    {
        private static Sprite sharedPinSprite; // Lưu đệm sprite chốt khóa vẽ bằng code để dùng chung không tạo lại.

        private RoomZone hostRoom; // Lưu phòng mà chốt khóa bẫy đang được đặt bên trong.
        private SpriteRenderer iconRenderer; // Thành phần vẽ biểu tượng chốt khóa trên màn hình.
        private Light2D glowLight; // Đèn 2D phát sáng nhẹ giúp người chơi dễ nhận ra chốt khóa.
        private bool playerInRange = false; // Cờ đánh dấu người chơi hiện đang đứng trong tầm nhấn E nhặt chốt.
        private bool isCollected = false; // Cờ đánh dấu chốt khóa đã được nhặt hay chưa để tránh nhặt hai lần.
        private Vector3 baseLocalPos; // Lưu tọa độ gốc để tạo hiệu ứng nhấp nhô quanh vị trí ban đầu.

        public RoomZone HostRoom => hostRoom; // Cho phép bên ngoài đọc phòng chứa chốt khóa hiện tại.
        public bool IsCollected => isCollected; // Cho phép kiểm tra trạng thái chốt khóa đã được thu thập chưa.
        public static int LastCollectedFrame { get; private set; } = -1; // Lưu frame vừa nhặt chốt để chặn phím E kích hoạt nhầm bẫy cùng lúc.
        public static void ResetStaticInteractState() => LastCollectedFrame = -1; // Đặt lại biến tĩnh frame tương tác khi chơi lại hoặc hồi sinh Setpoint.
        public Light2D GlowLight => glowLight;

        public static TrapLockingPinPickup SpawnInRoom(RoomZone room)
        {
            if (room == null)
                return null;

            GameObject go = new GameObject("TrapLockingPin_Interactable");
            Transform parent = room.transform.parent != null ? room.transform.parent : room.transform;
            go.transform.SetParent(parent, true);

            Vector2 center = room.GetCenterPosition();
            go.transform.position = new Vector3(center.x - 1.3f, center.y + 1.0f, 0f);

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.4f, 1.4f);
            col.isTrigger = true;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetOrCreatePinSprite();
            sr.sortingLayerName = "Foreground";
            sr.sortingOrder = 10;
            sr.color = Color.white;

            GameObject lightObj = new GameObject("TrapPinGlow2D");
            lightObj.transform.SetParent(go.transform, false);
            Light2D glow = lightObj.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.color = new Color(1.0f, 0.78f, 0.22f, 1.0f);
            glow.intensity = 1.45f;
            glow.pointLightInnerRadius = 0.4f;
            glow.pointLightOuterRadius = 3.6f;
            glow.falloffIntensity = 0.5f;
            PixelArtUIGenerator.ApplyAllSortingLayersToLight2D(glow);

            Material unlitMat = PixelArtUIGenerator.GetUnlitSpriteMaterial();
            GameObject haloObj = new GameObject("TrapPinGlowHalo");
            haloObj.transform.SetParent(go.transform, false);
            haloObj.transform.localPosition = Vector3.zero;
            haloObj.transform.localScale = new Vector3(1.35f, 1.35f, 1f);
            SpriteRenderer haloSr = haloObj.AddComponent<SpriteRenderer>();
            haloSr.sprite = PixelArtUIGenerator.GetSoftGlowHaloSprite();
            if (unlitMat != null)
                haloSr.sharedMaterial = unlitMat;
            haloSr.sortingLayerName = "Foreground";
            haloSr.sortingOrder = 9;
            haloSr.color = new Color(1.0f, 0.82f, 0.24f, 0.52f);

            TrapLockingPinPickup pickup = go.AddComponent<TrapLockingPinPickup>();
            pickup.Configure(room, sr, glow);

            // Floating upright [E] keycap badge above the blinking Trap Locking Pin
            GameObject badgeObj = new GameObject("TrapPinInteractBadge");
            badgeObj.transform.SetParent(go.transform, false);
            badgeObj.transform.localPosition = new Vector3(0f, 0.82f, 0f);
            badgeObj.transform.localScale = new Vector3(0.58f, 0.58f, 1f);
            SpriteRenderer badgeSr = badgeObj.AddComponent<SpriteRenderer>();
            badgeSr.sprite = PixelArtUIGenerator.GetInteractKeyBadgeSprite();
            if (unlitMat != null)
                badgeSr.sharedMaterial = unlitMat;
            badgeSr.sortingLayerName = "Foreground";
            badgeSr.sortingOrder = 16;
            badgeSr.color = new Color(1.0f, 0.88f, 0.34f, 0.96f);
            UprightPropVisual upright = badgeObj.AddComponent<UprightPropVisual>();
            upright.LockWorldUpright = true;
            upright.AlignUpright();

            return pickup;
        }

        public void Configure(RoomZone room, SpriteRenderer sr = null, Light2D light2D = null)
        {
            hostRoom = room;
            iconRenderer = sr != null ? sr : GetComponent<SpriteRenderer>();
            glowLight = light2D;
            baseLocalPos = transform.localPosition;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isCollected || other == null)
                return;
            if (other.GetComponent<PlayerRoomTracker>() != null || other.GetComponentInParent<PlayerRoomTracker>() != null)
            {
                playerInRange = true;
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other == null)
                return;
            if (other.GetComponent<PlayerRoomTracker>() != null || other.GetComponentInParent<PlayerRoomTracker>() != null)
            {
                playerInRange = false;
            }
        }

        public void ApplyBobPulse(float pulse01)
        {
            Vector3 localUp = transform.parent != null
                ? transform.parent.InverseTransformDirection(Vector3.up)
                : Vector3.up;
            transform.localPosition = baseLocalPos + localUp * (pulse01 * 0.16f);
        }

        private void Update()
        {
            if (isCollected)
                return;

            if (Application.isPlaying)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 5.2f);
                ApplyBobPulse(pulse);
                if (iconRenderer != null)
                {
                    iconRenderer.color = Color.Lerp(new Color(0.95f, 0.78f, 0.30f, 1f), new Color(1f, 0.98f, 0.78f, 1f), pulse);
                }
                if (glowLight != null)
                {
                    glowLight.intensity = Mathf.Lerp(0.9f, 1.8f, pulse);
                }
            }

            if (ModalInputLock.IsInputBlocked)
                return;

            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                if (playerInRange || IsPlayerCloseEnough())
                {
                    CollectPin();
                }
            }
        }

        private bool IsPlayerCloseEnough(PlayerRoomTracker playerOverride = null)
        {
            PlayerRoomTracker tracker = playerOverride != null ? playerOverride : FindAnyObjectByType<PlayerRoomTracker>();
            if (tracker == null || !tracker.isActiveAndEnabled) return false;
            if (hostRoom != null && tracker.CurrentRoom != null && tracker.CurrentRoom != hostRoom) return false;
            return Vector2.Distance(tracker.transform.position, transform.position) <= 2.2f;
        }

        public bool IsPlayerInPickupRange(PlayerRoomTracker player = null)
        {
            if (isCollected || !isActiveAndEnabled)
                return false;
            return playerInRange || IsPlayerCloseEnough(player);
        }

        public bool CollectPin()
        {
            if (isCollected)
                return false;

            isCollected = true;
            if (Application.isPlaying)
                LastCollectedFrame = Time.frameCount;
            playerInRange = false;

            if (ScenarioManager.Instance != null)
            {
                ScenarioManager.Instance.MarkManiacTrapPinCollected();
            }
            else
            {
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Item_Pickup);
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowLoreToast(
                    "ĐÃ LẤY: CHỐT KHÓA MỒI BẪY",
                    "Mang Chốt Khóa về Hầm Rượu để lắp vào cần gạt và thả Đèn Chùm Sắt xuống đầu Kẻ Sát Nhân!",
                    4.5f);
                UIManager.Instance.MinimapView?.RefreshMinimap(forceRebuild: true);
            }

            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
            return true;
        }

        private static Sprite GetOrCreatePinSprite()
        {
            if (sharedPinSprite != null)
                return sharedPinSprite;

            const int s = 16;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color clear = Color.clear;
            Color outline = new Color(0.18f, 0.10f, 0.05f, 1f);
            Color brass = new Color(0.92f, 0.74f, 0.24f, 1f);
            Color bright = new Color(1.0f, 0.95f, 0.65f, 1f);
            Color iron = new Color(0.65f, 0.70f, 0.78f, 1f);

            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, clear);

            // Stylized brass/iron locking pin & ring handle
            for (int y = 2; y <= 10; y++)
            {
                tex.SetPixel(7, y, iron);
                tex.SetPixel(8, y, brass);
                tex.SetPixel(6, y, outline);
                tex.SetPixel(9, y, outline);
            }
            for (int x = 5; x <= 10; x++)
            {
                tex.SetPixel(x, 11, brass);
                tex.SetPixel(x, 12, bright);
                tex.SetPixel(x, 13, outline);
            }
            tex.SetPixel(5, 12, outline);
            tex.SetPixel(10, 12, outline);
            tex.SetPixel(7, 1, outline);
            tex.SetPixel(8, 1, outline);

            tex.Apply();
            sharedPinSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
            return sharedPinSprite;
        }
    }
}
