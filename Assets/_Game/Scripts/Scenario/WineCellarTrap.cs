using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;

namespace HauntedMansion.Scenario
{
    public class WineCellarTrap : MonoBehaviour
    {
        [Header("Room & Trap Rules")]
        [SerializeField] private RoomZone wineCellarRoom;
        [SerializeField] private string trapSuccessMessage = "Chiếc đèn chùm sắt khổng lồ rơi ầm xuống, nghiền nát Kẻ Sát Nhân!";

        [Header("Lever & Impact Zones")]
        [SerializeField] private BoxCollider2D leverInteractionZone;
        [SerializeField] private BoxCollider2D maniacTrapZone;
        [SerializeField] private Transform leverHandle;
        [SerializeField] private SpriteRenderer leverRenderer;
        [SerializeField] private Sprite[] leverFrames; // 5 frames from doors_lever_chest_animation.png (y=176..192)
        [SerializeField] private Transform chandelierLandingPoint;

        [Header("Chandelier Single-Sprite Visuals (Trap_Chandelier_Hanging)")]
        [Tooltip("Assign Trap_Chandelier_Hanging sprite here or directly on the Chandelier SpriteRenderer.")]
        [SerializeField] private Sprite chandelierSprite;
        [SerializeField] private Transform chandelierTransform;
        [SerializeField] private SpriteRenderer chandelierRenderer;
        [SerializeField] private Light2D candleLight;
        [SerializeField] private ParticleSystem dustParticles;

        [Header("Drop & Crush Sequence Settings")]
        [SerializeField] private float dropDuration = 0.2f;
        [SerializeField] private float fallbackDropHeight = 3.5f;
        [SerializeField] private float minimumDropClearance = 0.35f;
        [SerializeField] private Vector2 impactOffset = Vector2.zero;
        [SerializeField] private float crushedRotationZ = 45f;
        [SerializeField] private float crushedScaleY = 0.6f;
        [SerializeField] private Color crushedColor = Color.gray;

        [Header("Candle Light & Impact Polish")]
        [SerializeField] private Color warmCandleColor = new Color(1f, 0.78f, 0.35f, 1f);
        [SerializeField] private float candleLightIntensity = 1.35f;
        [SerializeField] private float candleLightRadius = 4.5f;
        [SerializeField] private float impactShakeDuration = 0.25f;
        [SerializeField] private float impactShakeMagnitude = 0.28f;
        [SerializeField] private float victoryUiDelay = 0.7f;
        [SerializeField] private bool enableIdleSway = true;
        [SerializeField] private float swayAmplitudeDegrees = 2.2f;
        [SerializeField] private float swaySpeed = 1.5f;
        [SerializeField] private bool enableCandleFlicker = true;
        [SerializeField] private float flickerIntensityDelta = 0.12f;
        [SerializeField] private float flickerSpeed = 7.5f;
        [SerializeField] private bool autoCreateCandleLight = true;
        [SerializeField] private bool autoCreateCandleGlow = true;
        [SerializeField] private bool autoCreateDustParticles = true;
        [SerializeField] private SpriteRenderer candleGlowRenderer;

        private readonly List<Collider2D> zoneHits = new List<Collider2D>();
        private Quaternion readyLeverRotation;
        private bool HasSpatialSetup => leverInteractionZone != null && maniacTrapZone != null &&
                                        chandelierLandingPoint != null;

        private static int activeDroppingCount = 0;

        private bool trapTriggered = false;
        private bool isDropping = false;
        private bool countedAsDropping = false;
        private bool initialStateCached = false;
        private bool lockedPlayerMovement = false;
        private PlayerMovement lockedMovementComponent;
        private Coroutine dropCoroutine;

        private Vector3 initialLocalPosition;
        private Quaternion initialLocalRotation = Quaternion.identity;
        private Vector3 initialLocalScale = Vector3.one;
        private Color initialColor = Color.white;
        private Color initialCandleColor = Color.white;
        private float initialCandleIntensity = 1.35f;
        private Vector3 initialCandleGlowScale = new Vector3(1.6f, 1.3f, 1f);
        private Color candleGlowBaseColor = new Color(1f, 0.72f, 0.25f, 0.42f);

        private Material runtimeDustMaterial;
        private Texture2D runtimeDustTexture;
        private Texture2D runtimeCandleGlowTexture;
        private Sprite runtimeCandleGlowSprite;
        private Light2D runtimeFallbackGlobalLight;

        public static bool IsAnyTrapDropping => activeDroppingCount > 0;
        public bool IsTriggered => trapTriggered;
        public bool IsDropping => isDropping;
        public bool HasVisualChandelier => chandelierTransform != null || chandelierRenderer != null;
        public Transform ChandelierTransform => chandelierTransform;
        public SpriteRenderer ChandelierRenderer => chandelierRenderer;
        public Light2D CandleLight => candleLight;
        public SpriteRenderer CandleGlowRenderer => candleGlowRenderer;
        public ParticleSystem DustParticles => dustParticles;

#if UNITY_EDITOR
        private void Reset()
        {
            ResolveRoomReference();
            if (chandelierSprite == null)
            {
                chandelierSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Game/Art/Props/Trap_Chandelier_Hanging.png");
            }
        }
#endif

        public void Configure(RoomZone room, Sprite spriteOverride = null)
        {
            bool hadVisualBefore = HasVisualChandelier;
            wineCellarRoom = room;
            if (spriteOverride != null)
            {
                chandelierSprite = spriteOverride;
                if (chandelierRenderer != null && chandelierRenderer.sprite == null)
                {
                    chandelierRenderer.sprite = spriteOverride;
                }
            }

            ResolveVisualReferences();
            AlignHangingVisualToRoomIfNeeded();
            if (!initialStateCached || (!hadVisualBefore && HasVisualChandelier))
            {
                CacheInitialVisualState();
            }
            if (!trapTriggered)
            {
                ApplyNormalVisualState();
            }
        }

        public void ConfigureVisuals(
            Transform visualTransform,
            SpriteRenderer spriteRenderer,
            Light2D light = null,
            ParticleSystem particles = null,
            Sprite spriteOverride = null)
        {
            chandelierRenderer = spriteRenderer != null
                ? spriteRenderer
                : (visualTransform != null ? visualTransform.GetComponent<SpriteRenderer>() : null);
            chandelierTransform = visualTransform != null
                ? visualTransform
                : (chandelierRenderer != null ? chandelierRenderer.transform : null);
            candleLight = light;
            dustParticles = particles;

            if (spriteOverride != null)
            {
                chandelierSprite = spriteOverride;
                if (chandelierRenderer != null)
                {
                    chandelierRenderer.sprite = spriteOverride;
                }
            }
            else if (chandelierRenderer != null && chandelierRenderer.sprite == null && chandelierSprite != null)
            {
                chandelierRenderer.sprite = chandelierSprite;
            }

            initialStateCached = false;
            CacheInitialVisualState();
            if (!trapTriggered)
            {
                ApplyNormalVisualState();
            }
        }

        private bool HasLeverFrames => leverFrames != null && leverFrames.Length > 0;
        private Coroutine leverAnimCoroutine;

        private void Awake()
        {
            if (leverHandle != null)
            {
                readyLeverRotation = leverHandle.localRotation;
                if (leverRenderer == null)
                {
                    leverRenderer = leverHandle.GetComponent<SpriteRenderer>();
                    if (leverRenderer == null)
                        leverRenderer = leverHandle.GetComponentInChildren<SpriteRenderer>(true);
                }
            }
            ApplyLeverFrame(0);
            ResolveRoomReference();
            ResolveVisualReferences();
            AlignHangingVisualToRoomIfNeeded();
            CacheInitialVisualState();
            ApplyNormalVisualState();
        }

        private void ApplyLeverFrame(int index)
        {
            if (!HasLeverFrames)
                return;
            if (leverRenderer == null && leverHandle != null)
            {
                leverRenderer = leverHandle.GetComponent<SpriteRenderer>();
                if (leverRenderer == null)
                    leverRenderer = leverHandle.GetComponentInChildren<SpriteRenderer>(true);
            }
            if (leverRenderer != null)
            {
                int clamped = Mathf.Clamp(index, 0, leverFrames.Length - 1);
                if (leverFrames[clamped] != null)
                    leverRenderer.sprite = leverFrames[clamped];
            }
        }

        private IEnumerator PlayLeverPullRoutine()
        {
            if (!HasLeverFrames)
                yield break;

            for (int i = 0; i < leverFrames.Length; i++)
            {
                ApplyLeverFrame(i);
                yield return new WaitForSeconds(0.045f);
            }
            leverAnimCoroutine = null;
        }

        private void SetDroppingState(bool dropping)
        {
            isDropping = dropping;
            if (dropping && !countedAsDropping)
            {
                countedAsDropping = true;
                activeDroppingCount++;
            }
            else if (!dropping && countedAsDropping)
            {
                countedAsDropping = false;
                activeDroppingCount = Mathf.Max(0, activeDroppingCount - 1);
            }
        }

        private void OnDisable()
        {
            if (isDropping || countedAsDropping)
            {
                SetDroppingState(false);
                dropCoroutine = null;
            }

            UnlockLockedPlayerMovement();
        }

        private void OnDestroy()
        {
            SetDroppingState(false);
            UnlockLockedPlayerMovement();

            if (runtimeDustMaterial != null)
            {
                if (Application.isPlaying) Destroy(runtimeDustMaterial);
                else DestroyImmediate(runtimeDustMaterial);
                runtimeDustMaterial = null;
            }

            if (runtimeDustTexture != null)
            {
                if (Application.isPlaying) Destroy(runtimeDustTexture);
                else DestroyImmediate(runtimeDustTexture);
                runtimeDustTexture = null;
            }

            if (runtimeCandleGlowSprite != null)
            {
                if (Application.isPlaying) Destroy(runtimeCandleGlowSprite);
                else DestroyImmediate(runtimeCandleGlowSprite);
                runtimeCandleGlowSprite = null;
            }

            if (runtimeCandleGlowTexture != null)
            {
                if (Application.isPlaying) Destroy(runtimeCandleGlowTexture);
                else DestroyImmediate(runtimeCandleGlowTexture);
                runtimeCandleGlowTexture = null;
            }

            if (runtimeFallbackGlobalLight != null)
            {
                GameObject fallbackObj = runtimeFallbackGlobalLight.gameObject;
                if (Application.isPlaying) Destroy(fallbackObj);
                else DestroyImmediate(fallbackObj);
                runtimeFallbackGlobalLight = null;
            }
        }

        private void Update()
        {
            if (trapTriggered)
                return;

            if (!isDropping && HasVisualChandelier && Application.isPlaying)
            {
                UpdateIdleHangingEffects();
            }

            if (ModalInputLock.IsInputBlocked)
                return;

            TryInteract(Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame);
        }

        /// <summary>
        /// Pure readiness check without side effects. Used by [E] priority arbitration so
        /// Wine Cellar room events and lore props only yield to the lever when the trap can actually execute!
        /// </summary>
        public bool CanTriggerTrapNow(PlayerRoomTracker player = null, MonsterStats targetManiac = null)
        {
            if (trapTriggered)
                return false;

            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
                return false;

            ResolveRoomReference();

            if (HasSpatialSetup)
            {
                Physics2D.SyncTransforms();
                player = FindPlayerAtLever(player);
            }
            else if (player == null)
            {
                player = FindAnyObjectByType<PlayerRoomTracker>();
            }

            if (player == null || player.CurrentRoom == null)
                return false;

            bool inWineCellar = player.CurrentRoom == wineCellarRoom ||
                               (!string.IsNullOrEmpty(player.CurrentRoom.roomName) &&
                                player.CurrentRoom.roomName.ToLowerInvariant().Contains("wine"));
            if (!inWineCellar)
                return false;

            MonsterStats maniac = targetManiac;
            if (HasSpatialSetup)
            {
                maniac = FindManiacInTrap(targetManiac);
            }
            else if (maniac == null)
            {
                MonsterStats[] monsters = FindObjectsByType<MonsterStats>();
                foreach (var m in monsters)
                {
                    if (m.Type == MonsterType.Maniac && m.Health > 0 && m.CurrentRoom == player.CurrentRoom)
                    {
                        maniac = m;
                        break;
                    }
                }
            }

            if (maniac == null || maniac.Type != MonsterType.Maniac || maniac.Health <= 0)
                return false;

            PlayerStats playerStats = player.GetComponent<PlayerStats>();
            if (playerStats != null && playerStats.IsDead)
                return false;

            bool hasMight = playerStats != null && playerStats.Might >= 2;
            InventoryManager inv = InventoryManager.Instance != null
                ? InventoryManager.Instance
                : FindAnyObjectByType<InventoryManager>();
            bool hasGun = inv != null && inv.HasGun;

            return hasMight || hasGun;
        }

        private void TryInteract(bool interactPressed)
        {
            if (HasSpatialSetup && interactPressed)
                CheckAndTriggerTrap();
        }

        private void UpdateIdleHangingEffects()
        {
            if (enableIdleSway && chandelierTransform != null)
            {
                float swayAngle = Mathf.Sin(Time.time * swaySpeed) * swayAmplitudeDegrees;
                chandelierTransform.localRotation = initialLocalRotation * Quaternion.Euler(0f, 0f, swayAngle);
            }

            if (enableCandleFlicker)
            {
                float flicker = Mathf.Sin(Time.time * flickerSpeed) * flickerIntensityDelta
                              + Mathf.Sin(Time.time * (flickerSpeed * 1.73f)) * (flickerIntensityDelta * 0.5f);

                if (candleLight != null && candleLight.enabled)
                {
                    candleLight.intensity = Mathf.Max(0.1f, initialCandleIntensity + flicker);
                }

                if (candleGlowRenderer != null && candleGlowRenderer.enabled)
                {
                    float scalePulse = 1f + flicker * 0.35f;
                    candleGlowRenderer.transform.localScale = initialCandleGlowScale * scalePulse;
                    Color glowCol = candleGlowBaseColor;
                    glowCol.a = Mathf.Clamp01(candleGlowBaseColor.a + flicker * 0.35f);
                    candleGlowRenderer.color = glowCol;
                }
            }
        }

        public bool CheckAndTriggerTrap(PlayerRoomTracker player = null, MonsterStats targetManiac = null)
        {
            return TryTriggerTrap(player, targetManiac, immediateImpact: false);
        }

        public bool CheckAndTriggerTrapImmediate(PlayerRoomTracker player = null, MonsterStats targetManiac = null)
        {
            return TryTriggerTrap(player, targetManiac, immediateImpact: true);
        }

        private bool TryTriggerTrap(PlayerRoomTracker player, MonsterStats targetManiac, bool immediateImpact)
        {
            if (trapTriggered)
                return false;

            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
            {
                return false;
            }

            ResolveRoomReference();

            if (HasSpatialSetup)
            {
                Physics2D.SyncTransforms();
                player = FindPlayerAtLever(player);
            }
            else if (player == null)
            {
                player = FindAnyObjectByType<PlayerRoomTracker>();
            }

            if (player == null || player.CurrentRoom == null)
                return false;

            // Player must be in Wine Cellar
            bool inWineCellar = player.CurrentRoom == wineCellarRoom ||
                               (!string.IsNullOrEmpty(player.CurrentRoom.roomName) &&
                                player.CurrentRoom.roomName.ToLowerInvariant().Contains("wine"));

            if (!inWineCellar)
                return false;

            MonsterStats maniac = targetManiac;
            if (HasSpatialSetup)
            {
                maniac = FindManiacInTrap(targetManiac);
            }
            else if (maniac == null)
            {
                MonsterStats[] monsters = FindObjectsByType<MonsterStats>();
                foreach (var m in monsters)
                {
                    if (m.Type == MonsterType.Maniac && m.Health > 0 && m.CurrentRoom == player.CurrentRoom)
                    {
                        maniac = m;
                        break;
                    }
                }
            }

            if (maniac == null || maniac.Type != MonsterType.Maniac || maniac.Health <= 0)
            {
                return false;
            }

            // Check requirements: alive player, Might >= 2 OR has gun (to cut or shoot the cable)
            PlayerStats playerStats = player.GetComponent<PlayerStats>();
            if (playerStats != null && playerStats.IsDead)
            {
                return false;
            }
            bool hasMight = playerStats != null && playerStats.Might >= 2;
            InventoryManager inv = InventoryManager.Instance != null
                ? InventoryManager.Instance
                : FindAnyObjectByType<InventoryManager>();
            bool hasGun = inv != null && inv.HasGun;

            if (!hasMight && !hasGun)
            {
                Debug.LogWarning("[WineCellarTrap] You lack the strength (Might < 2) and have no gun to sever the heavy chandelier cable!");
                return false;
            }

            ResolveVisualReferences();
            if (!initialStateCached)
            {
                CacheInitialVisualState();
            }

            // Trigger Chandelier Trap!
            trapTriggered = true;
            if (HasLeverFrames)
            {
                if (!immediateImpact && Application.isPlaying && gameObject.activeInHierarchy)
                {
                    if (leverAnimCoroutine != null)
                        StopCoroutine(leverAnimCoroutine);
                    leverAnimCoroutine = StartCoroutine(PlayLeverPullRoutine());
                }
                else
                {
                    ApplyLeverFrame(leverFrames.Length - 1);
                }
            }
            else if (leverHandle != null)
            {
                leverHandle.localRotation = readyLeverRotation * Quaternion.Euler(0f, 0f, -70f);
            }
            Debug.LogWarning($"[WineCellarTrap] CHANDELIER DROPPED! {trapSuccessMessage}");

            bool shouldAnimate = !immediateImpact &&
                                 Application.isPlaying &&
                                 gameObject.activeInHierarchy &&
                                 HasVisualChandelier &&
                                 dropDuration > 0f;

            if (shouldAnimate)
            {
                dropCoroutine = StartCoroutine(PlayDropAndCrushRoutine(maniac, player));
            }
            else
            {
                CompleteImpact(maniac);
            }

            return true;
        }

        private void ReadZone(BoxCollider2D zone)
        {
            zoneHits.Clear();
            if (!zone.isActiveAndEnabled)
                return;

            Transform zoneTransform = zone.transform;
            Vector2 scale = zoneTransform.lossyScale;
            Vector2 size = Vector2.Scale(zone.size, new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
            ContactFilter2D filter = new ContactFilter2D { useTriggers = true };
            Physics2D.OverlapBox(zoneTransform.TransformPoint(zone.offset), size,
                zoneTransform.eulerAngles.z, filter, zoneHits);
        }

        private PlayerRoomTracker FindPlayerAtLever(PlayerRoomTracker requiredPlayer)
        {
            ReadZone(leverInteractionZone);
            foreach (Collider2D hit in zoneHits)
            {
                PlayerRoomTracker candidate = hit.GetComponentInParent<PlayerRoomTracker>();
                if (candidate != null && (requiredPlayer == null || requiredPlayer == candidate) &&
                    candidate.CurrentRoom == wineCellarRoom)
                {
                    return candidate;
                }
            }

            return null;
        }

        private MonsterStats FindManiacInTrap(MonsterStats requiredTarget = null)
        {
            ReadZone(maniacTrapZone);
            foreach (Collider2D hit in zoneHits)
            {
                MonsterStats monster = hit.GetComponentInParent<MonsterStats>();
                if (monster != null && monster.Type == MonsterType.Maniac && monster.Health > 0 &&
                    (requiredTarget == null || requiredTarget == monster))
                {
                    return monster;
                }
            }

            return null;
        }

        public void ResetTrap()
        {
            if (dropCoroutine != null)
            {
                StopCoroutine(dropCoroutine);
                dropCoroutine = null;
            }

            if (leverAnimCoroutine != null)
            {
                StopCoroutine(leverAnimCoroutine);
                leverAnimCoroutine = null;
            }
            SetDroppingState(false);
            trapTriggered = false;
            if (HasLeverFrames)
            {
                ApplyLeverFrame(0);
            }
            else if (leverHandle != null)
            {
                leverHandle.localRotation = readyLeverRotation;
            }
            UnlockLockedPlayerMovement();

            if (!initialStateCached)
            {
                ResolveVisualReferences();
                CacheInitialVisualState();
            }

            ApplyNormalVisualState();
        }

        private IEnumerator PlayDropAndCrushRoutine(MonsterStats maniac, PlayerRoomTracker player)
        {
            SetDroppingState(true);

            PlayerMovement playerMovement = player != null
                ? player.GetComponent<PlayerMovement>()
                : FindAnyObjectByType<PlayerMovement>();

            if (playerMovement != null && !playerMovement.IsMovementLocked)
            {
                playerMovement.SetMovementLocked(true);
                lockedPlayerMovement = true;
                lockedMovementComponent = playerMovement;
            }

            if (dustParticles == null && autoCreateDustParticles && HasVisualChandelier)
            {
                dustParticles = CreateDefaultDustParticles();
            }

            Vector3 currentWorldPos = chandelierTransform != null ? chandelierTransform.position : transform.position;
            Vector3 targetWorldPos = ResolveImpactWorldPosition(maniac, currentWorldPos);
            Vector3 startWorldPos = currentWorldPos;

            if (chandelierTransform != null)
            {
                chandelierTransform.localRotation = initialLocalRotation;
            }

            if (!HasSpatialSetup && startWorldPos.y < targetWorldPos.y + minimumDropClearance)
            {
                startWorldPos.y = targetWorldPos.y + fallbackDropHeight;
                if (chandelierTransform != null)
                {
                    chandelierTransform.position = startWorldPos;
                }
            }

            float elapsed = 0f;
            while (elapsed < dropDuration)
            {
                if (!trapTriggered)
                {
                    SetDroppingState(false);
                    dropCoroutine = null;
                    yield break;
                }

                if (!HasSpatialSetup && maniac != null)
                {
                    targetWorldPos = ResolveImpactWorldPosition(maniac, startWorldPos);
                }

                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dropDuration);
                float eased = t * t; // Accelerating gravity fall

                if (chandelierTransform != null)
                {
                    chandelierTransform.position = Vector3.Lerp(startWorldPos, targetWorldPos, eased);
                }

                yield return null;
            }

            if (!HasSpatialSetup && maniac != null)
            {
                targetWorldPos = ResolveImpactWorldPosition(maniac, startWorldPos);
            }

            SetDroppingState(false);
            dropCoroutine = null;
            CompleteImpact(maniac, targetWorldPos, triggeredFromAnimation: true);
        }

        private void CompleteImpact(MonsterStats maniac, Vector3? explicitImpactWorldPos = null, bool triggeredFromAnimation = false)
        {
            Vector3 currentPos = chandelierTransform != null ? chandelierTransform.position : transform.position;
            Vector3 impactWorldPos = explicitImpactWorldPos ?? ResolveImpactWorldPosition(maniac, currentPos);

            ApplyCrushedVisualState(impactWorldPos);

            if (Application.isPlaying && HasVisualChandelier && impactShakeDuration > 0f && impactShakeMagnitude > 0f)
            {
                CameraFollow cameraFollow = FindAnyObjectByType<CameraFollow>();
                if (cameraFollow != null)
                {
                    cameraFollow.TriggerShake(impactShakeDuration, impactShakeMagnitude);
                }
            }

            if (HasSpatialSetup)
            {
                Physics2D.SyncTransforms();
                maniac = FindManiacInTrap();
            }

            if (maniac == null || maniac.Health <= 0)
            {
                UnlockLockedPlayerMovement();
                return;
            }

            maniac.TakeDamage(Mathf.Max(999, maniac.Health));

            // Victory!
            if (GameManager.Instance != null)
            {
                lockedPlayerMovement = false;
                lockedMovementComponent = null;
                float uiDelay = triggeredFromAnimation ? victoryUiDelay : 0f;
                GameManager.Instance.TriggerVictory(trapSuccessMessage, uiDelay);
            }
            else
            {
                UnlockLockedPlayerMovement();
            }
        }

        private Vector3 ResolveImpactWorldPosition(MonsterStats maniac, Vector3 fallbackWorldPos)
        {
            if (chandelierLandingPoint != null)
                return chandelierLandingPoint.position;

            if (maniac != null)
            {
                return new Vector3(
                    maniac.transform.position.x + impactOffset.x,
                    maniac.transform.position.y + impactOffset.y,
                    fallbackWorldPos.z
                );
            }

            return new Vector3(
                fallbackWorldPos.x + impactOffset.x,
                fallbackWorldPos.y + impactOffset.y - fallbackDropHeight,
                fallbackWorldPos.z
            );
        }

        private void ApplyCrushedVisualState(Vector3 impactWorldPos)
        {
            if (chandelierTransform != null)
            {
                chandelierTransform.position = impactWorldPos;
                if (chandelierTransform.parent != null &&
                    Quaternion.Angle(chandelierTransform.parent.rotation, Quaternion.identity) > 0.1f)
                {
                    chandelierTransform.rotation = Quaternion.Euler(0f, 0f, crushedRotationZ);
                }
                else
                {
                    Vector3 initialEuler = initialLocalRotation.eulerAngles;
                    chandelierTransform.localRotation = Quaternion.Euler(initialEuler.x, initialEuler.y, crushedRotationZ);
                }
                chandelierTransform.localScale = new Vector3(
                    initialLocalScale.x,
                    initialLocalScale.y * crushedScaleY,
                    initialLocalScale.z
                );
            }

            if (chandelierRenderer != null)
            {
                chandelierRenderer.color = crushedColor;
            }

            if (candleLight != null)
            {
                candleLight.enabled = false;
            }

            if (candleGlowRenderer != null)
            {
                candleGlowRenderer.enabled = false;
            }

            if (dustParticles != null)
            {
                var main = dustParticles.main;
                if (chandelierTransform != null &&
                    (dustParticles.transform == chandelierTransform || dustParticles.transform.IsChildOf(chandelierTransform)))
                {
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                }
                else
                {
                    dustParticles.transform.position = impactWorldPos;
                }

                dustParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                dustParticles.Play(true);
            }
        }

        private void ResolveRoomReference()
        {
            if (wineCellarRoom == null)
            {
                wineCellarRoom = GetComponentInParent<RoomZone>() ?? GetComponent<RoomZone>();
            }
        }

        private float ResolveHangingHeightOffset()
        {
            if (wineCellarRoom != null && wineCellarRoom.ZoneCollider != null)
            {
                BoxCollider2D zoneCol = wineCellarRoom.ZoneCollider;
                Vector3 lossy = zoneCol.transform.lossyScale;
                Vector2 worldSize = new Vector2(
                    Mathf.Abs(zoneCol.size.x * lossy.x),
                    Mathf.Abs(zoneCol.size.y * lossy.y)
                );
                float angleRad = zoneCol.transform.eulerAngles.z * Mathf.Deg2Rad;
                float cos = Mathf.Abs(Mathf.Cos(angleRad));
                float sin = Mathf.Abs(Mathf.Sin(angleRad));
                float roomHalfHeight = 0.5f * (worldSize.x * sin + worldSize.y * cos);
                if (roomHalfHeight <= 0.1f)
                {
                    roomHalfHeight = zoneCol.bounds.extents.y;
                }
                if (roomHalfHeight > 0.1f)
                {
                    return Mathf.Min(fallbackDropHeight, Mathf.Max(1.4f, roomHalfHeight * 0.72f));
                }
            }

            return fallbackDropHeight;
        }

        private void AlignHangingVisualToRoomIfNeeded()
        {
            if (HasSpatialSetup || trapTriggered || isDropping || chandelierTransform == null || chandelierTransform == transform)
                return;

            RoomPiece parentPiece = GetComponentInParent<RoomPiece>();
            bool pieceRotated = parentPiece != null && parentPiece.RotationSteps != 0;
            bool parentRotated = transform.parent != null &&
                Quaternion.Angle(transform.parent.rotation, Quaternion.identity) > 0.1f;
            bool selfRotated = Quaternion.Angle(transform.rotation, Quaternion.identity) > 0.1f;

            if (!pieceRotated && !parentRotated && !selfRotated)
                return;

            if (GetComponent<RoomPiece>() == null && GetComponent<RoomZone>() == null)
            {
                Vector2 roomCenter = wineCellarRoom != null
                    ? wineCellarRoom.GetCenterPosition()
                    : (Vector2)transform.position;
                transform.position = new Vector3(roomCenter.x, roomCenter.y, transform.position.z);
                transform.rotation = Quaternion.identity;
            }
            else
            {
                chandelierTransform.rotation = Quaternion.identity;
                Vector2 roomCenter = wineCellarRoom != null
                    ? wineCellarRoom.GetCenterPosition()
                    : (Vector2)transform.position;
                float hangingOffsetY = ResolveHangingHeightOffset();
                chandelierTransform.position = new Vector3(roomCenter.x, roomCenter.y + hangingOffsetY, chandelierTransform.position.z);
            }

            initialStateCached = false;
        }

        private void ResolveVisualReferences()
        {
            if (chandelierRenderer == null && chandelierTransform != null)
            {
                chandelierRenderer = chandelierTransform.GetComponent<SpriteRenderer>();
            }

            if (chandelierTransform == null && chandelierRenderer != null)
            {
                chandelierTransform = chandelierRenderer.transform;
            }

            if (chandelierTransform == null && chandelierRenderer == null)
            {
                Transform namedChild = FindNamedChandelierTransform(transform);
                if (namedChild == null && wineCellarRoom != null)
                {
                    if (wineCellarRoom.transform != transform)
                    {
                        namedChild = FindNamedChandelierTransform(wineCellarRoom.transform);
                    }

                    if (namedChild == null &&
                        wineCellarRoom.transform.parent != null &&
                        wineCellarRoom.transform.parent.GetComponent<RoomPiece>() != null)
                    {
                        namedChild = FindNamedChandelierTransform(wineCellarRoom.transform.parent);
                    }
                }

                if (namedChild != null)
                {
                    chandelierTransform = namedChild;
                    chandelierRenderer = namedChild.GetComponent<SpriteRenderer>();
                }
                else
                {
                    SpriteRenderer selfRenderer = GetComponent<SpriteRenderer>();
                    if (selfRenderer != null)
                    {
                        chandelierRenderer = selfRenderer;
                        chandelierTransform = transform;
                    }
                }
            }

            if (chandelierRenderer == null)
            {
                if (chandelierSprite == null)
                {
                    chandelierSprite = Resources.Load<Sprite>("Trap_Chandelier_Hanging");
                }

                if (chandelierSprite != null)
                {
                    Vector2 roomCenter = wineCellarRoom != null
                        ? wineCellarRoom.GetCenterPosition()
                        : (Vector2)transform.position;
                    float hangingOffsetY = ResolveHangingHeightOffset();

                    GameObject visualObj = new GameObject("ChandelierVisual");
                    visualObj.transform.SetParent(transform, true);
                    visualObj.transform.position = new Vector3(roomCenter.x, roomCenter.y + hangingOffsetY, 0f);
                    visualObj.transform.rotation = Quaternion.identity;
                    chandelierTransform = visualObj.transform;
                    chandelierRenderer = visualObj.AddComponent<SpriteRenderer>();
                    chandelierRenderer.sprite = chandelierSprite;
                    chandelierRenderer.sortingLayerName = "Foreground";
                    chandelierRenderer.sortingOrder = 15;
                }
            }
            else if (chandelierRenderer.sprite == null && chandelierSprite != null)
            {
                chandelierRenderer.sprite = chandelierSprite;
            }

            if (candleLight == null)
            {
                if (chandelierTransform != null)
                {
                    candleLight = chandelierTransform.GetComponentInChildren<Light2D>(true);
                }
                else
                {
                    candleLight = GetComponent<Light2D>();
                }

                if (candleLight == null && Application.isPlaying && autoCreateCandleLight && HasVisualChandelier)
                {
                    candleLight = CreateDefaultCandleLight();
                }
            }

            if (candleLight != null && Application.isPlaying)
            {
                EnsureSceneHasGlobalLight2D();
            }

            if (candleGlowRenderer == null && chandelierTransform != null)
            {
                Transform glowChild = chandelierTransform.Find("CandleGlow");
                if (glowChild != null)
                {
                    candleGlowRenderer = glowChild.GetComponent<SpriteRenderer>();
                }

                if (candleGlowRenderer == null && Application.isPlaying && autoCreateCandleGlow && HasVisualChandelier)
                {
                    candleGlowRenderer = CreateDefaultCandleGlow();
                }
            }

            if (dustParticles == null)
            {
                if (chandelierTransform != null)
                {
                    dustParticles = chandelierTransform.GetComponentInChildren<ParticleSystem>(true);
                }

                if (dustParticles == null)
                {
                    Transform existingDust = transform.Find("ChandelierDustParticles");
                    if (existingDust != null)
                    {
                        dustParticles = existingDust.GetComponent<ParticleSystem>();
                    }
                    else
                    {
                        dustParticles = GetComponent<ParticleSystem>();
                    }
                }

                if (dustParticles == null && Application.isPlaying && autoCreateDustParticles && HasVisualChandelier)
                {
                    dustParticles = CreateDefaultDustParticles();
                }
            }

            if (dustParticles != null && Application.isPlaying && HasVisualChandelier)
            {
                EnsureDustParticleMaterial(dustParticles);
            }
        }

        private static Transform FindNamedChandelierTransform(Transform root)
        {
            if (root == null)
                return null;

            return root.Find("Chandelier")
                ?? root.Find("ChandelierVisual")
                ?? root.Find("Trap_Chandelier_Hanging");
        }

        private void CacheInitialVisualState()
        {
            if (chandelierTransform != null)
            {
                initialLocalPosition = chandelierTransform.localPosition;
                initialLocalRotation = chandelierTransform.localRotation;
                initialLocalScale = chandelierTransform.localScale;
            }
            else
            {
                initialLocalPosition = Vector3.zero;
                initialLocalRotation = Quaternion.identity;
                initialLocalScale = Vector3.one;
            }

            initialColor = chandelierRenderer != null ? chandelierRenderer.color : Color.white;

            if (candleLight != null)
            {
                initialCandleColor = candleLight.color == Color.white ? warmCandleColor : candleLight.color;
                initialCandleIntensity = candleLight.intensity > 0f ? candleLight.intensity : candleLightIntensity;
            }
            else
            {
                initialCandleColor = warmCandleColor;
                initialCandleIntensity = candleLightIntensity;
            }

            if (candleGlowRenderer != null)
            {
                initialCandleGlowScale = candleGlowRenderer.transform.localScale;
                candleGlowBaseColor = candleGlowRenderer.color;
            }

            initialStateCached = true;
        }

        private void ApplyNormalVisualState()
        {
            if (chandelierTransform != null)
            {
                chandelierTransform.localPosition = initialLocalPosition;
                chandelierTransform.localRotation = initialLocalRotation;
                chandelierTransform.localScale = initialLocalScale;
            }

            if (chandelierRenderer != null)
            {
                chandelierRenderer.enabled = true;
                chandelierRenderer.color = initialColor;
                if (chandelierRenderer.sprite == null && chandelierSprite != null)
                {
                    chandelierRenderer.sprite = chandelierSprite;
                }
            }

            if (candleLight != null)
            {
                candleLight.color = initialCandleColor;
                candleLight.intensity = initialCandleIntensity;
                candleLight.enabled = true;
            }

            if (candleGlowRenderer != null)
            {
                candleGlowRenderer.transform.localScale = initialCandleGlowScale;
                candleGlowRenderer.color = candleGlowBaseColor;
                candleGlowRenderer.enabled = true;
            }

            if (dustParticles != null)
            {
                var main = dustParticles.main;
                main.playOnAwake = false;
                dustParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void EnsureSceneHasGlobalLight2D()
        {
            if (runtimeFallbackGlobalLight != null)
                return;

            Light2D[] existingLights = FindObjectsByType<Light2D>();
            foreach (var l in existingLights)
            {
                if (l != null && l.lightType == Light2D.LightType.Global && l.enabled)
                {
                    return;
                }
            }

            GameObject globalObj = new GameObject("WineCellar_FallbackGlobalLight2D");
            Light2D globalLight = globalObj.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.color = new Color(0.82f, 0.85f, 0.95f, 1f);
            globalLight.intensity = 0.8f;
            runtimeFallbackGlobalLight = globalLight;
        }

        private Light2D CreateDefaultCandleLight()
        {
            Transform parent = chandelierTransform != null ? chandelierTransform : transform;
            GameObject lightObj = new GameObject("CandleLight");
            lightObj.transform.SetParent(parent, false);
            lightObj.transform.localPosition = Vector3.zero;

            Light2D light2D = lightObj.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Point;
            light2D.color = warmCandleColor;
            light2D.intensity = candleLightIntensity;
            light2D.pointLightInnerRadius = 0.6f;
            light2D.pointLightOuterRadius = candleLightRadius;
            light2D.falloffIntensity = 0.6f;
            return light2D;
        }

        private SpriteRenderer CreateDefaultCandleGlow()
        {
            Transform parent = chandelierTransform != null ? chandelierTransform : transform;
            GameObject glowObj = new GameObject("CandleGlow");
            glowObj.transform.SetParent(parent, false);
            glowObj.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            glowObj.transform.localScale = initialCandleGlowScale;

            runtimeCandleGlowTexture = CreateSoftDustTexture();
            runtimeCandleGlowSprite = Sprite.Create(
                runtimeCandleGlowTexture,
                new Rect(0, 0, runtimeCandleGlowTexture.width, runtimeCandleGlowTexture.height),
                new Vector2(0.5f, 0.5f),
                runtimeCandleGlowTexture.width
            );

            SpriteRenderer glowSr = glowObj.AddComponent<SpriteRenderer>();
            glowSr.sprite = runtimeCandleGlowSprite;
            glowSr.color = candleGlowBaseColor;
            glowSr.sortingLayerName = chandelierRenderer != null && !string.IsNullOrEmpty(chandelierRenderer.sortingLayerName)
                ? chandelierRenderer.sortingLayerName
                : "Foreground";
            glowSr.sortingOrder = chandelierRenderer != null ? chandelierRenderer.sortingOrder - 1 : 14;
            return glowSr;
        }

        private ParticleSystem CreateDefaultDustParticles()
        {
            GameObject dustObj = new GameObject("ChandelierDustParticles");
            dustObj.transform.SetParent(transform, false);
            dustObj.transform.localPosition = chandelierTransform != null ? chandelierTransform.localPosition : Vector3.zero;

            ParticleSystem ps = dustObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.7f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.6f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.75f, 0.72f, 0.66f, 0.85f),
                new Color(0.42f, 0.40f, 0.38f, 0.75f)
            );
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0f;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 24) });

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.4f;

            var limitVelocity = ps.limitVelocityOverLifetime;
            limitVelocity.enabled = true;
            limitVelocity.limit = 0.6f;
            limitVelocity.dampen = 0.25f;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            AnimationCurve sizeCurve = new AnimationCurve(
                new Keyframe(0f, 0.7f),
                new Keyframe(0.35f, 1.1f),
                new Keyframe(1f, 0f)
            );
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.6f, 0.6f, 0.6f), 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) }
            );
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(grad);

            ParticleSystemRenderer psRenderer = dustObj.GetComponent<ParticleSystemRenderer>();
            if (psRenderer != null)
            {
                psRenderer.sortingLayerName = chandelierRenderer != null && !string.IsNullOrEmpty(chandelierRenderer.sortingLayerName)
                    ? chandelierRenderer.sortingLayerName
                    : "Foreground";
                psRenderer.sortingOrder = 16;
                EnsureDustParticleMaterial(ps);
            }

            return ps;
        }

        private void EnsureDustParticleMaterial(ParticleSystem ps)
        {
            if (ps == null)
                return;

            ParticleSystemRenderer psRenderer = ps.GetComponent<ParticleSystemRenderer>();
            if (psRenderer == null)
                return;

            if (psRenderer.sharedMaterial == null ||
                psRenderer.sharedMaterial.name.StartsWith("Default-Particle") ||
                psRenderer.sharedMaterial.mainTexture == null)
            {
                Shader particleShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                                     ?? Shader.Find("Sprites/Default");
                if (particleShader != null)
                {
                    if (runtimeDustTexture == null)
                    {
                        runtimeDustTexture = CreateSoftDustTexture();
                    }
                    if (runtimeDustMaterial == null)
                    {
                        runtimeDustMaterial = new Material(particleShader);
                        runtimeDustMaterial.mainTexture = runtimeDustTexture;
                    }
                    psRenderer.material = runtimeDustMaterial;
                }
            }
        }

        private static Texture2D CreateSoftDustTexture()
        {
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float maxDist = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center) / maxDist;
                    float alpha = Mathf.Clamp01(1f - dist);
                    alpha = alpha * alpha;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.Apply();
            return tex;
        }

        private void UnlockLockedPlayerMovement()
        {
            if (lockedPlayerMovement && lockedMovementComponent != null)
            {
                lockedMovementComponent.SetMovementLocked(false);
            }

            lockedPlayerMovement = false;
            lockedMovementComponent = null;
        }
    }
}

