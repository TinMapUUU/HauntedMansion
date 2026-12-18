using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HauntedMansion.Effects
{
    /// <summary>
    /// Full-screen overlay for:
    /// 1. Radial edge vignette flashes (Damage Might/Sanity/Speed, Haunt trigger, Event Buff/Curse).
    /// 2. Smooth black scene fade-in / fade-out transitions across MainMenu <-> Game.
    /// Lives as a root DontDestroyOnLoad object (sortingOrder = 45).
    /// </summary>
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

        public static ScreenFlashOverlay EnsureInstance()
        {
            if (Instance != null)
                return Instance;

            ScreenFlashOverlay existing = FindAnyObjectByType<ScreenFlashOverlay>();
            if (existing != null)
            {
                Instance = existing;
                if (Application.isPlaying && existing.transform.parent == null)
                {
                    DontDestroyOnLoad(existing.gameObject);
                }
                return existing;
            }

            GameObject go = new GameObject("[ScreenFlashOverlay]");
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(go);
            }
            return go.AddComponent<ScreenFlashOverlay>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }

            Instance = this;
            if (Application.isPlaying && transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }
            EnsureOverlayObjects();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void EnsureOverlayObjects()
        {
            if (overlayCanvas != null)
                return;

            overlayCanvas = gameObject.GetComponent<Canvas>();
            if (overlayCanvas == null)
                overlayCanvas = gameObject.AddComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 45;

            CanvasScaler scaler = gameObject.GetComponent<CanvasScaler>();
            if (scaler == null)
                scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // 1. Edge Vignette Flash Image
            GameObject edgeObj = new GameObject("EdgeVignetteFlash");
            edgeObj.transform.SetParent(transform, false);
            RectTransform edgeRt = edgeObj.AddComponent<RectTransform>();
            edgeRt.anchorMin = Vector2.zero;
            edgeRt.anchorMax = Vector2.one;
            edgeRt.offsetMin = Vector2.zero;
            edgeRt.offsetMax = Vector2.zero;
            edgeFlashImage = edgeObj.AddComponent<Image>();
            edgeFlashImage.sprite = GetOrCreateEdgeVignetteSprite();
            edgeFlashImage.color = new Color(1f, 0f, 0f, 0f);
            edgeFlashImage.raycastTarget = false;

            // 2. Scene Black Fade Image
            GameObject fadeObj = new GameObject("BlackTransitionFade");
            fadeObj.transform.SetParent(transform, false);
            RectTransform fadeRt = fadeObj.AddComponent<RectTransform>();
            fadeRt.anchorMin = Vector2.zero;
            fadeRt.anchorMax = Vector2.one;
            fadeRt.offsetMin = Vector2.zero;
            fadeRt.offsetMax = Vector2.zero;
            blackFadeImage = fadeObj.AddComponent<Image>();
            blackFadeImage.color = new Color(0.01f, 0.01f, 0.02f, 0f);
            blackFadeImage.raycastTarget = false;
        }

        public void FlashEdge(Color color, float peakAlpha = 0.56f, float duration = 0.45f)
        {
            if (!Application.isPlaying || !gameObject.activeInHierarchy)
                return;

            EnsureOverlayObjects();
            if (edgeFlashCoroutine != null)
            {
                StopCoroutine(edgeFlashCoroutine);
            }
            edgeFlashCoroutine = StartCoroutine(FlashEdgeRoutine(color, Mathf.Clamp01(peakAlpha), Mathf.Max(0.12f, duration)));
        }

        public void FadeFromBlack(float duration = 0.55f)
        {
            if (!Application.isPlaying || !gameObject.activeInHierarchy)
                return;

            EnsureOverlayObjects();
            if (fadeCoroutine != null)
            {
                StopCoroutine(fadeCoroutine);
            }
            fadeCoroutine = StartCoroutine(FadeBlackRoutine(1f, 0f, Mathf.Max(0.1f, duration), null));
        }

        public void FadeToBlack(float duration = 0.35f, Action onComplete = null)
        {
            if (!Application.isPlaying || !gameObject.activeInHierarchy)
            {
                onComplete?.Invoke();
                return;
            }

            EnsureOverlayObjects();
            if (fadeCoroutine != null)
            {
                StopCoroutine(fadeCoroutine);
            }
            fadeCoroutine = StartCoroutine(FadeBlackRoutine(blackFadeImage.color.a, 1f, Mathf.Max(0.08f, duration), onComplete));
        }

        private IEnumerator FlashEdgeRoutine(Color color, float peakAlpha, float duration)
        {
            float attack = duration * 0.22f;
            float release = duration - attack;
            float t = 0f;

            while (t < attack)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / attack);
                Color c = color;
                c.a = Mathf.Lerp(0f, peakAlpha, u);
                edgeFlashImage.color = c;
                yield return null;
            }

            t = 0f;
            while (t < release)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / release);
                Color c = color;
                c.a = Mathf.Lerp(peakAlpha, 0f, u * u);
                edgeFlashImage.color = c;
                yield return null;
            }

            edgeFlashImage.color = new Color(color.r, color.g, color.b, 0f);
            edgeFlashCoroutine = null;
        }

        private IEnumerator FadeBlackRoutine(float fromAlpha, float toAlpha, float duration, Action onComplete)
        {
            blackFadeImage.raycastTarget = toAlpha > 0.5f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duration);
                blackFadeImage.color = new Color(0.01f, 0.01f, 0.02f, Mathf.Lerp(fromAlpha, toAlpha, u));
                yield return null;
            }

            blackFadeImage.color = new Color(0.01f, 0.01f, 0.02f, toAlpha);
            blackFadeImage.raycastTarget = toAlpha > 0.5f;
            fadeCoroutine = null;
            onComplete?.Invoke();
        }

        private Sprite GetOrCreateEdgeVignetteSprite()
        {
            if (edgeVignetteSprite != null)
                return edgeVignetteSprite;

            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = Mathf.Abs(x - half) / half;
                    float ny = Mathf.Abs(y - half) / half;
                    float edge = Mathf.Max(nx, ny);
                    float radial = Mathf.Sqrt(nx * nx + ny * ny) * 0.78f;
                    float dist = Mathf.Max(edge, radial);
                    float alpha = Mathf.Clamp01((dist - 0.36f) / 0.64f);
                    alpha = alpha * alpha;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            edgeVignetteSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return edgeVignetteSprite;
        }
    }
}
