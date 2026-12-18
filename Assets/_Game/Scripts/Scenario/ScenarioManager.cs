using System;
using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Core;
using HauntedMansion.Enemy;

namespace HauntedMansion.Scenario
{
    public class ScenarioManager : MonoBehaviour
    {
        public static ScenarioManager Instance { get; private set; }

        public static void SetInstance(ScenarioManager instance)
        {
            Instance = instance;
        }

        [Header("Haunt Trigger Requirements")]
        [Tooltip("Number of event rooms of the same scenario needed to trigger the Haunt.")]
        [SerializeField] private int requiredEventRooms = 2;

        private readonly Dictionary<ScenarioType, int> discoveredEventCounts = new Dictionary<ScenarioType, int>();
        private readonly HashSet<string> visitedEventRoomNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private bool hauntTriggered = false;
        private ScenarioType activeScenario = ScenarioType.None;
        private bool hasManiacTrapPin = false;
        private RoomZone maniacTrapPinRoom = null;
        private TrapLockingPinPickup activeTrapPinPickup = null;

        public bool HauntTriggered => hauntTriggered;
        public ScenarioType ActiveScenario => activeScenario;
        public bool HasManiacTrapPin => hasManiacTrapPin;
        public RoomZone ManiacTrapPinRoom => maniacTrapPinRoom;
        public string ManiacTrapPinRoomNameVn => maniacTrapPinRoom != null
            ? VietnameseLocalization.GetRoomDisplayName(maniacTrapPinRoom.roomName)
            : "Kho Vũ Khí / Nhà Bếp";

        public event Action<ScenarioType> OnHauntTriggered;
        public event Action<string> OnScenarioClueRevealed;
        public event Action OnManiacTrapPinCollected;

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

            ResetScenarios();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void ResetScenarios()
        {
            discoveredEventCounts.Clear();
            discoveredEventCounts[ScenarioType.Ghost] = 0;
            discoveredEventCounts[ScenarioType.Maniac] = 0;
            visitedEventRoomNames.Clear();
            hauntTriggered = false;
            activeScenario = ScenarioType.None;
            ResetManiacTrapPin();
        }

        public void ResetManiacTrapPin()
        {
            hasManiacTrapPin = false;
            maniacTrapPinRoom = null;
            if (activeTrapPinPickup != null && activeTrapPinPickup.gameObject != null)
            {
                if (Application.isPlaying) Destroy(activeTrapPinPickup.gameObject);
                else DestroyImmediate(activeTrapPinPickup.gameObject);
            }
            activeTrapPinPickup = null;
        }

        public void MarkManiacTrapPinCollected()
        {
            if (hasManiacTrapPin)
                return;
            hasManiacTrapPin = true;
            activeTrapPinPickup = null;
            Debug.Log("[ScenarioManager] Maniac Trap Locking Pin collected! Wine Cellar lever is now unlocked.");
            OnManiacTrapPinCollected?.Invoke();
            QuestJournalManager.Instance?.NotifyJournalStateChanged();
        }

        /// <summary>
        /// Spawns the blinking Trap Locking Pin in Armory or Kitchen (preferring placed rooms,
        /// with a guaranteed safe fallback so Maniac Haunt can NEVER soft-lock).
        /// </summary>
        public TrapLockingPinPickup SpawnManiacTrapPin(RoomZone fallbackRoom = null, MansionGraph graphOverride = null) // Sinh chốt khóa bẫy đèn chùm tại phòng phù hợp khi vào kịch bản Maniac.
        {
            if (hasManiacTrapPin) // Kiểm tra người chơi đã nhặt được chốt khóa bẫy Maniac trước đó chưa.
                return null; // Không sinh thêm chốt mới nếu người chơi đã sở hữu vật phẩm này.

            if (activeTrapPinPickup != null && activeTrapPinPickup.gameObject != null && !activeTrapPinPickup.IsCollected) // Kiểm tra trên bản đồ có chốt bẫy nào đang tồn tại và chưa bị nhặt không.
                return activeTrapPinPickup; // Trả về ngay đối tượng chốt bẫy đang có sẵn để tránh tạo trùng.

            MansionGraph graph = graphOverride != null ? graphOverride : MansionGraph.Instance; // Ưu tiên dùng đồ thị truyền vào để test, nếu không thì lấy MansionGraph chung.
            RoomZone chosenRoom = null; // Khởi tạo biến lưu phòng sẽ được chọn để đặt chốt khóa bẫy.

            if (graph != null && graph.AllRooms.Count > 0) // Kiểm tra đồ thị dinh thự đã tồn tại và có danh sách phòng hợp lệ chưa.
            {
                RoomZone armory = null; // Biến tạm lưu vị trí Phòng Vũ Khí (Armory) nếu đã xuất hiện trên bản đồ.
                RoomZone kitchen = null; // Biến tạm lưu vị trí Phòng Bếp (Kitchen) làm phương án dự phòng.
                RoomZone anyNonCellarNonFoyer = null;
                RoomZone anyNonCellar = null;

                foreach (RoomZone r in graph.AllRooms)
                {
                    if (r == null) continue;
                    string norm = VietnameseLocalization.NormalizeRoomKey(r.roomName);
                    if (norm == "armory") armory = r;
                    else if (norm == "kitchen") kitchen = r;
                    else if (norm != "winecellar")
                    {
                        if (!r.IsSafeFoyerZone && anyNonCellarNonFoyer == null)
                            anyNonCellarNonFoyer = r;
                        if (anyNonCellar == null)
                            anyNonCellar = r;
                    }
                }

                chosenRoom = armory ?? kitchen ?? anyNonCellarNonFoyer ?? anyNonCellar ?? graph.AllRooms[0];
            }

            if (chosenRoom == null)
                chosenRoom = fallbackRoom;

            if (chosenRoom == null)
                return null;

            maniacTrapPinRoom = chosenRoom;
            activeTrapPinPickup = TrapLockingPinPickup.SpawnInRoom(chosenRoom);
            Debug.Log($"[ScenarioManager] Spawned Maniac Trap Locking Pin in '{chosenRoom.roomName}'.");
            QuestJournalManager.Instance?.NotifyJournalStateChanged();
            return activeTrapPinPickup;
        }

        /// <summary>
        /// Guarantees Haunt triggers when exploration reaches the final room (11/11) if Haunt has not started yet.
        /// </summary>
        public void EnsureHauntTriggeredOnFinalRoom(RoomZone finalRoom) // Hàm bảo đảm kích hoạt Haunt ở phòng thứ 11 nếu trước đó chưa nổ Haunt
        {
            if (hauntTriggered) // Kiểm tra xem sự kiện Haunt đã từng được kích hoạt trước đó chưa
                return; // Nếu Haunt đã kích hoạt rồi thì thoát, tránh kích hoạt lặp lại

            int ghostCount = discoveredEventCounts.ContainsKey(ScenarioType.Ghost) ? discoveredEventCounts[ScenarioType.Ghost] : 0; // Lấy số sự kiện nghiêng về kịch bản Ghost đã mở, mặc định bằng 0
            int maniacCount = discoveredEventCounts.ContainsKey(ScenarioType.Maniac) ? discoveredEventCounts[ScenarioType.Maniac] : 0; // Lấy số sự kiện nghiêng về kịch bản Maniac đã mở, mặc định bằng 0

            ScenarioType chosen; // Khai báo biến lưu kịch bản Boss được chọn để kích hoạt
            if (maniacCount > ghostCount) // Nếu số lần gặp sự kiện Maniac nhiều hơn Ghost
                chosen = ScenarioType.Maniac; // Chọn kịch bản Maniac (Kẻ Sát Nhân) làm Boss cho ván chơi
            else if (ghostCount > maniacCount) // Ngược lại nếu số sự kiện Ghost nhiều hơn Maniac
                chosen = ScenarioType.Ghost; // Chọn kịch bản Ghost (Hồn Ma) làm Boss cho ván chơi
            else // Trường hợp hai kịch bản có số điểm bằng nhau
                chosen = UnityEngine.Random.value < 0.5f ? ScenarioType.Maniac : ScenarioType.Ghost; // Chọn ngẫu nhiên 50/50 giữa Maniac và Ghost để kích hoạt

            RoomZone triggerZone = finalRoom;
            if (triggerZone == null)
            {
                PlayerRoomTracker tracker = FindAnyObjectByType<PlayerRoomTracker>();
                if (tracker != null) triggerZone = tracker.CurrentRoom;
            }
            if (triggerZone == null && MansionGraph.Instance != null && MansionGraph.Instance.AllRooms.Count > 0)
            {
                triggerZone = MansionGraph.Instance.AllRooms[0];
            }

            Debug.LogWarning($"[ScenarioManager] Final room reached without Haunt! Forcing Haunt activation ({chosen}).");
            TriggerHaunt(chosen, triggerZone);
        }

        /// <summary>
        /// Called when player enters an Event room for the first time.
        /// Triggers Haunt when 2 Event rooms of the same scenario OR 2 distinct Event rooms are discovered!
        /// </summary>
        public void RegisterEventRoomDiscovery(RoomZone eventRoom, ScenarioType affinity) // Hàm ghi nhận khi người chơi khám phá phòng Sự Kiện để kích hoạt Haunt
        {
            if (hauntTriggered || eventRoom == null) // Bỏ qua nếu Haunt đã nổ ra rồi hoặc tham chiếu phòng bị rỗng
                return; // Thoát hàm ngay để không cộng thêm điểm sự kiện sau giai đoạn Haunt

            if (affinity == ScenarioType.None) // Kiểm tra phòng sự kiện này có mang thiên hướng kịch bản cụ thể chưa
            {
                // Cộng dồn cho kịch bản đang dẫn đầu, hoặc chọn ngẫu nhiên nếu đang hòa
                int ghostCount = discoveredEventCounts[ScenarioType.Ghost]; // Lấy số lượng phòng sự kiện thiên về kịch bản Ghost đã khám phá
                int maniacCount = discoveredEventCounts[ScenarioType.Maniac]; // Lấy số lượng phòng sự kiện thiên về kịch bản Maniac đã khám phá
                if (maniacCount > ghostCount) // So sánh xem nhánh Maniac có đang nhiều phòng sự kiện hơn nhánh Ghost
                {
                    affinity = ScenarioType.Maniac; // Gán thiên hướng thành Maniac để đẩy nhanh kịch bản đang chiếm ưu thế
                }
                else if (ghostCount > maniacCount) // Ngược lại kiểm tra xem nhánh Ghost có đang vượt số lượng nhánh Maniac
                {
                    affinity = ScenarioType.Ghost;
                }
                else
                {
                    affinity = UnityEngine.Random.value < 0.5f ? ScenarioType.Ghost : ScenarioType.Maniac;
                }
            }

            if (!visitedEventRoomNames.Add(eventRoom.roomName))
            {
                // Already visited this specific event room
                return;
            }

            if (!discoveredEventCounts.ContainsKey(affinity))
            {
                discoveredEventCounts[affinity] = 0;
            }

            discoveredEventCounts[affinity]++;
            Debug.Log($"[ScenarioManager] Discovered Event room '{eventRoom.roomName}' (Affinity: {affinity}). Count: {discoveredEventCounts[affinity]}/{requiredEventRooms} (Total distinct events: {visitedEventRoomNames.Count})");

            if (discoveredEventCounts[affinity] >= requiredEventRooms || visitedEventRoomNames.Count >= requiredEventRooms)
            {
                TriggerHaunt(affinity, eventRoom);
            }
        }

        public void TriggerHaunt(ScenarioType scenario, RoomZone triggerRoom) // Kích hoạt giai đoạn Haunt theo kịch bản đã chọn khi đạt đủ điều kiện.
        {
            if (hauntTriggered) // Kiểm tra xem sự kiện Haunt đã từng được kích hoạt trong ván này chưa.
                return; // Thoát hàm để đảm bảo Haunt chỉ xảy ra đúng một lần mỗi ván.

            hauntTriggered = true; // Đánh dấu ván chơi đã chính thức bước vào giai đoạn Haunt.
            activeScenario = scenario; // Lưu lại loại kịch bản boss đang diễn ra là Ghost hay Maniac.
            ResetManiacTrapPin(); // Đặt lại trạng thái chốt khóa bẫy Maniac về sạch trước khi bắt đầu Haunt.
            Debug.LogWarning($"[ScenarioManager] *** HAUNT TRIGGERED: {scenario} SCENARIO ***"); // Ghi cảnh báo nổi bật ra Console báo hiệu kịch bản Haunt đã bắt đầu.

            // Bước 1: Lưu điểm hồi sinh Setpoint ngay tại vị trí người chơi.
            if (GameManager.Instance != null) // Kiểm tra xem thể hiện duy nhất của GameManager có tồn tại không.
            {
                GameManager.Instance.SaveSetpointSnapshot(); // Chụp ảnh lưu trạng thái game làm mốc Setpoint để hồi sinh khi thua.
            }

            // 2. Spawn Haunt Boss & Minions (and Trap Locking Pin for Maniac Haunt)
            if (HauntSpawnManager.Instance != null)
            {
                HauntSpawnManager.Instance.SpawnHaunt(scenario, triggerRoom);
            }
            if (scenario == ScenarioType.Maniac)
            {
                SpawnManiacTrapPin(triggerRoom);
            }

            // 3. Switch Game State & Enable Turn-based phase
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetGamePhase(GamePhase.Haunt);
            }

            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.StartHauntTurns();
            }

            OnHauntTriggered?.Invoke(scenario);
        }

        public void RevealClue(string clueText)
        {
            Debug.Log($"[ScenarioManager] Clue Revealed: {clueText}");
            OnScenarioClueRevealed?.Invoke(clueText);
        }

        private void Update()
        {
            if (!hauntTriggered || GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.Haunt)
                return;

            // Check scenario-specific win/loss conditions
            if (activeScenario == ScenarioType.Ghost)
            {
                MonsterStats ghost = HauntSpawnManager.Instance?.SpawnedBoss;
                if (ghost != null)
                {
                    // Ghost condition 1: Soul Power reaches 5 => Ghost wins! (Player loses)
                    if (ghost.SoulPower >= 5)
                    {
                        Debug.LogWarning("[ScenarioManager] Ghost reached 5 Soul Power! Evil triumphs!");
                        GameManager.Instance.TriggerGameOver(Player.StatType.Sanity, "Ác Linh đã tích đủ 5/5 Sức Mạnh Linh Hồn và nuốt chửng dinh thự!");
                    }
                    // Ghost condition 2: Ghost HP <= 0 => Player wins!
                    else if (ghost.Health <= 0)
                    {
                        Debug.LogWarning("[ScenarioManager] Ghost boss was banished! Player WINS!");
                        GameManager.Instance.TriggerVictory("Bạn đã tiêu diệt Ác Linh bằng đạn muối thiêng và giải thoát dinh thự!");
                    }
                }
            }
        }
    }
}
