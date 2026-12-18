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
        [SerializeField] private Sprite[] chestFrames; // 5 frames from doors_lever_chest_animation.png (y=128..160)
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
        public static void ResetStaticInteractState() => LastCollectedFrame = -1;
        public bool IsDroppedItem => isDroppedItem;
        public RoomZone DroppedInRoom => droppedInRoom;
        public SpriteRenderer ChestRenderer => chestRenderer;
        public Sprite[] ChestFrames => chestFrames;

        public static IReadOnlyList<ItemPickup> ActiveDroppedItems
        {
            get
            {
                activeDroppedItems.RemoveAll(p => p == null || p.isCollected);
                return activeDroppedItems;
            }
        }

        public static void ClearAllDroppedItems()
        {
            for (int i = activeDroppedItems.Count - 1; i >= 0; i--)
            {
                ItemPickup p = activeDroppedItems[i];
                if (p != null && p.gameObject != null)
                {
                    if (Application.isPlaying) Destroy(p.gameObject);
                    else DestroyImmediate(p.gameObject);
                }
            }
            activeDroppedItems.Clear();
        }

        public static ItemPickup SpawnDroppedItemInRoom(ItemData data, RoomZone room)
        {
            if (data == null || room == null)
                return null;

            GameObject go = new GameObject($"DroppedItem_{data.itemName}");
            Transform roomParent = room.transform.parent != null ? room.transform.parent : room.transform;
            go.transform.SetParent(roomParent, true);

            // Slight offset from exact room center so it doesn't sit directly on fountains/levers
            Vector2 center = room.GetCenterPosition();
            Vector2 offset = new Vector2(1.1f, -0.9f);
            go.transform.position = new Vector3(center.x + offset.x, center.y + offset.y, 0f);

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.1f, 1.1f);
            col.isTrigger = true;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ResolveDroppedItemSprite(data);
            sr.color = Color.white;
            sr.sortingLayerName = "Props";
            sr.sortingOrder = 6;

            // Golden glow light so the dropped item stands out immediately in the dark mansion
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

            ItemPickup pickup = go.AddComponent<ItemPickup>();
            pickup.ConfigureAsDroppedItem(data, room, glow);
            return pickup;
        }

        private static Sprite ResolveDroppedItemSprite(ItemData data)
        {
            if (data != null && cachedItemSpritesByType.TryGetValue(data.itemType, out Sprite cached) && cached != null)
            {
                return cached;
            }
#if UNITY_EDITOR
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
            if (fallbackDroppedIconSprite == null)
            {
                Texture2D tex = new Texture2D(16, 16, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                Color gold = new Color(1f, 0.84f, 0.25f, 1f);
                Color outline = new Color(0.25f, 0.14f, 0.05f, 1f);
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

        public void Configure(ItemData data)
        {
            if (data != null)
            {
                itemData = data.Clone();
            }
        }

        public void ConfigureAsDroppedItem(ItemData data, RoomZone room, Light2D glow = null)
        {
            Configure(data);
            isDroppedItem = true;
            droppedInRoom = room;
            chestRenderer = null;
            chestFrames = null;
            chestGlowLight = glow;
            promptText = "Nhấn [E] để Nhặt Lại Vật Phẩm";
            droppedBaseLocalPos = transform.localPosition;

            if (!activeDroppedItems.Contains(this))
                activeDroppedItems.Add(this);
        }

        public void ConfigureChestVisual(SpriteRenderer renderer, Sprite[] frames, Light2D glow = null)
        {
            chestRenderer = renderer;
            chestFrames = frames;
            chestGlowLight = glow;
            if (chestRenderer != null && chestFrames != null && chestFrames.Length > 0)
            {
                chestRenderer.sprite = chestFrames[0];
            }
            SyncClosedChestRootVisual();
        }

        private void Awake()
        {
            CacheRootItemSprite();
            if (chestRenderer != null && chestFrames != null && chestFrames.Length > 0)
            {
                chestRenderer.sprite = chestFrames[0];
            }
            SyncClosedChestRootVisual();
        }

        private void CacheRootItemSprite()
        {
            if (itemData == null)
                return;
            SpriteRenderer rootSr = GetComponent<SpriteRenderer>();
            if (rootSr != null && rootSr != chestRenderer && rootSr.sprite != null)
            {
                cachedItemSpritesByType[itemData.itemType] = rootSr.sprite;
            }
        }

        private void OnDestroy()
        {
            activeDroppedItems.Remove(this);
        }

        /// <summary>
        /// When this pickup is housed inside a treasure chest and not yet opened,
        /// disable the root SpriteRenderer so the closed chest is clearly visible
        /// (not covered by the full-size boot/pistol/armor sprite), while preserving
        /// the root sprite reference and localScale == Vector3.one on the prefab.
        /// </summary>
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

        public bool IsPlayerInPickupRange(PlayerRoomTracker player = null)
        {
            if (isCollected || !isActiveAndEnabled)
                return false;

            if (playerInRange)
                return true;

            if (player == null)
                player = FindAnyObjectByType<PlayerRoomTracker>();
            if (player == null || !player.isActiveAndEnabled)
                return false;

            RoomZone itemRoom = droppedInRoom != null
                ? droppedInRoom
                : (GetComponentInParent<RoomZone>() ?? GetComponentInParent<RoomPiece>()?.GetRoomZone());
            if (itemRoom == null || player.CurrentRoom != itemRoom)
                return false;

            return Vector2.Distance(player.transform.position, transform.position) <= 1.35f;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isCollected)
                return;

            if (other.GetComponent<PlayerRoomTracker>() != null)
            {
                playerInRange = true;
                Debug.Log($"[ItemPickup] Player in range of {itemData.itemName}. {promptText}");
            }
        }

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

            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame && IsPlayerInPickupRange())
            {
                if (!isDroppedItem && Application.isPlaying && UIManager.Instance != null)
                {
                    PlayerStats stats = FindAnyObjectByType<PlayerStats>();
                    if (itemData.itemType == ItemType.Gun && UIManager.Instance.ArmoryShootingView != null)
                    {
                        UIManager.Instance.ArmoryShootingView.Show(stats, passed =>
                        {
                            if (passed) Pickup();
                        });
                        return;
                    }
                    if (itemData.itemType == ItemType.Armor && UIManager.Instance.MicroChallengeView != null)
                    {
                        UIManager.Instance.MicroChallengeView.ShowAtticLightsOut(stats, passed =>
                        {
                            if (passed) Pickup();
                        });
                        return;
                    }
                    if (itemData.itemType == ItemType.Shoes && UIManager.Instance.MicroChallengeView != null)
                    {
                        UIManager.Instance.MicroChallengeView.ShowLabPotionSequence(stats, passed =>
                        {
                            if (passed) Pickup();
                        });
                        return;
                    }
                }

                Pickup();
            }
        }

        public void Pickup()
        {
            if (isCollected)
                return;

            CacheRootItemSprite();
            isCollected = true;
            if (Application.isPlaying)
                LastCollectedFrame = Time.frameCount;
            playerInRange = false;
            activeDroppedItems.Remove(this);

            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.AddItem(itemData.Clone());
            }
            if (chestRenderer == null || chestFrames == null || chestFrames.Length == 0)
            {
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Item_Pickup);
            }

            string vnName = VietnameseLocalization.GetItemDisplayName(itemData);
            string vnDetail = VietnameseLocalization.GetItemDescription(itemData);
            string titlePrefix = isDroppedItem ? "ĐÃ NHẶT LẠI" : "NHẶT ĐƯỢC";
            Debug.Log($"[ItemPickup] Picked up: {itemData.itemName} ({vnName})!");
            if (UIManager.Instance != null && !string.IsNullOrEmpty(vnName))
            {
                UIManager.Instance.ShowLoreToast($"{titlePrefix}: {vnName.ToUpperInvariant()}", vnDetail, 3.8f);
                if (isDroppedItem)
                {
                    UIManager.Instance.MinimapView?.RefreshMinimap(forceRebuild: true);
                }
            }

            bool hasChestAnimation = chestRenderer != null && chestFrames != null && chestFrames.Length > 0;
            if (hasChestAnimation)
            {
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Item_ChestOpen);
                Collider2D col = GetComponent<Collider2D>();
                if (col != null)
                    col.enabled = false;

                SpriteRenderer rootSr = GetComponent<SpriteRenderer>();
                Sprite itemSprite = (rootSr != null && rootSr != chestRenderer) ? rootSr.sprite : null;
                if (rootSr != null && rootSr != chestRenderer)
                {
                    rootSr.enabled = false;
                }

                if (chestGlowLight != null)
                {
                    chestGlowLight.intensity *= 0.35f;
                }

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

            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }

        private IEnumerator PlayChestOpenRoutine(Sprite revealItemSprite)
        {
            // Spawn floating item icon popping upward out of the chest as the lid opens!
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

            float totalFramesTime = Mathf.Max(0.25f, chestFrames.Length * openFrameDuration);
            float totalRevealTime = totalFramesTime + 0.35f;
            float elapsed = 0f;

            while (elapsed < totalRevealTime)
            {
                int frameIdx = Mathf.Clamp(Mathf.FloorToInt(elapsed / Mathf.Max(0.01f, openFrameDuration)), 0, chestFrames.Length - 1);
                if (chestRenderer != null && chestFrames[frameIdx] != null)
                {
                    chestRenderer.sprite = chestFrames[frameIdx];
                }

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

                elapsed += Time.deltaTime;
                yield return null;
            }

            if (chestRenderer != null && chestFrames.Length > 0 && chestFrames[chestFrames.Length - 1] != null)
            {
                chestRenderer.sprite = chestFrames[chestFrames.Length - 1];
            }

            if (floatObj != null)
            {
                Destroy(floatObj);
            }

            if (chestGlowLight != null)
            {
                chestGlowLight.enabled = false;
            }
        }
    }
}
