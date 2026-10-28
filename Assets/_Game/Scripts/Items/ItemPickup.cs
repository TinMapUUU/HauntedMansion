using UnityEngine;
using UnityEngine.InputSystem;

namespace HauntedMansion.Items
{
    [RequireComponent(typeof(Collider2D))]
    public class ItemPickup : MonoBehaviour
    {
        [SerializeField] private ItemData itemData = new ItemData();
        [SerializeField] private string promptText = "Press [E] to Pick Up";

        private bool playerInRange = false;

        public ItemData Item => itemData;

        public void Configure(ItemData data)
        {
            if (data != null)
            {
                itemData = data.Clone();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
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

        private void Update()
        {
            if (!playerInRange)
                return;

            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                Pickup();
            }
        }

        public void Pickup()
        {
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.AddItem(itemData.Clone());
            }

            Debug.Log($"[ItemPickup] Picked up: {itemData.itemName}!");
            Destroy(gameObject);
        }
    }
}
