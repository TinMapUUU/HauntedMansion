using UnityEngine;
using UnityEngine.Rendering.Universal;
using HauntedMansion.Core;
using HauntedMansion.Dice;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.UI;

namespace HauntedMansion.Map
{
    /// <summary>
    /// Conservatory Bait Trap (toxic red flowers hiding a gleaming golden herb/treasure lure):
    /// Stepping into the flower bursts red pollen, disables that flower's lure, and triggers
    /// a Speed dodge roll on the 3/4 Dice Tray:
    /// - >= 3: Escape with -1 turn movement step.
    /// - <= 2: Suffer permanent -1 Speed or -1 Might real stat loss (lethal if reaching 0!).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ToxicFlowerHazard : MonoBehaviour
    {
        public const int DefaultDodgePassThreshold = 3;
        private static Sprite sharedLureSparkleSprite;

        [SerializeField] private int speedPenalty = 1;
        [SerializeField] private string warningTitle = "BẪY PHẤN HOA ĐỘC";
        [SerializeField] private string warningMessage = "Bào tử hoa đỏ thẫm bùng lên! (-1 bước đi lượt này)";
        [SerializeField] private float explorationCooldownSeconds = 6f;
        [SerializeField] private GameObject goldenLureObject;

        private int lastTriggeredTurn = int.MinValue;
        private float lastTriggerTime = -999f;
        private bool playerCurrentlyInside = false;
        private bool lureConsumed = false;
        private SpriteRenderer lureSpriteRenderer;
        private Light2D lureGlowLight;
        private Vector3 lureBaseLocalPos = new Vector3(0f, 0.35f, 0f);
        private SpriteRenderer flowerBodyRenderer;
        private Color initialFlowerColor = Color.white;
        private bool initialFlowerColorCached = false;
        private Coroutine flowerFlashCoroutine;

        public int SpeedPenalty => speedPenalty;
        public int LastTriggeredTurn => lastTriggeredTurn;
        public bool HasActiveGoldenLure => !lureConsumed && goldenLureObject != null && goldenLureObject.activeSelf;
        public bool IsLureConsumed => lureConsumed;
        public Color CurrentFlowerColor
        {
            get
            {
                SpriteRenderer sr = ResolveFlowerBodyRenderer();
                return sr != null ? sr.color : initialFlowerColor;
            }
        }

        private SpriteRenderer ResolveFlowerBodyRenderer()
        {
            if (flowerBodyRenderer == null)
            {
                SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null && renderers[i] != lureSpriteRenderer)
                    {
                        flowerBodyRenderer = renderers[i];
                        break;
                    }
                }
            }
            if (flowerBodyRenderer != null && !initialFlowerColorCached)
            {
                initialFlowerColor = flowerBodyRenderer.color;
                initialFlowerColorCached = true;
            }
            return flowerBodyRenderer;
        }

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
            EnsureGoldenLureVisual();
            ResolveFlowerBodyRenderer();
        }

        public void EnsureGoldenLureVisual()
        {
            if (goldenLureObject == null)
            {
                Transform existing = transform.Find("GoldenLureSparkle");
                if (existing != null)
                {
                    goldenLureObject = existing.gameObject;
                }
                else
                {
                    goldenLureObject = new GameObject("GoldenLureSparkle");
                    goldenLureObject.transform.SetParent(transform, false);
                    goldenLureObject.transform.localPosition = lureBaseLocalPos;
                    goldenLureObject.transform.localScale = new Vector3(0.65f, 0.65f, 1f);
                }
            }

            lureSpriteRenderer = goldenLureObject.GetComponent<SpriteRenderer>();
            if (lureSpriteRenderer == null)
                lureSpriteRenderer = goldenLureObject.AddComponent<SpriteRenderer>();
            if (lureSpriteRenderer.sprite == null)
                lureSpriteRenderer.sprite = GetOrCreateGoldenLureSprite();
            lureSpriteRenderer.sortingLayerName = "Props";
            lureSpriteRenderer.sortingOrder = 6;
            lureSpriteRenderer.color = new Color(1.0f, 0.90f, 0.34f, 0.96f);

            lureGlowLight = goldenLureObject.GetComponent<Light2D>();
            if (lureGlowLight == null)
            {
                lureGlowLight = goldenLureObject.AddComponent<Light2D>();
                lureGlowLight.lightType = Light2D.LightType.Point;
                lureGlowLight.color = new Color(1.0f, 0.86f, 0.30f, 1.0f);
                lureGlowLight.intensity = 1.05f;
                lureGlowLight.pointLightInnerRadius = 0.25f;
                lureGlowLight.pointLightOuterRadius = 2.4f;
                lureGlowLight.falloffIntensity = 0.55f;
            }

            goldenLureObject.SetActive(!lureConsumed);
        }

        private void Update()
        {
            if (!lureConsumed && goldenLureObject != null && goldenLureObject.activeSelf && Application.isPlaying)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.8f + transform.position.x);
                goldenLureObject.transform.localPosition = lureBaseLocalPos + new Vector3(0f, pulse * 0.14f, 0f);
                float sc = Mathf.Lerp(0.55f, 0.78f, pulse);
                goldenLureObject.transform.localScale = new Vector3(sc, sc, 1f);
                if (lureGlowLight != null)
                    lureGlowLight.intensity = Mathf.Lerp(0.75f, 1.35f, pulse);
            }
        }

        private void OnTriggerEnter2D(Collider2D other) // Hàm Unity tự gọi khi có collider khác bước vào vùng trigger hoa độc
        {
            if (other == null || playerCurrentlyInside || ModalInputLock.IsAnyModalOpen) // Bỏ qua nếu collider rỗng, người chơi đã đứng sẵn trong vùng hoặc đang mở modal
                return; // Thoát hàm để không kích hoạt phạt độc liên tiếp nhiều lần trong cùng lúc

            PlayerRoomTracker tracker = other.GetComponent<PlayerRoomTracker>(); // Thử lấy component PlayerRoomTracker trực tiếp trên đối tượng vừa chạm vùng trigger
            if (tracker == null) tracker = other.GetComponentInParent<PlayerRoomTracker>(); // Nếu collider nằm ở object con, tìm ngược lên cha để lấy PlayerRoomTracker
            if (tracker == null) // Kiểm tra đối tượng vừa bước vào có phải là nhân vật người chơi không
                return; // Nếu không phải người chơi (ví dụ quái vật) thì thoát hàm, không tính bẫy

            playerCurrentlyInside = true; // Đánh dấu người chơi đang đứng trong vùng nguy hiểm để tránh kích hoạt trùng
            TryApplyHazard(tracker); // Gọi hàm xử lý kiểm tra điều kiện và áp dụng sát thương hoa độc
        }

        private void OnTriggerExit2D(Collider2D other) // Hàm Unity gọi khi đối tượng rời khỏi vùng trigger để đặt lại trạng thái
        {
            if (other == null)
                return;

            PlayerRoomTracker tracker = other.GetComponent<PlayerRoomTracker>();
            if (tracker == null) tracker = other.GetComponentInParent<PlayerRoomTracker>();
            if (tracker != null)
            {
                playerCurrentlyInside = false;
            }
        }

        /// <summary>
        /// Triggers the toxic flower bait trap once per turn (or cooldown window during Exploration).
        /// - If PlayerStats exists: disables golden lure, bursts red pollen, and rolls Speed dodge
        ///   (>= 3: -1 turn step; <= 2: permanent -1 Speed or -1 Might real stat damage — lethal if 0!).
        /// - If PlayerStats is absent (isolated tracker test): applies -1 turn step directly.
        /// </summary>
        public bool TryApplyHazard(
            PlayerRoomTracker tracker,
            int? turnOverride = null,
            int? forcedDodgeRollTotal = null,
            StatType? forcedPermanentPenaltyStat = null)
        {
            if (tracker == null || speedPenalty <= 0)
                return false;

            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
            {
                return false;
            }

            int currentTurn = turnOverride ?? (TurnManager.Instance != null ? TurnManager.Instance.TurnNumber : 0);
            if (currentTurn > 0)
            {
                if (lastTriggeredTurn == currentTurn)
                    return false;
                lastTriggeredTurn = currentTurn;
            }
            else
            {
                if (Application.isPlaying && Time.time - lastTriggerTime < explorationCooldownSeconds)
                    return false;
                if (!Application.isPlaying && lastTriggeredTurn == 0)
                    return false;
                lastTriggeredTurn = 0;
                lastTriggerTime = Time.time;
            }

            // Disable the golden lure once sprung
            ConsumeLure();

            PlayerStats playerStats = tracker.GetComponent<PlayerStats>();
            if (playerStats == null)
            {
                int newSpeed = Mathf.Max(0, tracker.SpeedPoints - speedPenalty);
                tracker.SetSpeedPoints(newSpeed);
                Debug.LogWarning($"[ToxicFlowerHazard] {warningTitle}: {warningMessage} (Speed -> {newSpeed})");
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowLoreToast(warningTitle, warningMessage, 4.0f);
                }
                return true;
            }

            int speedDice = Mathf.Max(1, playerStats.GetEffectiveSpeed(InventoryManager.Instance));
            int[] rolls;
            int total;
            if (forcedDodgeRollTotal.HasValue)
            {
                total = Mathf.Max(0, forcedDodgeRollTotal.Value);
                rolls = new[] { total };
            }
            else
            {
                total = DiceSystem.RollTotal(speedDice, "Toxic Flower Speed Dodge Roll", out rolls);
            }

            StatType penaltyStat = forcedPermanentPenaltyStat ?? (UnityEngine.Random.value < 0.5f ? StatType.Speed : StatType.Might);
            string penaltyStatVn = VietnameseLocalization.GetStatDisplayName(penaltyStat);
            bool dodged = total >= DefaultDodgePassThreshold;
            string outcomeSummary = dodged
                ? "Kịp che mũi thoát khỏi đám phấn độc đỏ! (-1 bước di chuyển lượt này)"
                : $"Hít phải phấn hoa độc chết người! Bạn mất vĩnh viễn -1 {penaltyStatVn}!";

            if (Application.isPlaying && UIManager.Instance != null && !forcedDodgeRollTotal.HasValue)
            {
                UIManager.Instance.ShowSingleRollDiceTray(
                    title: "BẪY MỒI NHỬ — BỤI HOA ĐỘC NHÀ KÍNH",
                    subtitle: $"Mồi vàng là cái bẫy! Tung {speedDice} xúc xắc Tốc Độ để né (>= {DefaultDodgePassThreshold} thoát, <= {DefaultDodgePassThreshold - 1} trúng độc thật)",
                    rolls: rolls,
                    total: total,
                    outcomeSummary: outcomeSummary,
                    autoDismissSeconds: 0f,
                    onFinished: () => ApplyDodgeOutcome(tracker, playerStats, dodged, penaltyStat, outcomeSummary),
                    interactivePlayerThrow: true);
            }
            else
            {
                ApplyDodgeOutcome(tracker, playerStats, dodged, penaltyStat, outcomeSummary);
            }

            return true;
        }

        private void ApplyDodgeOutcome(
            PlayerRoomTracker tracker,
            PlayerStats playerStats,
            bool dodged,
            StatType penaltyStat,
            string summary)
        {
            if (dodged)
            {
                int newSteps = Mathf.Max(0, tracker.SpeedPoints - speedPenalty);
                tracker.SetSpeedPoints(newSteps);
            }
            else
            {
                if (GameManager.Instance != null)
                    GameManager.Instance.BindPlayerEvents();
                playerStats.TakeDamage(penaltyStat, 1);
            }

            Debug.LogWarning($"[ToxicFlowerHazard] Dodge={dodged}: {summary}");
            if (UIManager.Instance != null &&
                (GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.GameOver))
            {
                UIManager.Instance.ShowLoreToast(warningTitle, summary, 4.2f);
            }
        }

        private void ConsumeLure()
        {
            lureConsumed = true;
            if (goldenLureObject != null)
            {
                goldenLureObject.SetActive(false);
            }

            if (Application.isPlaying)
            {
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Hazard_ToxicFlower);
                HauntedMansion.Effects.GameFeedbackDirector.Instance?.PlayToxicFlowerBurst(transform.position);
            }

            // Brief crimson pollen tint flash on flower sprite (restored smoothly so it never sticks permanently)
            SpriteRenderer flowerSr = ResolveFlowerBodyRenderer();
            if (flowerSr != null)
            {
                flowerSr.color = new Color(1.0f, 0.35f, 0.35f, 1.0f);
                if (Application.isPlaying && gameObject.activeInHierarchy)
                {
                    if (flowerFlashCoroutine != null) StopCoroutine(flowerFlashCoroutine);
                    flowerFlashCoroutine = StartCoroutine(RestoreFlowerTintRoutine(flowerSr));
                }
            }
        }

        private System.Collections.IEnumerator RestoreFlowerTintRoutine(SpriteRenderer flowerSr)
        {
            const float dur = 0.45f;
            float t = 0f;
            Color flashCol = new Color(1.0f, 0.35f, 0.35f, 1.0f);
            while (t < dur && flowerSr != null)
            {
                t += Time.unscaledDeltaTime;
                flowerSr.color = Color.Lerp(flashCol, initialFlowerColor, Mathf.Clamp01(t / dur));
                yield return null;
            }
            if (flowerSr != null)
                flowerSr.color = initialFlowerColor;
            flowerFlashCoroutine = null;
        }

        public void ResetHazardCooldown()
        {
            lastTriggeredTurn = int.MinValue;
            lastTriggerTime = -999f;
            playerCurrentlyInside = false;
            lureConsumed = false;
            if (flowerFlashCoroutine != null)
            {
                StopCoroutine(flowerFlashCoroutine);
                flowerFlashCoroutine = null;
            }
            SpriteRenderer flowerSr = ResolveFlowerBodyRenderer();
            if (flowerSr != null)
            {
                flowerSr.color = initialFlowerColor;
            }
            if (goldenLureObject != null)
                goldenLureObject.SetActive(true);
        }

        private static Sprite GetOrCreateGoldenLureSprite()
        {
            if (sharedLureSparkleSprite != null)
                return sharedLureSparkleSprite;

            const int s = 16;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color clear = Color.clear;
            Color bright = new Color(1f, 0.98f, 0.78f, 1f);
            Color gold = new Color(1f, 0.82f, 0.20f, 1f);
            Color warm = new Color(0.95f, 0.56f, 0.14f, 0.9f);

            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, clear);

            // 4-pointed gleaming golden herb/treasure star sparkle
            for (int i = 2; i <= 13; i++)
            {
                tex.SetPixel(7, i, gold);
                tex.SetPixel(8, i, gold);
                tex.SetPixel(i, 7, gold);
                tex.SetPixel(i, 8, gold);
            }
            for (int d = -2; d <= 2; d++)
            {
                tex.SetPixel(7 + d, 7 + d, warm);
                tex.SetPixel(8 - d, 7 + d, warm);
            }
            for (int y = 6; y <= 9; y++)
                for (int x = 6; x <= 9; x++)
                    tex.SetPixel(x, y, bright);

            tex.Apply();
            sharedLureSparkleSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
            return sharedLureSparkleSprite;
        }
    }
}
