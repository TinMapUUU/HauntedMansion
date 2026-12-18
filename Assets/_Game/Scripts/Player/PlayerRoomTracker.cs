using System;
using UnityEngine;
using TMPro;
using HauntedMansion.Combat;
using HauntedMansion.Core;
using HauntedMansion.Effects;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Events;
using HauntedMansion.Player;
using HauntedMansion.Scenario;

// Thành phần theo dõi phòng hiện tại của người chơi, quản lý điểm tốc độ (SpeedPoints) mỗi lượt,
// đồng bộ bonus tốc độ từ kho đồ và kích hoạt sự kiện/phục kích khi bước vào phòng mới.
public class PlayerRoomTracker : MonoBehaviour
{
    [Header("Speed Settings")]
    [SerializeField] private int speedPoints = 3; // Điểm di chuyển (số lần qua phòng) còn lại trong lượt hiện tại
    [SerializeField] private int maxSpeedPoints = 3; // Điểm tốc độ cơ bản mặc định nếu không tìm thấy PlayerStats
    [SerializeField] private TMP_Text speedText; // Text hiển thị tốc độ trên HUD (nếu được nối sẵn)

    private RoomZone currentRoom; // Phòng hiện tại người chơi đang đứng
    private InventoryManager boundInventory; // Kho đồ đang được đăng ký lắng nghe sự kiện thay đổi
    private int appliedSpeedBonus = 0; // Mức cộng tốc độ từ trang bị đã áp dụng vào speedPoints hiện tại

    public int SpeedPoints => speedPoints; // Thuộc tính chỉ đọc trả về điểm tốc độ còn lại
    public int MaxSpeedPoints => maxSpeedPoints; // Thuộc tính chỉ đọc trả về mức tốc độ tối đa cơ bản
    public int EffectiveMaxSpeedPoints => GetEffectiveMaxSpeedPoints(InventoryManager.Instance); // Tốc độ tối đa thực tế sau khi cộng bonus đồ
    public RoomZone CurrentRoom => currentRoom; // Thuộc tính chỉ đọc trả về phòng hiện tại

    public event Action<RoomZone, RoomZone> OnRoomChanged; // Sự kiện báo đổi phòng (phòng cũ, phòng mới)
    public event Action<int> OnSpeedChanged; // Sự kiện báo điểm tốc độ còn lại thay đổi

    // Khởi tạo liên kết kho đồ, đồng bộ bonus tốc độ và dò phòng xuất phát lúc mới bắt đầu game.
    private void Start()
    {
        BindInventory(); // Đăng ký lắng nghe sự kiện thay đổi kho đồ
        SyncSpeedBonusFromInventory(); // Đồng bộ ngay bonus tốc độ nếu người chơi đã có đồ từ đầu
        UpdateSpeedUI(); // Cập nhật nhãn tốc độ lên HUD
        // Nếu chưa biết phòng hiện tại thì bắn điểm OverlapPoint tại vị trí đứng để tìm RoomZone ban đầu.
        if (currentRoom == null)
        {
            Collider2D[] hits = Physics2D.OverlapPointAll(transform.position);
            foreach (var hit in hits)
            {
                RoomZone z = hit.GetComponent<RoomZone>();
                if (z != null)
                {
                    currentRoom = z;
                    Debug.Log($"[PlayerRoomTracker] Initialized current room at Start: {currentRoom.roomName}");
                    NotifyRoomEntered(null); // Báo đã vào phòng đầu tiên (không có phòng trước)
                    break;
                }
            }
        }
    }

    // Hủy đăng ký sự kiện kho đồ khi object bị phá hủy để tránh rò rỉ tham chiếu.
    private void OnDestroy()
    {
        if (boundInventory != null)
        {
            boundInventory.OnInventoryChanged -= HandleInventoryChanged;
            boundInventory = null;
        }
    }

    // Tính tổng điểm tốc độ tối đa thực tế gồm tốc độ gốc (PlayerStats hoặc maxSpeedPoints) cộng bonus từ kho đồ.
    public int GetEffectiveMaxSpeedPoints(InventoryManager inventory)
    {
        // Lấy tốc độ gốc từ PlayerStats nếu có, ngược lại dùng maxSpeedPoints mặc định.
        PlayerStats ps = GetComponent<PlayerStats>();
        int baseSpeed = ps != null ? ps.Speed : maxSpeedPoints;
        // Lấy bonus tốc độ từ kho đồ (nếu có).
        int bonus = inventory != null ? inventory.SpeedBonus : 0;
        // Đảm bảo người chơi luôn có tối thiểu 1 điểm tốc độ mỗi lượt.
        return Mathf.Max(1, baseSpeed + bonus);
    }

    // Gắn bộ theo dõi với một InventoryManager cụ thể (hoặc singleton) để nhận sự kiện thay đổi trang bị.
    public void BindInventory(InventoryManager inventory = null)
    {
        // Xác định kho đồ mục tiêu cần theo dõi.
        InventoryManager target = inventory != null ? inventory : InventoryManager.Instance;
        // Nếu đã gắn đúng kho đồ đó rồi thì không làm lại.
        if (boundInventory == target)
            return;

        // Gỡ đăng ký sự kiện ở kho đồ cũ nếu có.
        if (boundInventory != null)
        {
            boundInventory.OnInventoryChanged -= HandleInventoryChanged;
        }

        // Lưu tham chiếu kho đồ mới và đăng ký lại sự kiện OnInventoryChanged.
        boundInventory = target;
        if (boundInventory != null)
        {
            boundInventory.OnInventoryChanged += HandleInventoryChanged;
        }
    }

    // Hàm callback chạy khi kho đồ thay đổi để đồng bộ lại phần chênh lệch SpeedBonus.
    private void HandleInventoryChanged()
    {
        SyncSpeedBonusFromInventory(boundInventory);
    }

    // Cập nhật điểm tốc độ hiện tại theo phần chênh lệch bonus tốc độ từ kho đồ.
    public void SyncSpeedBonusFromInventory(InventoryManager inventory = null)
    {
        // Ưu tiên kho đồ truyền vào, sau đó tới boundInventory, cuối cùng là InventoryManager.Instance.
        InventoryManager activeInv = inventory != null ? inventory : (boundInventory != null ? boundInventory : InventoryManager.Instance);
        // Lấy bonus mục tiêu và tính độ chênh so với mức đã cộng trước đó.
        int targetBonus = activeInv != null ? activeInv.SpeedBonus : 0;
        int delta = targetBonus - appliedSpeedBonus;
        // Không thay đổi bonus thì thoát sớm để tránh phát sự kiện thừa.
        if (delta == 0)
            return;

        // Ghi nhận mức bonus mới và cộng/trừ phần chênh vào speedPoints (không cho âm).
        appliedSpeedBonus = targetBonus;
        speedPoints = Mathf.Max(0, speedPoints + delta);
        UpdateSpeedUI(); // Cập nhật UI tốc độ ngay sau khi thay đổi
        OnSpeedChanged?.Invoke(speedPoints); // Thông báo các hệ thống phụ thuộc tốc độ
        Debug.Log($"[PlayerRoomTracker] SpeedBonus updated ({delta:+#;-#;0}). SpeedPoints: {speedPoints}, EffectiveMax: {GetEffectiveMaxSpeedPoints(activeInv)}");
    }

    // Gán trực tiếp phòng hiện tại của người chơi, cập nhật UI và phát sự kiện OnRoomChanged.
    public void SetCurrentRoom(RoomZone room)
    {
        RoomZone old = currentRoom;
        currentRoom = room;
        UpdateSpeedUI();
        OnRoomChanged?.Invoke(old, currentRoom);
    }

    // Dò lại phòng chứa tọa độ pos (dùng khi dịch chuyển/tải lại vị trí) rồi cập nhật currentRoom.
    public void UpdateCurrentRoomFromPosition(Vector3 pos)
    {
        // Quét tất cả collider 2D chồng tại điểm pos.
        Collider2D[] hits = Physics2D.OverlapPointAll(pos);
        foreach (var hit in hits)
        {
            RoomZone r = hit.GetComponent<RoomZone>();
            if (r != null)
            {
                SetCurrentRoom(r);
                Debug.Log($"[PlayerRoomTracker] Current room restored to: {currentRoom.roomName}");
                return;
            }
        }
    }

    // Gán trực tiếp điểm tốc độ còn lại (kẹp >= 0), cập nhật HUD và phát sự kiện OnSpeedChanged.
    public void SetSpeedPoints(int newSpeed)
    {
        speedPoints = Mathf.Max(0, newSpeed);
        UpdateSpeedUI();
        OnSpeedChanged?.Invoke(speedPoints);
        Debug.Log($"[PlayerRoomTracker] Speed points set to: {speedPoints}");
    }

    // Bắt đầu lượt mới của người chơi: đặt lại điểm tốc độ theo kết quả tung xúc xắc hoặc mức tốc độ tối đa thực tế.
    public void StartNewTurn(int rolledSpeed = -1)
    {
        // Lấy kho đồ đang hoạt động để ghi nhận lại SpeedBonus ở đầu lượt.
        InventoryManager activeInv = boundInventory != null ? boundInventory : InventoryManager.Instance;
        appliedSpeedBonus = activeInv != null ? activeInv.SpeedBonus : 0;

        // Nếu có số bước xúc xắc hợp lệ (>= 1) thì dùng thẳng số đó.
        if (rolledSpeed >= 1)
        {
            speedPoints = rolledSpeed;
        }
        else
        {
            // Ngược lại nạp đầy lại bằng tốc độ tối đa thực tế.
            speedPoints = GetEffectiveMaxSpeedPoints(activeInv);
            // Trong giai đoạn Khám phá (chưa có lượt Haunt của TurnManager), giảm dần độ sáng đèn lồng khi nạp lại lượt.
            if (GameManager.Instance == null || GameManager.Instance.CurrentPhase == GamePhase.Exploration)
            {
                MansionLightingManager.Instance?.TickLanternDimTurn();
            }
        }

        UpdateSpeedUI(); // Cập nhật hiển thị điểm tốc độ mới trên UI
        OnSpeedChanged?.Invoke(speedPoints); // Báo cho các listener biết đã hồi điểm tốc độ
        Debug.Log($"[PlayerRoomTracker] New Turn started. Speed points: {speedPoints}");
    }

    private void OnTriggerStay2D(Collider2D other) // Hàm Unity chạy mỗi khung hình vật lý khi Player còn nằm trong trigger phòng
    {
        RoomZone newRoom = other.GetComponent<RoomZone>(); // Lấy thành phần RoomZone từ collider vừa va chạm
        if (newRoom == null) // Kiểm tra nếu vật thể chạm phải không phải vùng phòng hợp lệ
            return; // Thoát sớm vì collider này không gắn script RoomZone

        // Chỉ chuyển phòng khi tâm nhân vật đã nằm gọn trong ranh giới phòng mới
        if (!newRoom.ContainsPoint(transform.position)) // Kiểm tra tọa độ tâm Player có thực sự nằm bên trong phòng mới không
            return; // Chưa bước hẳn vào trong phòng mới nên chưa tính là chuyển phòng

        // Phòng xuất phát ban đầu sẽ không làm người chơi bị trừ điểm Speed
        if (currentRoom == null) // Kiểm tra nếu người chơi chưa có phòng hiện tại lúc mới vào game
        {
            currentRoom = newRoom; // Gán phòng đầu tiên làm phòng xuất phát hiện tại của người chơi
            Debug.Log($"[PlayerRoomTracker] Starting room initialized: {currentRoom.roomName} | Speed: {speedPoints}"); // Ghi log lên Console tên phòng khởi đầu và chỉ số Speed ban đầu
            UpdateSpeedUI(); // Cập nhật nhãn tốc độ trên HUD
            NotifyRoomEntered(null); // Gọi xử lý vào phòng lần đầu (không có phòng trước đó)
            return; // Hoàn tất khởi tạo phòng đầu tiên nên thoát sớm
        }

        // Vẫn ở cùng phòng
        if (newRoom == currentRoom)
            return; // Không đổi phòng thì bỏ qua

        // FIX SẢNH BUG: Di chuyển giữa các vùng Foyer an toàn (Foyer, Entrance Hall, Grand Hall) không trừ Speed!
        bool isSafeStartingAreaTransition = currentRoom.IsSafeFoyerZone && newRoom.IsSafeFoyerZone;

        // Nếu không phải bước qua lại giữa các vùng sảnh an toàn thì phải kiểm tra và trừ Speed.
        if (!isSafeStartingAreaTransition)
        {
            // Hết Speed thì không được đổi sang phòng khác
            if (speedPoints <= 0)
                return;

            // Sang phòng bình thường -> trừ 1 Speed
            speedPoints--;
        }
        else
        {
            // Ghi log xác nhận chuyển trong vùng Foyer an toàn không bị mất Speed.
            Debug.Log($"[PlayerRoomTracker] Safe Foyer transition from '{currentRoom.roomName}' to '{newRoom.roomName}' - NO speed deducted.");
        }

        // Lưu lại phòng cũ rồi chuyển sang phòng mới.
        RoomZone previousRoom = currentRoom;
        currentRoom = newRoom;

        UpdateSpeedUI(); // Cập nhật lại số điểm tốc độ trên HUD
        OnSpeedChanged?.Invoke(speedPoints); // Báo thay đổi điểm tốc độ
        NotifyRoomEntered(previousRoom); // Xử lý sự kiện, Haunt, phục kích và thẻ bất ngờ của phòng mới

        Debug.Log($"[PlayerRoomTracker] Entered '{currentRoom.roomName}' | Speed remaining: {speedPoints}");
    }

    // Xử lý toàn bộ chuỗi hệ quả khi người chơi bước vào phòng mới: báo UI, chạy sự kiện phòng, kiểm tra Haunt, Boss phục kích và thẻ sự kiện ngẫu nhiên.
    private void NotifyRoomEntered(RoomZone previousRoom)
    {
        RoomZone enteredRoom = currentRoom;
        OnRoomChanged?.Invoke(previousRoom, enteredRoom); // Thông báo cho các hệ thống khác biết người chơi vừa sang phòng mới

        // Chốt phòng và chi phí di chuyển xong trước khi sự kiện khám phá có thể kích hoạt Haunt.
        var roomEvent = enteredRoom.GetComponent<EventTrigger>() ?? enteredRoom.GetComponentInChildren<EventTrigger>();
        if (roomEvent != null)
        {
            roomEvent.TriggerEvent(); // Kích hoạt EventTrigger gắn trong phòng (nếu có)
        }

        // Đảm bảo kích hoạt Haunt nếu đã đặt đủ giới hạn 11/11 phòng mà Haunt vẫn chưa nổ ra.
        if (ScenarioManager.Instance != null && !ScenarioManager.Instance.HauntTriggered)
        {
            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            if (rpm != null && (rpm.IsLockdown || rpm.PlacedRoomsCount >= rpm.MaxTotalRooms))
            {
                ScenarioManager.Instance.EnsureHauntTriggeredOnFinalRoom(enteredRoom);
            }
        }

        // Trong lượt Player ở pha Haunt: bước vào phòng có Boss còn sống và không bị choáng sẽ lập tức bị phục kích đấu xúc xắc!
        bool ambushed = false;
        if (previousRoom != null && previousRoom != enteredRoom)
        {
            ambushed = TryTriggerPlayerContactBossAmbush(enteredRoom);
        }

        // Thẻ sự kiện phục kích ngẫu nhiên (~38% khi vào phòng không phải Foyer lần đầu, không bao giờ chồng lên modal khác).
        if (!ambushed && previousRoom != null && previousRoom != enteredRoom && RandomMansionEventManager.Instance != null)
        {
            RandomMansionEventManager.Instance.TryTriggerOnRoomEntry(enteredRoom, GetComponent<PlayerStats>(), InventoryManager.Instance);
        }
    }

    // Nếu người chơi bước vào phòng của Boss trong lượt Player của pha Haunt (và Boss còn sống, chưa bị choáng),
    // kích hoạt ngay trận phục kích đấu xúc xắc để người chơi không thể đi xuyên qua Boss miễn phí.
    public bool TryTriggerPlayerContactBossAmbush(
        RoomZone enteredRoom,
        int? forcedPlayerRoll = null,
        int? forcedMonsterRoll = null,
        MansionGraph graphOverride = null)
    {
        // Bỏ qua nếu không có phòng hợp lệ hoặc đang có modal khác mở.
        if (enteredRoom == null || ModalInputLock.IsAnyModalOpen)
            return false;

        // Phục kích Boss chỉ diễn ra trong giai đoạn Haunt.
        if (GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.Haunt)
            return false;

        // Chỉ kích hoạt khi người chơi tự bước vào trong lượt của mình (PlayerTurn).
        if (TurnManager.Instance != null && TurnManager.Instance.CurrentPhase != TurnPhase.PlayerTurn)
            return false;

        // Không kích hoạt nếu nhân vật không có PlayerStats hoặc đã chết.
        PlayerStats stats = GetComponent<PlayerStats>();
        if (stats == null || stats.IsDead)
            return false;

        // Tìm thực thể Boss: ưu tiên lấy trực tiếp từ HauntSpawnManager, nếu không thì quét các quái loại Maniac/Ghost còn sống.
        MonsterStats boss = null;
        if (HauntSpawnManager.Instance != null && HauntSpawnManager.Instance.SpawnedBoss != null)
        {
            boss = HauntSpawnManager.Instance.SpawnedBoss;
        }
        else
        {
            foreach (var m in FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude))
            {
                if (m != null && m.Health > 0 && (m.Type == MonsterType.Maniac || m.Type == MonsterType.Ghost))
                {
                    boss = m;
                    break;
                }
            }
        }

        // Chỉ phục kích khi Boss tồn tại, còn máu, không bị choáng và đang đứng đúng trong phòng vừa bước vào.
        if (boss == null || boss.Health <= 0 || boss.IsStunned || boss.CurrentRoom != enteredRoom)
            return false;

        // Tìm hệ thống đấu xúc xắc để chạy trận phục kích.
        DiceCombatSystem combat = DiceCombatSystem.Instance != null
            ? DiceCombatSystem.Instance
            : FindAnyObjectByType<DiceCombatSystem>();
        if (combat == null)
            return false;

        // Ghi cảnh báo, phát âm thanh phục kích và chạy trận đấu xúc xắc Boss Ambush.
        Debug.LogWarning($"[PlayerRoomTracker] Player walked into {boss.Type}'s room '{enteredRoom.roomName}'! Triggering immediate Boss Ambush Dice Duel!");
        HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Boss_Ambush);
        combat.ExecuteBossAmbushDuel(
            stats,
            boss,
            this,
            GetComponent<PlayerMovement>(),
            InventoryManager.Instance,
            graphOverride != null ? graphOverride : MansionGraph.Instance,
            forcedPlayerRoll,
            forcedMonsterRoll);
        return true;
    }

    public bool CanMoveTo(Vector2 position) // Hàm kiểm tra nhân vật có được phép bước tới vị trí mới không.
    {
        // Giải thích điều kiện còn điểm Speed thì được phép đi tự do.
        if (speedPoints > 0) // Kiểm tra xem người chơi vẫn còn điểm bước Speed trong lượt không.
            return true; // Cho phép di chuyển ngay vì vẫn còn điểm bước.

        if (currentRoom == null) // Kiểm tra nếu chưa xác định được phòng hiện tại của người chơi.
            return true; // Cho phép di chuyển tạm thời khi chưa có phòng tham chiếu.

        // Ghi chú cơ chế chống kẹt tường khi hết điểm bước giữa ngưỡng cửa.
        // Nếu nhân vật ở ngoài tâm phòng, mọi bước hướng về tâm đều hợp lệ.
        float currentDist = Vector2.Distance(transform.position, currentRoom.GetCenterPosition()); // Tính khoảng cách hiện tại từ nhân vật tới tâm phòng đang đứng.
        float nextDist = Vector2.Distance(position, currentRoom.GetCenterPosition()); // Tính khoảng cách từ vị trí đích dự kiến tới tâm phòng hiện tại.
        if (nextDist < currentDist) // Kiểm tra xem bước di chuyển mới có đưa nhân vật lại gần tâm hơn.
            return true; // Cho phép đi vào lại trong phòng để tránh bị kẹt ở cửa.

        // Nếu hết speed, chỉ được di chuyển bên trong phòng hiện tại
        // hoặc bên trong vùng safe foyer nếu đang ở safe foyer
        if (currentRoom.IsSafeFoyerZone)
        {
            // Kiểm tra mọi RoomZone tại vị trí đích; nếu thuộc vùng sảnh an toàn thì vẫn cho đi dù hết Speed.
            Collider2D[] colliders = Physics2D.OverlapPointAll(position);
            foreach (var col in colliders)
            {
                RoomZone z = col.GetComponent<RoomZone>();
                if (z != null && z.IsSafeFoyerZone)
                    return true;
            }
        }

        // Các trường hợp còn lại chỉ được phép di chuyển khi vị trí đích vẫn nằm trong ranh giới phòng hiện tại.
        return currentRoom.ContainsPoint(position);
    }

    // Cập nhật chuỗi hiển thị điểm tốc độ lên nhãn UI TMP_Text nếu có gán.
    public void UpdateSpeedUI()
    {
        if (speedText != null)
        {
            speedText.text = $"TỐC ĐỘ: {speedPoints}";
        }
    }
}
