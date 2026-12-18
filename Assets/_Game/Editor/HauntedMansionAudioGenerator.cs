using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using HauntedMansion.Audio;

namespace HauntedMansion.Editor
{
    // Bộ tổng hợp âm thanh WAV phong cách gothic u tối theo thủ tục (procedural).
    // Lớp này ghi các file .wav PCM 16-bit mono vào Assets/_Game/Audio/
    // và nạp vào Assets/_Game/Resources/Audio/SoundLibrary.asset để game có đủ 5 lớp âm thanh ngay khi mở.
    // Có thể thay thế từng file .wav/.ogg trong các ô của SoundLibrarySO bất kỳ lúc nào mà không cần sửa code.
    public static class HauntedMansionAudioGenerator
    {
        // Tần số lấy mẫu chuẩn (44.1 kHz).
        private const int SampleRate = 44100;
        // Thư mục gốc chứa toàn bộ file âm thanh đã sinh.
        private const string AudioRoot = "Assets/_Game/Audio";
        // Thư mục Resources chứa asset thư viện âm thanh.
        private const string ResourcesAudioDir = "Assets/_Game/Resources/Audio";
        // Đường dẫn asset SoundLibrarySO sẽ được tạo hoặc cập nhật.
        private const string SoundLibraryAssetPath = "Assets/_Game/Resources/Audio/SoundLibrary.asset";

        // Menu Editor: sinh toàn bộ file .wav, cấu hình importer và cập nhật SoundLibrary.asset.
        [MenuItem("Tools/Haunted Mansion/Generate Procedural WAV Audio Library")]
        public static void GenerateAllAudioAssets()
        {
            // Tạo sẵn toàn bộ thư mục đầu ra cho 5 lớp âm thanh và thư mục Resources.
            Directory.CreateDirectory(AudioRoot + "/BGM");
            Directory.CreateDirectory(AudioRoot + "/Ambience");
            Directory.CreateDirectory(AudioRoot + "/SFX/World");
            Directory.CreateDirectory(AudioRoot + "/SFX/Boss");
            Directory.CreateDirectory(AudioRoot + "/SFX/Combat");
            Directory.CreateDirectory(AudioRoot + "/SFX/Events");
            Directory.CreateDirectory(AudioRoot + "/SFX/UI");
            Directory.CreateDirectory(ResourcesAudioDir);

            // Tạo danh sách cấu hình chi tiết cho từng âm thanh cần tổng hợp.
            List<ClipSpec> specs = BuildSpecs();
            // Vòng lặp 1: tổng hợp sóng âm, xử lý lặp/fade, chuẩn hóa biên độ và ghi file WAV ra đĩa.
            for (int i = 0; i < specs.Count; i++)
            {
                ClipSpec spec = specs[i];
                // Gọi hàm tổng hợp DSP tương ứng để tạo mảng mẫu âm thanh thô.
                float[] samples = spec.synth(spec);
                // Nối chéo đầu-cuối nếu clip lặp vô hạn, hoặc giảm dần cuối clip nếu phát một lần.
                ApplyLoopCrossfadeIfNeeded(samples, spec.loop);
                // Chuẩn hóa biên độ đỉnh để các clip có độ lớn đồng đều và không bị rè (clipping).
                NormalizePeak(samples, spec.peak);
                // Ghi mảng mẫu float sang file .wav định dạng PCM 16-bit mono.
                WriteWav16Mono(spec.assetPath, samples, SampleRate);
            }

            // Ép Unity import đồng bộ ngay lập tức để các file .wav vừa ghi sẵn sàng nạp thành AudioClip.
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // Tải SoundLibrarySO hiện có; nếu chưa tồn tại thì tạo mới asset tại đường dẫn quy định.
            SoundLibrarySO library = AssetDatabase.LoadAssetAtPath<SoundLibrarySO>(SoundLibraryAssetPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<SoundLibrarySO>();
                AssetDatabase.CreateAsset(library, SoundLibraryAssetPath);
            }

            // Vòng lặp 2: cấu hình AudioImporter cho từng file .wav rồi đăng ký vào SoundLibrarySO.
            for (int i = 0; i < specs.Count; i++)
            {
                ClipSpec spec = specs[i];
                // Clip dài hơn 3.5 giây dùng chế độ Streaming để tiết kiệm RAM; clip ngắn nạp sẵn vào bộ nhớ.
                ConfigureAudioImporter(spec.assetPath, spec.durationSeconds > 3.5f);
                // Nạp AudioClip sau khi cấu hình import.
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(spec.assetPath);
                // Nếu nạp thất bại thì ghi lỗi ra Console và bỏ qua mục này để tiếp tục các clip còn lại.
                if (clip == null)
                {
                    Debug.LogError($"[HauntedMansionAudioGenerator] Failed to load generated AudioClip: {spec.assetPath}");
                    continue;
                }

                // Thêm mới hoặc cập nhật bản ghi âm thanh (volume, biên độ pitch ngẫu nhiên, cooldown, loop) trong thư viện.
                library.SetOrUpdateEntry(new SoundEntry
                {
                    id = spec.id,
                    clip = clip,
                    baseVolume = spec.baseVolume,
                    pitchMin = spec.pitchMin,
                    pitchMax = spec.pitchMax,
                    minCooldownSeconds = spec.cooldown,
                    loop = spec.loop
                });
            }

            // Đánh dấu asset đã thay đổi, lưu xuống đĩa và làm mới AssetDatabase.
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[HauntedMansionAudioGenerator] Generated {specs.Count} .wav audio assets and updated {SoundLibraryAssetPath}.");
        }

        // Cấu trúc mô tả thông số kỹ thuật và hàm tổng hợp cho một file âm thanh.
        private struct ClipSpec
        {
            public SoundId id;
            public string assetPath;
            public float durationSeconds;
            public float baseVolume;
            public float pitchMin;
            public float pitchMax;
            public float cooldown;
            public bool loop;
            public float peak;
            public Func<ClipSpec, float[]> synth;
        }

        // Hàm tiện ích tạo nhanh một ClipSpec từ các tham số âm thanh và hàm tổng hợp tương ứng.
        private static ClipSpec Make(
            SoundId id, string subFolder, float dur, float vol,
            bool loop, float cooldown, float pitchMin, float pitchMax,
            Func<ClipSpec, float[]> synth, float peak = 0.84f)
        {
            // Ghép đường dẫn file theo thư mục con và tên enum SoundId, rồi trả về struct cấu hình hoàn chỉnh.
            return new ClipSpec
            {
                id = id,
                assetPath = $"{AudioRoot}/{subFolder}/{id}.wav",
                durationSeconds = dur,
                baseVolume = vol,
                pitchMin = pitchMin,
                pitchMax = pitchMax,
                cooldown = cooldown,
                loop = loop,
                peak = peak,
                synth = synth
            };
        }

        // Khai báo toàn bộ danh mục âm thanh cần sinh, chia thành 5 lớp (BGM/Ambience, World, Boss, Combat, Events/UI).
        private static List<ClipSpec> BuildSpecs()
        {
            // Trả về danh sách ClipSpec đầy đủ cho cả trò chơi.
            return new List<ClipSpec>
            {
                // Lớp 1: Nhạc nền (BGM) & Âm thanh môi trường (Ambience)
                Make(SoundId.Bgm_Title, "BGM", 12.0f, 0.55f, true, 0f, 1f, 1f, SynthBgmTitle, 0.72f),
                Make(SoundId.Bgm_Exploration, "BGM", 12.0f, 0.48f, true, 0f, 1f, 1f, SynthBgmExploration, 0.68f),
                Make(SoundId.Bgm_Haunt_Maniac, "BGM", 8.0f, 0.58f, true, 0f, 1f, 1f, SynthBgmHauntManiac, 0.78f),
                Make(SoundId.Bgm_Haunt_Ghost, "BGM", 8.0f, 0.56f, true, 0f, 1f, 1f, SynthBgmHauntGhost, 0.74f),
                Make(SoundId.Amb_MansionWind, "Ambience", 8.0f, 0.34f, true, 0f, 1f, 1f, SynthAmbienceWind, 0.55f),
                Make(SoundId.Sfx_Heartbeat_Low, "SFX/Boss", 1.10f, 0.75f, true, 0f, 1f, 1f, s => SynthHeartbeat(s, false), 0.86f),
                Make(SoundId.Sfx_Heartbeat_Fast, "SFX/Boss", 0.62f, 0.90f, true, 0f, 1f, 1f, s => SynthHeartbeat(s, true), 0.90f),

                // Lớp 2: Thế giới, Cửa, Phòng & Bước chân
                Make(SoundId.Sfx_Footstep_Wood, "SFX/World", 0.14f, 0.45f, false, 0.18f, 0.90f, 1.12f, s => SynthFootstep(s, false)),
                Make(SoundId.Sfx_Footstep_Stone, "SFX/World", 0.14f, 0.48f, false, 0.18f, 0.90f, 1.12f, s => SynthFootstep(s, true)),
                Make(SoundId.Sfx_Door_CreakOpen, "SFX/World", 0.52f, 0.80f, false, 0.08f, 0.94f, 1.06f, SynthDoorCreak),
                Make(SoundId.Sfx_Door_SlamEntry, "SFX/World", 0.55f, 0.90f, false, 0.25f, 0.97f, 1.03f, SynthDoorSlam),
                Make(SoundId.Sfx_Room_Rotate, "SFX/World", 0.14f, 0.65f, false, 0.05f, 0.96f, 1.05f, SynthWoodClick),
                Make(SoundId.Sfx_Room_PlaceThud, "SFX/World", 0.32f, 0.82f, false, 0.08f, 0.95f, 1.04f, SynthRoomPlaceThud),
                Make(SoundId.Sfx_Room_Connect, "SFX/World", 0.24f, 0.72f, false, 0.06f, 0.98f, 1.04f, SynthLatchConnect),
                Make(SoundId.Sfx_Room_Invalid, "SFX/World", 0.24f, 0.72f, false, 0.12f, 0.97f, 1.03f, SynthInvalidBuzz),
                Make(SoundId.Sfx_Wall_Seal, "SFX/World", 0.34f, 0.68f, false, 0.25f, 0.92f, 1.05f, SynthWallSeal),
                Make(SoundId.Sfx_Mansion_Lockdown, "SFX/World", 1.25f, 0.95f, false, 0.40f, 0.98f, 1.02f, SynthMansionLockdown),
                Make(SoundId.Sfx_Room_Discover, "SFX/World", 0.60f, 0.72f, false, 0.20f, 0.98f, 1.02f, SynthRoomDiscover),

                // Lớp 3: Boss & Kịch bản săn đuổi (Haunt)
                Make(SoundId.Sfx_Haunt_Trigger, "SFX/Boss", 1.45f, 0.98f, false, 0.50f, 0.98f, 1.02f, SynthHauntTrigger),
                Make(SoundId.Sfx_Boss_ManiacStep, "SFX/Boss", 0.28f, 0.68f, false, 0.14f, 0.90f, 1.06f, SynthManiacStep),
                Make(SoundId.Sfx_Boss_ManiacRoar, "SFX/Boss", 0.85f, 0.92f, false, 0.20f, 0.95f, 1.05f, SynthManiacRoar),
                Make(SoundId.Sfx_Boss_GhostWhisper, "SFX/Boss", 0.48f, 0.68f, false, 0.15f, 0.94f, 1.08f, SynthGhostWhisper),
                Make(SoundId.Sfx_Boss_GhostSnuff, "SFX/Boss", 0.72f, 0.88f, false, 0.20f, 0.96f, 1.04f, SynthGhostSnuff),
                Make(SoundId.Sfx_Boss_Ambush, "SFX/Boss", 0.70f, 0.92f, false, 0.25f, 0.97f, 1.03f, SynthAmbushSting),
                Make(SoundId.Sfx_Minion_Spawn, "SFX/Boss", 0.52f, 0.75f, false, 0.15f, 0.93f, 1.07f, SynthMinionSpawn),
                Make(SoundId.Sfx_Minion_Sacrifice, "SFX/Boss", 0.68f, 0.88f, false, 0.15f, 0.96f, 1.04f, SynthMinionSacrifice),
                Make(SoundId.Sfx_Trap_LeverLocked, "SFX/Boss", 0.22f, 0.78f, false, 0.15f, 0.95f, 1.05f, SynthMetalClank),
                Make(SoundId.Sfx_Trap_LeverPull, "SFX/Boss", 0.44f, 0.86f, false, 0.15f, 0.97f, 1.03f, SynthLeverPull),
                Make(SoundId.Sfx_Chandelier_Fall, "SFX/Boss", 0.45f, 0.86f, false, 0.15f, 0.98f, 1.02f, SynthChandelierFall),
                Make(SoundId.Sfx_Chandelier_Crash, "SFX/Boss", 1.15f, 0.98f, false, 0.20f, 0.98f, 1.02f, SynthChandelierCrash),
                Make(SoundId.Sfx_Mirror_Fail, "SFX/Boss", 0.42f, 0.78f, false, 0.15f, 0.97f, 1.03f, SynthMirrorFail),
                Make(SoundId.Sfx_Mirror_RitualBanish, "SFX/Boss", 1.35f, 0.96f, false, 0.30f, 0.98f, 1.02f, SynthMirrorRitualBanish),

                // Lớp 4: Chiến đấu & Xúc xắc
                Make(SoundId.Sfx_Dice_ShakeLoop, "SFX/Combat", 0.55f, 0.72f, true, 0f, 0.96f, 1.04f, SynthDiceShakeLoop),
                Make(SoundId.Sfx_Dice_Throw, "SFX/Combat", 0.22f, 0.78f, false, 0.05f, 0.94f, 1.06f, SynthWhoosh),
                Make(SoundId.Sfx_Dice_Bounce, "SFX/Combat", 0.10f, 0.74f, false, 0.04f, 0.88f, 1.14f, SynthDiceBounce),
                Make(SoundId.Sfx_Dice_Win, "SFX/Combat", 0.46f, 0.82f, false, 0.08f, 0.98f, 1.03f, s => SynthChime(s, true)),
                Make(SoundId.Sfx_Dice_Lose, "SFX/Combat", 0.48f, 0.82f, false, 0.08f, 0.96f, 1.02f, s => SynthChime(s, false)),
                Make(SoundId.Sfx_Gun_LockOn, "SFX/Combat", 0.24f, 0.76f, false, 0.08f, 0.96f, 1.04f, SynthRevolverCock),
                Make(SoundId.Sfx_Gun_ShotSalt, "SFX/Combat", 0.42f, 0.92f, false, 0.06f, 0.95f, 1.05f, SynthGunShot),
                Make(SoundId.Sfx_Hit_SaltGhost, "SFX/Combat", 0.48f, 0.88f, false, 0.05f, 0.95f, 1.05f, SynthSaltHitGhost),
                Make(SoundId.Sfx_Hit_RicochetImmune, "SFX/Combat", 0.45f, 0.88f, false, 0.05f, 0.94f, 1.08f, SynthRicochet),
                Make(SoundId.Sfx_Hit_SanityWave, "SFX/Combat", 0.46f, 0.84f, false, 0.05f, 0.96f, 1.04f, SynthSanityWave),
                Make(SoundId.Sfx_Boss_SlashPlayer, "SFX/Combat", 0.38f, 0.92f, false, 0.06f, 0.94f, 1.06f, SynthSlashHit),
                Make(SoundId.Sfx_Boss_SpectralHitPlayer, "SFX/Combat", 0.48f, 0.90f, false, 0.06f, 0.94f, 1.06f, SynthSpectralHit),
                Make(SoundId.Sfx_Player_ArmorBlock, "SFX/Combat", 0.34f, 0.85f, false, 0.06f, 0.95f, 1.06f, SynthArmorClang),
                Make(SoundId.Sfx_Item_DropClatter, "SFX/Combat", 0.32f, 0.78f, false, 0.08f, 0.92f, 1.08f, SynthDropClatter),
                Make(SoundId.Sfx_Knockback_Stun, "SFX/Combat", 0.46f, 0.80f, false, 0.08f, 0.96f, 1.04f, SynthStunDaze),
                Make(SoundId.Sfx_SoulPower_Gain, "SFX/Combat", 0.65f, 0.88f, false, 0.10f, 0.97f, 1.03f, SynthSoulSiphon),

                // Lớp 5: Sự kiện, Cạm bẫy, Vật phẩm & Giao diện (UI)
                Make(SoundId.Sfx_Event_LetterOpen, "SFX/Events", 0.28f, 0.76f, false, 0.08f, 0.95f, 1.05f, SynthParchment),
                Make(SoundId.Sfx_Event_BuffGood, "SFX/Events", 0.58f, 0.84f, false, 0.10f, 0.98f, 1.03f, s => SynthEventSting(s, true)),
                Make(SoundId.Sfx_Event_CurseBad, "SFX/Events", 0.62f, 0.86f, false, 0.10f, 0.96f, 1.03f, s => SynthEventSting(s, false)),
                Make(SoundId.Sfx_Hazard_SpikeTrap, "SFX/Events", 0.44f, 0.88f, false, 0.12f, 0.95f, 1.05f, SynthSpikeTrap),
                Make(SoundId.Sfx_Hazard_ToxicFlower, "SFX/Events", 0.50f, 0.84f, false, 0.12f, 0.95f, 1.05f, SynthToxicBurst),
                Make(SoundId.Sfx_Hazard_RottenFloor, "SFX/Events", 0.45f, 0.86f, false, 0.12f, 0.94f, 1.06f, SynthWoodSnap),
                Make(SoundId.Sfx_Item_ChestOpen, "SFX/Events", 0.42f, 0.82f, false, 0.08f, 0.95f, 1.05f, SynthChestOpen),
                Make(SoundId.Sfx_Item_Pickup, "SFX/Events", 0.34f, 0.80f, false, 0.08f, 0.96f, 1.05f, SynthPickupSparkle),
                Make(SoundId.Sfx_Clue_Found, "SFX/Events", 0.65f, 0.86f, false, 0.15f, 0.98f, 1.02f, SynthClueMystery),
                Make(SoundId.Sfx_Book_Open, "SFX/UI", 0.28f, 0.78f, false, 0.08f, 0.96f, 1.04f, SynthBookOpen),
                Make(SoundId.Sfx_Book_PageTurn, "SFX/UI", 0.18f, 0.72f, false, 0.06f, 0.93f, 1.07f, SynthParchment),
                Make(SoundId.Sfx_Ui_Click, "SFX/UI", 0.09f, 0.70f, false, 0.03f, 0.96f, 1.04f, SynthUiClick),
                Make(SoundId.Sfx_Ui_Hover, "SFX/UI", 0.05f, 0.38f, false, 0.05f, 0.98f, 1.03f, SynthUiHover),
                Make(SoundId.Sfx_Victory_Sting, "SFX/UI", 1.55f, 0.94f, false, 0.40f, 1f, 1f, SynthVictorySting),
                Make(SoundId.Sfx_Dossier_Unseal, "SFX/UI", 0.72f, 0.88f, false, 0.15f, 0.98f, 1.02f, SynthDossierUnseal),
                Make(SoundId.Sfx_GameOver_Sting, "SFX/UI", 1.50f, 0.92f, false, 0.40f, 1f, 1f, SynthGameOverSting),
                Make(SoundId.Sfx_Setpoint_Rewind, "SFX/UI", 0.78f, 0.86f, false, 0.20f, 1f, 1f, SynthSetpointRewind),
            };
        }

        // -------------------- Các hàm hỗ trợ tổng hợp âm thanh --------------------

        // Cấp phát mảng mẫu float theo thời lượng của ClipSpec (tối thiểu 256 mẫu để tránh lỗi bộ lọc/lặp).
        private static float[] Alloc(ClipSpec s, out int n)
        {
            // Quy đổi thời lượng (giây) thành số mẫu theo SampleRate và ép ngưỡng tối thiểu 256 mẫu.
            n = Mathf.Max(256, Mathf.RoundToInt(s.durationSeconds * SampleRate));
            // Trả về bộ đệm rỗng để hàm tổng hợp ghi dữ liệu sóng âm.
            return new float[n];
        }

        // Tổng hợp nhạc nền màn hình chính: nền organ ống Rê thứ u ám kết hợp giai điệu hộp nhạc rải âm (arpeggio).
        private static float[] SynthBgmTitle(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            // Chuỗi tần số nốt nhạc hộp nhạc (Rê thứ với C#4 tạo màu gothic cổ điển).
            double[] notes = { 146.83, 174.61, 220.00, 277.18, 220.00, 174.61, 293.66, 220.00 };
            // Tổng hợp từng mẫu âm thanh theo thời gian t (giây).
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Lớp nền (drone) organ gồm các sóng sin hòa âm D2, A2, D3, F3.
                double drone = Math.Sin(2 * Math.PI * 73.42 * t) * 0.45
                             + Math.Sin(2 * Math.PI * 110.0 * t) * 0.26
                             + Math.Sin(2 * Math.PI * 146.83 * t) * 0.22
                             + Math.Sin(2 * Math.PI * 174.61 * t) * 0.14;
                // Điều biên chậm chu kỳ 4 giây để tiếng nền dâng lên và hạ xuống tự nhiên.
                double swell = 0.72 + 0.28 * Math.Sin(2 * Math.PI * t / 4.0);
                // Chia nhịp mỗi nốt hộp nhạc kéo dài 1.5 giây và tính thời gian cục bộ trong nốt.
                double beatDur = 1.5;
                int step = (int)(t / beatDur) % notes.Length;
                double localT = t % beatDur;
                // Đường bao attack nhanh (15ms) và decay mũ cho tiếng chuông hộp nhạc.
                double arpEnv = Math.Exp(-localT * 3.8) * Math.Min(1.0, localT / 0.015);
                double f = notes[step];
                // Kết hợp âm cơ bản và hài bậc hai (gấp đôi tần số) để tạo âm sắc chuông kim loại.
                double bell = (Math.Sin(2 * Math.PI * f * t) + 0.35 * Math.Sin(2 * Math.PI * f * 2.0 * t)) * arpEnv * 0.25;
                buf[i] = (float)(drone * swell * 0.65 + bell);
            }
            // Lọc thông thấp ở 2200 Hz để làm mềm âm sắc và loại bỏ chói gắt.
            LowPass(buf, 2200f);
            // Trả về bộ đệm sóng âm hoàn chỉnh.
            return buf;
        }

        // Tổng hợp nhạc nền khám phá: âm trầm nhịp thở chậm, tiếng gảy dây ma mị và lớp gió nhẹ.
        private static float[] SynthBgmExploration(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            // Khởi tạo bộ sinh số ngẫu nhiên cố định theo id để âm thanh luôn tái lập giống nhau.
            System.Random rng = new System.Random((int)s.id);
            // Thang âm thứ u ám cho các nốt gảy rải rác.
            double[] scale = { 146.83, 164.81, 174.61, 220.00, 233.08, 293.66 };
            // Tính giá trị sóng cho từng mẫu.
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Nhịp dao động biên độ chu kỳ 3 giây cho lớp trầm nền.
                double pulse = 0.55 + 0.45 * Math.Sin(2 * Math.PI * t / 3.0);
                // Sóng trầm D2 pha A2 tạo cảm giác nặng nề, bí ẩn.
                double sub = (Math.Sin(2 * Math.PI * 73.42 * t) * 0.4 + Math.Sin(2 * Math.PI * 110.0 * t) * 0.2) * pulse;
                // Cứ mỗi 2 giây chọn một nốt mới theo bước nhảy 5 để tránh lặp đơn điệu.
                double stepT = t % 2.0;
                int idx = ((int)(t / 2.0) * 5) % scale.Length;
                // Đường bao attack ngắn (10ms) rồi tắt dần kiểu dây gảy.
                double pluckEnv = Math.Exp(-stepT * 2.6) * Math.Min(1.0, stepT / 0.01);
                double f = scale[idx];
                // Kết hợp sóng cơ bản với hài bậc 3 để giống tiếng đàn dây cũ.
                double pluck = (Math.Sin(2 * Math.PI * f * t) * 0.7 + Math.Sin(2 * Math.PI * f * 3.0 * t) * 0.12) * pluckEnv * 0.28;
                // Trộn thêm một chút nhiễu trắng rất nhỏ làm tiếng không khí trong dinh thự.
                double air = (rng.NextDouble() * 2.0 - 1.0) * 0.02;
                buf[i] = (float)(sub + pluck + air);
            }
            // Cắt tần số cao trên 1900 Hz cho không khí trầm ấm, ngột ngạt.
            LowPass(buf, 1900f);
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp nhạc nền truy đuổi của Maniac: nhịp trống 120 BPM dồn dập, bass nặng và âm căng thẳng.
        private static float[] SynthBgmHauntManiac(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            // Sinh từng mẫu theo chu kỳ phách 0.5 giây (120 BPM).
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Thời gian tính từ đầu mỗi nhịp 0.5 giây (120 BPM dồn dập).
                double beat = t % 0.5;
                // Đường bao tắt nhanh và quét tần số xuống tạo tiếng trống kick nặng.
                double thumpEnv = Math.Exp(-beat * 14.0);
                double thumpFreq = 48.0 + 95.0 * Math.Exp(-beat * 28.0);
                double thump = Math.Sin(2 * Math.PI * thumpFreq * beat) * thumpEnv * 0.65;
                // Nền bass liên tục ở quãng tám Đô trầm (C2 + C3).
                double bass = (Math.Sin(2 * Math.PI * 65.41 * t) + 0.5 * Math.Sin(2 * Math.PI * 130.81 * t)) * 0.30;
                // Chèn nhiễu ngắn ở phách nghịch (từ 0.25s đến 0.30s) mô phỏng bộ gõ sắc nhọn.
                double offbeat = ((t % 0.5) > 0.25 && (t % 0.5) < 0.30) ? (rng.NextDouble() * 2 - 1) * 0.22 : 0.0;
                // Điều chế pha (FM) tần số 5 Hz trên nốt 196 Hz để tạo cảm giác bất an, căng thẳng.
                double tension = Math.Sin(2 * Math.PI * 196.0 * t + 0.4 * Math.Sin(2 * Math.PI * 5.0 * t)) * 0.10;
                buf[i] = (float)(thump + bass + offbeat + tension);
            }
            // Lọc thông thấp ở 2600 Hz để tiếng truy đuổi chắc gọn nhưng không quá chói.
            LowPass(buf, 2600f);
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp nhạc nền truy đuổi của Ghost: tiếng theremin rung rờn rợn, quãng ba tăng nghịch tai và lớp ngân lạnh lẽo.
        private static float[] SynthBgmHauntGhost(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            // Tổng hợp liên tục từng mẫu sóng.
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Độ rung cao độ (vibrato) 3.8 Hz biên độ ±7 Hz cho tiếng theremin.
                double vib = Math.Sin(2 * Math.PI * 3.8 * t) * 7.0;
                // Sóng theremin lượn lên xuống quanh 440 Hz chu kỳ 4 giây.
                double theremin = Math.Sin(2 * Math.PI * (440.0 + 60.0 * Math.Sin(2 * Math.PI * t / 4.0) + vib) * t) * 0.18;
                // Quãng tritone nghịch tai (A2 và Eb3) tạo không khí siêu nhiên rùng rợn.
                double tritone = Math.Sin(2 * Math.PI * 110.0 * t) * 0.32 + Math.Sin(2 * Math.PI * 155.56 * t) * 0.24;
                // Sóng trầm A1 giữ độ sâu cho bản nhạc.
                double sub = Math.Sin(2 * Math.PI * 55.0 * t) * 0.38;
                // Lớp ngân cao (E5) phập phồng theo chu kỳ 2 giây tạo vẻ ma mị.
                double shimmer = Math.Sin(2 * Math.PI * 659.25 * t) * (0.08 + 0.07 * Math.Sin(2 * Math.PI * t / 2.0));
                buf[i] = (float)(sub + tritone * 0.7 + theremin + shimmer);
            }
            // Cắt bớt dải cao trên 2400 Hz để tiếng vang mượt và huyền ảo hơn.
            LowPass(buf, 2400f);
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng gió rít môi trường trong dinh thự bằng nhiễu trắng lọc thông dải.
        private static float[] SynthAmbienceWind(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            // Tạo nhiễu trắng được điều biên chậm theo chu kỳ 4 giây để giả lập gió lùa từng cơn.
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double mod = 0.45 + 0.55 * (0.5 + 0.5 * Math.Sin(2 * Math.PI * t / 4.0));
                buf[i] = (float)((rng.NextDouble() * 2.0 - 1.0) * mod);
            }
            // Lọc thông dải (110 Hz - 680 Hz) để tạo tiếng gió trầm rít qua hành lang.
            LowPass(buf, 680f);
            HighPass(buf, 110f);
            // Trả về bộ đệm âm thanh gió.
            return buf;
        }

        // Tổng hợp tiếng tim đập "thình-thịch" kép; tham số fast rút ngắn khoảng cách giữa hai nhịp.
        private static float[] SynthHeartbeat(ClipSpec s, bool fast)
        {
            float[] buf = Alloc(s, out int n);
            // Khoảng trễ từ nhịp đầu (lub) sang nhịp thứ hai (dub): nhanh là 0.21s, chậm là 0.27s.
            double secondHit = fast ? 0.21 : 0.27;
            // Tính hai xung tần số thấp kế tiếp nhau trong một chu kỳ tim đập.
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Nhịp thứ nhất (lub): attack 8ms, decay mũ, cao độ rơi từ 87 Hz xuống 52 Hz.
                double env1 = Math.Exp(-t * 18.0) * Math.Min(1.0, t / 0.008);
                double lub = Math.Sin(2 * Math.PI * (52.0 + 35.0 * Math.Exp(-t * 32.0)) * t) * env1;
                // Nhịp thứ hai (dub): bắt đầu sau khoảng trễ secondHit, hơi trầm và nhẹ hơn nhịp đầu.
                double dt2 = t - secondHit;
                double dub = 0.0;
                if (dt2 > 0)
                {
                    double env2 = Math.Exp(-dt2 * 22.0) * Math.Min(1.0, dt2 / 0.008);
                    dub = Math.Sin(2 * Math.PI * (46.0 + 28.0 * Math.Exp(-dt2 * 36.0)) * dt2) * env2 * 0.78;
                }
                buf[i] = (float)(lub + dub);
            }
            // Chỉ giữ lại dải siêu trầm dưới 220 Hz để nghe như tiếng tim vang trong lồng ngực.
            LowPass(buf, 220f);
            // Trả về bộ đệm tiếng tim đập.
            return buf;
        }

        // Tổng hợp tiếng bước chân trên sàn gỗ hoặc sàn đá bằng xung thân trầm pha nhiễu ma sát.
        private static float[] SynthFootstep(ClipSpec s, bool stone)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            // Tổng hợp xung va chạm ngắn kèm tiếng lạo xạo của bề mặt.
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Đá tắt nhanh hơn và sắc hơn gỗ; attack 3ms tránh tiếng click nhân tạo.
                double env = Math.Exp(-t * (stone ? 36.0 : 28.0)) * Math.Min(1.0, t / 0.003);
                // Sóng sin tần số thấp mô phỏng độ dội của đế giày (đá cao hơn gỗ).
                double body = Math.Sin(2 * Math.PI * (stone ? 185.0 : 120.0) * t) * 0.55;
                // Nhiễu ma sát hạt bụi/cát (trên đá rõ hơn trên gỗ).
                double grit = (rng.NextDouble() * 2 - 1) * (stone ? 0.65 : 0.35);
                buf[i] = (float)((body + grit) * env);
            }
            // Đá giữ dải cao sáng hơn (2400 Hz), gỗ lọc đục và ấm hơn (950 Hz).
            LowPass(buf, stone ? 2400f : 950f);
            // Trả về bộ đệm tiếng bước chân.
            return buf;
        }

        // Tổng hợp tiếng bản lề cửa kẽo kẹt bằng dao động quét tần số biến thiên và bão hòa mềm Tanh.
        private static float[] SynthDoorCreak(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            // Tích lũy pha liên tục để tránh đứt gãy sóng khi tần số thay đổi theo thời gian.
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Tiến độ chuẩn hóa từ 0 đến 1 theo độ dài clip.
                double norm = t / s.durationSeconds;
                // Đường bao hình nửa sóng sin để tiếng cửa tăng rồi tắt mượt.
                double env = Math.Sin(Math.PI * norm);
                // Tần số uốn lượn chậm kèm rung tần số 22 Hz tạo tiếng ma sát bản lề rỉ sét.
                double f = 140.0 + 180.0 * Math.Sin(norm * Math.PI * 1.4) + 35.0 * Math.Sin(2 * Math.PI * 22.0 * t);
                phase += 2 * Math.PI * f / SampleRate;
                // Bão hòa Tanh tạo nhiều hài âm khàn kết hợp điều biên 28 Hz tạo tiếng kẹt ngắt quãng.
                double creak = Math.Tanh(2.4 * Math.Sin(phase)) * (0.65 + 0.35 * Math.Sin(2 * Math.PI * 28.0 * t));
                buf[i] = (float)(creak * env);
            }
            // Lọc thông dải (160 Hz - 2200 Hz) cho tiếng gỗ/kim loại cọ xát rõ nét.
            HighPass(buf, 160f);
            LowPass(buf, 2200f);
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng đóng sầm cửa nặng bằng cú đập trầm và tiếng nứt gãy của khung gỗ.
        private static float[] SynthDoorSlam(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Cú dội trầm quét tần số nhanh từ 185 Hz xuống 55 Hz.
                double thud = Math.Sin(2 * Math.PI * (55.0 + 130.0 * Math.Exp(-t * 28.0)) * t) * Math.Exp(-t * 9.0);
                // Xung nhiễu tắt nhanh giả lập tiếng cánh cửa đập mạnh vào khuôn.
                double crack = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 24.0) * 0.6;
                buf[i] = (float)(thud + crack);
            }
            // Lọc bớt dải cao trên 1400 Hz để tiếng va đập dày và chắc.
            LowPass(buf, 1400f);
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng lách cách gỗ ngắn khi xoay gạch phòng.
        private static float[] SynthWoodClick(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Đường bao tắt rất nhanh để tạo cảm giác gõ cạch gọn gàng.
                double env = Math.Exp(-t * 42.0);
                // Hai cộng hưởng gỗ ở 520 Hz và 980 Hz.
                buf[i] = (float)((Math.Sin(2 * Math.PI * 520.0 * t) + 0.4 * Math.Sin(2 * Math.PI * 980.0 * t)) * env);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng "bịch" khi đặt một ô phòng xuống bản đồ.
        private static float[] SynthRoomPlaceThud(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Nền trầm rơi tần số từ 145 Hz về 65 Hz tạo sức nặng của khối đá/gỗ.
                double sub = Math.Sin(2 * Math.PI * (65.0 + 80.0 * Math.Exp(-t * 25.0)) * t) * Math.Exp(-t * 11.0);
                // Lớp nhiễu mô phỏng ma sát bề mặt đá chạm sàn.
                double stone = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 22.0) * 0.4;
                buf[i] = (float)(sub + stone);
            }
            // Lọc thông thấp ở 1100 Hz để giữ tiếng trầm ấm.
            LowPass(buf, 1100f);
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng chốt cửa khớp nối thành công gồm hai nốt sáng tăng dần (660 Hz -> 880 Hz).
        private static float[] SynthLatchConnect(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Tiếng khấc đầu ở 0s và tiếng chốt thứ hai trễ 80ms tạo cảm giác khớp khóa.
                double e1 = Math.Exp(-t * 36.0);
                double e2 = t > 0.08 ? Math.Exp(-(t - 0.08) * 32.0) : 0.0;
                buf[i] = (float)(Math.Sin(2 * Math.PI * 660.0 * t) * e1 * 0.5 + Math.Sin(2 * Math.PI * 880.0 * t) * e2 * 0.7);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng báo lỗi/đặt phòng không hợp lệ bằng hai sóng sin sát tần số gây nhịp phách khó chịu.
        private static float[] SynthInvalidBuzz(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Attack 10ms rồi giảm dần đều.
                double env = Math.Exp(-t * 9.0) * Math.Min(1.0, t / 0.01);
                // Hai tần số 155 Hz và 164 Hz lệch nhau 9 Hz tạo tiếng rè cảnh báo trầm.
                buf[i] = (float)((Math.Sin(2 * Math.PI * 155.0 * t) + Math.Sin(2 * Math.PI * 164.0 * t)) * 0.5 * env);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng tường bị niêm phong/đá trượt kín lại bằng nhiễu cào pha âm trầm.
        private static float[] SynthWallSeal(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 10.0);
                // Pha tiếng nhiễu ma sát đá với sóng nền 92 Hz.
                double scrape = (rng.NextDouble() * 2 - 1) * 0.5 + Math.Sin(2 * Math.PI * 92.0 * t) * 0.6;
                buf[i] = (float)(scrape * env);
            }
            // Lọc đục dưới 850 Hz tạo cảm giác khối tường dày.
            LowPass(buf, 850f);
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng khóa chặt toàn bộ dinh thự: cú sập trầm, tiếng kim loại vang và tiếng khóa nghiến.
        private static float[] SynthMansionLockdown(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Cú sập cổng nặng quét từ 112 Hz xuống 42 Hz kéo dài.
                double slam = Math.Sin(2 * Math.PI * (42.0 + 70.0 * Math.Exp(-t * 15.0)) * t) * Math.Exp(-t * 3.5);
                // Hai cộng hưởng thanh sắt va chạm (240 Hz và 365 Hz).
                double metal = (Math.Sin(2 * Math.PI * 240.0 * t) + Math.Sin(2 * Math.PI * 365.0 * t)) * Math.Exp(-t * 5.0) * 0.35;
                // Nhiễu nghiến ổ khóa kim loại.
                double grind = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 4.5) * 0.25;
                buf[i] = (float)(slam + metal + grind);
            }
            // Lọc nhẹ trên 2200 Hz giữ độ vang kim loại uy lực.
            LowPass(buf, 2200f);
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp âm thanh phát hiện phòng mới bằng hợp âm La thứ vang nhẹ.
        private static float[] SynthRoomDiscover(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Đường bao attack mềm 20ms và decay ngân vừa.
                double env = Math.Exp(-t * 4.2) * Math.Min(1.0, t / 0.02);
                // Hợp âm La thứ (A4, C5, E5) tạo cảm giác khám phá vừa huyền bí vừa êm tai.
                double chord = Math.Sin(2 * Math.PI * 440.0 * t) * 0.45 + Math.Sin(2 * Math.PI * 523.25 * t) * 0.40 + Math.Sin(2 * Math.PI * 659.25 * t) * 0.30;
                buf[i] = (float)(chord * env);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng kịch tính khi kích hoạt Haunt: sấm rền kết hợp cồng đồng trầm ngân dài.
        private static float[] SynthHauntTrigger(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Tiếng sấm rền từ nhiễu trắng tắt chậm.
                double thunder = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 2.8) * 0.65;
                // Tiếng cồng đồng trầm pha các hài âm hơi lệch (98 Hz, 146.8 Hz, 207.6 Hz).
                double gong = (Math.Sin(2 * Math.PI * 98.0 * t) + 0.6 * Math.Sin(2 * Math.PI * 146.8 * t) + 0.4 * Math.Sin(2 * Math.PI * 207.6 * t)) * Math.Exp(-t * 2.2);
                buf[i] = (float)(thunder + gong);
            }
            // Lọc thông thấp ở 2400 Hz cho âm sấm và cồng hòa quyện uy nghiêm.
            LowPass(buf, 2400f);
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng bước chân nặng nề của Boss Maniac.
        private static float[] SynthManiacStep(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Đường bao chắc nặng, tắt chậm hơn bước chân người chơi.
                double env = Math.Exp(-t * 14.0);
                // Sóng trầm nặng rơi xuống 52 Hz tạo cảm giác mặt sàn rung chuyển.
                double heavy = Math.Sin(2 * Math.PI * (52.0 + 60.0 * Math.Exp(-t * 25.0)) * t);
                // Một lớp nhiễu nhỏ tạo tiếng đế ủng lê trên sàn.
                double grit = (rng.NextDouble() * 2 - 1) * 0.28;
                buf[i] = (float)((heavy + grit) * env);
            }
            // Lọc rất sâu ở 600 Hz để tiếng bước chân dội từ xa, đe dọa.
            LowPass(buf, 600f);
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng gầm của Boss Maniac bằng sóng sin hạ cao độ, rung tần số và bão hòa mạnh Tanh.
        private static float[] SynthManiacRoar(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            // Giữ pha liên tục khi tần số tiếng gầm quét xuống.
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Đường bao nửa sóng sin để tiếng gầm phình lên ở giữa rồi tắt.
                double env = Math.Sin(Math.PI * (t / s.durationSeconds));
                // Cao độ tụt dần từ 135 Hz xuống 80 Hz kèm độ rung khàn 18 Hz.
                double f = 135.0 - 55.0 * (t / s.durationSeconds) + 12.0 * Math.Sin(2 * Math.PI * 18.0 * t);
                phase += 2 * Math.PI * f / SampleRate;
                // Biến dạng Tanh hệ số 3.2 kết hợp nhiễu thở khàn tạo chất giọng quái vật.
                double growl = Math.Tanh(3.2 * Math.Sin(phase)) + (rng.NextDouble() * 2 - 1) * 0.35;
                buf[i] = (float)(growl * env);
            }
            // Lọc thông thấp ở 1450 Hz để tiếng gầm trầm đặc, không bị xé tai.
            LowPass(buf, 1450f);
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng thì thầm rờn rợn của Boss Ghost bằng hơi nhiễu và âm ma quét cao độ.
        private static float[] SynthGhostWhisper(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Đường bao hình vòm sin cho hơi thở thì thầm thoảng qua.
                double env = Math.Sin(Math.PI * (t / s.durationSeconds));
                // Hơi gió xì xào từ nhiễu trắng.
                double airy = (rng.NextDouble() * 2 - 1) * 0.55;
                // Âm rít ma quái tụt dần từ 560 Hz về 440 Hz.
                double eerie = Math.Sin(2 * Math.PI * (560.0 - 120.0 * (t / s.durationSeconds)) * t) * 0.35;
                buf[i] = (float)((airy + eerie) * env);
            }
            // Lọc thông dải (420 Hz - 3200 Hz) đúng vùng tần số tiếng thì thầm của con người.
            HighPass(buf, 420f);
            LowPass(buf, 3200f);
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng Boss Ghost thổi tắt đèn/nến bằng luồng gió mạnh giảm dần kèm tiếng rít hạ tông.
        private static float[] SynthGhostSnuff(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Attack 30ms rồi tan nhanh kiểu hơi thổi phụt qua ngọn nến.
                double env = Math.Exp(-t * 4.5) * Math.Min(1.0, t / 0.03);
                // Luồng gió chính từ nhiễu trắng.
                double wind = (rng.NextDouble() * 2 - 1) * 0.8;
                // Sóng sin trượt xuống từ 340 Hz về 120 Hz giả lập ánh lửa tắt phụt.
                double sweep = Math.Sin(2 * Math.PI * (340.0 - 220.0 * (t / s.durationSeconds)) * t) * 0.35;
                buf[i] = (float)((wind + sweep) * env);
            }
            // Lọc thông thấp ở 1600 Hz để tiếng gió thổi nghe ấm và lạnh lẽo.
            LowPass(buf, 1600f);
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp cú giật mình (jumpscare sting) khi Boss phục kích bằng quãng nửa cung chói và méo tiếng.
        private static float[] SynthAmbushSting(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Bùng lên gần như tức thì (6ms) rồi ngân giảm dần.
                double env = Math.Exp(-t * 4.5) * Math.Min(1.0, t / 0.006);
                // Ghép hai nốt sát nhau (D5, Eb5) tạo cảm giác rít nghịch tai cùng âm trầm 117 Hz.
                double screech = Math.Sin(2 * Math.PI * 587.3 * t) + Math.Sin(2 * Math.PI * 622.25 * t) + Math.Sin(2 * Math.PI * 117.0 * t);
                // Nén bão hòa nhẹ qua Tanh để tăng độ gay gắt kịch tính.
                buf[i] = (float)(Math.Tanh(screech * 0.8) * env);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp âm triệu hồi tay sai (minion) với cao độ quét tăng dần và quãng hòa âm nghịch (căn bậc hai của 2).
        private static float[] SynthMinionSpawn(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Attack 20ms và decay chậm kiểu luồng năng lượng ngưng tụ.
                double env = Math.Exp(-t * 5.0) * Math.Min(1.0, t / 0.02);
                // Cao độ tăng từ 220 Hz lên 600 Hz theo thời lượng clip.
                double f = 220.0 + 380.0 * (t / s.durationSeconds);
                // Pha thêm quãng tritone (f * 1.414) tạo màu sắc hắc ám.
                buf[i] = (float)((Math.Sin(2 * Math.PI * f * t) + 0.5 * Math.Sin(2 * Math.PI * f * 1.414 * t)) * env);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp âm hiến tế tay sai bằng tần số rơi sâu từ 680 Hz về 220 Hz kèm nền trầm 110 Hz.
        private static float[] SynthMinionSacrifice(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 4.0) * Math.Min(1.0, t / 0.02);
                // Quét tần số đi xuống biểu thị sinh lực bị rút cạn.
                double f = 680.0 - 460.0 * (t / s.durationSeconds);
                // Ghép âm rơi với nền trầm 110 Hz tạo độ nặng.
                buf[i] = (float)((Math.Sin(2 * Math.PI * f * t) + 0.6 * Math.Sin(2 * Math.PI * 110.0 * t)) * env);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng va đập kim loại ngắn khi cần gạt bị khóa.
        private static float[] SynthMetalClank(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Tắt nhanh để tạo tiếng "keng" cứng.
                double env = Math.Exp(-t * 24.0);
                // Ba tần số không điều hòa (390, 612, 945 Hz) đặc trưng của kim loại rắn.
                double m = Math.Sin(2 * Math.PI * 390.0 * t) + Math.Sin(2 * Math.PI * 612.0 * t) + Math.Sin(2 * Math.PI * 945.0 * t);
                buf[i] = (float)(m * env);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng kéo cần gạt bẫy gồm tiếng khấc cơ khí trầm và tiếng chốt bật sáng sau 0.20s.
        private static float[] SynthLeverPull(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Nhịp gạt nặng ban đầu ở 190 Hz.
                double clunk = Math.Sin(2 * Math.PI * 190.0 * t) * Math.Exp(-t * 18.0);
                // Khi qua mốc 0.20s, phát tiếng chốt kim loại bật ở 820 Hz.
                double snap = (t > 0.20) ? Math.Sin(2 * Math.PI * 820.0 * t) * Math.Exp(-(t - 0.20) * 28.0) : 0.0;
                buf[i] = (float)(clunk + snap * 0.9);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng đèn chùm lao xuống: âm rít hạ dần tần số pha nhiễu gió tăng tốc.
        private static float[] SynthChandelierFall(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            // Tích lũy pha liên tục cho tiếng rít rơi xuống.
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double norm = t / s.durationSeconds;
                // Tần số rơi đều từ 780 Hz xuống 260 Hz (hiệu ứng Doppler rơi tự do).
                double f = 780.0 - 520.0 * norm;
                phase += 2 * Math.PI * f / SampleRate;
                // Trộn tiếng huýt gió với nhiễu không khí rít mạnh dần.
                double whistle = Math.Sin(phase) * 0.45 + (rng.NextDouble() * 2 - 1) * 0.45;
                // Tăng dần âm lượng trong 1/4 đầu clip để tạo đà rơi.
                buf[i] = (float)(whistle * Math.Min(1.0, norm * 4.0));
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng đèn chùm vỡ nát: lực đập trầm, mảnh kính pha lê vỡ, khung sắt va chạm và mảnh vụn.
        private static float[] SynthChandelierCrash(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Cú va chạm sàn cực trầm quét từ 205 Hz xuống 45 Hz.
                double impact = Math.Sin(2 * Math.PI * (45.0 + 160.0 * Math.Exp(-t * 25.0)) * t) * Math.Exp(-t * 4.0);
                // Các tần số cao không điều hòa (1450, 2230, 3190 Hz) mô phỏng pha lê vỡ tung.
                double glass = (Math.Sin(2 * Math.PI * 1450.0 * t) + Math.Sin(2 * Math.PI * 2230.0 * t) + Math.Sin(2 * Math.PI * 3190.0 * t)) * Math.Exp(-t * 7.5) * 0.45;
                // Tiếng khung sắt nặng cong vênh ở tần số trung trầm (265, 425 Hz).
                double iron = (Math.Sin(2 * Math.PI * 265.0 * t) + Math.Sin(2 * Math.PI * 425.0 * t)) * Math.Exp(-t * 5.0) * 0.5;
                // Nhiễu trắng tắt dần làm tiếng mảnh vỡ văng tung tóe.
                double debris = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 5.5) * 0.7;
                buf[i] = (float)(impact + glass + iron + debris);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng nghi thức gương thất bại bằng quãng tritone nghịch tai (415 Hz và 587 Hz).
        private static float[] SynthMirrorFail(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 7.5);
                // Ghép Ab4 và D5 tạo cảm giác lệch lạc, phản phé.
                buf[i] = (float)((Math.Sin(2 * Math.PI * 415.0 * t) + Math.Sin(2 * Math.PI * 587.0 * t)) * env);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp âm thanh trục xuất Boss qua gương nghi thức: cổng không gian mở, hợp xướng sáng và luồng nổ năng lượng.
        private static float[] SynthMirrorRitualBanish(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double norm = t / s.durationSeconds;
                // Âm cổng không gian dâng từ 110 Hz lên 440 Hz.
                double portal = Math.Sin(2 * Math.PI * (110.0 + 330.0 * norm) * t) * Math.Exp(-t * 1.8);
                // Lớp hợp âm C5 - E5 vang nhẹ như tiếng hợp xướng thanh tẩy.
                double choir = (Math.Sin(2 * Math.PI * 523.25 * t) + Math.Sin(2 * Math.PI * 659.25 * t)) * Math.Exp(-t * 2.2) * 0.5;
                // Luồng nhiễu nổ khi vong linh bị hút vào gương.
                double burst = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 4.0) * 0.35;
                buf[i] = (float)(portal + choir + burst);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp vòng lặp tiếng lắc xúc xắc gồm 6 cú va chạm lạch cạch cách đều nhau.
        private static float[] SynthDiceShakeLoop(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            // Mốc thời gian (giây) xảy ra từng tiếng hạt xúc xắc va vào nhau trong cốc.
            double[] clicks = { 0.04, 0.11, 0.19, 0.27, 0.35, 0.44 };
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double sum = 0.0;
                // Cộng dồn đóng góp của các cú gõ đang vang trong cửa sổ 45ms.
                for (int c = 0; c < clicks.Length; c++)
                {
                    double dt = t - clicks[c];
                    if (dt >= 0 && dt < 0.045)
                    {
                        double e = Math.Exp(-dt * 95.0);
                        // Mỗi hạt có cao độ tăng nhẹ theo chỉ số c kết hợp chút nhiễu ma sát.
                        sum += (Math.Sin(2 * Math.PI * (760.0 + c * 90.0) * dt) * 0.65 + (rng.NextDouble() * 2 - 1) * 0.35) * e;
                    }
                }
                buf[i] = (float)sum;
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng vút tay ném xúc xắc (whoosh) từ nhiễu trắng lọc thông dải theo đường bao hình vòm.
        private static float[] SynthWhoosh(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Đường bao nửa sóng sin tạo cảm giác vút tới rồi tan.
                double env = Math.Sin(Math.PI * (t / s.durationSeconds));
                buf[i] = (float)((rng.NextDouble() * 2 - 1) * env);
            }
            // Lọc thông dải (280 Hz - 1800 Hz) cho tiếng gió xé không khí gọn gàng.
            LowPass(buf, 1800f);
            HighPass(buf, 280f);
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng xúc xắc nảy xuống bàn gỗ/đá ngắn gọn, đanh.
        private static float[] SynthDiceBounce(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Tắt rất nhanh (hệ số 58) để mô phỏng vật cứng va nảy.
                double env = Math.Exp(-t * 58.0);
                // Hai cộng hưởng cao 820 Hz và 1450 Hz kiểu nhựa/xương cứng.
                buf[i] = (float)((Math.Sin(2 * Math.PI * 820.0 * t) + 0.5 * Math.Sin(2 * Math.PI * 1450.0 * t)) * env);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng chuông kết quả đổ xúc xắc: thắng đi lên (C5 -> E5), thua đi xuống (Eb4 -> Bb3).
        private static float[] SynthChime(ClipSpec s, bool win)
        {
            float[] buf = Alloc(s, out int n);
            // Chọn cặp tần số tươi sáng khi thắng hoặc trầm buồn khi thua.
            double f1 = win ? 523.25 : 311.13;
            double f2 = win ? 659.25 : 233.08;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Nốt đầu vang ngay tại t=0, nốt thứ hai trễ 110ms.
                double e1 = Math.Exp(-t * 9.0);
                double e2 = t > 0.11 ? Math.Exp(-(t - 0.11) * 8.0) : 0.0;
                buf[i] = (float)(Math.Sin(2 * Math.PI * f1 * t) * e1 * 0.65 + Math.Sin(2 * Math.PI * f2 * t) * e2 * 0.85);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng lên cò/khóa mục tiêu súng ổ quay gồm hai tiếng "tách" kim loại cao liên tiếp.
        private static float[] SynthRevolverCock(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Tiếng lách thứ nhất khi xoay ổ đạn (1650 Hz).
                double c1 = Math.Sin(2 * Math.PI * 1650.0 * t) * Math.Exp(-t * 65.0);
                // Tiếng khóa búa đập thứ hai trễ 90ms (2200 Hz).
                double c2 = t > 0.09 ? Math.Sin(2 * Math.PI * 2200.0 * t) * Math.Exp(-(t - 0.09) * 55.0) : 0.0;
                buf[i] = (float)(c1 + c2);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng bắn đạn muối gồm tiếng nổ xé không khí (nhiễu) và lực giật trầm.
        private static float[] SynthGunShot(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Tiếng nổ xé gió từ nhiễu trắng tắt nhanh.
                double crack = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 18.0);
                // Cú thúc trầm quét cực nhanh từ 455 Hz xuống 75 Hz tạo lực súng.
                double punch = Math.Sin(2 * Math.PI * (75.0 + 380.0 * Math.Exp(-t * 55.0)) * t) * Math.Exp(-t * 14.0);
                buf[i] = (float)(crack * 0.85 + punch);
            }
            // Lọc nhẹ trên 4200 Hz để tiếng súng đanh nhưng không chói gắt kỹ thuật số.
            LowPass(buf, 4200f);
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng muối thánh trúng ma: tiếng xèo cháy (nhiễu) kết hợp tiếng rít đau đớn tụt cao độ.
        private static float[] SynthSaltHitGhost(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Nhiễu xì xèo mô phỏng muối đốt cháy thực thể tâm linh.
                double sizzle = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 8.0) * 0.65;
                // Tiếng rên tụt tần số từ 740 Hz xuống 320 Hz.
                double wail = Math.Sin(2 * Math.PI * (740.0 - 420.0 * (t / s.durationSeconds)) * t) * Math.Exp(-t * 6.0) * 0.65;
                buf[i] = (float)(sizzle + wail);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng đạn dội ra khi gặp mục tiêu miễn nhiễm bằng cú ping quét tần số xuống và tiếng kim loại.
        private static float[] SynthRicochet(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            // Tích lũy pha liên tục cho âm nảy dội cao độ.
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double norm = t / s.durationSeconds;
                // Tần số rơi theo hàm mũ từ 2720 Hz về gần 520 Hz tạo tiếng "chiuuu".
                double f = 2200.0 * Math.Exp(-norm * 1.4) + 520.0;
                phase += 2 * Math.PI * f / SampleRate;
                double ping = Math.Sin(phase) * Math.Exp(-t * 7.5);
                // Tiếng va chạm cứng ở 1120 Hz ngay lúc viên đạn đập vào giáp/cơ thể.
                double clang = Math.Sin(2 * Math.PI * 1120.0 * t) * Math.Exp(-t * 16.0) * 0.5;
                buf[i] = (float)(ping + clang);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp sóng chấn động đánh vào tinh thần (Sanity) bằng hợp âm quãng năm rơi cao độ.
        private static float[] SynthSanityWave(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Attack 15ms rồi tan dần đều.
                double env = Math.Exp(-t * 6.5) * Math.Min(1.0, t / 0.015);
                // Tần số hạ nhanh từ 800 Hz về 320 Hz.
                double f = 320.0 + 480.0 * Math.Exp(-t * 8.0);
                // Phối âm cơ bản và quãng năm (f * 1.5) tạo cảm giác sóng não rền vang.
                buf[i] = (float)((Math.Sin(2 * Math.PI * f * t) + 0.45 * Math.Sin(2 * Math.PI * f * 1.5 * t)) * env);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng Boss chém trúng người chơi: tiếng rách thịt (nhiễu) kết hợp cú đập trầm.
        private static float[] SynthSlashHit(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Nhiễu sắc tắt nhanh mô phỏng vết chém xé ngang.
                double rip = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 16.0) * 0.8;
                // Xung trầm quét từ 330 Hz xuống 90 Hz tạo lực va chạm thể xác.
                double body = Math.Sin(2 * Math.PI * (90.0 + 240.0 * Math.Exp(-t * 28.0)) * t) * Math.Exp(-t * 12.0);
                buf[i] = (float)(rip + body);
            }
            // Cắt tần số trên 3400 Hz để vết chém gắt vừa phải.
            LowPass(buf, 3400f);
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp đòn đánh linh hồn của Ghost: hợp âm lạnh quãng năm pha luồng khí nhiễu.
        private static float[] SynthSpectralHit(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 6.0);
                // Ghép 195 Hz, 292 Hz (gần quãng năm) với hơi nhiễu lạnh lẽo.
                double chill = Math.Sin(2 * Math.PI * 195.0 * t) * 0.55 + Math.Sin(2 * Math.PI * 292.0 * t) * 0.45 + (rng.NextDouble() * 2 - 1) * 0.35;
                buf[i] = (float)(chill * env);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng áo giáp chặn đòn bằng ba hài âm kim loại dày.
        private static float[] SynthArmorClang(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 12.0);
                // Các tần số phi điều hòa (520, 845, 1390 Hz) mô phỏng tấm thép vang lên.
                double plate = Math.Sin(2 * Math.PI * 520.0 * t) + 0.7 * Math.Sin(2 * Math.PI * 845.0 * t) + 0.4 * Math.Sin(2 * Math.PI * 1390.0 * t);
                buf[i] = (float)(plate * env);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng đồ vật rơi lăn lạch cạch qua ba nhịp nảy thấp dần và nhẹ dần.
        private static float[] SynthDropClatter(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Ba cú chạm lần lượt tại 0s (980 Hz), 0.08s (760 Hz) và 0.16s (610 Hz).
                double p1 = Math.Sin(2 * Math.PI * 980.0 * t) * Math.Exp(-t * 32.0);
                double p2 = t > 0.08 ? Math.Sin(2 * Math.PI * 760.0 * t) * Math.Exp(-(t - 0.08) * 35.0) : 0.0;
                double p3 = t > 0.16 ? Math.Sin(2 * Math.PI * 610.0 * t) * Math.Exp(-(t - 0.16) * 40.0) : 0.0;
                buf[i] = (float)(p1 + p2 * 0.7 + p3 * 0.45);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp âm thanh choáng váng/bị đẩy lùi bằng sóng sin rung cao độ nhanh (12 Hz).
        private static float[] SynthStunDaze(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 5.2);
                // Âm 620 Hz đảo liên tục ±45 Hz ở tần số 12 Hz tạo cảm giác quay cuồng.
                double warble = Math.Sin(2 * Math.PI * (620.0 + 45.0 * Math.Sin(2 * Math.PI * 12.0 * t)) * t);
                buf[i] = (float)(warble * env);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp âm hấp thụ năng lượng linh hồn (Soul Power) dâng cao theo đường cong bậc hai.
        private static float[] SynthSoulSiphon(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double norm = t / s.durationSeconds;
                // Đường bao nửa sóng sin để lực hút tăng lên đỉnh giữa clip.
                double env = Math.Sin(Math.PI * norm);
                // Tần số tăng tốc từ 220 Hz lên 740 Hz theo norm^2 tạo cảm giác nạp đầy.
                double f = 220.0 + 520.0 * norm * norm;
                // Phối âm gốc cùng quãng năm phía trên để tiếng huyền ảo hơn.
                buf[i] = (float)((Math.Sin(2 * Math.PI * f * t) + 0.5 * Math.Sin(2 * Math.PI * f * 1.5 * t)) * env);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng sột soạt mở thư/lật trang giấy da bằng nhiễu trắng lọc thông dải cao.
        private static float[] SynthParchment(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Đường bao nửa sóng sin tạo nhịp miết giấy mượt mà.
                double env = Math.Sin(Math.PI * (t / s.durationSeconds));
                buf[i] = (float)((rng.NextDouble() * 2 - 1) * env);
            }
            // Lọc thông dải cao (1100 Hz - 4800 Hz) đúng chất tiếng giấy sột soạt khô ráo.
            HighPass(buf, 1100f);
            LowPass(buf, 4800f);
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp chuỗi nốt báo sự kiện: tốt (hợp âm La trưởng đi lên), xấu (hợp âm giảm/đi xuống).
        private static float[] SynthEventSting(ClipSpec s, bool good)
        {
            float[] buf = Alloc(s, out int n);
            // Chọn chuỗi 3 nốt đi lên vui tươi hoặc đi xuống u ám.
            double[] notes = good ? new[] { 440.0, 554.37, 659.25 } : new[] { 311.13, 277.18, 220.0 };
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double sum = 0;
                // Kích hoạt lần lượt từng nốt cách nhau 110ms và cộng dồn phần ngân.
                for (int k = 0; k < notes.Length; k++)
                {
                    double dt = t - k * 0.11;
                    if (dt > 0)
                    {
                        sum += Math.Sin(2 * Math.PI * notes[k] * dt) * Math.Exp(-dt * 6.5);
                    }
                }
                buf[i] = (float)sum;
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng bẫy gai sập gồm tiếng lò xo kim loại cao (1240 Hz) và xung cắn sắc từ nhiễu trắng.
        private static float[] SynthSpikeTrap(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Tiếng lò xo bật thép ở 1240 Hz.
                double spring = Math.Sin(2 * Math.PI * 1240.0 * t) * Math.Exp(-t * 15.0) * 0.6;
                // Xung nhiễu sắc gọn giả lập đầu gai đâm xuyên.
                double bite = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 20.0) * 0.7;
                buf[i] = (float)(spring + bite);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng hoa độc phun bào tử: luồng khí phụt (nhiễu) kết hợp âm bọt sủi bồng bềnh.
        private static float[] SynthToxicBurst(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Tiếng xì hơi độc tắt dần đều.
                double puff = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 6.5);
                // Sóng sin dao động cao độ 15 Hz quanh 280 Hz tạo tiếng sủi bọt hóa chất.
                double bubble = Math.Sin(2 * Math.PI * (280.0 + 90.0 * Math.Sin(2 * Math.PI * 15.0 * t)) * t) * Math.Exp(-t * 7.5) * 0.45;
                buf[i] = (float)(puff * 0.75 + bubble);
            }
            // Cắt dải cao trên 2200 Hz để luồng khí nghe đặc và ẩm.
            LowPass(buf, 2200f);
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng sàn gỗ mục gãy bằng hai tiếng rắc liên tiếp và cú sụt trầm.
        private static float[] SynthWoodSnap(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Tiếng nứt đầu tiên ngay lúc dẫm lên.
                double snap1 = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 32.0);
                // Tiếng gãy thứ hai trễ 90ms khi thanh gỗ tách hẳn.
                double snap2 = t > 0.09 ? (rng.NextDouble() * 2 - 1) * Math.Exp(-(t - 0.09) * 24.0) : 0.0;
                // Tiếng trầm 140 Hz mô phỏng khoảng rỗng dưới sàn.
                double thud = Math.Sin(2 * Math.PI * 140.0 * t) * Math.Exp(-t * 14.0);
                buf[i] = (float)(snap1 + snap2 * 0.8 + thud * 0.6);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng mở rương: tiếng bật chốt khóa 920 Hz nối tiếp bởi hợp âm sáng D5 - A5.
        private static float[] SynthChestOpen(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Tiếng chốt khóa bật mở ngay ở t=0.
                double latch = Math.Sin(2 * Math.PI * 920.0 * t) * Math.Exp(-t * 35.0);
                // Sau 120ms phát tiếng chuông rạng rỡ báo phần thưởng.
                double chime = t > 0.12 ? (Math.Sin(2 * Math.PI * 587.3 * t) + Math.Sin(2 * Math.PI * 880.0 * t)) * Math.Exp(-(t - 0.12) * 8.0) * 0.7 : 0.0;
                buf[i] = (float)(latch + chime);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng nhặt vật phẩm lấp lánh gồm hai nốt cao đi lên (G5 -> D6).
        private static float[] SynthPickupSparkle(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Nốt đầu (784 Hz) phát tại t=0, nốt thứ hai (1174.66 Hz) trễ 80ms.
                double e1 = Math.Exp(-t * 14.0);
                double e2 = t > 0.08 ? Math.Exp(-(t - 0.08) * 11.0) : 0.0;
                buf[i] = (float)(Math.Sin(2 * Math.PI * 784.0 * t) * e1 * 0.6 + Math.Sin(2 * Math.PI * 1174.66 * t) * e2 * 0.8);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp âm tìm thấy manh mối bằng hợp âm rải bí ẩn bốn nốt (G4, B4, D5, F#5).
        private static float[] SynthClueMystery(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            // Chuỗi bốn nốt hợp âm Sol trưởng 7 tạo sắc thái phát hiện kỳ bí.
            double[] notes = { 392.0, 493.88, 587.33, 739.99 };
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double sum = 0;
                // Rải từng nốt cách nhau 90ms và ngân dài.
                for (int k = 0; k < notes.Length; k++)
                {
                    double dt = t - k * 0.09;
                    if (dt > 0) sum += Math.Sin(2 * Math.PI * notes[k] * dt) * Math.Exp(-dt * 5.0);
                }
                buf[i] = (float)sum;
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng mở sách dày: tiếng bìa da khẽ đập trầm kèm tiếng trang giấy xào xạc.
        private static float[] SynthBookOpen(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Tiếng bìa sách trầm ở 135 Hz.
                double thud = Math.Sin(2 * Math.PI * 135.0 * t) * Math.Exp(-t * 22.0);
                // Tiếng nhiễu giấy lật theo sau.
                double page = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 12.0) * 0.45;
                buf[i] = (float)(thud + page);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng click nút UI gọn, sắc ở 1150 Hz.
        private static float[] SynthUiClick(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Xung sin tắt cực nhanh để không bị kéo đuôi khi bấm liên tục.
                buf[i] = (float)(Math.Sin(2 * Math.PI * 1150.0 * t) * Math.Exp(-t * 68.0));
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp tiếng rê chuột (hover) UI rất nhẹ và ngắn ở 820 Hz.
        private static float[] SynthUiHover(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Tắt rất nhanh (hệ số 95) để tạo phản hồi tinh tế.
                buf[i] = (float)(Math.Sin(2 * Math.PI * 820.0 * t) * Math.Exp(-t * 95.0));
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp nhạc hiệu chiến thắng bằng hợp âm Rê trưởng rải trang trọng kèm hài bậc hai sáng.
        private static float[] SynthVictorySting(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            // Hợp âm Rê trưởng rải (D4, F#4, A4, D5) tạo cảm giác khải hoàn.
            double[] notes = { 293.66, 369.99, 440.00, 587.33 };
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double sum = 0;
                // Rải từng nốt cách nhau 140ms, thêm hài bậc hai (0.35) cho âm sắc chuông đồng rạng rỡ.
                for (int k = 0; k < notes.Length; k++)
                {
                    double dt = t - k * 0.14;
                    if (dt > 0)
                    {
                        double tone = Math.Sin(2 * Math.PI * notes[k] * dt) + 0.35 * Math.Sin(2 * Math.PI * notes[k] * 2.0 * dt);
                        sum += tone * Math.Exp(-dt * 2.1);
                    }
                }
                buf[i] = (float)sum;
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp âm thanh mở niêm phong hồ sơ: tiếng đóng dấu/bẻ sáp trầm kèm hợp âm tiết lộ C5 - G5.
        private static float[] SynthDossierUnseal(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                // Cú dội trầm quét từ 270 Hz xuống 90 Hz khi dấu sáp bung ra.
                double stamp = Math.Sin(2 * Math.PI * (90.0 + 180.0 * Math.Exp(-t * 32.0)) * t) * Math.Exp(-t * 16.0);
                // Hợp âm quãng năm (C5 + G5) vang lên sau 140ms báo hiệu nội dung được hé lộ.
                double reveal = t > 0.14 ? (Math.Sin(2 * Math.PI * 523.25 * t) + Math.Sin(2 * Math.PI * 783.99 * t)) * Math.Exp(-(t - 0.14) * 5.0) * 0.7 : 0.0;
                buf[i] = (float)(stamp + reveal);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp nhạc hiệu thất bại (Game Over) bằng chuỗi nốt thứ đi xuống đầy bi thương.
        private static float[] SynthGameOverSting(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            // Chuỗi 4 nốt đi xuống chậm rãi (A3, G#3, F3, D3) gợi cảm giác tuyệt vọng.
            double[] notes = { 220.0, 207.65, 174.61, 146.83 };
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double sum = 0;
                // Mỗi nốt vào sau nốt trước 240ms và tắt từ từ.
                for (int k = 0; k < notes.Length; k++)
                {
                    double dt = t - k * 0.24;
                    if (dt > 0)
                    {
                        sum += Math.Sin(2 * Math.PI * notes[k] * dt) * Math.Exp(-dt * 2.6);
                    }
                }
                buf[i] = (float)sum;
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // Tổng hợp hiệu ứng tua ngược về điểm lưu (Setpoint Rewind) với tần số quét tăng và quãng tám trầm.
        private static float[] SynthSetpointRewind(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double norm = t / s.durationSeconds;
                // Đường bao nửa sóng sin để âm thanh nở ra ở giữa rồi khép mượt.
                double env = Math.Sin(Math.PI * norm);
                // Cao độ kéo vút lên từ 293.66 Hz (D4) lên 733.66 Hz gợi hiệu ứng băng tua ngược.
                double f = 293.66 + 440.0 * norm;
                // Phối thêm một quãng tám phía dưới (f * 0.5) cho dày tiếng.
                buf[i] = (float)((Math.Sin(2 * Math.PI * f * t) + 0.5 * Math.Sin(2 * Math.PI * f * 0.5 * t)) * env);
            }
            // Trả về bộ đệm âm thanh.
            return buf;
        }

        // -------------------- Bộ lọc DSP & Trình ghi file WAV --------------------

        // Bộ lọc thông thấp RC bậc một tại chỗ: giữ tần số dưới cutoffHz và làm dịu phần cao.
        private static void LowPass(float[] buf, float cutoffHz)
        {
            // Tính hằng số thời gian RC và hệ số làm mượt alpha từ tần số cắt.
            float rc = 1f / (2f * Mathf.PI * cutoffHz);
            float dt = 1f / SampleRate;
            float alpha = dt / (rc + dt);
            float prev = buf[0];
            // Duyệt toàn bộ bộ đệm để cập nhật từng mẫu theo công thức hồi quy EMA.
            for (int i = 1; i < buf.Length; i++)
            {
                prev += alpha * (buf[i] - prev);
                buf[i] = prev;
            }
        }

        // Bộ lọc thông cao RC bậc một tại chỗ: loại bỏ tần số thấp dưới cutoffHz và giữ phần cao.
        private static void HighPass(float[] buf, float cutoffHz)
        {
            // Tính hằng số thời gian RC và hệ số lọc thông cao alpha.
            float rc = 1f / (2f * Mathf.PI * cutoffHz);
            float dt = 1f / SampleRate;
            float alpha = rc / (rc + dt);
            float prevOut = buf[0];
            float prevIn = buf[0];
            // Áp dụng sai phân đầu vào - đầu ra cho từng mẫu để triệt tiêu thành phần tần số thấp.
            for (int i = 1; i < buf.Length; i++)
            {
                float cur = buf[i];
                prevOut = alpha * (prevOut + cur - prevIn);
                prevIn = cur;
                buf[i] = prevOut;
            }
        }

        // Xử lý biên đầu-cuối: clip một lần được fade-out mượt; clip lặp được nối chéo (crossfade) để không có tiếng click.
        private static void ApplyLoopCrossfadeIfNeeded(float[] buf, bool loop)
        {
            int n = buf.Length;
            // Nếu không lặp: chỉ giảm dần âm lượng ở đoạn cuối (tối đa 441 mẫu ~ 10ms) rồi thoát.
            if (!loop)
            {
                int fadeOut = Mathf.Min(n / 8, 441);
                for (int i = 0; i < fadeOut; i++)
                {
                    buf[n - 1 - i] *= (float)i / fadeOut;
                }
                return;
            }

            // Nếu lặp: hòa trộn chéo phần đuôi vào phần đầu (tối đa 2205 mẫu ~ 50ms) để nối vòng liền mạch không bị tách tiếng.
            int xfade = Mathf.Min(n / 10, 2205);
            for (int i = 0; i < xfade; i++)
            {
                float w = (float)i / xfade;
                float mixed = buf[i] * w + buf[n - xfade + i] * (1f - w);
                buf[i] = mixed;
            }
            // Sao chép đoạn đầu đã trộn sang cuối bộ đệm để điểm cuối và điểm đầu khớp hoàn toàn.
            Array.Copy(buf, 0, buf, n - xfade, xfade);
        }

        // Chuẩn hóa biên độ đỉnh của toàn bộ bộ đệm về đúng giá trị targetPeak và kẹp an toàn trong [-0.98, 0.98].
        private static void NormalizePeak(float[] buf, float targetPeak)
        {
            // Tìm biên độ tuyệt đối lớn nhất trong mảng mẫu.
            float maxAbs = 0f;
            for (int i = 0; i < buf.Length; i++)
            {
                float a = Mathf.Abs(buf[i]);
                if (a > maxAbs) maxAbs = a;
            }
            // Nếu tín hiệu gần như im lặng hoàn toàn thì dừng để tránh chia cho 0 hoặc khuếch đại nhiễu nền.
            if (maxAbs < 0.0001f) return;
            // Tính hệ số nhân và áp dụng cho mọi mẫu kèm giới hạn chống méo tiếng.
            float scale = targetPeak / maxAbs;
            for (int i = 0; i < buf.Length; i++)
            {
                buf[i] = Mathf.Clamp(buf[i] * scale, -0.98f, 0.98f);
            }
        }

        // Ghi mảng mẫu float (-1..1) thành file .wav chuẩn RIFF/WAVE PCM 16-bit một kênh (mono).
        private static void WriteWav16Mono(string path, float[] samples, int sampleRate)
        {
            // Mở luồng ghi nhị phân và đảm bảo tự động đóng file sau khi ghi xong.
            using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                // Mỗi mẫu 16-bit chiếm 2 byte; mono nên byteRate = sampleRate * 2.
                int byteRate = sampleRate * 2;
                int dataSize = samples.Length * 2;

                // Ghi phần tiêu đề (header) chuẩn 44 byte của định dạng RIFF WAVE PCM.
                bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + dataSize);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                // Mã định dạng 1 = PCM không nén.
                bw.Write((short)1);
                // Số kênh 1 = Mono.
                bw.Write((short)1);
                bw.Write(sampleRate);
                bw.Write(byteRate);
                // Kích thước 1 khung mẫu (BlockAlign) = 2 byte.
                bw.Write((short)2);
                // Độ sâu bit (BitsPerSample) = 16 bit.
                bw.Write((short)16);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                bw.Write(dataSize);

                // Lượng tử hóa từng mẫu float sang số nguyên có dấu 16-bit (-32767..32767) rồi ghi ra file.
                for (int i = 0; i < samples.Length; i++)
                {
                    short val = (short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * 32767f);
                    bw.Write(val);
                }
            }
        }

        // Cấu hình thông số import âm thanh trong Unity (Streaming/Vorbis cho clip dài, DecompressOnLoad/PCM cho SFX ngắn).
        private static void ConfigureAudioImporter(string assetPath, bool isStreaming)
        {
            // Lấy AudioImporter ứng với đường dẫn asset; nếu không tìm thấy thì bỏ qua.
            AudioImporter importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (importer == null) return;

            // Thiết lập kiểu nạp, định dạng nén và chất lượng rồi ép chuyển về mono để tiết kiệm dung lượng.
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = isStreaming ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = isStreaming ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
            settings.quality = 0.85f;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = true;
            // Lưu thiết lập và reimport lại AudioClip để áp dụng thay đổi ngay.
            importer.SaveAndReimport();
        }
    }
}
