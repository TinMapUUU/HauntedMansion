using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using HauntedMansion.Core;
using HauntedMansion.Player;
using HauntedMansion.UI;

namespace HauntedMansion.Items
{
    // Quản lý vật phẩm có thể nhặt trong phòng (nằm trong rương báu hoặc bị đánh rơi ra sàn) và hiệu ứng mở rương.
    [RequireComponent(typeof(Collider2D))]
    public class ItemPickup : MonoBehaviour
    {
        private static readonly List<ItemPickup> activeDroppedItems = new List<ItemPickup>();
        private static readonly Dictionary<ItemType, Sprite> cachedItemSpritesByType = new Dictionary<ItemType, Sprite>();
        private static Sprite fallbackDroppedIconSprite;

        [SerializeField] private ItemData itemData = new ItemData();
        [SerializeField] private string promptText = "Nhấn [E] để Mở Rương";

        [Header("5-Frame Treasure Chest Visual (Optional)")]
        [SerializeField] private SpriteRenderer chestRenderer;
        [SerializeField] private Sprite[] chestFrames; // 5 khung hình rương mở lấy từ doors_lever_chest_animation.png (y=128..160).
        [SerializeField] private float openFrameDuration = 0.08f;
        [SerializeField] private Light2D chestGlowLight;

        private bool playerInRange = false;
        private bool isCollected = false;
        private bool isDroppedItem = false;
        private RoomZone droppedInRoom;
        private Vector3 droppedBaseLocalPos;

        public ItemData Item => itemData;
        public bool IsCollected => isCollected;
        public static int LastCollectedFrame { get; private set; } = -1;
        // Đặt lại chỉ số frame nhặt đồ cuối cùng để dùng khi bắt đầu ván mới hoặc hồi sinh.
        public static void ResetStaticInteractState() => LastCollectedFrame = -1;
        public bool IsDroppedItem => isDroppedItem;
        public RoomZone DroppedInRoom => droppedInRoom;
        public SpriteRenderer ChestRenderer => chestRenderer;
        public Sprite[] ChestFrames => chestFrames;

        // Danh sách vật phẩm rơi còn tồn tại trên sàn (tự động dọn các tham chiếu null hoặc đã nhặt).
        public static IReadOnlyList<ItemPickup> ActiveDroppedItems
        {
            get
            {
                activeDroppedItems.RemoveAll(p => p == null || p.isCollected);
                return activeDroppedItems;
            }
        }

        // Hủy toàn bộ vật phẩm đang rơi trên sàn và xóa sạch danh sách theo dõi tĩnh.
        public static void ClearAllDroppedItems()
        {
            // Duyệt ngược để hủy từng GameObject an toàn tùy theo Play Mode hay Edit Mode.
            for (int i = activeDroppedItems.Count - 1; i >= 0; i--)
            {
                ItemPickup p = activeDroppedItems[i];
                if (p != null && p.gameObject != null)
                {
                    if (Application.isPlaying) Destroy(p.gameObject);
                    else DestroyImmediate(p.gameObject);
                }
            }
            // Làm rỗng danh sách tĩnh sau khi hủy xong.
            activeDroppedItems.Clear();
        }

        // Sinh một vật phẩm rơi ra sàn trong phòng chỉ định kèm collider trigger, sprite và đèn phát sáng màu vàng.
        public static ItemPickup SpawnDroppedItemInRoom(ItemData data, RoomZone room)
        {
            // Không thể sinh vật phẩm nếu thiếu dữ liệu item hoặc thiếu phòng đích.
            if (data == null || room == null)
                return null;

            // Tạo GameObject mới và gắn vào parent của phòng để giữ gọn cấu trúc scene.
            GameObject go = new GameObject($"DroppedItem_{data.itemName}");
            Transform roomParent = room.transform.parent != null ? room.transform.parent : room.transform;
            go.transform.SetParent(roomParent, true);

            // Dịch nhẹ khỏi tâm phòng để tránh đè lên đài phun nước hoặc cần gạt.
            Vector2 center = room.GetCenterPosition();
            Vector2 offset = new Vector2(1.1f, -0.9f);
            go.transform.position = new Vector3(center.x + offset.x, center.y + offset.y, 0f);

            // Gắn BoxCollider2D dạng trigger để phát hiện người chơi bước vào tầm nhặt.
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.1f, 1.1f);
            col.isTrigger = true;

            // Gắn SpriteRenderer và chọn ảnh đại diện phù hợp theo loại vật phẩm.
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ResolveDroppedItemSprite(data);
            sr.color = Color.white;
            sr.sortingLayerName = "Props";
            sr.sortingOrder = 6;

            // Thêm đèn điểm màu vàng để người chơi dễ nhận thấy vật phẩm rơi trong dinh thự tối.
            GameObject glowObj = new GameObject("DroppedItemGlow2D");
            glowObj.transform.SetParent(go.transform, false);
            Light2D glow = glowObj.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.color = new Color(1.0f, 0.84f, 0.28f, 1.0f);
            glow.intensity = 1.25f;
            glow.pointLightInnerRadius = 0.4f;
            glow.pointLightOuterRadius = 3.2f;
            glow.falloffIntensity = 0.5f;
            PixelArtUIGenerator.ApplyAllSortingLayersToLight2D(glow);

            // Gắn component ItemPickup và cấu hình nó ở chế độ vật phẩm rơi.
            ItemPickup pickup = go.AddComponent<ItemPickup>();
            pickup.ConfigureAsDroppedItem(data, room, glow);
            return pickup;
        }

        // Tìm sprite hiển thị cho vật phẩm rơi: ưu tiên bộ nhớ đệm, sau đó asset Editor, cuối cùng là icon hình thoi dự phòng.
        private static Sprite ResolveDroppedItemSprite(ItemData data)
        {
            // Kiểm tra sprite đã cache sẵn theo loại vật phẩm để tránh tải lại.
            if (data != null && cachedItemSpritesByType.TryGetValue(data.itemType, out Sprite cached) && cached != null)
            {
                return cached;
            }
#if UNITY_EDITOR
            // Trong Unity Editor, thử nạp trực tiếp sprite tương ứng theo loại trang bị rồi lưu vào cache.
            if (data != null)
            {
                string path = null;
                switch (data.itemType)
                {
                    case ItemType.Gun: path = "Assets/_Game/Art/Props/Item_Gun.png"; break;
                    case ItemType.Armor: path = "Assets/_Game/Art/Props/Item_Armor.png"; break;
                    case ItemType.Shoes: path = "Assets/_Game/Art/Props/Item_Boot.png"; break;
                }
                if (!string.IsNullOrEmpty(path))
                {
                    Sprite loaded = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    if (loaded != null)
                    {
                        cachedItemSpritesByType[data.itemType] = loaded;
                        return loaded;
                    }
                }
            }
#endif
            // Nếu chưa tìm thấy sprite nào thì vẽ tạm một icon hình thoi vàng có viền tối bằng Texture2D.
            if (fallbackDroppedIconSprite == null)
            {
                Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                Color gold = new Color(1f, 0.84f, 0.25f, 1f);
                Color outline = new Color(0.25f, 0.14f, 0.05f, 1f);
                // Tô từng pixel theo khoảng cách Manhattan quanh tâm (7,7) để tạo hình thoi.
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        int d = Mathf.Abs(x - 7) + Mathf.Abs(y - 7);
                        tex.SetPixel(x, y, d == 6 ? outline : (d < 6 ? gold : Color.clear));
                    }
                tex.Apply();
                fallbackDroppedIconSprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
            }
            return fallbackDroppedIconSprite;
        }

        // Sao chép dữ liệu ItemData vào component pickup để tránh dùng chung tham chiếu.
        public void Configure(ItemData data)
        {
            if (data != null)
            {
                itemData = data.Clone();
            }
        }

        // Cấu hình pickup dưới dạng vật phẩm bị đánh rơi xuống sàn trong một phòng cụ thể.
        public void ConfigureAsDroppedItem(ItemData data, RoomZone room, Light2D glow = null)
        {
            // Nạp dữ liệu item và xóa tham chiếu rương vì đây là đồ rơi trực tiếp trên sàn.
            Configure(data);
            isDroppedItem = true;
            droppedInRoom = room;
            chestRenderer = null;
            chestFrames = null;
            chestGlowLight = glow;
            promptText = "Nhấn [E] để Nhặt Lại Vật Phẩm";
            // Lưu tọa độ cục bộ gốc để tạo hiệu ứng nhấp nhô lên xuống quanh vị trí này.
            droppedBaseLocalPos = transform.localPosition;

            // Ghi vào danh sách vật phẩm rơi đang hoạt động nếu chưa có.
            if (!activeDroppedItems.Contains(this))
                activeDroppedItems.Add(this);
        }

        // Gán renderer, mảng khung hình hoạt ảnh và ánh sáng của rương báu cho pickup.
        public void ConfigureChestVisual(SpriteRenderer renderer, Sprite[] frames, Light2D glow = null)
        {
            chestRenderer = renderer;
            chestFrames = frames;
            chestGlowLight = glow;
            // Đặt khung hình đầu tiên (rương đang đóng) làm sprite ban đầu.
            if (chestRenderer != null && chestFrames != null && chestFrames.Length > 0)
            {
                chestRenderer.sprite = chestFrames[0];
            }
            // Ẩn SpriteRenderer gốc của item để không che mất rương đóng.
            SyncClosedChestRootVisual();
        }

        // Lưu cache sprite gốc và thiết lập hình ảnh rương đóng ban đầu khi object khởi tạo.
        private void Awake()
        {
            CacheRootItemSprite();
            // Hiển thị frame rương đóng nếu có đủ dữ liệu hoạt ảnh rương.
            if (chestRenderer != null && chestFrames != null && chestFrames.Length > 0)
            {
                chestRenderer.sprite = chestFrames[0];
            }
            SyncClosedChestRootVisual();
        }

        // Lưu tạm sprite gốc của vật phẩm vào từ điển tĩnh theo loại để tái sử dụng khi vật phẩm bị đánh rơi.
        private void CacheRootItemSprite()
        {
            if (itemData == null)
                return;
            // Chỉ cache nếu SpriteRenderer gốc tồn tại, khác renderer rương và đã có sprite.
            SpriteRenderer rootSr = GetComponent<SpriteRenderer>();
            if (rootSr != null && rootSr != chestRenderer && rootSr.sprite != null)
            {
                cachedItemSpritesByType[itemData.itemType] = rootSr.sprite;
            }
        }

        // Loại bỏ pickup khỏi danh sách vật phẩm rơi tĩnh khi đối tượng bị hủy.
        private void OnDestroy()
        {
            activeDroppedItems.Remove(this);
        }

        // Khi pickup nằm bên trong rương báu chưa mở, tắt SpriteRenderer gốc để rương đóng
        // hiển thị rõ ràng (không bị sprite súng/giáp/giày che mất), đồng thời vẫn giữ nguyên
        // tham chiếu sprite gốc và tỷ lệ localScale == Vector3.one trên prefab.
        public void SyncClosedChestRootVisual()
        {
            if (chestRenderer != null && !isCollected)
            {
                SpriteRenderer rootSr = GetComponent<SpriteRenderer>();
                if (rootSr != null && rootSr != chestRenderer)
                {
                    rootSr.enabled = false;
                }
            }
        }

        // Kiểm tra xem người chơi có đang ở đủ gần để nhặt vật phẩm hoặc mở rương này hay không.
        public bool IsPlayerInPickupRange(PlayerRoomTracker player = null)
        {
            // Không cho nhặt nếu vật phẩm đã được thu thập hoặc component đang bị tắt.
            if (isCollected || !isActiveAndEnabled)
                return false;

            // Ưu tiên cờ va chạm trigger nếu người chơi đang đứng trong vùng collider.
            if (playerInRange)
                return true;

            // Tìm PlayerRoomTracker nếu caller chưa truyền vào và kiểm tra trạng thái hoạt động.
            if (player == null)
                player = FindAnyObjectByType<PlayerRoomTracker>();
            if (player == null || !player.isActiveAndEnabled)
                return false;

            // Chỉ tính theo khoảng cách nếu người chơi đang ở đúng cùng phòng với vật phẩm.
            RoomZone itemRoom = droppedInRoom != null
                ? droppedInRoom
                : (GetComponentInParent<RoomZone>() ?? GetComponentInParent<RoomPiece>()?.GetRoomZone());
            if (itemRoom == null || player.CurrentRoom != itemRoom)
                return false;

            // Cho phép tương tác dự phòng trong bán kính 1.35 đơn vị.
            return Vector2.Distance(player.transform.position, transform.position) <= 1.35f;
        }

        // Đánh dấu người chơi vừa bước vào vùng trigger tương tác của vật phẩm hoặc rương.
        private void OnTriggerEnter2D(Collider2D other)
        {
            // Bỏ qua nếu vật phẩm đã được nhặt trước đó.
            if (isCollected)
                return;

            if (other.GetComponent<PlayerRoomTracker>() != null)
            {
                playerInRange = true;
                Debug.Log($"[ItemPickup] Player in range of {itemData.itemName}. {promptText}");
            }
        }

        // Gỡ cờ trong tầm tương tác khi người chơi rời khỏi vùng trigger.
        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponent<PlayerRoomTracker>() != null)
            {
                playerInRange = false;
            }
        }

        private void Update() // Vòng lặp mỗi frame làm hiệu ứng nhấp nhô và lắng nghe phím nhặt E.
        {
            if (isDroppedItem && !isCollected && Application.isPlaying) // Chỉ tạo chuyển động cho vật phẩm rơi ra đất khi đang chạy game.
            {
                float bob = Mathf.Sin(Time.time * 4.2f) * 0.12f; // Tính độ lệch nhấp nhô theo hàm Sin cho mượt mắt.
                Vector3 localUp = transform.parent != null // Xác định trục hướng lên cục bộ tùy theo vật phẩm có gắn vào phòng cha:
                    ? transform.parent.InverseTransformDirection(Vector3.up) // Nếu có phòng cha, quy đổi hướng lên thế giới sang tọa độ cha tránh bị lệch.
                    : Vector3.up; // Nếu đứng độc lập ngoài scene thì dùng thẳng trục Vector3.up.
                transform.localPosition = droppedBaseLocalPos + localUp * bob; // Cập nhật vị trí cục bộ để biểu tượng nhấp nhô quanh điểm gốc.
            }

            if (isCollected || ModalInputLock.IsInputBlocked) // Bỏ qua tương tác nếu vật phẩm đã nhặt hoặc đang có modal khóa phím.
                return; // Thoát sớm vòng Update để không nhận nhầm phím bấm.

            if (Application.isPlaying && // Kiểm tra tiếp chống trùng lặp tương tác phím E trong cùng một khung hình.
                (HauntedMansion.Scenario.TrapLockingPinPickup.LastCollectedFrame == Time.frameCount ||
                 HauntedMansion.Scenario.WineCellarTrap.LastInteractedFrame == Time.frameCount ||
                 HauntedMansion.Scenario.MirrorRoomRitual.LastInteractedFrame == Time.frameCount))
                return;

            // Khi nhấn phím E trong tầm nhặt, mở mini-game thử thách tương ứng nếu là rương mới hoặc nhặt ngay nếu là đồ rơi.
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && IsPlayerInPickupRange())
            {
                // Vật phẩm nằm trong rương gốc sẽ yêu cầu vượt qua mini-game tương ứng trước khi gọi Pickup().
                if (!isDroppedItem && Application.isPlaying && UIManager.Instance != null)
                {
                    PlayerStats stats = FindAnyObjectByType<PlayerStats>();
                    // Rương Súng mở mini-game bắn bia ở kho vũ khí.
                    if (itemData.itemType == ItemType.Gun && UIManager.Instance.ArmoryShootingView != null)
                    {
                        UIManager.Instance.ArmoryShootingView.Show(stats, passed =>
                        {
                            if (passed) Pickup();
                        });
                        return;
                    }
                    // Rương Giáp mở mini-game tắt đèn trên gác mái.
                    if (itemData.itemType == ItemType.Armor && UIManager.Instance.MicroChallengeView != null)
                    {
                        UIManager.Instance.MicroChallengeView.ShowAtticLightsOut(stats, passed =>
                        {
                            if (passed) Pickup();
                        });
                        return;
                    }
                    // Rương Giày mở mini-game chuỗi bình thuốc ở phòng thí nghiệm.
                    if (itemData.itemType == ItemType.Shoes && UIManager.Instance.MicroChallengeView != null)
                    {
                        UIManager.Instance.MicroChallengeView.ShowLabPotionSequence(stats, passed =>
                        {
                            if (passed) Pickup();
                        });
                        return;
                    }
                }

                // Đồ bị rơi hoặc không có mini-game tương ứng thì nhặt trực tiếp.
                Pickup();
            }
        }

        // Thu thập vật phẩm vào túi đồ, phát âm thanh/thông báo toast và chạy hoạt ảnh mở rương (nếu có) hoặc hủy object.
        public void Pickup()
        {
            // Chặn nhặt lặp nhiều lần cùng một vật phẩm.
            if (isCollected)
                return;

            // Lưu cache sprite gốc trước khi thay đổi trạng thái hiển thị hoặc hủy object.
            CacheRootItemSprite();
            isCollected = true;
            // Ghi nhận frame vừa nhặt để chặn tương tác phím E trùng với vật thể khác cùng frame.
            if (Application.isPlaying)
                LastCollectedFrame = Time.frameCount;
            playerInRange = false;
            activeDroppedItems.Remove(this);

            // Thêm bản sao vật phẩm vào túi đồ người chơi.
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.AddItem(itemData.Clone());
            }
            // Nếu không phải rương có hoạt ảnh mở thì phát âm thanh nhặt đồ thường.
            if (chestRenderer == null || chestFrames == null || chestFrames.Length == 0)
            {
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Item_Pickup);
            }

            // Hiển thị thông báo toast tiếng Việt với tên và mô tả vật phẩm vừa nhận.
            string vnName = VietnameseLocalization.GetItemDisplayName(itemData);
            string vnDetail = VietnameseLocalization.GetItemDescription(itemData);
            string titlePrefix = isDroppedItem ? "ĐÃ NHẶT LẠI" : "NHẶT ĐƯỢC";
            Debug.Log($"[ItemPickup] Picked up: {itemData.itemName} ({vnName})!");
            if (UIManager.Instance != null && !string.IsNullOrEmpty(vnName))
            {
                UIManager.Instance.ShowLoreToast($"{titlePrefix}: {vnName.ToUpperInvariant()}", vnDetail, 3.8f);
                // Cập nhật lại minimap để xóa dấu hiệu vật phẩm rơi vừa nhặt.
                if (isDroppedItem)
                {
                    UIManager.Instance.MinimapView?.RefreshMinimap(forceRebuild: true);
                }
            }

            // Kiểm tra rương có đủ khung hình hoạt ảnh mở nắp hay không.
            bool hasChestAnimation = chestRenderer != null && chestFrames != null && chestFrames.Length > 0;
            if (hasChestAnimation)
            {
                // Phát âm thanh mở rương và tắt collider để không tương tác lại.
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Item_ChestOpen);
                Collider2D col = GetComponent<Collider2D>();
                if (col != null)
                    col.enabled = false;

                // Lấy sprite vật phẩm để làm hiệu ứng bay lên khỏi rương rồi ẩn SpriteRenderer gốc.
                SpriteRenderer rootSr = GetComponent<SpriteRenderer>();
                Sprite itemSprite = (rootSr != null && rootSr != chestRenderer) ? rootSr.sprite : null;
                if (rootSr != null && rootSr != chestRenderer)
                {
                    rootSr.enabled = false;
                }

                // Giảm bớt độ sáng ánh hào quang quanh rương sau khi đã mở.
                if (chestGlowLight != null)
                {
                    chestGlowLight.intensity *= 0.35f;
                }

                // Chạy coroutine hoạt ảnh mở rương trong Play Mode; ngược lại nhảy thẳng tới khung mở cuối cùng.
                if (Application.isPlaying && gameObject.activeInHierarchy)
                {
                    StartCoroutine(PlayChestOpenRoutine(itemSprite));
                }
                else
                {
                    chestRenderer.sprite = chestFrames[chestFrames.Length - 1];
                }
                return;
            }

            // Vật phẩm không có rương thì hủy hẳn GameObject sau khi nhặt.
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }

        // Coroutine phát 5 khung hình mở rương và tạo biểu tượng vật phẩm bay lên rồi mờ dần.
        private IEnumerator PlayChestOpenRoutine(Sprite revealItemSprite)
        {
            // Tạo object icon tạm bay lên từ trong rương nếu tìm thấy sprite vật phẩm.
            GameObject floatObj = null;
            SpriteRenderer floatSr = null;
            if (revealItemSprite != null)
            {
                floatObj = new GameObject("FloatingChestItemReveal");
                floatObj.transform.SetParent(transform, false);
                floatObj.transform.localPosition = new Vector3(0f, 0.1f, 0f);
                floatObj.transform.localScale = Vector3.one * 0.28f;
                floatSr = floatObj.AddComponent<SpriteRenderer>();
                floatSr.sprite = revealItemSprite;
                floatSr.sortingLayerName = "Foreground";
                floatSr.sortingOrder = 14;
                floatSr.color = Color.white;
            }

            // Tính tổng thời gian chạy khung hình nắp rương và phần dư cho icon lơ lửng mờ dần.
            float totalFramesTime = Mathf.Max(0.25f, chestFrames.Length * openFrameDuration);
            float totalRevealTime = totalFramesTime + 0.35f;
            float elapsed = 0f;

            // Lặp theo từng khung hình cho đến khi hết thời gian trình diễn mở rương.
            while (elapsed < totalRevealTime)
            {
                // Tính chỉ số sprite rương tương ứng với thời gian đã trôi qua.
                int frameIdx = Mathf.Clamp(Mathf.FloorToInt(elapsed / Mathf.Max(0.01f, openFrameDuration)), 0, chestFrames.Length - 1);
                if (chestRenderer != null && chestFrames[frameIdx] != null)
                {
                    chestRenderer.sprite = chestFrames[frameIdx];
                }

                // Nội suy vị trí bay lên (ease-out), độ phóng to và độ mờ alpha của icon vật phẩm.
                if (floatObj != null && floatSr != null)
                {
                    float u = Mathf.Clamp01(elapsed / totalRevealTime);
                    float yPos = Mathf.Lerp(0.10f, 1.25f, 1f - Mathf.Pow(1f - u, 2f));
                    float scale = u < 0.35f
                        ? Mathf.Lerp(0.28f, 0.62f, u / 0.35f)
                        : Mathf.Lerp(0.62f, 0.48f, (u - 0.35f) / 0.65f);
                    float alpha = u > 0.65f ? Mathf.Lerp(1f, 0f, (u - 0.65f) / 0.35f) : 1f;
                    floatObj.transform.localPosition = new Vector3(0f, yPos, 0f);
                    floatObj.transform.localScale = Vector3.one * scale;
                    floatSr.color = new Color(1f, 1f, 1f, alpha);
                }

                // Cộng thời gian frame và chờ sang khung hình kế tiếp.
                elapsed += Time.deltaTime;
                yield return null;
            }

            // Chốt sprite rương ở khung hình cuối cùng (trạng thái mở hoàn toàn).
            if (chestRenderer != null && chestFrames.Length > 0 && chestFrames[chestFrames.Length - 1] != null)
            {
                chestRenderer.sprite = chestFrames[chestFrames.Length - 1];
            }

            // Hủy icon vật phẩm bay tạm sau khi hiệu ứng kết thúc.
            if (floatObj != null)
            {
                Destroy(floatObj);
            }

            // Tắt đèn hào quang vì rương đã được lấy đồ.
            if (chestGlowLight != null)
            {
                chestGlowLight.enabled = false;
            }
        }
    }
}
