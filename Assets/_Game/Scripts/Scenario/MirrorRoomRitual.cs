using UnityEngine;
using UnityEngine.InputSystem;
using HauntedMansion.Core;
using HauntedMansion.Items;
using HauntedMansion.Player;

namespace HauntedMansion.Scenario
{
    public class MirrorRoomRitual : MonoBehaviour
    {
        [Header("Ritual Requirements")]
        [SerializeField] private int requiredItemCount = 3;
        [SerializeField] private RoomZone mirrorRoom;

        public const int DefaultRequiredItems = 3;
        public bool IsRitualCompleted { get; private set; } = false;
        public int RequiredItemCount => requiredItemCount;

        public event System.Action OnRitualTriggered;

        private void Awake()
        {
            ResolveRoom();
        }

        public void Configure(RoomZone room, int requiredItems = 3)
        {
            mirrorRoom = room;
            requiredItemCount = requiredItems;
        }

        private void ResolveRoom()
        {
            if (mirrorRoom == null)
            {
                mirrorRoom = GetComponentInParent<RoomZone>() ?? GetComponentInParent<RoomPiece>()?.GetRoomZone();
                if (mirrorRoom == null)
                {
                    mirrorRoom = GetComponent<RoomZone>();
                }
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                TryPerformRitual();
            }
        }

        public bool CanPerformRitual(PlayerRoomTracker player = null, InventoryManager inventory = null)
        {
            if (IsRitualCompleted)
                return false;

            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
            {
                return false;
            }

            ResolveRoom();

            PlayerRoomTracker targetPlayer = player;
            if (targetPlayer == null)
            {
                targetPlayer = FindAnyObjectByType<PlayerRoomTracker>();
            }

            if (targetPlayer == null || mirrorRoom == null || targetPlayer.CurrentRoom != mirrorRoom)
            {
                return false;
            }

            InventoryManager targetInv = inventory != null ? inventory : InventoryManager.Instance;
            int count = targetInv != null ? targetInv.ItemCount : 0;

            return count >= requiredItemCount;
        }

        public bool TryPerformRitual(PlayerRoomTracker player = null, InventoryManager inventory = null)
        {
            if (!CanPerformRitual(player, inventory))
                return false;

            IsRitualCompleted = true;
            Debug.Log("[MirrorRoomRitual] Player completed the Mirror Room Ritual with >= 3 items! Ghost Haunt banished!");
            OnRitualTriggered?.Invoke();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.TriggerVictory("Nghi lễ trừ tà tại Phòng Gương thành công! Ba bảo vật đã phong ấn ác linh Ghost vĩnh viễn.");
            }

            return true;
        }

        public void ResetRitual()
        {
            IsRitualCompleted = false;
        }
    }
}
