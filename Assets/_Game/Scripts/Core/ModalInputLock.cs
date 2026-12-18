using System;
using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Scenario;

namespace HauntedMansion.Core
{
    // Bộ điều phối khóa input toàn cục cho các hộp thoại modal.
    // Đảm bảo Khay xúc xắc, Thư sự kiện phòng, Hộp thoại bắn tầm xa, Sổ nhiệm vụ [Tab],
    // Bản đồ nhỏ phóng to [M] và Micro-Challenge không chồng lấn hay lọt phím WASD / [E] / [R] / [Space].
    public static class ModalInputLock // Lớp tĩnh quản lý khóa input toàn cục khi có popup hoặc hộp thoại đang mở
    {
        public const string DiceTray = "DiceTray"; // Tên khóa định danh cho khay tung xúc xắc
        public const string RoomEventLetter = "RoomEventLetter"; // Tên khóa định danh cho bức thư sự kiện phòng
        public const string RangedShootPrompt = "RangedShootPrompt"; // Tên khóa định danh cho hộp thoại xác nhận bắn súng tầm xa
        public const string QuestBook = "QuestBook"; // Tên khóa định danh cho sổ tay nhiệm vụ đang mở
        public const string ExpandedMinimap = "ExpandedMinimap"; // Tên khóa định danh cho bản đồ nhỏ phóng to toàn màn hình
        public const string MicroChallenge = "MicroChallenge"; // Tên khóa định danh cho hộp thoại thử thách phản xạ / giải đố

        private static readonly HashSet<string> activeModals = new HashSet<string>(StringComparer.Ordinal); // Tập hợp lưu tên các modal đang mở (không trùng, phân biệt hoa thường)
        private static int lastReleaseFrame = -1; // Lưu số frame cuối vừa đóng modal để tránh lọt phím sang gameplay cùng frame
        private static int lastEscapeConsumedFrame = -1; // Lưu frame đã dùng phím Esc đóng modal, tránh bật nhầm menu Pause ngay lúc đó

        public static bool IsAnyModalOpen => activeModals.Count > 0; // Trả về true nếu hiện có ít nhất một hộp thoại modal đang mở
        public static bool IsInputBlocked => IsAnyModalOpen || (Application.isPlaying && lastReleaseFrame == Time.frameCount); // Chặn input gameplay khi có modal mở hoặc vừa mới đóng ngay trong frame hiện tại
        public static int ActiveModalCount => activeModals.Count; // Trả về tổng số hộp thoại modal hiện đang mở
        public static bool WasEscapeConsumedThisFrame => Application.isPlaying && lastEscapeConsumedFrame == Time.frameCount; // Trả về true nếu phím Esc đã được modal dùng trong frame hiện tại

        // Đánh dấu phím Esc đã được tiêu thụ trong frame hiện tại để menu Pause không mở nhầm.
        public static void MarkEscapeConsumedThisFrame()
        {
            // Chỉ ghi nhận số frame khi game đang chạy (Play Mode).
            if (Application.isPlaying)
                lastEscapeConsumedFrame = Time.frameCount; // Lưu chỉ số frame hiện tại vào biến theo dõi phím Esc.
        }

        // Sự kiện phát ra khi trạng thái khóa input tổng đổi từ mở sang khóa (true) hoặc ngược lại (false).
        public static event Action<bool> OnLockStateChanged;

        // Kiểm tra một modal cụ thể (theo modalId) có đang mở hay không.
        public static bool IsModalOpen(string modalId)
        {
            // Bỏ qua chuỗi rỗng/null, rồi tra xem modalId có nằm trong tập đang mở không.
            return !string.IsNullOrEmpty(modalId) && activeModals.Contains(modalId);
        }

        // Kiểm tra có bất kỳ modal nào KHÁC modalId đang mở hay không.
        public static bool IsOtherModalOpen(string modalId)
        {
            // Không có modal nào mở thì chắc chắn không có modal khác.
            if (activeModals.Count == 0)
                return false;
            // Nếu chỉ có đúng 1 modal mở và nó chính là modalId được hỏi thì trả về false.
            if (activeModals.Count == 1 && !string.IsNullOrEmpty(modalId) && activeModals.Contains(modalId))
                return false;
            // Các trường hợp còn lại nghĩa là có ít nhất một modal khác đang mở.
            return true;
        }

        // Đăng ký khóa input cho một modal vừa mở.
        public static void Acquire(string modalId)
        {
            // Không xử lý nếu mã định danh modal rỗng hoặc null.
            if (string.IsNullOrEmpty(modalId))
                return;

            // Ghi nhận trạng thái khóa trước khi thêm để chỉ phát sự kiện khi chuyển từ không khóa sang khóa.
            bool wasLocked = activeModals.Count > 0;
            // Thêm modalId vào tập hợp; nếu thêm mới thành công và trước đó chưa bị khóa thì đồng bộ khóa di chuyển.
            if (activeModals.Add(modalId) && !wasLocked)
            {
                SyncPlayerMovementLock(); // Khóa di chuyển của nhân vật ngay khi modal đầu tiên mở.
                OnLockStateChanged?.Invoke(true); // Thông báo cho các hệ thống khác biết input đã bị khóa.
            }
        }

        // Gỡ khóa input cho một modal vừa đóng.
        public static void Release(string modalId)
        {
            // Bỏ qua nếu mã định danh modal rỗng hoặc null.
            if (string.IsNullOrEmpty(modalId))
                return;

            // Chỉ xử lý khi modalId thực sự đang có mặt trong tập activeModals.
            if (activeModals.Remove(modalId))
            {
                // Lưu lại frame đóng modal trong lúc chơi để chặn lọt phím sang gameplay ở cùng frame.
                if (Application.isPlaying)
                {
                    lastReleaseFrame = Time.frameCount;
                }

                // Khi không còn modal nào mở nữa thì đồng bộ lại khóa di chuyển và phát sự kiện mở khóa.
                if (activeModals.Count == 0)
                {
                    SyncPlayerMovementLock(); // Mở khóa di chuyển nếu không còn điều kiện khóa khác.
                    OnLockStateChanged?.Invoke(false); // Thông báo rằng toàn bộ modal đã đóng.
                }
            }
        }

        // Xóa toàn bộ khóa modal đang tồn tại (dùng khi reset scene hoặc kết thúc màn).
        public static void ReleaseAll()
        {
            // Đặt lại cờ tiêu thụ phím Esc.
            lastEscapeConsumedFrame = -1;
            // Nếu không có modal nào đang mở thì chỉ xóa lastReleaseFrame rồi thoát sớm.
            if (activeModals.Count == 0)
            {
                lastReleaseFrame = -1;
                return;
            }

            // Dọn sạch tập modal và đặt lại frame đóng gần nhất.
            activeModals.Clear();
            lastReleaseFrame = -1;
            SyncPlayerMovementLock(); // Đồng bộ lại trạng thái khóa di chuyển của nhân vật.
            OnLockStateChanged?.Invoke(false); // Phát sự kiện thông báo đã gỡ hết khóa modal.
        }

        // Đồng bộ trạng thái khóa di chuyển của PlayerMovement dựa trên modal và các trạng thái gameplay khác.
        public static void SyncPlayerMovementLock()
        {
            // Tìm component PlayerMovement trong scene hiện tại.
            PlayerMovement movement = UnityEngine.Object.FindAnyObjectByType<PlayerMovement>();
            // Không tìm thấy người chơi thì thoát sớm để tránh lỗi null.
            if (movement == null)
                return;

            // Mặc định khóa nếu đang có ít nhất một modal mở.
            bool shouldLock = activeModals.Count > 0;

            // Nếu chưa bị modal khóa thì kiểm tra thêm các tình huống gameplay bắt buộc đứng yên.
            if (!shouldLock)
            {
                // Khóa di chuyển khi game đã ở trạng thái thua (GameOver) hoặc thắng (Victory).
                if (GameManager.Instance != null &&
                    (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                     GameManager.Instance.CurrentPhase == GamePhase.Victory))
                {
                    shouldLock = true;
                }

                // Khóa di chuyển trong lượt của quái vật (MonsterTurn).
                if (TurnManager.Instance != null && TurnManager.Instance.CurrentPhase == TurnPhase.MonsterTurn)
                {
                    shouldLock = true;
                }

                // Khóa di chuyển khi bẫy hầm rượu đang thả lồng/rơi xuống.
                if (WineCellarTrap.IsAnyTrapDropping)
                {
                    shouldLock = true;
                }

                // Tìm bộ đặt phòng; nếu người chơi đang ở chế độ đặt phòng mới thì cũng khóa di chuyển.
                RoomPlacementManager rpm = UnityEngine.Object.FindAnyObjectByType<RoomPlacementManager>();
                if (rpm != null && rpm.IsPlacing)
                {
                    shouldLock = true;
                }
            }

            // Áp dụng kết quả khóa/mở khóa xuống PlayerMovement.
            movement.SetMovementLocked(shouldLock);
        }
    }
}
