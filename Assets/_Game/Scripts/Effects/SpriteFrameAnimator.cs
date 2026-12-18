using UnityEngine;

namespace HauntedMansion.Effects
{
    // Bộ hoạt ảnh SpriteRenderer theo từng khung hình, hỗ trợ tùy chọn nhấp nhô nhẹ theo trục Y.
    // Dùng cho đuốc, chậu lửa, nến, bóng ma học giả, gợn nước đài phun, tinh thể/đá hư không trôi nổi
    // và các hoạt ảnh chạy một lần (rương, cần gạt, cửa cổng, bẫy chông).
    public class SpriteFrameAnimator : MonoBehaviour
    {
        // SpriteRenderer đích sẽ được cập nhật sprite theo từng khung hình
        [SerializeField] private SpriteRenderer targetRenderer;
        // Mảng các sprite khung hình dùng để phát hoạt ảnh
        [SerializeField] private Sprite[] frames;
        // Tốc độ phát hoạt ảnh tính theo số khung hình mỗi giây
        [SerializeField] private float framesPerSecond = 8f;
        // Có lặp lại hoạt ảnh vô hạn hay dừng ở khung hình cuối
        [SerializeField] private bool loop = true;
        // Có tự động bắt đầu phát khi object được bật hay không
        [SerializeField] private bool playOnEnable = true;
        // Có chọn ngẫu nhiên khung hình và pha nhấp nhô ban đầu để tránh đồng bộ máy móc
        [SerializeField] private bool randomizeStartOffset = true;

        // Tùy chọn hiệu ứng lơ lửng nhấp nhô lên xuống nhẹ nhàng
        [Header("Optional Floating Bob")]
        // Bật hoặc tắt hiệu ứng nhấp nhô theo trục dọc
        [SerializeField] private bool enableBob = false;
        // Biên độ dao động tối đa theo trục Y (đơn vị mét/world unit)
        [SerializeField] private float bobAmplitude = 0.08f;
        // Tốc độ dao động của hiệu ứng nhấp nhô
        [SerializeField] private float bobSpeed = 2.0f;

        // Bộ đếm thời gian tích lũy để chuyển sang khung hình tiếp theo
        private float timer;
        // Chỉ số khung hình hiện đang hiển thị
        private int currentFrame;
        // Cờ cho biết hoạt ảnh hiện có đang chạy hay không
        private bool isPlaying;
        // Vị trí cục bộ gốc dùng làm tâm cho hiệu ứng nhấp nhô
        private Vector3 baseLocalPos;
        // Cờ đánh dấu đã ghi nhận vị trí cục bộ gốc hay chưa
        private bool basePosCaptured;
        // Độ lệch pha ban đầu của hàm sin cho hiệu ứng nhấp nhô
        private float bobPhase;

        // Cho phép đọc mảng khung hình hiện tại từ bên ngoài
        public Sprite[] Frames => frames;
        // Cho phép đọc chỉ số khung hình đang hiển thị
        public int CurrentFrame => currentFrame;
        // Cho phép kiểm tra hoạt ảnh có đang chạy hay không
        public bool IsPlaying => isPlaying;

        // Khởi tạo renderer, vị trí gốc và khung hình bắt đầu khi object vừa được tạo
        private void Awake()
        {
            // Tự động lấy SpriteRenderer trên cùng GameObject nếu chưa gán trong Inspector
            if (targetRenderer == null)
                targetRenderer = GetComponent<SpriteRenderer>();

            // Ghi nhớ vị trí local ban đầu trước khi nhấp nhô
            CaptureBasePos();
            // Nếu bật ngẫu nhiên độ lệch thì chọn pha sin bất kỳ trong vòng [0, 2*PI], ngược lại bắt đầu từ 0
            bobPhase = randomizeStartOffset ? Random.Range(0f, Mathf.PI * 2f) : 0f;
            // Nếu danh sách khung hình hợp lệ và không rỗng thì chọn khung hình đầu tiên
            if (frames != null && frames.Length > 0)
            {
                // Chỉ ngẫu nhiên hóa khung hình đầu khi cả tùy chọn random và loop đều được bật
                currentFrame = randomizeStartOffset && loop ? Random.Range(0, frames.Length) : 0;
                // Áp dụng ngay sprite của khung hình vừa chọn lên renderer
                ApplyCurrentFrame();
            }
        }

        // Bật lại trạng thái phát hoạt ảnh mỗi khi GameObject hoặc component được kích hoạt
        private void OnEnable()
        {
            // Đảm bảo vị trí gốc luôn được lưu trước khi cập nhật nhấp nhô
            CaptureBasePos();
            // Tự động đặt cờ đang phát nếu có cấu hình playOnEnable và có ít nhất 1 khung hình
            if (playOnEnable && frames != null && frames.Length > 0)
            {
                isPlaying = true;
            }
        }

        // Lưu lại vị trí local ban đầu đúng một lần để hiệu ứng nhấp nhô không bị trôi lệch
        private void CaptureBasePos()
        {
            // Chỉ ghi nhận nếu trước đó chưa từng lưu vị trí gốc
            if (!basePosCaptured)
            {
                // Lưu localPosition hiện tại làm mốc dao động
                baseLocalPos = transform.localPosition;
                // Đánh dấu đã lưu xong để các lần gọi sau bỏ qua
                basePosCaptured = true;
            }
        }

        // Cấu hình lại bộ khung hình và thông số phát hoạt ảnh bằng code
        public void Configure(
            Sprite[] spriteFrames,
            float fps = 8f,
            bool shouldLoop = true,
            bool autoPlay = true,
            bool randomOffset = true,
            SpriteRenderer rendererOverride = null)
        {
            // Ưu tiên dùng renderer truyền vào; nếu không có và chưa gán thì tự tìm trên GameObject
            if (rendererOverride != null)
                targetRenderer = rendererOverride;
            else if (targetRenderer == null)
                targetRenderer = GetComponent<SpriteRenderer>();

            // Gán danh sách sprite khung hình mới
            frames = spriteFrames;
            // Giới hạn tốc độ phát tối thiểu 0.5 FPS để tránh chia cho 0 hoặc hoạt ảnh đứng hình
            framesPerSecond = Mathf.Max(0.5f, fps);
            // Cập nhật cờ lặp lại hoạt ảnh
            loop = shouldLoop;
            // Cập nhật cờ tự động phát khi bật
            playOnEnable = autoPlay;
            // Cập nhật cờ ngẫu nhiên độ lệch ban đầu
            randomizeStartOffset = randomOffset;
            // Đặt lại bộ đếm về khung hình đầu tiên
            currentFrame = 0;
            // Đặt lại bộ đếm thời gian tích lũy về 0
            timer = 0f;
            // Chỉ bắt đầu phát ngay khi autoPlay bật và có dữ liệu khung hình
            isPlaying = autoPlay && frames != null && frames.Length > 0;
            // Hiển thị ngay khung hình đầu tiên lên SpriteRenderer
            ApplyCurrentFrame();
        }

        // Bật hoặc tắt và chỉnh thông số hiệu ứng nhấp nhô theo trục Y
        public void ConfigureBob(bool enabled, float amplitude = 0.08f, float speed = 2.0f)
        {
            // Cập nhật trạng thái bật/tắt hiệu ứng nhấp nhô
            enableBob = enabled;
            // Cập nhật biên độ dao động lên xuống
            bobAmplitude = amplitude;
            // Cập nhật tốc độ dao động
            bobSpeed = speed;
            // Đảm bảo đã lưu vị trí gốc để làm tâm dao động
            CaptureBasePos();
        }

        // Phát lại hoạt ảnh từ khung hình đầu tiên
        public void PlayFromStart(bool shouldLoop = false)
        {
            // Ghi nhận chế độ lặp cho lượt phát này
            loop = shouldLoop;
            // Đưa chỉ số khung hình về 0
            currentFrame = 0;
            // Đặt lại bộ đếm thời gian về 0
            timer = 0f;
            // Bắt đầu chạy nếu danh sách khung hình không rỗng
            isPlaying = frames != null && frames.Length > 0;
            // Cập nhật hình ảnh khung hình 0 ngay lập tức
            ApplyCurrentFrame();
        }

        // Chuyển thủ công tới một khung hình cụ thể và tạm dừng phát tự động
        public void SetFrame(int frameIndex)
        {
            // Bỏ qua nếu chưa có dữ liệu khung hình nào
            if (frames == null || frames.Length == 0)
                return;

            // Tạm dừng chế độ tự chạy hoạt ảnh để giữ nguyên khung hình vừa chọn
            isPlaying = false;
            // Kẹp chỉ số nằm trong khoảng hợp lệ [0, frames.Length - 1]
            currentFrame = Mathf.Clamp(frameIndex, 0, frames.Length - 1);
            // Hiển thị ngay khung hình được chỉ định
            ApplyCurrentFrame();
        }

        // Cập nhật hiệu ứng nhấp nhô và tiến khung hình hoạt ảnh mỗi frame
        private void Update()
        {
            // Xử lý hiệu ứng nhấp nhô độc lập với việc hoạt ảnh sprite có đang chạy hay không
            if (enableBob)
            {
                // Đảm bảo đã có vị trí gốc
                CaptureBasePos();
                // Tính độ lệch trục Y theo sóng sin dựa trên thời gian thực của game
                float offsetY = Mathf.Sin(Time.time * bobSpeed + bobPhase) * bobAmplitude;
                // Cộng độ lệch Y vào vị trí gốc để tạo chuyển động trôi nổi êm ái
                transform.localPosition = baseLocalPos + new Vector3(0f, offsetY, 0f);
            }

            // Dừng sớm nếu không ở trạng thái phát, ít hơn 2 khung hình, hoặc FPS không hợp lệ
            if (!isPlaying || frames == null || frames.Length <= 1 || framesPerSecond <= 0f)
                return;

            // Cộng dồn thời gian trôi qua kể từ frame trước
            timer += Time.deltaTime;
            // Tính khoảng thời gian cần giữ mỗi khung hình
            float frameDuration = 1f / framesPerSecond;
            // Nếu đã đủ thời gian thì tiến tới khung hình tiếp theo
            if (timer >= frameDuration)
            {
                // Tính số bước khung hình cần nhảy qua phòng trường hợp FPS thấp bị tụt khung
                int steps = Mathf.FloorToInt(timer / frameDuration);
                // Giữ lại phần thời gian dư để nhịp hoạt ảnh luôn mượt và đều
                timer -= steps * frameDuration;

                // Nếu bật lặp thì quay vòng về đầu mảng khi vượt quá khung hình cuối
                if (loop)
                {
                    currentFrame = (currentFrame + steps) % frames.Length;
                }
                else
                {
                    // Nếu phát một lần thì chặn tại khung hình cuối cùng
                    currentFrame = Mathf.Min(frames.Length - 1, currentFrame + steps);
                    // Khi đã chạm khung hình cuối thì tự động dừng hoạt ảnh
                    if (currentFrame >= frames.Length - 1)
                    {
                        isPlaying = false;
                    }
                }

                // Cập nhật sprite hiển thị theo chỉ số khung hình mới
                ApplyCurrentFrame();
            }
        }

        // Gán sprite tại chỉ số currentFrame lên thành phần SpriteRenderer đích
        private void ApplyCurrentFrame()
        {
            // Kiểm tra lại và lấy SpriteRenderer nếu tham chiếu bị trống
            if (targetRenderer == null)
                targetRenderer = GetComponent<SpriteRenderer>();

            // Chỉ thay sprite khi renderer hợp lệ, mảng tồn tại, chỉ số trong biên và sprite không null
            if (targetRenderer != null && frames != null && currentFrame >= 0 && currentFrame < frames.Length && frames[currentFrame] != null)
            {
                targetRenderer.sprite = frames[currentFrame];
            }
        }
    }
}
