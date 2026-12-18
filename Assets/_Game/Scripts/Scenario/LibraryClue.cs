using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using HauntedMansion.Core;
using HauntedMansion.Dice;
using HauntedMansion.Player;

namespace HauntedMansion.Scenario
{
    // Quản lý cuốn cổ thư manh mối trong Thư Viện, cho phép người chơi kiểm tra Sanity để giải mã mật mã
    public class LibraryClue : MonoBehaviour
    {
        // Các trạng thái vòng đời khi tương tác với manh mối Thư Viện
        public enum ClueState
        {
            // Sẵn sàng để người chơi điều tra
            Available,
            // Đang trong lúc tung xúc xắc kiểm tra Tinh Thần (Sanity)
            Rolling,
            // Đã tung thất bại lần trước nhưng có thể thử lại
            Failed,
            // Đã thu thập xong manh mối
            Collected
        }

        [SerializeField] private RoomZone libraryRoom; // Tham chiếu tới vùng phòng Thư Viện nơi đặt cổ thư manh mối.
        [SerializeField] private int requiredSanityRoll = 3; // Ngưỡng điểm Sanity tối thiểu (3) cần tung đạt để giải mã cổ thư.
        [SerializeField] private BoxCollider2D interactionZone; // Vùng trigger bao quanh bàn sách để nhận biết người chơi lại gần.
        [SerializeField] private SpriteRenderer clueVisual; // Hình ảnh hiển thị cuốn cổ thư và ánh sáng gợi ý trong phòng.

        public const string ClueText = "MANH MỐI MẬT MÃ: Cuốn cổ thư hé lộ bí thuật đối phó các thực thể trong dinh thự — nghi lễ phong ấn tại Phòng Gương cần đủ 3 vật phẩm kết hợp với mật mã này; còn chiếc đèn chùm sắt ở Hầm Rượu là khắc tinh duy nhất của Kẻ Sát Nhân."; // Hằng số nội dung manh mối tiết lộ cách đánh bại Ghost và Maniac.
        private readonly List<Collider2D> zoneHits = new List<Collider2D>(); // Danh sách tái sử dụng để dò collider đang chồng vào vùng tương tác.

        public ClueState State { get; private set; } // Trạng thái hiện tại của manh mối (chưa đọc, đang chờ hay đã thu thập).
        public bool IsCollected => State == ClueState.Collected; // Thuộc tính nhanh kiểm tra người chơi đã giải mã xong manh mối chưa.
        public int LastCollectedFrame { get; private set; } = -1; // Lưu số frame vừa nhặt manh mối để tránh phím E kích hoạt trùng vật khác.
        public int RequiredSanityRoll => requiredSanityRoll; // Cho phép các script khác đọc ngưỡng điểm Sanity cần thiết.

        public void Configure(RoomZone room) // Hàm gắn liên kết phòng Thư Viện khi phòng được sinh động vào map.
        {
            libraryRoom = room; // Gán tham chiếu phòng Thư Viện vừa được khởi tạo cho đối tượng.
        }

        // Đánh dấu manh mối Thư Viện đã thu thập khi hoàn tất thông qua sự kiện phòng (Room Event) của Thư Viện
        public void MarkCollectedFromRoomEvent()
        {
            // Nếu đã thu thập rồi thì bỏ qua để không phát sinh thông báo lặp lại
            if (IsCollected)
                return;

            // Chuyển trạng thái sang Collected và ghi nhận frame hiện tại để tránh phím E kích hoạt trùng
            State = ClueState.Collected;
            LastCollectedFrame = Time.frameCount;
            // Ẩn hình ảnh cổ thư trên bàn vì người chơi đã lấy manh mối
            if (clueVisual != null)
                clueVisual.enabled = false;
            // Báo cho ScenarioManager ghi nhận và hiển thị nội dung manh mối mật mã
            ScenarioManager.Instance?.RevealClue(ClueText);
        }

        // Khởi tạo liên kết tới vùng phòng Thư Viện ngay khi đối tượng được nạp
        private void Awake()
        {
            // Tự động dò và lưu tham chiếu RoomZone của phòng Thư Viện
            ResolveLibraryRoom();
        }

        // Dò tìm RoomZone của phòng Thư Viện nếu trường libraryRoom chưa được gán sẵn
        private void ResolveLibraryRoom()
        {
            // Tìm trực tiếp RoomZone ở đối tượng cha; nếu không thấy thì lấy thông qua component RoomPiece cha
            if (libraryRoom == null)
                libraryRoom = GetComponentInParent<RoomZone>() ?? GetComponentInParent<RoomPiece>()?.GetRoomZone();
        }

        // Lắng nghe phím E mỗi frame khi người chơi không bị khóa bởi giao diện modal
        private void Update()
        {
            // Tạm khóa tương tác khi đang mở bảng UI modal (ví dụ xúc xắc hoặc sự kiện)
            if (ModalInputLock.IsInputBlocked)
                return;

            // Nhường quyền cho sự kiện phòng Thư Viện kiểu Betrayal khi sự kiện đó chưa hoàn thành
            if (HauntedMansion.Events.RoomEventManager.Instance != null &&
                !HauntedMansion.Events.RoomEventManager.Instance.IsEventCompleted("Library"))
                return;

            // Kiểm tra người chơi có vừa nhấn phím E trong frame này hay không để thử điều tra
            TryInteract(Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame);
        }

        // Hàm trung gian kiểm tra điều kiện nhấn phím và vùng tương tác trước khi gọi điều tra Thư Viện
        private bool TryInteract(bool interactPressed, int forcedRoll = -1)
        {
            // Chỉ thực hiện điều tra khi có nhấn phím, có vùng interactionZone và việc kiểm tra thành công
            return interactPressed && interactionZone != null && TryInvestigateLibrary(forcedRoll: forcedRoll);
        }

        // Trả về true nếu manh mối này hiện đủ điều kiện để tương tác trực tiếp bằng phím [E]
        // (chưa thu thập, không nhường cho sự kiện phòng Thư Viện chưa xong, và người chơi đang đứng trong interactionZone)
        public bool IsActiveForDirectInteract(PlayerRoomTracker player = null)
        {
            // Loại sớm nếu đang tung xúc xắc, đã nhặt rồi, component đang tắt hoặc thiếu vùng tương tác
            if (State == ClueState.Rolling || IsCollected || !isActiveAndEnabled || interactionZone == null)
                return false;

            // Nếu sự kiện phòng Thư Viện chưa hoàn tất thì không cho tương tác trực tiếp với cổ thư
            if (HauntedMansion.Events.RoomEventManager.Instance != null &&
                !HauntedMansion.Events.RoomEventManager.Instance.IsEventCompleted("Library"))
                return false;

            // Đảm bảo tham chiếu phòng Thư Viện đã được xác định
            ResolveLibraryRoom();
            // Kiểm tra xem có người chơi hợp lệ đang đứng trong vùng interactionZone hay không
            PlayerRoomTracker inZone = FindPlayerInZone(player);
            // Xác nhận người chơi còn tồn tại, PlayerStats đang hoạt động và chưa tử vong
            if (inZone == null || !inZone.TryGetComponent(out PlayerStats stats) || !stats.isActiveAndEnabled || stats.IsDead)
                return false;

            // Mọi điều kiện đều hợp lệ để cho phép nhấn [E] tương tác trực tiếp
            return true;
        }

        // Thực hiện kiểm tra Tinh Thần (Sanity) để giải mã manh mối cổ thư trong Thư Viện
        public bool TryInvestigateLibrary(PlayerRoomTracker player = null, int forcedRoll = -1)
        {
            // Từ chối nếu đang trong lượt tung xúc xắc, đã thu thập xong hoặc script đang không hoạt động
            if (State == ClueState.Rolling || IsCollected || !isActiveAndEnabled)
                return false;

            // Đảm bảo đã có tham chiếu đúng tới phòng Thư Viện
            ResolveLibraryRoom();
            // Nếu có vùng tương tác cụ thể thì lọc lại đúng người chơi đang đứng bên trong vùng đó
            if (interactionZone != null)
                player = FindPlayerInZone(player);

            // Xác nhận người chơi hợp lệ, đang đứng đúng trong phòng Thư Viện, còn sống và component đang bật
            if (player == null || libraryRoom == null || player.CurrentRoom != libraryRoom ||
                !player.isActiveAndEnabled || !player.TryGetComponent(out PlayerStats stats) ||
                !stats.isActiveAndEnabled || stats.IsDead)
                return false;

            // Chuyển sang trạng thái Rolling để chặn các lần kích hoạt chồng lấp trong lúc đang tung xúc xắc
            State = ClueState.Rolling;
            try
            {
                // Số viên xúc xắc được tung bằng chỉ số Tinh Thần (Sanity) hiện tại, tối thiểu là 1 viên
                int diceCount = Mathf.Max(1, stats.Sanity);
                // Dùng kết quả ép buộc (cho test) nếu forcedRoll >= 0, ngược lại tung thật qua DiceSystem
                int roll = forcedRoll >= 0 ? forcedRoll : DiceSystem.RollTotal(diceCount, "Library Sanity Investigation Roll");
                // Ghi log điểm tung được và độ khó yêu cầu
                Debug.Log($"[LibraryClue] Sanity check: {roll} (difficulty {requiredSanityRoll}).", this);

                // Nếu tổng điểm xúc xắc thấp hơn độ khó yêu cầu thì báo thất bại và cho phép thử lại sau
                if (roll < requiredSanityRoll)
                {
                    Debug.Log("[LibraryClue] Sanity check failed. You may try again.", this);
                    return false;
                }

                // Các sự kiện thông báo xúc xắc chạy đồng bộ nên có thể làm thay đổi trạng thái nhân vật hoặc phòng hiện tại
                if (!isActiveAndEnabled || player == null || !player.isActiveAndEnabled ||
                    stats == null || !stats.isActiveAndEnabled || stats.IsDead ||
                    player.CurrentRoom != libraryRoom ||
                    (interactionZone != null && FindPlayerInZone(player) == null))
                    return false;

                // Đánh dấu đã giải mã thành công và lưu frame thu thập để tránh xung đột phím E
                State = ClueState.Collected;
                LastCollectedFrame = Time.frameCount;
                // Ẩn hình ảnh cổ thư trên bản đồ sau khi đã nhặt
                if (clueVisual != null)
                    clueVisual.enabled = false;
                // Thưởng hồi 1 điểm Tinh Thần (Sanity) khi giải mã thành công manh mối
                stats.Heal(StatType.Sanity, 1);
                // Ghi log chúc mừng và chỉ số Sanity mới sau khi hồi phục
                Debug.Log($"[LibraryClue] Clue discovered. Sanity: {stats.Sanity}.", this);
                // Thông báo cho ScenarioManager lưu lại và hiển thị manh mối mật mã
                ScenarioManager.Instance?.RevealClue(ClueText);
                return true;
            }
            finally
            {
                // Nếu kết thúc mà vẫn còn ở trạng thái Rolling (thất bại hoặc bị gián đoạn) thì trả về Failed để cho thử lại
                if (State == ClueState.Rolling)
                    State = ClueState.Failed;
            }
        }

        // Quét hình hộp vật lý 2D quanh vùng interactionZone để tìm người chơi đang đứng trong Thư Viện
        private PlayerRoomTracker FindPlayerInZone(PlayerRoomTracker requiredPlayer)
        {
            // Bỏ qua nếu vùng trigger đang tắt hoặc chưa biết phòng Thư Viện là phòng nào
            if (!interactionZone.isActiveAndEnabled || libraryRoom == null)
                return null;

            // Đồng bộ lại transform để dữ liệu va chạm 2D khớp chính xác với vị trí mới nhất
            Physics2D.SyncTransforms();
            // Tính kích thước thật của vùng hộp trong không gian thế giới dựa theo lossyScale tuyệt đối
            Transform zoneTransform = interactionZone.transform;
            Vector3 scale = zoneTransform.lossyScale;
            Vector2 size = Vector2.Scale(interactionZone.size, new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
            // Bật quét cả trigger collider và dọn sạch danh sách kết quả tái sử dụng
            ContactFilter2D filter = new ContactFilter2D { useTriggers = true };
            zoneHits.Clear();
            // Quét toàn bộ collider 2D đang giao nhau với vùng chữ nhật tương tác
            Physics2D.OverlapBox(zoneTransform.TransformPoint(interactionZone.offset), size,
                zoneTransform.eulerAngles.z, filter, zoneHits);

            // Duyệt qua các collider vừa quét được để tìm người chơi hợp lệ
            foreach (Collider2D hit in zoneHits)
            {
                PlayerRoomTracker candidate = hit.GetComponentInParent<PlayerRoomTracker>();
                // Chọn ứng viên đang hoạt động, ở đúng phòng Thư Viện và khớp requiredPlayer (nếu có chỉ định)
                if (candidate != null && candidate.isActiveAndEnabled && candidate.CurrentRoom == libraryRoom &&
                    (requiredPlayer == null || requiredPlayer == candidate))
                    return candidate;
            }

            // Không tìm thấy người chơi phù hợp trong vùng tương tác
            return null;
        }
    }
}
