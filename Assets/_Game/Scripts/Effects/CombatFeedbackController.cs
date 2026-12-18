using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using HauntedMansion.Audio;
using HauntedMansion.Combat;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Player;
using HauntedMansion.UI;

namespace HauntedMansion.Effects
{
    /// <summary>
    /// Executes Beat 2 ("Action Beat") of the 2-beat combat flow immediately after DiceTrayOverlayView closes:
    /// - Player -> Monster: Muzzle flash + Light2D pulse, unlit bullet tracer across rooms, silver salt burst (Ghost/Minion)
    ///   vs metallic ricochet sparks + "MIỄN NHIỄM ĐẠN!" (Maniac), knockback slide, stun indicator, defeat dissolve.
    /// - Monster -> Player: Crimson slash (Maniac) / spectral wave (Ghost/Minion), player hit-flash & recoil,
    ///   stat-colored edge vignette pulse, camera shake, Armor block sparks, dropped item burst, Ghost soul-drain orb.
    /// All world-space VFX use Unlit material on Sorting Layer "Foreground" (order 18-24) so GlobalLight2D_Night never hides them.
    /// </summary>
    public class CombatFeedbackController : MonoBehaviour // Lớp điều phối hiệu ứng chiến đấu (rung camera, chớp sáng, hạt vỡ và slow-motion).
    {
        public static CombatFeedbackController Instance { get; private set; } // Thuộc tính Singleton cung cấp điểm truy cập duy nhất cho hiệu ứng chiến đấu.

        private const string CombatBeatLockId = "CombatActionBeat"; // Tên khóa dùng tạm chặn nhập liệu trong lúc chạy nhịp hiệu ứng đòn đánh.

        private static Sprite softDiscSprite; // Lưu đệm sprite đĩa tròn mờ vẽ bằng code cho hiệu ứng hào quang.
        private static Sprite starSparkSprite; // Lưu đệm sprite tia sáng ngôi sao vẽ bằng code cho tia lửa va chạm.
        private static Sprite slashArcSprite; // Lưu đệm sprite vệt chém vòng cung vẽ bằng code cho đòn cận chiến.

        public bool IsPlayingBeat { get; private set; } // Cờ báo hiệu hiện có chuỗi hiệu ứng đòn đánh nào đang chạy hay không.

        public static void SetInstance(CombatFeedbackController inst) // Hàm gán thể hiện Singleton chủ động (hữu ích khi khởi tạo qua code hoặc test).
        {
            Instance = inst; // Cập nhật biến tĩnh Instance trỏ tới bộ điều khiển vừa truyền vào.
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            ModalInputLock.Release(CombatBeatLockId);
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void PlayDuelActionBeat(DuelResult result, Action onComplete = null)
        {
            if (!Application.isPlaying || !gameObject.activeInHierarchy)
            {
                if (result.monsterRef != null)
                {
                    if (result.monsterDefeated) result.monsterRef.FinalizeDeferredDeathVisuals();
                    else result.monsterRef.SyncVisualToCurrentRoom();
                }
                onComplete?.Invoke();
                return;
            }

            StartCoroutine(DuelActionBeatRoutine(result, onComplete));
        }

        private IEnumerator DuelActionBeatRoutine(DuelResult result, Action onComplete)
        {
            IsPlayingBeat = true;
            ModalInputLock.Acquire(CombatBeatLockId);

            try
            {
                Vector3 playerPos = result.playerWorldPos;
                Vector3 monsterStartPos = result.monsterWorldPosBeforeMove;
                Vector3 monsterEndPos = result.monsterWorldPosAfterMove;

                if (result.isPlayerWinner)
                {
                    // 1. Projectile / Attack Origin
                    if (result.usedGun)
                    {
                        AudioManager.Instance?.PlaySfx(SoundId.Sfx_Gun_ShotSalt);
                        SpawnMuzzleFlashAndLight(playerPos, monsterStartPos);
                        yield return StartCoroutine(AnimateBulletTracer(playerPos, monsterStartPos, 0.14f,
                            result.monsterType == MonsterType.Ghost
                                ? new Color(0.45f, 0.96f, 1.0f, 1f)
                                : new Color(1.0f, 0.88f, 0.36f, 1f)));
                    }
                    else
                    {
                        AudioManager.Instance?.PlaySfx(SoundId.Sfx_Hit_SanityWave);
                        yield return StartCoroutine(AnimateExpandingRing(playerPos, monsterStartPos, new Color(0.40f, 0.92f, 1f, 0.9f), 0.16f));
                    }

                    // 2. Impact on Boss/Minion
                    if (result.gunWasImmune)
                    {
                        AudioManager.Instance?.PlaySfx(SoundId.Sfx_Hit_RicochetImmune);
                        SpawnBurstParticles(monsterStartPos, new Color(1.0f, 0.72f, 0.22f, 1f), 14, 3.6f, 0.38f);
                        FloatingWorldText.Spawn(monsterStartPos, "MIỄN NHIỄM ĐẠN!", new Color(1.0f, 0.82f, 0.25f, 1f), 5.2f, 1.15f);
                        TriggerCameraShake(0.10f, 0.10f);
                        if (result.monsterRef != null)
                        {
                            StartCoroutine(FlashSpriteRoutine(result.monsterRef.GetComponentInChildren<SpriteRenderer>(), new Color(1f, 0.85f, 0.4f, 1f), 0.16f));
                        }
                    }
                    else
                    {
                        AudioManager.Instance?.PlaySfx(SoundId.Sfx_Hit_SaltGhost);
                        Color impactColor = result.monsterType == MonsterType.Ghost
                            ? new Color(0.48f, 0.96f, 1.0f, 1f)
                            : new Color(1.0f, 0.55f, 0.42f, 1f);
                        SpawnBurstParticles(monsterStartPos, impactColor, 18, 4.2f, 0.42f);
                        TriggerCameraShake(0.16f, 0.15f);

                        if (result.damage > 0)
                        {
                            FloatingWorldText.Spawn(monsterStartPos, $"-{result.damage} HP", impactColor, 5.8f, 1.1f);
                        }
                        else
                        {
                            FloatingWorldText.Spawn(monsterStartPos, "ĐẨY LÙI!", new Color(0.55f, 0.96f, 1f, 1f), 5.2f, 1.0f);
                        }

                        if (result.monsterRef != null)
                        {
                            StartCoroutine(FlashSpriteRoutine(result.monsterRef.GetComponentInChildren<SpriteRenderer>(), Color.white, 0.18f));
                        }
                    }

                    // 3. Defeat Dissolve OR Knockback Slide + Stun
                    if (result.monsterDefeated && result.monsterRef != null)
                    {
                        TriggerCameraShake(0.28f, 0.24f);
                        SpawnBurstParticles(monsterStartPos, new Color(0.55f, 0.95f, 1f, 1f), 26, 4.8f, 0.55f);
                        yield return StartCoroutine(DissolveMonsterRoutine(result.monsterRef, 0.42f));
                        result.monsterRef.FinalizeDeferredDeathVisuals();
                    }
                    else if (result.pushedBackToRoom != null && result.monsterRef != null)
                    {
                        if (Vector2.Distance(monsterStartPos, monsterEndPos) > 0.2f)
                        {
                            FloatingWorldText.Spawn(monsterStartPos + Vector3.up * 0.55f, "ĐẨY LÙI!", new Color(1.0f, 0.88f, 0.45f, 1f), 4.8f, 0.9f);
                            yield return StartCoroutine(SlideTransformRoutine(result.monsterRef.transform, monsterStartPos, monsterEndPos, 0.26f, spawnDust: true));
                        }
                        else
                        {
                            result.monsterRef.SyncVisualToCurrentRoom();
                        }

                        if (result.monsterStunned)
                        {
                            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Knockback_Stun);
                            FloatingWorldText.Spawn(monsterEndPos + Vector3.up * 0.45f, "CHOÁNG!", new Color(1.0f, 0.92f, 0.28f, 1f), 5.4f, 1.05f);
                            GameFeedbackDirector.Instance?.EnsureStunIndicator(result.monsterRef, true);
                        }
                        yield return new WaitForSecondsRealtime(0.14f);
                    }
                    else
                    {
                        if (result.monsterRef != null) result.monsterRef.SyncVisualToCurrentRoom();
                        yield return new WaitForSecondsRealtime(0.22f);
                    }
                }
                else if (!result.isTie)
                {
                    // MONSTER WINS -> Surge lunge + Slash/Spectral hit + Player feedback
                    if (result.surgedToRoom != null && result.monsterRef != null && Vector2.Distance(monsterStartPos, monsterEndPos) > 0.2f)
                    {
                        yield return StartCoroutine(SlideTransformRoutine(result.monsterRef.transform, monsterStartPos, monsterEndPos, 0.22f, spawnDust: true));
                    }
                    else if (result.monsterRef != null)
                    {
                        result.monsterRef.SyncVisualToCurrentRoom();
                    }

                    bool isManiac = result.monsterType == MonsterType.Maniac;
                    if (isManiac)
                    {
                        AudioManager.Instance?.PlaySfx(SoundId.Sfx_Boss_SlashPlayer);
                        StartCoroutine(AnimateSlashArc(playerPos, new Color(0.95f, 0.14f, 0.20f, 1f), 0.22f));
                    }
                    else
                    {
                        AudioManager.Instance?.PlaySfx(SoundId.Sfx_Boss_SpectralHitPlayer);
                        StartCoroutine(AnimateExpandingRing(playerPos, playerPos, new Color(0.68f, 0.28f, 0.98f, 0.95f), 0.24f));
                    }

                    Color statColor = ResolveStatColor(result.playerDamagedStat);
                    string statVn = VietnameseLocalization.GetStatDisplayName(result.playerDamagedStat);
                    ScreenFlashOverlay.Instance?.FlashEdge(statColor, 0.62f, 0.48f);
                    TriggerCameraShake(0.16f + result.damage * 0.05f, 0.14f + result.damage * 0.05f);

                    PlayerMovement pm = FindAnyObjectByType<PlayerMovement>();
                    if (pm != null)
                    {
                        StartCoroutine(FlashSpriteRoutine(pm.GetComponentInChildren<SpriteRenderer>(), statColor, 0.22f));
                    }

                    SpawnBurstParticles(playerPos, statColor, 16, 3.6f, 0.38f);
                    FloatingWorldText.Spawn(playerPos, $"-{result.damage} {statVn}", statColor, 5.8f, 1.15f);

                    if (result.armorBlocked > 0)
                    {
                        AudioManager.Instance?.PlaySfx(SoundId.Sfx_Player_ArmorBlock);
                        SpawnBurstParticles(playerPos, new Color(0.80f, 0.88f, 0.98f, 1f), 10, 2.8f, 0.32f);
                        FloatingWorldText.Spawn(playerPos + new Vector3(0.4f, 0.65f, 0f), $"GIÁP CHẶN -{result.armorBlocked}", new Color(0.82f, 0.90f, 1.0f, 1f), 4.6f, 1.0f);
                    }

                    if (!string.IsNullOrEmpty(result.droppedItemName))
                    {
                        FloatingWorldText.Spawn(playerPos + new Vector3(-0.3f, 0.9f, 0f), $"RƠI {result.droppedItemName.ToUpperInvariant()}!", new Color(1.0f, 0.68f, 0.22f, 1f), 4.8f, 1.15f);
                    }

                    if (result.ghostDrainedSoulPower && result.monsterRef != null)
                    {
                        AudioManager.Instance?.PlaySfx(SoundId.Sfx_SoulPower_Gain);
                        FloatingWorldText.Spawn(result.monsterRef.transform.position + Vector3.up * 0.5f, "+1 LINH HỒN!", new Color(0.72f, 0.42f, 1.0f, 1f), 5.2f, 1.1f);
                        yield return StartCoroutine(AnimateSoulOrb(playerPos, result.monsterRef.transform.position, 0.34f));
                    }
                    else
                    {
                        yield return new WaitForSecondsRealtime(0.38f);
                    }
                }
                else
                {
                    // TIE
                    if (result.monsterRef != null) result.monsterRef.SyncVisualToCurrentRoom();
                    Vector3 mid = (playerPos + monsterStartPos) * 0.5f;
                    SpawnBurstParticles(mid, new Color(0.85f, 0.88f, 0.95f, 1f), 10, 2.6f, 0.28f);
                    FloatingWorldText.Spawn(playerPos, "HÒA XÚC XẮC!", new Color(0.86f, 0.90f, 0.96f, 1f), 5.0f, 0.9f);
                    yield return new WaitForSecondsRealtime(0.28f);
                }
            }
            finally
            {
                if (result.monsterRef != null)
                {
                    if (result.monsterDefeated && result.monsterRef.HasPendingDeathVisualCleanup)
                    {
                        result.monsterRef.FinalizeDeferredDeathVisuals();
                    }
                    else if (!result.monsterDefeated)
                    {
                        result.monsterRef.SyncVisualToCurrentRoom();
                    }
                }

                IsPlayingBeat = false;
                ModalInputLock.Release(CombatBeatLockId);
            }

            onComplete?.Invoke();
        }

        private static Color ResolveStatColor(StatType stat)
        {
            switch (stat)
            {
                case StatType.Might: return new Color(0.95f, 0.16f, 0.22f, 1f);
                case StatType.Sanity: return new Color(0.68f, 0.24f, 0.98f, 1f);
                case StatType.Speed: return new Color(0.98f, 0.72f, 0.18f, 1f);
                default: return new Color(0.95f, 0.18f, 0.22f, 1f);
            }
        }

        private static void TriggerCameraShake(float duration, float magnitude)
        {
            CameraFollow cam = FindAnyObjectByType<CameraFollow>();
            if (cam != null)
            {
                cam.TriggerShake(duration, magnitude);
            }
        }

        private void SpawnMuzzleFlashAndLight(Vector3 origin, Vector3 target)
        {
            Vector3 dir = (target - origin);
            dir.z = 0f;
            if (dir.sqrMagnitude > 0.001f) dir.Normalize();
            else dir = Vector3.right;

            Vector3 muzzlePos = origin + dir * 0.45f;
            GameObject go = new GameObject("MuzzleFlashVFX");
            go.transform.position = muzzlePos;
            go.transform.localScale = Vector3.one * 0.85f;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetOrCreateStarSparkSprite();
            sr.sharedMaterial = PixelArtUIGenerator.GetUnlitSpriteMaterial();
            sr.sortingLayerName = "Foreground";
            sr.sortingOrder = 22;
            sr.color = new Color(1.0f, 0.92f, 0.55f, 1f);

            Light2D light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(1.0f, 0.85f, 0.45f, 1f);
            light.intensity = 2.6f;
            light.pointLightOuterRadius = 3.6f;
            PixelArtUIGenerator.ApplyAllSortingLayersToLight2D(light);

            Destroy(go, 0.11f);
        }

        private IEnumerator AnimateBulletTracer(Vector3 start, Vector3 end, float duration, Color color)
        {
            GameObject go = new GameObject("BulletTracerVFX");
            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = true;
            lr.positionCount = 2;
            lr.startWidth = 0.16f;
            lr.endWidth = 0.05f;
            lr.numCapVertices = 2;
            lr.material = PixelArtUIGenerator.GetUnlitSpriteMaterial();
            lr.sortingLayerName = "Foreground";
            lr.sortingOrder = 21;
            lr.startColor = Color.white;
            lr.endColor = color;

            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duration);
                Vector3 head = Vector3.Lerp(start, end, u);
                Vector3 tail = Vector3.Lerp(start, end, Mathf.Max(0f, u - 0.35f));
                lr.SetPosition(0, head);
                lr.SetPosition(1, tail);
                yield return null;
            }

            Destroy(go);
        }

        private IEnumerator AnimateExpandingRing(Vector3 start, Vector3 end, Color color, float duration)
        {
            GameObject go = new GameObject("WaveRingVFX");
            go.transform.position = start;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PixelArtUIGenerator.GetDustRingSprite();
            sr.sharedMaterial = PixelArtUIGenerator.GetUnlitSpriteMaterial();
            sr.sortingLayerName = "Foreground";
            sr.sortingOrder = 20;
            sr.color = color;

            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duration);
                go.transform.position = Vector3.Lerp(start, end, u);
                float sc = Mathf.Lerp(0.6f, 2.5f, u);
                go.transform.localScale = new Vector3(sc, sc, 1f);
                Color c = color;
                c.a = color.a * (1f - u);
                sr.color = c;
                yield return null;
            }

            Destroy(go);
        }

        private IEnumerator AnimateSlashArc(Vector3 targetPos, Color color, float duration)
        {
            GameObject go = new GameObject("BossSlashVFX");
            go.transform.position = targetPos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-28f, 28f));

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetOrCreateSlashArcSprite();
            sr.sharedMaterial = PixelArtUIGenerator.GetUnlitSpriteMaterial();
            sr.sortingLayerName = "Foreground";
            sr.sortingOrder = 22;
            sr.color = color;

            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duration);
                float s = Mathf.Lerp(0.75f, 1.85f, u);
                go.transform.localScale = new Vector3(s, s, 1f);
                Color c = color;
                c.a = 1f - (u * u);
                sr.color = c;
                yield return null;
            }

            Destroy(go);
        }

        private IEnumerator AnimateSoulOrb(Vector3 start, Vector3 end, float duration)
        {
            GameObject go = new GameObject("SoulDrainOrbVFX");
            go.transform.position = start;
            go.transform.localScale = Vector3.one * 0.72f;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetOrCreateSoftDiscSprite();
            sr.sharedMaterial = PixelArtUIGenerator.GetUnlitSpriteMaterial();
            sr.sortingLayerName = "Foreground";
            sr.sortingOrder = 23;
            sr.color = new Color(0.56f, 0.92f, 1.0f, 1f);

            Light2D glow = go.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.color = new Color(0.62f, 0.36f, 1.0f, 1f);
            glow.intensity = 1.8f;
            glow.pointLightOuterRadius = 2.6f;
            PixelArtUIGenerator.ApplyAllSortingLayersToLight2D(glow);

            Vector3 ctrl = (start + end) * 0.5f + Vector3.up * 2.1f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duration);
                float inv = 1f - u;
                go.transform.position = (inv * inv) * start + (2f * inv * u) * ctrl + (u * u) * end;
                yield return null;
            }

            SpawnBurstParticles(end, new Color(0.65f, 0.35f, 1f, 1f), 12, 3.0f, 0.32f);
            Destroy(go);
        }

        private IEnumerator SlideTransformRoutine(Transform target, Vector3 from, Vector3 to, float duration, bool spawnDust)
        {
            if (target == null)
                yield break;

            float t = 0f;
            float nextDust = 0.05f;
            while (t < duration && target != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duration);
                float eased = 1f - Mathf.Pow(1f - u, 3f);
                target.position = Vector3.Lerp(from, to, eased);
                if (spawnDust && t >= nextDust)
                {
                    nextDust += 0.09f;
                    SpawnBurstParticles(target.position + Vector3.down * 0.35f, new Color(0.75f, 0.72f, 0.65f, 0.7f), 3, 1.5f, 0.25f);
                }
                yield return null;
            }

            if (target != null)
            {
                target.position = to;
            }
        }

        private IEnumerator DissolveMonsterRoutine(MonsterStats monster, float duration)
        {
            if (monster == null)
                yield break;

            SpriteRenderer sr = monster.GetComponentInChildren<SpriteRenderer>();
            if (sr == null)
            {
                yield return new WaitForSecondsRealtime(duration);
                yield break;
            }

            Vector3 baseScale = monster.transform.localScale;
            Color baseCol = sr.color;
            float t = 0f;
            while (t < duration && monster != null && sr != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duration);
                float flash = Mathf.PingPong(t * 22f, 1f);
                sr.color = Color.Lerp(new Color(0.45f, 0.95f, 1f, 1f - u), new Color(1f, 1f, 1f, 1f - u), flash);
                monster.transform.localScale = baseScale * Mathf.Lerp(1.0f, 0.35f, u);
                yield return null;
            }

            if (sr != null)
                sr.color = baseCol;
            if (monster != null)
                monster.transform.localScale = baseScale;
        }

        private IEnumerator FlashSpriteRoutine(SpriteRenderer sr, Color flashColor, float duration)
        {
            if (sr == null)
                yield break;

            Color original = sr.color;
            sr.color = flashColor;
            yield return new WaitForSecondsRealtime(duration);
            if (sr != null)
            {
                sr.color = original;
            }
        }

        public static void SpawnBurstParticles(Vector3 center, Color color, int count, float speed, float lifetime)
        {
            if (!Application.isPlaying)
                return;

            Sprite disc = GetOrCreateSoftDiscSprite();
            Material unlit = PixelArtUIGenerator.GetUnlitSpriteMaterial();
            for (int i = 0; i < count; i++)
            {
                GameObject p = new GameObject("VfxParticle");
                p.transform.position = center;
                float angle = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.35f, 0.35f);
                float spd = speed * UnityEngine.Random.Range(0.45f, 1.15f);
                Vector3 vel = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * spd;
                float sz = UnityEngine.Random.Range(0.18f, 0.42f);
                p.transform.localScale = new Vector3(sz, sz, 1f);

                SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
                sr.sprite = disc;
                sr.sharedMaterial = unlit;
                sr.sortingLayerName = "Foreground";
                sr.sortingOrder = 19;
                sr.color = color;

                ParticleRunner runner = p.AddComponent<ParticleRunner>();
                runner.Init(vel, color, lifetime);
            }
        }

        private class ParticleRunner : MonoBehaviour
        {
            private Vector3 velocity;
            private Color baseColor;
            private float life;
            private float elapsed;
            private SpriteRenderer sr;

            public void Init(Vector3 vel, Color col, float duration)
            {
                velocity = vel;
                baseColor = col;
                life = Mathf.Max(0.1f, duration);
                sr = GetComponent<SpriteRenderer>();
            }

            private void Update()
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / life);
                transform.position += velocity * Time.unscaledDeltaTime;
                velocity *= Mathf.Max(0f, 1f - 3.5f * Time.unscaledDeltaTime);
                if (sr != null)
                {
                    Color c = baseColor;
                    c.a = baseColor.a * (1f - u);
                    sr.color = c;
                }
                if (u >= 1f)
                {
                    Destroy(gameObject);
                }
            }
        }

        private static Sprite GetOrCreateSoftDiscSprite()
        {
            if (softDiscSprite != null) return softDiscSprite;
            const int s = 16;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            float half = (s - 1) * 0.5f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / (s * 0.5f);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            softDiscSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
            return softDiscSprite;
        }

        private static Sprite GetOrCreateStarSparkSprite()
        {
            if (starSparkSprite != null) return starSparkSprite;
            const int s = 16;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            int mid = 7;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    int dx = Mathf.Abs(x - mid);
                    int dy = Mathf.Abs(y - mid);
                    bool cross = (dx <= 1 && dy <= 6) || (dy <= 1 && dx <= 6) || (dx + dy <= 4);
                    float a = cross ? Mathf.Clamp01(1f - (dx + dy) / 8f) : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            starSparkSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
            return starSparkSprite;
        }

        private static Sprite GetOrCreateSlashArcSprite()
        {
            if (slashArcSprite != null) return slashArcSprite;
            const int s = 32;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float nx = (x / (float)(s - 1)) * 2f - 1f;
                    float ny = (y / (float)(s - 1)) * 2f - 1f;
                    float curve = ny - (0.35f - 0.85f * nx * nx);
                    float thickness = Mathf.Abs(curve);
                    float mask = (1f - Mathf.Abs(nx)) * Mathf.Clamp01(1f - thickness / 0.24f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(mask * 1.4f)));
                }
            tex.Apply();
            slashArcSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 20f);
            return slashArcSprite;
        }
    }
}
