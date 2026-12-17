using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HauntedMansion.Audio
{
    /// <summary>
    /// Root DontDestroyOnLoad audio service managing pooled SFX voices (with cooldown throttling),
    /// dual-deck crossfading BGM, ambience drone, proximity heartbeat, and dice shake loop.
    /// NEVER parent under [System_Managers] so scene restarts do not destroy or break manager cleanup tests.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public const string PrefMasterVolume = "HM_Audio_Master";
        public const string PrefBgmVolume = "HM_Audio_BGM";
        public const string PrefSfxVolume = "HM_Audio_SFX";
        public const string PrefMuted = "HM_Audio_Muted";

        private const int SfxPoolSize = 12;

        public static AudioManager Instance { get; private set; }

        [SerializeField] private SoundLibrarySO soundLibrary;

        private AudioSource bgmSourceA;
        private AudioSource bgmSourceB;
        private bool bgmAIsActive = true;
        private SoundId currentBgmId = SoundId.None;
        private Coroutine bgmCrossfadeCoroutine;

        private AudioSource ambienceSource;
        private SoundId currentAmbienceId = SoundId.None;

        private AudioSource heartbeatSource;
        private SoundId currentHeartbeatId = SoundId.None;
        private float currentHeartbeatScale = 0f;

        private AudioSource loopSfxSource;
        private SoundId currentLoopSfxId = SoundId.None;

        private readonly List<AudioSource> sfxPool = new List<AudioSource>(SfxPoolSize);
        private int sfxPoolCursor = 0;

        private readonly Dictionary<SoundId, float> lastPlayedRealtime = new Dictionary<SoundId, float>();

        private float masterVolume = 0.85f;
        private float bgmVolume = 0.65f;
        private float sfxVolume = 0.90f;
        private bool isMuted = false;

        public event Action OnSettingsChanged;

        public SoundLibrarySO Library => soundLibrary;
        public float MasterVolume => masterVolume;
        public float BgmVolume => bgmVolume;
        public float SfxVolume => sfxVolume;
        public bool IsMuted => isMuted;
        public SoundId CurrentBgmId => currentBgmId;
        public SoundId LastPlayedSfx { get; private set; } = SoundId.None;
        public int PlayCount { get; private set; } = 0;

        public static void SetInstance(AudioManager instance)
        {
            Instance = instance;
        }

        public static AudioManager EnsureInstance()
        {
            if (Instance != null)
            {
                Instance.EnsureLibraryLoaded();
                return Instance;
            }

            AudioManager existing = FindAnyObjectByType<AudioManager>();
            if (existing != null)
            {
                Instance = existing;
                if (existing.transform.parent == null && Application.isPlaying)
                {
                    DontDestroyOnLoad(existing.gameObject);
                }
                existing.EnsureLibraryLoaded();
                return existing;
            }

            GameObject go = new GameObject("[AudioManager]");
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(go);
            }
            AudioManager created = go.AddComponent<AudioManager>();
            created.EnsureLibraryLoaded();
            return created;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }

            Instance = this;
            if (Application.isPlaying && transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }

            LoadSettings();
            EnsureLibraryLoaded();
            EnsureChannels();
            ApplyChannelVolumes();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SetLibrary(SoundLibrarySO library)
        {
            soundLibrary = library;
            if (soundLibrary != null)
            {
                soundLibrary.RebuildLookup();
            }
        }

        public void EnsureLibraryLoaded()
        {
            if (soundLibrary == null)
            {
                soundLibrary = Resources.Load<SoundLibrarySO>(SoundLibrarySO.DefaultResourcesPath);
            }
            if (soundLibrary != null)
            {
                soundLibrary.RebuildLookup();
            }
        }

        public void LoadSettings()
        {
            masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVolume, 0.85f));
            bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefBgmVolume, 0.65f));
            sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfxVolume, 0.90f));
            isMuted = PlayerPrefs.GetInt(PrefMuted, 0) != 0;
        }

        public void SetMasterVolume(float value)
        {
            masterVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefMasterVolume, masterVolume);
            PlayerPrefs.Save();
            ApplyChannelVolumes();
            OnSettingsChanged?.Invoke();
        }

        public void SetBgmVolume(float value)
        {
            bgmVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefBgmVolume, bgmVolume);
            PlayerPrefs.Save();
            ApplyChannelVolumes();
            OnSettingsChanged?.Invoke();
        }

        public void SetSfxVolume(float value)
        {
            sfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefSfxVolume, sfxVolume);
            PlayerPrefs.Save();
            ApplyChannelVolumes();
            OnSettingsChanged?.Invoke();
        }

        public void SetMuted(bool muted)
        {
            isMuted = muted;
            PlayerPrefs.SetInt(PrefMuted, isMuted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyChannelVolumes();
            OnSettingsChanged?.Invoke();
        }

        private float EffectiveBgmVolume => isMuted ? 0f : masterVolume * bgmVolume;
        private float EffectiveSfxVolume => isMuted ? 0f : masterVolume * sfxVolume;

        private void EnsureChannels()
        {
            if (bgmSourceA != null)
                return;

            bgmSourceA = CreateChannelSource("Channel_BGM_A", loop: true, priority: 32);
            bgmSourceB = CreateChannelSource("Channel_BGM_B", loop: true, priority: 32);
            ambienceSource = CreateChannelSource("Channel_Ambience", loop: true, priority: 48);
            heartbeatSource = CreateChannelSource("Channel_Heartbeat", loop: true, priority: 64);
            loopSfxSource = CreateChannelSource("Channel_LoopSFX", loop: true, priority: 80);

            sfxPool.Clear();
            for (int i = 0; i < SfxPoolSize; i++)
            {
                sfxPool.Add(CreateChannelSource($"Channel_SFX_{i}", loop: false, priority: 128));
            }
        }

        private AudioSource CreateChannelSource(string childName, bool loop, int priority)
        {
            GameObject child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            AudioSource src = child.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            src.priority = priority;
            return src;
        }

        private void ApplyChannelVolumes()
        {
            EnsureChannels();
            EnsureLibraryLoaded();

            float bgmBase = 1f;
            if (soundLibrary != null && currentBgmId != SoundId.None && soundLibrary.TryGetEntry(currentBgmId, out SoundEntry bgmEntry))
            {
                bgmBase = bgmEntry.baseVolume;
            }

            AudioSource activeBgm = bgmAIsActive ? bgmSourceA : bgmSourceB;
            if (bgmCrossfadeCoroutine == null && activeBgm != null && activeBgm.isPlaying)
            {
                activeBgm.volume = EffectiveBgmVolume * bgmBase;
            }

            if (ambienceSource != null && ambienceSource.isPlaying)
            {
                float ambBase = 0.45f;
                if (soundLibrary != null && currentAmbienceId != SoundId.None && soundLibrary.TryGetEntry(currentAmbienceId, out SoundEntry ambEntry))
                {
                    ambBase = ambEntry.baseVolume;
                }
                ambienceSource.volume = EffectiveBgmVolume * ambBase;
            }

            if (heartbeatSource != null && heartbeatSource.isPlaying)
            {
                heartbeatSource.volume = EffectiveSfxVolume * currentHeartbeatScale;
            }

            if (loopSfxSource != null && loopSfxSource.isPlaying)
            {
                float loopBase = 0.85f;
                if (soundLibrary != null && currentLoopSfxId != SoundId.None && soundLibrary.TryGetEntry(currentLoopSfxId, out SoundEntry loopEntry))
                {
                    loopBase = loopEntry.baseVolume;
                }
                loopSfxSource.volume = EffectiveSfxVolume * loopBase;
            }
        }

        public void PlayBgm(SoundId id, float fadeDuration = 0.85f)
        {
            EnsureChannels();
            EnsureLibraryLoaded();

            if (id == SoundId.None)
            {
                StopBgm(fadeDuration);
                return;
            }

            if (currentBgmId == id)
            {
                AudioSource currentActive = bgmAIsActive ? bgmSourceA : bgmSourceB;
                if (currentActive != null && currentActive.isPlaying)
                    return;
            }

            if (soundLibrary == null || !soundLibrary.TryGetEntry(id, out SoundEntry entry) || entry.clip == null)
                return;

            currentBgmId = id;

            if (!Application.isPlaying || fadeDuration <= 0.01f)
            {
                AudioSource active = bgmAIsActive ? bgmSourceA : bgmSourceB;
                AudioSource other = bgmAIsActive ? bgmSourceB : bgmSourceA;
                other.Stop();
                active.clip = entry.clip;
                active.volume = EffectiveBgmVolume * entry.baseVolume;
                active.loop = true;
                active.Play();
                return;
            }

            if (bgmCrossfadeCoroutine != null)
            {
                StopCoroutine(bgmCrossfadeCoroutine);
            }
            bgmCrossfadeCoroutine = StartCoroutine(CrossfadeBgmCoroutine(entry, fadeDuration));
        }

        public void StopBgm(float fadeDuration = 0.5f)
        {
            currentBgmId = SoundId.None;
            if (bgmCrossfadeCoroutine != null)
            {
                StopCoroutine(bgmCrossfadeCoroutine);
                bgmCrossfadeCoroutine = null;
            }

            if (!Application.isPlaying || fadeDuration <= 0.01f)
            {
                if (bgmSourceA != null) bgmSourceA.Stop();
                if (bgmSourceB != null) bgmSourceB.Stop();
                return;
            }

            bgmCrossfadeCoroutine = StartCoroutine(FadeOutAllBgmCoroutine(fadeDuration));
        }

        private IEnumerator CrossfadeBgmCoroutine(SoundEntry targetEntry, float duration)
        {
            AudioSource outgoing = bgmAIsActive ? bgmSourceA : bgmSourceB;
            AudioSource incoming = bgmAIsActive ? bgmSourceB : bgmSourceA;
            bgmAIsActive = !bgmAIsActive;

            float outgoingStartVol = outgoing.isPlaying ? outgoing.volume : 0f;

            incoming.clip = targetEntry.clip;
            incoming.loop = true;
            incoming.volume = 0f;
            incoming.Play();

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float targetMax = EffectiveBgmVolume * targetEntry.baseVolume;
                incoming.volume = Mathf.Lerp(0f, targetMax, t);
                if (outgoing.isPlaying)
                {
                    outgoing.volume = Mathf.Lerp(outgoingStartVol, 0f, t);
                }
                yield return null;
            }

            outgoing.Stop();
            outgoing.volume = 0f;
            incoming.volume = EffectiveBgmVolume * targetEntry.baseVolume;
            bgmCrossfadeCoroutine = null;
        }

        private IEnumerator FadeOutAllBgmCoroutine(float duration)
        {
            float startA = bgmSourceA != null && bgmSourceA.isPlaying ? bgmSourceA.volume : 0f;
            float startB = bgmSourceB != null && bgmSourceB.isPlaying ? bgmSourceB.volume : 0f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (bgmSourceA != null && bgmSourceA.isPlaying) bgmSourceA.volume = Mathf.Lerp(startA, 0f, t);
                if (bgmSourceB != null && bgmSourceB.isPlaying) bgmSourceB.volume = Mathf.Lerp(startB, 0f, t);
                yield return null;
            }
            if (bgmSourceA != null) bgmSourceA.Stop();
            if (bgmSourceB != null) bgmSourceB.Stop();
            bgmCrossfadeCoroutine = null;
        }

        public void PlayAmbience(SoundId id)
        {
            EnsureChannels();
            EnsureLibraryLoaded();
            if (id == SoundId.None)
            {
                StopAmbience();
                return;
            }
            if (currentAmbienceId == id && ambienceSource != null && ambienceSource.isPlaying)
                return;

            if (soundLibrary == null || !soundLibrary.TryGetEntry(id, out SoundEntry entry) || entry.clip == null)
                return;

            currentAmbienceId = id;
            ambienceSource.clip = entry.clip;
            ambienceSource.loop = true;
            ambienceSource.volume = EffectiveBgmVolume * entry.baseVolume;
            ambienceSource.Play();
        }

        public void StopAmbience()
        {
            currentAmbienceId = SoundId.None;
            if (ambienceSource != null)
            {
                ambienceSource.Stop();
            }
        }

        public void SetHeartbeatIntensity(int roomDistance)
        {
            EnsureChannels();
            EnsureLibraryLoaded();

            if (roomDistance < 0 || roomDistance > 2)
            {
                StopHeartbeat();
                return;
            }

            SoundId desired = roomDistance <= 1 ? SoundId.Sfx_Heartbeat_Fast : SoundId.Sfx_Heartbeat_Low;
            float scale = roomDistance == 0 ? 0.95f : (roomDistance == 1 ? 0.72f : 0.42f);

            if (soundLibrary == null || !soundLibrary.TryGetEntry(desired, out SoundEntry entry) || entry.clip == null)
                return;

            currentHeartbeatScale = entry.baseVolume * scale;
            if (currentHeartbeatId != desired || !heartbeatSource.isPlaying)
            {
                currentHeartbeatId = desired;
                heartbeatSource.clip = entry.clip;
                heartbeatSource.loop = true;
                heartbeatSource.volume = EffectiveSfxVolume * currentHeartbeatScale;
                heartbeatSource.Play();
            }
            else
            {
                heartbeatSource.volume = EffectiveSfxVolume * currentHeartbeatScale;
            }
        }

        public void StopHeartbeat()
        {
            currentHeartbeatId = SoundId.None;
            currentHeartbeatScale = 0f;
            if (heartbeatSource != null && heartbeatSource.isPlaying)
            {
                heartbeatSource.Stop();
            }
        }

        public void StartLoopSfx(SoundId id)
        {
            EnsureChannels();
            EnsureLibraryLoaded();
            if (id == SoundId.None || soundLibrary == null || !soundLibrary.TryGetEntry(id, out SoundEntry entry) || entry.clip == null)
                return;

            if (currentLoopSfxId == id && loopSfxSource.isPlaying)
                return;

            currentLoopSfxId = id;
            loopSfxSource.clip = entry.clip;
            loopSfxSource.loop = true;
            loopSfxSource.volume = EffectiveSfxVolume * entry.baseVolume;
            loopSfxSource.Play();
        }

        public void StopLoopSfx()
        {
            currentLoopSfxId = SoundId.None;
            if (loopSfxSource != null && loopSfxSource.isPlaying)
            {
                loopSfxSource.Stop();
            }
        }

        public bool PlaySfx(SoundId id, float volumeScale = 1f, float? pitchOverride = null)
        {
            if (id == SoundId.None)
                return false;

            EnsureChannels();
            EnsureLibraryLoaded();

            if (soundLibrary == null || !soundLibrary.TryGetEntry(id, out SoundEntry entry) || entry.clip == null)
                return false;

            float now = Time.realtimeSinceStartup;
            float cooldown = Mathf.Max(0f, entry.minCooldownSeconds);
            if (cooldown > 0f && lastPlayedRealtime.TryGetValue(id, out float prevTime))
            {
                if (now - prevTime < cooldown)
                {
                    return false;
                }
            }

            lastPlayedRealtime[id] = now;
            LastPlayedSfx = id;
            PlayCount++;

            float finalVolume = Mathf.Clamp01(EffectiveSfxVolume * entry.baseVolume * Mathf.Clamp(volumeScale, 0f, 1.5f));
            if (finalVolume <= 0.001f)
                return true;

            AudioSource src = AcquireSfxVoice();
            if (src == null)
                return false;

            float pMin = Mathf.Min(entry.pitchMin, entry.pitchMax);
            float pMax = Mathf.Max(entry.pitchMin, entry.pitchMax);
            if (pMin <= 0f) pMin = 1f;
            if (pMax <= 0f) pMax = 1f;

            src.pitch = pitchOverride.HasValue
                ? Mathf.Clamp(pitchOverride.Value, 0.5f, 2f)
                : (Mathf.Approximately(pMin, pMax) ? pMin : UnityEngine.Random.Range(pMin, pMax));

            if (Application.isPlaying)
            {
                src.PlayOneShot(entry.clip, finalVolume);
            }
            return true;
        }

        private AudioSource AcquireSfxVoice()
        {
            if (sfxPool.Count == 0)
                return null;

            for (int i = 0; i < sfxPool.Count; i++)
            {
                int idx = (sfxPoolCursor + i) % sfxPool.Count;
                if (sfxPool[idx] != null && !sfxPool[idx].isPlaying)
                {
                    sfxPoolCursor = (idx + 1) % sfxPool.Count;
                    return sfxPool[idx];
                }
            }

            AudioSource fallback = sfxPool[sfxPoolCursor];
            sfxPoolCursor = (sfxPoolCursor + 1) % sfxPool.Count;
            return fallback;
        }

        public void ResetCooldownsForTest()
        {
            lastPlayedRealtime.Clear();
            LastPlayedSfx = SoundId.None;
            PlayCount = 0;
        }
    }
}
