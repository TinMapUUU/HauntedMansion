using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HauntedMansion.Effects
{
    /// <summary>
    /// Simulates natural flickering flame for dungeon torches and sconces (e.g. in Crypt).
    /// </summary>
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

        private void Awake()
        {
            torchLight = GetComponent<Light2D>();
            initialPosition = transform.localPosition;
            noiseSeed = Random.Range(0f, 100f);
        }

        private void Update()
        {
            if (torchLight == null) return;

            // Smooth natural flame flicker via Perlin noise
            float time = Time.time * flickerSpeed;
            float noise = Mathf.PerlinNoise(noiseSeed, time) - 0.5f;
            torchLight.intensity = Mathf.Max(0.1f, baseIntensity + noise * 2f * flickerRange);

            if (enablePositionJitter)
            {
                float jitterX = (Mathf.PerlinNoise(noiseSeed + 10f, time * 0.7f) - 0.5f) * jitterDistance;
                float jitterY = (Mathf.PerlinNoise(noiseSeed + 20f, time * 0.7f) - 0.5f) * jitterDistance;
                transform.localPosition = initialPosition + new Vector3(jitterX, jitterY, 0f);
            }
        }

        public void Configure(float baseInt, float range, float speed, Color color)
        {
            baseIntensity = baseInt;
            flickerRange = range;
            flickerSpeed = speed;
            initialPosition = transform.localPosition;
            if (torchLight == null) torchLight = GetComponent<Light2D>();
            if (torchLight != null)
            {
                torchLight.color = color;
                torchLight.intensity = baseIntensity;
            }
        }
    }
}
