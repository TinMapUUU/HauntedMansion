using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Events;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.UI;

namespace HauntedMansion.Scenario
{
    // Quản lý Nghi Lễ Trừ Tà tại Phòng Gương để phong ấn Ác Linh (Ghost) và kích hoạt hiệu ứng Cổng Hư Không chiến thắng.
    public class MirrorRoomRitual : MonoBehaviour
    {
        [Header("Ritual Requirements")]
        [SerializeField] private int requiredItemCount = 3; // Số lượng vật phẩm tối thiểu cần mang để làm nghi lễ.
        [SerializeField] private RoomZone mirrorRoom; // Tham chiếu vùng phòng của Phòng Gương.

        [Header("Arcane Void Portal Finale Visuals (Optional)")]
        [SerializeField] private SpriteRenderer portalDoorRenderer; // Renderer hiển thị khung cửa cổng ma pháp.
        [SerializeField] private Sprite[] portalDoorFrames; // 4 khung hình hoạt ảnh mở cổng lấy từ !$doorA_2.png.
        [SerializeField] private SpriteRenderer portalVortexRenderer; // Renderer vòng xoáy năng lượng bên trong cổng.
        [SerializeField] private Light2D portalLight; // Đèn 2D chiếu sáng vùng cổng nghi lễ.
        [SerializeField] private ParticleSystem portalParticles; // Hệ hạt phép thuật bùng nổ khi mở cổng.
        [SerializeField] private float victoryUiDelay = 1.05f; // Độ trễ trước khi hiện màn hình chiến thắng để xem hết hiệu ứng cổng.
        [SerializeField] private float portalInteractRadius = 2.2f; // Bán kính đứng gần cổng để ưu tiên nhận phím [E].

        // Hằng số số vật phẩm mặc định và biến tĩnh chống nhấn [E] trùng frame với hành động tương tác khác.
        public const int DefaultRequiredItems = 3;
        public static int LastInteractedFrame { get; private set; } = -1;
        // Đặt lại số frame tương tác gần nhất về -1 (dùng khi reset trận hoặc chạy test).
        public static void ResetStaticInteractState() => LastInteractedFrame = -1;
        // Các thuộc tính chỉ đọc cung cấp trạng thái nghi lễ và tham chiếu hình ảnh gợi ý.
        public bool IsRitualCompleted { get; private set; } = false;
        public int RequiredItemCount => requiredItemCount;
        public bool HasPortalFinaleVisual => portalDoorRenderer != null || portalVortexRenderer != null;
        public GameObject RitualCueObject => ritualBeaconObj;
        public SpriteRenderer RitualCueRenderer => ritualBeaconRenderer;
        public SpriteRenderer RitualCueGlowRenderer => ritualGlowHaloRenderer;

        // Các biến runtime lưu coroutine mở cổng, material/texture hạt tự tạo và biểu tượng nhắc nhở phím [E].
        private Coroutine portalCoroutine;
        private Material runtimePortalParticleMat;
        private Texture2D runtimePortalParticleTex;
        private GameObject ritualBeaconObj;
        private SpriteRenderer ritualBeaconRenderer;
        private GameObject ritualGlowHaloObj;
        private SpriteRenderer ritualGlowHaloRenderer;
        private RoomPiece parentRoomPiece;

        // Sự kiện phát ra khi người chơi hoàn thành thành công nghi lễ tại Phòng Gương.
        public event System.Action OnRitualTriggered;

        // Khởi tạo phòng, chuẩn bị material hạt, đóng cổng ban đầu và dựng biểu tượng gợi ý tương tác.
        private void Awake()
        {
            parentRoomPiece = GetComponentInParent<RoomPiece>();
            ResolveRoom();
            EnsurePortalParticleMaterial();
            ApplyClosedPortalState();
            EnsureRitualCueVisual();
            RefreshRitualCueVisual();
        }

        // Dọn dẹp material và texture hạt tạo động khi đối tượng bị hủy để tránh rò rỉ bộ nhớ GPU.
        private void OnDestroy()
        {
            if (runtimePortalParticleMat != null)
            {
                if (Application.isPlaying) Destroy(runtimePortalParticleMat);
                else DestroyImmediate(runtimePortalParticleMat);
                runtimePortalParticleMat = null;
            }
            if (runtimePortalParticleTex != null)
            {
                if (Application.isPlaying) Destroy(runtimePortalParticleTex);
                else DestroyImmediate(runtimePortalParticleTex);
                runtimePortalParticleTex = null;
            }
        }

        // Tự tạo texture chấm tròn mềm và material Sprite-Unlit cho ParticleSystem của cổng nếu chưa được gán sẵn.
        private void EnsurePortalParticleMaterial()
        {
            if (portalParticles == null)
                return;

            ParticleSystemRenderer psr = portalParticles.GetComponent<ParticleSystemRenderer>();
            if (psr == null)
                return;

            // Chỉ tạo material dự phòng khi renderer đang thiếu material hoặc thiếu texture chính.
            if (psr.sharedMaterial == null || psr.sharedMaterial.mainTexture == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                             ?? Shader.Find("Sprites/Default");
                if (shader != null)
                {
                    // Tạo texture tròn mờ dần từ tâm ra rìa (giảm theo bình phương khoảng cách).
                    if (runtimePortalParticleTex == null)
                    {
                        const int sz = 32;
                        runtimePortalParticleTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                        float mid = (sz - 1) * 0.5f;
                        for (int y = 0; y < sz; y++)
                        {
                            for (int x = 0; x < sz; x++)
                            {
                                float d = Vector2.Distance(new Vector2(x, y), new Vector2(mid, mid)) / (sz * 0.5f);
                                float a = Mathf.Clamp01(1f - d);
                                runtimePortalParticleTex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                            }
                        }
                        runtimePortalParticleTex.filterMode = FilterMode.Bilinear;
                        runtimePortalParticleTex.wrapMode = TextureWrapMode.Clamp;
                        runtimePortalParticleTex.Apply();
                    }
                    // Gắn texture vừa tạo vào material mới rồi áp dụng lên ParticleSystemRenderer.
                    if (runtimePortalParticleMat == null)
                    {
                        runtimePortalParticleMat = new Material(shader);
                        runtimePortalParticleMat.mainTexture = runtimePortalParticleTex;
                    }
                    psr.sharedMaterial = runtimePortalParticleMat;
                }
            }
        }

        // Gán nhanh phòng gương và số lượng vật phẩm yêu cầu cho nghi lễ từ code khởi tạo kịch bản.
        public void Configure(RoomZone room, int requiredItems = 3)
        {
            mirrorRoom = room;
            requiredItemCount = requiredItems;
        }

        // Gán toàn bộ thành phần hình ảnh, ánh sáng và hạt của Cổng Hư Không rồi đặt về trạng thái đóng.
        public void ConfigurePortalVisuals(
            SpriteRenderer doorRenderer,
            Sprite[] doorFrames,
            SpriteRenderer vortexRenderer = null,
            Light2D light2D = null,
            ParticleSystem particles = null)
        {
            portalDoorRenderer = doorRenderer;
            portalDoorFrames = doorFrames;
            portalVortexRenderer = vortexRenderer;
            portalLight = light2D;
            portalParticles = particles;
            ApplyClosedPortalState();
        }

        // Tự động dò tìm RoomZone của Phòng Gương từ các cấp cha hoặc cùng GameObject nếu chưa được gán.
        private void ResolveRoom()
        {
            if (mirrorRoom == null)
            {
                mirrorRoom = GetComponentInParent<RoomZone>() ?? GetComponentInParent<RoomPiece>()?.GetRoomZone();
                if (mirrorRoom == null)
                {
                    mirrorRoom = GetComponent<RoomZone>();
                }
            }
        }

        // Xoay vòng xoáy cổng khi đã hoàn thành, cập nhật hiệu ứng đèn báo và lắng nghe phím [E] kích hoạt nghi lễ.
        private void Update()
        {
            // Nếu nghi lễ đã xong và vòng xoáy đang bật thì xoay tròn liên tục theo chiều kim đồng hồ.
            if (IsRitualCompleted && portalVortexRenderer != null && portalVortexRenderer.enabled)
            {
                portalVortexRenderer.transform.Rotate(0f, 0f, -110f * Time.deltaTime);
            }

            // Liên tục cập nhật hoạt ảnh nhấp nháy của biểu tượng phím [E] và hào quang trong Play Mode.
            if (Application.isPlaying)
            {
                RefreshRitualCueVisual();
            }

            // Dừng nhận phím nếu đang mở popup khóa nhập liệu.
            if (ModalInputLock.IsInputBlocked)
                return;

            // Khi người chơi bấm phím [E] trong frame này thì kiểm tra tránh xung đột rồi thử làm nghi lễ.
            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                // Chặn cùng frame: nếu việc nhặt vật phẩm (ví dụ món thứ 3 rơi ở Phòng Gương), nhặt Chốt Bẫy
                // hay sự kiện phòng đã dùng phím [E] ngay trong frame này thì chờ lần bấm [E] tiếp theo.
                if (Application.isPlaying &&
                    (ItemPickup.LastCollectedFrame == Time.frameCount ||
                     TrapLockingPinPickup.LastCollectedFrame == Time.frameCount ||
                     RoomEventInteractable.LastTriggeredFrame == Time.frameCount))
                {
                    return;
                }
                TryPerformRitual();
            }
        }

        // Lấy Transform làm mốc neo để đặt biểu tượng phím [E] và tính khoảng cách đứng sát cổng.
        private Transform GetPortalAnchorTransform()
        {
            if (portalDoorRenderer != null)
                return portalDoorRenderer.transform;
            if (portalVortexRenderer != null)
                return portalVortexRenderer.transform;
            return null;
        }

        // Tạo sẵn biểu tượng nút [E] nổi và vòng hào quang mềm quanh cổng nghi lễ nếu chưa tồn tại.
        private void EnsureRitualCueVisual()
        {
            Transform anchor = GetPortalAnchorTransform();
            if (anchor == null)
                return;

            Material unlitMat = PixelArtUIGenerator.GetUnlitSpriteMaterial();

            // Tạo hoặc tìm lại biểu tượng nút tương tác [E] nằm phía trên cổng.
            if (ritualBeaconObj == null)
            {
                Transform existing = anchor.Find("RitualInteractBeacon");
                if (existing != null)
                {
                    ritualBeaconObj = existing.gameObject;
                }
                else
                {
                    ritualBeaconObj = new GameObject("RitualInteractBeacon");
                    ritualBeaconObj.transform.SetParent(anchor, false);
                    ritualBeaconObj.transform.localPosition = new Vector3(0f, 1.35f, 0f);
                    ritualBeaconObj.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
                }

                // Gắn sprite nút [E], material không bị ảnh hưởng bóng tối và đặt layer Foreground nổi bật.
                ritualBeaconRenderer = ritualBeaconObj.GetComponent<SpriteRenderer>();
                if (ritualBeaconRenderer == null)
                    ritualBeaconRenderer = ritualBeaconObj.AddComponent<SpriteRenderer>();
                ritualBeaconRenderer.sprite = PixelArtUIGenerator.GetInteractKeyBadgeSprite();
                if (unlitMat != null)
                    ritualBeaconRenderer.sharedMaterial = unlitMat;
                ritualBeaconRenderer.sortingLayerName = "Foreground";
                ritualBeaconRenderer.sortingOrder = 16;

                // Giữ biểu tượng [E] luôn thẳng đứng trong thế giới dù phòng bị xoay góc nào.
                UprightPropVisual upright = ritualBeaconObj.GetComponent<UprightPropVisual>();
                if (upright == null)
                    upright = ritualBeaconObj.AddComponent<UprightPropVisual>();
                upright.LockWorldUpright = true;
                upright.AlignUpright();
            }

            // Tạo hoặc tìm lại hào quang sáng mềm đặt phía sau khung cổng.
            if (ritualGlowHaloObj == null)
            {
                Transform existingHalo = anchor.Find("RitualCueGlowHalo");
                if (existingHalo != null)
                {
                    ritualGlowHaloObj = existingHalo.gameObject;
                }
                else
                {
                    ritualGlowHaloObj = new GameObject("RitualCueGlowHalo");
                    ritualGlowHaloObj.transform.SetParent(anchor, false);
                    ritualGlowHaloObj.transform.localPosition = new Vector3(0f, 0.15f, 0f);
                    ritualGlowHaloObj.transform.localScale = new Vector3(2.0f, 2.0f, 1f);
                }

                ritualGlowHaloRenderer = ritualGlowHaloObj.GetComponent<SpriteRenderer>();
                if (ritualGlowHaloRenderer == null)
                    ritualGlowHaloRenderer = ritualGlowHaloObj.AddComponent<SpriteRenderer>();
                ritualGlowHaloRenderer.sprite = PixelArtUIGenerator.GetSoftGlowHaloSprite();
                if (unlitMat != null)
                    ritualGlowHaloRenderer.sharedMaterial = unlitMat;
                ritualGlowHaloRenderer.sortingLayerName = "Props";
                ritualGlowHaloRenderer.sortingOrder = 2;
            }
        }

        // Bật/tắt và tạo nhịp sáng cho biểu tượng [E], hào quang và đèn cổng tùy theo việc đã đủ điều kiện nghi lễ chưa.
        public void RefreshRitualCueVisual(PlayerRoomTracker player = null, InventoryManager inventory = null)
        {
            if (GetPortalAnchorTransform() == null)
                return;

            EnsureRitualCueVisual();
            if (ritualBeaconObj == null)
                return;

            if (parentRoomPiece == null)
                parentRoomPiece = GetComponentInParent<RoomPiece>();

            // Chỉ hiện gợi ý nghi lễ khi chưa hoàn tất, không phải phòng preview, và đang trong Haunt kịch bản Ghost.
            bool ghostHauntActive = !IsRitualCompleted &&
                                    (parentRoomPiece == null || !parentRoomPiece.IsPreview) &&
                                    GameManager.Instance != null && GameManager.Instance.CurrentPhase == GamePhase.Haunt &&
                                    ScenarioManager.Instance != null && ScenarioManager.Instance.ActiveScenario == ScenarioType.Ghost;

            // Nếu ngoài kịch bản Ghost Haunt hoặc đã xong thì ẩn toàn bộ hiệu ứng nhắc nhở.
            if (!ghostHauntActive)
            {
                ritualBeaconObj.SetActive(false);
                if (ritualGlowHaloObj != null) ritualGlowHaloObj.SetActive(false);
                return;
            }

            // Kiểm tra xem người chơi có đủ Manh mối Thư viện + đủ vật phẩm và đang đứng trong Phòng Gương không.
            ResolveRoom();
            PlayerRoomTracker tp = player != null ? player : FindAnyObjectByType<PlayerRoomTracker>();
            InventoryManager ti = inventory != null ? inventory : InventoryManager.Instance;
            bool requirementsMet = HasCollectedLibraryClue() && (ti != null && ti.ItemCount >= requiredItemCount);
            bool readyNow = tp != null && mirrorRoom != null && tp.CurrentRoom == mirrorRoom && requirementsMet;

            // Hiện nút [E] và tính sóng Sin để tạo hiệu ứng nhún nhảy/co giãn (nhanh hơn khi sẵn sàng).
            ritualBeaconObj.SetActive(true);
            float t = Application.isPlaying ? Time.time : 0f;
            float speed = readyNow ? 6.4f : 3.6f;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * speed);

            ritualBeaconObj.transform.localPosition = new Vector3(0f, 1.35f + pulse * (readyNow ? 0.22f : 0.12f), 0f);
            float baseScale = readyNow ? 0.88f : 0.70f;
            float sc = baseScale * Mathf.Lerp(0.94f, 1.12f, pulse);
            ritualBeaconObj.transform.localScale = new Vector3(sc, sc, 1f);

            // Đổi màu nút [E]: xanh ngọc sáng khi sẵn sàng kích hoạt, tím ma pháp khi còn thiếu điều kiện.
            if (ritualBeaconRenderer != null)
            {
                Color col = readyNow
                    ? new Color(0.42f, 1.00f, 0.72f, Mathf.Lerp(0.82f, 1.0f, pulse)) // Xanh ngọc tươi: đã SẴN SÀNG!
                    : new Color(0.84f, 0.52f, 1.00f, Mathf.Lerp(0.65f, 0.96f, pulse)); // Tím ma pháp: bàn thờ nghi lễ
                ritualBeaconRenderer.color = col;
            }

            // Đồng bộ độ phóng to và màu sắc của quầng hào quang phía sau cổng theo trạng thái sẵn sàng.
            if (ritualGlowHaloObj != null)
            {
                ritualGlowHaloObj.SetActive(true);
                float haloScale = (readyNow ? 2.25f : 1.70f) * Mathf.Lerp(0.90f, 1.16f, pulse);
                ritualGlowHaloObj.transform.localScale = new Vector3(haloScale, haloScale, 1f);
                if (ritualGlowHaloRenderer != null)
                {
                    ritualGlowHaloRenderer.color = readyNow
                        ? new Color(0.32f, 1.00f, 0.64f, Mathf.Lerp(0.32f, 0.65f, pulse))
                        : new Color(0.76f, 0.36f, 1.00f, Mathf.Lerp(0.24f, 0.48f, pulse));
                }
            }

            // Điều chỉnh cường độ sáng đèn cổng nhấp nháy nhẹ trước khi nghi lễ hoàn tất.
            if (portalLight != null && !IsRitualCompleted)
            {
                portalLight.enabled = true;
                portalLight.intensity = readyNow
                    ? Mathf.Lerp(1.25f, 2.05f, pulse)
                    : Mathf.Lerp(0.70f, 1.05f, pulse);
            }
        }

        // Trả về true trong Haunt Hồn Ma khi người chơi đang đứng sát ngay cạnh Cổng Nghi Lễ tại Phòng Gương.
        public bool IsPlayerAtRitualPortal(PlayerRoomTracker player = null)
        {
            if (IsRitualCompleted)
                return false;

            if (GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.Haunt)
                return false;

            if (ScenarioManager.Instance == null || ScenarioManager.Instance.ActiveScenario != ScenarioType.Ghost)
                return false;

            ResolveRoom();
            PlayerRoomTracker tp = player != null ? player : FindAnyObjectByType<PlayerRoomTracker>();
            if (tp == null || mirrorRoom == null || tp.CurrentRoom != mirrorRoom)
                return false;

            Transform anchor = GetPortalAnchorTransform();
            if (anchor == null)
                return false;

            // So sánh khoảng cách tới mốc neo cổng với bán kính tương tác cho phép.
            return Vector2.Distance(tp.transform.position, anchor.position) <= portalInteractRadius;
        }

        // Trả về true khi phím [E] trong Phòng Gương cần nhường cho Nghi Lễ (thay vì bắn quái):
        // hoặc đã đủ điều kiện làm nghi lễ ở bất kỳ đâu trong phòng, hoặc đang đứng ngay sát cổng nghi lễ.
        public bool ShouldClaimInteractKey(PlayerRoomTracker player = null, InventoryManager inventory = null)
        {
            return CanPerformRitual(player, inventory) || IsPlayerAtRitualPortal(player);
        }

        // Kiểm tra người chơi đã thu thập Manh Mối Thư Viện chưa (tra từ QuestJournalManager hoặc các đối tượng LibraryClue).
        public static bool HasCollectedLibraryClue()
        {
            if (QuestJournalManager.Instance != null && QuestJournalManager.Instance.HasLibraryClue)
                return true;

            LibraryClue[] clues = FindObjectsByType<LibraryClue>(FindObjectsInactive.Exclude);
            for (int i = 0; i < clues.Length; i++)
            {
                if (clues[i] != null && clues[i].IsCollected)
                    return true;
            }

            return false;
        }

        // Xác thực toàn bộ điều kiện để có thể hoàn thành Nghi Lễ Trừ Tà tại Phòng Gương.
        public bool CanPerformRitual(PlayerRoomTracker player = null, InventoryManager inventory = null)
        {
            if (IsRitualCompleted)
                return false;

            // Nghi lễ Phòng Gương chỉ kích hoạt trong giai đoạn Haunt.
            if (GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.Haunt)
            {
                return false;
            }

            // Chỉ áp dụng cho kịch bản Hồn Ma (Ghost).
            if (ScenarioManager.Instance == null || ScenarioManager.Instance.ActiveScenario != ScenarioType.Ghost)
            {
                return false;
            }

            ResolveRoom();

            PlayerRoomTracker targetPlayer = player;
            if (targetPlayer == null)
            {
                targetPlayer = FindAnyObjectByType<PlayerRoomTracker>();
            }

            // Người chơi phải đang đứng thực sự trong Phòng Gương.
            if (targetPlayer == null || mirrorRoom == null || targetPlayer.CurrentRoom != mirrorRoom)
            {
                return false;
            }

            // Người chơi phải còn sống.
            if (targetPlayer.TryGetComponent(out PlayerStats ps) && ps.IsDead)
            {
                return false;
            }

            InventoryManager targetInv = inventory != null ? inventory : InventoryManager.Instance;
            int count = targetInv != null ? targetInv.ItemCount : 0;

            // Yêu cầu kép của Haunt Ghost: đã có Manh Mối Thư Viện VÀ mang đủ số vật phẩm (>= 3).
            return HasCollectedLibraryClue() && count >= requiredItemCount;
        }

        public bool TryPerformRitual(PlayerRoomTracker player = null, InventoryManager inventory = null) // Hàm thử thực hiện nghi lễ trừ tà Ghost ở Phòng Gương hoặc báo thiếu điều kiện
        {
            if (!CanPerformRitual(player, inventory)) // Kiểm tra người chơi đã đủ toàn bộ điều kiện làm nghi lễ hay chưa
            {
                // Báo cho người chơi biết còn thiếu điều kiện gì khi đứng ở Phòng Gương lúc Ghost Haunt
                if (Application.isPlaying && !IsRitualCompleted && // Chỉ chạy thông báo khi đang Play Mode và nghi lễ trừ tà chưa hoàn tất
                    GameManager.Instance != null && GameManager.Instance.CurrentPhase == GamePhase.Haunt && // đồng thời ván đấu đang ở giai đoạn Haunt (bị quái săn đuổi)
                    ScenarioManager.Instance != null && ScenarioManager.Instance.ActiveScenario == ScenarioType.Ghost) // và kịch bản đang diễn ra của ván là Ghost (Hồn Ma)
                {
                    ResolveRoom(); // Tìm lại tham chiếu RoomZone của Phòng Gương nếu chưa được gán
                    PlayerRoomTracker tp = player != null ? player : FindAnyObjectByType<PlayerRoomTracker>(); // Lấy tracker của người chơi truyền vào hoặc tự tìm trong scene
                    if (tp != null && mirrorRoom != null && tp.CurrentRoom == mirrorRoom && // Kiểm tra người chơi tồn tại và đang thực sự đứng trong Phòng Gương
                        (!tp.TryGetComponent(out PlayerStats tpStats) || !tpStats.IsDead)) // đồng thời đảm bảo nhân vật người chơi vẫn còn sống
                    {
                        // Nếu đang đứng xa cổng và có quái vật, sự kiện phòng hoặc vật phẩm trong tầm thì nhường phím [E]
                        // để không hiện liên tục thông báo thiếu điều kiện nghi lễ.
                        bool atPortal = IsPlayerAtRitualPortal(tp);
                        bool otherNonPortalInteractActive = !atPortal &&
                            (HasEngageableMonsterInRoom(mirrorRoom, inventory) ||
                             HasActiveRoomEventOrPickupInRange(tp));
                        // Nếu không có tương tác khác cản trở thì phát âm báo lỗi và hiện toast nói rõ còn thiếu gì.
                        if (!otherNonPortalInteractActive)
                        {
                            if (atPortal) LastInteractedFrame = Time.frameCount;
                            bool hasClue = HasCollectedLibraryClue();
                            InventoryManager ti = inventory != null ? inventory : InventoryManager.Instance;
                            int count = ti != null ? ti.ItemCount : 0;
                            // Tạo chuỗi thông điệp tùy theo thiếu cả hai, thiếu manh mối hay thiếu vật phẩm.
                            string missing = !hasClue && count < requiredItemCount
                                ? $"Cần Manh Mối Thư Viện VÀ đủ {requiredItemCount} vật phẩm (hiện có {count}/{requiredItemCount})!"
                                : (!hasClue
                                    ? "Cần giải mã Manh Mối Hồn Ma tại Thư Viện trước khi làm Nghi Lễ Trừ Tà!"
                                    : $"Cần mang đủ {requiredItemCount} vật phẩm (hiện có {count}/{requiredItemCount})!");
                            HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Mirror_Fail);
                            UIManager.Instance?.ShowLoreToast("CHƯA ĐỦ ĐIỀU KIỆN NGHI LỄ", missing, 4.0f);
                        }
                    }
                }
                return false;
            }

            // Đủ điều kiện: ghi nhận frame đã tương tác, đánh dấu hoàn thành và ẩn đèn báo phím [E].
            if (Application.isPlaying) LastInteractedFrame = Time.frameCount;
            IsRitualCompleted = true;
            RefreshRitualCueVisual(player, inventory);
            // Phát âm thanh phong ấn thành công, ghi log và thông báo sự kiện ra bên ngoài.
            HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Mirror_RitualBanish);
            Debug.Log("[MirrorRoomRitual] Player completed the Mirror Room Ritual with LibraryClue + >= 3 items! Ghost Haunt banished!");
            OnRitualTriggered?.Invoke();

            // Chạy hoạt ảnh mở Cổng Hư Không tím.
            TriggerPortalFinaleVisuals();

            // Kích hoạt màn hình chiến thắng (có độ trễ nhẹ nếu đang phát hoạt ảnh mở cổng).
            if (GameManager.Instance != null)
            {
                float uiDelay = Application.isPlaying && HasPortalFinaleVisual ? victoryUiDelay : 0f;
                GameManager.Instance.TriggerVictory(
                    "Nghi lễ trừ tà tại Phòng Gương thành công! Cổng Hư Không tím đã phong ấn Ác Linh vĩnh viễn.",
                    uiDelay);
            }

            return true;
        }

        // Khởi chạy hiệu ứng rung camera và coroutine mở cổng (hoặc áp dụng ngay trạng thái mở khi ngoài Play Mode).
        private void TriggerPortalFinaleVisuals()
        {
            if (!HasPortalFinaleVisual)
                return;

            if (Application.isPlaying && gameObject.activeInHierarchy)
            {
                // Rung nhẹ camera để tăng cảm giác uy lực khi cổng phong ấn khai mở.
                CameraFollow cam = FindAnyObjectByType<CameraFollow>();
                if (cam != null)
                {
                    cam.TriggerShake(0.35f, 0.20f);
                }

                // Khởi động lại coroutine hoạt ảnh mở cổng.
                if (portalCoroutine != null)
                    StopCoroutine(portalCoroutine);
                portalCoroutine = StartCoroutine(PlayPortalOpenRoutine());
            }
            else
            {
                ApplyOpenPortalState();
            }
        }

        // Coroutine phát tuần tự từng khung hình mở cổng, phóng to vòng xoáy, tăng cường độ đèn và phát hạt phép thuật.
        private IEnumerator PlayPortalOpenRoutine()
        {
            // Bật vòng xoáy ở kích thước nhỏ ban đầu.
            if (portalVortexRenderer != null)
            {
                portalVortexRenderer.enabled = true;
                portalVortexRenderer.transform.localScale = Vector3.one * 0.25f;
            }

            // Bắt đầu phát hiệu ứng hạt xung quanh cổng.
            if (portalParticles != null)
            {
                portalParticles.Play(true);
            }

            int frameCount = portalDoorFrames != null ? portalDoorFrames.Length : 0;
            float stepTime = 0.14f;
            // Duyệt qua các frame cửa mở và nội suy dần kích thước vòng xoáy lẫn bán kính/cường độ ánh sáng.
            for (int i = 0; i < Mathf.Max(1, frameCount); i++)
            {
                if (portalDoorRenderer != null && frameCount > 0 && portalDoorFrames[i] != null)
                {
                    portalDoorRenderer.sprite = portalDoorFrames[i];
                }

                float t = frameCount > 1 ? (float)i / (frameCount - 1) : 1f;
                if (portalVortexRenderer != null)
                {
                    portalVortexRenderer.transform.localScale = Vector3.Lerp(Vector3.one * 0.3f, Vector3.one * 0.95f, t);
                }
                if (portalLight != null)
                {
                    portalLight.enabled = true;
                    portalLight.intensity = Mathf.Lerp(0.9f, 2.2f, t);
                    portalLight.pointLightOuterRadius = Mathf.Lerp(4.0f, 7.5f, t);
                }

                // Chờ theo thời gian thực để hoạt ảnh không bị đứng nếu game tạm dừng Time.timeScale.
                yield return new WaitForSecondsRealtime(stepTime);
            }

            // Chốt hẳn trạng thái cổng mở hoàn toàn và xóa tham chiếu coroutine đã chạy xong.
            ApplyOpenPortalState();
            portalCoroutine = null;
        }

        // Đặt khung cửa, vòng xoáy, ánh sáng và hạt về trạng thái cổng đóng ban đầu.
        private void ApplyClosedPortalState()
        {
            if (portalDoorRenderer != null && portalDoorFrames != null && portalDoorFrames.Length > 0 && portalDoorFrames[0] != null)
            {
                portalDoorRenderer.sprite = portalDoorFrames[0];
            }
            if (portalVortexRenderer != null)
            {
                portalVortexRenderer.enabled = false;
            }
            if (portalLight != null)
            {
                portalLight.color = new Color(0.72f, 0.32f, 1.0f, 1.0f);
                portalLight.intensity = 0.75f;
                portalLight.pointLightOuterRadius = 4.2f;
            }
            if (portalParticles != null)
            {
                portalParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        // Đặt khung cửa, vòng xoáy và ánh sáng về trạng thái cổng đã mở cực đại sau nghi lễ.
        private void ApplyOpenPortalState()
        {
            if (portalDoorRenderer != null && portalDoorFrames != null && portalDoorFrames.Length > 0)
            {
                Sprite last = portalDoorFrames[portalDoorFrames.Length - 1];
                if (last != null) portalDoorRenderer.sprite = last;
            }
            if (portalVortexRenderer != null)
            {
                portalVortexRenderer.enabled = true;
                portalVortexRenderer.transform.localScale = Vector3.one * 0.95f;
            }
            if (portalLight != null)
            {
                portalLight.enabled = true;
                portalLight.color = new Color(0.78f, 0.36f, 1.0f, 1.0f);
                portalLight.intensity = 2.2f;
                portalLight.pointLightOuterRadius = 7.5f;
            }
        }

        // Kiểm tra xem trong phòng có quái vật nào mà người chơi hiện có thể giao chiến được hay không.
        private static bool HasEngageableMonsterInRoom(RoomZone room, InventoryManager inventory = null)
        {
            if (room == null)
                return false;

            InventoryManager inv = inventory != null ? inventory : InventoryManager.Instance;
            bool hasGun = inv != null && inv.HasGun;
            MonsterStats[] monsters = FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude);
            // Có thể đấu nếu quái là Ma (đấu Tinh Thần) hoặc người chơi đang cầm súng.
            for (int i = 0; i < monsters.Length; i++)
            {
                MonsterStats m = monsters[i];
                if (m != null && m.Health > 0 && m.CurrentRoom == room && (m.Type == MonsterType.Ghost || hasGun))
                    return true;
            }
            return false;
        }

        // Kiểm tra người chơi có đang đứng trong tầm kích hoạt sự kiện phòng hoặc nhặt vật phẩm ở Phòng Gương không.
        private bool HasActiveRoomEventOrPickupInRange(PlayerRoomTracker player)
        {
            if (player == null)
                return false;

            // Kiểm tra sự kiện phòng đang nhấp nháy trong cùng RoomPiece.
            if (RoomEventManager.Instance != null)
            {
                RoomPiece piece = parentRoomPiece != null ? parentRoomPiece : GetComponentInParent<RoomPiece>();
                if (piece != null)
                {
                    RoomEventInteractable evt = piece.GetComponentInChildren<RoomEventInteractable>(true);
                    if (evt != null && evt.IsBlinkingActive &&
                        Vector2.Distance(player.transform.position, evt.transform.position) <= evt.InteractRadius)
                    {
                        return true;
                    }
                }
            }

            // Kiểm tra có vật phẩm rơi/rương chưa nhặt nào nằm trong tầm nhặt của người chơi không.
            ItemPickup[] pickups = FindObjectsByType<ItemPickup>(FindObjectsInactive.Exclude);
            for (int i = 0; i < pickups.Length; i++)
            {
                if (pickups[i] != null && pickups[i].IsPlayerInPickupRange(player))
                    return true;
            }

            return false;
        }

        // Đặt lại nghi lễ về trạng thái chưa hoàn thành, dừng hoạt ảnh cổng và cập nhật lại đèn báo.
        public void ResetRitual()
        {
            if (portalCoroutine != null)
            {
                StopCoroutine(portalCoroutine);
                portalCoroutine = null;
            }
            IsRitualCompleted = false;
            ApplyClosedPortalState();
            RefreshRitualCueVisual();
        }
    }
}
