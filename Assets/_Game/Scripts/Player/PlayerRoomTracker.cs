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

public class PlayerRoomTracker : MonoBehaviour
{
    [Header("Speed Settings")]
    [SerializeField] private int speedPoints = 3;
    [SerializeField] private int maxSpeedPoints = 3;
    [SerializeField] private TMP_Text speedText;

    private RoomZone currentRoom;
    private InventoryManager boundInventory;
    private int appliedSpeedBonus = 0;

    public int SpeedPoints => speedPoints;
    public int MaxSpeedPoints => maxSpeedPoints;
    public int EffectiveMaxSpeedPoints => GetEffectiveMaxSpeedPoints(InventoryManager.Instance);
    public RoomZone CurrentRoom => currentRoom;

    public event Action<RoomZone, RoomZone> OnRoomChanged;
    public event Action<int> OnSpeedChanged;

    private void Start()
    {
        BindInventory();
        SyncSpeedBonusFromInventory();
        UpdateSpeedUI();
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
                    NotifyRoomEntered(null);
                    break;
                }
            }
        }
    }

    private void OnDestroy()
    {
        if (boundInventory != null)
        {
            boundInventory.OnInventoryChanged -= HandleInventoryChanged;
            boundInventory = null;
        }
    }

    public int GetEffectiveMaxSpeedPoints(InventoryManager inventory)
    {
        PlayerStats ps = GetComponent<PlayerStats>();
        int baseSpeed = ps != null ? ps.Speed : maxSpeedPoints;
        int bonus = inventory != null ? inventory.SpeedBonus : 0;
        return Mathf.Max(1, baseSpeed + bonus);
    }

    public void BindInventory(InventoryManager inventory = null)
    {
        InventoryManager target = inventory != null ? inventory : InventoryManager.Instance;
        if (boundInventory == target)
            return;

        if (boundInventory != null)
        {
            boundInventory.OnInventoryChanged -= HandleInventoryChanged;
        }

        boundInventory = target;
        if (boundInventory != null)
        {
            boundInventory.OnInventoryChanged += HandleInventoryChanged;
        }
    }

    private void HandleInventoryChanged()
    {
        SyncSpeedBonusFromInventory(boundInventory);
    }

    public void SyncSpeedBonusFromInventory(InventoryManager inventory = null)
    {
        InventoryManager activeInv = inventory != null ? inventory : (boundInventory != null ? boundInventory : InventoryManager.Instance);
        int targetBonus = activeInv != null ? activeInv.SpeedBonus : 0;
        int delta = targetBonus - appliedSpeedBonus;
        if (delta == 0)
            return;

        appliedSpeedBonus = targetBonus;
        speedPoints = Mathf.Max(0, speedPoints + delta);
        UpdateSpeedUI();
        OnSpeedChanged?.Invoke(speedPoints);
        Debug.Log($"[PlayerRoomTracker] SpeedBonus updated ({delta:+#;-#;0}). SpeedPoints: {speedPoints}, EffectiveMax: {GetEffectiveMaxSpeedPoints(activeInv)}");
    }

    public void SetCurrentRoom(RoomZone room)
    {
        RoomZone old = currentRoom;
        currentRoom = room;
        UpdateSpeedUI();
        OnRoomChanged?.Invoke(old, currentRoom);
    }

    public void UpdateCurrentRoomFromPosition(Vector3 pos)
    {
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

    public void SetSpeedPoints(int newSpeed)
    {
        speedPoints = Mathf.Max(0, newSpeed);
        UpdateSpeedUI();
        OnSpeedChanged?.Invoke(speedPoints);
        Debug.Log($"[PlayerRoomTracker] Speed points set to: {speedPoints}");
    }

    public void StartNewTurn(int rolledSpeed = -1)
    {
        InventoryManager activeInv = boundInventory != null ? boundInventory : InventoryManager.Instance;
        appliedSpeedBonus = activeInv != null ? activeInv.SpeedBonus : 0;

        if (rolledSpeed >= 1)
        {
            speedPoints = rolledSpeed;
        }
        else
        {
            speedPoints = GetEffectiveMaxSpeedPoints(activeInv);
            // In Exploration phase (no TurnManager Haunt turns), tick lantern dim on turn replenish
            if (GameManager.Instance == null || GameManager.Instance.CurrentPhase == GamePhase.Exploration)
            {
                MansionLightingManager.Instance?.TickLanternDimTurn();
            }
        }

        UpdateSpeedUI();
        OnSpeedChanged?.Invoke(speedPoints);
        Debug.Log($"[PlayerRoomTracker] New Turn started. Speed points: {speedPoints}");
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        RoomZone newRoom = other.GetComponent<RoomZone>();
        if (newRoom == null)
            return;

        // Chỉ chuyển phòng khi tâm Player thực sự nằm trong phòng mới
        if (!newRoom.ContainsPoint(transform.position))
            return;

        // Phòng xuất phát không mất Speed
        if (currentRoom == null)
        {
            currentRoom = newRoom;
            Debug.Log($"[PlayerRoomTracker] Starting room initialized: {currentRoom.roomName} | Speed: {speedPoints}");
            UpdateSpeedUI();
            NotifyRoomEntered(null);
            return;
        }

        // Vẫn ở cùng phòng
        if (newRoom == currentRoom)
            return;

        // FIX SẢNH BUG: Di chuyển giữa các vùng Foyer an toàn (Foyer, Entrance Hall, Grand Hall) không trừ Speed!
        bool isSafeStartingAreaTransition = currentRoom.IsSafeFoyerZone && newRoom.IsSafeFoyerZone;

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
            Debug.Log($"[PlayerRoomTracker] Safe Foyer transition from '{currentRoom.roomName}' to '{newRoom.roomName}' - NO speed deducted.");
        }

        RoomZone previousRoom = currentRoom;
        currentRoom = newRoom;

        UpdateSpeedUI();
        OnSpeedChanged?.Invoke(speedPoints);
        NotifyRoomEntered(previousRoom);

        Debug.Log($"[PlayerRoomTracker] Entered '{currentRoom.roomName}' | Speed remaining: {speedPoints}");
    }

    private void NotifyRoomEntered(RoomZone previousRoom)
    {
        RoomZone enteredRoom = currentRoom;
        OnRoomChanged?.Invoke(previousRoom, enteredRoom);

        // The room and its exploration cost are committed before discovery can start Haunt.
        var roomEvent = enteredRoom.GetComponent<EventTrigger>() ?? enteredRoom.GetComponentInChildren<EventTrigger>();
        if (roomEvent != null)
        {
            roomEvent.TriggerEvent();
        }

        // Guarantee Haunt activation if exploration has reached 11/11 lockdown without Haunt starting yet
        if (ScenarioManager.Instance != null && !ScenarioManager.Instance.HauntTriggered)
        {
            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            if (rpm != null && (rpm.IsLockdown || rpm.PlacedRoomsCount >= rpm.MaxTotalRooms))
            {
                ScenarioManager.Instance.EnsureHauntTriggeredOnFinalRoom(enteredRoom);
            }
        }

        // Haunt Player Turn: walking into an alive, non-stunned Boss's room immediately triggers Boss Ambush Dice Duel!
        bool ambushed = false;
        if (previousRoom != null && previousRoom != enteredRoom)
        {
            ambushed = TryTriggerPlayerContactBossAmbush(enteredRoom);
        }

        // Random Mansion Ambush Cards (~38% on first entry of non-Foyer rooms, never overlapping modals)
        if (!ambushed && previousRoom != null && previousRoom != enteredRoom && RandomMansionEventManager.Instance != null)
        {
            RandomMansionEventManager.Instance.TryTriggerOnRoomEntry(enteredRoom, GetComponent<PlayerStats>(), InventoryManager.Instance);
        }
    }

    /// <summary>
    /// If Player walks into Boss's room during Haunt Player Turn (and Boss is alive & not stunned),
    /// immediately triggers a Boss Ambush Dice Duel so players cannot walk past the Boss for free.
    /// </summary>
    public bool TryTriggerPlayerContactBossAmbush(
        RoomZone enteredRoom,
        int? forcedPlayerRoll = null,
        int? forcedMonsterRoll = null,
        MansionGraph graphOverride = null)
    {
        if (enteredRoom == null || ModalInputLock.IsAnyModalOpen)
            return false;

        if (GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.Haunt)
            return false;

        if (TurnManager.Instance != null && TurnManager.Instance.CurrentPhase != TurnPhase.PlayerTurn)
            return false;

        PlayerStats stats = GetComponent<PlayerStats>();
        if (stats == null || stats.IsDead)
            return false;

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

        if (boss == null || boss.Health <= 0 || boss.IsStunned || boss.CurrentRoom != enteredRoom)
            return false;

        DiceCombatSystem combat = DiceCombatSystem.Instance != null
            ? DiceCombatSystem.Instance
            : FindAnyObjectByType<DiceCombatSystem>();
        if (combat == null)
            return false;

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

    public bool CanMoveTo(Vector2 position)
    {
        // Nếu còn speed thì được di chuyển tự do
        if (speedPoints > 0)
            return true;

        if (currentRoom == null)
            return true;

        // BẢO VỆ CHỐNG KẸT TƯỜNG (Anti-Stuck):
        // Nếu Player đang ở ngoài phòng hiện tại, bất kỳ chuyển động nào hướng về tâm phòng ĐỀU ĐƯỢC PHÉP!
        float currentDist = Vector2.Distance(transform.position, currentRoom.GetCenterPosition());
        float nextDist = Vector2.Distance(position, currentRoom.GetCenterPosition());
        if (nextDist < currentDist)
            return true;

        // Nếu hết speed, chỉ được di chuyển bên trong phòng hiện tại
        // hoặc bên trong vùng safe foyer nếu đang ở safe foyer
        if (currentRoom.IsSafeFoyerZone)
        {
            Collider2D[] colliders = Physics2D.OverlapPointAll(position);
            foreach (var col in colliders)
            {
                RoomZone z = col.GetComponent<RoomZone>();
                if (z != null && z.IsSafeFoyerZone)
                    return true;
            }
        }

        return currentRoom.ContainsPoint(position);
    }

    public void UpdateSpeedUI()
    {
        if (speedText != null)
        {
            speedText.text = $"TỐC ĐỘ: {speedPoints}";
        }
    }
}