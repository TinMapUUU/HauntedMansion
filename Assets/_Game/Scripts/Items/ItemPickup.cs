using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using HauntedMansion.Core;
using HauntedMansion.UI;

namespace HauntedMansion.Items
{
    [RequireComponent(typeof(Collider2D))]
    public class ItemPickup : MonoBehaviour
    {
        [SerializeField] private ItemData itemData = new ItemData();
        [SerializeField] private string promptText = "Nhấn [E] để Mở Rương";

        [Header("5-Frame Treasure Chest Visual (Optional)")]
        [SerializeField] private SpriteRenderer chestRenderer;
        [SerializeField] private Sprite[] chestFrames; // 5 frames from doors_lever_chest_animation.png (y=128..160)
        [SerializeField] private float openFrameDuration = 0.08f;
        [SerializeField] private Light2D chestGlowLight;

        private bool playerInRange = false;
        private bool isCollected = false;

        public ItemData Item => itemData;
        public bool IsCollected => isCollected;
        public SpriteRenderer ChestRenderer => chestRenderer;
        public Sprite[] ChestFrames => chestFrames;

        public void Configure(ItemData data)
        {
            if (data != null)
            {
                itemData = data.Clone();
            }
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
        }

        private void Awake()
        {
            if (chestRenderer != null && chestFrames != null && chestFrames.Length > 0)
            {
                chestRenderer.sprite = chestFrames[0];
            }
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

        private void Update()
        {
            if (!playerInRange || isCollected || ModalInputLock.IsInputBlocked)
                return;

            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                Pickup();
            }
        }

        public void Pickup()
        {
            if (isCollected)
                return;

            isCollected = true;
            playerInRange = false;

            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.AddItem(itemData.Clone());
            }

            string vnName = VietnameseLocalization.GetItemDisplayName(itemData);
            string vnDetail = VietnameseLocalization.GetItemDescription(itemData);
            Debug.Log($"[ItemPickup] Picked up: {itemData.itemName} ({vnName})!");
            if (UIManager.Instance != null && !string.IsNullOrEmpty(vnName))
            {
                UIManager.Instance.ShowLoreToast($"NHẶT ĐƯỢC: {vnName.ToUpperInvariant()}", vnDetail, 3.8f);
            }

            bool hasChestAnimation = chestRenderer != null && chestFrames != null && chestFrames.Length > 0;
            if (hasChestAnimation)
            {
                Collider2D col = GetComponent<Collider2D>();
                if (col != null)
                    col.enabled = false;

                // Hide the hovering item badge on the root SpriteRenderer once collected
                SpriteRenderer rootSr = GetComponent<SpriteRenderer>();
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
                    StartCoroutine(PlayChestOpenRoutine());
                }
                else
                {
                    chestRenderer.sprite = chestFrames[chestFrames.Length - 1];
                }
                return;
            }

            Destroy(gameObject);
        }

        private IEnumerator PlayChestOpenRoutine()
        {
            for (int i = 0; i < chestFrames.Length; i++)
            {
                if (chestRenderer != null && chestFrames[i] != null)
                {
                    chestRenderer.sprite = chestFrames[i];
                }
                yield return new WaitForSeconds(openFrameDuration);
            }

            if (chestGlowLight != null)
            {
                chestGlowLight.enabled = false;
            }
        }
    }
}
