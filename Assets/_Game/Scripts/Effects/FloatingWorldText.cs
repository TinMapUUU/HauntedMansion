using System.Collections;
using TMPro;
using UnityEngine;

namespace HauntedMansion.Effects
{
    /// <summary>
    /// World-space floating damage/status popup on Foreground sorting layer (order 25).
    /// </summary>
    public class FloatingWorldText : MonoBehaviour
    {
        private TextMeshPro tmp;
        private Color baseColor;
        private Vector3 startPos;
        private float duration;
        private float elapsed;
        private float riseDistance;

        public static void Spawn(
            Vector3 worldPos,
            string text,
            Color color,
            float fontSize = 5.4f,
            float duration = 1.05f,
            float riseDistance = 1.25f)
        {
            if (!Application.isPlaying || string.IsNullOrEmpty(text))
                return;

            GameObject go = new GameObject("FloatingWorldText");
            go.transform.position = worldPos + new Vector3(0f, 0.35f, 0f);

            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            if (TMP_Settings.defaultFontAsset != null)
            {
                tmp.font = TMP_Settings.defaultFontAsset;
            }
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.fontStyle = FontStyles.Bold;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.outlineWidth = 0.28f;
            tmp.outlineColor = new Color32(10, 8, 16, 245);

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sortingLayerName = "Foreground";
                mr.sortingOrder = 25;
            }

            RectTransform rt = go.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.sizeDelta = new Vector2(12f, 2.2f);
            }

            FloatingWorldText fwt = go.AddComponent<FloatingWorldText>();
            fwt.tmp = tmp;
            fwt.baseColor = color;
            fwt.startPos = go.transform.position;
            fwt.duration = Mathf.Max(0.35f, duration);
            fwt.riseDistance = riseDistance;
            fwt.StartCoroutine(fwt.AnimateRoutine());
        }

        private IEnumerator AnimateRoutine()
        {
            transform.localScale = Vector3.one * 0.65f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float easeOut = 1f - Mathf.Pow(1f - t, 3f);

                transform.position = startPos + Vector3.up * (riseDistance * easeOut);

                float scale = t < 0.16f
                    ? Mathf.Lerp(0.65f, 1.15f, t / 0.16f)
                    : Mathf.Lerp(1.15f, 1.0f, (t - 0.16f) / 0.84f);
                transform.localScale = Vector3.one * scale;

                float alpha = t > 0.60f ? Mathf.Lerp(1f, 0f, (t - 0.60f) / 0.40f) : 1f;
                if (tmp != null)
                {
                    Color c = baseColor;
                    c.a = baseColor.a * alpha;
                    tmp.color = c;
                }

                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
