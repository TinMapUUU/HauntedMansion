using System.Collections;
using System.Collections.Generic;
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
    public enum LeverCueState
    {
        Hidden,
        IdleExploration,
        LockedNeedsPin,
        ArmedWaitingForManiac,
        ReadyToPullNow,
        Triggered
    }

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
        [SerializeField] private float leverInteractRadius = 2.2f;
        [SerializeField] private float maniacDropFallbackRadius = 2.4f;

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

        private GameObject leverBeaconObj;
        private SpriteRenderer leverBeaconRenderer;
        private GameObject leverGlowHaloObj;
        private SpriteRenderer leverGlowHaloRenderer;
        private Light2D leverGlowLight;
        private Color initialLeverColor = Color.white;
        private bool initialLeverColorCached = false;
        private RoomPiece parentRoomPiece;

        public static bool IsAnyTrapDropping => activeDroppingCount > 0;
        public static int LastInteractedFrame { get; private set; } = -1;
        public static void ResetStaticInteractState() => LastInteractedFrame = -1;
        public bool IsTriggered => trapTriggered;
        public bool IsDropping => isDropping;
        public bool HasVisualChandelier => chandelierTransform != null || chandelierRenderer != null;
        public Transform ChandelierTransform => chandelierTransform;
        public SpriteRenderer ChandelierRenderer => chandelierRenderer;
        public Light2D CandleLight => candleLight;
        public SpriteRenderer CandleGlowRenderer => candleGlowRenderer;
        public ParticleSystem DustParticles => dustParticles;
        public LeverCueState CurrentLeverCueState { get; private set; } = LeverCueState.Hidden;
        public string LastInteractionFeedback { get; private set; } = "";
        public GameObject LeverCueObject => leverBeaconObj;
        public SpriteRenderer LeverCueRenderer => leverBeaconRenderer;
        public SpriteRenderer LeverCueGlowRenderer => leverGlowHaloRenderer;
        public Light2D LeverCueLight => leverGlowLight;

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
            parentRoomPiece = GetComponentInParent<RoomPiece>();
            if (leverHandle != null)
            {
                readyLeverRotation = leverHandle.localRotation;
                ResolveLeverRenderer();
            }
            ApplyLeverFrame(0);
            ResolveRoomReference();
            ResolveVisualReferences();
            AlignHangingVisualToRoomIfNeeded();
            CacheInitialVisualState();
            ApplyNormalVisualState();
            EnsureLeverCueVisuals();
            RefreshLeverCueVisual();
        }

        private void ResolveLeverRenderer()
        {
            if (leverRenderer == null && leverHandle != null)
            {
                leverRenderer = leverHandle.GetComponent<SpriteRenderer>();
                if (leverRenderer == null)
                {
                    SpriteRenderer[] renderers = leverHandle.GetComponentsInChildren<SpriteRenderer>(true);
                    foreach (SpriteRenderer sr in renderers)
                    {
                        if (sr != null && sr != leverBeaconRenderer && sr != leverGlowHaloRenderer)
                        {
                            leverRenderer = sr;
                            break;
                        }
                    }
                }
            }
            if (leverRenderer != null && !initialLeverColorCached)
            {
                initialLeverColor = leverRenderer.color;
                initialLeverColorCached = true;
            }
        }

        private void ApplyLeverFrame(int index)
        {
            if (!HasLeverFrames)
                return;
            ResolveLeverRenderer();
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
            if (Application.isPlaying)
            {
                RefreshLeverCueVisual();
            }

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

        private bool IsRoomWineCellar(RoomZone room)
        {
            if (room == null)
                return false;
            return room == wineCellarRoom ||
                   (!string.IsNullOrEmpty(room.roomName) &&
                    room.roomName.ToLowerInvariant().Contains("wine"));
        }

        private Vector3 GetLeverWorldPosition()
        {
            if (leverHandle != null)
                return leverHandle.position;
            if (leverInteractionZone != null)
                return leverInteractionZone.transform.TransformPoint(leverInteractionZone.offset);
            return transform.position;
        }

        private Vector3 GetTrapDropWorldPosition()
        {
            if (chandelierLandingPoint != null)
                return chandelierLandingPoint.position;
            if (maniacTrapZone != null)
                return maniacTrapZone.transform.TransformPoint(maniacTrapZone.offset);
            return wineCellarRoom != null ? (Vector3)wineCellarRoom.GetCenterPosition() : transform.position;
        }

        /// <summary>
        /// Returns true when the player is alive inside Wine Cellar and standing at/near the armed lever.
        /// Used by PlayerGunCombat so pressing [E] at the lever NEVER accidentally shoots Maniac instead
        /// of interacting with the lever (even when missing the Trap Locking Pin or waiting for Maniac).
        /// </summary>
        public bool IsPlayerAtOrNearLever(PlayerRoomTracker player = null)
        {
            if (trapTriggered || isDropping)
                return false;

            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
                return false;

            ResolveRoomReference();

            if (!HasSpatialSetup)
                return CanTriggerTrapNow(player);

            Physics2D.SyncTransforms();
            PlayerRoomTracker atLever = FindPlayerAtLever(player);
            if (atLever == null)
                return false;

            PlayerStats ps = atLever.GetComponent<PlayerStats>();
            return ps == null || !ps.IsDead;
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

            if (player == null || !IsRoomWineCellar(player.CurrentRoom))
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

            if (!hasMight && !hasGun)
                return false;

            return HasRequiredTrapPin();
        }

        private static bool IsManiacHauntActive()
        {
            return ScenarioManager.Instance != null &&
                   ScenarioManager.Instance.HauntTriggered &&
                   ScenarioManager.Instance.ActiveScenario == ScenarioType.Maniac;
        }

        private static bool IsGhostHauntActive()
        {
            return ScenarioManager.Instance != null &&
                   ScenarioManager.Instance.HauntTriggered &&
                   ScenarioManager.Instance.ActiveScenario == ScenarioType.Ghost;
        }

        private static bool HasRequiredTrapPin()
        {
            if (IsManiacHauntActive())
            {
                return ScenarioManager.Instance.HasManiacTrapPin;
            }
            return true;
        }

        /// <summary>
        /// True when pressing [E] should be claimed by the Wine Cellar lever instead of PlayerGunCombat:
        /// - ALWAYS during Maniac Haunt (or when fighting a Maniac) while the player stands at/near the lever
        ///   (even when missing the Trap Locking Pin or waiting for Maniac under the chandelier), OR
        /// - Whenever CanTriggerTrapNow is true.
        /// Explicitly returns FALSE during Ghost Haunt against Ghost/Minions so players can still fight them in Wine Cellar!
        /// </summary>
        public bool ShouldClaimInteractKeyOverCombat(PlayerRoomTracker player = null, MonsterStats targetMonster = null)
        {
            if (trapTriggered || isDropping)
                return false;

            if (targetMonster != null && targetMonster.Type == MonsterType.Maniac && CanTriggerTrapNow(player, targetMonster))
                return true;

            if (!IsPlayerAtOrNearLever(player))
                return false;

            if (IsManiacHauntActive())
                return true;

            if (targetMonster != null && targetMonster.Type == MonsterType.Maniac)
                return true;

            return false;
        }

        private void TryInteract(bool interactPressed)
        {
            if (!HasSpatialSetup || !interactPressed)
                return;

            // Same-frame guard: if an item chest/dropped item or Trap Locking Pin already consumed [E] this frame, do not double-fire
            if (Application.isPlaying &&
                (ItemPickup.LastCollectedFrame == Time.frameCount ||
                 TrapLockingPinPickup.LastCollectedFrame == Time.frameCount))
            {
                return;
            }

            CheckAndTriggerTrap();
        }

        private void EnsureLeverCueVisuals()
        {
            Transform anchor = leverHandle != null ? leverHandle : (leverInteractionZone != null ? leverInteractionZone.transform : null);
            if (anchor == null)
                return;

            Material unlitMat = PixelArtUIGenerator.GetUnlitSpriteMaterial();

            if (leverBeaconObj == null)
            {
                Transform existing = anchor.Find("LeverInteractBeacon");
                if (existing != null)
                {
                    leverBeaconObj = existing.gameObject;
                }
                else
                {
                    leverBeaconObj = new GameObject("LeverInteractBeacon");
                    leverBeaconObj.transform.SetParent(anchor, false);
                    leverBeaconObj.transform.localPosition = new Vector3(0f, 0.92f, 0f);
                    leverBeaconObj.transform.localScale = new Vector3(0.68f, 0.68f, 1f);
                }

                leverBeaconRenderer = leverBeaconObj.GetComponent<SpriteRenderer>();
                if (leverBeaconRenderer == null)
                    leverBeaconRenderer = leverBeaconObj.AddComponent<SpriteRenderer>();
                leverBeaconRenderer.sprite = PixelArtUIGenerator.GetInteractKeyBadgeSprite();
                if (unlitMat != null)
                    leverBeaconRenderer.sharedMaterial = unlitMat;
                leverBeaconRenderer.sortingLayerName = "Foreground";
                leverBeaconRenderer.sortingOrder = 16;

                UprightPropVisual upright = leverBeaconObj.GetComponent<UprightPropVisual>();
                if (upright == null)
                    upright = leverBeaconObj.AddComponent<UprightPropVisual>();
                upright.LockWorldUpright = true;
                upright.AlignUpright();
            }

            if (leverGlowHaloObj == null)
            {
                Transform existingHalo = anchor.Find("LeverCueGlowHalo");
                if (existingHalo != null)
                {
                    leverGlowHaloObj = existingHalo.gameObject;
                }
                else
                {
                    leverGlowHaloObj = new GameObject("LeverCueGlowHalo");
                    leverGlowHaloObj.transform.SetParent(anchor, false);
                    leverGlowHaloObj.transform.localPosition = Vector3.zero;
                    leverGlowHaloObj.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
                }

                leverGlowHaloRenderer = leverGlowHaloObj.GetComponent<SpriteRenderer>();
                if (leverGlowHaloRenderer == null)
                    leverGlowHaloRenderer = leverGlowHaloObj.AddComponent<SpriteRenderer>();
                leverGlowHaloRenderer.sprite = PixelArtUIGenerator.GetSoftGlowHaloSprite();
                if (unlitMat != null)
                    leverGlowHaloRenderer.sharedMaterial = unlitMat;
                leverGlowHaloRenderer.sortingLayerName = "Props";
                leverGlowHaloRenderer.sortingOrder = 2;
            }

            if (leverGlowLight == null)
            {
                Transform existingLight = anchor.Find("LeverCueLight2D");
                if (existingLight != null)
                {
                    leverGlowLight = existingLight.GetComponent<Light2D>();
                }
                else
                {
                    GameObject lightObj = new GameObject("LeverCueLight2D");
                    lightObj.transform.SetParent(anchor, false);
                    lightObj.transform.localPosition = Vector3.zero;
                    leverGlowLight = lightObj.AddComponent<Light2D>();
                    leverGlowLight.lightType = Light2D.LightType.Point;
                    leverGlowLight.pointLightInnerRadius = 0.25f;
                    leverGlowLight.pointLightOuterRadius = 2.6f;
                    leverGlowLight.falloffIntensity = 0.55f;
                }
                PixelArtUIGenerator.ApplyAllSortingLayersToLight2D(leverGlowLight);
            }
        }

        /// <summary>
        /// Updates the lever's pulsing highlight, Light2D glow, and floating [E] keycap badge
        /// to clearly distinguish: Locked (needs pin), Armed (waiting for Maniac), Ready to pull NOW,
        /// Idle exploration proximity, and Triggered.
        /// </summary>
        public void RefreshLeverCueVisual(PlayerRoomTracker playerOverride = null, MonsterStats maniacOverride = null)
        {
            if (leverHandle == null && leverInteractionZone == null)
                return;

            EnsureLeverCueVisuals();
            ResolveLeverRenderer();
            ResolveRoomReference();

            if (parentRoomPiece == null)
                parentRoomPiece = GetComponentInParent<RoomPiece>();

            if (parentRoomPiece != null && parentRoomPiece.IsPreview)
            {
                CurrentLeverCueState = LeverCueState.Hidden;
                ApplyLeverCueVisual(LeverCueState.Hidden, 0f);
                return;
            }

            if (trapTriggered)
            {
                CurrentLeverCueState = LeverCueState.Triggered;
                ApplyLeverCueVisual(LeverCueState.Triggered, 0f);
                return;
            }

            bool isManiacHaunt = IsManiacHauntActive();
            bool hasPin = HasRequiredTrapPin();
            PlayerRoomTracker player = playerOverride != null ? playerOverride : FindAnyObjectByType<PlayerRoomTracker>();
            bool playerNear = player != null && IsPlayerAtOrNearLever(player);
            MonsterStats maniacInTrap = HasSpatialSetup ? FindManiacInTrap(maniacOverride) : maniacOverride;

            if (maniacInTrap == null && !HasSpatialSetup && player != null && IsRoomWineCellar(player.CurrentRoom))
            {
                foreach (var m in FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude))
                {
                    if (m != null && m.Type == MonsterType.Maniac && m.Health > 0 && IsRoomWineCellar(m.CurrentRoom))
                    {
                        maniacInTrap = m;
                        break;
                    }
                }
            }

            LeverCueState nextState;
            if (isManiacHaunt)
            {
                if (!hasPin)
                {
                    nextState = LeverCueState.LockedNeedsPin;
                }
                else if (maniacInTrap != null && maniacInTrap.Type == MonsterType.Maniac && maniacInTrap.Health > 0)
                {
                    nextState = LeverCueState.ReadyToPullNow;
                }
                else
                {
                    nextState = LeverCueState.ArmedWaitingForManiac;
                }
            }
            else if (maniacInTrap != null && maniacInTrap.Type == MonsterType.Maniac && maniacInTrap.Health > 0)
            {
                // Non-scenario direct test/debug setup with Maniac already under chandelier
                nextState = LeverCueState.ReadyToPullNow;
            }
            else if (IsGhostHauntActive())
            {
                // During Ghost Haunt, the Maniac chandelier lever has no objective role; keep cue hidden so it never misleads combat
                nextState = LeverCueState.Hidden;
            }
            else if (playerNear)
            {
                nextState = LeverCueState.IdleExploration;
            }
            else
            {
                nextState = LeverCueState.Hidden;
            }

            CurrentLeverCueState = nextState;
            ApplyLeverCueVisual(nextState, Application.isPlaying ? Time.time : 0f);
        }

        private void ApplyLeverCueVisual(LeverCueState state, float time)
        {
            bool showBeacon = state == LeverCueState.IdleExploration ||
                              state == LeverCueState.LockedNeedsPin ||
                              state == LeverCueState.ArmedWaitingForManiac ||
                              state == LeverCueState.ReadyToPullNow;

            if (!showBeacon)
            {
                if (leverBeaconObj != null) leverBeaconObj.SetActive(false);
                if (leverGlowHaloObj != null) leverGlowHaloObj.SetActive(false);
                if (leverGlowLight != null) leverGlowLight.enabled = false;
                if (leverRenderer != null && initialLeverColorCached)
                {
                    float a = leverRenderer.color.a;
                    leverRenderer.color = new Color(initialLeverColor.r, initialLeverColor.g, initialLeverColor.b, a);
                }
                return;
            }

            float pulseSpeed;
            Color badgeColor;
            Color highlightColor;
            Color glowColor;
            float baseScale;
            float bobAmp;
            float minLight;
            float maxLight;
            float haloBaseScale;
            float haloMaxAlpha;

            switch (state)
            {
                case LeverCueState.ReadyToPullNow:
                    pulseSpeed = 7.2f;
                    badgeColor = new Color(0.32f, 1.00f, 0.52f, 1.0f);   // Bright emerald green: PULL NOW!
                    highlightColor = new Color(0.45f, 1.00f, 0.58f, 1.0f);
                    glowColor = new Color(0.28f, 1.00f, 0.48f, 1.0f);
                    baseScale = 0.82f;
                    bobAmp = 0.22f;
                    minLight = 1.25f;
                    maxLight = 2.25f;
                    haloBaseScale = 1.85f;
                    haloMaxAlpha = 0.72f;
                    break;

                case LeverCueState.ArmedWaitingForManiac:
                    pulseSpeed = 4.4f;
                    badgeColor = new Color(1.00f, 0.88f, 0.34f, 1.0f);   // Warm golden yellow: Armed!
                    highlightColor = new Color(1.00f, 0.86f, 0.42f, 1.0f);
                    glowColor = new Color(1.00f, 0.80f, 0.26f, 1.0f);
                    baseScale = 0.70f;
                    bobAmp = 0.16f;
                    minLight = 0.85f;
                    maxLight = 1.45f;
                    haloBaseScale = 1.50f;
                    haloMaxAlpha = 0.55f;
                    break;

                case LeverCueState.LockedNeedsPin:
                    pulseSpeed = 3.4f;
                    badgeColor = new Color(1.00f, 0.48f, 0.28f, 0.96f);  // Amber-red warning: Needs Pin!
                    highlightColor = new Color(1.00f, 0.52f, 0.35f, 1.0f);
                    glowColor = new Color(1.00f, 0.38f, 0.20f, 1.0f);
                    baseScale = 0.66f;
                    bobAmp = 0.12f;
                    minLight = 0.65f;
                    maxLight = 1.15f;
                    haloBaseScale = 1.40f;
                    haloMaxAlpha = 0.52f;
                    break;

                default: // IdleExploration (player nearby)
                    pulseSpeed = 3.0f;
                    badgeColor = new Color(0.95f, 0.88f, 0.68f, 0.88f);  // Subtle parchment-amber [E]
                    highlightColor = new Color(1.00f, 0.92f, 0.68f, 1.0f);
                    glowColor = new Color(1.00f, 0.82f, 0.46f, 1.0f);
                    baseScale = 0.62f;
                    bobAmp = 0.10f;
                    minLight = 0.45f;
                    maxLight = 0.85f;
                    haloBaseScale = 1.25f;
                    haloMaxAlpha = 0.38f;
                    break;
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(time * pulseSpeed);

            if (leverBeaconObj != null)
            {
                leverBeaconObj.SetActive(true);
                leverBeaconObj.transform.localPosition = new Vector3(0f, 0.92f + pulse * bobAmp, 0f);
                float sc = baseScale * Mathf.Lerp(0.94f, 1.12f, pulse);
                leverBeaconObj.transform.localScale = new Vector3(sc, sc, 1f);
                if (leverBeaconRenderer != null)
                {
                    Color c = badgeColor;
                    c.a = Mathf.Lerp(badgeColor.a * 0.78f, 1.0f, pulse);
                    leverBeaconRenderer.color = c;
                }
            }

            if (leverGlowHaloObj != null)
            {
                leverGlowHaloObj.SetActive(true);
                float haloScale = haloBaseScale * Mathf.Lerp(0.88f, 1.18f, pulse);
                leverGlowHaloObj.transform.localScale = new Vector3(haloScale, haloScale, 1f);
                if (leverGlowHaloRenderer != null)
                {
                    Color hc = glowColor;
                    hc.a = Mathf.Lerp(haloMaxAlpha * 0.45f, haloMaxAlpha, pulse);
                    leverGlowHaloRenderer.color = hc;
                }
            }

            if (leverGlowLight != null)
            {
                leverGlowLight.enabled = true;
                leverGlowLight.color = glowColor;
                leverGlowLight.intensity = Mathf.Lerp(minLight, maxLight, pulse);
            }

            if (leverRenderer != null && initialLeverColorCached)
            {
                float tintStrength = state == LeverCueState.ReadyToPullNow ? 0.72f : 0.48f;
                Color blended = Color.Lerp(initialLeverColor, highlightColor, pulse * tintStrength);
                blended.a = leverRenderer.color.a;
                leverRenderer.color = blended;
            }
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

        private bool TryTriggerTrap(PlayerRoomTracker player, MonsterStats targetManiac, bool immediateImpact) // Hàm thử kích hoạt bẫy đèn chùm Hầm Rượu hạ Boss Maniac nếu đủ điều kiện
        {
            if (trapTriggered) // Kiểm tra xem bẫy đèn chùm đã từng bị sập trước đó hay chưa
                return false; // Trả về false vì bẫy chỉ kích hoạt được duy nhất một lần trong ván

            if (GameManager.Instance != null && // Kiểm tra GameManager tồn tại và ván đấu đã bước sang trạng thái kết thúc
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver || // bao gồm trường hợp ván đấu đang ở pha GameOver (người chơi thua)
                 GameManager.Instance.CurrentPhase == GamePhase.Victory)) // hoặc trường hợp ván đấu đã đạt pha Victory (người chơi chiến thắng)
            {
                return false; // Không kích hoạt bẫy nữa vì màn chơi đã ngã ngũ
            }

            ResolveRoomReference(); // Tự tìm và gắn tham chiếu tới phòng Wine Cellar nếu đang bị thiếu

            if (HasSpatialSetup) // Kiểm tra bẫy đã có vùng va chạm và bố trí không gian vật lý chưa
            {
                Physics2D.SyncTransforms();
                player = FindPlayerAtLever(player);
            }
            else if (player == null)
            {
                player = FindAnyObjectByType<PlayerRoomTracker>();
            }

            if (player == null || !IsRoomWineCellar(player.CurrentRoom))
                return false;

            PlayerStats playerStats = player.GetComponent<PlayerStats>();
            if (playerStats != null && playerStats.IsDead)
            {
                return false;
            }

            // 0. If an uncollected ItemPickup in Wine Cellar is in pickup range and strictly closer than the lever
            //    (e.g. a dropped item near center-right), let ItemPickup handle [E] when the trap is not ready to crush Maniac right now.
            if (HasSpatialSetup && !CanTriggerTrapNow(player, targetManiac) && IsCloserActivePickupBlockingLever(player))
            {
                return false;
            }

            // 1. Check Trap Locking Pin FIRST during Maniac Haunt so pressing [E] at the lever
            //    ALWAYS gives immediate feedback even before Maniac steps under the chandelier!
            if (!HasRequiredTrapPin())
            {
                if (Application.isPlaying) LastInteractedFrame = Time.frameCount;
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Trap_LeverLocked);
                string pinRoomVn = ScenarioManager.Instance != null ? ScenarioManager.Instance.ManiacTrapPinRoomNameVn : "Kho Vũ Khí / Nhà Bếp";
                string pinWarn = $"Cần gạt bị kẹt! Hãy tìm Chốt Khóa Mồi Bẫy đang nhấp nháy tại phòng {pinRoomVn} trước!";
                LastInteractionFeedback = pinWarn;
                Debug.LogWarning($"[WineCellarTrap] {pinWarn}");
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowLoreToast("THIẾU CHỐT KHÓA MỒI BẪY", pinWarn, 4.2f);
                }
                return false;
            }

            // 2. Check if Maniac is inside the chandelier drop zone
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
                if (IsManiacHauntActive())
                {
                    if (Application.isPlaying) LastInteractedFrame = Time.frameCount;
                    string waitMsg = "Cần gạt đã lắp chốt! Hãy nhử Kẻ Sát Nhân vào giữa Hầm Rượu (ngay dưới Đèn Chùm Sắt) rồi nhấn [E] kéo cần gạt!";
                    LastInteractionFeedback = waitMsg;
                    Debug.Log($"[WineCellarTrap] {waitMsg}");
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.ShowLoreToast("CHƯA CÓ MỤC TIÊU DƯỚI ĐÈN CHÙM", waitMsg, 4.0f);
                    }
                }
                else if (HasSpatialSetup && !IsGhostHauntActive() && !HasEngageableNonManiacInRoom(player.CurrentRoom) &&
                         !IsCloserActiveRoomEventBlockingExplorationHint(player))
                {
                    if (Application.isPlaying) LastInteractedFrame = Time.frameCount;
                    string exploreMsg = "Cơ quan thả chiếc đèn chùm sắt khổng lồ giữa Hầm Rượu. Dùng để tiêu diệt Kẻ Sát Nhân khi Ác Mộng bắt đầu!";
                    LastInteractionFeedback = exploreMsg;
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.ShowLoreToast("CẦN GẠT ĐÈN CHÙM SẮT", exploreMsg, 3.8f);
                    }
                }
                return false;
            }

            // 3. Check requirements: Might >= 2 OR has gun (to cut or shoot the cable)
            bool hasMight = playerStats != null && playerStats.Might >= 2;
            InventoryManager inv = InventoryManager.Instance != null
                ? InventoryManager.Instance
                : FindAnyObjectByType<InventoryManager>();
            bool hasGun = inv != null && inv.HasGun;

            if (!hasMight && !hasGun)
            {
                if (Application.isPlaying) LastInteractedFrame = Time.frameCount;
                string weakMsg = "Bạn cần ít nhất 2 Sức Mạnh hoặc Súng để kéo đứt dây xích đèn chùm sắt!";
                LastInteractionFeedback = weakMsg;
                Debug.LogWarning("[WineCellarTrap] You lack the strength (Might < 2) and have no gun to sever the heavy chandelier cable!");
                if (UIManager.Instance != null)
                {
                    UIManager.Instance.ShowLoreToast("KHÔNG ĐỦ LỰC KÉO CẦN GẠT", weakMsg, 4.0f);
                }
                return false;
            }

            ResolveVisualReferences();
            if (!initialStateCached)
            {
                CacheInitialVisualState();
            }

            // Trigger Chandelier Trap!
            if (Application.isPlaying) LastInteractedFrame = Time.frameCount;
            trapTriggered = true;
            LastInteractionFeedback = trapSuccessMessage;
            RefreshLeverCueVisual(player, maniac);
            HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Trap_LeverPull);
            if (!immediateImpact)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Chandelier_Fall);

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

        private bool IsCloserActiveRoomEventBlockingExplorationHint(PlayerRoomTracker player)
        {
            if (player == null || RoomEventManager.Instance == null)
                return false;

            RoomPiece piece = parentRoomPiece != null ? parentRoomPiece : GetComponentInParent<RoomPiece>();
            if (piece == null)
                return false;

            RoomEventInteractable evt = piece.GetComponentInChildren<RoomEventInteractable>(true);
            if (evt == null || !evt.IsBlinkingActive)
                return false;

            float distToEvt = Vector2.Distance(player.transform.position, evt.transform.position);
            float distToLever = Vector2.Distance(player.transform.position, GetLeverWorldPosition());
            return distToEvt <= evt.InteractRadius && distToEvt < distToLever;
        }

        private bool IsCloserActivePickupBlockingLever(PlayerRoomTracker player)
        {
            if (player == null)
                return false;

            float distToLever = Vector2.Distance(player.transform.position, GetLeverWorldPosition());
            ItemPickup[] pickups = FindObjectsByType<ItemPickup>(FindObjectsInactive.Exclude);
            for (int i = 0; i < pickups.Length; i++)
            {
                ItemPickup p = pickups[i];
                if (p != null && p.IsPlayerInPickupRange(player))
                {
                    float distToItem = Vector2.Distance(player.transform.position, p.transform.position);
                    if (distToItem < distToLever)
                        return true;
                }
            }

            TrapLockingPinPickup[] pins = FindObjectsByType<TrapLockingPinPickup>(FindObjectsInactive.Exclude);
            for (int i = 0; i < pins.Length; i++)
            {
                TrapLockingPinPickup pin = pins[i];
                if (pin != null && pin.IsPlayerInPickupRange(player))
                {
                    float distToPin = Vector2.Distance(player.transform.position, pin.transform.position);
                    if (distToPin < distToLever)
                        return true;
                }
            }

            return false;
        }

        private static bool HasEngageableNonManiacInRoom(RoomZone room)
        {
            if (room == null)
                return false;

            bool hasGun = InventoryManager.Instance != null && InventoryManager.Instance.HasGun;
            MonsterStats[] monsters = FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude);
            for (int i = 0; i < monsters.Length; i++)
            {
                MonsterStats m = monsters[i];
                if (m != null && m.Health > 0 && m.CurrentRoom == room && m.Type != MonsterType.Maniac &&
                    (m.Type == MonsterType.Ghost || hasGun))
                {
                    return true;
                }
            }
            return false;
        }

        private void ReadZone(BoxCollider2D zone)
        {
            zoneHits.Clear();
            if (zone == null || !zone.isActiveAndEnabled)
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
                    IsRoomWineCellar(candidate.CurrentRoom))
                {
                    return candidate;
                }
            }

            // Proximity fallback around the lever visual/zone so standing right beside the wall lever
            // reliably registers even if the player's collider is slightly outside the 2x2 BoxCollider2D.
            PlayerRoomTracker fallback = requiredPlayer != null ? requiredPlayer : FindAnyObjectByType<PlayerRoomTracker>();
            if (fallback != null && fallback.isActiveAndEnabled && IsRoomWineCellar(fallback.CurrentRoom))
            {
                float dist = Vector2.Distance(fallback.transform.position, GetLeverWorldPosition());
                if (dist <= leverInteractRadius)
                {
                    return fallback;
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

            // Proximity fallback around the chandelier drop zone so Maniac standing at room center
            // under the chandelier always registers even if Physics2D overlap misses or collider is inactive.
            Vector3 dropCenter = GetTrapDropWorldPosition();
            if (requiredTarget != null)
            {
                if (requiredTarget.Type == MonsterType.Maniac && requiredTarget.Health > 0 &&
                    IsRoomWineCellar(requiredTarget.CurrentRoom) &&
                    Vector2.Distance(requiredTarget.transform.position, dropCenter) <= maniacDropFallbackRadius)
                {
                    return requiredTarget;
                }
                return null;
            }

            MonsterStats[] monsters = FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude);
            foreach (MonsterStats m in monsters)
            {
                if (m != null && m.Type == MonsterType.Maniac && m.Health > 0 &&
                    IsRoomWineCellar(m.CurrentRoom) &&
                    Vector2.Distance(m.transform.position, dropCenter) <= maniacDropFallbackRadius)
                {
                    return m;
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
            LastInteractionFeedback = "";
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
            RefreshLeverCueVisual();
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
            HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Chandelier_Crash);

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
                wineCellarRoom = GetComponentInParent<RoomZone>()
                    ?? GetComponentInParent<RoomPiece>()?.GetRoomZone()
                    ?? GetComponent<RoomZone>();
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

