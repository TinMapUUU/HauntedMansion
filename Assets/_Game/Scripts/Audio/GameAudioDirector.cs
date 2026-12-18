using System;
using UnityEngine;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Events;
using HauntedMansion.Items;
using HauntedMansion.Map;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

namespace HauntedMansion.Audio
{
    // Đạo diễn âm thanh tập trung theo sự kiện cho các scene gameplay.
    // Nằm dưới [System_Managers] (theo phạm vi scene) và ủy quyền phát âm thanh cho AudioManager (DontDestroyOnLoad).
    public class GameAudioDirector : MonoBehaviour
    {
        public static GameAudioDirector Instance { get; private set; } // Thực thể singleton hiện hành của đạo diễn âm thanh trong scene

        private float nextHeartbeatPollTime = 0f; // Mốc thời gian không tỷ lệ (unscaledTime) tiếp theo được phép cập nhật nhịp tim Boss
        private bool subscribed = false; // Cờ đánh dấu đã đăng ký lắng nghe các sự kiện gameplay hay chưa
        private bool playedEntrySlam = false; // Cờ đảm bảo tiếng sập cửa vào dinh thự chỉ phát đúng một lần

        // Gán thủ công thể hiện singleton GameAudioDirector (hữu ích cho kiểm thử hoặc khởi tạo sớm).
        public static void SetInstance(GameAudioDirector inst)
        {
            Instance = inst; // Cập nhật tham chiếu Instance toàn cục
        }

        // Khởi tạo singleton khi GameObject thức dậy và hủy bản sao trùng lặp.
        private void Awake()
        {
            if (Instance == null) // Nếu chưa có đạo diễn âm thanh nào hoạt động
            {
                Instance = this; // Đăng ký chính đối tượng này làm Instance duy nhất
            }
            else if (Instance != this) // Nếu đã tồn tại một bản sao khác trong scene
            {
                Destroy(gameObject); // Hủy đối tượng thừa để tránh phát trùng lặp âm thanh
            }
        }

        // Khi bắt đầu scene gameplay: đảm bảo AudioManager, đăng ký sự kiện, phát nhạc nền, gió và tiếng sập cửa.
        private void Start()
        {
            if (!Application.isPlaying) // Chỉ chạy khi game thực sự đang ở Play Mode
                return; // Bỏ qua nếu được gọi ngoài chế độ chạy game

            AudioManager audio = AudioManager.EnsureInstance(); // Đảm bảo AudioManager tồn tại và lấy tham chiếu để phát âm thanh
            SubscribeEvents(); // Đăng ký lắng nghe tất cả sự kiện đổi pha, đặt phòng, vật phẩm và kịch bản

            GamePhase phase = GameManager.Instance != null ? GameManager.Instance.CurrentPhase : GamePhase.Exploration; // Lấy pha game hiện tại, mặc định là Khám Phá nếu thiếu GameManager
            SyncMusicForPhase(phase); // Đồng bộ nhạc nền (BGM) tương ứng với pha hiện tại
            audio.PlayAmbience(SoundId.Amb_MansionWind); // Phát âm thanh nền tiếng gió rít trong dinh thự

            if (phase == GamePhase.Exploration && !playedEntrySlam) // Nếu bắt đầu ở pha Khám Phá và chưa phát tiếng sập cửa
            {
                playedEntrySlam = true; // Đánh dấu đã phát để không lặp lại tiếng sập cửa
                audio.PlaySfx(SoundId.Sfx_Door_SlamEntry); // Phát hiệu ứng cửa lớn đóng sầm khi vừa bước vào dinh thự
            }
        }

        // Dọn dẹp đăng ký sự kiện, dừng âm thanh lặp và giải phóng singleton khi đối tượng bị hủy.
        private void OnDestroy()
        {
            UnsubscribeEvents(); // Gỡ toàn bộ listener sự kiện để tránh rò rỉ hoặc gọi vào đối tượng đã hủy
            if (AudioManager.Instance != null) // Kiểm tra AudioManager còn tồn tại trước khi dừng âm
            {
                AudioManager.Instance.StopHeartbeat(); // Dừng tiếng nhịp tim cảnh báo Boss
                AudioManager.Instance.StopLoopSfx(); // Dừng các hiệu ứng âm thanh đang lặp khác
            }
            if (Instance == this) // Chỉ xóa tham chiếu toàn cục nếu chính đối tượng này đang giữ Instance
            {
                Instance = null; // Đặt lại Instance về null để scene sau khởi tạo mới sạch sẽ
            }
        }

        // Mỗi khung hình: đảm bảo đã đăng ký sự kiện và định kỳ 0.35s cập nhật tiếng nhịp tim theo khoảng cách Boss.
        private void Update()
        {
            if (!Application.isPlaying) // Bỏ qua khi không ở Play Mode
                return; // Tránh chạy logic âm thanh trong Edit Mode

            if (!subscribed) // Nếu lần trước chưa kịp đăng ký vì manager khác chưa khởi tạo
            {
                SubscribeEvents(); // Thử đăng ký lại các sự kiện gameplay
            }

            if (Time.unscaledTime < nextHeartbeatPollTime) // Chưa tới chu kỳ kiểm tra tiếp theo
                return; // Tránh quét đồ thị tìm đường và cập nhật nhịp tim mỗi frame gây tốn hiệu năng

            nextHeartbeatPollTime = Time.unscaledTime + 0.35f; // Hẹn lần kiểm tra tiếp theo sau 0.35 giây thực (không bị ảnh hưởng timeScale)
            UpdateBossProximityHeartbeat(); // Tính khoảng cách Boss và điều chỉnh nhịp tim tương ứng
        }

        // Đăng ký lắng nghe các sự kiện từ GameManager, ScenarioManager, phòng, sự kiện và túi đồ.
        public void SubscribeEvents()
        {
            if (subscribed) // Tránh đăng ký chồng nhiều lần khi hàm được gọi lại
                return; // Thoát sớm nếu đã đăng ký đủ

            if (GameManager.Instance != null) // Đăng ký đổi pha game (Khám Phá / Ám Ảnh / Thắng / Thua)
            {
                GameManager.Instance.OnGamePhaseChanged -= HandleGamePhaseChanged; // Gỡ trước để đảm bảo không trùng handler
                GameManager.Instance.OnGamePhaseChanged += HandleGamePhaseChanged; // Gắn handler đổi nhạc và tắt tiếng tim khi kết thúc game
            }

            if (ScenarioManager.Instance != null) // Đăng ký các sự kiện thuộc kịch bản Ám Ảnh
            {
                ScenarioManager.Instance.OnHauntTriggered -= HandleHauntTriggered; // Gỡ handler cũ trước khi đăng ký lại
                ScenarioManager.Instance.OnHauntTriggered += HandleHauntTriggered; // Nghe thời điểm bùng phát Ám Ảnh

                ScenarioManager.Instance.OnScenarioClueRevealed -= HandleClueRevealed; // Gỡ handler cũ trước khi đăng ký lại
                ScenarioManager.Instance.OnScenarioClueRevealed += HandleClueRevealed; // Nghe thời điểm tìm ra manh mối

                ScenarioManager.Instance.OnManiacTrapPinCollected -= HandleTrapPinCollected; // Gỡ handler cũ trước khi đăng ký lại
                ScenarioManager.Instance.OnManiacTrapPinCollected += HandleTrapPinCollected; // Nghe thời điểm nhặt chốt khóa bẫy Kẻ Sát Nhân
            }

            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>(); // Tìm bộ quản lý đặt phòng trong scene
            if (rpm != null) // Nếu tìm thấy bộ quản lý đặt phòng
            {
                rpm.OnRoomPlaced -= HandleRoomPlaced; // Gỡ handler cũ để tránh trùng
                rpm.OnRoomPlaced += HandleRoomPlaced; // Phát tiếng đặt phòng trầm khi mở phòng mới

                rpm.OnMansionLockdown -= HandleMansionLockdown; // Gỡ handler cũ để tránh trùng
                rpm.OnMansionLockdown += HandleMansionLockdown; // Phát tiếng phong tỏa khi đạt giới hạn phòng
            }

            if (RoomEventManager.Instance != null) // Đăng ký kết quả xử lý sự kiện phòng
            {
                RoomEventManager.Instance.OnRoomEventResolved -= HandleRoomEventResolved; // Gỡ handler cũ trước khi đăng ký lại
                RoomEventManager.Instance.OnRoomEventResolved += HandleRoomEventResolved; // Phát âm thanh thưởng hoặc phạt sau sự kiện phòng
            }

            if (RandomMansionEventManager.Instance != null) // Đăng ký kết quả xử lý lá bài sự kiện ngẫu nhiên
            {
                RandomMansionEventManager.Instance.OnRandomCardResolved -= HandleRandomCardResolved; // Gỡ handler cũ trước khi đăng ký lại
                RandomMansionEventManager.Instance.OnRandomCardResolved += HandleRandomCardResolved; // Phát âm thanh qua ải hoặc thất bại của lá bài
            }

            if (InventoryManager.Instance != null) // Đăng ký sự kiện người chơi đánh rơi vật phẩm xuống phòng
            {
                InventoryManager.Instance.OnItemDroppedToRoom -= HandleItemDropped; // Gỡ handler cũ trước khi đăng ký lại
                InventoryManager.Instance.OnItemDroppedToRoom += HandleItemDropped; // Phát tiếng vật phẩm rơi lạch cạch
            }

            subscribed = true; // Đánh dấu hoàn tất đăng ký sự kiện
        }

        // Hủy đăng ký toàn bộ các sự kiện gameplay đã gắn trước đó.
        private void UnsubscribeEvents()
        {
            if (!subscribed) // Nếu chưa đăng ký thì không cần hủy
                return; // Thoát sớm

            if (GameManager.Instance != null) // Gỡ sự kiện đổi pha game nếu GameManager còn tồn tại
            {
                GameManager.Instance.OnGamePhaseChanged -= HandleGamePhaseChanged; // Hủy lắng nghe đổi pha
            }

            if (ScenarioManager.Instance != null) // Gỡ các sự kiện kịch bản nếu ScenarioManager còn tồn tại
            {
                ScenarioManager.Instance.OnHauntTriggered -= HandleHauntTriggered; // Hủy nghe bùng phát Ám Ảnh
                ScenarioManager.Instance.OnScenarioClueRevealed -= HandleClueRevealed; // Hủy nghe lộ manh mối
                ScenarioManager.Instance.OnManiacTrapPinCollected -= HandleTrapPinCollected; // Hủy nghe nhặt chốt bẫy
            }

            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>(); // Tìm lại bộ quản lý đặt phòng để gỡ sự kiện
            if (rpm != null) // Nếu đối tượng vẫn còn trong scene
            {
                rpm.OnRoomPlaced -= HandleRoomPlaced; // Hủy nghe sự kiện đặt phòng
                rpm.OnMansionLockdown -= HandleMansionLockdown; // Hủy nghe sự kiện phong tỏa dinh thự
            }

            if (RoomEventManager.Instance != null) // Gỡ sự kiện hoàn tất phòng sự kiện
            {
                RoomEventManager.Instance.OnRoomEventResolved -= HandleRoomEventResolved; // Hủy nghe kết quả sự kiện phòng
            }

            if (RandomMansionEventManager.Instance != null) // Gỡ sự kiện lá bài ngẫu nhiên
            {
                RandomMansionEventManager.Instance.OnRandomCardResolved -= HandleRandomCardResolved; // Hủy nghe kết quả lá bài ngẫu nhiên
            }

            if (InventoryManager.Instance != null) // Gỡ sự kiện rơi vật phẩm
            {
                InventoryManager.Instance.OnItemDroppedToRoom -= HandleItemDropped; // Hủy nghe tiếng rơi vật phẩm
            }

            subscribed = false; // Đặt lại cờ để có thể đăng ký lại nếu đối tượng được kích hoạt tiếp
        }

        // Xử lý khi pha game thay đổi: đồng bộ nhạc nền và dừng nhịp tim khi thắng/thua.
        private void HandleGamePhaseChanged(GamePhase phase)
        {
            SyncMusicForPhase(phase); // Chuyển hoặc tắt nhạc nền phù hợp pha mới
            if (phase == GamePhase.Victory || phase == GamePhase.GameOver) // Nếu trận đấu đã kết thúc
            {
                AudioManager.Instance?.StopHeartbeat(); // Tắt ngay tiếng tim đập dồn dập
                AudioManager.Instance?.StopLoopSfx(); // Tắt mọi hiệu ứng âm thanh đang lặp
            }
        }

        // Chọn và phát nhạc nền (BGM) đúng với từng pha game và kịch bản Boss.
        private void SyncMusicForPhase(GamePhase phase)
        {
            if (AudioManager.Instance == null) // Kiểm tra an toàn trước khi gọi AudioManager
                return; // Thoát sớm nếu thiếu hệ thống âm thanh

            switch (phase) // Rẽ nhánh theo pha hiện tại của ván chơi
            {
                case GamePhase.Exploration: // Pha Khám Phá ban đầu
                    AudioManager.Instance.PlayBgm(SoundId.Bgm_Exploration, 0.9f); // Phát nhạc nền Khám Phá với tốc độ chuyển êm 0.9s
                    break; // Kết thúc nhánh Khám Phá
                case GamePhase.Haunt: // Pha Ám Ảnh khi Boss xuất hiện
                    ScenarioType scenario = ScenarioManager.Instance != null ? ScenarioManager.Instance.ActiveScenario : ScenarioType.Maniac; // Xác định kịch bản đang kích hoạt, mặc định Maniac nếu thiếu manager
                    SoundId hauntBgm = scenario == ScenarioType.Ghost ? SoundId.Bgm_Haunt_Ghost : SoundId.Bgm_Haunt_Maniac; // Chọn nhạc Ác Linh hoặc Kẻ Sát Nhân tương ứng
                    AudioManager.Instance.PlayBgm(hauntBgm, 0.75f); // Phát nhạc nền Ám Ảnh với fade 0.75s
                    break; // Kết thúc nhánh Ám Ảnh
                case GamePhase.Victory: // Pha Chiến Thắng
                case GamePhase.GameOver: // Pha Thất Bại
                    AudioManager.Instance.StopBgm(1.1f); // Tắt dần nhạc nền trong 1.1s để nhường âm thanh kết thúc
                    break; // Kết thúc nhánh kết thúc trận
            }
        }

        // Phát tiếng báo hiệu bùng phát Ám Ảnh và chuyển sang nhạc nền kịch bản Boss tương ứng.
        private void HandleHauntTriggered(ScenarioType scenario)
        {
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Haunt_Trigger); // Phát tiếng chuông/hiệu ứng kinh dị đánh dấu bắt đầu Haunt
            SoundId hauntBgm = scenario == ScenarioType.Ghost ? SoundId.Bgm_Haunt_Ghost : SoundId.Bgm_Haunt_Maniac; // Chọn đúng bản nhạc nền theo loại Boss
            AudioManager.Instance?.PlayBgm(hauntBgm, 0.85f); // Chuyển nhạc nền sang bản nhạc rượt đuổi với fade 0.85s
        }

        // Phát hiệu ứng âm thanh khi người chơi tìm được manh mối kịch bản.
        private void HandleClueRevealed(string _)
        {
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Clue_Found); // Phát âm thanh khám phá manh mối bí ẩn
        }

        // Phát hiệu ứng nhặt đồ khi người chơi thu thập được chốt khóa bẫy Kẻ Sát Nhân.
        private void HandleTrapPinCollected()
        {
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Item_Pickup); // Phát tiếng nhặt vật phẩm thành công
        }

        private void HandleRoomPlaced(RoomDefinition _, RoomPiece __) // Hàm lắng nghe sự kiện đặt phòng mới thành công để phát tiếng động tương ứng.
        {
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Room_PlaceThud); // Phát hiệu ứng âm thanh tiếng đặt phòng trầm nặng xuống mặt bàn.
        }

        private void HandleMansionLockdown() // Hàm lắng nghe sự kiện phong tỏa dinh thự ở mốc đủ 11 phòng.
        {
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Mansion_Lockdown); // Phát hiệu ứng tiếng sập tường đóng kín toàn bộ các cửa còn lại.
        }

        private void HandleRoomEventResolved(RoomEventOutcomeResult outcome) // Hàm phát âm thanh phản hồi tốt hay xấu sau khi xử lý xong sự kiện phòng.
        {
            if (AudioManager.Instance == null) // Kiểm tra an toàn xem AudioManager có tồn tại trước khi phát tiếng không.
                return; // Thoát sớm nếu thiếu AudioManager để tránh lỗi NullReferenceException.

            if (outcome.statDelta > 0) // Nếu sự kiện cộng thêm chỉ số có lợi cho người chơi
            {
                AudioManager.Instance.PlaySfx(SoundId.Sfx_Event_BuffGood); // Phát âm thanh chúc phúc / tăng chỉ số tích cực
            }
            else if (outcome.statDelta < 0 || outcome.triggeredCryptSpikes) // Nếu bị trừ chỉ số hoặc dính bẫy gai Hầm Mộ
            {
                AudioManager.Instance.PlaySfx(SoundId.Sfx_Event_CurseBad); // Phát âm thanh nguyền rủa / dính đòn tiêu cực
            }
            else // Trường hợp trung lập không tăng giảm chỉ số và không dính bẫy
            {
                AudioManager.Instance.PlaySfx(SoundId.Sfx_Event_BuffGood, 0.65f); // Phát âm thanh nhẹ nhàng hơn ở mức âm lượng 65%
            }
        }

        // Phát âm thanh phản hồi sau khi giải quyết xong một lá bài sự kiện ngẫu nhiên trong dinh thự.
        private void HandleRandomCardResolved(RandomMansionCardResult card)
        {
            if (AudioManager.Instance == null) // Kiểm tra an toàn AudioManager có sẵn sàng không
                return; // Thoát sớm để tránh lỗi NullReferenceException

            if (card.passed) // Nếu người chơi vượt qua thử thách xúc xắc của lá bài
            {
                AudioManager.Instance.PlaySfx(SoundId.Sfx_Event_BuffGood); // Phát tiếng thành công tích cực
            }
            else // Nếu người chơi thất bại thử thách của lá bài
            {
                AudioManager.Instance.PlaySfx(SoundId.Sfx_Event_CurseBad); // Phát tiếng xui xẻo / chịu phạt
            }
        }

        // Phát hiệu ứng tiếng đồ vật rơi xuống sàn khi người chơi đánh rơi trang bị vào phòng.
        private void HandleItemDropped(ItemData _, RoomZone __)
        {
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Item_DropClatter); // Phát âm thanh lạch cạch khi vật phẩm chạm nền
        }

        // Cập nhật cường độ tiếng nhịp tim dồn dập dựa trên khoảng cách số phòng giữa người chơi và Boss.
        private void UpdateBossProximityHeartbeat()
        {
            if (AudioManager.Instance == null) // Nếu chưa có hệ thống âm thanh thì bỏ qua
                return; // Thoát sớm

            if (GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.Haunt) // Chỉ phát tiếng tim đập khi đang ở pha Ám Ảnh
            {
                AudioManager.Instance.StopHeartbeat(); // Tắt nhịp tim ngoài pha Ám Ảnh
                return; // Kết thúc hàm
            }

            if (UIManager.Instance != null && UIManager.Instance.BossProximityView != null && UIManager.Instance.BossProximityView.IsDistanceBadgeVisible) // Ưu tiên dùng khoảng cách đã tính sẵn từ giao diện cảnh báo Boss nếu đang hiển thị
            {
                AudioManager.Instance.SetHeartbeatIntensity(UIManager.Instance.BossProximityView.LastRoomDistance); // Điều chỉnh cường độ tiếng tim đập theo khoảng cách Boss từ thanh cảnh báo UI.
                return; // Thoát sớm vì đã lấy được khoảng cách trực tiếp từ giao diện cảnh báo Boss.
            }

            MonsterStats boss = HauntSpawnManager.Instance != null ? HauntSpawnManager.Instance.SpawnedBoss : null; // Lấy thông tin Boss đang xuất hiện trên bản đồ từ HauntSpawnManager.
            PlayerRoomTracker tracker = FindAnyObjectByType<PlayerRoomTracker>(); // Tìm component theo dõi vị trí phòng hiện tại của người chơi.
            if (boss == null || boss.Health <= 0 || tracker == null || tracker.CurrentRoom == null || boss.CurrentRoom == null || MansionGraph.Instance == null) // Kiểm tra nếu Boss đã chết hoặc thiếu thông tin vị trí để tính khoảng cách.
            {
                AudioManager.Instance.StopHeartbeat(); // Tắt âm thanh nhịp tim đập vì Boss không còn hoạt động hoặc chưa rõ vị trí.
                return; // Thoát hàm vì không cần phát nhịp tim cảnh báo lúc này.
            }

            int dist = MansionGraph.Instance.GetRoomDistance(tracker.CurrentRoom, boss.CurrentRoom); // Tính số phòng ngắn nhất giữa người chơi và Boss qua đồ thị BFS.
            AudioManager.Instance.SetHeartbeatIntensity(dist); // Cập nhật độ nhanh và lớn của tiếng tim đập dựa trên khoảng cách vừa tính.
        }
    }
}
