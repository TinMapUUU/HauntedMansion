using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HauntedMansion.Effects
{
    // Mô phỏng ngọn lửa nhấp nháy tự nhiên cho đuốc và đèn tường trong hầm ngục (ví dụ: phòng Crypt).
    [RequireComponent(typeof(Light2D))] // Bắt buộc GameObject gắn script này phải có sẵn thành phần Light2D
    public class TorchFlicker2D : MonoBehaviour // Lớp tạo hiệu ứng ánh sáng đuốc nhấp nháy bập bùng và rung nhẹ vị trí
    {
        [Header("Intensity Variation")] // Tiêu đề trong Inspector gom các thông số thay đổi cường độ ánh sáng
        [SerializeField] private float baseIntensity = 1.0f; // Cường độ sáng nền trung bình của ngọn đuốc khi hoạt động
        [SerializeField] private float flickerRange = 0.25f; // Biên độ dao động sáng tối tối đa quanh mức cường độ nền
        [SerializeField] private float flickerSpeed = 8.0f; // Tốc độ nhấp nháy của ngọn đuốc (giá trị càng lớn lửa rung càng nhanh)

        [Header("Position Jitter (Subtle flame dance)")] // Tiêu đề nhóm các thông số giúp tâm sáng đung đưa nhẹ như ngọn lửa
        [SerializeField] private bool enablePositionJitter = true; // Cờ bật hoặc tắt hiệu ứng rung nhẹ vị trí của nguồn sáng
        [SerializeField] private float jitterDistance = 0.03f; // Khoảng dịch chuyển tối đa của tâm đèn khi rung (0.03 đơn vị)

        private Light2D torchLight; // Biến lưu sẵn tham chiếu Light2D để tránh gọi GetComponent mỗi khung hình
        private Vector3 initialPosition; // Lưu vị trí gốc ban đầu của đèn để tính độ lệch rung không bị trôi
        private float noiseSeed; // Giá trị mầm ngẫu nhiên riêng giúp các ngọn đuốc nhấp nháy lệch pha nhau

        // Khởi tạo tham chiếu đèn, vị trí gốc và mầm Perlin ngẫu nhiên khi đối tượng được nạp.
        private void Awake()
        {
            torchLight = GetComponent<Light2D>();
            initialPosition = transform.localPosition;
            // Chọn seed ngẫu nhiên trong [0, 100) để các ngọn đuốc không chớp đồng loạt giống hệt nhau.
            noiseSeed = Random.Range(0f, 100f);
        }

        // Cập nhật cường độ sáng và độ rung vị trí của ngọn đuốc ở mỗi khung hình.
        private void Update()
        {
            // Bỏ qua nếu không tìm thấy component Light2D trên đối tượng.
            if (torchLight == null) return;

            // Tính nhiễu Perlin liên tục theo thời gian để tạo nhịp lửa chớp tắt mềm mại, tự nhiên.
            float time = Time.time * flickerSpeed;
            // Đưa giá trị Perlin từ [0, 1] về [-0.5, 0.5] rồi nhân với 2*flickerRange để dao động quanh baseIntensity.
            float noise = Mathf.PerlinNoise(noiseSeed, time) - 0.5f;
            // Giới hạn tối thiểu 0.1f để ngọn đuốc không bao giờ tắt đen hoàn toàn.
            torchLight.intensity = Mathf.Max(0.1f, baseIntensity + noise * 2f * flickerRange);

            // Nếu bật rung vị trí thì tạo độ lệch X/Y lệch pha bằng Perlin noise chậm hơn (0.7 lần).
            if (enablePositionJitter)
            {
                float jitterX = (Mathf.PerlinNoise(noiseSeed + 10f, time * 0.7f) - 0.5f) * jitterDistance;
                float jitterY = (Mathf.PerlinNoise(noiseSeed + 20f, time * 0.7f) - 0.5f) * jitterDistance;
                transform.localPosition = initialPosition + new Vector3(jitterX, jitterY, 0f);
            }
        }

        // Cấu hình nhanh thông số độ sáng, biên độ, tốc độ nhấp nháy và màu sắc cho ngọn đuốc từ code khác.
        public void Configure(float baseInt, float range, float speed, Color color)
        {
            baseIntensity = baseInt;
            flickerRange = range;
            flickerSpeed = speed;
            // Cập nhật lại vị trí gốc theo localPosition hiện tại để đèn không giật về tọa độ cũ.
            initialPosition = transform.localPosition;
            // Đảm bảo đã cache component Light2D trước khi đổi màu và cường độ.
            if (torchLight == null) torchLight = GetComponent<Light2D>();
            if (torchLight != null)
            {
                torchLight.color = color;
                torchLight.intensity = baseIntensity;
            }
        }
    }
}
