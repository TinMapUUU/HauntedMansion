using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using HauntedMansion.Audio;

namespace HauntedMansion.Editor
{
    /// <summary>
    /// Procedural dark-gothic WAV synthesizer that writes physical 16-bit mono PCM .wav files into Assets/_Game/Audio/
    /// and populates Assets/_Game/Resources/Audio/SoundLibrary.asset so the game has full 5-layer audio out of the box.
    /// Individual .wav/.ogg files can be swapped into SoundLibrarySO slots at any time without code changes.
    /// </summary>
    public static class HauntedMansionAudioGenerator
    {
        private const int SampleRate = 44100;
        private const string AudioRoot = "Assets/_Game/Audio";
        private const string ResourcesAudioDir = "Assets/_Game/Resources/Audio";
        private const string SoundLibraryAssetPath = "Assets/_Game/Resources/Audio/SoundLibrary.asset";

        [MenuItem("Tools/Haunted Mansion/Generate Procedural WAV Audio Library")]
        public static void GenerateAllAudioAssets()
        {
            Directory.CreateDirectory(AudioRoot + "/BGM");
            Directory.CreateDirectory(AudioRoot + "/Ambience");
            Directory.CreateDirectory(AudioRoot + "/SFX/World");
            Directory.CreateDirectory(AudioRoot + "/SFX/Boss");
            Directory.CreateDirectory(AudioRoot + "/SFX/Combat");
            Directory.CreateDirectory(AudioRoot + "/SFX/Events");
            Directory.CreateDirectory(AudioRoot + "/SFX/UI");
            Directory.CreateDirectory(ResourcesAudioDir);

            List<ClipSpec> specs = BuildSpecs();
            for (int i = 0; i < specs.Count; i++)
            {
                ClipSpec spec = specs[i];
                float[] samples = spec.synth(spec);
                ApplyLoopCrossfadeIfNeeded(samples, spec.loop);
                NormalizePeak(samples, spec.peak);
                WriteWav16Mono(spec.assetPath, samples, SampleRate);
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            SoundLibrarySO library = AssetDatabase.LoadAssetAtPath<SoundLibrarySO>(SoundLibraryAssetPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<SoundLibrarySO>();
                AssetDatabase.CreateAsset(library, SoundLibraryAssetPath);
            }

            for (int i = 0; i < specs.Count; i++)
            {
                ClipSpec spec = specs[i];
                ConfigureAudioImporter(spec.assetPath, spec.durationSeconds > 3.5f);
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(spec.assetPath);
                if (clip == null)
                {
                    Debug.LogError($"[HauntedMansionAudioGenerator] Failed to load generated AudioClip: {spec.assetPath}");
                    continue;
                }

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

            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[HauntedMansionAudioGenerator] Generated {specs.Count} .wav audio assets and updated {SoundLibraryAssetPath}.");
        }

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

        private static ClipSpec Make(
            SoundId id, string subFolder, float dur, float vol,
            bool loop, float cooldown, float pitchMin, float pitchMax,
            Func<ClipSpec, float[]> synth, float peak = 0.84f)
        {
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

        private static List<ClipSpec> BuildSpecs()
        {
            return new List<ClipSpec>
            {
                // Layer 1: BGM & Ambience
                Make(SoundId.Bgm_Title, "BGM", 12.0f, 0.55f, true, 0f, 1f, 1f, SynthBgmTitle, 0.72f),
                Make(SoundId.Bgm_Exploration, "BGM", 12.0f, 0.48f, true, 0f, 1f, 1f, SynthBgmExploration, 0.68f),
                Make(SoundId.Bgm_Haunt_Maniac, "BGM", 8.0f, 0.58f, true, 0f, 1f, 1f, SynthBgmHauntManiac, 0.78f),
                Make(SoundId.Bgm_Haunt_Ghost, "BGM", 8.0f, 0.56f, true, 0f, 1f, 1f, SynthBgmHauntGhost, 0.74f),
                Make(SoundId.Amb_MansionWind, "Ambience", 8.0f, 0.34f, true, 0f, 1f, 1f, SynthAmbienceWind, 0.55f),
                Make(SoundId.Sfx_Heartbeat_Low, "SFX/Boss", 1.10f, 0.75f, true, 0f, 1f, 1f, s => SynthHeartbeat(s, false), 0.86f),
                Make(SoundId.Sfx_Heartbeat_Fast, "SFX/Boss", 0.62f, 0.90f, true, 0f, 1f, 1f, s => SynthHeartbeat(s, true), 0.90f),

                // Layer 2: World, Doors, Rooms & Footsteps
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

                // Layer 3: Boss & Scenario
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

                // Layer 4: Combat & Dice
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

                // Layer 5: Events, Hazards, Items & UI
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

        // -------------------- Synthesis Helpers --------------------

        private static float[] Alloc(ClipSpec s, out int n)
        {
            n = Mathf.Max(256, Mathf.RoundToInt(s.durationSeconds * SampleRate));
            return new float[n];
        }

        private static float[] SynthBgmTitle(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            // D minor Gothic pipe-organ pad (D2, A2, F3, A3, C#4 subtle) + music-box arpeggio
            double[] notes = { 146.83, 174.61, 220.00, 277.18, 220.00, 174.61, 293.66, 220.00 };
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double drone = Math.Sin(2 * Math.PI * 73.42 * t) * 0.45
                             + Math.Sin(2 * Math.PI * 110.0 * t) * 0.26
                             + Math.Sin(2 * Math.PI * 146.83 * t) * 0.22
                             + Math.Sin(2 * Math.PI * 174.61 * t) * 0.14;
                double swell = 0.72 + 0.28 * Math.Sin(2 * Math.PI * t / 4.0);
                double beatDur = 1.5;
                int step = (int)(t / beatDur) % notes.Length;
                double localT = t % beatDur;
                double arpEnv = Math.Exp(-localT * 3.8) * Math.Min(1.0, localT / 0.015);
                double f = notes[step];
                double bell = (Math.Sin(2 * Math.PI * f * t) + 0.35 * Math.Sin(2 * Math.PI * f * 2.0 * t)) * arpEnv * 0.25;
                buf[i] = (float)(drone * swell * 0.65 + bell);
            }
            LowPass(buf, 2200f);
            return buf;
        }

        private static float[] SynthBgmExploration(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            double[] scale = { 146.83, 164.81, 174.61, 220.00, 233.08, 293.66 };
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double pulse = 0.55 + 0.45 * Math.Sin(2 * Math.PI * t / 3.0);
                double sub = (Math.Sin(2 * Math.PI * 73.42 * t) * 0.4 + Math.Sin(2 * Math.PI * 110.0 * t) * 0.2) * pulse;
                double stepT = t % 2.0;
                int idx = ((int)(t / 2.0) * 5) % scale.Length;
                double pluckEnv = Math.Exp(-stepT * 2.6) * Math.Min(1.0, stepT / 0.01);
                double f = scale[idx];
                double pluck = (Math.Sin(2 * Math.PI * f * t) * 0.7 + Math.Sin(2 * Math.PI * f * 3.0 * t) * 0.12) * pluckEnv * 0.28;
                double air = (rng.NextDouble() * 2.0 - 1.0) * 0.02;
                buf[i] = (float)(sub + pluck + air);
            }
            LowPass(buf, 1900f);
            return buf;
        }

        private static float[] SynthBgmHauntManiac(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double beat = t % 0.5; // 120 BPM heavy chase pulse
                double thumpEnv = Math.Exp(-beat * 14.0);
                double thumpFreq = 48.0 + 95.0 * Math.Exp(-beat * 28.0);
                double thump = Math.Sin(2 * Math.PI * thumpFreq * beat) * thumpEnv * 0.65;
                double bass = (Math.Sin(2 * Math.PI * 65.41 * t) + 0.5 * Math.Sin(2 * Math.PI * 130.81 * t)) * 0.30;
                double offbeat = ((t % 0.5) > 0.25 && (t % 0.5) < 0.30) ? (rng.NextDouble() * 2 - 1) * 0.22 : 0.0;
                double tension = Math.Sin(2 * Math.PI * 196.0 * t + 0.4 * Math.Sin(2 * Math.PI * 5.0 * t)) * 0.10;
                buf[i] = (float)(thump + bass + offbeat + tension);
            }
            LowPass(buf, 2600f);
            return buf;
        }

        private static float[] SynthBgmHauntGhost(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double vib = Math.Sin(2 * Math.PI * 3.8 * t) * 7.0;
                double theremin = Math.Sin(2 * Math.PI * (440.0 + 60.0 * Math.Sin(2 * Math.PI * t / 4.0) + vib) * t) * 0.18;
                double tritone = Math.Sin(2 * Math.PI * 110.0 * t) * 0.32 + Math.Sin(2 * Math.PI * 155.56 * t) * 0.24;
                double sub = Math.Sin(2 * Math.PI * 55.0 * t) * 0.38;
                double shimmer = Math.Sin(2 * Math.PI * 659.25 * t) * (0.08 + 0.07 * Math.Sin(2 * Math.PI * t / 2.0));
                buf[i] = (float)(sub + tritone * 0.7 + theremin + shimmer);
            }
            LowPass(buf, 2400f);
            return buf;
        }

        private static float[] SynthAmbienceWind(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double mod = 0.45 + 0.55 * (0.5 + 0.5 * Math.Sin(2 * Math.PI * t / 4.0));
                buf[i] = (float)((rng.NextDouble() * 2.0 - 1.0) * mod);
            }
            LowPass(buf, 680f);
            HighPass(buf, 110f);
            return buf;
        }

        private static float[] SynthHeartbeat(ClipSpec s, bool fast)
        {
            float[] buf = Alloc(s, out int n);
            double secondHit = fast ? 0.21 : 0.27;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env1 = Math.Exp(-t * 18.0) * Math.Min(1.0, t / 0.008);
                double lub = Math.Sin(2 * Math.PI * (52.0 + 35.0 * Math.Exp(-t * 32.0)) * t) * env1;
                double dt2 = t - secondHit;
                double dub = 0.0;
                if (dt2 > 0)
                {
                    double env2 = Math.Exp(-dt2 * 22.0) * Math.Min(1.0, dt2 / 0.008);
                    dub = Math.Sin(2 * Math.PI * (46.0 + 28.0 * Math.Exp(-dt2 * 36.0)) * dt2) * env2 * 0.78;
                }
                buf[i] = (float)(lub + dub);
            }
            LowPass(buf, 220f);
            return buf;
        }

        private static float[] SynthFootstep(ClipSpec s, bool stone)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * (stone ? 36.0 : 28.0)) * Math.Min(1.0, t / 0.003);
                double body = Math.Sin(2 * Math.PI * (stone ? 185.0 : 120.0) * t) * 0.55;
                double grit = (rng.NextDouble() * 2 - 1) * (stone ? 0.65 : 0.35);
                buf[i] = (float)((body + grit) * env);
            }
            LowPass(buf, stone ? 2400f : 950f);
            return buf;
        }

        private static float[] SynthDoorCreak(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double norm = t / s.durationSeconds;
                double env = Math.Sin(Math.PI * norm);
                double f = 140.0 + 180.0 * Math.Sin(norm * Math.PI * 1.4) + 35.0 * Math.Sin(2 * Math.PI * 22.0 * t);
                phase += 2 * Math.PI * f / SampleRate;
                double creak = Math.Tanh(2.4 * Math.Sin(phase)) * (0.65 + 0.35 * Math.Sin(2 * Math.PI * 28.0 * t));
                buf[i] = (float)(creak * env);
            }
            HighPass(buf, 160f);
            LowPass(buf, 2200f);
            return buf;
        }

        private static float[] SynthDoorSlam(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double thud = Math.Sin(2 * Math.PI * (55.0 + 130.0 * Math.Exp(-t * 28.0)) * t) * Math.Exp(-t * 9.0);
                double crack = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 24.0) * 0.6;
                buf[i] = (float)(thud + crack);
            }
            LowPass(buf, 1400f);
            return buf;
        }

        private static float[] SynthWoodClick(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 42.0);
                buf[i] = (float)((Math.Sin(2 * Math.PI * 520.0 * t) + 0.4 * Math.Sin(2 * Math.PI * 980.0 * t)) * env);
            }
            return buf;
        }

        private static float[] SynthRoomPlaceThud(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double sub = Math.Sin(2 * Math.PI * (65.0 + 80.0 * Math.Exp(-t * 25.0)) * t) * Math.Exp(-t * 11.0);
                double stone = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 22.0) * 0.4;
                buf[i] = (float)(sub + stone);
            }
            LowPass(buf, 1100f);
            return buf;
        }

        private static float[] SynthLatchConnect(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double e1 = Math.Exp(-t * 36.0);
                double e2 = t > 0.08 ? Math.Exp(-(t - 0.08) * 32.0) : 0.0;
                buf[i] = (float)(Math.Sin(2 * Math.PI * 660.0 * t) * e1 * 0.5 + Math.Sin(2 * Math.PI * 880.0 * t) * e2 * 0.7);
            }
            return buf;
        }

        private static float[] SynthInvalidBuzz(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 9.0) * Math.Min(1.0, t / 0.01);
                buf[i] = (float)((Math.Sin(2 * Math.PI * 155.0 * t) + Math.Sin(2 * Math.PI * 164.0 * t)) * 0.5 * env);
            }
            return buf;
        }

        private static float[] SynthWallSeal(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 10.0);
                double scrape = (rng.NextDouble() * 2 - 1) * 0.5 + Math.Sin(2 * Math.PI * 92.0 * t) * 0.6;
                buf[i] = (float)(scrape * env);
            }
            LowPass(buf, 850f);
            return buf;
        }

        private static float[] SynthMansionLockdown(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double slam = Math.Sin(2 * Math.PI * (42.0 + 70.0 * Math.Exp(-t * 15.0)) * t) * Math.Exp(-t * 3.5);
                double metal = (Math.Sin(2 * Math.PI * 240.0 * t) + Math.Sin(2 * Math.PI * 365.0 * t)) * Math.Exp(-t * 5.0) * 0.35;
                double grind = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 4.5) * 0.25;
                buf[i] = (float)(slam + metal + grind);
            }
            LowPass(buf, 2200f);
            return buf;
        }

        private static float[] SynthRoomDiscover(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 4.2) * Math.Min(1.0, t / 0.02);
                double chord = Math.Sin(2 * Math.PI * 440.0 * t) * 0.45 + Math.Sin(2 * Math.PI * 523.25 * t) * 0.40 + Math.Sin(2 * Math.PI * 659.25 * t) * 0.30;
                buf[i] = (float)(chord * env);
            }
            return buf;
        }

        private static float[] SynthHauntTrigger(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double thunder = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 2.8) * 0.65;
                double gong = (Math.Sin(2 * Math.PI * 98.0 * t) + 0.6 * Math.Sin(2 * Math.PI * 146.8 * t) + 0.4 * Math.Sin(2 * Math.PI * 207.6 * t)) * Math.Exp(-t * 2.2);
                buf[i] = (float)(thunder + gong);
            }
            LowPass(buf, 2400f);
            return buf;
        }

        private static float[] SynthManiacStep(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 14.0);
                double heavy = Math.Sin(2 * Math.PI * (52.0 + 60.0 * Math.Exp(-t * 25.0)) * t);
                double grit = (rng.NextDouble() * 2 - 1) * 0.28;
                buf[i] = (float)((heavy + grit) * env);
            }
            LowPass(buf, 600f);
            return buf;
        }

        private static float[] SynthManiacRoar(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Sin(Math.PI * (t / s.durationSeconds));
                double f = 135.0 - 55.0 * (t / s.durationSeconds) + 12.0 * Math.Sin(2 * Math.PI * 18.0 * t);
                phase += 2 * Math.PI * f / SampleRate;
                double growl = Math.Tanh(3.2 * Math.Sin(phase)) + (rng.NextDouble() * 2 - 1) * 0.35;
                buf[i] = (float)(growl * env);
            }
            LowPass(buf, 1450f);
            return buf;
        }

        private static float[] SynthGhostWhisper(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Sin(Math.PI * (t / s.durationSeconds));
                double airy = (rng.NextDouble() * 2 - 1) * 0.55;
                double eerie = Math.Sin(2 * Math.PI * (560.0 - 120.0 * (t / s.durationSeconds)) * t) * 0.35;
                buf[i] = (float)((airy + eerie) * env);
            }
            HighPass(buf, 420f);
            LowPass(buf, 3200f);
            return buf;
        }

        private static float[] SynthGhostSnuff(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 4.5) * Math.Min(1.0, t / 0.03);
                double wind = (rng.NextDouble() * 2 - 1) * 0.8;
                double sweep = Math.Sin(2 * Math.PI * (340.0 - 220.0 * (t / s.durationSeconds)) * t) * 0.35;
                buf[i] = (float)((wind + sweep) * env);
            }
            LowPass(buf, 1600f);
            return buf;
        }

        private static float[] SynthAmbushSting(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 4.5) * Math.Min(1.0, t / 0.006);
                double screech = Math.Sin(2 * Math.PI * 587.3 * t) + Math.Sin(2 * Math.PI * 622.25 * t) + Math.Sin(2 * Math.PI * 117.0 * t);
                buf[i] = (float)(Math.Tanh(screech * 0.8) * env);
            }
            return buf;
        }

        private static float[] SynthMinionSpawn(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 5.0) * Math.Min(1.0, t / 0.02);
                double f = 220.0 + 380.0 * (t / s.durationSeconds);
                buf[i] = (float)((Math.Sin(2 * Math.PI * f * t) + 0.5 * Math.Sin(2 * Math.PI * f * 1.414 * t)) * env);
            }
            return buf;
        }

        private static float[] SynthMinionSacrifice(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 4.0) * Math.Min(1.0, t / 0.02);
                double f = 680.0 - 460.0 * (t / s.durationSeconds);
                buf[i] = (float)((Math.Sin(2 * Math.PI * f * t) + 0.6 * Math.Sin(2 * Math.PI * 110.0 * t)) * env);
            }
            return buf;
        }

        private static float[] SynthMetalClank(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 24.0);
                double m = Math.Sin(2 * Math.PI * 390.0 * t) + Math.Sin(2 * Math.PI * 612.0 * t) + Math.Sin(2 * Math.PI * 945.0 * t);
                buf[i] = (float)(m * env);
            }
            return buf;
        }

        private static float[] SynthLeverPull(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double clunk = Math.Sin(2 * Math.PI * 190.0 * t) * Math.Exp(-t * 18.0);
                double snap = (t > 0.20) ? Math.Sin(2 * Math.PI * 820.0 * t) * Math.Exp(-(t - 0.20) * 28.0) : 0.0;
                buf[i] = (float)(clunk + snap * 0.9);
            }
            return buf;
        }

        private static float[] SynthChandelierFall(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double norm = t / s.durationSeconds;
                double f = 780.0 - 520.0 * norm;
                phase += 2 * Math.PI * f / SampleRate;
                double whistle = Math.Sin(phase) * 0.45 + (rng.NextDouble() * 2 - 1) * 0.45;
                buf[i] = (float)(whistle * Math.Min(1.0, norm * 4.0));
            }
            return buf;
        }

        private static float[] SynthChandelierCrash(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double impact = Math.Sin(2 * Math.PI * (45.0 + 160.0 * Math.Exp(-t * 25.0)) * t) * Math.Exp(-t * 4.0);
                double glass = (Math.Sin(2 * Math.PI * 1450.0 * t) + Math.Sin(2 * Math.PI * 2230.0 * t) + Math.Sin(2 * Math.PI * 3190.0 * t)) * Math.Exp(-t * 7.5) * 0.45;
                double iron = (Math.Sin(2 * Math.PI * 265.0 * t) + Math.Sin(2 * Math.PI * 425.0 * t)) * Math.Exp(-t * 5.0) * 0.5;
                double debris = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 5.5) * 0.7;
                buf[i] = (float)(impact + glass + iron + debris);
            }
            return buf;
        }

        private static float[] SynthMirrorFail(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 7.5);
                buf[i] = (float)((Math.Sin(2 * Math.PI * 415.0 * t) + Math.Sin(2 * Math.PI * 587.0 * t)) * env);
            }
            return buf;
        }

        private static float[] SynthMirrorRitualBanish(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double norm = t / s.durationSeconds;
                double portal = Math.Sin(2 * Math.PI * (110.0 + 330.0 * norm) * t) * Math.Exp(-t * 1.8);
                double choir = (Math.Sin(2 * Math.PI * 523.25 * t) + Math.Sin(2 * Math.PI * 659.25 * t)) * Math.Exp(-t * 2.2) * 0.5;
                double burst = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 4.0) * 0.35;
                buf[i] = (float)(portal + choir + burst);
            }
            return buf;
        }

        private static float[] SynthDiceShakeLoop(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            double[] clicks = { 0.04, 0.11, 0.19, 0.27, 0.35, 0.44 };
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double sum = 0.0;
                for (int c = 0; c < clicks.Length; c++)
                {
                    double dt = t - clicks[c];
                    if (dt >= 0 && dt < 0.045)
                    {
                        double e = Math.Exp(-dt * 95.0);
                        sum += (Math.Sin(2 * Math.PI * (760.0 + c * 90.0) * dt) * 0.65 + (rng.NextDouble() * 2 - 1) * 0.35) * e;
                    }
                }
                buf[i] = (float)sum;
            }
            return buf;
        }

        private static float[] SynthWhoosh(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Sin(Math.PI * (t / s.durationSeconds));
                buf[i] = (float)((rng.NextDouble() * 2 - 1) * env);
            }
            LowPass(buf, 1800f);
            HighPass(buf, 280f);
            return buf;
        }

        private static float[] SynthDiceBounce(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 58.0);
                buf[i] = (float)((Math.Sin(2 * Math.PI * 820.0 * t) + 0.5 * Math.Sin(2 * Math.PI * 1450.0 * t)) * env);
            }
            return buf;
        }

        private static float[] SynthChime(ClipSpec s, bool win)
        {
            float[] buf = Alloc(s, out int n);
            double f1 = win ? 523.25 : 311.13;
            double f2 = win ? 659.25 : 233.08;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double e1 = Math.Exp(-t * 9.0);
                double e2 = t > 0.11 ? Math.Exp(-(t - 0.11) * 8.0) : 0.0;
                buf[i] = (float)(Math.Sin(2 * Math.PI * f1 * t) * e1 * 0.65 + Math.Sin(2 * Math.PI * f2 * t) * e2 * 0.85);
            }
            return buf;
        }

        private static float[] SynthRevolverCock(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double c1 = Math.Sin(2 * Math.PI * 1650.0 * t) * Math.Exp(-t * 65.0);
                double c2 = t > 0.09 ? Math.Sin(2 * Math.PI * 2200.0 * t) * Math.Exp(-(t - 0.09) * 55.0) : 0.0;
                buf[i] = (float)(c1 + c2);
            }
            return buf;
        }

        private static float[] SynthGunShot(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double crack = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 18.0);
                double punch = Math.Sin(2 * Math.PI * (75.0 + 380.0 * Math.Exp(-t * 55.0)) * t) * Math.Exp(-t * 14.0);
                buf[i] = (float)(crack * 0.85 + punch);
            }
            LowPass(buf, 4200f);
            return buf;
        }

        private static float[] SynthSaltHitGhost(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double sizzle = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 8.0) * 0.65;
                double wail = Math.Sin(2 * Math.PI * (740.0 - 420.0 * (t / s.durationSeconds)) * t) * Math.Exp(-t * 6.0) * 0.65;
                buf[i] = (float)(sizzle + wail);
            }
            return buf;
        }

        private static float[] SynthRicochet(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double norm = t / s.durationSeconds;
                double f = 2200.0 * Math.Exp(-norm * 1.4) + 520.0;
                phase += 2 * Math.PI * f / SampleRate;
                double ping = Math.Sin(phase) * Math.Exp(-t * 7.5);
                double clang = Math.Sin(2 * Math.PI * 1120.0 * t) * Math.Exp(-t * 16.0) * 0.5;
                buf[i] = (float)(ping + clang);
            }
            return buf;
        }

        private static float[] SynthSanityWave(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 6.5) * Math.Min(1.0, t / 0.015);
                double f = 320.0 + 480.0 * Math.Exp(-t * 8.0);
                buf[i] = (float)((Math.Sin(2 * Math.PI * f * t) + 0.45 * Math.Sin(2 * Math.PI * f * 1.5 * t)) * env);
            }
            return buf;
        }

        private static float[] SynthSlashHit(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double rip = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 16.0) * 0.8;
                double body = Math.Sin(2 * Math.PI * (90.0 + 240.0 * Math.Exp(-t * 28.0)) * t) * Math.Exp(-t * 12.0);
                buf[i] = (float)(rip + body);
            }
            LowPass(buf, 3400f);
            return buf;
        }

        private static float[] SynthSpectralHit(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 6.0);
                double chill = Math.Sin(2 * Math.PI * 195.0 * t) * 0.55 + Math.Sin(2 * Math.PI * 292.0 * t) * 0.45 + (rng.NextDouble() * 2 - 1) * 0.35;
                buf[i] = (float)(chill * env);
            }
            return buf;
        }

        private static float[] SynthArmorClang(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 12.0);
                double plate = Math.Sin(2 * Math.PI * 520.0 * t) + 0.7 * Math.Sin(2 * Math.PI * 845.0 * t) + 0.4 * Math.Sin(2 * Math.PI * 1390.0 * t);
                buf[i] = (float)(plate * env);
            }
            return buf;
        }

        private static float[] SynthDropClatter(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double p1 = Math.Sin(2 * Math.PI * 980.0 * t) * Math.Exp(-t * 32.0);
                double p2 = t > 0.08 ? Math.Sin(2 * Math.PI * 760.0 * t) * Math.Exp(-(t - 0.08) * 35.0) : 0.0;
                double p3 = t > 0.16 ? Math.Sin(2 * Math.PI * 610.0 * t) * Math.Exp(-(t - 0.16) * 40.0) : 0.0;
                buf[i] = (float)(p1 + p2 * 0.7 + p3 * 0.45);
            }
            return buf;
        }

        private static float[] SynthStunDaze(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 5.2);
                double warble = Math.Sin(2 * Math.PI * (620.0 + 45.0 * Math.Sin(2 * Math.PI * 12.0 * t)) * t);
                buf[i] = (float)(warble * env);
            }
            return buf;
        }

        private static float[] SynthSoulSiphon(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double norm = t / s.durationSeconds;
                double env = Math.Sin(Math.PI * norm);
                double f = 220.0 + 520.0 * norm * norm;
                buf[i] = (float)((Math.Sin(2 * Math.PI * f * t) + 0.5 * Math.Sin(2 * Math.PI * f * 1.5 * t)) * env);
            }
            return buf;
        }

        private static float[] SynthParchment(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Sin(Math.PI * (t / s.durationSeconds));
                buf[i] = (float)((rng.NextDouble() * 2 - 1) * env);
            }
            HighPass(buf, 1100f);
            LowPass(buf, 4800f);
            return buf;
        }

        private static float[] SynthEventSting(ClipSpec s, bool good)
        {
            float[] buf = Alloc(s, out int n);
            double[] notes = good ? new[] { 440.0, 554.37, 659.25 } : new[] { 311.13, 277.18, 220.0 };
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double sum = 0;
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
            return buf;
        }

        private static float[] SynthSpikeTrap(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double spring = Math.Sin(2 * Math.PI * 1240.0 * t) * Math.Exp(-t * 15.0) * 0.6;
                double bite = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 20.0) * 0.7;
                buf[i] = (float)(spring + bite);
            }
            return buf;
        }

        private static float[] SynthToxicBurst(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double puff = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 6.5);
                double bubble = Math.Sin(2 * Math.PI * (280.0 + 90.0 * Math.Sin(2 * Math.PI * 15.0 * t)) * t) * Math.Exp(-t * 7.5) * 0.45;
                buf[i] = (float)(puff * 0.75 + bubble);
            }
            LowPass(buf, 2200f);
            return buf;
        }

        private static float[] SynthWoodSnap(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double snap1 = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 32.0);
                double snap2 = t > 0.09 ? (rng.NextDouble() * 2 - 1) * Math.Exp(-(t - 0.09) * 24.0) : 0.0;
                double thud = Math.Sin(2 * Math.PI * 140.0 * t) * Math.Exp(-t * 14.0);
                buf[i] = (float)(snap1 + snap2 * 0.8 + thud * 0.6);
            }
            return buf;
        }

        private static float[] SynthChestOpen(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double latch = Math.Sin(2 * Math.PI * 920.0 * t) * Math.Exp(-t * 35.0);
                double chime = t > 0.12 ? (Math.Sin(2 * Math.PI * 587.3 * t) + Math.Sin(2 * Math.PI * 880.0 * t)) * Math.Exp(-(t - 0.12) * 8.0) * 0.7 : 0.0;
                buf[i] = (float)(latch + chime);
            }
            return buf;
        }

        private static float[] SynthPickupSparkle(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double e1 = Math.Exp(-t * 14.0);
                double e2 = t > 0.08 ? Math.Exp(-(t - 0.08) * 11.0) : 0.0;
                buf[i] = (float)(Math.Sin(2 * Math.PI * 784.0 * t) * e1 * 0.6 + Math.Sin(2 * Math.PI * 1174.66 * t) * e2 * 0.8);
            }
            return buf;
        }

        private static float[] SynthClueMystery(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            double[] notes = { 392.0, 493.88, 587.33, 739.99 };
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double sum = 0;
                for (int k = 0; k < notes.Length; k++)
                {
                    double dt = t - k * 0.09;
                    if (dt > 0) sum += Math.Sin(2 * Math.PI * notes[k] * dt) * Math.Exp(-dt * 5.0);
                }
                buf[i] = (float)sum;
            }
            return buf;
        }

        private static float[] SynthBookOpen(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            System.Random rng = new System.Random((int)s.id);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double thud = Math.Sin(2 * Math.PI * 135.0 * t) * Math.Exp(-t * 22.0);
                double page = (rng.NextDouble() * 2 - 1) * Math.Exp(-t * 12.0) * 0.45;
                buf[i] = (float)(thud + page);
            }
            return buf;
        }

        private static float[] SynthUiClick(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                buf[i] = (float)(Math.Sin(2 * Math.PI * 1150.0 * t) * Math.Exp(-t * 68.0));
            }
            return buf;
        }

        private static float[] SynthUiHover(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                buf[i] = (float)(Math.Sin(2 * Math.PI * 820.0 * t) * Math.Exp(-t * 95.0));
            }
            return buf;
        }

        private static float[] SynthVictorySting(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            double[] notes = { 293.66, 369.99, 440.00, 587.33 }; // D Major triumphant chord
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double sum = 0;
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
            return buf;
        }

        private static float[] SynthDossierUnseal(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double stamp = Math.Sin(2 * Math.PI * (90.0 + 180.0 * Math.Exp(-t * 32.0)) * t) * Math.Exp(-t * 16.0);
                double reveal = t > 0.14 ? (Math.Sin(2 * Math.PI * 523.25 * t) + Math.Sin(2 * Math.PI * 783.99 * t)) * Math.Exp(-(t - 0.14) * 5.0) * 0.7 : 0.0;
                buf[i] = (float)(stamp + reveal);
            }
            return buf;
        }

        private static float[] SynthGameOverSting(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            double[] notes = { 220.0, 207.65, 174.61, 146.83 }; // Descending tragic minor
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double sum = 0;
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
            return buf;
        }

        private static float[] SynthSetpointRewind(ClipSpec s)
        {
            float[] buf = Alloc(s, out int n);
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / SampleRate;
                double norm = t / s.durationSeconds;
                double env = Math.Sin(Math.PI * norm);
                double f = 293.66 + 440.0 * norm;
                buf[i] = (float)((Math.Sin(2 * Math.PI * f * t) + 0.5 * Math.Sin(2 * Math.PI * f * 0.5 * t)) * env);
            }
            return buf;
        }

        // -------------------- DSP Filters & WAV Writer --------------------

        private static void LowPass(float[] buf, float cutoffHz)
        {
            float rc = 1f / (2f * Mathf.PI * cutoffHz);
            float dt = 1f / SampleRate;
            float alpha = dt / (rc + dt);
            float prev = buf[0];
            for (int i = 1; i < buf.Length; i++)
            {
                prev += alpha * (buf[i] - prev);
                buf[i] = prev;
            }
        }

        private static void HighPass(float[] buf, float cutoffHz)
        {
            float rc = 1f / (2f * Mathf.PI * cutoffHz);
            float dt = 1f / SampleRate;
            float alpha = rc / (rc + dt);
            float prevOut = buf[0];
            float prevIn = buf[0];
            for (int i = 1; i < buf.Length; i++)
            {
                float cur = buf[i];
                prevOut = alpha * (prevOut + cur - prevIn);
                prevIn = cur;
                buf[i] = prevOut;
            }
        }

        private static void ApplyLoopCrossfadeIfNeeded(float[] buf, bool loop)
        {
            int n = buf.Length;
            if (!loop)
            {
                int fadeOut = Mathf.Min(n / 8, 441);
                for (int i = 0; i < fadeOut; i++)
                {
                    buf[n - 1 - i] *= (float)i / fadeOut;
                }
                return;
            }

            // Crossfade tail into head for click-free seamless loops
            int xfade = Mathf.Min(n / 10, 2205);
            for (int i = 0; i < xfade; i++)
            {
                float w = (float)i / xfade;
                float mixed = buf[i] * w + buf[n - xfade + i] * (1f - w);
                buf[i] = mixed;
            }
            Array.Copy(buf, 0, buf, n - xfade, xfade);
        }

        private static void NormalizePeak(float[] buf, float targetPeak)
        {
            float maxAbs = 0f;
            for (int i = 0; i < buf.Length; i++)
            {
                float a = Mathf.Abs(buf[i]);
                if (a > maxAbs) maxAbs = a;
            }
            if (maxAbs < 0.0001f) return;
            float scale = targetPeak / maxAbs;
            for (int i = 0; i < buf.Length; i++)
            {
                buf[i] = Mathf.Clamp(buf[i] * scale, -0.98f, 0.98f);
            }
        }

        private static void WriteWav16Mono(string path, float[] samples, int sampleRate)
        {
            using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write))
            using (BinaryWriter bw = new BinaryWriter(fs))
            {
                int byteRate = sampleRate * 2;
                int dataSize = samples.Length * 2;

                bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + dataSize);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(sampleRate);
                bw.Write(byteRate);
                bw.Write((short)2); // BlockAlign
                bw.Write((short)16); // BitsPerSample
                bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                bw.Write(dataSize);

                for (int i = 0; i < samples.Length; i++)
                {
                    short val = (short)Mathf.RoundToInt(Mathf.Clamp(samples[i], -1f, 1f) * 32767f);
                    bw.Write(val);
                }
            }
        }

        private static void ConfigureAudioImporter(string assetPath, bool isStreaming)
        {
            AudioImporter importer = AssetImporter.GetAtPath(assetPath) as AudioImporter;
            if (importer == null) return;

            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = isStreaming ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = isStreaming ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
            settings.quality = 0.85f;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = true;
            importer.SaveAndReimport();
        }
    }
}
