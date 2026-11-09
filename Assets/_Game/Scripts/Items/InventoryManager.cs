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

        public int ArmorReduction
        {
            get
            {
                ItemData armor = items.Find(i => i.itemType == ItemType.Armor);
                return armor != null ? armor.damageReduction : 0;
            }
        }

        public int GunBonusDice
        {
            get
            {
                ItemData gun = items.Find(i => i.itemType == ItemType.Gun);
                return gun != null ? gun.bonusDice : 0;
            }
        }
        public int SpeedBonus
        {
            get
            {
                ItemData shoes = items.Find(i => i.itemType == ItemType.Shoes);
                return shoes != null ? shoes.speedBonus : 0;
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
            Debug.Log($"Gun Bonus Dice: {GunBonusDice}");
            Debug.Log($"Armor Reduction: {ArmorReduction}");
            Debug.Log($"Has Armor: {HasArmor}");
            Debug.Log($"Speed Bonus: {SpeedBonus}");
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
