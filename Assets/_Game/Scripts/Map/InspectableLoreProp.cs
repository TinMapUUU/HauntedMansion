using UnityEngine;
using UnityEngine.InputSystem;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

namespace HauntedMansion.Map
{
    /// <summary>
    /// Lightweight [E] inspectable environmental storytelling prop.
    /// Uses proximity distance (no extra physics colliders inside Props) and yields to primary room interactions
    /// (LibraryClue, MirrorRoomRitual, WineCellarTrap, ItemPickup, Monster combat, RoomPlacement) so [E] never conflicts.
    /// </summary>
    public class InspectableLoreProp : MonoBehaviour
    {
        [SerializeField] private string loreTitle = "INSPECT";
        [TextArea(2, 4)]
        [SerializeField] private string loreText = "";
        [SerializeField] private float interactRadius = 2.4f;
        [SerializeField] private float toastDuration = 4.5f;

        private static int lastInspectedFrame = -1;

        private RoomZone parentRoomZone;
        private MirrorRoomRitual parentRitual;
        private LibraryClue parentLibraryClue;
        private WineCellarTrap parentWineTrap;
        private HauntedMansion.Events.RoomEventInteractable parentRoomEvent;
        private bool hasBeenInspected = false;

        public string LoreTitle => loreTitle;
        public string LoreText => loreText;
        public bool HasBeenInspected => hasBeenInspected;

        public void Configure(string title, string text, float radius = 2.4f)
        {
            loreTitle = title;
            loreText = text;
            interactRadius = Mathf.Max(1.0f, radius);
        }

        private void Awake()
        {
            ResolveParentReferences();
        }

        private void ResolveParentReferences()
        {
            RoomPiece parentPiece = GetComponentInParent<RoomPiece>();
            if (parentRoomZone == null)
            {
                if (parentPiece != null) parentRoomZone = parentPiece.GetRoomZone();
                if (parentRoomZone == null) parentRoomZone = GetComponentInParent<RoomZone>();
            }
            if (parentRitual == null && parentPiece != null)
                parentRitual = parentPiece.GetComponentInChildren<MirrorRoomRitual>(true);
            if (parentLibraryClue == null && parentPiece != null)
                parentLibraryClue = parentPiece.GetComponentInChildren<LibraryClue>(true);
            if (parentWineTrap == null && parentPiece != null)
                parentWineTrap = parentPiece.GetComponentInChildren<WineCellarTrap>(true);
            if (parentRoomEvent == null)
            {
                parentRoomEvent = GetComponent<HauntedMansion.Events.RoomEventInteractable>();
                if (parentRoomEvent == null && parentPiece != null)
                    parentRoomEvent = parentPiece.GetComponentInChildren<HauntedMansion.Events.RoomEventInteractable>(true);
            }
        }

        private void Update()
        {
            if (ModalInputLock.IsInputBlocked)
                return;

            if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
                return;

            TryInspect();
        }

        public bool TryInspect(PlayerRoomTracker player = null)
        {
            if (string.IsNullOrEmpty(loreText))
                return false;

            if (Application.isPlaying && lastInspectedFrame == Time.frameCount)
                return false;

            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
                return false;

            if (WineCellarTrap.IsAnyTrapDropping)
                return false;

            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            if (rpm != null && rpm.IsPlacing)
                return false;

            ResolveParentReferences();

            if (player == null)
                player = FindAnyObjectByType<PlayerRoomTracker>();

            if (player == null || !player.isActiveAndEnabled)
                return false;

            if (parentRoomZone != null && player.CurrentRoom != parentRoomZone)
                return false;

            float dist = Vector2.Distance(player.transform.position, transform.position);
            if (dist > interactRadius)
                return false;

            // Yield to uncompleted Betrayal-style Room Event in this room when RoomEventManager is active and player is in range
            if (parentRoomEvent != null && HauntedMansion.Events.RoomEventManager.Instance != null &&
                parentRoomEvent.IsBlinkingActive &&
                Vector2.Distance(player.transform.position, parentRoomEvent.transform.position) <= parentRoomEvent.InteractRadius)
                return false;

            // Yield to MirrorRoomRitual when Ghost Haunt ritual claims [E]
            if (parentRitual != null && parentRitual.ShouldClaimInteractKey(player))
                return false;

            // Yield to LibraryClue when uncollected OR collected on this exact frame (prevents same-frame [E] overwrite)
            if (parentLibraryClue != null)
            {
                bool clueJustCollected = parentLibraryClue.LastCollectedFrame == Time.frameCount && parentLibraryClue.LastCollectedFrame >= 0;
                if (!parentLibraryClue.IsCollected || clueJustCollected)
                {
                    float clueDist = Vector2.Distance(player.transform.position, parentLibraryClue.transform.position);
                    if (clueDist <= 2.4f)
                        return false;
                }
            }

            // Yield to WineCellarTrap when trap can trigger OR player is standing at the lever
            if (parentWineTrap != null && (parentWineTrap.CanTriggerTrapNow(player) || parentWineTrap.IsPlayerAtOrNearLever(player)))
                return false;

            // Yield to nearby uncollected TrapLockingPinPickup
            TrapLockingPinPickup[] pins = FindObjectsByType<TrapLockingPinPickup>(FindObjectsInactive.Exclude);
            foreach (TrapLockingPinPickup pin in pins)
            {
                if (pin != null && pin.IsPlayerInPickupRange(player))
                    return false;
            }

            // Yield to nearby uncollected ItemPickup chests
            ItemPickup[] pickups = FindObjectsByType<ItemPickup>(FindObjectsInactive.Exclude);
            foreach (ItemPickup pickup in pickups)
            {
                if (pickup != null && !pickup.IsCollected &&
                    Vector2.Distance(player.transform.position, pickup.transform.position) <= 1.8f)
                {
                    return false;
                }
            }

            // Yield to live combat [E] when an engageable monster occupies the same room
            if (player.CurrentRoom != null)
            {
                bool hasGun = InventoryManager.Instance != null && InventoryManager.Instance.HasGun;
                MonsterStats[] monsters = FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude);
                foreach (MonsterStats m in monsters)
                {
                    if (m != null && m.Health > 0 && m.CurrentRoom == player.CurrentRoom &&
                        (m.Type == MonsterType.Ghost || hasGun))
                    {
                        return false;
                    }
                }
            }

            if (Application.isPlaying)
                lastInspectedFrame = Time.frameCount;

            hasBeenInspected = true;
            HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Clue_Found);
            Debug.Log($"[InspectableLoreProp] {loreTitle}: {loreText}");

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowLoreToast(loreTitle, loreText, toastDuration);
            }

            return true;
        }
    }
}
