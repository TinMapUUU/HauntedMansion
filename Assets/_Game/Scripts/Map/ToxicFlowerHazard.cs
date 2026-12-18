using UnityEngine;
using UnityEngine.Rendering.Universal;
using HauntedMansion.Core;
using HauntedMansion.Dice;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.UI;

namespace HauntedMansion.Map
{
    // Bẫy mồi nhử hoa độc trong Nhà Kính (hoa đỏ độc ẩn giấu ánh sáng mồi vàng giả làm thảo dược/kho báu).
    // Khi bước vào bụi hoa sẽ nổ phấn đỏ, tắt mồi vàng và kích hoạt phép thử né bằng Tốc Độ trên khay xúc xắc 3/4:
    // - Tổng >= 3: Thoát kịp, chỉ bị -1 bước đi trong lượt này.
    // - Tổng <= 2: Mất vĩnh viễn -1 Tốc Độ hoặc -1 Sức Mạnh thật (nếu chạm 0 sẽ tử vong).
    [RequireComponent(typeof(Collider2D))]
    public class ToxicFlowerHazard : MonoBehaviour
    {
        // Ngưỡng tổng xúc xắc mặc định để né thành công bụi phấn hoa độc.
        public const int DefaultDodgePassThreshold = 3;
        // Sprite ánh sao mồi vàng dùng chung giữa các bụi hoa độc để tiết kiệm bộ nhớ.
        private static Sprite sharedLureSparkleSprite;

        [SerializeField] private int speedPenalty = 1; // Số bước đi bị trừ khi né kịp
        [SerializeField] private string warningTitle = "BẪY PHẤN HOA ĐỘC"; // Tiêu đề thông báo cảnh báo
        [SerializeField] private string warningMessage = "Bào tử hoa đỏ thẫm bùng lên! (-1 bước đi lượt này)"; // Thông điệp mặc định khi thiếu PlayerStats
        [SerializeField] private float explorationCooldownSeconds = 6f; // Thời gian hồi bẫy trong pha Khám Phá
        [SerializeField] private GameObject goldenLureObject; // Đối tượng ánh sáng mồi nhử vàng phía trên bụi hoa

        private int lastTriggeredTurn = int.MinValue; // Lượt gần nhất bẫy đã kích hoạt (tránh nổ lặp cùng lượt)
        private float lastTriggerTime = -999f; // Thời điểm gần nhất bẫy kích hoạt trong pha Khám Phá
        private bool playerCurrentlyInside = false; // Cờ đánh dấu người chơi vẫn đang đứng trong vùng trigger
        private bool lureConsumed = false; // Cờ đánh dấu mồi nhử vàng của bụi hoa đã bị kích nổ
        private SpriteRenderer lureSpriteRenderer; // Renderer hiển thị tia sáng mồi vàng
        private Light2D lureGlowLight; // Đèn 2D phát sáng quanh mồi vàng
        private Vector3 lureBaseLocalPos = new Vector3(0f, 0.35f, 0f); // Vị trí gốc của mồi vàng so với bụi hoa
        private SpriteRenderer flowerBodyRenderer; // Renderer phần thân bông hoa đỏ
        private Color initialFlowerColor = Color.white; // Màu gốc của thân hoa để khôi phục sau khi chớp đỏ
        private bool initialFlowerColorCached = false; // Cờ xác nhận đã lưu màu gốc của hoa
        private Coroutine flowerFlashCoroutine; // Coroutine đang chạy hiệu ứng trả lại màu hoa

        // Các thuộc tính chỉ đọc phục vụ kiểm tra trạng thái bẫy từ bên ngoài và unit test.
        public int SpeedPenalty => speedPenalty;
        public int LastTriggeredTurn => lastTriggeredTurn;
        public bool HasActiveGoldenLure => !lureConsumed && goldenLureObject != null && goldenLureObject.activeSelf;
        public bool IsLureConsumed => lureConsumed;
        // Trả về màu hiện tại của thân hoa (hoặc màu gốc nếu chưa tìm thấy SpriteRenderer).
        public Color CurrentFlowerColor
        {
            get
            {
                // Tìm renderer phần thân hoa trước khi đọc màu.
                SpriteRenderer sr = ResolveFlowerBodyRenderer();
                return sr != null ? sr.color : initialFlowerColor;
            }
        }

        // Tìm và lưu đệm SpriteRenderer của thân hoa (loại trừ sprite mồi nhử vàng) cùng màu ban đầu của nó.
        private SpriteRenderer ResolveFlowerBodyRenderer()
        {
            // Nếu chưa lưu đệm renderer thân hoa thì duyệt toàn bộ SpriteRenderer con (kể cả đang tắt).
            if (flowerBodyRenderer == null)
            {
                SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    // Chọn renderer đầu tiên hợp lệ khác với sprite mồi vàng.
                    if (renderers[i] != null && renderers[i] != lureSpriteRenderer)
                    {
                        flowerBodyRenderer = renderers[i];
                        break;
                    }
                }
            }
            // Ghi nhớ màu gốc lần đầu để khi chớp đỏ xong có thể hoàn nguyên chính xác.
            if (flowerBodyRenderer != null && !initialFlowerColorCached)
            {
                initialFlowerColor = flowerBodyRenderer.color;
                initialFlowerColorCached = true;
            }
            // Trả về renderer thân hoa đã xác định (có thể null nếu prefab thiếu).
            return flowerBodyRenderer;
        }

        // Khởi tạo collider dạng trigger, hiệu ứng mồi vàng và lưu đệm renderer thân hoa.
        private void Awake()
        {
            // Ép Collider2D hoạt động ở chế độ trigger để người chơi bước xuyên qua kích hoạt bẫy.
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
            // Đảm bảo mồi vàng và ánh sáng phát quang đã được tạo đầy đủ.
            EnsureGoldenLureVisual();
            // Lưu sẵn tham chiếu và màu gốc của thân hoa.
            ResolveFlowerBodyRenderer();
        }

        // Tạo hoặc cấu hình lại visual tia sáng mồi nhử vàng và đèn Light2D gắn trên bụi hoa.
        public void EnsureGoldenLureVisual()
        {
            // Tìm lại object mồi vàng sẵn có hoặc tạo mới nếu chưa tồn tại.
            if (goldenLureObject == null)
            {
                Transform existing = transform.Find("GoldenLureSparkle");
                if (existing != null)
                {
                    goldenLureObject = existing.gameObject;
                }
                else
                {
                    // Khởi tạo GameObject con đặt nhô lên trên bụi hoa để thu hút sự chú ý.
                    goldenLureObject = new GameObject("GoldenLureSparkle");
                    goldenLureObject.transform.SetParent(transform, false);
                    goldenLureObject.transform.localPosition = lureBaseLocalPos;
                    goldenLureObject.transform.localScale = new Vector3(0.65f, 0.65f, 1f);
                }
            }

            // Gắn hoặc lấy lại SpriteRenderer hiển thị tia sao vàng.
            lureSpriteRenderer = goldenLureObject.GetComponent<SpriteRenderer>();
            if (lureSpriteRenderer == null)
                lureSpriteRenderer = goldenLureObject.AddComponent<SpriteRenderer>();
            // Nếu chưa có sprite thì tạo sprite tia sáng 4 cánh dùng chung.
            if (lureSpriteRenderer.sprite == null)
                lureSpriteRenderer.sprite = GetOrCreateGoldenLureSprite();
            // Đặt lớp sắp xếp, thứ tự và màu vàng rực cho mồi nhử.
            lureSpriteRenderer.sortingLayerName = "Props";
            lureSpriteRenderer.sortingOrder = 6;
            lureSpriteRenderer.color = new Color(1.0f, 0.90f, 0.34f, 0.96f);

            // Gắn hoặc lấy lại đèn Point Light2D để mồi nhử phát sáng trong phòng tối.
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

            // Chỉ bật mồi vàng nếu bụi hoa chưa bị dẫm nổ.
            goldenLureObject.SetActive(!lureConsumed);
        }

        // Tạo hiệu ứng mồi nhử vàng lơ lửng, co giãn và nhấp nháy cường độ sáng mỗi khung hình.
        private void Update()
        {
            // Chỉ chạy hoạt ảnh khi mồi chưa bị kích hoạt, object đang bật và game đang ở Play mode.
            if (!lureConsumed && goldenLureObject != null && goldenLureObject.activeSelf && Application.isPlaying)
            {
                // Tính nhịp sóng sin lệch pha theo vị trí X để các bụi hoa không nhấp nháy đồng bộ cứng nhắc.
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4.8f + transform.position.x);
                // Nâng hạ nhẹ mồi vàng theo nhịp sóng.
                goldenLureObject.transform.localPosition = lureBaseLocalPos + new Vector3(0f, pulse * 0.14f, 0f);
                // Co giãn kích thước tia sáng theo nhịp.
                float sc = Mathf.Lerp(0.55f, 0.78f, pulse);
                goldenLureObject.transform.localScale = new Vector3(sc, sc, 1f);
                // Đồng bộ cường độ đèn Light2D theo nhịp phát sáng.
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
            // Bỏ qua nếu collider không hợp lệ.
            if (other == null)
                return;

            // Tìm PlayerRoomTracker trực tiếp hoặc trên object cha của đối tượng vừa rời khỏi.
            PlayerRoomTracker tracker = other.GetComponent<PlayerRoomTracker>();
            if (tracker == null) tracker = other.GetComponentInParent<PlayerRoomTracker>();
            // Nếu đúng là người chơi thì mở lại cờ để lần bước vào sau có thể kích hoạt bẫy.
            if (tracker != null)
            {
                playerCurrentlyInside = false;
            }
        }

        // Kích hoạt bẫy mồi nhử hoa độc tối đa 1 lần mỗi lượt (hoặc theo cooldown trong pha Khám Phá).
        // - Nếu có PlayerStats: tắt mồi vàng, nổ phấn đỏ và tung xúc xắc Tốc Độ né tránh
        //   (>= 3: -1 bước đi trong lượt; <= 2: mất vĩnh viễn -1 Tốc Độ hoặc -1 Sức Mạnh thật, có thể tử vong khi về 0).
        // - Nếu không có PlayerStats (unit test độc lập): trừ thẳng -1 bước đi của lượt.
        public bool TryApplyHazard(
            PlayerRoomTracker tracker,
            int? turnOverride = null,
            int? forcedDodgeRollTotal = null,
            StatType? forcedPermanentPenaltyStat = null)
        {
            // Không xử lý nếu thiếu tracker hoặc mức phạt bước đi không dương.
            if (tracker == null || speedPenalty <= 0)
                return false;

            // Bỏ qua bẫy nếu ván chơi đã kết thúc (Thắng hoặc Thua).
            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
            {
                return false;
            }

            // Xác định số lượt hiện tại (ưu tiên tham số ghi đè cho kiểm thử).
            int currentTurn = turnOverride ?? (TurnManager.Instance != null ? TurnManager.Instance.TurnNumber : 0);
            if (currentTurn > 0)
            {
                // Trong pha theo lượt: chỉ cho phép nổ tối đa 1 lần trên mỗi lượt.
                if (lastTriggeredTurn == currentTurn)
                    return false;
                lastTriggeredTurn = currentTurn;
            }
            else
            {
                // Trong pha Khám Phá (chưa có số lượt): chặn kích hoạt lặp theo thời gian cooldown.
                if (Application.isPlaying && Time.time - lastTriggerTime < explorationCooldownSeconds)
                    return false;
                // Khi chạy Edit mode test không có Time.time, chặn kích hoạt lại nếu đã từng nổ ở lượt 0.
                if (!Application.isPlaying && lastTriggeredTurn == 0)
                    return false;
                lastTriggeredTurn = 0;
                lastTriggerTime = Time.time;
            }

            // Tắt ánh sáng mồi nhử vàng và chạy hiệu ứng nổ phấn đỏ ngay khi bẫy bật.
            ConsumeLure();

            // Kiểm tra người chơi có gắn PlayerStats để thực hiện tung xúc xắc né tránh hay không.
            PlayerStats playerStats = tracker.GetComponent<PlayerStats>();
            if (playerStats == null)
            {
                // Trường hợp kiểm thử tracker cô lập: trừ thẳng điểm bước đi và hiện cảnh báo.
                int newSpeed = Mathf.Max(0, tracker.SpeedPoints - speedPenalty);
                tracker.SetSpeedPoints(newSpeed);
                Debug.LogWarning($"[ToxicFlowerHazard] {warningTitle}: {warningMessage} (Speed -> {newSpeed})");
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowLoreToast(warningTitle, warningMessage, 4.0f);
                }
                return true;
            }

            // Tính số xúc xắc Tốc Độ thực tế (đã cộng hiệu ứng vật phẩm), tối thiểu 1 viên.
            int speedDice = Mathf.Max(1, playerStats.GetEffectiveSpeed(InventoryManager.Instance));
            int[] rolls;
            int total;
            // Cho phép ép kết quả tổng xúc xắc khi chạy unit test, còn lại tung thật bằng DiceSystem.
            if (forcedDodgeRollTotal.HasValue)
            {
                total = Mathf.Max(0, forcedDodgeRollTotal.Value);
                rolls = new[] { total };
            }
            else
            {
                total = DiceSystem.RollTotal(speedDice, "Toxic Flower Speed Dodge Roll", out rolls);
            }

            // Chọn ngẫu nhiên chỉ số bị phạt vĩnh viễn (Tốc Độ hoặc Sức Mạnh) trừ khi có tham số ép buộc.
            StatType penaltyStat = forcedPermanentPenaltyStat ?? (UnityEngine.Random.value < 0.5f ? StatType.Speed : StatType.Might);
            string penaltyStatVn = VietnameseLocalization.GetStatDisplayName(penaltyStat);
            // Xác định người chơi né thành công hay trúng độc thật.
            bool dodged = total >= DefaultDodgePassThreshold;
            string outcomeSummary = dodged
                ? "Kịp che mũi thoát khỏi đám phấn độc đỏ! (-1 bước di chuyển lượt này)"
                : $"Hít phải phấn hoa độc chết người! Bạn mất vĩnh viễn -1 {penaltyStatVn}!";

            // Khi chơi thật và có UIManager (không ép kết quả test), hiển thị khay xúc xắc để người chơi tự tung.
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
                // Áp dụng ngay kết quả khi không hiển thị khay xúc xắc.
                ApplyDodgeOutcome(tracker, playerStats, dodged, penaltyStat, outcomeSummary);
            }

            // Trả về true báo hiệu bẫy đã kích hoạt thành công.
            return true;
        }

        // Áp dụng hình phạt sau khi có kết quả tung xúc xắc né phấn hoa độc.
        private void ApplyDodgeOutcome(
            PlayerRoomTracker tracker,
            PlayerStats playerStats,
            bool dodged,
            StatType penaltyStat,
            string summary)
        {
            if (dodged)
            {
                // Né kịp: chỉ trừ số bước di chuyển còn lại của lượt hiện tại.
                int newSteps = Mathf.Max(0, tracker.SpeedPoints - speedPenalty);
                tracker.SetSpeedPoints(newSteps);
            }
            else
            {
                // Trúng độc: đảm bảo GameManager đã lắng nghe sự kiện tử vong rồi trừ 1 điểm chỉ số vĩnh viễn.
                if (GameManager.Instance != null)
                    GameManager.Instance.BindPlayerEvents();
                playerStats.TakeDamage(penaltyStat, 1);
            }

            // Ghi log kết quả né bẫy lên Console.
            Debug.LogWarning($"[ToxicFlowerHazard] Dodge={dodged}: {summary}");
            // Hiện thông báo kết quả trên UI nếu người chơi chưa bị Game Over bởi đòn độc vừa rồi.
            if (UIManager.Instance != null &&
                (GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.GameOver))
            {
                UIManager.Instance.ShowLoreToast(warningTitle, summary, 4.2f);
            }
        }

        // Tiêu thụ mồi nhử vàng, phát âm thanh/hiệu ứng nổ phấn đỏ và chớp màu cảnh báo trên thân hoa.
        private void ConsumeLure()
        {
            // Đánh dấu mồi đã bị dẫm và ẩn ánh sáng vàng đi.
            lureConsumed = true;
            if (goldenLureObject != null)
            {
                goldenLureObject.SetActive(false);
            }

            // Chỉ phát âm thanh và hiệu ứng hạt khi game đang chạy.
            if (Application.isPlaying)
            {
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Hazard_ToxicFlower);
                HauntedMansion.Effects.GameFeedbackDirector.Instance?.PlayToxicFlowerBurst(transform.position);
            }

            // Chớp sắc đỏ ngắn trên sprite hoa rồi phai dần về màu gốc để không bị kẹt màu đỏ vĩnh viễn.
            SpriteRenderer flowerSr = ResolveFlowerBodyRenderer();
            if (flowerSr != null)
            {
                flowerSr.color = new Color(1.0f, 0.35f, 0.35f, 1.0f);
                // Chạy coroutine khôi phục màu nếu đang Play mode và object còn active.
                if (Application.isPlaying && gameObject.activeInHierarchy)
                {
                    if (flowerFlashCoroutine != null) StopCoroutine(flowerFlashCoroutine);
                    flowerFlashCoroutine = StartCoroutine(RestoreFlowerTintRoutine(flowerSr));
                }
            }
        }

        // Coroutine chuyển mượt màu thân hoa từ đỏ chớp về lại màu ban đầu trong 0.45 giây.
        private System.Collections.IEnumerator RestoreFlowerTintRoutine(SpriteRenderer flowerSr)
        {
            const float dur = 0.45f; // Tổng thời gian chuyển màu
            float t = 0f; // Bộ đếm thời gian không phụ thuộc timeScale
            Color flashCol = new Color(1.0f, 0.35f, 0.35f, 1.0f); // Màu đỏ khi vừa nổ phấn
            // Chuyển màu từng khung hình cho đến khi hết thời gian hoặc sprite bị hủy.
            while (t < dur && flowerSr != null)
            {
                t += Time.unscaledDeltaTime;
                flowerSr.color = Color.Lerp(flashCol, initialFlowerColor, Mathf.Clamp01(t / dur));
                // Chờ sang khung hình kế tiếp.
                yield return null;
            }
            // Chốt chính xác màu gốc khi hoàn tất và dọn tham chiếu coroutine.
            if (flowerSr != null)
                flowerSr.color = initialFlowerColor;
            flowerFlashCoroutine = null;
        }

        // Đặt lại toàn bộ trạng thái cooldown, mồi nhử vàng và màu thân hoa về ban đầu (dùng khi reset/test).
        public void ResetHazardCooldown()
        {
            // Xóa dấu vết lượt và thời điểm kích hoạt cũ cùng các cờ trạng thái.
            lastTriggeredTurn = int.MinValue;
            lastTriggerTime = -999f;
            playerCurrentlyInside = false;
            lureConsumed = false;
            // Dừng coroutine chớp màu nếu còn đang chạy.
            if (flowerFlashCoroutine != null)
            {
                StopCoroutine(flowerFlashCoroutine);
                flowerFlashCoroutine = null;
            }
            // Trả lại màu ban đầu cho thân hoa.
            SpriteRenderer flowerSr = ResolveFlowerBodyRenderer();
            if (flowerSr != null)
            {
                flowerSr.color = initialFlowerColor;
            }
            // Bật hiển thị lại tia sáng mồi vàng.
            if (goldenLureObject != null)
                goldenLureObject.SetActive(true);
        }

        // Tạo bằng code (và lưu đệm dùng chung) sprite tia sao vàng 4 cánh kích thước 16x16.
        private static Sprite GetOrCreateGoldenLureSprite()
        {
            // Tái sử dụng sprite đã tạo trước đó nếu còn tồn tại.
            if (sharedLureSparkleSprite != null)
                return sharedLureSparkleSprite;

            const int s = 16; // Kích thước ảnh pixel vuông 16x16
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color clear = Color.clear; // Nền trong suốt
            Color bright = new Color(1f, 0.98f, 0.78f, 1f); // Tâm sáng trắng vàng
            Color gold = new Color(1f, 0.82f, 0.20f, 1f); // Thân tia sao vàng
            Color warm = new Color(0.95f, 0.56f, 0.14f, 0.9f); // Viền chéo cam ấm

            // Xóa sạch toàn bộ pixel thành trong suốt.
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, clear);

            // Vẽ 4 cánh chính chữ thập vàng sáng cho ánh lấp lánh thảo dược/kho báu.
            for (int i = 2; i <= 13; i++)
            {
                tex.SetPixel(7, i, gold);
                tex.SetPixel(8, i, gold);
                tex.SetPixel(i, 7, gold);
                tex.SetPixel(i, 8, gold);
            }
            // Vẽ viền chéo cam ấm quanh tâm để tạo cảm giác tỏa sáng.
            for (int d = -2; d <= 2; d++)
            {
                tex.SetPixel(7 + d, 7 + d, warm);
                tex.SetPixel(8 - d, 7 + d, warm);
            }
            // Tô sáng lõi vuông 4x4 ở chính giữa.
            for (int y = 6; y <= 9; y++)
                for (int x = 6; x <= 9; x++)
                    tex.SetPixel(x, y, bright);

            // Áp dụng các thay đổi pixel lên texture và đóng gói thành Sprite dùng chung.
            tex.Apply();
            sharedLureSparkleSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
            return sharedLureSparkleSprite;
        }
    }
}
