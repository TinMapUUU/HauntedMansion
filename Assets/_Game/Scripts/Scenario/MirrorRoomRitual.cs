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
    public class MirrorRoomRitual : MonoBehaviour
    {
        [Header("Ritual Requirements")]
        [SerializeField] private int requiredItemCount = 3;
        [SerializeField] private RoomZone mirrorRoom;

        [Header("Arcane Void Portal Finale Visuals (Optional)")]
        [SerializeField] private SpriteRenderer portalDoorRenderer;
        [SerializeField] private Sprite[] portalDoorFrames; // 4 frames from !$doorA_2.png
        [SerializeField] private SpriteRenderer portalVortexRenderer;
        [SerializeField] private Light2D portalLight;
        [SerializeField] private ParticleSystem portalParticles;
        [SerializeField] private float victoryUiDelay = 1.05f;
        [SerializeField] private float portalInteractRadius = 2.2f;

        public const int DefaultRequiredItems = 3;
        public static int LastInteractedFrame { get; private set; } = -1;
        public static void ResetStaticInteractState() => LastInteractedFrame = -1;
        public bool IsRitualCompleted { get; private set; } = false;
        public int RequiredItemCount => requiredItemCount;
        public bool HasPortalFinaleVisual => portalDoorRenderer != null || portalVortexRenderer != null;
        public GameObject RitualCueObject => ritualBeaconObj;
        public SpriteRenderer RitualCueRenderer => ritualBeaconRenderer;
        public SpriteRenderer RitualCueGlowRenderer => ritualGlowHaloRenderer;

        private Coroutine portalCoroutine;
        private Material runtimePortalParticleMat;
        private Texture2D runtimePortalParticleTex;
        private GameObject ritualBeaconObj;
        private SpriteRenderer ritualBeaconRenderer;
        private GameObject ritualGlowHaloObj;
        private SpriteRenderer ritualGlowHaloRenderer;
        private RoomPiece parentRoomPiece;

        public event System.Action OnRitualTriggered;

        private void Awake()
        {
            parentRoomPiece = GetComponentInParent<RoomPiece>();
            ResolveRoom();
            EnsurePortalParticleMaterial();
            ApplyClosedPortalState();
            EnsureRitualCueVisual();
            RefreshRitualCueVisual();
        }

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

        private void EnsurePortalParticleMaterial()
        {
            if (portalParticles == null)
                return;

            ParticleSystemRenderer psr = portalParticles.GetComponent<ParticleSystemRenderer>();
            if (psr == null)
                return;

            if (psr.sharedMaterial == null || psr.sharedMaterial.mainTexture == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                             ?? Shader.Find("Sprites/Default");
                if (shader != null)
                {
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
                    if (runtimePortalParticleMat == null)
                    {
                        runtimePortalParticleMat = new Material(shader);
                        runtimePortalParticleMat.mainTexture = runtimePortalParticleTex;
                    }
                    psr.sharedMaterial = runtimePortalParticleMat;
                }
            }
        }

        public void Configure(RoomZone room, int requiredItems = 3)
        {
            mirrorRoom = room;
            requiredItemCount = requiredItems;
        }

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

        private void Update()
        {
            if (IsRitualCompleted && portalVortexRenderer != null && portalVortexRenderer.enabled)
            {
                portalVortexRenderer.transform.Rotate(0f, 0f, -110f * Time.deltaTime);
            }

            if (Application.isPlaying)
            {
                RefreshRitualCueVisual();
            }

            if (ModalInputLock.IsInputBlocked)
                return;

            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                // Same-frame guard: if an item pickup (e.g. 3rd item dropped in Mirror Room) or Trap Pin
                // already consumed [E] on this exact frame, wait for the player's next deliberate [E] press!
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

        private Transform GetPortalAnchorTransform()
        {
            if (portalDoorRenderer != null)
                return portalDoorRenderer.transform;
            if (portalVortexRenderer != null)
                return portalVortexRenderer.transform;
            return null;
        }

        private void EnsureRitualCueVisual()
        {
            Transform anchor = GetPortalAnchorTransform();
            if (anchor == null)
                return;

            Material unlitMat = PixelArtUIGenerator.GetUnlitSpriteMaterial();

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

                ritualBeaconRenderer = ritualBeaconObj.GetComponent<SpriteRenderer>();
                if (ritualBeaconRenderer == null)
                    ritualBeaconRenderer = ritualBeaconObj.AddComponent<SpriteRenderer>();
                ritualBeaconRenderer.sprite = PixelArtUIGenerator.GetInteractKeyBadgeSprite();
                if (unlitMat != null)
                    ritualBeaconRenderer.sharedMaterial = unlitMat;
                ritualBeaconRenderer.sortingLayerName = "Foreground";
                ritualBeaconRenderer.sortingOrder = 16;

                UprightPropVisual upright = ritualBeaconObj.GetComponent<UprightPropVisual>();
                if (upright == null)
                    upright = ritualBeaconObj.AddComponent<UprightPropVisual>();
                upright.LockWorldUpright = true;
                upright.AlignUpright();
            }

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

        public void RefreshRitualCueVisual(PlayerRoomTracker player = null, InventoryManager inventory = null)
        {
            if (GetPortalAnchorTransform() == null)
                return;

            EnsureRitualCueVisual();
            if (ritualBeaconObj == null)
                return;

            if (parentRoomPiece == null)
                parentRoomPiece = GetComponentInParent<RoomPiece>();

            bool ghostHauntActive = !IsRitualCompleted &&
                                    (parentRoomPiece == null || !parentRoomPiece.IsPreview) &&
                                    GameManager.Instance != null && GameManager.Instance.CurrentPhase == GamePhase.Haunt &&
                                    ScenarioManager.Instance != null && ScenarioManager.Instance.ActiveScenario == ScenarioType.Ghost;

            if (!ghostHauntActive)
            {
                ritualBeaconObj.SetActive(false);
                if (ritualGlowHaloObj != null) ritualGlowHaloObj.SetActive(false);
                return;
            }

            ResolveRoom();
            PlayerRoomTracker tp = player != null ? player : FindAnyObjectByType<PlayerRoomTracker>();
            InventoryManager ti = inventory != null ? inventory : InventoryManager.Instance;
            bool requirementsMet = HasCollectedLibraryClue() && (ti != null && ti.ItemCount >= requiredItemCount);
            bool readyNow = tp != null && mirrorRoom != null && tp.CurrentRoom == mirrorRoom && requirementsMet;

            ritualBeaconObj.SetActive(true);
            float t = Application.isPlaying ? Time.time : 0f;
            float speed = readyNow ? 6.4f : 3.6f;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * speed);

            ritualBeaconObj.transform.localPosition = new Vector3(0f, 1.35f + pulse * (readyNow ? 0.22f : 0.12f), 0f);
            float baseScale = readyNow ? 0.88f : 0.70f;
            float sc = baseScale * Mathf.Lerp(0.94f, 1.12f, pulse);
            ritualBeaconObj.transform.localScale = new Vector3(sc, sc, 1f);

            if (ritualBeaconRenderer != null)
            {
                Color col = readyNow
                    ? new Color(0.42f, 1.00f, 0.72f, Mathf.Lerp(0.82f, 1.0f, pulse)) // Bright arcane emerald: READY!
                    : new Color(0.84f, 0.52f, 1.00f, Mathf.Lerp(0.65f, 0.96f, pulse)); // Arcane violet: Ritual Altar
                ritualBeaconRenderer.color = col;
            }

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

            if (portalLight != null && !IsRitualCompleted)
            {
                portalLight.enabled = true;
                portalLight.intensity = readyNow
                    ? Mathf.Lerp(1.25f, 2.05f, pulse)
                    : Mathf.Lerp(0.70f, 1.05f, pulse);
            }
        }

        /// <summary>
        /// True during Ghost Haunt when the player is standing directly next to the Mirror Room Ritual Portal.
        /// </summary>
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

            return Vector2.Distance(tp.transform.position, anchor.position) <= portalInteractRadius;
        }

        /// <summary>
        /// True when pressing [E] in Mirror Room should be claimed by the Ritual (yielding combat):
        /// either all requirements are met (anywhere in Mirror Room) OR player is standing directly at the Ritual Portal.
        /// </summary>
        public bool ShouldClaimInteractKey(PlayerRoomTracker player = null, InventoryManager inventory = null)
        {
            return CanPerformRitual(player, inventory) || IsPlayerAtRitualPortal(player);
        }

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

        public bool CanPerformRitual(PlayerRoomTracker player = null, InventoryManager inventory = null)
        {
            if (IsRitualCompleted)
                return false;

            // Core Fix: Mirror Room Ritual ONLY activates during Ghost Haunt!
            if (GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.Haunt)
            {
                return false;
            }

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

            if (targetPlayer == null || mirrorRoom == null || targetPlayer.CurrentRoom != mirrorRoom)
            {
                return false;
            }

            if (targetPlayer.TryGetComponent(out PlayerStats ps) && ps.IsDead)
            {
                return false;
            }

            InventoryManager targetInv = inventory != null ? inventory : InventoryManager.Instance;
            int count = targetInv != null ? targetInv.ItemCount : 0;

            // Multi-step Ghost Haunt requirement: BOTH LibraryClue collected AND ItemCount >= 3!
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
                        // Nếu đang tương tác với quái, sự kiện phòng hoặc nhặt vật phẩm thì nhường xử lý phím E
                        // away from the portal, let those handle [E] cleanly without spamming the missing-ritual toast.
                        bool atPortal = IsPlayerAtRitualPortal(tp);
                        bool otherNonPortalInteractActive = !atPortal &&
                            (HasEngageableMonsterInRoom(mirrorRoom, inventory) ||
                             HasActiveRoomEventOrPickupInRange(tp));
                        if (!otherNonPortalInteractActive)
                        {
                            if (atPortal) LastInteractedFrame = Time.frameCount;
                            bool hasClue = HasCollectedLibraryClue();
                            InventoryManager ti = inventory != null ? inventory : InventoryManager.Instance;
                            int count = ti != null ? ti.ItemCount : 0;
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

            if (Application.isPlaying) LastInteractedFrame = Time.frameCount;
            IsRitualCompleted = true;
            RefreshRitualCueVisual(player, inventory);
            HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Mirror_RitualBanish);
            Debug.Log("[MirrorRoomRitual] Player completed the Mirror Room Ritual with LibraryClue + >= 3 items! Ghost Haunt banished!");
            OnRitualTriggered?.Invoke();

            TriggerPortalFinaleVisuals();

            if (GameManager.Instance != null)
            {
                float uiDelay = Application.isPlaying && HasPortalFinaleVisual ? victoryUiDelay : 0f;
                GameManager.Instance.TriggerVictory(
                    "Nghi lễ trừ tà tại Phòng Gương thành công! Cổng Hư Không tím đã phong ấn Ác Linh vĩnh viễn.",
                    uiDelay);
            }

            return true;
        }

        private void TriggerPortalFinaleVisuals()
        {
            if (!HasPortalFinaleVisual)
                return;

            if (Application.isPlaying && gameObject.activeInHierarchy)
            {
                CameraFollow cam = FindAnyObjectByType<CameraFollow>();
                if (cam != null)
                {
                    cam.TriggerShake(0.35f, 0.20f);
                }

                if (portalCoroutine != null)
                    StopCoroutine(portalCoroutine);
                portalCoroutine = StartCoroutine(PlayPortalOpenRoutine());
            }
            else
            {
                ApplyOpenPortalState();
            }
        }

        private IEnumerator PlayPortalOpenRoutine()
        {
            if (portalVortexRenderer != null)
            {
                portalVortexRenderer.enabled = true;
                portalVortexRenderer.transform.localScale = Vector3.one * 0.25f;
            }

            if (portalParticles != null)
            {
                portalParticles.Play(true);
            }

            int frameCount = portalDoorFrames != null ? portalDoorFrames.Length : 0;
            float stepTime = 0.14f;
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

                yield return new WaitForSecondsRealtime(stepTime);
            }

            ApplyOpenPortalState();
            portalCoroutine = null;
        }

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

        private static bool HasEngageableMonsterInRoom(RoomZone room, InventoryManager inventory = null)
        {
            if (room == null)
                return false;

            InventoryManager inv = inventory != null ? inventory : InventoryManager.Instance;
            bool hasGun = inv != null && inv.HasGun;
            MonsterStats[] monsters = FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude);
            for (int i = 0; i < monsters.Length; i++)
            {
                MonsterStats m = monsters[i];
                if (m != null && m.Health > 0 && m.CurrentRoom == room && (m.Type == MonsterType.Ghost || hasGun))
                    return true;
            }
            return false;
        }

        private bool HasActiveRoomEventOrPickupInRange(PlayerRoomTracker player)
        {
            if (player == null)
                return false;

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

            ItemPickup[] pickups = FindObjectsByType<ItemPickup>(FindObjectsInactive.Exclude);
            for (int i = 0; i < pickups.Length; i++)
            {
                if (pickups[i] != null && pickups[i].IsPlayerInPickupRange(player))
                    return true;
            }

            return false;
        }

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
