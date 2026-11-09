
using UnityEngine;

namespace HauntedMansion.Items
{
    public enum ItemType
    {
        Gun,
        Armor,
        Clue,
        Medical,
        Generic,
        Shoes
    }

    [System.Serializable]
    public class ItemData
    {
        public string itemId = "item_id";
        public string itemName = "Item Name";
        public ItemType itemType = ItemType.Generic;

        [TextArea(2, 3)]
        public string description = "";

        [Header("Gun & Weapon Stats")]
        public int ammo = 3;
        public int bonusDice = 1;

        [Header("Armor Stats")]
        public int damageReduction = 1;

        [Header("Shoes Stats")]
        public int speedBonus = 1;

        public ItemData Clone()
        {
            return new ItemData
            {
                itemId = this.itemId,
                itemName = this.itemName,
                itemType = this.itemType,
                description = this.description,
                ammo = this.ammo,
                bonusDice = this.bonusDice,
                damageReduction = this.damageReduction,
                speedBonus = this.speedBonus
            };
        }
    }
}
