using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HauntedMansion.Core;
using HauntedMansion.Effects;
using HauntedMansion.Enemy;
using HauntedMansion.Scenario;

namespace HauntedMansion.UI
{
    /// <summary>
    /// Haunt-phase Boss Awareness UI:
    /// 1. Blood-red (#C9182B) directional pixel arrow pinned to the screen edge pointing toward the Boss
    ///    whenever the Boss is outside the player's visible lantern radius (~8m) OR outside camera viewport.
    ///    Hides automatically when the Boss enters visible range.
    /// 2. Live Vietnamese room distance notification ("[Tên Boss] đang cách bạn X phòng" /
    ///    "[Tên Boss] đang ở ngay trong phòng này!") updated immediately whenever Player or Boss moves.
    /// </summary>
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

        public void Initialize(Transform canvasParent, TMP_FontAsset font)
        {
            if (distanceBadgeObj != null)
                return;

            canvasRect = canvasParent as RectTransform;
            TMP_FontAsset activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            // 1. Live Distance Notification Badge (docked cleanly below BannerPanel at y = -132 so they NEVER overlap!)
            distanceBadgeObj = new GameObject("BossDistanceBadge");
            distanceBadgeObj.transform.SetParent(canvasParent, false);
            RectTransform badgeRt = distanceBadgeObj.AddComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(0.5f, 1f);
            badgeRt.anchorMax = new Vector2(0.5f, 1f);
            badgeRt.pivot = new Vector2(0.5f, 1f);
            badgeRt.anchoredPosition = new Vector2(0f, -132f);
            badgeRt.sizeDelta = new Vector2(520f, 48f);

            Image badgeBg = distanceBadgeObj.AddComponent<Image>();
            badgeBg.color = new Color(0.28f, 0.03f, 0.06f, 0.90f);
            badgeBg.raycastTarget = false;

            GameObject textObj = new GameObject("DistanceText");
            textObj.transform.SetParent(distanceBadgeObj.transform, false);
            RectTransform txtRt = textObj.AddComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(12f, 2f);
            txtRt.offsetMax = new Vector2(-12f, -2f);

            distanceBadgeText = textObj.AddComponent<TextMeshProUGUI>();
            if (activeFont != null) distanceBadgeText.font = activeFont;
            distanceBadgeText.fontSize = 28;
            distanceBadgeText.enableAutoSizing = true;
            distanceBadgeText.fontSizeMin = 20;
            distanceBadgeText.fontSizeMax = 28;
            distanceBadgeText.alignment = TextAlignmentOptions.Center;
            distanceBadgeText.color = new Color(1.0f, 0.88f, 0.88f, 1f);
            distanceBadgeText.raycastTarget = false;

            distanceBadgeObj.SetActive(false);

            // 2. Blood-Red Directional Arrow Container
            arrowContainerObj = new GameObject("BossBloodRedArrow");
            arrowContainerObj.transform.SetParent(canvasParent, false);
            arrowContainerRect = arrowContainerObj.AddComponent<RectTransform>();
            arrowContainerRect.anchorMin = new Vector2(0.5f, 0.5f);
            arrowContainerRect.anchorMax = new Vector2(0.5f, 0.5f);
            arrowContainerRect.pivot = new Vector2(0.5f, 0.5f);
            arrowContainerRect.sizeDelta = new Vector2(68f, 68f);

            GameObject iconObj = new GameObject("ArrowIcon");
            iconObj.transform.SetParent(arrowContainerObj.transform, false);
            arrowIconRect = iconObj.AddComponent<RectTransform>();
            arrowIconRect.anchorMin = new Vector2(0.5f, 0.5f);
            arrowIconRect.anchorMax = new Vector2(0.5f, 0.5f);
            arrowIconRect.sizeDelta = new Vector2(52f, 52f);
            arrowIconImage = iconObj.AddComponent<Image>();
            arrowIconImage.sprite = PixelArtUIGenerator.GetBloodRedArrowSprite();
            // Sprite is already painted in crisp blood-red (#C9182B) with bright highlights — use Color.white to avoid double-tint muddying!
            arrowIconImage.color = Color.white;
            arrowIconImage.raycastTarget = false;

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

            arrowContainerObj.SetActive(false);
        }

        /// <summary>
        /// Pure test-friendly rule: returns true if Boss is outside the player's visible lantern radius
        /// OR outside the active camera viewport.
        /// </summary>
        public static bool ShouldShowBossArrow(Vector3 playerPos, Vector3 bossPos, Camera cam, float lanternRadius = DefaultLanternRadius)
        {
            float dist = Vector2.Distance(playerPos, bossPos);
            if (dist > Mathf.Max(1.0f, lanternRadius))
                return true;

            if (cam != null)
            {
                Vector3 vp = cam.WorldToViewportPoint(bossPos);
                if (vp.z < 0f || vp.x < 0.04f || vp.x > 0.96f || vp.y < 0.04f || vp.y > 0.96f)
                    return true;
            }

            return false;
        }

        public static string FormatRoomDistanceMessage(MonsterType bossType, int roomDistance)
        {
            string bossVn = VietnameseLocalization.GetMonsterDisplayName(bossType);
            if (roomDistance == 0)
                return $"{bossVn} đang ở ngay trong phòng này!";
            if (roomDistance > 0)
                return $"{bossVn} đang cách bạn {roomDistance} phòng";
            return $"{bossVn} đang ẩn nấp đâu đó trong dinh thự...";
        }

        private void Update()
        {
            if (distanceBadgeObj == null)
                return;

            RefreshIndicator();
        }

        public void RefreshIndicator(
            PlayerRoomTracker trackerOverride = null,
            MonsterStats bossOverride = null,
            MansionGraph graphOverride = null,
            Camera camOverride = null,
            float? lanternRadiusOverride = null)
        {
            if (distanceBadgeObj == null)
                return;

            bool isHaunt = GameManager.Instance == null || GameManager.Instance.CurrentPhase == GamePhase.Haunt;
            if (GameManager.Instance != null && GameManager.Instance.CurrentPhase != GamePhase.Haunt)
            {
                HideAll();
                return;
            }

            MonsterStats boss = bossOverride != null ? bossOverride : FindActiveBoss();
            PlayerRoomTracker tracker = trackerOverride != null ? trackerOverride : FindAnyObjectByType<PlayerRoomTracker>();
            if (!isHaunt || boss == null || boss.Health <= 0 || tracker == null)
            {
                HideAll();
                return;
            }

            MansionGraph graph = graphOverride != null ? graphOverride : MansionGraph.Instance;
            int roomDist = (graph != null && tracker.CurrentRoom != null && boss.CurrentRoom != null)
                ? graph.GetRoomDistance(tracker.CurrentRoom, boss.CurrentRoom)
                : (tracker.CurrentRoom == boss.CurrentRoom && tracker.CurrentRoom != null ? 0 : -1);

            lastRoomDistance = roomDist;
            lastDistanceMessage = FormatRoomDistanceMessage(boss.Type, roomDist);
            distanceBadgeText.text = lastDistanceMessage;
            distanceBadgeObj.SetActive(true);

            // Check blood-red arrow visibility
            Camera cam = camOverride != null ? camOverride : Camera.main;
            float lanternRadius = lanternRadiusOverride ?? ResolvePlayerLanternRadius();
            Vector3 playerPos = tracker.transform.position;
            Vector3 bossPos = boss.transform.position;

            bool showArrow = ShouldShowBossArrow(playerPos, bossPos, cam, lanternRadius);
            isArrowVisible = showArrow;
            arrowContainerObj.SetActive(showArrow);

            if (showArrow)
            {
                Vector2 dir = ((Vector2)bossPos - (Vector2)playerPos);
                if (dir.sqrMagnitude < 0.0001f)
                    dir = Vector2.up;
                dir.Normalize();

                float angleDeg = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                arrowIconRect.localRotation = Quaternion.Euler(0f, 0f, angleDeg);

                // Clamp arrow cleanly onto screen edge rectangle
                float halfW = (canvasRect != null && canvasRect.rect.width > 100f ? canvasRect.rect.width * 0.5f : 560f) - 64f;
                float halfH = (canvasRect != null && canvasRect.rect.height > 100f ? canvasRect.rect.height * 0.5f : 320f) - 64f;
                float scaleX = Mathf.Abs(dir.x) > 0.001f ? halfW / Mathf.Abs(dir.x) : float.MaxValue;
                float scaleY = Mathf.Abs(dir.y) > 0.001f ? halfH / Mathf.Abs(dir.y) : float.MaxValue;
                float edgeScale = Mathf.Min(scaleX, scaleY);

                arrowContainerRect.anchoredPosition = dir * edgeScale;

                if (Application.isPlaying && arrowIconImage != null)
                {
                    float pulse = 0.86f + 0.14f * Mathf.Sin(Time.unscaledTime * 5.2f);
                    arrowIconImage.color = new Color(1.0f, pulse, pulse, 1f);
                }

                arrowMiniDistText.text = roomDist > 0 ? $"{roomDist} ph." : "!";
            }
        }

        public void HideAll()
        {
            isArrowVisible = false;
            lastRoomDistance = -1;
            if (distanceBadgeObj != null) distanceBadgeObj.SetActive(false);
            if (arrowContainerObj != null) arrowContainerObj.SetActive(false);
        }

        private static float ResolvePlayerLanternRadius()
        {
            if (MansionLightingManager.Instance != null && MansionLightingManager.Instance.PlayerLanternLight != null)
            {
                return Mathf.Max(2f, MansionLightingManager.Instance.PlayerLanternLight.pointLightOuterRadius);
            }
            return DefaultLanternRadius;
        }

        private static MonsterStats FindActiveBoss()
        {
            if (HauntSpawnManager.Instance != null && HauntSpawnManager.Instance.SpawnedBoss != null)
                return HauntSpawnManager.Instance.SpawnedBoss;

            MonsterStats[] all = FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude);
            foreach (var m in all)
            {
                if (m != null && m.Health > 0 && (m.Type == MonsterType.Maniac || m.Type == MonsterType.Ghost))
                    return m;
            }
            return null;
        }
    }
}
