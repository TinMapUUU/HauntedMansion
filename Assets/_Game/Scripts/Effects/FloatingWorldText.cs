using System.Collections;
using TMPro;
using UnityEngine;

namespace HauntedMansion.Effects
{
    // Chữ nổi trong không gian thế giới hiển thị sát thương hoặc trạng thái trên lớp sắp xếp Foreground (order 25).
    public class FloatingWorldText : MonoBehaviour
    {
        private TextMeshPro tmp; // Tham chiếu thành phần TextMeshPro vẽ chữ trong không gian 3D/2D
        private Color baseColor; // Màu gốc ban đầu để giảm dần độ trong suốt theo thời gian
        private Vector3 startPos; // Vị trí bắt đầu bay lên của chữ nổi
        private float duration; // Tổng thời gian tồn tại của hiệu ứng chữ nổi (giây)
        private float elapsed; // Thời gian đã trôi qua kể từ lúc chữ xuất hiện
        private float riseDistance; // Quãng đường bay thẳng lên trên theo trục Y

        // Tạo và kích hoạt một chữ nổi mới tại vị trí worldPos với nội dung, màu sắc và thông số bay tùy chỉnh
        public static void Spawn(
            Vector3 worldPos,
            string text,
            Color color,
            float fontSize = 5.4f,
            float duration = 1.05f,
            float riseDistance = 1.25f)
        {
            // Bỏ qua nếu game chưa ở chế độ Play hoặc chuỗi nội dung rỗng/null
            if (!Application.isPlaying || string.IsNullOrEmpty(text))
                return;

            // Tạo GameObject mới và đặt nhô lên trên 0.35 đơn vị so với tâm đối tượng
            GameObject go = new GameObject("FloatingWorldText");
            go.transform.position = worldPos + new Vector3(0f, 0.35f, 0f);

            // Gắn TextMeshPro và gán font mặc định nếu có sẵn trong TMP_Settings
            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            if (TMP_Settings.defaultFontAsset != null)
            {
                tmp.font = TMP_Settings.defaultFontAsset;
            }
            // Thiết lập nội dung, kích thước, căn giữa, màu, in đậm và không xuống dòng tự động
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.fontStyle = FontStyles.Bold;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            // Thêm viền tối dày để chữ dễ đọc trên mọi nền phòng
            tmp.outlineWidth = 0.28f;
            tmp.outlineColor = new Color32(10, 8, 16, 245);

            // Đưa MeshRenderer của chữ lên lớp Foreground với sortingOrder 25 để luôn nổi trên nhân vật và tường
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sortingLayerName = "Foreground";
                mr.sortingOrder = 25;
            }

            // Mở rộng khung RectTransform để đủ chỗ chứa dòng chữ dài mà không bị cắt
            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.sizeDelta = new Vector2(12f, 2.2f);
            }

            // Gắn component FloatingWorldText, lưu các thông số hiệu ứng (ép duration tối thiểu 0.35s) rồi chạy coroutine
            FloatingWorldText fwt = go.AddComponent<FloatingWorldText>();
            fwt.tmp = tmp;
            fwt.baseColor = color;
            fwt.startPos = go.transform.position;
            fwt.duration = Mathf.Max(0.35f, duration);
            fwt.riseDistance = riseDistance;
            fwt.StartCoroutine(fwt.AnimateRoutine());
        }

        // Coroutine diễn hoạt chữ nổi: bay lên theo đường cong ease-out, phóng to rồi thu nhẹ, mờ dần và tự hủy
        private IEnumerator AnimateRoutine()
        {
            // Bắt đầu hơi thu nhỏ để tạo nhịp bật ra khi xuất hiện
            transform.localScale = Vector3.one * 0.65f;
            // Lặp từng khung hình cho đến khi elapsed đạt đủ duration
            while (elapsed < duration)
            {
                // Dùng unscaledDeltaTime để chữ vẫn chạy mượt ngay cả khi game tạm dừng/chậm thời gian
                elapsed += Time.unscaledDeltaTime;
                // Tính tiến độ chuẩn hóa t trong khoảng [0, 1]
                float t = Mathf.Clamp01(elapsed / duration);
                // Tính hệ số ease-out bậc 3 giúp chữ vọt lên nhanh lúc đầu rồi chậm dần
                float easeOut = 1f - Mathf.Pow(1f - t, 3f);

                // Cập nhật vị trí chữ bay dần lên trên theo quãng đường riseDistance
                transform.position = startPos + Vector3.up * (riseDistance * easeOut);

                // Trong 16% đầu phóng to từ 0.65 lên 1.15, sau đó thu êm về 1.0
                float scale = t < 0.16f
                    ? Mathf.Lerp(0.65f, 1.15f, t / 0.16f)
                    : Mathf.Lerp(1.15f, 1.0f, (t - 0.16f) / 0.84f);
                transform.localScale = Vector3.one * scale;

                // Giữ nguyên độ rõ trong 60% đầu, 40% cuối giảm alpha mượt từ 1 về 0
                float alpha = t > 0.60f ? Mathf.Lerp(1f, 0f, (t - 0.60f) / 0.40f) : 1f;
                // Nếu thành phần TextMeshPro vẫn còn thì áp dụng độ mờ mới dựa trên baseColor
                if (tmp != null)
                {
                    Color c = baseColor;
                    c.a = baseColor.a * alpha;
                    tmp.color = c;
                }

                // Chờ sang khung hình tiếp theo rồi tiếp tục cập nhật hoạt ảnh
                yield return null;
            }

            // Hết thời gian hiển thị thì hủy GameObject để tránh rác bộ nhớ
            Destroy(gameObject);
        }
    }
}
