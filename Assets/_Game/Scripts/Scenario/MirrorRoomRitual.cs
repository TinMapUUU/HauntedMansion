using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using HauntedMansion.Core;
using HauntedMansion.Items;
using HauntedMansion.Player;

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

        public const int DefaultRequiredItems = 3;
        public bool IsRitualCompleted { get; private set; } = false;
        public int RequiredItemCount => requiredItemCount;
        public bool HasPortalFinaleVisual => portalDoorRenderer != null || portalVortexRenderer != null;

        private Coroutine portalCoroutine;
        private Material runtimePortalParticleMat;
        private Texture2D runtimePortalParticleTex;

        public event System.Action OnRitualTriggered;

        private void Awake()
        {
            ResolveRoom();
            EnsurePortalParticleMaterial();
            ApplyClosedPortalState();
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

            if (ModalInputLock.IsInputBlocked)
                return;

            if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            {
                TryPerformRitual();
            }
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

            InventoryManager targetInv = inventory != null ? inventory : InventoryManager.Instance;
            int count = targetInv != null ? targetInv.ItemCount : 0;

            return count >= requiredItemCount;
        }

        public bool TryPerformRitual(PlayerRoomTracker player = null, InventoryManager inventory = null)
        {
            if (!CanPerformRitual(player, inventory))
                return false;

            IsRitualCompleted = true;
            Debug.Log("[MirrorRoomRitual] Player completed the Mirror Room Ritual with >= 3 items! Ghost Haunt banished!");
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

        public void ResetRitual()
        {
            if (portalCoroutine != null)
            {
                StopCoroutine(portalCoroutine);
                portalCoroutine = null;
            }
            IsRitualCompleted = false;
            ApplyClosedPortalState();
        }
    }
}
