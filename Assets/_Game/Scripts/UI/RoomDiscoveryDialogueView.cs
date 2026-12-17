using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HauntedMansion.Core;

namespace HauntedMansion.UI
{
    /// <summary>
    /// Classic Pixel RPG Room Discovery Dialogue Box at bottom-center of screen:
    /// - Triggered on room placement ([Enter]): "Đã tìm thấy phòng [Tên Phòng Tiếng Việt]!" + brief line.
    /// - Triggered when the final room (11/11) is placed: "Bạn đã khám phá hết dinh thự!".
    /// - Non-blocking (never locks WASD or raycasts) and auto-fades cleanly after a few seconds.
    /// </summary>
    public class RoomDiscoveryDialogueView : MonoBehaviour
    {
        private GameObject boxRoot;
        private CanvasGroup canvasGroup;
        private TMP_Text speakerHeaderText;
        private TMP_Text mainDialogueText;
        private TMP_Text subDialogueText;

        private float remainingTimer = 0f;
        private float totalDuration = 4.5f;
        private string lastMainMessage = "";
        private string lastSubMessage = "";

        public bool IsShowing => boxRoot != null && boxRoot.activeSelf && remainingTimer > 0f;
        public string LastMainMessage => lastMainMessage;
        public string LastSubMessage => lastSubMessage;

        public void Initialize(Transform canvasParent, TMP_FontAsset font)
        {
            if (boxRoot != null)
                return;

            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            boxRoot = new GameObject("RoomDiscovery_PixelDialogue");
            boxRoot.transform.SetParent(canvasParent, false);
            RectTransform rootRt = boxRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 0f);
            rootRt.anchorMax = new Vector2(0.5f, 0f);
            rootRt.pivot = new Vector2(0.5f, 0f);
            rootRt.anchoredPosition = new Vector2(0f, 18f);
            rootRt.sizeDelta = new Vector2(860f, 138f);

            // Outer RPG pixel frame
            Image borderImg = boxRoot.AddComponent<Image>();
            borderImg.color = new Color(0.84f, 0.72f, 0.44f, 0.96f); // Antique gold pixel border
            borderImg.raycastTarget = false;

            canvasGroup = boxRoot.AddComponent<CanvasGroup>();
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;

            // Inner obsidian dialogue panel
            GameObject inner = new GameObject("DialogueInner");
            inner.transform.SetParent(boxRoot.transform, false);
            RectTransform inRt = inner.AddComponent<RectTransform>();
            inRt.anchorMin = Vector2.zero;
            inRt.anchorMax = Vector2.one;
            inRt.offsetMin = new Vector2(5f, 5f);
            inRt.offsetMax = new Vector2(-5f, -5f);
            Image inImg = inner.AddComponent<Image>();
            inImg.color = new Color(0.05f, 0.05f, 0.11f, 0.94f);
            inImg.raycastTarget = false;

            speakerHeaderText = CreateText(inner.transform, "SpeakerTag", activeFont, 24, TextAlignmentOptions.Left,
                new Color(0.95f, 0.78f, 0.36f), new Vector2(0f, 44f), new Vector2(816f, 28f));

            mainDialogueText = CreateText(inner.transform, "MainLine", activeFont, 32, TextAlignmentOptions.Left,
                Color.white, new Vector2(0f, 8f), new Vector2(816f, 38f));

            subDialogueText = CreateText(inner.transform, "SubLine", activeFont, 24, TextAlignmentOptions.TopLeft,
                new Color(0.82f, 0.86f, 0.95f), new Vector2(0f, -32f), new Vector2(816f, 46f));
            subDialogueText.textWrappingMode = TextWrappingModes.Normal;

            boxRoot.SetActive(false);
        }

        public void ShowRoomDiscovered(string roomName, string atmosphericLine, int placedCount, int maxTotalRooms)
        {
            if (boxRoot == null)
                return;

            string vnRoom = VietnameseLocalization.GetRoomDisplayName(roomName);
            bool allExplored = maxTotalRooms > 0 && placedCount >= maxTotalRooms;

            if (allExplored)
            {
                speakerHeaderText.text = $"[ HOÀN TẤT BẢN ĐỒ — {placedCount}/{maxTotalRooms} PHÒNG ]";
                lastMainMessage = "Bạn đã khám phá hết dinh thự!";
                lastSubMessage = $"Phòng cuối cùng: {vnRoom}. Toàn bộ các cánh cửa bên ngoài đã khóa chặt!";
                totalDuration = 5.5f;
            }
            else
            {
                speakerHeaderText.text = $"[ KHÁM PHÁ PHÒNG MỚI — {placedCount}/{maxTotalRooms} ]";
                lastMainMessage = $"Đã tìm thấy phòng {vnRoom}!";
                lastSubMessage = !string.IsNullOrWhiteSpace(atmosphericLine)
                    ? atmosphericLine
                    : $"Bản đồ Minimap đã cập nhật vị trí phòng {vnRoom}.";
                totalDuration = 4.4f;
            }

            mainDialogueText.text = lastMainMessage;
            subDialogueText.text = lastSubMessage;
            remainingTimer = totalDuration;

            boxRoot.SetActive(true);
            if (canvasGroup != null)
                canvasGroup.alpha = 1f;
            if (Application.isPlaying)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Room_Discover);
        }

        public void Hide()
        {
            remainingTimer = 0f;
            if (boxRoot != null)
                boxRoot.SetActive(false);
            if (canvasGroup != null)
                canvasGroup.alpha = 0f;
        }

        private void Update()
        {
            if (remainingTimer <= 0f || boxRoot == null)
                return;

            remainingTimer -= Time.unscaledDeltaTime;
            if (remainingTimer <= 0f)
            {
                Hide();
                return;
            }

            if (canvasGroup != null)
            {
                float elapsed = totalDuration - remainingTimer;
                float fadeIn = Mathf.Clamp01(elapsed / 0.22f);
                float fadeOut = Mathf.Clamp01(remainingTimer / 0.55f);
                canvasGroup.alpha = Mathf.Min(fadeIn, fadeOut);
            }
        }

        private static TMP_Text CreateText(
            Transform parent, string name, TMP_FontAsset font, float size,
            TextAlignmentOptions align, Color color, Vector2 pos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }
    }
}
