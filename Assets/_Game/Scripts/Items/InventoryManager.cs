using System;
using System.Collections.Generic;
using UnityEngine;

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
        public int GunAmmo => gunAmmo;

        public bool HasGun => items.Exists(i => i.itemType == ItemType.Gun);
        public bool HasArmor => items.Exists(i => i.itemType == ItemType.Armor);
        public bool HasShoes => items.Exists(i => i.itemType == ItemType.Shoes);

        public int ArmorReduction
        {
            get
            {
                int best = 0;
                foreach (var item in items)
                {
                    if (item != null && item.itemType == ItemType.Armor && item.damageReduction > best)
                    {
                        best = item.damageReduction;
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

        public void AddItem(ItemData item)
        {
            if (item == null)
                return;

            items.Add(item);

            if (item.itemType == ItemType.Gun)
            {
                gunAmmo += item.ammo;
                OnAmmoChanged?.Invoke(gunAmmo);
            }

            Debug.Log($"[InventoryManager] Collected item: {item.itemName}. Total items: {items.Count}");
            NotifyChanged();
        }

        public void RemoveItem(ItemData item)
        {
            if (items.Remove(item))
            {
                NotifyChanged();
            }
        }

        public bool ConsumeGunAmmo(int amount = 1)
        {
            if (gunAmmo >= amount)
            {
                gunAmmo -= amount;
                OnAmmoChanged?.Invoke(gunAmmo);
                NotifyChanged();
                Debug.Log($"[InventoryManager] Consumed {amount} ammo. Remaining: {gunAmmo}");
                return true;
            }

            Debug.LogWarning("[InventoryManager] Out of ammo!");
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

        /// <summary>Restores the shared ammo pool without replacing items or reapplying their bonuses.</summary>
        public void RestoreAmmo(int savedAmmo)
        {
            gunAmmo = Mathf.Max(0, savedAmmo);
            OnAmmoChanged?.Invoke(gunAmmo);
            Debug.Log($"[InventoryManager] Restored ammo: {gunAmmo}. Current inventory retained ({items.Count} items).");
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
