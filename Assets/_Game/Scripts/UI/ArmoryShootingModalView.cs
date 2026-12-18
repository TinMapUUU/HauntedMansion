using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using HauntedMansion.Audio;
using HauntedMansion.Core;
using HauntedMansion.Player;

namespace HauntedMansion.UI
{
    // Cấu trúc lưu kết quả đánh giá một phát bắn xuyên tâm qua hai vong hồn canh gác trong Kho Vũ Khí.
    public struct PiercingShotResult
    {
        public bool hitMonster1; // Đạn đã chạm trúng vong hồn thứ nhất (làn gần) hay chưa
        public bool hitMonster2; // Đạn đã chạm trúng vong hồn thứ hai (làn xa) hay chưa
        public bool reachedMonster1; // Độ dài mũi tên nạp lực có vươn tới làn 1 hay không
        public bool reachedMonster2; // Độ dài mũi tên nạp lực có vươn tới làn 2 hay không
        public float clampedLength; // Chiều dài đường đạn thực tế sau khi kẹp trong giới hạn 1/2 phòng
        public bool HitBoth => hitMonster1 && hitMonster2; // Trả về true chỉ khi xuyên trúng cả hai vong hồn cùng một phát bắn
    }

    // Màn hình thử thách mở khóa Súng Lục Bạc tại Kho Vũ Khí ("Kho Vũ Khí") — 0% xúc xắc.
    // Hai vong hồn canh gác tuần tra lên xuống ngược pha trên hai làn song song ở nửa trái căn phòng.
    // - Di chuyển chuột theo chiều dọc (hoặc W/S / Lên/Xuống) để nhắm cao/thấp.
    // - Giữ [E] để kéo cần gạt bên trái và vươn mũi tên ngắm xanh chuối mờ (giới hạn chặt đúng 1/2 chiều rộng phòng).
    // - Thả [E] để bắn một phát xuyên tâm; căn thẳng hàng trúng CẢ 2 vong hồn để nhận Súng Lục Bạc!
    public class ArmoryShootingModalView : MonoBehaviour
    {
        public const float ArenaWidth = 700f; // Chiều rộng khung mô phỏng đấu trường Kho Vũ Khí (px)
        public const float ArenaHeight = 320f; // Chiều cao khung mô phỏng đấu trường (px)
        public const float MaxHalfRoomLength = ArenaWidth * 0.5f; // 350px = đúng 1/2 chiều rộng phòng (tầm bắn tối đa)
        public const float ShooterX = -324f; // Tọa độ X cố định của xạ thủ sát mép trái
        public const float MuzzleX = -296f; // Tọa độ X đầu nòng súng nơi mũi tên và viên đạn bắt đầu bay ra
        public const float Lane1X = -175f; // Tọa độ X ray trượt của vong hồn canh gác thứ nhất
        public const float Lane2X = -20f; // Tọa độ X ray trượt của vong hồn canh gác thứ hai
        public const float HitRadius = 28f; // Bán kính sai số theo trục Y tính là trúng đích
        public const float TrackHalfHeight = 118f; // Nửa biên độ chuyển động dọc của hai vong hồn trên ray
        public const float ChargeDurationSeconds = 1.05f; // Thời gian giữ phím [E] để kéo đầy 100% lực cần gạt

        private GameObject overlayRoot; // Đối tượng gốc của lớp phủ modal toàn màn hình
        private RectTransform arenaRect; // Khung chữ nhật đấu trường dùng để quy đổi tọa độ chuột
        private Canvas rootCanvas; // Canvas cha để biết renderMode khi đổi tọa độ màn hình sang local
        private TMP_Text titleText; // Dòng tiêu đề chính của thử thách
        private TMP_Text subtitleText; // Dòng hướng dẫn điều khiển chuột và phím [E]
        private TMP_Text statusText; // Dòng thông báo trạng thái/phản hồi sau mỗi phát bắn
        private TMP_Text shotsLeftText; // Bộ đếm số viên đạn còn lại trong lượt thử
        private TMP_Text leverPctText; // Nhãn hiển thị phần trăm kéo cần gạt bên trái

        private RectTransform shooterRect; // RectTransform biểu tượng xạ thủ chạy dọc mép trái
        private RectTransform aimArrowRect; // RectTransform mũi tên ngắm xanh chuối co giãn theo lực kéo
        private Image aimArrowImage; // Image của mũi tên ngắm để đổi độ trong suốt khi đang nạp lực
        private RectTransform bulletRect; // RectTransform viên đạn bạc xuyên tâm khi bay
        private Image bulletImage; // Image hiển thị viên đạn bạc

        private RectTransform leverArmRect; // RectTransform thanh nối tay cầm của cần gạt
        private RectTransform leverHandleRect; // RectTransform núm đỏ kéo lên/xuống của cần gạt
        private RectTransform leverFillRect; // RectTransform cột năng lượng xanh trong rãnh cần gạt

        private RectTransform monster1Rect; // RectTransform vong hồn canh gác trên làn 1
        private Image monster1Image; // Image của vong hồn 1 để đổi màu khi thẳng hàng hoặc trúng đạn
        private RectTransform monster2Rect; // RectTransform vong hồn canh gác trên làn 2
        private Image monster2Image; // Image của vong hồn 2 để đổi màu khi thẳng hàng hoặc trúng đạn

        private Button retryButton; // Nút thử lại xuất hiện khi hết đạn
        private Button closeButton; // Nút đóng/để sau rút lui khỏi thử thách

        private PlayerStats activeStats; // Tham chiếu chỉ số người chơi để tính số đạn và trừ Tinh Thần khi thua
        private Action<bool> onCompleted; // Callback trả kết quả thắng (true) hoặc hủy (false) cho bên gọi
        private bool isShowing = false; // Cờ đánh dấu modal đang mở
        private bool isResolvingShot = false; // Cờ khóa input khi viên đạn đang bay và hiển thị kết quả
        private bool isAttemptEnded = false; // Cờ đánh dấu đã bắn hết đạn trong lượt thử này
        private bool waitForInitialERelease = false; // Chặn kích hoạt nạp lực ngay nếu người chơi còn đè phím [E] từ lúc mở rương
        private bool isCharging = false; // Cờ đánh dấu người chơi đang giữ phím [E] nạp lực
        private float charge01 = 0f; // Mức nạp lực chuẩn hóa từ 0 đến 1
        private float shooterY = 0f; // Tọa độ dọc hiện tại của xạ thủ và nòng súng
        private float simTime = 0f; // Đồng hồ mô phỏng dao động của hai vong hồn (không phụ thuộc timeScale)
        private float monster1Y = 60f; // Vị trí dọc hiện tại của vong hồn 1
        private float monster2Y = -60f; // Vị trí dọc hiện tại của vong hồn 2
        private int shotsLeft = 4; // Số phát bắn còn lại trong lượt thử hiện tại
        private int maxShotsPerAttempt = 4; // Số phát bắn tối đa mỗi lượt (tăng lên 5 nếu Sức Mạnh >= 4)
        private int openedFrame = -1; // Frame mở modal nhằm bỏ qua input thừa đúng trong frame đó
        private Coroutine shotRoutine; // Coroutine xử lý đường bay và đánh giá phát bắn

        private static Sprite ghostGuardSprite; // Sprite pixel vong hồn canh gác tạo một lần và dùng chung

        // Cho biết màn hình thử thách bắn súng hiện đang mở và active hay không.
        public bool IsShowing => isShowing && overlayRoot != null && overlayRoot.activeSelf;

        // Hàm thuần (tĩnh) đánh giá đường đạn xuyên tâm xem có vươn tới và trúng vong hồn 1, vong hồn 2 hay không.
        public static PiercingShotResult EvaluatePiercingShot(
            float shooterYPos,
            float chargedLength,
            float maxHalfRoomLen,
            float muzzleXPos,
            float l1X,
            float m1Y,
            float l2X,
            float m2Y,
            float hitRad)
        {
            float clamped = Mathf.Clamp(chargedLength, 0f, Mathf.Max(0f, maxHalfRoomLen)); // Kẹp chặt tầm bắn trong khoảng [0, nửa chiều rộng phòng]
            float tipX = muzzleXPos + clamped; // Tọa độ X xa nhất mà viên đạn vươn tới
            bool reach1 = tipX >= l1X - 4f; // Cho phép dung sai 4px để kiểm tra đạn đã chạm làn 1 chưa
            bool reach2 = tipX >= l2X - 4f; // Cho phép dung sai 4px để kiểm tra đạn đã chạm làn 2 chưa
            bool hit1 = reach1 && Mathf.Abs(m1Y - shooterYPos) <= hitRad; // Trúng mục tiêu 1 nếu vươn tới làn và sai lệch Y nằm trong bán kính trúng
            bool hit2 = reach2 && Mathf.Abs(m2Y - shooterYPos) <= hitRad; // Trúng mục tiêu 2 nếu vươn tới làn và sai lệch Y nằm trong bán kính trúng

            return new PiercingShotResult // Trả về gói kết quả chi tiết phục vụ phản hồi UI và test tự động
            {
                hitMonster1 = hit1, // Cờ trúng vong hồn 1
                hitMonster2 = hit2, // Cờ trúng vong hồn 2
                reachedMonster1 = reach1, // Cờ đạn đủ lực tới làn 1
                reachedMonster2 = reach2, // Cờ đạn đủ lực tới làn 2
                clampedLength = clamped // Chiều dài thực tế sau khi kẹp giới hạn
            };
        }

        // Khởi tạo toàn bộ cây giao diện modal thử thách bắn xuyên tâm Kho Vũ Khí bằng code.
        public void Initialize(Transform canvasParent, TMP_FontAsset font)
        {
            if (overlayRoot != null) // Tránh dựng lặp lại giao diện nếu đã khởi tạo trước đó
                return; // Thoát sớm

            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset; // Chọn font truyền vào hoặc dự phòng font mặc định của TMP
            rootCanvas = canvasParent != null ? canvasParent.GetComponentInParent<Canvas>() : null; // Tìm Canvas gốc để tính đúng tọa độ chuột

            overlayRoot = new GameObject("ArmoryShooting_Overlay"); // Tạo lớp phủ nền tối phủ toàn màn hình
            overlayRoot.transform.SetParent(canvasParent, false); // Gắn vào Canvas cha
            RectTransform rootRt = overlayRoot.AddComponent<RectTransform>(); // Thêm RectTransform kéo giãn full màn hình
            rootRt.anchorMin = Vector2.zero; // Neo góc dưới trái ở (0,0)
            rootRt.anchorMax = Vector2.one; // Neo góc trên phải ở (1,1)
            rootRt.offsetMin = Vector2.zero; // Xóa lề dưới trái
            rootRt.offsetMax = Vector2.zero; // Xóa lề trên phải

            Image dim = overlayRoot.AddComponent<Image>(); // Thêm nền đen mờ phía sau khung thử thách
            dim.color = new Color(0.02f, 0.02f, 0.05f, 0.86f); // Màu xanh đen mờ 86% giúp tập trung vào bảng chơi

            // Khung thẻ phong cách Gothic (880 x 560)
            GameObject card = CreatePanel(overlayRoot.transform, "Card", Vector2.zero, new Vector2(880f, 560f), new Color(0.11f, 0.12f, 0.16f, 0.98f)); // Tạo nền khung chính giữa màn hình
            AddOutline(card, new Color(0.56f, 0.44f, 0.24f, 1f), 3f); // Viền đồng vàng dày 3px quanh thẻ

            titleText = CreateText(card.transform, "Title", activeFont, 32, TextAlignmentOptions.Center, // Tạo nhãn tiêu đề trên cùng
                new Color(0.96f, 0.84f, 0.48f, 1f), new Vector2(0f, 240f), new Vector2(820f, 42f)); // Căn giữa với màu vàng sáng
            titleText.text = "THỬ THÁCH KHO VŨ KHÍ — BẮN XUYÊN TÂM KÉP"; // Gán tiêu đề tiếng Việt

            subtitleText = CreateText(card.transform, "Subtitle", activeFont, 21, TextAlignmentOptions.Center, // Tạo dòng phụ hướng dẫn cách chơi
                new Color(0.84f, 0.86f, 0.90f, 1f), new Vector2(0f, 200f), new Vector2(830f, 40f)); // Căn giữa ngay dưới tiêu đề
            subtitleText.text = "Di chuyển CHUỘT lên/xuống để nhắm  |  Giữ [E] kéo cần gạt nạp lực (tối đa 1/2 phòng)  |  Thả [E] bắn xuyên cả 2 quái!"; // Ghi rõ thao tác chuột và phím [E]

            shotsLeftText = CreateText(card.transform, "ShotsLeft", activeFont, 22, TextAlignmentOptions.Right, // Tạo nhãn đếm số đạn còn lại góc phải trên đấu trường
                new Color(0.65f, 0.95f, 0.48f, 1f), new Vector2(280f, 162f), new Vector2(260f, 30f)); // Căn phải màu xanh lá sáng

            // Bảng cần gạt bên hông trái của đấu trường
            GameObject leverBox = CreatePanel(card.transform, "LeverPanel", new Vector2(-372f, -6f), new Vector2(102f, 320f), new Color(0.08f, 0.09f, 0.12f, 1f)); // Tạo hộp chứa cần gạt nạp lực
            AddOutline(leverBox, new Color(0.36f, 0.38f, 0.46f, 1f), 2f); // Viền xám xanh dày 2px

            TMP_Text leverTitle = CreateText(leverBox.transform, "LeverTitle", activeFont, 19, TextAlignmentOptions.Center, // Tiêu đề phía trên cần gạt
                new Color(0.95f, 0.82f, 0.45f, 1f), new Vector2(0f, 134f), new Vector2(96f, 34f)); // Căn giữa phía trên hộp cần gạt
            leverTitle.text = "CẦN GẠT [E]"; // Gán chữ chỉ dẫn phím giữ

            // Rãnh trượt của cần gạt
            CreatePanel(leverBox.transform, "Slot", new Vector2(-14f, 0f), new Vector2(12f, 196f), new Color(0.03f, 0.03f, 0.05f, 1f)); // Rãnh đen dọc bên trong cần gạt
            GameObject fillPanel = CreatePanel(leverBox.transform, "LeverFill", new Vector2(-14f, -96f), new Vector2(10f, 0f), new Color(0.55f, 1f, 0.22f, 0.9f)); // Thanh năng lượng xanh chuối dâng lên theo lực
            leverFillRect = fillPanel.GetComponent<RectTransform>(); // Lưu RectTransform để cập nhật chiều cao mỗi frame
            leverFillRect.pivot = new Vector2(0.5f, 0f); // Đặt điểm neo ở đáy để thanh chỉ cao lên phía trên
            leverFillRect.anchoredPosition = new Vector2(-14f, -96f); // Đặt chân thanh nằm sát đáy rãnh trượt

            // Tay cầm và núm đỏ của cần gạt
            GameObject armGo = CreatePanel(leverBox.transform, "LeverArm", new Vector2(6f, -96f), new Vector2(46f, 8f), new Color(0.62f, 0.66f, 0.74f, 1f)); // Thanh kim loại nối từ rãnh ra núm nắm
            leverArmRect = armGo.GetComponent<RectTransform>(); // Lưu tham chiếu để trượt theo mức lực
            GameObject knobGo = CreatePanel(leverBox.transform, "LeverKnob", new Vector2(22f, -96f), new Vector2(26f, 22f), new Color(0.84f, 0.20f, 0.22f, 1f)); // Núm nắm màu đỏ thẫm nổi bật
            AddOutline(knobGo, new Color(0.96f, 0.84f, 0.45f, 1f), 2f); // Viền vàng quanh núm cần gạt
            leverHandleRect = knobGo.GetComponent<RectTransform>(); // Lưu tham chiếu để cập nhật cao độ theo charge01

            leverPctText = CreateText(leverBox.transform, "LeverPct", activeFont, 19, TextAlignmentOptions.Center, // Nhãn phần trăm lực ở đáy hộp cần gạt
                new Color(0.75f, 1f, 0.45f, 1f), new Vector2(0f, -132f), new Vector2(96f, 40f)); // Căn giữa dưới rãnh trượt

            // Khung đấu trường phòng (700 x 320 -> MaxHalfRoomLength = 350px)
            GameObject arenaGo = CreatePanel(card.transform, "ArenaBox", new Vector2(54f, -6f), new Vector2(ArenaWidth, ArenaHeight), new Color(0.06f, 0.07f, 0.09f, 1f)); // Tạo nền đấu trường tối
            AddOutline(arenaGo, new Color(0.42f, 0.45f, 0.56f, 1f), 2f); // Viền thép bao quanh đấu trường
            arenaRect = arenaGo.GetComponent<RectTransform>(); // Lưu RectTransform để tính tọa độ local khi rê chuột

            // Vùng tô sáng nửa trái phòng để phân biệt rõ khu vực tầm bắn tối đa
            CreatePanel(arenaGo.transform, "LeftHalfZone", new Vector2(-ArenaWidth * 0.25f, 0f), new Vector2(ArenaWidth * 0.5f, ArenaHeight - 4f), new Color(0.10f, 0.14f, 0.12f, 0.45f)); // Phủ sắc xanh rêu nhạt cho nửa trái

            // Vạch nét đứt dọc ở giữa phòng (x = 0 — ranh giới cứng 1/2 chiều rộng phòng)
            for (int i = -6; i <= 6; i++) // Tạo chuỗi vạch ngắn dọc từ dưới lên trên
            {
                if (i % 2 == 0) continue; // Bỏ qua các bước chẵn để tạo hiệu ứng nét đứt
                CreatePanel(arenaGo.transform, $"MidDash_{i}", new Vector2(0f, i * 24f), new Vector2(3f, 14f), new Color(0.55f, 1f, 0.22f, 0.35f)); // Vẽ một đoạn vạch xanh chuối mờ
            }
            TMP_Text midCapLabel = CreateText(arenaGo.transform, "MidLabel", activeFont, 16, TextAlignmentOptions.Center, // Nhãn đánh dấu giới hạn 1/2 phòng
                new Color(0.65f, 0.95f, 0.45f, 0.72f), new Vector2(0f, 144f), new Vector2(180f, 24f)); // Đặt ngay trên đầu đường nét đứt giữa phòng
            midCapLabel.text = "GIỚI HẠN 1/2 PHÒNG"; // Nội dung nhắc giới hạn tầm bắn

            // Hai ray trượt dọc song song cho hai vong hồn tuần tra ngược pha
            CreatePanel(arenaGo.transform, "Rail1", new Vector2(Lane1X, 0f), new Vector2(4f, TrackHalfHeight * 2f + 24f), new Color(0.24f, 0.26f, 0.34f, 0.6f)); // Ray dọc thứ nhất tại Lane1X
            CreatePanel(arenaGo.transform, "Rail2", new Vector2(Lane2X, 0f), new Vector2(4f, TrackHalfHeight * 2f + 24f), new Color(0.24f, 0.26f, 0.34f, 0.6f)); // Ray dọc thứ hai tại Lane2X

            // Khung minh họa rương phần thưởng Súng Lục Bạc ở nửa phải đấu trường
            GameObject chestMark = CreatePanel(arenaGo.transform, "ChestGoal", new Vector2(265f, 0f), new Vector2(56f, 56f), new Color(0.45f, 0.32f, 0.14f, 0.9f)); // Ô vuông nâu vàng đại diện rương súng
            AddOutline(chestMark, new Color(0.95f, 0.78f, 0.32f, 1f), 2f); // Viền vàng kim cho rương thưởng
            TMP_Text chestLabel = CreateText(arenaGo.transform, "ChestLabel", activeFont, 18, TextAlignmentOptions.Center, // Nhãn tên phần thưởng dưới rương
                new Color(0.96f, 0.84f, 0.46f, 1f), new Vector2(265f, -44f), new Vector2(140f, 28f)); // Căn giữa dưới biểu tượng rương
            chestLabel.text = "SÚNG LỤC BẠC"; // Ghi rõ phần thưởng sẽ nhận được

            // Mũi tên ngắm màu xanh chuối mờ gắn tại đầu nòng (pivot trái-giữa để kéo dài sang phải)
            GameObject arrowGo = new GameObject("LimeAimArrow"); // Tạo object mũi tên ngắm
            arrowGo.transform.SetParent(arenaGo.transform, false); // Gắn làm con của đấu trường
            aimArrowRect = arrowGo.AddComponent<RectTransform>(); // Gắn RectTransform để chỉnh vị trí Y và độ dài X
            aimArrowRect.pivot = new Vector2(0f, 0.5f); // Neo ở mép trái giữa để kéo dài tự nhiên từ nòng súng
            aimArrowRect.anchoredPosition = new Vector2(MuzzleX, 0f); // Đặt gốc mũi tên đúng vị trí đầu nòng
            aimArrowRect.sizeDelta = new Vector2(36f, 26f); // Kích thước ngắn mặc định khi chưa nạp lực
            aimArrowImage = arrowGo.AddComponent<Image>(); // Gắn Image hiển thị sprite mũi tên
            aimArrowImage.sprite = PixelArtUIGenerator.GetLimeAimArrowSprite(); // Lấy sprite mũi tên xanh chuối pixel
            aimArrowImage.type = Image.Type.Sliced; // Dùng chế độ 9-slice để kéo dài không méo đầu mũi tên
            aimArrowImage.raycastTarget = false; // Tắt bắt raycast để không cản sự kiện chuột

            // Biểu tượng xạ thủ ở mép trái đấu trường
            GameObject shooterGo = CreatePanel(arenaGo.transform, "ShooterIcon", new Vector2(ShooterX, 0f), new Vector2(34f, 24f), new Color(0.84f, 0.76f, 0.56f, 1f)); // Khối đại diện xạ thủ
            AddOutline(shooterGo, new Color(0.14f, 0.10f, 0.08f, 1f), 2f); // Viền tối giúp rõ hình dạng trên nền đen
            shooterRect = shooterGo.GetComponent<RectTransform>(); // Lưu tham chiếu để di chuyển theo trục Y

            // Viên đạn bạc xuyên tâm (ẩn cho đến khi người chơi thả [E] bắn)
            GameObject bulletGo = CreatePanel(arenaGo.transform, "PiercingBullet", new Vector2(MuzzleX, 0f), new Vector2(26f, 8f), new Color(0.92f, 0.98f, 1f, 1f)); // Tạo vệt đạn màu bạc sáng
            AddOutline(bulletGo, new Color(0.55f, 1f, 0.22f, 1f), 1.5f); // Viền ánh xanh chuối tạo cảm giác đạn xuyên
            bulletRect = bulletGo.GetComponent<RectTransform>(); // Lưu RectTransform để dịch chuyển viên đạn trong coroutine
            bulletImage = bulletGo.GetComponent<Image>(); // Lưu Image tham chiếu
            bulletGo.SetActive(false); // Ẩn viên đạn khi chưa bắn

            // Hai vong hồn canh gác di chuyển ngược pha trên hai làn song song
            Sprite targetSprite = GetGhostGuardSprite(); // Tạo hoặc lấy sprite vong hồn dùng chung
            GameObject m1Go = new GameObject("MonsterWarden1"); // Tạo vong hồn làn 1
            m1Go.transform.SetParent(arenaGo.transform, false); // Gắn vào đấu trường
            monster1Rect = m1Go.AddComponent<RectTransform>(); // Gắn RectTransform điều khiển tọa độ Y
            monster1Rect.anchoredPosition = new Vector2(Lane1X, 0f); // Đặt lên ray làn 1
            monster1Rect.sizeDelta = new Vector2(46f, 46f); // Kích thước hiển thị 46x46px
            monster1Image = m1Go.AddComponent<Image>(); // Gắn Image vẽ sprite vong hồn
            monster1Image.sprite = targetSprite; // Gán sprite vong hồn pixel
            monster1Image.preserveAspect = true; // Giữ nguyên tỉ lệ vuông của sprite
            monster1Image.raycastTarget = false; // Không chặn thao tác chuột

            GameObject m2Go = new GameObject("MonsterWarden2"); // Tạo vong hồn làn 2
            m2Go.transform.SetParent(arenaGo.transform, false); // Gắn vào đấu trường
            monster2Rect = m2Go.AddComponent<RectTransform>(); // Gắn RectTransform điều khiển tọa độ Y
            monster2Rect.anchoredPosition = new Vector2(Lane2X, 0f); // Đặt lên ray làn 2
            monster2Rect.sizeDelta = new Vector2(46f, 46f); // Kích thước hiển thị 46x46px
            monster2Image = m2Go.AddComponent<Image>(); // Gắn Image vẽ sprite vong hồn
            monster2Image.sprite = targetSprite; // Dùng chung sprite với vong hồn 1
            monster2Image.preserveAspect = true; // Giữ nguyên tỉ lệ vuông
            monster2Image.raycastTarget = false; // Không chặn thao tác chuột

            statusText = CreateText(card.transform, "Status", activeFont, 23, TextAlignmentOptions.Center, // Nhãn phản hồi kết quả bên dưới đấu trường
                new Color(0.95f, 0.92f, 0.85f, 1f), new Vector2(0f, -196f), new Vector2(820f, 38f)); // Căn giữa rộng 820px

            retryButton = CreateButton(card.transform, "RetryBtn", activeFont, // Tạo nút thử lại khi hết đạn
                "[R] THỬ LẠI", new Color(0.18f, 0.42f, 0.22f, 1f), Color.white, // Nền xanh lá, chữ trắng
                new Vector2(-120f, -242f), new Vector2(210f, 44f)); // Đặt lệch trái ở hàng nút dưới cùng
            retryButton.onClick.AddListener(ResetAttempt); // Gắn sự kiện click đặt lại lượt thử mới

            closeButton = CreateButton(card.transform, "CloseBtn", activeFont, // Tạo nút đóng/rút lui khỏi thử thách
                "[Esc] ĐỂ SAU", new Color(0.32f, 0.24f, 0.20f, 1f), new Color(0.95f, 0.90f, 0.80f, 1f), // Nền nâu trầm, chữ kem
                new Vector2(120f, -242f), new Vector2(210f, 44f)); // Đặt lệch phải đối xứng nút thử lại
            closeButton.onClick.AddListener(() => CancelAndClose()); // Gắn sự kiện click đóng modal và báo hủy

            overlayRoot.SetActive(false); // Ẩn modal cho đến khi hàm Show được gọi
        }

        // Mở màn hình thử thách bắn súng Kho Vũ Khí, khóa input gameplay và đặt lại số đạn theo chỉ số người chơi.
        public void Show(PlayerStats stats, Action<bool> completedCallback)
        {
            if (overlayRoot == null) // Nếu giao diện chưa được khởi tạo thì tự động hoàn thành an toàn để tránh kẹt game
            {
                completedCallback?.Invoke(true); // Gọi callback báo thành công dự phòng
                return; // Thoát sớm
            }

            activeStats = stats; // Lưu tham chiếu chỉ số người chơi
            onCompleted = completedCallback; // Lưu callback thông báo khi thắng hoặc hủy
            maxShotsPerAttempt = (stats != null && stats.Might >= 4) ? 5 : 4; // Người chơi Sức Mạnh >= 4 được thưởng thêm 1 viên đạn (5 viên)

            overlayRoot.SetActive(true); // Hiện lớp phủ modal
            overlayRoot.transform.SetAsLastSibling(); // Đưa modal lên trên cùng của Canvas
            isShowing = true; // Đánh dấu đang hiển thị
            openedFrame = Time.frameCount; // Ghi nhận frame mở để tránh đọc nhầm phím trong cùng frame
            waitForInitialERelease = Keyboard.current != null && Keyboard.current.eKey.isPressed; // Nếu đang giữ phím [E] từ lúc mở rương thì chờ thả tay trước khi nạp lực
            ModalInputLock.Acquire(ModalInputLock.MicroChallenge); // Khóa điều khiển nhân vật và tương tác nền bên ngoài
            ResetAttempt(); // Đặt lại đạn, trạng thái và giao diện về ban đầu
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Book_Open); // Phát tiếng mở bảng thử thách
        }

        // Ẩn modal thử thách, dừng coroutine đang chạy, nhả khóa input và tùy chọn gọi callback hủy.
        public void Hide(bool notifyCancel = false)
        {
            if (shotRoutine != null) // Nếu có coroutine đường đạn đang chạy dở
            {
                StopCoroutine(shotRoutine); // Dừng coroutine ngay để không cập nhật UI đã ẩn
                shotRoutine = null; // Xóa tham chiếu coroutine
            }

            bool wasOpen = isShowing; // Ghi nhớ modal trước đó có thực sự đang mở không
            isShowing = false; // Đặt lại cờ hiển thị
            isCharging = false; // Hủy trạng thái đang kéo cần gạt
            isResolvingShot = false; // Mở cờ xử lý phát bắn
            Action<bool> cb = notifyCancel ? onCompleted : null; // Chỉ giữ callback nếu cần báo hủy ra ngoài
            onCompleted = null; // Xóa callback lưu trữ để tránh gọi lặp lần hai

            if (overlayRoot != null) // Ẩn lớp phủ giao diện nếu tồn tại
                overlayRoot.SetActive(false); // Tắt GameObject modal

            ModalInputLock.Release(ModalInputLock.MicroChallenge); // Giải phóng khóa input cho nhân vật gameplay
            if (wasOpen && cb != null) // Chỉ gọi callback hủy khi trước đó modal đang thực sự mở
                cb.Invoke(false); // Báo kết quả thất bại/đã hủy cho bên gọi
        }

        // Khi object bị tắt đột ngột thì đóng sạch modal (không gửi callback hủy thừa).
        private void OnDisable()
        {
            if (isShowing) // Nếu modal vẫn đang mở lúc OnDisable chạy
                Hide(notifyCancel: false); // Ẩn modal và nhả khóa input an toàn
        }

        // Đảm bảo nhả khóa ModalInputLock nếu modal bị phá hủy khi đang mở.
        private void OnDestroy()
        {
            if (isShowing) // Nếu chưa kịp gọi Hide trước khi Destroy
                ModalInputLock.Release(ModalInputLock.MicroChallenge); // Tránh để kẹt khóa input toàn game
        }

        // Phát tiếng click nút và đóng modal ở trạng thái người chơi chủ động rút lui.
        private void CancelAndClose()
        {
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Ui_Click); // Phát âm thanh nhấn nút UI
            Hide(notifyCancel: true); // Đóng modal và thông báo hủy về bên gọi
        }

        // Đặt lại toàn bộ trạng thái một lượt thử mới (số đạn, lực kéo, vị trí súng, giao diện).
        private void ResetAttempt()
        {
            if (shotRoutine != null) // Hủy coroutine đường đạn cũ nếu còn tồn tại
            {
                StopCoroutine(shotRoutine); // Dừng coroutine
                shotRoutine = null; // Xóa tham chiếu
            }
            isResolvingShot = false; // Cho phép người chơi tương tác lại
            isAttemptEnded = false; // Mở khóa khỏi trạng thái hết đạn
            isCharging = false; // Chưa giữ phím nạp lực
            charge01 = 0f; // Đặt thanh lực về 0%
            shotsLeft = maxShotsPerAttempt; // Nạp đầy số viên đạn cho lượt thử
            simTime = 0f; // Đưa bộ đếm hoạt ảnh vong hồn về 0
            shooterY = 0f; // Đưa nòng súng về chính giữa theo trục dọc

            if (bulletRect != null) bulletRect.gameObject.SetActive(false); // Ẩn viên đạn bạc
            if (monster1Image != null) monster1Image.color = Color.white; // Trả màu mặc định cho vong hồn 1
            if (monster2Image != null) monster2Image.color = Color.white; // Trả màu mặc định cho vong hồn 2
            if (retryButton != null) retryButton.gameObject.SetActive(false); // Ẩn nút thử lại vì vừa mới bắt đầu

            statusText.text = "Rê chuột căn 2 vong hồn thẳng hàng, giữ [E] kéo cần gạt rồi thả [E] để bắn!"; // Hiển thị hướng dẫn ban đầu
            statusText.color = new Color(0.95f, 0.92f, 0.85f, 1f); // Đổi màu chữ về kem sáng mặc định
            UpdateHudWidgets(); // Đồng bộ lại vị trí súng, mũi tên, cần gạt và số đạn ngay lập tức
        }

        // Mỗi khung hình: xử lý phím Esc đóng modal, cho hai vong hồn chuyển động ngược pha, cập nhật ngắm và nạp lực cần gạt.
        private void Update()
        {
            if (!isShowing) // Bỏ qua toàn bộ khi modal đang ẩn
                return; // Thoát sớm

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !isResolvingShot) // Cho phép nhấn Esc để thoát khi không đang bay đạn
            {
                ModalInputLock.MarkEscapeConsumedThisFrame(); // Đánh dấu đã dùng phím Esc trong frame này để tránh mở menu pause chồng lên
                CancelAndClose(); // Đóng modal và báo hủy
                return; // Thoát sớm
            }

            if (Application.isPlaying && openedFrame == Time.frameCount) // Bỏ qua xử lý input ngay tại frame đầu vừa mở modal
                return; // Tránh nuốt phím E/Esc vừa bấm từ bên ngoài

            // Di chuyển 2 vong hồn song song ngược pha, tạm dừng khi đang đóng băng xử lý phát bắn hoặc đã hết đạn
            if (!isResolvingShot && !isAttemptEnded)
            {
                simTime += Time.unscaledDeltaTime; // Cộng thời gian thực không bị ảnh hưởng bởi Time.timeScale
                monster1Y = Mathf.Sin(simTime * 2.15f) * TrackHalfHeight; // Vong hồn 1 dao động nhanh theo hàm sin
                monster2Y = Mathf.Sin(-simTime * 1.55f + 0.75f) * TrackHalfHeight; // Vong hồn 2 dao động ngược pha và lệch nhịp để tạo cửa sổ giao nhau
                if (monster1Rect != null) monster1Rect.anchoredPosition = new Vector2(Lane1X, monster1Y); // Cập nhật tọa độ hiển thị vong hồn 1
                if (monster2Rect != null) monster2Rect.anchoredPosition = new Vector2(Lane2X, monster2Y); // Cập nhật tọa độ hiển thị vong hồn 2

                bool alignedNow = Mathf.Abs(monster1Y - monster2Y) <= HitRadius * 1.25f; // Kiểm tra hai vong hồn đang sắp xếp gần thẳng hàng để gợi ý người chơi
                Color targetTint = alignedNow ? new Color(0.84f, 1f, 0.64f, 1f) : Color.white; // Ánh xanh nhạt khi cơ hội bắn xuyên kép xuất hiện
                if (monster1Image != null) monster1Image.color = targetTint; // Nhuộm màu gợi ý lên vong hồn 1
                if (monster2Image != null) monster2Image.color = targetTint; // Nhuộm màu gợi ý lên vong hồn 2
            }

            if (isAttemptEnded) // Khi đã bắn hết đạn thì chỉ chờ người chơi bấm [R] thử lại
            {
                if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame) // Nếu nhấn phím R
                    ResetAttempt(); // Đặt lại lượt thử mới
                return; // Không cho nhắm hoặc bắn thêm khi đã hết đạn
            }

            if (isResolvingShot) // Khi viên đạn đang bay thì tạm khóa điều khiển
                return; // Chờ coroutine bắn kết thúc

            UpdateMouseOrKeyVerticalAim(); // Cập nhật độ cao nòng súng theo chuột hoặc phím mũi tên / W-S
            HandleLeverAndTriggerInput(); // Đọc thao tác giữ/thả phím [E] kéo cần gạt và khai hỏa
            UpdateHudWidgets(); // Đồng bộ lại hình ảnh mũi tên, cần gạt và bộ đếm đạn
        }

        // Cập nhật tọa độ dọc của xạ thủ bằng vị trí con trỏ chuột trên đấu trường hoặc phím W/S và Mũi tên Lên/Xuống.
        private void UpdateMouseOrKeyVerticalAim()
        {
            if (Mouse.current != null && arenaRect != null) // Đọc vị trí chuột nếu có thiết bị chuột và khung đấu trường
            {
                Vector2 mousePos = Mouse.current.position.ReadValue(); // Lấy tọa độ chuột hiện tại trên màn hình
                Camera uiCam = (rootCanvas != null && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay) // Chỉ truyền camera UI khi Canvas không ở chế độ Overlay
                    ? rootCanvas.worldCamera // Dùng camera của Canvas
                    : null; // ScreenSpaceOverlay cần truyền null

                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(arenaRect, mousePos, uiCam, out Vector2 localPt)) // Quy đổi tọa độ màn hình về hệ trục local của đấu trường
                {
                    if (localPt.x >= -ArenaWidth * 0.55f && localPt.x <= ArenaWidth * 0.55f && // Chỉ bám theo chuột khi trỏ nằm trong hoặc sát khung đấu trường
                        localPt.y >= -ArenaHeight * 0.65f && localPt.y <= ArenaHeight * 0.65f) // Kiểm tra biên dọc có nới nhẹ 15%
                    {
                        shooterY = Mathf.Clamp(localPt.y, -TrackHalfHeight - 8f, TrackHalfHeight + 8f); // Kẹp vị trí súng không vượt quá giới hạn ray trượt
                    }
                }
            }

            if (Keyboard.current != null) // Hỗ trợ dự phòng điều khiển nhắm bằng bàn phím
            {
                float dir = 0f; // Hướng dịch chuyển dọc tổng hợp (-1, 0, +1)
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) dir += 1f; // Nhấn W hoặc Mũi tên lên để nâng nòng
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) dir -= 1f; // Nhấn S hoặc Mũi tên xuống để hạ nòng
                if (Mathf.Abs(dir) > 0.01f) // Chỉ cập nhật nếu thực sự có phím được giữ
                {
                    shooterY = Mathf.Clamp(shooterY + dir * 260f * Time.unscaledDeltaTime, -TrackHalfHeight - 8f, TrackHalfHeight + 8f); // Dịch chuyển mượt 260px/s và kẹp trong giới hạn ray
                }
            }
        }

        // Xử lý kéo cần gạt nạp lực khi giữ phím [E] và bắn viên đạn xuyên tâm khi thả [E].
        private void HandleLeverAndTriggerInput()
        {
            if (Keyboard.current == null) // Bỏ qua nếu không nhận được bàn phím
                return; // Thoát sớm

            if (waitForInitialERelease) // Nếu người chơi vẫn đang đè [E] từ lúc mở rương
            {
                if (!Keyboard.current.eKey.isPressed) // Chờ cho đến khi người chơi nhả hẳn phím [E]
                    waitForInitialERelease = false; // Cho phép bắt đầu nạp lực từ lần bấm tiếp theo
                return; // Bỏ qua frame này để tránh tự kéo cần gạt ngay khi mở bảng
            }

            if (Keyboard.current.eKey.isPressed) // Khi đang giữ phím [E]
            {
                if (!isCharging) // Khoảnh khắc bắt đầu kéo cần gạt
                {
                    isCharging = true; // Bật cờ đang nạp lực
                    charge01 = Mathf.Max(charge01, 0.06f); // Khởi điểm tối thiểu 6% để người chơi thấy mũi tên phản hồi ngay
                    AudioManager.Instance?.PlaySfx(SoundId.Sfx_Trap_LeverPull); // Phát tiếng kéo cần gạt cơ khí
                }
                charge01 = Mathf.Clamp01(charge01 + Time.unscaledDeltaTime / ChargeDurationSeconds); // Tăng mức lực mượt theo thời gian thực và chặn ở 100%
            }
            else if (isCharging) // Vừa thả phím [E] sau khi đã nạp lực
            {
                isCharging = false; // Kết thúc trạng thái giữ lực
                float firedLength = charge01 * MaxHalfRoomLength; // Quy đổi % lực sang chiều dài đường đạn (tối đa đúng 1/2 chiều rộng phòng)
                if (firedLength >= 18f) // Nếu lực kéo đủ ngưỡng tối thiểu 18px thì mới khai hỏa
                {
                    shotRoutine = StartCoroutine(ResolvePiercingShotRoutine(firedLength)); // Chạy coroutine hoạt ảnh bay đạn và kiểm tra trúng đích
                }
                else // Lực kéo quá nhẹ do lỡ tay nhấp nhanh
                {
                    charge01 = 0f; // Hủy phát bắn và đặt lại cần gạt mà không trừ đạn
                }
            }
        }

        // Đồng bộ toàn bộ vị trí/kích thước UI của xạ thủ, mũi tên ngắm xanh chuối, cần gạt và nhãn đạn còn lại.
        private void UpdateHudWidgets()
        {
            if (shooterRect != null) // Dịch chuyển biểu tượng xạ thủ dọc mép trái theo shooterY
                shooterRect.anchoredPosition = new Vector2(ShooterX, shooterY); // Giữ nguyên X, cập nhật Y

            if (aimArrowRect != null && aimArrowImage != null) // Cập nhật mũi tên ngắm gắn đầu nòng
            {
                aimArrowRect.anchoredPosition = new Vector2(MuzzleX, shooterY); // Bám theo đầu nòng súng
                float visualLen = isCharging // Chiều dài hiển thị của mũi tên
                    ? Mathf.Max(32f, charge01 * MaxHalfRoomLength) // Khi đang kéo cần: giãn tối đa đến 1/2 phòng
                    : 44f; // Khi nhả nghỉ: hiển thị mũi tên ngắn chỉ hướng
                aimArrowRect.sizeDelta = new Vector2(visualLen, 24f); // Cập nhật chiều dài mũi tên
                aimArrowImage.color = isCharging // Đổi độ đậm nhạt tùy trạng thái
                    ? new Color(1f, 1f, 1f, 0.96f) // Rõ nét gần như hoàn toàn khi đang nạp lực
                    : new Color(1f, 1f, 1f, 0.52f); // Hơi mờ khi đang ngắm chờ
            }

            // Cập nhật vị trí trực quan của cần gạt bên trái và thanh năng lượng
            float leverY = Mathf.Lerp(-96f, 96f, charge01); // Nội suy độ cao tay cầm từ đáy (-96) lên đỉnh (+96) rãnh trượt
            if (leverHandleRect != null) leverHandleRect.anchoredPosition = new Vector2(20f, leverY); // Di chuyển núm đỏ lên/xuống
            if (leverArmRect != null) leverArmRect.anchoredPosition = new Vector2(6f, leverY); // Di chuyển thanh nối theo núm
            if (leverFillRect != null) leverFillRect.sizeDelta = new Vector2(10f, charge01 * 192f); // Kéo chiều cao cột năng lượng xanh trong rãnh 192px
            if (leverPctText != null) // Cập nhật nhãn phần trăm dưới cần gạt
            {
                int pct = Mathf.RoundToInt(charge01 * 100f); // Làm tròn tỷ lệ nạp lực sang số nguyên phần trăm
                leverPctText.text = isCharging ? $"{pct}%\nTỐI ĐA 1/2" : "GIỮ [E]\nNẠP LỰC"; // Hiện % khi đang kéo hoặc gợi ý khi nghỉ
            }

            if (shotsLeftText != null) // Cập nhật nhãn số đạn còn lại và cảnh báo màu đỏ khi chỉ còn <= 1 viên
            {
                shotsLeftText.text = $"Đạn còn lại: {shotsLeft}/{maxShotsPerAttempt}"; // Định dạng số đạn hiện có trên tổng số
                shotsLeftText.color = shotsLeft <= 1 // Đổi màu chữ cảnh báo khẩn cấp khi sắp hết đạn
                    ? new Color(1f, 0.45f, 0.42f, 1f) // Màu đỏ cam cảnh báo
                    : new Color(0.65f, 0.95f, 0.48f, 1f); // Màu xanh lá an toàn
            }
        }

        // Coroutine mô phỏng viên đạn bạc bay nhanh từ nòng súng, kiểm tra xuyên trúng cả 2 vong hồn và xử lý thắng/thua/gợi ý.
        private IEnumerator ResolvePiercingShotRoutine(float chargedLen)
        {
            isResolvingShot = true; // Khóa input trong lúc diễn hoạt phát bắn
            float clampedLen = Mathf.Clamp(chargedLen, 0f, MaxHalfRoomLength); // Đảm bảo tầm bay tuyệt đối không vượt 1/2 phòng
            float endX = MuzzleX + clampedLen; // Tọa độ X điểm dừng của viên đạn
            float shotY = shooterY; // Chụp lại cao độ nòng súng đúng khoảnh khắc thả [E]
            float m1Snapshot = monster1Y; // Chụp lại vị trí vong hồn 1 đúng khoảnh khắc bắn
            float m2Snapshot = monster2Y; // Chụp lại vị trí vong hồn 2 đúng khoảnh khắc bắn

            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Gun_ShotSalt); // Phát âm thanh súng bạc khai hỏa

            if (bulletRect != null) // Hiện viên đạn bạc ở đầu nòng trước khi bay
            {
                bulletRect.gameObject.SetActive(true); // Bật object viên đạn
                bulletRect.anchoredPosition = new Vector2(MuzzleX, shotY); // Đặt tại đầu nòng
            }

            float travelDuration = 0.13f; // Thời gian bay nhanh 0.13s để tạo cảm giác dứt khoát
            float elapsed = 0f; // Bộ đếm thời gian bay đã trôi qua
            while (elapsed < travelDuration) // Nội suy vị trí viên đạn từng frame cho tới điểm dừng
            {
                elapsed += Time.unscaledDeltaTime; // Cộng thời gian thực mỗi frame
                float u = Mathf.Clamp01(elapsed / travelDuration); // Tính hệ số tiến độ bay [0, 1]
                if (bulletRect != null) // Cập nhật tọa độ X viên đạn theo nội suy tuyến tính
                    bulletRect.anchoredPosition = new Vector2(Mathf.Lerp(MuzzleX, endX, u), shotY); // Di chuyển đạn theo đường ngang thẳng
                yield return null; // Chờ sang frame kế tiếp
            }

            if (bulletRect != null) // Ẩn viên đạn khi đã bay hết tầm
                bulletRect.gameObject.SetActive(false); // Tắt object viên đạn

            PiercingShotResult res = EvaluatePiercingShot( // Gọi hàm thuần đánh giá xem đường đạn có xuyên trúng cả 2 mục tiêu không
                shotY, chargedLen, MaxHalfRoomLength, MuzzleX,
                Lane1X, m1Snapshot, Lane2X, m2Snapshot, HitRadius);

            charge01 = 0f; // Đặt lại thanh lực cần gạt về 0 sau khi bắn xong

            if (res.HitBoth) // Chiến thắng thử thách: bắn xuyên trúng cả 2 vong hồn trong một phát
            {
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Hit_SaltGhost); // Phát tiếng đạn bạc trúng linh hồn
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Dice_Win); // Phát âm thanh ăn mừng thành công
                if (monster1Image != null) monster1Image.color = new Color(0.55f, 1f, 0.25f, 1f); // Tô xanh sáng đánh dấu vong hồn 1 bị hạ
                if (monster2Image != null) monster2Image.color = new Color(0.55f, 1f, 0.25f, 1f); // Tô xanh sáng đánh dấu vong hồn 2 bị hạ
                statusText.text = "CHUẨN XÁC! Một phát xuyên thẳng cả 2 vong hồn — Rương Súng Lục Bạc đã mở!"; // Báo thắng bằng tiếng Việt
                statusText.color = new Color(0.60f, 1f, 0.35f, 1f); // Màu xanh lá chiến thắng

                yield return new WaitForSecondsRealtime(0.75f); // Dừng 0.75s thực để người chơi kịp nhìn thành quả

                Action<bool> cb = onCompleted; // Sao lưu callback trước khi Hide xóa tham chiếu
                Hide(notifyCancel: false); // Đóng modal và giải phóng khóa input
                cb?.Invoke(true); // Báo thắng về cho rương Kho Vũ Khí để trao Súng Lục Bạc
                yield break; // Kết thúc coroutine ngay
            }

            shotsLeft = Mathf.Max(0, shotsLeft - 1); // Trừ 1 viên đạn (chặn tối thiểu ở 0)
            isResolvingShot = false; // Mở lại điều khiển nếu còn đạn

            if (shotsLeft > 0) // Nếu vẫn còn đạn thì đưa ra gợi ý chính xác nguyên nhân bắn trượt
            {
                if (res.hitMonster1 && !res.reachedMonster2) // Trúng con trước nhưng kéo lực chưa đủ tới con sau
                {
                    AudioManager.Instance?.PlaySfx(SoundId.Sfx_Hit_RicochetImmune); // Phát tiếng dội đạn
                    statusText.text = "Trúng quái đầu nhưng lực chưa tới quái sau! Hãy giữ [E] lâu hơn gần mức giữa phòng."; // Gợi ý tăng lực kéo cần
                }
                else if (res.hitMonster1 || res.hitMonster2) // Đủ lực nhưng chỉ trúng đúng 1 trong 2 con
                {
                    AudioManager.Instance?.PlaySfx(SoundId.Sfx_Hit_RicochetImmune); // Phát tiếng dội đạn
                    statusText.text = "Mới trúng 1 mục tiêu! Chờ 2 quái giao nhau cùng đường ngang rồi thả [E]."; // Gợi ý canh thời điểm giao nhau
                }
                else if (!res.reachedMonster1) // Lực quá yếu chưa tới cả con gần
                {
                    AudioManager.Instance?.PlaySfx(SoundId.Sfx_Dice_Lose); // Phát tiếng hụt
                    statusText.text = "Lực kéo cần gạt quá ngắn! Hãy giữ [E] để mũi tên xanh chuối vươn qua cả 2 quái."; // Gợi ý giữ [E] lâu hơn
                }
                else // Đủ tầm nhưng nhắm lệch cả 2 con
                {
                    AudioManager.Instance?.PlaySfx(SoundId.Sfx_Dice_Lose); // Phát tiếng hụt
                    statusText.text = "Trượt cả 2 mục tiêu! Di chuột bám theo điểm giao nhau rồi thả [E]."; // Gợi ý bám chuột theo giao điểm
                }
                statusText.color = new Color(1f, 0.78f, 0.38f, 1f); // Đổi màu chữ vàng cam nhắc nhở
            }
            else // Hết sạch đạn: kết thúc lượt thử, phạt nhẹ 1 Tinh Thần (không giết người chơi nếu chỉ còn 1)
            {
                isAttemptEnded = true; // Đóng băng bảng và chờ bấm [R] thử lại hoặc [Esc] rút lui
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Event_CurseBad); // Phát tiếng thất bại ám ảnh
                bool hurt = false; // Ghi nhận có thực sự trừ Tinh Thần hay không
                if (activeStats != null && activeStats.Sanity > 1) // Chỉ trừ Tinh Thần khi lớn hơn 1 để không gây thua oan từ minigame
                {
                    activeStats.TakeDamage(StatType.Sanity, 1); // Trừ 1 điểm Tinh Thần
                    hurt = true; // Đánh dấu đã chịu sát thương Tinh Thần
                }
                statusText.text = hurt // Chọn câu thông báo tùy có bị trừ Tinh Thần hay không
                    ? "Hết đạn thử thách! Vong hồn ám ảnh (-1 Tinh Thần). Nhấn [R] thử lại hoặc [Esc] rút lui." // Thông báo có phạt
                    : "Hết đạn thử thách! Nhấn [R] thử lại hoặc [Esc] để lùi ra."; // Thông báo không phạt vì Tinh Thần đang ở mức 1
                statusText.color = new Color(1f, 0.42f, 0.38f, 1f); // Màu đỏ cảnh báo hết đạn
                if (retryButton != null) retryButton.gameObject.SetActive(true); // Hiện nút [R] Thử Lại
            }
        }

        // Sinh bằng code sprite pixel 24x24 hình vong hồn canh gác mắt đỏ và lưu cache dùng chung.
        private static Sprite GetGhostGuardSprite()
        {
            if (ghostGuardSprite != null) return ghostGuardSprite; // Trả ngay sprite đã tạo trước đó nếu có

            const int w = 24; // Chiều rộng ảnh pixel
            const int h = 24; // Chiều cao ảnh pixel
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point }; // Tạo texture lọc điểm ảnh Point sắc nét
            Color clear = Color.clear; // Nền trong suốt
            Color outline = new Color(0.08f, 0.10f, 0.14f, 1f); // Màu viền xanh đen đậm
            Color body = new Color(0.56f, 0.86f, 0.96f, 0.95f); // Màu thân hồn ma xanh băng sáng
            Color rim = new Color(0.32f, 0.54f, 0.76f, 0.95f); // Màu bóng tối ở nửa phải thân
            Color eye = new Color(0.98f, 0.25f, 0.32f, 1f); // Màu mắt đỏ rực

            for (int y = 0; y < h; y++) // Xóa sạch toàn bộ nền ảnh về trong suốt
                for (int x = 0; x < w; x++) // Quét từng cột pixel
                    tex.SetPixel(x, y, clear); // Đặt pixel trong suốt

            for (int y = 4; y <= 20; y++) // Vẽ hình dáng đầu tròn và vạt áo lượn sóng của vong hồn
            {
                for (int x = 5; x <= 18; x++) // Quét phạm vi ngang của thân ma
                {
                    float dx = (x - 11.5f) / 6.5f; // Tọa độ ngang chuẩn hóa so với tâm đầu
                    float dy = (y - 13f) / 7.2f; // Tọa độ dọc chuẩn hóa so với tâm đầu
                    bool inHead = (y >= 11 && dx * dx + dy * dy <= 1f); // Phần đầu nằm trong hình elip phía trên
                    bool inSkirt = (y < 11 && y >= 5 && Mathf.Abs(x - 11.5f) <= 6.2f && ((x % 3 != 0) || y >= 7)); // Phần tà áo dưới khoét răng cưa mỗi 3 cột
                    if (!inHead && !inSkirt) continue; // Bỏ qua pixel nằm ngoài bóng hình vong hồn

                    bool edge = (x == 5 || x == 18 || y == 20 || (y == 5) || (y >= 15 && dx * dx + dy * dy > 0.78f)); // Xác định pixel thuộc đường viền ngoài
                    tex.SetPixel(x, y, edge ? outline : (x > 13 ? rim : body)); // Tô viền tối, mặt bóng phải hoặc thân sáng
                }
            }

            // Vẽ cặp mắt đỏ rực phát sáng
            tex.SetPixel(9, 14, eye); tex.SetPixel(10, 14, eye); // Con mắt bên trái (2 pixel ngang)
            tex.SetPixel(13, 14, eye); tex.SetPixel(14, 14, eye); // Con mắt bên phải (2 pixel ngang)

            tex.Apply(); // Cập nhật dữ liệu pixel lên GPU
            ghostGuardSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f); // Tạo sprite với tâm giữa và PPU = 16
            return ghostGuardSprite; // Trả về sprite vừa tạo
        }

        // Hàm tiện ích tạo nhanh một panel UI màu phẳng neo ở chính giữa object cha.
        private static GameObject CreatePanel(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name); // Tạo GameObject mới cho panel
            go.transform.SetParent(parent, false); // Gắn vào cha
            RectTransform rt = go.AddComponent<RectTransform>(); // Gắn RectTransform
            rt.anchorMin = new Vector2(0.5f, 0.5f); // Neo giữa
            rt.anchorMax = new Vector2(0.5f, 0.5f); // Neo giữa
            rt.anchoredPosition = pos; // Đặt vị trí cục bộ so với tâm cha
            rt.sizeDelta = size; // Đặt chiều rộng và chiều cao
            Image img = go.AddComponent<Image>(); // Gắn Image tô màu nền
            img.color = color; // Áp màu nền truyền vào
            img.raycastTarget = false; // Tắt raycast vì đây chỉ là hình trang trí
            return go; // Trả về GameObject vừa tạo
        }

        // Hàm tiện ích thêm viền Outline bao quanh một panel UI.
        private static void AddOutline(GameObject go, Color col, float width)
        {
            Outline ol = go.AddComponent<Outline>(); // Gắn component Outline của Unity UI
            ol.effectColor = col; // Gán màu đường viền
            ol.effectDistance = new Vector2(width, -width); // Đặt độ dày viền đều theo hai trục
        }

        // Hàm tiện ích tạo nhãn văn bản TextMeshProUGUI căn giữa anchor, hỗ trợ tự động xuống dòng.
        private static TMP_Text CreateText(
            Transform parent, string name, TMP_FontAsset font, float size,
            TextAlignmentOptions align, Color color, Vector2 pos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name); // Tạo GameObject chứa text
            go.transform.SetParent(parent, false); // Gắn vào object cha
            RectTransform rt = go.AddComponent<RectTransform>(); // Gắn RectTransform
            rt.anchorMin = new Vector2(0.5f, 0.5f); // Neo giữa
            rt.anchorMax = new Vector2(0.5f, 0.5f); // Neo giữa
            rt.anchoredPosition = pos; // Đặt vị trí cục bộ
            rt.sizeDelta = sizeDelta; // Đặt khung bao chữ
            TMP_Text txt = go.AddComponent<TextMeshProUGUI>(); // Gắn component chữ TMP
            if (font != null) txt.font = font; // Chỉ gán font khi hợp lệ
            txt.fontSize = size; // Đặt cỡ chữ
            txt.alignment = align; // Đặt căn lề chữ
            txt.color = color; // Đặt màu chữ
            txt.textWrappingMode = TextWrappingModes.Normal; // Cho phép tự ngắt dòng khi chuỗi dài
            txt.raycastTarget = false; // Không chặn thao tác chuột
            return txt; // Trả về đối tượng chữ vừa tạo
        }

        // Hàm tiện ích tạo nút bấm UI gồm nền Image và nhãn chữ TMP căn giữa bên trong.
        private static Button CreateButton(
            Transform parent, string name, TMP_FontAsset font,
            string label, Color bgColor, Color txtColor, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name); // Tạo GameObject cho nút bấm
            go.transform.SetParent(parent, false); // Gắn vào cha
            RectTransform rt = go.AddComponent<RectTransform>(); // Gắn RectTransform
            rt.anchorMin = new Vector2(0.5f, 0.5f); // Neo giữa
            rt.anchorMax = new Vector2(0.5f, 0.5f); // Neo giữa
            rt.anchoredPosition = pos; // Đặt vị trí nút
            rt.sizeDelta = size; // Đặt kích thước nút
            Image img = go.AddComponent<Image>(); // Gắn ảnh nền (đồng thời nhận raycast click)
            img.color = bgColor; // Gán màu nền nút
            Button btn = go.AddComponent<Button>(); // Gắn component Button
            btn.targetGraphic = img; // Liên kết graphic đổi hiệu ứng khi hover/bấm

            TMP_Text t = CreateText(go.transform, "Label", font, 21, TextAlignmentOptions.Center, txtColor, Vector2.zero, size); // Tạo nhãn chữ căn giữa nút
            t.text = label; // Gán nội dung chữ cho nút
            return btn; // Trả về Button đã sẵn sàng gắn onClick
        }
    }
}
