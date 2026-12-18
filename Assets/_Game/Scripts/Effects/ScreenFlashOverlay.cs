using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HauntedMansion.Effects
{
    // Lớp phủ toàn màn hình phục vụ:
    // 1. Hiệu ứng chớp viền tối tỏa tròn (sát thương Might/Sanity/Speed, kích hoạt Haunt, buff/lời nguyền sự kiện).
    // 2. Chuyển cảnh mờ đen mượt mà giữa MainMenu và Game.
    // Tồn tại ở cấp root dạng DontDestroyOnLoad với sortingOrder = 45.
    public class ScreenFlashOverlay : MonoBehaviour // Lớp tạo hiệu ứng chớp viền màn hình và làm tối chuyển cảnh toàn màn hình.
    {
        public static ScreenFlashOverlay Instance { get; private set; } // Thể hiện Singleton toàn cục giúp các script khác gọi hiệu ứng chớp màn hình.

        private Canvas overlayCanvas; // Canvas phủ toàn màn hình đặt ở lớp trên cùng để vẽ hiệu ứng flash.
        private Image edgeFlashImage; // Thành phần Image hiển thị viền sáng chớp lên khi trúng đòn hoặc gặp nguy hiểm.
        private Image blackFadeImage; // Tấm ảnh màu đen phủ kín dùng để làm tối dần và sáng lại khi chuyển cảnh.
        private Sprite edgeVignetteSprite; // Sprite viền mờ xung quanh khung hình được tạo ra để làm hiệu ứng chớp.

        private Coroutine edgeFlashCoroutine; // Lưu tham chiếu Coroutine chớp viền đang chạy để hủy nếu có hiệu ứng mới.
        private Coroutine fadeCoroutine; // Lưu tham chiếu Coroutine làm tối màn hình để tránh hai hiệu ứng chồng chéo.

        public static void SetInstance(ScreenFlashOverlay inst) // Hàm cho phép gán hoặc cập nhật thủ công thể hiện Singleton cho ScreenFlashOverlay.
        {
            Instance = inst; // Lưu tham chiếu truyền vào làm thể hiện Singleton dùng chung toàn game.
        }

        // Đảm bảo luôn tồn tại một thể hiện ScreenFlashOverlay hợp lệ; tự tạo mới nếu scene chưa có
        public static ScreenFlashOverlay EnsureInstance()
        {
            // Trả về ngay thể hiện Singleton hiện có nếu đã được khởi tạo
            if (Instance != null)
                return Instance;

            // Thử tìm một đối tượng ScreenFlashOverlay đang có sẵn trong scene
            ScreenFlashOverlay existing = FindAnyObjectByType<ScreenFlashOverlay>();
            if (existing != null)
            {
                // Gán lại Singleton và giữ đối tượng sống xuyên scene nếu đang chạy game ở cấp root
                Instance = existing;
                if (Application.isPlaying && existing.transform.parent == null)
                {
                    DontDestroyOnLoad(existing.gameObject);
                }
                return existing;
            }

            // Nếu chưa có thì tạo mới GameObject gốc, đánh dấu DontDestroyOnLoad khi chơi và gắn component
            GameObject go = new GameObject("[ScreenFlashOverlay]");
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(go);
            }
            return go.AddComponent<ScreenFlashOverlay>();
        }

        // Thiết lập Singleton, giữ sống xuyên scene và khởi tạo sẵn các đối tượng UI phủ màn hình
        private void Awake()
        {
            // Nếu đã tồn tại một thể hiện khác thì hủy bản trùng để tránh nhiều lớp phủ chồng nhau
            if (Instance != null && Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }

            // Đăng ký bản thân làm Singleton duy nhất
            Instance = this;
            // Giữ tồn tại khi chuyển scene nếu đang ở Play Mode và là đối tượng gốc
            if (Application.isPlaying && transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }
            // Dựng Canvas và hai tấm ảnh overlay nếu chưa có
            EnsureOverlayObjects();
        }

        // Dọn tham chiếu Singleton khi đối tượng hiện tại bị hủy
        private void OnDestroy()
        {
            // Chỉ xóa Instance nếu nó đang trỏ về chính đối tượng này
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // Khởi tạo Canvas overlay cùng ảnh chớp viền và ảnh đen chuyển cảnh nếu chúng chưa tồn tại
        private void EnsureOverlayObjects()
        {
            // Bỏ qua nếu Canvas đã được dựng trước đó
            if (overlayCanvas != null)
                return;

            // Lấy hoặc gắn Canvas toàn màn hình với sortingOrder 45 để phủ lên trên hầu hết giao diện khác
            overlayCanvas = gameObject.GetComponent<Canvas>();
            if (overlayCanvas == null)
                overlayCanvas = gameObject.AddComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 45;

            // Lấy hoặc gắn CanvasScaler để tự co giãn theo độ phân giải chuẩn 1920x1080
            CanvasScaler scaler = gameObject.GetComponent<CanvasScaler>();
            if (scaler == null)
                scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // 1. Ảnh chớp viền tối tỏa tròn quanh khung hình
            GameObject edgeObj = new GameObject("EdgeVignetteFlash");
            edgeObj.transform.SetParent(transform, false);
            RectTransform edgeRt = edgeObj.AddComponent<RectTransform>();
            // Kéo giãn toàn màn hình từ góc (0,0) tới (1,1)
            edgeRt.anchorMin = Vector2.zero;
            edgeRt.anchorMax = Vector2.one;
            edgeRt.offsetMin = Vector2.zero;
            edgeRt.offsetMax = Vector2.zero;
            edgeFlashImage = edgeObj.AddComponent<Image>();
            // Gắn sprite viền mờ tự sinh, khởi đầu trong suốt và không chặn thao tác chuột
            edgeFlashImage.sprite = GetOrCreateEdgeVignetteSprite();
            edgeFlashImage.color = new Color(1f, 0f, 0f, 0f);
            edgeFlashImage.raycastTarget = false;

            // 2. Ảnh nền đen phục vụ chuyển cảnh mờ dần
            GameObject fadeObj = new GameObject("BlackTransitionFade");
            fadeObj.transform.SetParent(transform, false);
            RectTransform fadeRt = fadeObj.AddComponent<RectTransform>();
            // Kéo giãn toàn màn hình từ góc (0,0) tới (1,1)
            fadeRt.anchorMin = Vector2.zero;
            fadeRt.anchorMax = Vector2.one;
            fadeRt.offsetMin = Vector2.zero;
            fadeRt.offsetMax = Vector2.zero;
            blackFadeImage = fadeObj.AddComponent<Image>();
            // Khởi tạo màu gần đen hoàn toàn ở trạng thái trong suốt và không chặn click
            blackFadeImage.color = new Color(0.01f, 0.01f, 0.02f, 0f);
            blackFadeImage.raycastTarget = false;
        }

        // Kích hoạt hiệu ứng chớp viền màn hình theo màu, độ đậm đỉnh và thời lượng chỉ định
        public void FlashEdge(Color color, float peakAlpha = 0.56f, float duration = 0.45f)
        {
            // Chỉ chạy coroutine hiệu ứng khi game đang chơi và đối tượng đang kích hoạt
            if (!Application.isPlaying || !gameObject.activeInHierarchy)
                return;

            // Đảm bảo các lớp phủ UI đã sẵn sàng
            EnsureOverlayObjects();
            // Dừng coroutine chớp viền cũ nếu còn đang chạy để tránh hai nhịp chớp đè lên nhau
            if (edgeFlashCoroutine != null)
            {
                StopCoroutine(edgeFlashCoroutine);
            }
            // Kẹp giá trị alpha trong [0, 1] và đảm bảo thời lượng tối thiểu 0.12 giây
            edgeFlashCoroutine = StartCoroutine(FlashEdgeRoutine(color, Mathf.Clamp01(peakAlpha), Mathf.Max(0.12f, duration)));
        }

        // Làm sáng dần màn hình từ màu đen hoàn toàn về trong suốt
        public void FadeFromBlack(float duration = 0.55f)
        {
            // Bỏ qua nếu không ở Play Mode hoặc đối tượng đang ẩn
            if (!Application.isPlaying || !gameObject.activeInHierarchy)
                return;

            // Đảm bảo lớp phủ màu đen đã được tạo
            EnsureOverlayObjects();
            // Hủy hiệu ứng fade đang chạy dở trước khi bắt đầu hiệu ứng mới
            if (fadeCoroutine != null)
            {
                StopCoroutine(fadeCoroutine);
            }
            // Chạy coroutine mờ dần từ alpha 1 về 0 với thời lượng tối thiểu 0.1 giây
            fadeCoroutine = StartCoroutine(FadeBlackRoutine(1f, 0f, Mathf.Max(0.1f, duration), null));
        }

        // Làm tối dần màn hình từ độ mờ hiện tại tới đen hoàn toàn rồi gọi callback khi hoàn tất
        public void FadeToBlack(float duration = 0.35f, Action onComplete = null)
        {
            // Nếu không ở Play Mode hoặc đối tượng đang tắt thì gọi thẳng callback để không kẹt luồng chuyển cảnh
            if (!Application.isPlaying || !gameObject.activeInHierarchy)
            {
                onComplete?.Invoke();
                return;
            }

            // Đảm bảo lớp phủ màu đen đã sẵn sàng
            EnsureOverlayObjects();
            // Hủy hiệu ứng fade cũ nếu còn đang diễn ra
            if (fadeCoroutine != null)
            {
                StopCoroutine(fadeCoroutine);
            }
            // Bắt đầu làm tối dần từ alpha hiện tại tới 1, thời lượng tối thiểu 0.08 giây
            fadeCoroutine = StartCoroutine(FadeBlackRoutine(blackFadeImage.color.a, 1f, Mathf.Max(0.08f, duration), onComplete));
        }

        // Coroutine điều khiển hai pha chớp viền: tăng nhanh lên đỉnh rồi tắt dần mượt mà
        private IEnumerator FlashEdgeRoutine(Color color, float peakAlpha, float duration)
        {
            // Chia thời lượng: 22% đầu là pha lóe sáng nhanh, phần còn lại là pha tan dần
            float attack = duration * 0.22f;
            float release = duration - attack;
            float t = 0f;

            // Pha tăng sáng: nội suy alpha tuyến tính từ 0 lên peakAlpha theo unscaledDeltaTime
            while (t < attack)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / attack);
                Color c = color;
                c.a = Mathf.Lerp(0f, peakAlpha, u);
                edgeFlashImage.color = c;
                // Chờ sang frame tiếp theo
                yield return null;
            }

            // Pha tắt dần: giảm alpha theo đường cong bậc hai (u * u) để viền tan nhanh lúc đầu rồi dịu dần
            t = 0f;
            while (t < release)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / release);
                Color c = color;
                c.a = Mathf.Lerp(peakAlpha, 0f, u * u);
                edgeFlashImage.color = c;
                // Chờ sang frame tiếp theo
                yield return null;
            }

            // Đưa alpha về đúng 0 và giải phóng tham chiếu coroutine
            edgeFlashImage.color = new Color(color.r, color.g, color.b, 0f);
            edgeFlashCoroutine = null;
        }

        // Coroutine nội suy độ mờ của màn đen giữa fromAlpha và toAlpha, sau đó gọi callback
        private IEnumerator FadeBlackRoutine(float fromAlpha, float toAlpha, float duration, Action onComplete)
        {
            // Chặn người chơi bấm xuyên qua UI khi đang làm tối màn hình về đen đặc
            blackFadeImage.raycastTarget = toAlpha > 0.5f;
            float t = 0f;
            // Dùng unscaledDeltaTime để chuyển cảnh vẫn mượt dù Time.timeScale bằng 0
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duration);
                blackFadeImage.color = new Color(0.01f, 0.01f, 0.02f, Mathf.Lerp(fromAlpha, toAlpha, u));
                // Chờ sang frame tiếp theo
                yield return null;
            }

            // Chốt đúng giá trị alpha đích và cập nhật lại trạng thái chặn raycast
            blackFadeImage.color = new Color(0.01f, 0.01f, 0.02f, toAlpha);
            blackFadeImage.raycastTarget = toAlpha > 0.5f;
            fadeCoroutine = null;
            // Báo cho caller biết hiệu ứng chuyển cảnh đã kết thúc
            onComplete?.Invoke();
        }

        // Sinh bằng code một Sprite viền tối tỏa tròn (trong suốt ở giữa, đậm dần ra mép) và cache lại để tái sử dụng
        private Sprite GetOrCreateEdgeVignetteSprite()
        {
            // Nếu sprite đã được tạo trước đó thì dùng lại luôn
            if (edgeVignetteSprite != null)
                return edgeVignetteSprite;

            // Tạo texture vuông 128x128 với lọc song tuyến tính và kẹp biên để tránh hở viền
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            // Tính tọa độ tâm để đo khoảng cách chuẩn hóa từ giữa ảnh ra bốn cạnh
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Tính khoảng cách theo trục ngang/dọc và kết hợp thêm khoảng cách tỏa tròn
                    float nx = Mathf.Abs(x - half) / half;
                    float ny = Mathf.Abs(y - half) / half;
                    float edge = Mathf.Max(nx, ny);
                    float radial = Mathf.Sqrt(nx * nx + ny * ny) * 0.78f;
                    float dist = Mathf.Max(edge, radial);
                    // Giữ vùng trung tâm (<= 0.36) hoàn toàn trong suốt rồi tăng dần độ đục theo hàm bình phương ra mép
                    float alpha = Mathf.Clamp01((dist - 0.36f) / 0.64f);
                    alpha = alpha * alpha;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            // Đẩy dữ liệu pixel lên GPU và đóng gói thành Sprite dùng cho UI Image
            tex.Apply();
            edgeVignetteSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return edgeVignetteSprite;
        }
    }
}
