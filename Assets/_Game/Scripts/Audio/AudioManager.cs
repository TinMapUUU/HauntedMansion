using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HauntedMansion.Audio
{
    // Dịch vụ âm thanh gốc dạng DontDestroyOnLoad quản lý pool kênh SFX (có chống spam theo cooldown),
    // hai kênh nhạc nền BGM chuyển mượt (crossfade), âm môi trường, nhịp tim theo khoảng cách Boss và SFX lặp (lắc xúc xắc).
    // KHÔNG đặt làm con của [System_Managers] để khi tải lại scene không làm mất âm thanh hoặc hỏng bài test dọn manager.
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

        // Cho phép gán lại Singleton Instance từ bên ngoài (phục vụ kiểm thử đơn vị).
        public static void SetInstance(AudioManager instance)
        {
            Instance = instance;
        }

        // Đảm bảo luôn tồn tại một AudioManager hợp lệ và đã nạp SoundLibrary; tự tạo mới nếu scene chưa có.
        public static AudioManager EnsureInstance()
        {
            // Nếu đã có Instance sẵn thì nạp thư viện rồi trả về ngay
            if (Instance != null)
            {
                Instance.EnsureLibraryLoaded();
                return Instance;
            }

            // Tìm xem trong scene có sẵn AudioManager nào chưa gắn vào biến tĩnh Instance không
            AudioManager existing = FindAnyObjectByType<AudioManager>();
            if (existing != null)
            {
                Instance = existing;
                // Chỉ đánh dấu DontDestroyOnLoad khi đối tượng nằm ở gốc scene và đang trong Play Mode
                if (existing.transform.parent == null && Application.isPlaying)
                {
                    DontDestroyOnLoad(existing.gameObject);
                }
                existing.EnsureLibraryLoaded();
                return existing;
            }

            // Chưa có đối tượng nào thì khởi tạo GameObject gốc [AudioManager] mới
            GameObject go = new GameObject("[AudioManager]");
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(go);
            }
            // Gắn component AudioManager, đảm bảo thư viện âm thanh được nạp rồi trả về
            AudioManager created = go.AddComponent<AudioManager>();
            created.EnsureLibraryLoaded();
            return created;
        }

        // Thiết lập Singleton, giữ sống xuyên scene, đọc cài đặt và khởi tạo đầy đủ các kênh âm thanh.
        private void Awake()
        {
            // Nếu đã có AudioManager khác đang tồn tại thì hủy bản sao thừa này
            if (Instance != null && Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }

            // Đăng ký chính đối tượng này làm Instance và giữ xuyên suốt khi đổi scene nếu ở root
            Instance = this;
            if (Application.isPlaying && transform.parent == null)
            {
                DontDestroyOnLoad(gameObject);
            }

            // Đọc mức âm lượng đã lưu, nạp SoundLibrary, tạo các kênh AudioSource và áp âm lượng thực tế
            LoadSettings();
            EnsureLibraryLoaded();
            EnsureChannels();
            ApplyChannelVolumes();
        }

        // Dọn tham chiếu Singleton khi chính AudioManager này bị phá hủy.
        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // Gán trực tiếp SoundLibrarySO mới và dựng lại bảng tra cứu nhanh theo SoundId.
        public void SetLibrary(SoundLibrarySO library)
        {
            soundLibrary = library;
            if (soundLibrary != null)
            {
                soundLibrary.RebuildLookup();
            }
        }

        // Đảm bảo thư viện âm thanh được nạp từ Resources nếu chưa gán sẵn và luôn sẵn sàng bảng tra cứu.
        public void EnsureLibraryLoaded()
        {
            // Tự động tải asset mặc định trong thư mục Resources khi tham chiếu soundLibrary còn trống
            if (soundLibrary == null)
            {
                soundLibrary = Resources.Load<SoundLibrarySO>(SoundLibrarySO.DefaultResourcesPath);
            }
            // Cập nhật lại dictionary tra cứu nhanh nếu thư viện đã tồn tại
            if (soundLibrary != null)
            {
                soundLibrary.RebuildLookup();
            }
        }

        public void LoadSettings() // Hàm đọc mức âm lượng và trạng thái tắt tiếng đã lưu từ PlayerPrefs
        {
            masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVolume, 0.85f)); // Đọc âm lượng tổng (mặc định 0.85) và giới hạn an toàn trong khoảng 0 đến 1
            bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefBgmVolume, 0.65f)); // Đọc âm lượng nhạc nền (mặc định 0.65) và ép vào khoảng 0 đến 1
            sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSfxVolume, 0.90f)); // Đọc âm lượng hiệu ứng SFX (mặc định 0.90) và ép vào khoảng 0 đến 1
            isMuted = PlayerPrefs.GetInt(PrefMuted, 0) != 0; // Đọc trạng thái Mute từ số nguyên (0 là có tiếng, khác 0 là tắt tiếng)
        }

        public void SetMasterVolume(float value) // Hàm đặt âm lượng tổng mới, lưu PlayerPrefs và áp dụng lên các kênh âm thanh
        {
            masterVolume = Mathf.Clamp01(value); // Giới hạn giá trị âm lượng tổng mới trong đoạn từ 0 đến 1
            PlayerPrefs.SetFloat(PrefMasterVolume, masterVolume); // Ghi mức âm lượng tổng mới vào bộ nhớ lưu trữ PlayerPrefs
            PlayerPrefs.Save(); // Ép Unity lưu thay đổi PlayerPrefs xuống đĩa ngay lập tức
            ApplyChannelVolumes(); // Tính lại và cập nhật âm lượng thực tế cho cả hai kênh BGM và SFX
            OnSettingsChanged?.Invoke(); // Phát sự kiện báo các thanh trượt UI cài đặt âm thanh đồng bộ lại
        }

        // Cập nhật âm lượng nhạc nền BGM, lưu PlayerPrefs, áp lại kênh phát và báo UI đồng bộ.
        public void SetBgmVolume(float value)
        {
            bgmVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefBgmVolume, bgmVolume);
            PlayerPrefs.Save();
            ApplyChannelVolumes();
            OnSettingsChanged?.Invoke();
        }

        // Cập nhật âm lượng hiệu ứng SFX, lưu PlayerPrefs, áp lại kênh phát và báo UI đồng bộ.
        public void SetSfxVolume(float value)
        {
            sfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefSfxVolume, sfxVolume);
            PlayerPrefs.Save();
            ApplyChannelVolumes();
            OnSettingsChanged?.Invoke();
        }

        // Bật hoặc tắt chế độ im lặng (Mute) toàn game, lưu PlayerPrefs và cập nhật ngay mọi kênh.
        public void SetMuted(bool muted)
        {
            isMuted = muted;
            PlayerPrefs.SetInt(PrefMuted, isMuted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyChannelVolumes();
            OnSettingsChanged?.Invoke();
        }

        // Âm lượng hiệu lực của nhóm BGM (trả về 0 nếu đang tắt tiếng).
        private float EffectiveBgmVolume => isMuted ? 0f : masterVolume * bgmVolume;
        // Âm lượng hiệu lực của nhóm SFX (trả về 0 nếu đang tắt tiếng).
        private float EffectiveSfxVolume => isMuted ? 0f : masterVolume * sfxVolume;

        // Khởi tạo các AudioSource con cho BGM kép, âm môi trường, nhịp tim, SFX lặp và pool SFX nếu chưa tạo.
        private void EnsureChannels()
        {
            // Đã tạo kênh A nghĩa là toàn bộ các kênh khác cũng đã sẵn sàng
            if (bgmSourceA != null)
                return;

            // Tạo các kênh phát chuyên biệt với độ ưu tiên giảm dần theo tầm quan trọng
            bgmSourceA = CreateChannelSource("Channel_BGM_A", loop: true, priority: 32);
            bgmSourceB = CreateChannelSource("Channel_BGM_B", loop: true, priority: 32);
            ambienceSource = CreateChannelSource("Channel_Ambience", loop: true, priority: 48);
            heartbeatSource = CreateChannelSource("Channel_Heartbeat", loop: true, priority: 64);
            loopSfxSource = CreateChannelSource("Channel_LoopSFX", loop: true, priority: 80);

            // Làm sạch và khởi tạo pool gồm SfxPoolSize (12) AudioSource cho hiệu ứng âm thanh một lần
            sfxPool.Clear();
            for (int i = 0; i < SfxPoolSize; i++)
            {
                sfxPool.Add(CreateChannelSource($"Channel_SFX_{i}", loop: false, priority: 128));
            }
        }

        // Tạo một GameObject con mang AudioSource 2D được cấu hình sẵn cờ lặp và độ ưu tiên.
        private AudioSource CreateChannelSource(string childName, bool loop, int priority)
        {
            // Tạo GameObject con gắn trực tiếp dưới AudioManager
            GameObject child = new GameObject(childName);
            child.transform.SetParent(transform, false);
            // Thêm AudioSource và tắt tự phát, ép âm thanh 2D (spatialBlend = 0)
            AudioSource src = child.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = loop;
            src.spatialBlend = 0f;
            src.priority = priority;
            return src;
        }

        // Tính lại và áp dụng âm lượng hiệu lực mới cho tất cả các kênh đang phát (BGM, ambience, nhịp tim, SFX lặp).
        private void ApplyChannelVolumes()
        {
            // Đảm bảo kênh phát và thư viện âm thanh đều đã sẵn sàng
            EnsureChannels();
            EnsureLibraryLoaded();

            // Đọc âm lượng gốc của bản nhạc nền hiện hành nếu có trong thư viện
            float bgmBase = 1f;
            if (soundLibrary != null && currentBgmId != SoundId.None && soundLibrary.TryGetEntry(currentBgmId, out SoundEntry bgmEntry))
            {
                bgmBase = bgmEntry.baseVolume;
            }

            // Chỉ ghi đè trực tiếp kênh BGM đang phát khi không có coroutine crossfade chạy dở
            AudioSource activeBgm = bgmAIsActive ? bgmSourceA : bgmSourceB;
            if (bgmCrossfadeCoroutine == null && activeBgm != null && activeBgm.isPlaying)
            {
                activeBgm.volume = EffectiveBgmVolume * bgmBase;
            }

            // Cập nhật âm lượng cho kênh âm thanh môi trường (chịu tác động bởi âm lượng BGM)
            if (ambienceSource != null && ambienceSource.isPlaying)
            {
                float ambBase = 0.45f;
                if (soundLibrary != null && currentAmbienceId != SoundId.None && soundLibrary.TryGetEntry(currentAmbienceId, out SoundEntry ambEntry))
                {
                    ambBase = ambEntry.baseVolume;
                }
                ambienceSource.volume = EffectiveBgmVolume * ambBase;
            }

            // Cập nhật âm lượng cho kênh nhịp tim theo tỷ lệ khoảng cách Boss hiện tại
            if (heartbeatSource != null && heartbeatSource.isPlaying)
            {
                heartbeatSource.volume = EffectiveSfxVolume * currentHeartbeatScale;
            }

            // Cập nhật âm lượng cho kênh SFX lặp (ví dụ tiếng lắc xúc xắc)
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

        // Phát bản nhạc nền BGM theo mã SoundId, hỗ trợ chuyển mượt (crossfade) giữa hai kênh A và B.
        public void PlayBgm(SoundId id, float fadeDuration = 0.85f)
        {
            EnsureChannels();
            EnsureLibraryLoaded();

            // Truyền None nghĩa là yêu cầu tắt nhạc nền dần dần
            if (id == SoundId.None)
            {
                StopBgm(fadeDuration);
                return;
            }

            // Nếu đúng bản nhạc này đang phát rồi thì giữ nguyên, không khởi động lại từ đầu
            if (currentBgmId == id)
            {
                AudioSource currentActive = bgmAIsActive ? bgmSourceA : bgmSourceB;
                if (currentActive != null && currentActive.isPlaying)
                    return;
            }

            // Bỏ qua nếu không tìm thấy AudioClip tương ứng trong thư viện
            if (soundLibrary == null || !soundLibrary.TryGetEntry(id, out SoundEntry entry) || entry.clip == null)
                return;

            // Lưu mã nhạc nền đang phát mới
            currentBgmId = id;

            // Khi ngoài Play Mode hoặc thời gian fade quá ngắn thì đổi ngay lập tức không chạy coroutine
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

            // Ngắt coroutine chuyển nhạc cũ (nếu còn đang chạy) rồi bắt đầu crossfade sang bản mới
            if (bgmCrossfadeCoroutine != null)
            {
                StopCoroutine(bgmCrossfadeCoroutine);
            }
            bgmCrossfadeCoroutine = StartCoroutine(CrossfadeBgmCoroutine(entry, fadeDuration));
        }

        // Dừng toàn bộ nhạc nền BGM theo kiểu tắt ngay hoặc giảm dần (fade out).
        public void StopBgm(float fadeDuration = 0.5f)
        {
            // Xóa mã nhạc nền hiện hành và hủy coroutine chuyển nhạc dở dang nếu có
            currentBgmId = SoundId.None;
            if (bgmCrossfadeCoroutine != null)
            {
                StopCoroutine(bgmCrossfadeCoroutine);
                bgmCrossfadeCoroutine = null;
            }

            // Dừng tức thì khi không ở Play Mode hoặc thời gian fade quá nhỏ
            if (!Application.isPlaying || fadeDuration <= 0.01f)
            {
                if (bgmSourceA != null) bgmSourceA.Stop();
                if (bgmSourceB != null) bgmSourceB.Stop();
                return;
            }

            // Chạy coroutine giảm dần âm lượng của cả hai kênh BGM về 0
            bgmCrossfadeCoroutine = StartCoroutine(FadeOutAllBgmCoroutine(fadeDuration));
        }

        private IEnumerator CrossfadeBgmCoroutine(SoundEntry targetEntry, float duration) // Coroutine chuyển mượt hai bản nhạc nền bằng cách giảm dần cũ và tăng dần mới.
        {
            AudioSource outgoing = bgmAIsActive ? bgmSourceA : bgmSourceB; // Chọn kênh AudioSource đang phát hiện tại làm nguồn nhạc chuẩn bị nhỏ dần.
            AudioSource incoming = bgmAIsActive ? bgmSourceB : bgmSourceA; // Chọn kênh AudioSource còn lại làm nguồn phát bản nhạc nền mới.
            bgmAIsActive = !bgmAIsActive; // Đảo cờ theo dõi để lần chuyển tiếp theo dùng đúng kênh đang hoạt động.

            float outgoingStartVol = outgoing.isPlaying ? outgoing.volume : 0f; // Lưu mức âm lượng ban đầu của kênh cũ để làm điểm xuất phát khi fade out.

            incoming.clip = targetEntry.clip; // Gán file âm thanh (AudioClip) của bản nhạc mới vào kênh phát vào.
            incoming.loop = true; // Bật chế độ lặp vô hạn vì đây là nhạc nền BGM.
            incoming.volume = 0f; // Khởi tạo âm lượng kênh mới từ 0 để bắt đầu tăng dần mượt mà.
            incoming.Play(); // Bắt đầu phát bản nhạc mới song song với bản cũ.

            float elapsed = 0f; // Khởi tạo bộ đếm thời gian đã trôi qua trong quá trình chuyển nhạc.
            while (elapsed < duration) // Lặp theo từng frame cho tới khi hết khoảng thời gian chuyển mượt duration.
            {
                // Cộng dồn thời gian thực (không bị ảnh hưởng khi pause / timeScale = 0)
                elapsed += Time.unscaledDeltaTime;
                // Chuẩn hóa tiến độ chuyển nhạc trong đoạn 0..1
                float t = Mathf.Clamp01(elapsed / duration);
                // Tính âm lượng đích hiện tại để vẫn phản ánh ngay nếu người chơi đổi thanh trượt trong lúc fade
                float targetMax = EffectiveBgmVolume * targetEntry.baseVolume;
                // Nội suy tăng dần âm lượng cho bản nhạc mới
                incoming.volume = Mathf.Lerp(0f, targetMax, t);
                // Nội suy giảm dần âm lượng cho bản nhạc cũ nếu nó đang phát
                if (outgoing.isPlaying)
                {
                    outgoing.volume = Mathf.Lerp(outgoingStartVol, 0f, t);
                }
                // Đợi sang khung hình kế tiếp
                yield return null;
            }

            // Dừng hẳn kênh cũ, ép âm lượng kênh mới đúng đích và xóa tham chiếu coroutine
            outgoing.Stop();
            outgoing.volume = 0f;
            incoming.volume = EffectiveBgmVolume * targetEntry.baseVolume;
            bgmCrossfadeCoroutine = null;
        }

        // Coroutine giảm dần âm lượng của cả hai kênh BGM về 0 rồi dừng hẳn.
        private IEnumerator FadeOutAllBgmCoroutine(float duration)
        {
            // Lưu lại âm lượng xuất phát của từng kênh nếu đang phát
            float startA = bgmSourceA != null && bgmSourceA.isPlaying ? bgmSourceA.volume : 0f;
            float startB = bgmSourceB != null && bgmSourceB.isPlaying ? bgmSourceB.volume : 0f;
            float elapsed = 0f;
            // Nội suy âm lượng cả hai kênh về 0 theo thời gian thực không bị ảnh hưởng timeScale
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                if (bgmSourceA != null && bgmSourceA.isPlaying) bgmSourceA.volume = Mathf.Lerp(startA, 0f, t);
                if (bgmSourceB != null && bgmSourceB.isPlaying) bgmSourceB.volume = Mathf.Lerp(startB, 0f, t);
                // Nhường khung hình kế tiếp trước khi cập nhật tiếp
                yield return null;
            }
            // Dừng hẳn cả hai kênh phát và giải phóng tham chiếu coroutine
            if (bgmSourceA != null) bgmSourceA.Stop();
            if (bgmSourceB != null) bgmSourceB.Stop();
            bgmCrossfadeCoroutine = null;
        }

        // Phát âm thanh môi trường lặp (ambience) theo mã SoundId.
        public void PlayAmbience(SoundId id)
        {
            EnsureChannels();
            EnsureLibraryLoaded();
            // Nếu truyền None thì dừng âm thanh môi trường hiện tại
            if (id == SoundId.None)
            {
                StopAmbience();
                return;
            }
            // Tránh phát lại từ đầu nếu cùng clip môi trường đang chạy sẵn
            if (currentAmbienceId == id && ambienceSource != null && ambienceSource.isPlaying)
                return;

            // Bỏ qua nếu thư viện chưa có clip hợp lệ cho mã này
            if (soundLibrary == null || !soundLibrary.TryGetEntry(id, out SoundEntry entry) || entry.clip == null)
                return;

            // Gán clip lặp, áp âm lượng theo nhóm BGM rồi phát
            currentAmbienceId = id;
            ambienceSource.clip = entry.clip;
            ambienceSource.loop = true;
            ambienceSource.volume = EffectiveBgmVolume * entry.baseVolume;
            ambienceSource.Play();
        }

        // Tắt âm thanh môi trường lặp hiện tại.
        public void StopAmbience()
        {
            currentAmbienceId = SoundId.None;
            if (ambienceSource != null)
            {
                ambienceSource.Stop();
            }
        }

        public void SetHeartbeatIntensity(int roomDistance) // Hàm điều chỉnh nhịp tim đập nhanh chậm tùy theo khoảng cách tới Boss
        {
            EnsureChannels(); // Đảm bảo các kênh AudioSource phát nhạc, SFX và nhịp tim đã được tạo
            EnsureLibraryLoaded(); // Đảm bảo kho dữ liệu âm thanh SoundLibrary đã được nạp sẵn vào bộ nhớ

            if (roomDistance < 0 || roomDistance > 2) // Kiểm tra xem khoảng cách phòng tới Boss có nằm ngoài phạm vi 0 đến 2
            {
                StopHeartbeat(); // Tắt tiếng nhịp tim nếu Boss ở cách xa quá 2 phòng hoặc không hợp lệ
                return; // Thoát hàm ngay sau khi dừng âm thanh nhịp tim
            }

            SoundId desired = roomDistance <= 1 ? SoundId.Sfx_Heartbeat_Fast : SoundId.Sfx_Heartbeat_Low; // Chọn nhịp tim nhanh nếu Boss cách 0–1 phòng, ngược lại chọn nhịp tim chậm
            float scale = roomDistance == 0 ? 0.95f : (roomDistance == 1 ? 0.72f : 0.42f); // Tính hệ số âm lượng giảm dần từ 0.95 xuống 0.72 và 0.42 theo khoảng cách

            if (soundLibrary == null || !soundLibrary.TryGetEntry(desired, out SoundEntry entry) || entry.clip == null) // Kiểm tra thư viện âm thanh có tìm thấy clip nhịp tim hợp lệ không
                return;

            // Lưu lại tỷ lệ âm lượng tổng hợp để ApplyChannelVolumes giữ đúng khi người chơi chỉnh slider
            currentHeartbeatScale = entry.baseVolume * scale;
            // Nếu đổi loại nhịp tim (nhanh/chậm) hoặc kênh đang tắt thì nạp lại clip và bắt đầu phát lặp
            if (currentHeartbeatId != desired || !heartbeatSource.isPlaying)
            {
                currentHeartbeatId = desired;
                heartbeatSource.clip = entry.clip;
                heartbeatSource.loop = true;
                heartbeatSource.volume = EffectiveSfxVolume * currentHeartbeatScale;
                heartbeatSource.Play();
            }
            // Ngược lại chỉ điều chỉnh âm lượng tức thời mà không làm ngắt nhịp đang đập
            else
            {
                heartbeatSource.volume = EffectiveSfxVolume * currentHeartbeatScale;
            }
        }

        // Dừng tiếng nhịp tim và đặt lại mức cường độ về 0.
        public void StopHeartbeat()
        {
            currentHeartbeatId = SoundId.None;
            currentHeartbeatScale = 0f;
            if (heartbeatSource != null && heartbeatSource.isPlaying)
            {
                heartbeatSource.Stop();
            }
        }

        // Bắt đầu phát một hiệu ứng âm thanh lặp (ví dụ tiếng lắc xúc xắc) trên kênh loopSfxSource.
        public void StartLoopSfx(SoundId id)
        {
            EnsureChannels();
            EnsureLibraryLoaded();
            // Kiểm tra mã hợp lệ và thư viện có sẵn clip tương ứng
            if (id == SoundId.None || soundLibrary == null || !soundLibrary.TryGetEntry(id, out SoundEntry entry) || entry.clip == null)
                return;

            // Không phát đè lại nếu cùng một SFX lặp đang phát sẵn
            if (currentLoopSfxId == id && loopSfxSource.isPlaying)
                return;

            // Gán clip, bật lặp, đặt âm lượng nhóm SFX và phát ngay
            currentLoopSfxId = id;
            loopSfxSource.clip = entry.clip;
            loopSfxSource.loop = true;
            loopSfxSource.volume = EffectiveSfxVolume * entry.baseVolume;
            loopSfxSource.Play();
        }

        // Dừng hiệu ứng âm thanh lặp đang phát trên kênh loopSfxSource.
        public void StopLoopSfx()
        {
            currentLoopSfxId = SoundId.None;
            if (loopSfxSource != null && loopSfxSource.isPlaying)
            {
                loopSfxSource.Stop();
            }
        }

        public bool PlaySfx(SoundId id, float volumeScale = 1f, float? pitchOverride = null) // Phát hiệu ứng âm thanh theo mã SoundId với tùy chọn âm lượng và cao độ.
        {
            if (id == SoundId.None) // Kiểm tra xem mã âm thanh truyền vào có phải là giá trị rỗng không.
                return false; // Trả về false ngay vì không có âm thanh nào cần phát.

            EnsureChannels(); // Đảm bảo các kênh AudioSource phát nhạc và hiệu ứng đã được khởi tạo.
            EnsureLibraryLoaded(); // Đảm bảo thư viện dữ liệu âm thanh SoundLibrary đã được nạp vào bộ nhớ.

            if (soundLibrary == null || !soundLibrary.TryGetEntry(id, out SoundEntry entry) || entry.clip == null) // Kiểm tra thư viện âm thanh có tồn tại và có chứa AudioClip hợp lệ không.
                return false; // Trả về false nếu không tìm thấy file âm thanh tương ứng với mã này.

            float now = Time.realtimeSinceStartup; // Lấy thời gian thực tế hiện tại tính bằng giây kể từ lúc mở game.
            float cooldown = Mathf.Max(0f, entry.minCooldownSeconds); // Lấy thời gian giãn cách tối thiểu giữa hai lần phát, không nhỏ hơn 0.
            if (cooldown > 0f && lastPlayedRealtime.TryGetValue(id, out float prevTime)) // Kiểm tra âm thanh này có đặt thời gian chờ và đã từng phát trước đó chưa.
            {
                // Từ chối phát lại nếu chưa đủ thời gian nghỉ cooldown nhằm tránh dội âm thanh
                if (now - prevTime < cooldown)
                {
                    return false;
                }
            }

            // Ghi nhận thời điểm phát mới nhất và cập nhật thông tin thống kê phục vụ kiểm thử
            lastPlayedRealtime[id] = now;
            LastPlayedSfx = id;
            PlayCount++;

            // Tính âm lượng cuối cùng (giới hạn volumeScale trong 0..1.5); nếu quá nhỏ coi như đã xử lý nhưng không phát
            float finalVolume = Mathf.Clamp01(EffectiveSfxVolume * entry.baseVolume * Mathf.Clamp(volumeScale, 0f, 1.5f));
            if (finalVolume <= 0.001f)
                return true;

            // Mượn một kênh SFX rảnh từ pool
            AudioSource src = AcquireSfxVoice();
            if (src == null)
                return false;

            // Chuẩn hóa khoảng cao độ pitch (đảm bảo min <= max và đều lớn hơn 0)
            float pMin = Mathf.Min(entry.pitchMin, entry.pitchMax);
            float pMax = Mathf.Max(entry.pitchMin, entry.pitchMax);
            if (pMin <= 0f) pMin = 1f;
            if (pMax <= 0f) pMax = 1f;

            // Chọn cao độ: dùng pitchOverride nếu có, ngược lại lấy cố định hoặc ngẫu nhiên trong [pMin, pMax]
            src.pitch = pitchOverride.HasValue
                ? Mathf.Clamp(pitchOverride.Value, 0.5f, 2f)
                : (Mathf.Approximately(pMin, pMax) ? pMin : UnityEngine.Random.Range(pMin, pMax));

            // Chỉ gọi PlayOneShot trong Play Mode để tránh cảnh báo hoặc lỗi khi chạy Edit Mode test
            if (Application.isPlaying)
            {
                src.PlayOneShot(entry.clip, finalVolume);
            }
            return true;
        }

        // Lấy một AudioSource rảnh trong pool SFX theo kiểu xoay vòng round-robin (nếu tất cả đều bận thì tái sử dụng kênh kế tiếp).
        private AudioSource AcquireSfxVoice()
        {
            // Trả về null nếu pool chưa được khởi tạo
            if (sfxPool.Count == 0)
                return null;

            // Quét tối đa hết pool bắt đầu từ con trỏ sfxPoolCursor để tìm kênh chưa phát
            for (int i = 0; i < sfxPool.Count; i++)
            {
                int idx = (sfxPoolCursor + i) % sfxPool.Count;
                if (sfxPool[idx] != null && !sfxPool[idx].isPlaying)
                {
                    // Tiến con trỏ sang phần tử kế tiếp cho lần mượn sau rồi trả về kênh rảnh
                    sfxPoolCursor = (idx + 1) % sfxPool.Count;
                    return sfxPool[idx];
                }
            }

            // Toàn bộ kênh đều đang bận thì lấy kênh ở vị trí con trỏ hiện tại và đẩy con trỏ vòng tiếp
            AudioSource fallback = sfxPool[sfxPoolCursor];
            sfxPoolCursor = (sfxPoolCursor + 1) % sfxPool.Count;
            return fallback;
        }

        // Xóa sạch bộ nhớ cooldown và đặt lại bộ đếm thống kê SFX (dùng cho kiểm thử tự động).
        public void ResetCooldownsForTest()
        {
            lastPlayedRealtime.Clear();
            LastPlayedSfx = SoundId.None;
            PlayCount = 0;
        }
    }
}
