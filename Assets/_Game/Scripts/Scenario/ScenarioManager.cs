using System;
using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Core;
using HauntedMansion.Enemy;

namespace HauntedMansion.Scenario
{
    // Quản lý tiến trình khám phá sự kiện, kích hoạt giai đoạn Haunt (Ghost hoặc Maniac), chốt khóa bẫy và điều kiện thắng/thua theo kịch bản.
    public class ScenarioManager : MonoBehaviour
    {
        // Singleton toàn cục để các hệ thống khác truy cập ScenarioManager.
        public static ScenarioManager Instance { get; private set; }

        // Gán trực tiếp singleton instance (hữu ích khi kiểm thử hoặc thiết lập thủ công).
        public static void SetInstance(ScenarioManager instance)
        {
            // Lưu instance được chỉ định.
            Instance = instance;
        }

        [Header("Haunt Trigger Requirements")]
        [Tooltip("Number of event rooms of the same scenario needed to trigger the Haunt.")]
        // Số phòng sự kiện cần thiết để kích hoạt giai đoạn Haunt.
        [SerializeField] private int requiredEventRooms = 2;

        // Bộ đếm số sự kiện đã khám phá theo từng loại kịch bản (Ghost / Maniac).
        private readonly Dictionary<ScenarioType, int> discoveredEventCounts = new Dictionary<ScenarioType, int>();
        // Tập tên các phòng sự kiện đã từng ghé để tránh tính trùng một phòng.
        private readonly HashSet<string> visitedEventRoomNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // Cờ đánh dấu Haunt đã nổ ra trong ván chơi hay chưa.
        private bool hauntTriggered = false;
        // Kịch bản Haunt hiện đang hoạt động.
        private ScenarioType activeScenario = ScenarioType.None;
        // Cờ đánh dấu người chơi đã nhặt chốt khóa bẫy cho kịch bản Maniac hay chưa.
        private bool hasManiacTrapPin = false;
        // Phòng được chọn làm nơi đặt chốt khóa bẫy Maniac.
        private RoomZone maniacTrapPinRoom = null;
        // Tham chiếu tới vật phẩm chốt khóa bẫy đang hiện trên bản đồ.
        private TrapLockingPinPickup activeTrapPinPickup = null;

        // Các thuộc tính chỉ đọc cung cấp trạng thái kịch bản cho UI và hệ thống gameplay.
        public bool HauntTriggered => hauntTriggered;
        public ScenarioType ActiveScenario => activeScenario;
        public bool HasManiacTrapPin => hasManiacTrapPin;
        public RoomZone ManiacTrapPinRoom => maniacTrapPinRoom;
        // Tên tiếng Việt của phòng chứa chốt khóa bẫy, dùng nhãn mặc định nếu chưa gán phòng.
        public string ManiacTrapPinRoomNameVn => maniacTrapPinRoom != null
            ? VietnameseLocalization.GetRoomDisplayName(maniacTrapPinRoom.roomName)
            : "Kho Vũ Khí / Nhà Bếp";

        // Sự kiện phát ra khi Haunt bắt đầu.
        public event Action<ScenarioType> OnHauntTriggered;
        // Sự kiện phát ra khi mở được manh mối kịch bản mới.
        public event Action<string> OnScenarioClueRevealed;
        // Sự kiện phát ra khi người chơi nhặt được chốt khóa bẫy Maniac.
        public event Action OnManiacTrapPinCollected;

        // Thiết lập singleton khi đối tượng khởi tạo và đưa toàn bộ trạng thái kịch bản về sạch.
        private void Awake()
        {
            // Giữ đối tượng này nếu chưa có singleton; hủy nếu đã tồn tại bản khác.
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            // Đặt lại bộ đếm sự kiện và trạng thái Haunt cho ván mới.
            ResetScenarios();
        }

        // Xóa tham chiếu singleton khi đối tượng bị phá hủy.
        private void OnDestroy()
        {
            // Chỉ xóa khi chính đối tượng này đang là Instance.
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // Đưa toàn bộ bộ đếm sự kiện, cờ Haunt, kịch bản hiện tại và chốt khóa bẫy về trạng thái ban đầu.
        public void ResetScenarios()
        {
            // Xóa sạch bộ đếm cũ và khởi tạo lại 0 cho cả hai kịch bản chính.
            discoveredEventCounts.Clear();
            discoveredEventCounts[ScenarioType.Ghost] = 0;
            discoveredEventCounts[ScenarioType.Maniac] = 0;
            // Xóa danh sách các phòng sự kiện đã thăm.
            visitedEventRoomNames.Clear();
            // Reset cờ Haunt và loại kịch bản đang chạy.
            hauntTriggered = false;
            activeScenario = ScenarioType.None;
            // Xóa chốt khóa bẫy cũ trên bản đồ nếu còn sót.
            ResetManiacTrapPin();
        }

        // Xóa trạng thái sở hữu chốt khóa bẫy Maniac và hủy GameObject vật phẩm cũ nếu còn tồn tại.
        public void ResetManiacTrapPin()
        {
            // Đặt lại cờ sở hữu và phòng chứa chốt về trống.
            hasManiacTrapPin = false;
            maniacTrapPinRoom = null;
            // Nếu vật phẩm chốt bẫy vẫn còn tồn tại thì phá hủy đúng cách theo Play Mode hay Edit Mode.
            if (activeTrapPinPickup != null && activeTrapPinPickup.gameObject != null)
            {
                if (Application.isPlaying) Destroy(activeTrapPinPickup.gameObject);
                else DestroyImmediate(activeTrapPinPickup.gameObject);
            }
            // Xóa tham chiếu tới vật phẩm vừa hủy.
            activeTrapPinPickup = null;
        }

        // Đánh dấu người chơi đã thu thập chốt khóa bẫy Maniac để mở khóa cần gạt Hầm Rượu (Wine Cellar).
        public void MarkManiacTrapPinCollected()
        {
            // Bỏ qua nếu đã ghi nhận thu thập trước đó.
            if (hasManiacTrapPin)
                return;
            // Cập nhật trạng thái sở hữu và xóa tham chiếu pickup trên bản đồ.
            hasManiacTrapPin = true;
            activeTrapPinPickup = null;
            Debug.Log("[ScenarioManager] Maniac Trap Locking Pin collected! Wine Cellar lever is now unlocked.");
            // Thông báo cho các hệ thống lắng nghe và cập nhật lại Sổ Nhiệm Vụ.
            OnManiacTrapPinCollected?.Invoke();
            QuestJournalManager.Instance?.NotifyJournalStateChanged();
        }

        // Sinh chốt khóa bẫy nhấp nháy ở Armory hoặc Kitchen (ưu tiên phòng đã đặt, kèm phương án dự phòng để Maniac Haunt không bao giờ bị kẹt).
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
                // Hai biến dự phòng lần lượt cho phòng không phải Hầm Rượu/Sảnh Foyer và bất kỳ phòng nào khác Hầm Rượu.
                RoomZone anyNonCellarNonFoyer = null;
                RoomZone anyNonCellar = null;

                // Duyệt qua toàn bộ phòng đã đặt trên bản đồ để tìm phòng ưu tiên theo thứ tự.
                foreach (RoomZone r in graph.AllRooms)
                {
                    if (r == null) continue;
                    // Chuẩn hóa tên phòng để so sánh chính xác.
                    string norm = VietnameseLocalization.NormalizeRoomKey(r.roomName);
                    if (norm == "armory") armory = r;
                    else if (norm == "kitchen") kitchen = r;
                    else if (norm != "winecellar")
                    {
                        // Lưu lại phòng hợp lệ đầu tiên không phải Foyer và không phải Hầm Rượu.
                        if (!r.IsSafeFoyerZone && anyNonCellarNonFoyer == null)
                            anyNonCellarNonFoyer = r;
                        // Lưu lại phòng hợp lệ đầu tiên khác Hầm Rượu.
                        if (anyNonCellar == null)
                            anyNonCellar = r;
                    }
                }

                // Chọn phòng theo thứ tự ưu tiên: Armory -> Kitchen -> phòng thường -> phòng khác Hầm Rượu -> phòng đầu tiên.
                chosenRoom = armory ?? kitchen ?? anyNonCellarNonFoyer ?? anyNonCellar ?? graph.AllRooms[0];
            }

            // Nếu đồ thị chưa chọn được phòng thì dùng phòng dự phòng truyền từ ngoài vào.
            if (chosenRoom == null)
                chosenRoom = fallbackRoom;

            // Vẫn không có phòng hợp lệ nào thì thoát an toàn.
            if (chosenRoom == null)
                return null;

            // Lưu phòng đã chọn, sinh vật phẩm chốt khóa bẫy trong phòng đó và làm mới Sổ Nhiệm Vụ.
            maniacTrapPinRoom = chosenRoom;
            activeTrapPinPickup = TrapLockingPinPickup.SpawnInRoom(chosenRoom);
            Debug.Log($"[ScenarioManager] Spawned Maniac Trap Locking Pin in '{chosenRoom.roomName}'.");
            QuestJournalManager.Instance?.NotifyJournalStateChanged();
            // Trả về đối tượng chốt bẫy vừa tạo.
            return activeTrapPinPickup;
        }

        // Bảo đảm Haunt luôn được kích hoạt khi khám phá tới phòng cuối (11/11) nếu trước đó chưa nổ Haunt.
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

            // Xác định phòng làm tâm kích hoạt Haunt (ưu tiên finalRoom, sau đó phòng hiện tại của người chơi, cuối cùng là phòng đầu tiên).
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

            // Ghi cảnh báo và ép kích hoạt Haunt ngay với kịch bản vừa chọn.
            Debug.LogWarning($"[ScenarioManager] Final room reached without Haunt! Forcing Haunt activation ({chosen}).");
            TriggerHaunt(chosen, triggerZone);
        }

        // Gọi khi người chơi vào một phòng Sự Kiện lần đầu.
        // Kích hoạt Haunt khi khám phá đủ 2 phòng Sự Kiện cùng kịch bản HOẶC 2 phòng Sự Kiện khác nhau.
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
                    // Gán thiên hướng thành Ghost để đẩy nhanh kịch bản đang chiếm ưu thế.
                    affinity = ScenarioType.Ghost;
                }
                else
                {
                    // Nếu đang hòa điểm thì chọn ngẫu nhiên 50/50 giữa Ghost và Maniac.
                    affinity = UnityEngine.Random.value < 0.5f ? ScenarioType.Ghost : ScenarioType.Maniac;
                }
            }

            // Thêm tên phòng vào tập đã thăm; thoát sớm nếu phòng sự kiện này đã được tính trước đó.
            if (!visitedEventRoomNames.Add(eventRoom.roomName))
            {
                // Đã từng ghé phòng sự kiện cụ thể này rồi nên không cộng lặp.
                return;
            }

            // Đảm bảo khóa kịch bản tồn tại trong Dictionary trước khi tăng bộ đếm.
            if (!discoveredEventCounts.ContainsKey(affinity))
            {
                discoveredEventCounts[affinity] = 0;
            }

            // Tăng số lượng phòng sự kiện của kịch bản và ghi log tiến độ.
            discoveredEventCounts[affinity]++;
            Debug.Log($"[ScenarioManager] Discovered Event room '{eventRoom.roomName}' (Affinity: {affinity}). Count: {discoveredEventCounts[affinity]}/{requiredEventRooms} (Total distinct events: {visitedEventRoomNames.Count})");

            // Kích hoạt Haunt khi đủ số phòng cùng kịch bản hoặc đủ số phòng sự kiện phân biệt.
            if (discoveredEventCounts[affinity] >= requiredEventRooms || visitedEventRoomNames.Count >= requiredEventRooms)
            {
                TriggerHaunt(affinity, eventRoom);
            }
        }

        // Kích hoạt giai đoạn Haunt theo kịch bản đã chọn khi đạt đủ điều kiện.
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

            // Bước 2: Sinh Boss Haunt và tay sai (đồng thời sinh chốt khóa bẫy nếu là kịch bản Maniac).
            if (HauntSpawnManager.Instance != null)
            {
                HauntSpawnManager.Instance.SpawnHaunt(scenario, triggerRoom);
            }
            if (scenario == ScenarioType.Maniac)
            {
                // Đảm bảo chốt khóa bẫy được đặt trên bản đồ để mở được bẫy Hầm Rượu.
                SpawnManiacTrapPin(triggerRoom);
            }

            // Bước 3: Chuyển trạng thái trò chơi sang Haunt và bật chế độ đánh theo lượt.
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetGamePhase(GamePhase.Haunt);
            }

            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.StartHauntTurns();
            }

            // Phát sự kiện thông báo cho UI, âm thanh và các hệ thống khác chuyển sang Haunt.
            OnHauntTriggered?.Invoke(scenario);
        }

        // Ghi log và phát sự kiện khi người chơi khám phá được một manh mối kịch bản mới.
        public void RevealClue(string clueText)
        {
            Debug.Log($"[ScenarioManager] Clue Revealed: {clueText}");
            // Báo nội dung manh mối cho các listener (ví dụ UI hoặc Sổ Nhiệm Vụ).
            OnScenarioClueRevealed?.Invoke(clueText);
        }

        // Theo dõi liên tục điều kiện thắng/thua riêng của từng kịch bản trong giai đoạn Haunt.
        private void Update()
        {
            // Chỉ kiểm tra khi Haunt đang thực sự diễn ra.
            if (!hauntTriggered || GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.Haunt)
                return;

            // Kiểm tra điều kiện thắng/thua đặc thù theo từng kịch bản.
            if (activeScenario == ScenarioType.Ghost)
            {
                // Lấy thực thể boss Ác Linh đang tồn tại trên bản đồ.
                MonsterStats ghost = HauntSpawnManager.Instance?.SpawnedBoss;
                if (ghost != null)
                {
                    // Điều kiện Ghost 1: Sức Mạnh Linh Hồn đạt 5 => Ác Linh thắng (người chơi thua).
                    if (ghost.SoulPower >= 5)
                    {
                        Debug.LogWarning("[ScenarioManager] Ghost reached 5 Soul Power! Evil triumphs!");
                        GameManager.Instance.TriggerGameOver(Player.StatType.Sanity, "Ác Linh đã tích đủ 5/5 Sức Mạnh Linh Hồn và nuốt chửng dinh thự!");
                    }
                    // Điều kiện Ghost 2: Máu Ác Linh <= 0 => Người chơi thắng!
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
