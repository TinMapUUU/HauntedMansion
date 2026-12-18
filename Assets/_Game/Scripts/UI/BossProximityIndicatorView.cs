using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HauntedMansion.Core;
using HauntedMansion.Effects;
using HauntedMansion.Enemy;
using HauntedMansion.Scenario;

namespace HauntedMansion.UI
{
    // Giao diện cảnh báo vị trí Boss trong giai đoạn Ám Ảnh (Haunt):
    // 1. Mũi tên pixel màu đỏ máu (#C9182B) ghim ở rìa màn hình chỉ hướng về phía Boss
    //    mỗi khi Boss ở ngoài tầm chiếu đèn pin của người chơi (~8m) hoặc nằm ngoài khung camera.
    //    Tự động ẩn đi khi Boss tiến vào trong vùng nhìn thấy.
    // 2. Nhãn thông báo khoảng cách số phòng trực tiếp bằng tiếng Việt, cập nhật ngay khi người chơi hoặc Boss di chuyển.
    public class BossProximityIndicatorView : MonoBehaviour
    {
        public const float DefaultLanternRadius = 8.0f;

        private RectTransform canvasRect;
        private GameObject distanceBadgeObj;
        private TMP_Text distanceBadgeText;

        private GameObject arrowContainerObj;
        private RectTransform arrowContainerRect;
        private RectTransform arrowIconRect;
        private Image arrowIconImage;
        private TMP_Text arrowMiniDistText;

        private int lastRoomDistance = -1;
        private string lastDistanceMessage = "";
        private bool isArrowVisible = false;

        public bool IsDistanceBadgeVisible => distanceBadgeObj != null && distanceBadgeObj.activeSelf;
        public bool IsArrowVisible => isArrowVisible && arrowContainerObj != null && arrowContainerObj.activeSelf;
        public int LastRoomDistance => lastRoomDistance;
        public string LastDistanceMessage => lastDistanceMessage;
        public RectTransform DistanceBadgeRect => distanceBadgeObj != null ? distanceBadgeObj.GetComponent<RectTransform>() : null;

        // Khởi tạo hai thành phần UI gồm nhãn báo khoảng cách phòng và mũi tên đỏ chỉ hướng Boss trên Canvas.
        public void Initialize(Transform canvasParent, TMP_FontAsset font)
        {
            // Bỏ qua nếu hệ thống UI đã được tạo sẵn trước đó
            if (distanceBadgeObj != null)
                return;

            // Lưu tham chiếu RectTransform của Canvas cha để tính biên kẹp mũi tên
            canvasRect = canvasParent as RectTransform;
            // Chọn font chữ được truyền vào, nếu null thì dùng font mặc định của TextMeshPro
            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            // 1. Nhãn thông báo khoảng cách trực tiếp (neo ngay dưới BannerPanel tại y = -132 để không bị chồng lấp)
            distanceBadgeObj = new GameObject("BossDistanceBadge");
            distanceBadgeObj.transform.SetParent(canvasParent, false);
            RectTransform badgeRt = distanceBadgeObj.AddComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0.5f, 1f);
            badgeRt.anchorMax = new Vector2(0.5f, 1f);
            badgeRt.pivot = new Vector2(0.5f, 1f);
            badgeRt.anchoredPosition = new Vector2(0f, -132f);
            badgeRt.sizeDelta = new Vector2(520f, 48f);

            // Tạo nền màu đỏ sẫm bán trong suốt và tắt raycast để không cản thao tác chuột
            Image badgeBg = distanceBadgeObj.AddComponent<Image>();
            badgeBg.color = new Color(0.28f, 0.03f, 0.06f, 0.90f);
            badgeBg.raycastTarget = false;

            // Tạo đối tượng con chứa chữ hiển thị khoảng cách phủ kín trong nhãn (có lề hai bên)
            GameObject textObj = new GameObject("DistanceText");
            textObj.transform.SetParent(distanceBadgeObj.transform, false);
            RectTransform txtRt = textObj.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(12f, 2f);
            txtRt.offsetMax = new Vector2(-12f, -2f);

            // Cấu hình thành phần TextMeshPro cho nội dung thông báo khoảng cách
            distanceBadgeText = textObj.AddComponent<TextMeshProUGUI>();
            if (activeFont != null) distanceBadgeText.font = activeFont;
            distanceBadgeText.fontSize = 28;
            distanceBadgeText.enableAutoSizing = true;
            distanceBadgeText.fontSizeMin = 20;
            distanceBadgeText.fontSizeMax = 28;
            distanceBadgeText.alignment = TextAlignmentOptions.Center;
            distanceBadgeText.color = new Color(1.0f, 0.88f, 0.88f, 1f);
            distanceBadgeText.raycastTarget = false;

            // Tạm ẩn nhãn cho đến khi bước vào giai đoạn Ám Ảnh (Haunt)
            distanceBadgeObj.SetActive(false);

            // 2. Khung chứa mũi tên định hướng màu đỏ máu
            arrowContainerObj = new GameObject("BossBloodRedArrow");
            arrowContainerObj.transform.SetParent(canvasParent, false);
            arrowContainerRect = arrowContainerObj.AddComponent<RectTransform>();
            arrowContainerRect.anchorMin = new Vector2(0.5f, 0.5f);
            arrowContainerRect.anchorMax = new Vector2(0.5f, 0.5f);
            arrowContainerRect.pivot = new Vector2(0.5f, 0.5f);
            arrowContainerRect.sizeDelta = new Vector2(68f, 68f);

            // Tạo hình ảnh biểu tượng mũi tên pixel nằm giữa khung chứa
            GameObject iconObj = new GameObject("ArrowIcon");
            iconObj.transform.SetParent(arrowContainerObj.transform, false);
            arrowIconRect = iconObj.AddComponent<RectTransform>();
            arrowIconRect.anchorMin = new Vector2(0.5f, 0.5f);
            arrowIconRect.anchorMax = new Vector2(0.5f, 0.5f);
            arrowIconRect.sizeDelta = new Vector2(52f, 52f);
            arrowIconImage = iconObj.AddComponent<Image>();
            arrowIconImage.sprite = PixelArtUIGenerator.GetBloodRedArrowSprite();
            // Sprite đã được vẽ sẵn màu đỏ máu sắc nét (#C9182B) kèm viền sáng nên dùng Color.white để tránh ám màu kép
            arrowIconImage.color = Color.white;
            arrowIconImage.raycastTarget = false;

            // Tạo nhãn chữ nhỏ hiển thị số phòng ngay bên dưới mũi tên
            GameObject miniObj = new GameObject("MiniDistLabel");
            miniObj.transform.SetParent(arrowContainerObj.transform, false);
            RectTransform miniRt = miniObj.AddComponent<RectTransform>();
            miniRt.anchorMin = new Vector2(0.5f, 0.5f);
            miniRt.anchorMax = new Vector2(0.5f, 0.5f);
            miniRt.anchoredPosition = new Vector2(0f, -38f);
            miniRt.sizeDelta = new Vector2(110f, 28f);
            arrowMiniDistText = miniObj.AddComponent<TextMeshProUGUI>();
            if (activeFont != null) arrowMiniDistText.font = activeFont;
            arrowMiniDistText.fontSize = 24;
            arrowMiniDistText.alignment = TextAlignmentOptions.Center;
            arrowMiniDistText.color = new Color(1f, 0.30f, 0.36f, 1f);
            arrowMiniDistText.raycastTarget = false;

            // Tạm ẩn khung mũi tên lúc mới khởi tạo
            arrowContainerObj.SetActive(false);
        }

        // Quy tắc thuần (dễ kiểm thử): trả về true nếu Boss nằm ngoài bán kính đèn pin của người chơi
        // hoặc nằm ngoài vùng nhìn thấy của camera đang hoạt động.
        public static bool ShouldShowBossArrow(Vector3 playerPos, Vector3 bossPos, Camera cam, float lanternRadius = DefaultLanternRadius)
        {
            // Tính khoảng cách 2D thực tế giữa người chơi và Boss
            float dist = Vector2.Distance(playerPos, bossPos);
            // Nếu vượt quá bán kính đèn pin (tối thiểu 1m) thì cần hiện mũi tên chỉ hướng
            if (dist > Mathf.Max(1.0f, lanternRadius))
                return true;

            // Nếu có camera thì kiểm tra tọa độ viewport xem Boss có ra sát hoặc vượt mép màn hình không
            if (cam != null)
            {
                Vector3 vp = cam.WorldToViewportPoint(bossPos);
                // Hiện mũi tên nếu Boss nằm phía sau camera hoặc ngoài vùng an toàn [0.04..0.96]
                if (vp.z < 0f || vp.x < 0.04f || vp.x > 0.96f || vp.y < 0.04f || vp.y > 0.96f)
                    return true;
            }

            // Ngược lại, Boss đã nằm trong tầm nhìn rõ nên không cần hiện mũi tên
            return false;
        }

        // Tạo chuỗi thông báo tiếng Việt thân thiện theo loại Boss và số phòng cách biệt.
        public static string FormatRoomDistanceMessage(MonsterType bossType, int roomDistance)
        {
            // Lấy tên hiển thị tiếng Việt của Boss
            string bossVn = VietnameseLocalization.GetMonsterDisplayName(bossType);
            // Cách 0 phòng nghĩa là Boss đang ở cùng phòng với người chơi
            if (roomDistance == 0)
                return $"{bossVn} đang ở ngay trong phòng này!";
            // Lớn hơn 0 thì hiển thị chính xác số phòng cách biệt
            if (roomDistance > 0)
                return $"{bossVn} đang cách bạn {roomDistance} phòng";
            // Trường hợp âm (-1) là chưa nối đường tới phòng của Boss trên đồ thị
            return $"{bossVn} đang ẩn nấp đâu đó trong dinh thự...";
        }

        // Tự động làm mới trạng thái cảnh báo mỗi khung hình khi giao diện đã được khởi tạo.
        private void Update()
        {
            // Thoát sớm nếu chưa gọi Initialize
            if (distanceBadgeObj == null)
                return;

            // Cập nhật lại khoảng cách và vị trí mũi tên
            RefreshIndicator();
        }

        // Tính toán lại khoảng cách phòng, cập nhật nhãn thông báo và xoay/kẹp mũi tên đỏ lên rìa màn hình.
        public void RefreshIndicator(
            PlayerRoomTracker trackerOverride = null,
            MonsterStats bossOverride = null,
            MansionGraph graphOverride = null,
            Camera camOverride = null,
            float? lanternRadiusOverride = null)
        {
            // Không xử lý nếu các đối tượng UI chưa được tạo
            if (distanceBadgeObj == null)
                return;

            // Chỉ hiển thị cảnh báo Boss khi game đang ở pha Ám Ảnh (Haunt)
            bool isHaunt = GameManager.Instance == null || GameManager.Instance.CurrentPhase == GamePhase.Haunt;
            if (GameManager.Instance != null && GameManager.Instance.CurrentPhase != GamePhase.Haunt)
            {
                // Ẩn toàn bộ UI cảnh báo nếu đang ở pha khác (ví dụ Khám Phá)
                HideAll();
                return;
            }

            // Lấy tham chiếu Boss và tracker người chơi (ưu tiên tham số ghi đè phục vụ kiểm thử)
            MonsterStats boss = bossOverride != null ? bossOverride : FindActiveBoss();
            PlayerRoomTracker tracker = trackerOverride != null ? trackerOverride : FindAnyObjectByType<PlayerRoomTracker>();
            // Nếu không còn ở pha Haunt, Boss đã bị hạ hoặc thiếu tracker thì ẩn toàn bộ chỉ báo
            if (!isHaunt || boss == null || boss.Health <= 0 || tracker == null)
            {
                HideAll();
                return;
            }

            // Tính khoảng cách số phòng ngắn nhất trên đồ thị BFS (fallback so sánh trực tiếp khi thiếu graph)
            MansionGraph graph = graphOverride != null ? graphOverride : MansionGraph.Instance;
            int roomDist = (graph != null && tracker.CurrentRoom != null && boss.CurrentRoom != null)
                ? graph.GetRoomDistance(tracker.CurrentRoom, boss.CurrentRoom)
                : (tracker.CurrentRoom == boss.CurrentRoom && tracker.CurrentRoom != null ? 0 : -1);

            // Lưu thông số gần nhất, định dạng chuỗi thông báo và bật nhãn khoảng cách
            lastRoomDistance = roomDist;
            lastDistanceMessage = FormatRoomDistanceMessage(boss.Type, roomDist);
            distanceBadgeText.text = lastDistanceMessage;
            distanceBadgeObj.SetActive(true);

            // Kiểm tra điều kiện bật/tắt mũi tên định hướng màu đỏ máu
            Camera cam = camOverride != null ? camOverride : Camera.main;
            float lanternRadius = lanternRadiusOverride ?? ResolvePlayerLanternRadius();
            Vector3 playerPos = tracker.transform.position;
            Vector3 bossPos = boss.transform.position;

            bool showArrow = ShouldShowBossArrow(playerPos, bossPos, cam, lanternRadius);
            isArrowVisible = showArrow;
            arrowContainerObj.SetActive(showArrow);

            // Khi mũi tên được hiển thị thì tính góc xoay, vị trí bám biên và hiệu ứng nhấp nháy
            if (showArrow)
            {
                // Tính vector hướng 2D từ người chơi sang Boss (dùng hướng lên mặc định nếu hai vị trí trùng nhau)
                Vector2 dir = ((Vector2)bossPos - (Vector2)playerPos);
                if (dir.sqrMagnitude < 0.0001f)
                    dir = Vector2.up;
                dir.Normalize();

                // Đổi vector hướng sang góc độ và xoay hình ảnh mũi tên theo trục Z
                float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                arrowIconRect.localRotation = Quaternion.Euler(0f, 0f, angleDeg);

                // Kẹp vị trí mũi tên gọn gàng lên cạnh hình chữ nhật của màn hình (chừa lề 64px)
                float halfW = (canvasRect != null && canvasRect.rect.width > 100f ? canvasRect.rect.width * 0.5f : 560f) - 64f;
                float halfH = (canvasRect != null && canvasRect.rect.height > 100f ? canvasRect.rect.height * 0.5f : 320f) - 64f;
                // Tính hệ số co giãn theo từng trục rồi lấy giá trị nhỏ hơn để chạm đúng biên đầu tiên
                float scaleX = Mathf.Abs(dir.x) > 0.001f ? halfW / Mathf.Abs(dir.x) : float.MaxValue;
                float scaleY = Mathf.Abs(dir.y) > 0.001f ? halfH / Mathf.Abs(dir.y) : float.MaxValue;
                float edgeScale = Mathf.Min(scaleX, scaleY);

                // Đặt vị trí khung mũi tên trên rìa Canvas
                arrowContainerRect.anchoredPosition = dir * edgeScale;

                // Trong Play Mode tạo nhịp chớp nhẹ bằng hàm Sin để thu hút sự chú ý
                if (Application.isPlaying && arrowIconImage != null)
                {
                    float pulse = 0.86f + 0.14f * Mathf.Sin(Time.unscaledTime * 5.2f);
                    arrowIconImage.color = new Color(1.0f, pulse, pulse, 1f);
                }

                // Hiển thị số phòng rút gọn bên dưới mũi tên (hoặc dấu "!" nếu ở cùng phòng / chưa rõ)
                arrowMiniDistText.text = roomDist > 0 ? $"{roomDist} ph." : "!";
            }
        }

        // Ẩn toàn bộ nhãn khoảng cách và mũi tên định hướng đồng thời đặt lại trạng thái lưu tạm.
        public void HideAll()
        {
            isArrowVisible = false;
            lastRoomDistance = -1;
            // Chỉ gọi SetActive nếu GameObject tương ứng đã được tạo
            if (distanceBadgeObj != null) distanceBadgeObj.SetActive(false);
            if (arrowContainerObj != null) arrowContainerObj.SetActive(false);
        }

        // Đọc bán kính ngoài thực tế của đèn pin người chơi từ MansionLightingManager, nếu không có thì dùng giá trị mặc định.
        private static float ResolvePlayerLanternRadius()
        {
            // Kiểm tra quản lý ánh sáng và nguồn sáng đèn pin đều tồn tại
            if (MansionLightingManager.Instance != null && MansionLightingManager.Instance.PlayerLanternLight != null)
            {
                // Trả về bán kính đèn pin hiện tại (chặn tối thiểu 2m)
                return Mathf.Max(2f, MansionLightingManager.Instance.PlayerLanternLight.pointLightOuterRadius);
            }
            // Dùng bán kính mặc định khi chưa có hệ thống ánh sáng
            return DefaultLanternRadius;
        }

        // Tìm thực thể Boss (Maniac hoặc Ghost) đang còn sống và hoạt động trong màn chơi.
        private static MonsterStats FindActiveBoss()
        {
            // Ưu tiên lấy nhanh từ HauntSpawnManager nếu Boss đã được lưu tham chiếu
            if (HauntSpawnManager.Instance != null && HauntSpawnManager.Instance.SpawnedBoss != null)
                return HauntSpawnManager.Instance.SpawnedBoss;

            // Nếu chưa có thì duyệt các MonsterStats đang bật trong scene để tìm Boss còn máu
            MonsterStats[] all = FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude);
            foreach (var m in all)
            {
                // Trả về thực thể đầu tiên có máu > 0 thuộc loại Maniac hoặc Ghost
                if (m != null && m.Health > 0 && (m.Type == MonsterType.Maniac || m.Type == MonsterType.Ghost))
                    return m;
            }
            // Không tìm thấy Boss nào đang hoạt động
            return null;
        }
    }
}
