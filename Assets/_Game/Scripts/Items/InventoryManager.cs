using System;
using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Core;
using HauntedMansion.UI;

namespace HauntedMansion.Items
{
    [System.Serializable]
    public struct InventorySnapshot
    {
        public List<ItemData> items;
        public int currentAmmo;

        public InventorySnapshot(List<ItemData> items, int ammo)
        {
            this.items = new List<ItemData>(items);
            this.currentAmmo = ammo;
        }
    }

    public class InventoryManager : MonoBehaviour
    {
        public static InventoryManager Instance { get; private set; }

        [SerializeField] private List<ItemData> startingItems = new List<ItemData>();

        private readonly List<ItemData> items = new List<ItemData>();
        private int gunAmmo = 0;

        public IReadOnlyList<ItemData> Items => items;
        public int ItemCount => items.Count;
        public int NonStartingItemCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i] != null && !IsStartingItem(items[i]))
                        count++;
                }
                return count;
            }
        }
        public int GunAmmo => gunAmmo;

        public static bool IsStartingItem(ItemData item)
        {
            return item != null &&
                   !string.IsNullOrEmpty(item.itemId) &&
                   item.itemId.Equals("starting_revolver", StringComparison.OrdinalIgnoreCase);
        }

        public bool HasGun => items.Exists(i => i.itemType == ItemType.Gun); // Thuộc tính kiểm tra trong túi đồ hiện có món trang bị Súng hay không.
        public bool HasInfiniteAmmo => HasGun; // Chỉ cần người chơi có Súng thì mặc định được bắn không giới hạn đạn.
        public bool HasArmor => items.Exists(i => i.itemType == ItemType.Armor); // Kiểm tra xem người chơi có đang mang Giáp bảo vệ trong túi không.
        public bool HasShoes => items.Exists(i => i.itemType == ItemType.Shoes); // Kiểm tra xem người chơi có sở hữu Giày tăng tốc di chuyển không.

        public int ArmorReduction // Thuộc tính trả về mức giảm sát thương cao nhất từ Giáp đang có.
        {
            get // Hàm đọc giá trị tính toán mức giảm sát thương của giáp.
            {
                int best = 0; // Khởi tạo mức giảm sát thương tốt nhất ban đầu bằng 0.
                foreach (var item in items) // Duyệt qua toàn bộ các vật phẩm có trong túi đồ người chơi.
                {
                    if (item != null && item.itemType == ItemType.Armor && item.damageReduction > best) // Tìm vật phẩm loại Giáp hợp lệ có chỉ số giảm sát thương lớn hơn mức tốt nhất.
                    {
                        best = item.damageReduction; // Cập nhật lại mức giảm sát thương cao nhất tìm thấy từ chiếc giáp này.
                    }
                }
                return best;
            }
        }

        public int GunBonusDice
        {
            get
            {
                int best = 0;
                foreach (var item in items)
                {
                    if (item != null && item.itemType == ItemType.Gun && item.bonusDice > best)
                    {
                        best = item.bonusDice;
                    }
                }
                return best;
            }
        }

        public int SpeedBonus
        {
            get
            {
                int best = 0;
                foreach (var item in items)
                {
                    if (item != null && item.itemType == ItemType.Shoes && item.speedBonus > best)
                    {
                        best = item.speedBonus;
                    }
                }
                return best;
            }
        }

        public event Action OnInventoryChanged;
        public event Action<int> OnAmmoChanged;
        public event Action<ItemData, RoomZone> OnItemDroppedToRoom;

        public static void SetInstance(InventoryManager instance)
        {
            Instance = instance;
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

            ResetInventory();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void ResetInventory()
        {
            items.Clear();
            gunAmmo = 0;

            foreach (var item in startingItems)
            {
                AddItem(item.Clone());
            }

            NotifyChanged();
        }

        public void AddItem(ItemData item) // Hàm thêm một vật phẩm vào kho đồ và nạp đạn nếu vật phẩm là súng
        {
            if (item == null) // Kiểm tra an toàn nếu đối tượng vật phẩm truyền vào bị null
                return; // Thoát hàm để tránh thêm phần tử rỗng vào danh sách kho đồ

            items.Add(item); // Thêm vật phẩm mới vào danh sách items của người chơi

            if (item.itemType == ItemType.Gun) // Kiểm tra vật phẩm vừa nhặt có phải loại Súng (Gun) hay không
            {
                gunAmmo += item.ammo; // Cộng dồn số viên đạn đi kèm súng vào tổng đạn hiện có
                OnAmmoChanged?.Invoke(gunAmmo); // Phát sự kiện thông báo UI cập nhật lại số đạn trên HUD
            }

            Debug.Log($"[InventoryManager] Collected item: {item.itemName}. Total items: {items.Count}"); // Ghi log tên vật phẩm vừa nhặt và tổng số món đang giữ trong túi
            NotifyChanged(); // Gọi thông báo cho giao diện và hệ thống khác làm mới kho đồ
        }

        public void RemoveItem(ItemData item)
        {
            if (items.Remove(item))
            {
                NotifyChanged();
            }
        }

        /// <summary>
        /// Strips 1 non-starting item (Armor, LeatherShoes, or non-starting Pistol) from inventory
        /// and spawns a reclaimable dropped ItemPickup in another placed room (0% soft-lock).
        /// </summary>
        public bool TryDropRandomNonStartingItem(
            RoomZone avoidRoom,
            out ItemData droppedItem,
            out RoomZone destinationRoom,
            MansionGraph graphOverride = null,
            RoomZone forcedDestinationRoom = null)
        {
            droppedItem = null;
            destinationRoom = null;

            List<ItemData> droppable = new List<ItemData>();
            for (int i = 0; i < items.Count; i++)
            {
                ItemData candidate = items[i];
                if (candidate != null && !IsStartingItem(candidate))
                {
                    droppable.Add(candidate);
                }
            }

            if (droppable.Count == 0)
                return false;

            ItemData chosen = droppable[UnityEngine.Random.Range(0, droppable.Count)];
            items.Remove(chosen);
            droppedItem = chosen;

            MansionGraph graph = graphOverride != null ? graphOverride : MansionGraph.Instance;
            destinationRoom = forcedDestinationRoom;
            if (destinationRoom == null && graph != null && graph.AllRooms.Count > 0)
            {
                List<RoomZone> preferred = new List<RoomZone>();
                List<RoomZone> fallback = new List<RoomZone>();
                foreach (RoomZone r in graph.AllRooms)
                {
                    if (r == null) continue;
                    if (r != avoidRoom && !r.IsSafeFoyerZone)
                        preferred.Add(r);
                    else if (r != avoidRoom)
                        fallback.Add(r);
                }

                if (preferred.Count > 0)
                    destinationRoom = preferred[UnityEngine.Random.Range(0, preferred.Count)];
                else if (fallback.Count > 0)
                    destinationRoom = fallback[UnityEngine.Random.Range(0, fallback.Count)];
                else
                    destinationRoom = avoidRoom != null ? avoidRoom : graph.AllRooms[0];
            }

            if (destinationRoom == null)
                destinationRoom = avoidRoom;

            if (destinationRoom != null)
            {
                ItemPickup.SpawnDroppedItemInRoom(chosen.Clone(), destinationRoom);
            }

            NotifyChanged();
            OnItemDroppedToRoom?.Invoke(chosen, destinationRoom);

            string vnItem = VietnameseLocalization.GetItemDisplayName(chosen);
            string vnRoom = destinationRoom != null
                ? VietnameseLocalization.GetRoomDisplayName(destinationRoom.roomName)
                : "Dinh Thự";
            string warnMsg = $"Bạn đã đánh rơi {vnItem} tại phòng {vnRoom}! Hãy xem chấm vàng trên Minimap để nhặt lại.";
            Debug.LogWarning($"[InventoryManager] {warnMsg}");

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowBanner($"MẤT TRANG BỊ! {warnMsg}", 5.5f);
                UIManager.Instance.MinimapView?.RefreshMinimap(forceRebuild: true);
            }

            return true;
        }

        public bool ConsumeGunAmmo(int amount = 1)
        {
            // Infinite ammo rule: any owned gun can fire endlessly without depleting ammo to 0.
            if (HasGun)
            {
                OnAmmoChanged?.Invoke(gunAmmo);
                NotifyChanged();
                Debug.Log("[InventoryManager] Fired gun (Infinite Ammo).");
                return true;
            }

            Debug.LogWarning("[InventoryManager] Cannot fire: no gun in inventory!");
            return false;
        }

        public void AddGunAmmo(int amount)
        {
            if (amount > 0)
            {
                gunAmmo += amount;
                OnAmmoChanged?.Invoke(gunAmmo);
                NotifyChanged();
            }
        }

        private void NotifyChanged()
        {
            OnInventoryChanged?.Invoke();
        }

        public InventorySnapshot CreateSnapshot()
        {
            return new InventorySnapshot(items, gunAmmo);
        }

        public void RestoreSnapshot(InventorySnapshot snapshot)
        {
            items.Clear();
            if (snapshot.items != null)
            {
                foreach (var item in snapshot.items)
                {
                    items.Add(item.Clone());
                }
            }
            gunAmmo = snapshot.currentAmmo;
            NotifyChanged();
            OnAmmoChanged?.Invoke(gunAmmo);
            Debug.Log($"[InventoryManager] Restored inventory snapshot. Total items: {items.Count}, Ammo: {gunAmmo}");
        }
    }
}
