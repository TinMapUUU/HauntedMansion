using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using HauntedMansion.Core;
using HauntedMansion.UI;

namespace HauntedMansion.Scenario
{
    // Mục tiêu nhiều bước của kịch bản Kẻ Sát Nhân (Maniac Haunt):
    // Chốt Khóa Mồi Bẫy nhấp nháy được sinh tại Phòng Vũ Khí (Armory) hoặc Nhà Bếp (Kitchen) khi Haunt bắt đầu.
    // Người chơi BẮT BUỘC nhặt chốt này trước khi kéo cần gạt đèn chùm tại Hầm Rượu (Wine Cellar)!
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
        public Light2D GlowLight => glowLight; // Thuộc tính đọc đèn phát sáng 2D đi kèm chốt khóa.

        // Sinh mới đối tượng Chốt Khóa Mồi Bẫy bên trong phòng được chỉ định kèm đèn, hào quang và nhãn nút [E].
        public static TrapLockingPinPickup SpawnInRoom(RoomZone room)
        {
            // Không sinh được nếu tham chiếu phòng bị null
            if (room == null)
                return null;

            // Tạo GameObject gốc gắn vào cha của RoomZone (nếu có) để đồng bộ hệ tọa độ phòng
            GameObject go = new GameObject("TrapLockingPin_Interactable");
            Transform parent = room.transform.parent != null ? room.transform.parent : room.transform;
            go.transform.SetParent(parent, true);

            // Đặt lệch lên góc trên bên trái tâm phòng một chút để dễ thấy và tránh chồng lên đồ nội thất giữa phòng
            Vector2 center = room.GetCenterPosition();
            go.transform.position = new Vector3(center.x - 1.3f, center.y + 1.0f, 0f);

            // Thêm BoxCollider2D dạng trigger để phát hiện khi người chơi đi vào vùng nhặt
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.4f, 1.4f);
            col.isTrigger = true;

            // Gắn SpriteRenderer hiển thị biểu tượng chốt khóa ở lớp Foreground order 10
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetOrCreatePinSprite();
            sr.sortingLayerName = "Foreground";
            sr.sortingOrder = 10;
            sr.color = Color.white;

            // Tạo đèn Point Light 2D màu vàng ấm chiếu nổi bật vị trí chốt khóa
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

            // Lấy vật liệu Unlit để hào quang và biểu tượng [E] luôn sáng rõ bất kể bóng tối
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

            // Gắn script TrapLockingPinPickup và truyền vào các tham chiếu vừa khởi tạo
            TrapLockingPinPickup pickup = go.AddComponent<TrapLockingPinPickup>();
            pickup.Configure(room, sr, glow);

            // Biểu tượng phím [E] nổi thẳng đứng phía trên Chốt Khóa Mồi Bẫy đang nhấp nháy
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
            // Khóa nhãn [E] luôn hướng thẳng lên trên ngay cả khi phòng cha bị xoay 90/180/270 độ
            UprightPropVisual upright = badgeObj.AddComponent<UprightPropVisual>();
            upright.LockWorldUpright = true;
            upright.AlignUpright();

            // Trả về component pickup vừa tạo để bên gọi theo dõi nếu cần
            return pickup;
        }

        // Lưu tham chiếu phòng chứa, renderer, đèn phát sáng và vị trí gốc cục bộ của chốt khóa
        public void Configure(RoomZone room, SpriteRenderer sr = null, Light2D light2D = null)
        {
            hostRoom = room; // Lưu phòng chứa
            iconRenderer = sr != null ? sr : GetComponent<SpriteRenderer>(); // Ưu tiên renderer truyền vào hoặc tự tìm trên cùng GameObject
            glowLight = light2D; // Lưu đèn phát sáng
            baseLocalPos = transform.localPosition; // Chốt tọa độ gốc để làm tâm dao động nhấp nhô
        }

        // Bật cờ người chơi ở trong tầm khi collider của nhân vật bước vào trigger
        private void OnTriggerEnter2D(Collider2D other)
        {
            // Bỏ qua nếu đã nhặt hoặc collider null
            if (isCollected || other == null)
                return;
            // Kiểm tra object chạm vào có gắn PlayerRoomTracker (trên chính nó hoặc object cha) hay không
            if (other.GetComponent<PlayerRoomTracker>() != null || other.GetComponentInParent<PlayerRoomTracker>() != null)
            {
                playerInRange = true;
            }
        }

        // Tắt cờ người chơi trong tầm khi nhân vật rời khỏi vùng trigger
        private void OnTriggerExit2D(Collider2D other)
        {
            if (other == null)
                return;
            // Xác nhận đúng là người chơi thì đặt lại playerInRange = false
            if (other.GetComponent<PlayerRoomTracker>() != null || other.GetComponentInParent<PlayerRoomTracker>() != null)
            {
                playerInRange = false;
            }
        }

        // Dịch chuyển chốt khóa nhấp nhô lên xuống theo phương thẳng đứng của thế giới bất kể phòng có bị xoay
        public void ApplyBobPulse(float pulse01)
        {
            // Quy đổi vector lên trên của thế giới sang hệ tọa độ cục bộ của parent (nếu có)
            Vector3 localUp = transform.parent != null
                ? transform.parent.InverseTransformDirection(Vector3.up)
                : Vector3.up;
            // Nhô lên tối đa 0.16 đơn vị từ tọa độ gốc theo nhịp pulse01
            transform.localPosition = baseLocalPos + localUp * (pulse01 * 0.16f);
        }

        // Cập nhật hiệu ứng nhấp nhô, nháy sáng và lắng nghe phím [E] để nhặt chốt khóa
        private void Update()
        {
            // Nếu đã nhặt xong thì không chạy thêm gì nữa
            if (isCollected)
                return;

            // Khi đang Play: tạo nhịp sin trong [0, 1] để nhấp nhô, đổi sắc sáng vàng và thay đổi cường độ đèn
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

            // Bỏ qua nhập liệu nếu đang có hộp thoại/modal khóa phím
            if (ModalInputLock.IsInputBlocked)
                return;

            // Khi người chơi bấm phím E trong frame này và đang đủ gần thì thực hiện nhặt chốt khóa
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                if (playerInRange || IsPlayerCloseEnough())
                {
                    CollectPin();
                }
            }
        }

        // Kiểm tra dự phòng theo khoảng cách xem người chơi có cùng phòng và đứng trong bán kính 2.2m không
        private bool IsPlayerCloseEnough(PlayerRoomTracker playerOverride = null)
        {
            // Ưu tiên tracker truyền vào; nếu không thì tự tìm trong scene
            PlayerRoomTracker tracker = playerOverride != null ? playerOverride : FindAnyObjectByType<PlayerRoomTracker>();
            if (tracker == null || !tracker.isActiveAndEnabled) return false;
            // Không cho nhặt xuyên tường nếu người chơi đang ở phòng khác
            if (hostRoom != null && tracker.CurrentRoom != null && tracker.CurrentRoom != hostRoom) return false;
            // Trả về true nếu khoảng cách 2D <= 2.2m
            return Vector2.Distance(tracker.transform.position, transform.position) <= 2.2f;
        }

        // Hàm công khai cho hệ thống tương tác khác hỏi xem người chơi có đang đủ tầm nhặt chốt khóa không
        public bool IsPlayerInPickupRange(PlayerRoomTracker player = null)
        {
            // Trả về false nếu chốt đã nhặt hoặc script đang tắt
            if (isCollected || !isActiveAndEnabled)
                return false;
            // Chấp nhận cả cờ trigger lẫn kiểm tra khoảng cách trực tiếp
            return playerInRange || IsPlayerCloseEnough(player);
        }

        // Thực hiện nhặt chốt khóa: đánh dấu hoàn tất, báo ScenarioManager, phát SFX, hiện thông báo và hủy object
        public bool CollectPin()
        {
            // Ngăn nhặt trùng hai lần
            if (isCollected)
                return false;

            isCollected = true; // Đánh dấu đã nhặt
            // Ghi nhận frame hiện tại để khóa các tương tác E khác trong cùng frame
            if (Application.isPlaying)
                LastCollectedFrame = Time.frameCount;
            playerInRange = false;

            // Cập nhật tiến trình nhiệm vụ trong ScenarioManager; nếu thiếu thì tự phát âm thanh nhặt đồ dự phòng
            if (ScenarioManager.Instance != null)
            {
                ScenarioManager.Instance.MarkManiacTrapPinCollected();
            }
            else
            {
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Item_Pickup);
            }

            // Hiện thông báo hướng dẫn bước tiếp theo và buộc vẽ lại minimap để xóa chấm vàng chốt khóa
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowLoreToast(
                    "ĐÃ LẤY: CHỐT KHÓA MỒI BẪY",
                    "Mang Chốt Khóa về Hầm Rượu để lắp vào cần gạt và thả Đèn Chùm Sắt xuống đầu Kẻ Sát Nhân!",
                    4.5f);
                UIManager.Instance.MinimapView?.RefreshMinimap(forceRebuild: true);
            }

            // Hủy GameObject phù hợp với chế độ đang chạy (Play hay Edit/Test)
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
            return true;
        }

        // Vẽ thủ công (một lần) sprite pixel chiếc chốt khóa bằng đồng/sắt kèm vòng cầm rồi lưu cache dùng chung
        private static Sprite GetOrCreatePinSprite()
        {
            // Trả về cache ngay nếu sprite đã được tạo trước đó
            if (sharedPinSprite != null)
                return sharedPinSprite;

            const int s = 16; // Kích thước ảnh pixel vuông 16x16
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color clear = Color.clear;
            Color outline = new Color(0.18f, 0.10f, 0.05f, 1f);
            Color brass = new Color(0.92f, 0.74f, 0.24f, 1f);
            Color bright = new Color(1.0f, 0.95f, 0.65f, 1f);
            Color iron = new Color(0.65f, 0.70f, 0.78f, 1f);

            // Làm sạch toàn bộ texture về màu trong suốt
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, clear);

            // Vẽ thân chốt sắt/đồng dựng đứng từ y = 2 đến y = 10 có viền nâu đậm hai bên
            for (int y = 2; y <= 10; y++)
            {
                tex.SetPixel(7, y, iron);
                tex.SetPixel(8, y, brass);
                tex.SetPixel(6, y, outline);
                tex.SetPixel(9, y, outline);
            }
            // Vẽ tay cầm/đầu chốt nằm ngang phía trên (y = 11..13) kèm highlight sáng
            for (int x = 5; x <= 10; x++)
            {
                tex.SetPixel(x, 11, brass);
                tex.SetPixel(x, 12, bright);
                tex.SetPixel(x, 13, outline);
            }
            // Chấm thêm các pixel viền hai đầu tay cầm và mũi chốt nhọn ở đáy
            tex.SetPixel(5, 12, outline);
            tex.SetPixel(10, 12, outline);
            tex.SetPixel(7, 1, outline);
            tex.SetPixel(8, 1, outline);

            // Áp dụng các điểm ảnh và tạo Sprite có PPU = 16, tâm ở giữa
            tex.Apply();
            sharedPinSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
            return sharedPinSprite;
        }
    }
}
