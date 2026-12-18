using UnityEngine;
using UnityEngine.InputSystem;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

namespace HauntedMansion.Events
{
    /// <summary>
    /// Attached to the themed prop inside each of the 7 Betrayal-style Event Rooms.
    /// Pulses/blinks while uncompleted, shows a subtle golden beacon above the prop,
    /// and opens the Parchment Event Letter when the player presses [E] nearby
    /// while respecting exact [E] priority rules (ItemPickup, executable WineCellarTrap,
    /// executable MirrorRoomRitual, and live combat take precedence).
    /// </summary>
    public class RoomEventInteractable : MonoBehaviour
    {
        [SerializeField] private string roomKey = "";
        [SerializeField] private float interactRadius = 2.8f;
        [SerializeField] private float blinkSpeed = 3.8f;
        [SerializeField] private Color blinkHighlightColor = new Color(1.0f, 0.88f, 0.42f, 1.0f);

        private RoomPiece parentRoomPiece;
        private RoomZone parentRoomZone;
        private SpriteRenderer targetRenderer;
        private Color baseColor = Color.white;
        private bool baseColorCached = false;
        private SpriteRenderer beaconRenderer;
        private GameObject beaconObj;
        private static Sprite sharedBeaconSprite;
        private static int lastTriggeredFrame = -1;

        public string RoomKey => string.IsNullOrWhiteSpace(roomKey)
            ? (parentRoomZone != null ? parentRoomZone.roomName : "")
            : roomKey;

        public bool IsCompleted => RoomEventManager.Instance != null && RoomEventManager.Instance.IsEventCompleted(RoomKey);
        public bool IsBlinkingActive => !IsCompleted && RoomEventCatalog.IsEventRoom(RoomKey);
        public float InteractRadius => interactRadius;
        public static int LastTriggeredFrame => lastTriggeredFrame;
        public static void ResetStaticInteractState() => lastTriggeredFrame = -1;

        public void Configure(string key, float radius = 2.8f)
        {
            roomKey = key;
            interactRadius = Mathf.Max(1.4f, radius);
            ResolveReferences();
        }

        private void Awake()
        {
            ResolveReferences();
            EnsureVisualBeacon();
        }

        private void OnEnable()
        {
            ResolveReferences();
            if (RoomEventManager.Instance != null)
            {
                RoomEventManager.Instance.OnRoomEventCompletedKey -= HandleEventCompleted;
                RoomEventManager.Instance.OnRoomEventCompletedKey += HandleEventCompleted;
            }
            UpdateVisualState(0f);
        }

        private void OnDisable()
        {
            if (RoomEventManager.Instance != null)
            {
                RoomEventManager.Instance.OnRoomEventCompletedKey -= HandleEventCompleted;
            }
            RestoreBaseVisual();
        }

        private void ResolveReferences()
        {
            if (parentRoomPiece == null)
                parentRoomPiece = GetComponentInParent<RoomPiece>();

            if (parentRoomZone == null)
            {
                if (parentRoomPiece != null) parentRoomZone = parentRoomPiece.GetRoomZone();
                if (parentRoomZone == null) parentRoomZone = GetComponentInParent<RoomZone>();
            }

            if (string.IsNullOrWhiteSpace(roomKey) && parentRoomZone != null)
                roomKey = parentRoomZone.roomName;

            if (targetRenderer == null)
            {
                targetRenderer = GetComponent<SpriteRenderer>();
                if (targetRenderer == null)
                    targetRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (targetRenderer != null && !baseColorCached)
            {
                baseColor = targetRenderer.color;
                baseColorCached = true;
            }
        }

        private void EnsureVisualBeacon()
        {
            if (!Application.isPlaying)
                return;

            if (beaconObj != null || !RoomEventCatalog.IsEventRoom(RoomKey))
                return;

            beaconObj = new GameObject("RoomEvent_PulseBeacon");
            beaconObj.transform.SetParent(transform, false);
            beaconObj.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            beaconObj.transform.localScale = new Vector3(0.55f, 0.55f, 1f);

            beaconRenderer = beaconObj.AddComponent<SpriteRenderer>();
            beaconRenderer.sprite = GetOrCreateBeaconSprite();
            Material unlitMat = PixelArtUIGenerator.GetUnlitSpriteMaterial();
            if (unlitMat != null)
                beaconRenderer.sharedMaterial = unlitMat;
            beaconRenderer.sortingLayerName = "Foreground";
            beaconRenderer.sortingOrder = 15;
            beaconRenderer.color = new Color(1.0f, 0.85f, 0.30f, 0.92f);

            // Keep beacon upright regardless of room rotation
            UprightPropVisual upright = beaconObj.AddComponent<UprightPropVisual>();
            upright.LockWorldUpright = true;
        }

        private static Sprite GetOrCreateBeaconSprite()
        {
            if (sharedBeaconSprite != null)
                return sharedBeaconSprite;

            const int size = 16;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color clear = new Color(0, 0, 0, 0);
            Color gold = new Color(1f, 0.86f, 0.28f, 1f);
            Color cream = new Color(1f, 0.97f, 0.82f, 1f);
            Color dark = new Color(0.24f, 0.12f, 0.05f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dx = Mathf.Abs(x - 7);
                    int dy = Mathf.Abs(y - 7);
                    int manhattan = dx + dy;
                    if (manhattan == 6) tex.SetPixel(x, y, dark);
                    else if (manhattan <= 5) tex.SetPixel(x, y, gold);
                    else tex.SetPixel(x, y, clear);
                }
            }

            // Crisp exclamation mark '!' in the center of the golden diamond
            for (int y = 7; y <= 11; y++)
            {
                tex.SetPixel(7, y, dark);
                tex.SetPixel(8, y, dark);
            }
            tex.SetPixel(7, 4, dark);
            tex.SetPixel(8, 4, dark);
            tex.SetPixel(7, 5, dark);
            tex.SetPixel(8, 5, dark);
            tex.SetPixel(6, 11, cream);

            tex.Apply();
            sharedBeaconSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
            return sharedBeaconSprite;
        }

        private void HandleEventCompleted(string completedNormKey)
        {
            if (VietnameseLocalization.NormalizeRoomKey(RoomKey) == completedNormKey)
            {
                RestoreBaseVisual();
            }
        }

        private void RestoreBaseVisual()
        {
            if (targetRenderer != null && baseColorCached)
            {
                // Preserve preview alpha if parent room is in preview mode
                float currentAlpha = targetRenderer.color.a;
                targetRenderer.color = new Color(baseColor.r, baseColor.g, baseColor.b, currentAlpha);
            }

            if (beaconObj != null)
            {
                beaconObj.SetActive(false);
            }
        }

        private void Update()
        {
            UpdateVisualState(Time.time);

            if (ModalInputLock.IsInputBlocked)
                return;

            if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
                return;

            TryTriggerInteraction();
        }

        private void UpdateVisualState(float time)
        {
            bool active = IsBlinkingActive;
            if (!active)
            {
                RestoreBaseVisual();
                return;
            }

            if (parentRoomPiece != null && parentRoomPiece.IsPreview)
            {
                if (beaconObj != null) beaconObj.SetActive(false);
                return;
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(time * blinkSpeed);
            if (targetRenderer != null && baseColorCached)
            {
                Color blended = Color.Lerp(baseColor, blinkHighlightColor, pulse * 0.62f);
                blended.a = targetRenderer.color.a;
                targetRenderer.color = blended;
            }

            if (beaconObj != null)
            {
                beaconObj.SetActive(true);
                beaconObj.transform.localPosition = new Vector3(0f, 1.05f + pulse * 0.18f, 0f);
                if (beaconRenderer != null)
                {
                    Color c = beaconRenderer.color;
                    c.a = Mathf.Lerp(0.55f, 1.0f, pulse);
                    beaconRenderer.color = c;
                }
            }
        }

        /// <summary>
        /// True during Ghost Haunt when this interactable IS the uncollected Library Clue objective
        /// and the player is standing right beside ClueVisual (<= 1.8m) so Ghost/Minions camping Library
        /// cannot block the player from collecting the Library Clue!
        /// </summary>
        public bool IsActiveGhostHauntClueObjective(PlayerRoomTracker player = null)
        {
            if (!IsBlinkingActive || RoomEventManager.Instance == null)
                return false;

            if (VietnameseLocalization.NormalizeRoomKey(RoomKey) != "library")
                return false;

            if (ScenarioManager.Instance == null || !ScenarioManager.Instance.HauntTriggered ||
                ScenarioManager.Instance.ActiveScenario != ScenarioType.Ghost)
                return false;

            if (MirrorRoomRitual.HasCollectedLibraryClue())
                return false;

            ResolveReferences();

            if (player == null)
                player = FindAnyObjectByType<PlayerRoomTracker>();
            if (player == null || !player.isActiveAndEnabled)
                return false;

            if (parentRoomZone != null && player.CurrentRoom != parentRoomZone)
                return false;

            if (player.TryGetComponent(out PlayerStats ps) && ps.IsDead)
                return false;

            return Vector2.Distance(player.transform.position, transform.position) <= 1.8f;
        }

        public bool TryTriggerInteraction(PlayerRoomTracker player = null) // Thử kích hoạt tương tác sự kiện hoặc nghi thức trong phòng khi nhấn nút.
        {
            if (!IsBlinkingActive) // Kiểm tra điểm tương tác có đang ở trạng thái phát sáng sẵn sàng hay không.
                return false; // Trả về false để từ chối tương tác nếu sự kiện chưa mở hoặc đã xong.

            if (Application.isPlaying && // Kiểm tra khi game đang chạy để chặn bấm trùng nhiều tương tác cùng lúc.
                (lastTriggeredFrame == Time.frameCount || // Chặn kích hoạt lại nếu điểm tương tác này vừa chạy trong cùng khung hình.
                 ItemPickup.LastCollectedFrame == Time.frameCount || // Chặn tương tác nếu người chơi vừa nhặt vật phẩm ở đúng khung hình này.
                 TrapLockingPinPickup.LastCollectedFrame == Time.frameCount || // Chặn tương tác nếu chốt bẫy Maniac vừa được nhặt trong cùng frame.
                 WineCellarTrap.LastInteractedFrame == Time.frameCount || // Chặn tương tác nếu bẫy Hầm Rượu vừa xử lý xong ở cùng frame.
                 MirrorRoomRitual.LastInteractedFrame == Time.frameCount)) // Chặn tương tác nếu nghi thức Phòng Gương vừa được kích hoạt cùng frame.
                return false; // Trả về false để tránh một lần bấm phím E kích hoạt hai sự kiện liền.

            if (ModalInputLock.IsAnyModalOpen) // Kiểm tra xem có bảng giao diện modal nào đang che trên màn hình không.
                return false; // Không cho phép kích hoạt sự kiện phòng khi người chơi đang mở popup.

            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
                return false;

            if (WineCellarTrap.IsAnyTrapDropping)
                return false;

            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            if (rpm != null && rpm.IsPlacing)
                return false;

            ResolveReferences();

            if (player == null)
                player = FindAnyObjectByType<PlayerRoomTracker>();

            if (player == null || !player.isActiveAndEnabled)
                return false;

            PlayerStats playerStats = player.GetComponent<PlayerStats>();
            if (playerStats != null && playerStats.IsDead)
                return false;

            if (parentRoomZone != null && player.CurrentRoom != parentRoomZone)
                return false;

            float dist = Vector2.Distance(player.transform.position, transform.position);
            if (dist > interactRadius)
                return false;

            // [E] Priority 1: Yield to nearby uncollected ItemPickup chests
            ItemPickup[] pickups = FindObjectsByType<ItemPickup>(FindObjectsInactive.Exclude);
            foreach (ItemPickup pickup in pickups)
            {
                if (pickup != null && !pickup.IsCollected &&
                    Vector2.Distance(player.transform.position, pickup.transform.position) <= 1.8f)
                {
                    return false;
                }
            }

            // [E] Priority 1b: Yield to nearby uncollected TrapLockingPinPickup
            TrapLockingPinPickup[] pins = FindObjectsByType<TrapLockingPinPickup>(FindObjectsInactive.Exclude);
            foreach (TrapLockingPinPickup pin in pins)
            {
                if (pin != null && pin.IsPlayerInPickupRange(player))
                    return false;
            }

            // [E] Priority 2: Yield to WineCellarTrap when trap can execute OR player is at lever during Maniac Haunt!
            WineCellarTrap wineTrap = parentRoomPiece != null
                ? parentRoomPiece.GetComponentInChildren<WineCellarTrap>(true)
                : null;
            bool isManiacHaunt = ScenarioManager.Instance != null &&
                                 ScenarioManager.Instance.HauntTriggered &&
                                 ScenarioManager.Instance.ActiveScenario == ScenarioType.Maniac;
            if (wineTrap != null && (wineTrap.CanTriggerTrapNow(player) || (isManiacHaunt && wineTrap.IsPlayerAtOrNearLever(player))))
                return false;

            // [E] Priority 3: Yield to MirrorRoomRitual when Ghost Haunt ritual claims [E]!
            MirrorRoomRitual ritual = parentRoomPiece != null
                ? parentRoomPiece.GetComponentInChildren<MirrorRoomRitual>(true)
                : null;
            if (ritual != null && ritual.ShouldClaimInteractKey(player))
                return false;

            // [E] Priority 4: Yield to live same-room combat (EXCEPT when this IS the active Ghost Haunt Library Clue objective right next to the player!)
            if (player.CurrentRoom != null && !IsActiveGhostHauntClueObjective(player))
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

            if (RoomEventManager.Instance == null)
                return false;

            if (Application.isPlaying)
                lastTriggeredFrame = Time.frameCount;

            return RoomEventManager.Instance.BeginRoomEventInteraction(RoomKey, parentRoomPiece, playerStats);
        }
    }
}
