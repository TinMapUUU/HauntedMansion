using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using HauntedMansion.Core;
using HauntedMansion.Events;
using HauntedMansion.Items;
using HauntedMansion.Scenario;

public class RoomPlacementManager : MonoBehaviour
{
    // =========================================================
    // CONFIGURATION & DECK
    // =========================================================

    [Header("Room Deck & Limits")]
    [Tooltip("Total rooms in the game including starting foyer (default 11: Foyer + 10 deck rooms).")]
    [SerializeField] private int maxTotalRooms = 11; // Giới hạn tổng số phòng tối đa trong dinh thự (gồm 1 sảnh và 10 phòng mở).
    [SerializeField] private RoomDefinition[] roomDeck; // Bộ bài dữ liệu các phòng dùng để bốc ngẫu nhiên khi mở cửa.

    [Header("Preview Camera Focus")] // Nhóm thông số điều chỉnh camera khi xem trước đặt phòng mới.
    [SerializeField] private float previewCameraOrthoSize = 10.0f; // Kích thước thu phóng camera (ortho size) để bao quát cả phòng preview.
    [SerializeField] private float previewCameraRoomWeight = 0.75f; // Trọng số kéo góc nhìn camera nghiêng về tâm phòng đang xem trước.

    [Header("Grid & Dimensions")] // Nhóm thông số kích thước chuẩn của lưới đặt phòng.
    [Tooltip("Distance from door threshold to room center (exact: 7.0m for 14x14 room).")] // Chú thích: khoảng cách từ ngưỡng cửa tới tâm phòng đúng bằng 7m cho ô 14x14.
    [SerializeField] private float doorSnapDistance = 7.0f; // Khoảng cách chuẩn 7m để căn tâm phòng nối khít với ngưỡng cửa.

    [Header("Dead End Walls")] // Nhóm cấu hình tài nguyên tường bít cho các cửa cụt.
    [SerializeField] private Sprite deadEndWallSprite; // Sprite tường gạch dùng để bịt kín những cánh cửa trở thành ngõ cụt.

    [Header("Item Pickups")] // Nhóm tham chiếu prefab vật phẩm sẽ sinh tự động trong phòng tương ứng.
    [SerializeField] private ItemPickup pistolPrefab; // Prefab khẩu Súng lục sẽ xuất hiện tại phòng Kho Vũ Khí (Armory).
    [SerializeField] private ItemPickup armorPrefab;
    [SerializeField] private ItemPickup shoesPrefab;

    [Header("Trap & Scenario Visuals")]
    [SerializeField] private WineCellarTrap wineCellarTrapPrefab;
    [SerializeField] private Sprite wineCellarChandelierSprite;

    // Remaining rooms in deck
    private readonly List<RoomDefinition> remainingRooms = new List<RoomDefinition>();

    // Reserved room per door (cancel preview does NOT reroll)
    private readonly Dictionary<ExplorationDoor, RoomDefinition> chosenRoomByDoor
        = new Dictionary<ExplorationDoor, RoomDefinition>();

    // Track total placed rooms (starting foyer counts as 1)
    private int placedRoomsCount = 1;

    // =========================================================
    // PLACEMENT STATE
    // =========================================================

    private RoomPiece previewRoom;
    private RoomDefinition activeRoomDefinition;
    private DoorDirection entranceDirection;
    private ExplorationDoor activeDoor;
    private bool isPlacing = false;
    private bool isLockdownTriggered = false;
    private bool isLockdownInProgress = false;

    public int PlacedRoomsCount => placedRoomsCount;
    public int MaxTotalRooms => maxTotalRooms;
    public bool IsPlacing => isPlacing;
    public bool IsLockdown => isLockdownTriggered;
    public Sprite DeadEndWallSprite => deadEndWallSprite;
    public IReadOnlyList<RoomDefinition> RemainingRooms => remainingRooms;

    public void ForceInitializeDeck() => InitializeWeightedRoomDeck();

    public event Action<RoomDefinition, RoomPiece> OnRoomPlaced;
    public event Action OnMansionLockdown;

    // =========================================================
    // INITIALIZATION
    // =========================================================

    private void Awake()
    {
        InitializeWeightedRoomDeck();
    }

    /// <summary>
    /// Initializes and weights the room deck.
    /// Guarantees that Gun/Item and Event rooms appear within the first 6-8 rooms!
    /// </summary>
    private void InitializeWeightedRoomDeck()
    {
        remainingRooms.Clear();
        chosenRoomByDoor.Clear();
        placedRoomsCount = 1; // Starting foyer = room 1
        isLockdownTriggered = false;

        // Separate cards by category
        List<RoomDefinition> itemRooms = new List<RoomDefinition>();
        List<RoomDefinition> eventRooms = new List<RoomDefinition>();
        List<RoomDefinition> normalRooms = new List<RoomDefinition>();

        RoomPiece fallbackPrefab = null;

        if (roomDeck != null)
        {
            foreach (var room in roomDeck)
            {
                if (room == null || room.prefab == null)
                    continue;

                if (fallbackPrefab == null)
                    fallbackPrefab = room.prefab;

                switch (room.roomType)
                {
                    case RoomType.Item:
                        itemRooms.Add(room);
                        break;
                    case RoomType.Event:
                        eventRooms.Add(room);
                        break;
                    default:
                        normalRooms.Add(room);
                        break;
                }
            }
        }

        // If deck is missing canonical rooms, complement so we always have:
        // 3 Item rooms (1 Gun room, 1 Armor room, 1 Medkit room)
        // 3 Event rooms (1 Wine Cellar for Maniac, 2 Ghost event rooms)
        // 3 Normal rooms (1 Library, 2 other rooms)
        EnsureCanonicalDeckPools(itemRooms, eventRooms, normalRooms, fallbackPrefab);

        // Xáo trộn ngẫu nhiên từng nhóm phòng riêng biệt trước khi ghép bộ bài.
        ShuffleList(itemRooms); // Xáo trộn ngẫu nhiên thứ tự danh sách phòng chứa vật phẩm trang bị.
        ShuffleList(eventRooms); // Xáo trộn thứ tự các phòng chứa sự kiện ngẫu nhiên.
        ShuffleList(normalRooms); // Xáo trộn thứ tự các phòng hành lang hoặc phòng thường.

        // Đảm bảo trong 6-8 phòng đầu, người chơi sớm gặp phòng súng, đồ và sự kiện.
        // Mục tiêu bộ bài 9 phòng gồm 3 phòng Đồ, 3 phòng Sự kiện và 3 phòng Thường.
        // Lượt đầu từ ô 0 đến 4 gồm 1 Đồ ưu tiên Súng, 2 Sự kiện, 2 Thường.
        // Lượt thứ hai chứa các phòng Đồ, Sự kiện và phòng Thường còn lại.
        List<RoomDefinition> weightedDeck = new List<RoomDefinition>(); // Tạo danh sách bộ bài phòng có trọng số để chia theo từng giai đoạn.

        // Bước 1: Ưu tiên đưa phòng chứa Súng vào nhóm rút sớm.
        RoomDefinition gunRoom = itemRooms.Find(r => r.isGunRoom); // Tìm phòng được đánh dấu là phòng chứa Súng trong nhóm phòng vật phẩm.
        if (gunRoom != null) // Kiểm tra xem danh sách có tìm thấy phòng chứa Súng hợp lệ không.
        {
            weightedDeck.Add(gunRoom); // Thêm phòng Súng vào vị trí ưu tiên đầu tiên của bộ bài trọng số.
            itemRooms.Remove(gunRoom);
        }
        else if (itemRooms.Count > 0)
        {
            weightedDeck.Add(itemRooms[0]);
            itemRooms.RemoveAt(0);
        }

        // 2. Add 2 Event rooms early so Haunt (requires 2 Event rooms) can trigger within 6-8 rooms
        if (eventRooms.Count > 0)
        {
            weightedDeck.Add(eventRooms[0]);
            eventRooms.RemoveAt(0);
        }
        if (eventRooms.Count > 0)
        {
            weightedDeck.Add(eventRooms[0]);
            eventRooms.RemoveAt(0);
        }

        // 3. Add 2 Normal rooms early
        if (normalRooms.Count > 0)
        {
            weightedDeck.Add(normalRooms[0]);
            normalRooms.RemoveAt(0);
        }
        if (normalRooms.Count > 0)
        {
            weightedDeck.Add(normalRooms[0]);
            normalRooms.RemoveAt(0);
        }

        // Shuffle the early batch
        ShuffleList(weightedDeck);

        // Add remaining cards to pool
        List<RoomDefinition> remainingPool = new List<RoomDefinition>();
        remainingPool.AddRange(itemRooms);
        remainingPool.AddRange(eventRooms);
        remainingPool.AddRange(normalRooms);
        ShuffleList(remainingPool);

        weightedDeck.AddRange(remainingPool);

        remainingRooms.AddRange(weightedDeck);

        Debug.Log($"[RoomPlacementManager] Weighted Deck initialized with {remainingRooms.Count} rooms. Early batch guarantees gun and haunt event rooms.");
    }

    private RoomPiece ResolveCanonicalRoomPrefab(string roomName, RoomPiece fallback)
    {
#if UNITY_EDITOR
        if (!string.IsNullOrEmpty(roomName))
        {
            string sanitized = roomName.Replace(" ", "");
            if (sanitized == "Vault") sanitized = "Attic";
            if (sanitized == "RitualChamber") sanitized = "MirrorRoom";
            string path = $"Assets/_Game/Prefabs/Rooms/Room_{sanitized}.prefab";
            RoomPiece found = UnityEditor.AssetDatabase.LoadAssetAtPath<RoomPiece>(path);
            if (found != null)
                return found;
        }
#endif
        return fallback;
    }

    private void EnsureCanonicalDeckPools(
        List<RoomDefinition> itemRooms,
        List<RoomDefinition> eventRooms,
        List<RoomDefinition> normalRooms,
        RoomPiece fallbackPrefab)
    {
        // 1. Ensure at least 3 Item rooms (Armory [Gun], Attic [Armor], Laboratory [Shoes])
        bool hasGun = itemRooms.Exists(r => r.isGunRoom);
        if (!hasGun)
        {
            itemRooms.Insert(0, new RoomDefinition
            {
                roomName = "Armory",
                prefab = ResolveCanonicalRoomPrefab("Armory", fallbackPrefab),
                roomType = RoomType.Item,
                isGunRoom = true,
                description = "Ánh lửa lò than phản chiếu trên thanh kiếm gỉ và tủ súng cổ cất giữ khẩu súng lục bạc."
            });
        }

        while (itemRooms.Count < 3)
        {
            int index = itemRooms.Count + 1;
            string name = index == 2 ? "Attic" : "Laboratory";
            itemRooms.Add(new RoomDefinition
            {
                roomName = name,
                prefab = ResolveCanonicalRoomPrefab(name, fallbackPrefab),
                roomType = RoomType.Item,
                isGunRoom = false,
                description = index == 2
                    ? "Dưới những xà gỗ mục và hòm đồ bỏ quên có giấu một chiếc áo giáp chống đạn gia cố."
                    : "Bình chưng cất sủi bọt xanh bên cạnh tinh thể tím — nhà giả kim đã bỏ lại đôi giày da nhẹ."
            });
        }

        // 2. Ensure at least 3 Event rooms (Wine Cellar [Maniac], Crypt [Ghost], Mirror Room [Ghost])
        bool hasWineCellar = eventRooms.Exists(r => r.isWineCellar || r.roomName.ToLower().Contains("wine"));
        if (!hasWineCellar)
        {
            eventRooms.Add(new RoomDefinition
            {
                roomName = "Wine Cellar",
                prefab = ResolveCanonicalRoomPrefab("WineCellar", fallbackPrefab),
                roomType = RoomType.Event,
                scenarioAffinity = ScenarioType.Maniac,
                isWineCellar = true,
                description = "Những thùng rượu ẩm mốc bốc mùi rượu chua dưới chiếc đèn chùm sắt khổng lồ treo bằng sợi cáp sờn."
            });
        }

        while (eventRooms.Count < 3)
        {
            int index = eventRooms.Count + 1;
            string name = index == 2 ? "Crypt" : "Mirror Room";
            string prefabKey = index == 2 ? "Crypt" : "MirrorRoom";
            eventRooms.Add(new RoomDefinition
            {
                roomName = name,
                prefab = ResolveCanonicalRoomPrefab(prefabKey, fallbackPrefab),
                roomType = RoomType.Event,
                scenarioAffinity = ScenarioType.Ghost,
                isWineCellar = false,
                description = index == 2
                    ? "Ánh đuốc chập chờn soi rọi những bia mộ cổ và chiếc quan tài đá bị cào xước từ bên trong."
                    : "Những tấm gương hư không phản chiếu bầu trời sao quanh tượng Lich cổ — mang 3 vật phẩm tới đây để mở khe phong ấn."
            });
        }

        // 3. Ensure at least 4 Normal rooms (Library, Study, Kitchen, Conservatory) -> 10 deck rooms + Foyer = 11 total rooms
        bool hasLibrary = normalRooms.Exists(r => r.isLibrary || r.roomName.ToLower().Contains("library"));
        if (!hasLibrary)
        {
            normalRooms.Add(new RoomDefinition
            {
                roomName = "Library",
                prefab = ResolveCanonicalRoomPrefab("Library", fallbackPrefab),
                roomType = RoomType.Normal,
                isLibrary = true,
                description = "Ánh trăng lạnh rọi qua những giá sách cao vút nơi hồn ma vị quản thư vẫn lật giở các trang cổ thư cấm."
            });
        }

        string[] canonicalNormalNames = new[] { "Study", "Kitchen", "Conservatory" };
        string[] canonicalNormalDescs = new[]
        {
            "Những sợi chỉ đỏ nối ảnh các điều tra viên mất tích trên bảng ghim bên cạnh chiếc két sắt khóa kín.",
            "Than hồng vẫn cháy rực trong bếp gang dù bữa tiệc nửa đêm đã bị bỏ dở trong hỗn loạn.",
            "Những tấm kính vỡ để mưa bão nuôi lớn bụi gai đen và hoa đỏ độc quanh đài phun nước phủ rêu."
        };
        for (int i = 0; i < canonicalNormalNames.Length && normalRooms.Count < 4; i++)
        {
            string candidate = canonicalNormalNames[i];
            if (!normalRooms.Exists(r => r.roomName.Equals(candidate, StringComparison.OrdinalIgnoreCase)))
            {
                normalRooms.Add(new RoomDefinition
                {
                    roomName = candidate,
                    prefab = ResolveCanonicalRoomPrefab(candidate, fallbackPrefab),
                    roomType = RoomType.Normal,
                    description = canonicalNormalDescs[i]
                });
            }
        }
    }

    private void ShuffleList<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int rnd = UnityEngine.Random.Range(0, i + 1);
            T temp = list[i];
            list[i] = list[rnd];
            list[rnd] = temp;
        }
    }

    // =========================================================
    // UPDATE LOOP
    // =========================================================

    private void Update()
    {
        if (!isPlacing || previewRoom == null || ModalInputLock.IsInputBlocked)
            return;

        if (Keyboard.current == null)
            return;

        // R = Rotate 90 degrees clockwise
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            previewRoom.Rotate90Clockwise();
            SnapPreviewToDoor();
            UpdatePreviewVisualFeedback();
            HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Room_Rotate);
            Debug.Log(IsRotationValid() ? "VALID - Door connects properly" : "INVALID - Rotate again (R)");
        }

        // Enter = Confirm placement
        if (Keyboard.current.enterKey.wasPressedThisFrame)
        {
            TryPlaceRoom();
        }

        // Escape = Cancel placement
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ModalInputLock.MarkEscapeConsumedThisFrame();
            CancelPlacement();
        }
    }

    // =========================================================
    // BEGIN PLACEMENT
    // =========================================================

    public void BeginPlacement(ExplorationDoor door) // Hàm bắt đầu chế độ xem trước và đặt phòng mới từ cánh cửa đang chọn
    {
        if (isPlacing) // Kiểm tra hệ thống có đang trong quá trình đặt một phòng khác hay không
            return; // Dừng lại để tránh mở chồng hai phiên đặt phòng cùng lúc

        if (door.IsExplored) // Kiểm tra cánh cửa này đã được mở và nối phòng từ trước chưa
            return; // Thoát hàm vì cửa đã khám phá rồi, không thể đặt thêm phòng

        if (placedRoomsCount >= maxTotalRooms) // Kiểm tra tổng số phòng đã đặt có đạt giới hạn tối đa (11 phòng) chưa
        {
            Debug.LogWarning("[RoomPlacementManager] Mansion capacity reached! Cannot place more rooms."); // Cảnh báo trên Console rằng dinh thự đã đủ phòng, không thể mở thêm
            TriggerMansionLockdown(); // Kích hoạt phong tỏa dinh thự khi bản đồ đạt giới hạn sức chứa
            return; // Kết thúc hàm ngay, không tạo bản xem trước phòng mới nữa
        }

        activeDoor = door;
        entranceDirection = door.Direction;

        RoomDefinition selectedRoom = GetRoomForDoor(door);
        if (selectedRoom == null || selectedRoom.prefab == null)
        {
            Debug.LogError("[RoomPlacementManager] No valid room available in deck!");
            activeDoor = null;
            return;
        }

        activeRoomDefinition = selectedRoom;

        // Spawn preview
        previewRoom = Instantiate(selectedRoom.prefab, Vector3.zero, Quaternion.identity);
        previewRoom.gameObject.name = selectedRoom.roomName + "_Preview";

        SnapPreviewToDoor();

        // Enable preview transparency & disable colliders
        previewRoom.SetPreview(true);
        UpdatePreviewVisualFeedback();

        isPlacing = true;
        HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Door_CreakOpen);

        // Lock player WASD movement while previewing room
        PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (playerMovement != null)
        {
            playerMovement.SetMovementLocked(true);
        }

        Debug.Log($"[RoomPlacementManager] Previewing '{selectedRoom.roomName}' at door facing {entranceDirection}. Snap distance={doorSnapDistance}m.");
    }

    private void UpdatePreviewVisualFeedback()
    {
        if (previewRoom == null)
            return;

        Physics2D.SyncTransforms();
        bool valid = IsPlacementValid();
        previewRoom.SetPreviewValidityTint(valid);

        CameraFollow cam = FindAnyObjectByType<CameraFollow>();
        if (cam != null)
        {
            cam.SetPreviewFocus(previewRoom.GetVisualCenter(), previewCameraOrthoSize, previewCameraRoomWeight);
        }
    }

    private void ClearPreviewCameraFocus()
    {
        CameraFollow cam = FindAnyObjectByType<CameraFollow>();
        if (cam != null)
        {
            cam.ClearPreviewFocus();
        }
    }

    private void SnapPreviewToDoor() // Hàm hít khớp phòng xem trước sao cho cửa đối diện nối liền cửa đang mở.
    {
        DoorMarker matchingDoor = previewRoom.GetDoorFacing(Opposite(entranceDirection)); // Tìm cửa trên phòng preview quay ngược hướng với cửa vừa mở.
        if (matchingDoor != null) // Kiểm tra nếu phòng xem trước có cửa khớp hướng để nối trực tiếp.
        {
            previewRoom.transform.position += activeDoor.transform.position - matchingDoor.transform.position; // Dịch chuyển phòng preview để hai điểm cửa trùng khít nhau hoàn toàn.
            return; // Kết thúc hàm ngay sau khi ghép khớp hai cửa thành công.
        }

        Vector3 targetCenter = activeDoor.transform.position + (Vector3)(DirectionToVector(entranceDirection) * doorSnapDistance); // Dự phòng: tính tọa độ tâm phòng cách cửa một đoạn doorSnapDistance (7m).
        previewRoom.transform.position += targetCenter - previewRoom.GetVisualCenter(); // Dịch tâm hiển thị của phòng preview trùng với tọa độ tâm lưới chuẩn.
    }

    public RoomDefinition GetRoomForDoor(ExplorationDoor door) // Hàm tra cứu mẫu phòng đã được bốc sẵn cho một cánh cửa.
    {
        if (door == null)
            return null;

        if (chosenRoomByDoor.TryGetValue(door, out RoomDefinition chosen))
        {
            return chosen;
        }

        if (remainingRooms.Count == 0)
        {
            Debug.Log("[RoomPlacementManager] Room Deck is completely empty.");
            return null;
        }

        RoomDefinition newRoom = remainingRooms[0];
        remainingRooms.RemoveAt(0);

        chosenRoomByDoor.Add(door, newRoom);
        return newRoom;
    }

    private void ReleaseReservedRoom(ExplorationDoor door)
    {
        if (door == null)
            return;

        if (chosenRoomByDoor.TryGetValue(door, out RoomDefinition unplaced))
        {
            chosenRoomByDoor.Remove(door);
            if (unplaced != null && !remainingRooms.Contains(unplaced))
            {
                remainingRooms.Add(unplaced);
            }
        }
    }

    // =========================================================
    // CONFIRM PLACEMENT
    // =========================================================

    private void TryPlaceRoom()
    {
        if (!IsPlacementValid())
        {
            HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Room_Invalid);
            Debug.LogWarning("[RoomPlacementManager] Cannot place room: door alignment invalid or overlapping an existing room!");
            return;
        }

        // Convert preview to real room
        previewRoom.SetPreview(false);
        Physics2D.SyncTransforms();

        if (activeRoomDefinition != null)
        {
            previewRoom.gameObject.name = activeRoomDefinition.roomName;

            RoomZone roomZone = previewRoom.GetComponentInChildren<RoomZone>();
            if (roomZone != null)
            {
                roomZone.roomName = activeRoomDefinition.roomName;
                roomZone.roomType = activeRoomDefinition.roomType;
            }

            SetupRoomInteractions(previewRoom, activeRoomDefinition);
        }

        DoorDirection connectingSide = Opposite(activeDoor.Direction);

        // Setup exploration doors on the newly placed room
        previewRoom.SetupExplorationDoors(this, connectingSide);

        // Mark the active connecting door as explored
        activeDoor.MarkExplored();
        chosenRoomByDoor.Remove(activeDoor);

        // Connect rooms in MansionGraph
        RoomZone newRoomZone = previewRoom.GetComponentInChildren<RoomZone>();
        RoomZone previousRoomZone = activeDoor.GetComponentInParent<RoomPiece>()?.GetComponentInChildren<RoomZone>();
        if (previousRoomZone == null)
        {
            // If door was in starting sảnh
            previousRoomZone = FindAnyObjectByType<PlayerRoomTracker>()?.CurrentRoom;
        }

        if (MansionGraph.Instance != null && newRoomZone != null)
        {
            MansionGraph.Instance.RegisterRoom(newRoomZone);
            if (previousRoomZone != null)
            {
                MansionGraph.Instance.AddConnection(previousRoomZone, newRoomZone);
            }
        }

        // Increment placed room counter
        placedRoomsCount++;
        Debug.Log($"[RoomPlacementManager] Room placed: '{previewRoom.name}'. Total rooms placed: {placedRoomsCount}/{maxTotalRooms}");

        // SYNC TRANSFORMS BEFORE COLLIDER QUERIES
        Physics2D.SyncTransforms();

        // RESOLVE DEAD-END DOORS BIDIRECTIONALLY
        ResolveDeadEndDoorsBidirectional(previewRoom);

        // CHECK MANSION LOCKDOWN (11th room placed)
        if (placedRoomsCount >= maxTotalRooms)
        {
            TriggerMansionLockdown();

            // Guarantee Haunt triggers when final room (11/11) is placed if Haunt has not started yet!
            // Pass the player's actual room (previousRoomZone) so Boss spawns furthest from the player.
            if (ScenarioManager.Instance != null && !ScenarioManager.Instance.HauntTriggered)
            {
                ScenarioManager.Instance.EnsureHauntTriggeredOnFinalRoom(previousRoomZone != null ? previousRoomZone : newRoomZone);
            }
        }

        // Replenish exploration turn speed points so exploration continues smoothly
        PlayerRoomTracker playerTracker = FindAnyObjectByType<PlayerRoomTracker>();
        if (playerTracker != null && (GameManager.Instance == null || GameManager.Instance.CurrentPhase == GamePhase.Exploration))
        {
            playerTracker.StartNewTurn();
        }

        ClearPreviewCameraFocus();

        RoomDefinition placedDef = activeRoomDefinition;
        RoomPiece placedPiece = previewRoom;

        // Cleanup placement state BEFORE syncing movement lock so ModalInputLock sees IsPlacing == false
        // while still keeping PlayerMovement locked if Haunt auto-opened Quest Book on room 11/11!
        previewRoom = null;
        activeRoomDefinition = null;
        activeDoor = null;
        isPlacing = false;

        ModalInputLock.SyncPlayerMovementLock();

        OnRoomPlaced?.Invoke(placedDef, placedPiece);
    }

    public void SetupRoomInteractions(RoomPiece placedPiece, RoomDefinition def)
    {
        if (placedPiece == null || def == null)
            return;

        RoomZone zone = placedPiece.GetRoomZone();
        Vector2 center = zone != null ? zone.GetCenterPosition() : (Vector2)placedPiece.transform.position;

        // 1. ITEM ROOM: Spawn ItemPickup if room type is Item
        if (def.roomType == RoomType.Item)
        {
            ResolveEditorFallbackItemPrefabs();
            string lowerName = def.roomName.ToLowerInvariant();
            ItemPickup chosenPrefab = null;
            ItemData fallbackItem = new ItemData();
            string fallbackSpritePath = null;
            Color fallbackTint = Color.white;

            if (def.isGunRoom || lowerName.Contains("gun") || lowerName.Contains("armory"))
            {
                chosenPrefab = pistolPrefab;
                fallbackItem.itemId = "revolver_" + Guid.NewGuid().ToString().Substring(0, 5);
                fallbackItem.itemName = "Pistol";
                fallbackItem.itemType = ItemType.Gun;
                fallbackItem.ammo = 4;
                fallbackItem.bonusDice = 2;
                fallbackItem.description = "A reliable revolver. Adds +2 bonus dice to combat duels.";
                fallbackSpritePath = "Assets/_Game/Art/Props/Item_Gun.png";
            }
            else if (lowerName.Contains("vault") || lowerName.Contains("armor") || lowerName.Contains("attic"))
            {
                chosenPrefab = armorPrefab;
                fallbackItem.itemId = "armor_" + Guid.NewGuid().ToString().Substring(0, 5);
                fallbackItem.itemName = "Armor";
                fallbackItem.itemType = ItemType.Armor;
                fallbackItem.damageReduction = 1;
                fallbackItem.description = "Heavy Kevlar-weave vest. Reduces monster duel damage by 1.";
                fallbackSpritePath = "Assets/_Game/Art/Props/Item_Armor.png";
            }
            else if (lowerName.Contains("medical") || lowerName.Contains("medkit"))
            {
                fallbackItem.itemId = "medical_" + Guid.NewGuid().ToString().Substring(0, 5);
                fallbackItem.itemName = "First Aid Kit";
                fallbackItem.itemType = ItemType.Medical;
                fallbackItem.description = "Emergency medical supplies to treat wounds.";
                fallbackTint = new Color(0.3f, 1f, 0.4f);
            }
            else
            {
                chosenPrefab = shoesPrefab;
                fallbackItem.itemId = "shoes_" + Guid.NewGuid().ToString().Substring(0, 5);
                fallbackItem.itemName = "Leather Shoes";
                fallbackItem.itemType = ItemType.Shoes;
                fallbackItem.speedBonus = 1;
                fallbackItem.description = "Sturdy boots. Grants +1 Speed movement.";
                fallbackSpritePath = "Assets/_Game/Art/Props/Item_Boot.png";
            }

            if (chosenPrefab != null)
            {
                ItemPickup spawnedPickup = Instantiate(chosenPrefab, center, Quaternion.identity, placedPiece.transform);
                spawnedPickup.name = "ItemPickup_" + def.roomName;
                SpriteRenderer spawnedSr = spawnedPickup.GetComponent<SpriteRenderer>();
                if (spawnedSr != null)
                {
                    spawnedSr.sortingLayerName = "Props";
                    if (spawnedSr.sortingOrder < 2)
                        spawnedSr.sortingOrder = 2;
                }
                Debug.Log($"[RoomPlacementManager] Spawned {spawnedPickup.Item.itemName} prefab in {def.roomName} at {center}");
            }
            else
            {
                GameObject pickupObj = new GameObject("ItemPickup_" + def.roomName);
                pickupObj.transform.SetParent(placedPiece.transform);
                pickupObj.transform.position = center;

                BoxCollider2D col = pickupObj.AddComponent<BoxCollider2D>();
                col.size = new Vector2(0.9f, 0.9f);
                col.isTrigger = true;

                SpriteRenderer sr = pickupObj.AddComponent<SpriteRenderer>();
                sr.sprite = LoadEditorItemSprite(fallbackSpritePath) ?? CreateItemIconSprite();
                sr.color = sr.sprite != null && fallbackSpritePath != null ? Color.white : fallbackTint;
                sr.sortingLayerName = "Props";
                sr.sortingOrder = 2;

                ItemPickup pickup = pickupObj.AddComponent<ItemPickup>();
                pickup.Configure(fallbackItem);
                Debug.Log($"[RoomPlacementManager] Spawned {fallbackItem.itemName} in {def.roomName} at {center}");
            }
        }

        // 2. EVENT ROOM: Add EventTrigger
        if (def.roomType == RoomType.Event)
        {
            GameObject triggerHost = zone != null ? zone.gameObject : placedPiece.gameObject;
            EventTrigger trigger = triggerHost.GetComponent<EventTrigger>();
            if (trigger == null)
            {
                trigger = triggerHost.AddComponent<EventTrigger>();
            }
            trigger.Configure(def.scenarioAffinity, zone);

            // Special: Wine Cellar Trap
            if (def.isWineCellar || def.roomName.ToLowerInvariant().Contains("wine"))
            {
                WineCellarTrap existingTrap = placedPiece.GetComponentInChildren<WineCellarTrap>(true);
                Sprite chandelierSprite = ResolveWineCellarChandelierSprite();
                if (existingTrap == null)
                {
                    if (wineCellarTrapPrefab != null)
                    {
                        WineCellarTrap spawnedTrap = Instantiate(
                            wineCellarTrapPrefab,
                            center,
                            Quaternion.identity,
                            placedPiece.transform);
                        spawnedTrap.name = "Trap_Chandelier";
                        spawnedTrap.Configure(zone, chandelierSprite);
                        Debug.Log($"[RoomPlacementManager] Trap_Chandelier prefab attached to {def.roomName}");
                    }
                    else
                    {
                        WineCellarTrap addedTrap = triggerHost.AddComponent<WineCellarTrap>();
                        addedTrap.Configure(zone, chandelierSprite);
                        Debug.Log($"[RoomPlacementManager] WineCellarTrap attached to {def.roomName}");
                    }
                }
                else
                {
                    existingTrap.Configure(zone, chandelierSprite);
                }
            }
        }

        // 3. LIBRARY: Add LibraryClue
        if (def.isLibrary || def.roomName.ToLowerInvariant().Contains("library"))
        {
            GameObject libHost = zone != null ? zone.gameObject : placedPiece.gameObject;
            if (placedPiece.GetComponentInChildren<LibraryClue>() == null)
            {
                libHost.AddComponent<LibraryClue>();
                Debug.Log($"[RoomPlacementManager] LibraryClue attached to {def.roomName}");
            }
        }

        // 4. BETRAYAL-STYLE 7 ROOM EVENTS: Ensure RoomEventInteractable is attached to themed prop
        if (RoomEventCatalog.TryGetEvent(def.roomName, out RoomEventDefinition evtDef))
        {
            RoomEventInteractable existingEvt = placedPiece.GetComponentInChildren<RoomEventInteractable>(true);
            if (existingEvt == null)
            {
                Transform targetProp = FindRoomEventPropTransform(placedPiece.transform, evtDef.targetPropName);
                GameObject host = targetProp != null ? targetProp.gameObject : (zone != null ? zone.gameObject : placedPiece.gameObject);
                RoomEventInteractable evtComp = host.AddComponent<RoomEventInteractable>();
                evtComp.Configure(evtDef.roomKey, 2.8f);
                Debug.Log($"[RoomPlacementManager] Attached RoomEventInteractable ({evtDef.roomKey}) to {host.name}");
            }
            else
            {
                existingEvt.Configure(evtDef.roomKey, 2.8f);
            }
        }
    }

    private static Transform FindRoomEventPropTransform(Transform roomRoot, string propName)
    {
        if (roomRoot == null || string.IsNullOrEmpty(propName))
            return null;

        foreach (Transform t in roomRoot.GetComponentsInChildren<Transform>(true))
        {
            if (t != null && t.name.IndexOf(propName, StringComparison.OrdinalIgnoreCase) >= 0)
                return t;
        }
        return null;
    }

    private Sprite ResolveWineCellarChandelierSprite()
    {
        if (wineCellarChandelierSprite != null)
            return wineCellarChandelierSprite;

#if UNITY_EDITOR
        wineCellarChandelierSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
            "Assets/_Game/Art/Props/Trap_Chandelier_Hanging.png");
#endif
        return wineCellarChandelierSprite;
    }

    private void ResolveEditorFallbackItemPrefabs()
    {
#if UNITY_EDITOR
        if (pistolPrefab == null)
            pistolPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemPickup>("Assets/_Game/Prefabs/Items/Pistol.prefab");
        if (armorPrefab == null)
            armorPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemPickup>("Assets/_Game/Prefabs/Items/Armor.prefab");
        if (shoesPrefab == null)
            shoesPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemPickup>("Assets/_Game/Prefabs/Items/LeatherShoes.prefab");
#endif
    }

    private static Sprite LoadEditorItemSprite(string assetPath)
    {
#if UNITY_EDITOR
        if (!string.IsNullOrEmpty(assetPath))
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
#endif
        return null;
    }

    private Sprite CreateItemIconSprite()
    {
        Texture2D tex = new Texture2D(16, 16);
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                int dx = Mathf.Abs(x - 7);
                int dy = Mathf.Abs(y - 7);
                tex.SetPixel(x, y, (dx + dy <= 6) ? Color.white : Color.clear);
            }
        }
        tex.filterMode = FilterMode.Point;
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
    }

    // =========================================================
    // DEAD-END DOORS BIDIRECTIONAL RESOLUTION
    // =========================================================

    /// <summary>
    /// Checks all doors on the newly placed room and surrounding rooms.
    /// When a door faces an adjacent room's solid wall (no matching door), converts it to a solid wall ("Mảng tường gạch phẳng lì").
    /// </summary>
    public void ResolveDeadEndDoorsBidirectional(RoomPiece placedPiece)
    {
        if (placedPiece == null)
            return;

        Physics2D.SyncTransforms();

        ExplorationDoor[] doorsOnNewPiece = placedPiece.GetExplorationDoors();
        RoomZone newZone = placedPiece.GetRoomZone();

        // 1. Check newly placed piece's doors
        foreach (var door in doorsOnNewPiece)
        {
            if (door.IsExplored)
                continue;

            Vector2 dirVec = DirectionToVector(door.Direction);
            Vector2 probePoint = (Vector2)door.transform.position + dirVec * 1.5f;

            Collider2D[] hits = Physics2D.OverlapPointAll(probePoint);
            RoomZone adjacentZone = null;
            foreach (var hit in hits)
            {
                RoomZone z = hit.GetComponentInParent<RoomZone>();
                if (z != null && z != newZone)
                {
                    adjacentZone = z;
                    break;
                }
            }

            if (adjacentZone != null)
            {
                // Adjacent room exists! Check if it has a matching door within threshold
                ExplorationDoor matchingDoor = FindMatchingOppositeDoor(door);
                if (matchingDoor != null)
                {
                    // They connect!
                    ReleaseReservedRoom(door);
                    ReleaseReservedRoom(matchingDoor);
                    door.MarkExplored();
                    matchingDoor.MarkExplored();
                    if (MansionGraph.Instance != null && newZone != null)
                    {
                        MansionGraph.Instance.AddConnection(newZone, adjacentZone);
                    }
                }
                else
                {
                    // Facing solid wall of adjacent room -> DEAD END!
                    Debug.Log($"[RoomPlacementManager] Dead-end detected: Door '{door.name}' faces solid wall of '{adjacentZone.roomName}'. Sealing into solid wall.");
                    ReleaseReservedRoom(door);
                    door.SealAsDeadEnd();
                    if (!isLockdownInProgress)
                        HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Wall_Seal);
                }
            }
        }

        // 2. Check all other existing doors in the mansion that might now face the newly placed piece's walls
        ExplorationDoor[] allDoors = FindObjectsByType<ExplorationDoor>();
        foreach (var door in allDoors)
        {
            if (door.IsExplored || door.transform.IsChildOf(placedPiece.transform))
                continue;

            Vector2 dirVec = DirectionToVector(door.Direction);
            Vector2 probePoint = (Vector2)door.transform.position + dirVec * 1.5f;

            if (newZone != null && newZone.ContainsPoint(probePoint))
            {
                // This existing door faces the new room! Check if the new room has a matching door facing it
                ExplorationDoor matchingOnNew = FindMatchingOppositeDoor(door);
                if (matchingOnNew != null)
                {
                    ReleaseReservedRoom(door);
                    ReleaseReservedRoom(matchingOnNew);
                    door.MarkExplored();
                    matchingOnNew.MarkExplored();
                    RoomZone otherZone = door.GetComponentInParent<RoomPiece>()?.GetRoomZone();
                    if (MansionGraph.Instance != null && otherZone != null && newZone != null)
                    {
                        MansionGraph.Instance.AddConnection(otherZone, newZone);
                    }
                }
                else
                {
                    // Existing door faces solid perimeter wall of the new room -> DEAD END!
                    Debug.Log($"[RoomPlacementManager] Dead-end detected: Existing door '{door.name}' faces solid wall of new room '{newZone.roomName}'. Sealing into solid wall.");
                    ReleaseReservedRoom(door);
                    door.SealAsDeadEnd();
                    if (!isLockdownInProgress)
                        HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Wall_Seal);
                }
            }
        }
    }

    private ExplorationDoor FindMatchingOppositeDoor(ExplorationDoor door)
    {
        Vector2 dirVec = DirectionToVector(door.Direction);
        Vector2 targetDoorPos = (Vector2)door.transform.position + dirVec * 0.8f;

        Collider2D[] nearby = Physics2D.OverlapCircleAll(targetDoorPos, 1.2f);
        DoorDirection requiredOpposite = Opposite(door.Direction);

        foreach (var hit in nearby)
        {
            ExplorationDoor otherDoor = hit.GetComponentInParent<ExplorationDoor>();
            if (otherDoor != null && otherDoor != door)
            {
                if (otherDoor.Direction == requiredOpposite)
                {
                    return otherDoor;
                }
            }
        }

        return null;
    }

    // =========================================================
    // MANSION LOCKDOWN (10th ROOM)
    // =========================================================

    /// <summary>
    /// When the 10th room is placed, automatically seals all remaining open exploration doors into solid walls.
    /// </summary>
    public void TriggerMansionLockdown() // Hàm phong tỏa dinh thự, biến mọi cửa chưa mở thành tường gạch kín.
    {
        if (isLockdownTriggered) // Kiểm tra cờ để chắc chắn lệnh phong tỏa chỉ chạy đúng một lần.
            return; // Thoát sớm nếu dinh thự đã được phong tỏa từ trước.

        isLockdownTriggered = true; // Đánh dấu đã kích hoạt phong tỏa dinh thự vĩnh viễn trong ván.
        isLockdownInProgress = true; // Bật cờ đang xử lý phong tỏa để khóa thao tác mở cửa song song.
        Debug.LogWarning("[RoomPlacementManager] *** MANSION LOCKDOWN TRIGGERED *** All open doors are now sealed into solid brick walls."); // Ghi log cảnh báo báo hiệu sự kiện phong tỏa toàn bộ cửa mở.

        ExplorationDoor[] allDoors = FindObjectsByType<ExplorationDoor>(); // Quét toàn bộ các cửa khám phá đang tồn tại trong dinh thự.
        int sealedCount = 0; // Khởi tạo biến đếm số lượng cửa đã bị bịt kín thành công.
        foreach (var door in allDoors) // Duyệt qua từng cánh cửa tìm được trong danh sách.
        {
            if (!door.IsExplored) // Chỉ xử lý những cánh cửa vẫn chưa được người chơi mở ra.
            {
                ReleaseReservedRoom(door);
                door.SealAsDeadEnd();
                sealedCount++;
            }
        }

        isLockdownInProgress = false;
        Debug.Log($"[RoomPlacementManager] Mansion Lockdown: Sealed {sealedCount} open exploration doors.");
        OnMansionLockdown?.Invoke();
    }

    // =========================================================
    // CANCEL PLACEMENT
    // =========================================================

    public void CancelPlacement() // Hàm hủy quá trình đặt phòng mới và dọn sạch bản xem trước
    {
        if (!isPlacing) // Kiểm tra xem người chơi có đang ở chế độ chọn vị trí đặt phòng
            return; // Nếu chưa ở chế độ đặt phòng thì thoát hàm ngay lập tức

        if (previewRoom != null) // Kiểm tra đối tượng phòng xem trước (preview) có đang tồn tại trong scene
        {
            Destroy(previewRoom.gameObject); // Hủy GameObject phòng xem trước để không còn hiển thị bóng mờ trên lưới
        }

        activeDoor = null; // Xóa tham chiếu đến cánh cửa đang chờ mở để đặt phòng mới
        previewRoom = null; // Đưa biến giữ bản xem trước về null tránh giữ tham chiếu rác
        activeRoomDefinition = null; // Xóa dữ liệu định nghĩa của lá phòng vừa rút khỏi phiên đặt hiện tại
        isPlacing = false; // Tắt cờ trạng thái đặt phòng để trả lại quyền điều khiển bình thường

        PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (playerMovement != null)
        {
            playerMovement.SetMovementLocked(false);
        }
        ClearPreviewCameraFocus();

        Debug.Log("[RoomPlacementManager] Room preview cancelled. Reserved room remains assigned to this door.");
    }

    // =========================================================
    // EXISTING ROOM CONNECTION
    // =========================================================

    public bool TryConnectToExistingRoom(ExplorationDoor door, PlayerRoomTracker player)
    {
        Physics2D.SyncTransforms();
        Vector2 direction = DirectionToVector(door.Direction);
        Vector2 probePoint = (Vector2)door.transform.position + direction * 1.5f;

        Collider2D[] hits = Physics2D.OverlapPointAll(probePoint);
        foreach (Collider2D hit in hits)
        {
            RoomZone room = hit.GetComponentInParent<RoomZone>();
            if (room == null || room == player.CurrentRoom)
                continue;

            // Check if there is an opposite door facing back
            ExplorationDoor matchingDoor = FindMatchingOppositeDoor(door);
            if (matchingDoor != null)
            {
                ReleaseReservedRoom(door);
                ReleaseReservedRoom(matchingDoor);
                door.MarkExplored();
                matchingDoor.MarkExplored();

                if (MansionGraph.Instance != null && player.CurrentRoom != null)
                {
                    MansionGraph.Instance.AddConnection(player.CurrentRoom, room);
                }

                Debug.Log($"[RoomPlacementManager] Door connected to existing room: {room.roomName}");
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Room_Connect);
                return true;
            }
            else
            {
                // Faces solid wall -> dead end
                ReleaseReservedRoom(door);
                door.SealAsDeadEnd();
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Wall_Seal);
                return true;
            }
        }

        return false;
    }

    // =========================================================
    // VALIDATION & HELPERS
    // =========================================================

    private bool IsPlacementValid()
    {
        if (previewRoom == null)
            return false;

        if (!IsRotationValid())
            return false;

        if (previewRoom.IsOverlappingPlacedRoom())
            return false;

        return true;
    }

    private bool IsRotationValid()
    {
        if (previewRoom == null)
            return false;

        DoorDirection requiredDoor = Opposite(entranceDirection);
        return previewRoom.GetDoorFacing(requiredDoor) != null;
    }

    public DoorDirection Opposite(DoorDirection direction)
    {
        switch (direction)
        {
            case DoorDirection.North:
                return DoorDirection.South;
            case DoorDirection.East:
                return DoorDirection.West;
            case DoorDirection.South:
                return DoorDirection.North;
            case DoorDirection.West:
                return DoorDirection.East;
            default:
                return DoorDirection.North;
        }
    }

    public Vector2 DirectionToVector(DoorDirection direction)
    {
        switch (direction)
        {
            case DoorDirection.North:
                return Vector2.up;
            case DoorDirection.East:
                return Vector2.right;
            case DoorDirection.South:
                return Vector2.down;
            case DoorDirection.West:
                return Vector2.left;
            default:
                return Vector2.zero;
        }
    }
}
