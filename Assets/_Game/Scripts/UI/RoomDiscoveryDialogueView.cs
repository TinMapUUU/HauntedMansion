using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HauntedMansion.Core;

namespace HauntedMansion.UI
{
    // Hộp thoại khám phá phòng kiểu RPG pixel cổ điển đặt ở cạnh dưới giữa màn hình:
    // - Kích hoạt khi đặt phòng mới ([Enter]): "Đã tìm thấy phòng [Tên Phòng Tiếng Việt]!" kèm câu dẫn ngắn.
    // - Kích hoạt khi đặt phòng cuối cùng (11/11): "Bạn đã khám phá hết dinh thự!".
    // - Không chặn gameplay (không khóa WASD hay raycast) và tự mờ dần sau vài giây.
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

        // Khởi tạo giao diện khung hội thoại vàng cổ điển và nền xanh đen phía trong.
        public void Initialize(Transform canvasParent, TMP_FontAsset font)
        {
            // Bỏ qua nếu hộp thoại đã được tạo trước đó.
            if (boxRoot != null)
                return;

            // Dùng font truyền vào hoặc dự phòng font TMP mặc định.
            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            // Tạo object gốc neo ở cạnh dưới giữa màn hình.
            boxRoot = new GameObject("RoomDiscovery_PixelDialogue");
            boxRoot.transform.SetParent(canvasParent, false);
            RectTransform rootRt = boxRoot.AddComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 0f);
            rootRt.anchorMax = new Vector2(0.5f, 0f);
            rootRt.pivot = new Vector2(0.5f, 0f);
            rootRt.anchoredPosition = new Vector2(0f, 18f);
            rootRt.sizeDelta = new Vector2(860f, 138f);

            // Khung viền pixel RPG màu vàng đồng cổ điển (tắt raycast để không cản thao tác chuột).
            Image borderImg = boxRoot.AddComponent<Image>();
            borderImg.color = new Color(0.84f, 0.72f, 0.44f, 0.96f);
            borderImg.raycastTarget = false;

            // Thêm CanvasGroup để điều khiển hiệu ứng fade in/out và đảm bảo không chặn click.
            canvasGroup = boxRoot.AddComponent<CanvasGroup>();
            canvasGroup.blocksRaycasts = false;
            canvasGroup.interactable = false;

            // Tạo tấm nền tối màu obsidian bên trong viền (thụt vào 5px mỗi cạnh).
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

            // Nhãn tiêu đề người dẫn chuyện / tiến độ bản đồ ở trên cùng.
            speakerHeaderText = CreateText(inner.transform, "SpeakerTag", activeFont, 24, TextAlignmentOptions.Left,
                new Color(0.95f, 0.78f, 0.36f), new Vector2(0f, 44f), new Vector2(816f, 28f));

            // Dòng thông báo chính cỡ lớn màu trắng.
            mainDialogueText = CreateText(inner.transform, "MainLine", activeFont, 32, TextAlignmentOptions.Left,
                Color.white, new Vector2(0f, 8f), new Vector2(816f, 38f));

            // Dòng mô tả không khí phòng bên dưới (cho phép tự xuống dòng).
            subDialogueText = CreateText(inner.transform, "SubLine", activeFont, 24, TextAlignmentOptions.TopLeft,
                new Color(0.82f, 0.86f, 0.95f), new Vector2(0f, -32f), new Vector2(816f, 46f));
            subDialogueText.textWrappingMode = TextWrappingModes.Normal;

            // Mặc định ẩn hộp thoại cho đến khi có phòng mới được khám phá.
            boxRoot.SetActive(false);
        }

        // Hiển thị thông báo khi đặt một phòng mới hoặc khi đã khám phá xong toàn bộ dinh thự.
        public void ShowRoomDiscovered(string roomName, string atmosphericLine, int placedCount, int maxTotalRooms)
        {
            // Bỏ qua nếu UI chưa được khởi tạo.
            if (boxRoot == null)
                return;

            // Chuyển tên phòng sang tiếng Việt và kiểm tra đã đạt giới hạn tổng số phòng chưa.
            string vnRoom = VietnameseLocalization.GetRoomDisplayName(roomName);
            bool allExplored = maxTotalRooms > 0 && placedCount >= maxTotalRooms;

            // Nếu là phòng cuối cùng thì hiển thị thông điệp hoàn tất bản đồ với thời gian lâu hơn.
            if (allExplored)
            {
                speakerHeaderText.text = $"[ HOÀN TẤT BẢN ĐỒ — {placedCount}/{maxTotalRooms} PHÒNG ]";
                lastMainMessage = "Bạn đã khám phá hết dinh thự!";
                lastSubMessage = $"Phòng cuối cùng: {vnRoom}. Toàn bộ các cánh cửa bên ngoài đã khóa chặt!";
                totalDuration = 5.5f;
            }
            // Ngược lại hiển thị thông báo phòng mới vừa tìm thấy kèm mô tả bầu không khí.
            else
            {
                speakerHeaderText.text = $"[ KHÁM PHÁ PHÒNG MỚI — {placedCount}/{maxTotalRooms} ]";
                lastMainMessage = $"Đã tìm thấy phòng {vnRoom}!";
                lastSubMessage = !string.IsNullOrWhiteSpace(atmosphericLine)
                    ? atmosphericLine
                    : $"Bản đồ Minimap đã cập nhật vị trí phòng {vnRoom}.";
                totalDuration = 4.4f;
            }

            // Cập nhật nội dung hiển thị và đặt lại bộ đếm thời gian.
            mainDialogueText.text = lastMainMessage;
            subDialogueText.text = lastSubMessage;
            remainingTimer = totalDuration;

            // Hiện hộp thoại với alpha đầy đủ và phát âm thanh khám phá phòng.
            boxRoot.SetActive(true);
            if (canvasGroup != null)
                canvasGroup.alpha = 1f;
            if (Application.isPlaying)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Room_Discover);
        }

        // Ẩn ngay hộp thoại khám phá phòng và đưa bộ đếm về 0.
        public void Hide()
        {
            remainingTimer = 0f;
            // Tắt GameObject gốc nếu tồn tại.
            if (boxRoot != null)
                boxRoot.SetActive(false);
            // Đưa alpha về 0 để đồng bộ trạng thái.
            if (canvasGroup != null)
                canvasGroup.alpha = 0f;
        }

        // Đếm ngược thời gian hiển thị theo thời gian thực (unscaledDeltaTime) và xử lý hiệu ứng mờ vào/ra.
        private void Update()
        {
            // Không xử lý nếu hộp thoại đang tắt hoặc chưa khởi tạo.
            if (remainingTimer <= 0f || boxRoot == null)
                return;

            // Trừ thời gian không chịu ảnh hưởng bởi Time.timeScale.
            remainingTimer -= Time.unscaledDeltaTime;
            // Hết thời gian thì ẩn hộp thoại.
            if (remainingTimer <= 0f)
            {
                Hide();
                return;
            }

            // Tính độ mờ mượt lúc mới hiện (0.22s đầu) và lúc sắp biến mất (0.55s cuối).
            if (canvasGroup != null)
            {
                float elapsed = totalDuration - remainingTimer;
                float fadeIn = Mathf.Clamp01(elapsed / 0.22f);
                float fadeOut = Mathf.Clamp01(remainingTimer / 0.55f);
                canvasGroup.alpha = Mathf.Min(fadeIn, fadeOut);
            }
        }

        // Tạo đối tượng chữ TextMeshProUGUI con neo tâm và tắt raycast.
        private static TMP_Text CreateText(
            Transform parent, string name, TMP_FontAsset font, float size,
            TextAlignmentOptions align, Color color, Vector2 pos, Vector2 sizeDelta)
        {
            // Dựng GameObject và định vị RectTransform ở tâm khung chứa.
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            // Thêm component chữ, áp dụng font, cỡ chữ, căn lề và màu.
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            // Trả về đối tượng chữ vừa tạo.
            return tmp;
        }
    }
}
