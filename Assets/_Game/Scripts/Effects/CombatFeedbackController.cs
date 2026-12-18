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
    // Thực thi Nhịp 2 ("Action Beat") trong chuỗi chiến đấu 2 nhịp ngay sau khi đóng khay xúc xắc DiceTrayOverlayView:
    // - Người chơi -> Quái: Chớp nòng súng kèm xung sáng Light2D, tia đạn xuyên phòng, nổ muối bạc (Ghost/Minion)
    //   hoặc tia lửa nảy đạn kèm chữ "MIỄN NHIỄM ĐẠN!" (Maniac), trượt đẩy lùi, biểu tượng choáng, tan biến khi bị hạ.
    // - Quái -> Người chơi: Vệt chém đỏ (Maniac) / sóng ma quái (Ghost/Minion), nháy màu và giật phản hồi người chơi,
    //   chớp viền màn hình theo màu chỉ số mất, rung camera, tia lửa giáp chặn, thông báo rơi đồ, cầu hút linh hồn Ghost.
    // Tất cả VFX trong thế giới dùng material Unlit ở Sorting Layer "Foreground" (order 18-24) để không bị tối bởi GlobalLight2D_Night.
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

        // Thiết lập Singleton khi component khởi tạo và hủy bản sao dư thừa nếu có
        private void Awake()
        {
            // Nếu chưa có thể hiện Singleton thì gán chính object này
            if (Instance == null)
            {
                Instance = this;
            }
            // Nếu đã có thể hiện khác tồn tại thì hủy object trùng lặp
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        // Giải phóng khóa nhập liệu và dọn tham chiếu Singleton khi object bị hủy
        private void OnDestroy()
        {
            // Luôn nhả khóa chiến đấu đề phòng object bị hủy giữa lúc đang chạy coroutine
            ModalInputLock.Release(CombatBeatLockId);
            // Chỉ xóa Instance khi chính object này đang là Singleton hiện tại
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // Phát chuỗi hiệu ứng đòn đánh sau lượt xúc xắc, hoặc hoàn tất ngay nếu không đang ở Play Mode
        public void PlayDuelActionBeat(DuelResult result, Action onComplete = null)
        {
            // Nếu game chưa chạy thật hoặc object đang bị tắt thì chốt trạng thái hiển thị quái ngay lập tức
            if (!Application.isPlaying || !gameObject.activeInHierarchy)
            {
                // Nếu quái còn tham chiếu hợp lệ thì dọn hiệu ứng chết hoặc đồng bộ lại vị trí phòng
                if (result.monsterRef != null)
                {
                    if (result.monsterDefeated) result.monsterRef.FinalizeDeferredDeathVisuals();
                    else result.monsterRef.SyncVisualToCurrentRoom();
                }
                // Gọi callback kết thúc ngay rồi thoát sớm
                onComplete?.Invoke();
                return;
            }

            // Bắt đầu coroutine diễn hoạt đầy đủ nhịp hiệu ứng chiến đấu
            StartCoroutine(DuelActionBeatRoutine(result, onComplete));
        }

        // Coroutine điều phối toàn bộ hoạt ảnh chiến đấu theo kết quả thắng, thua hoặc hòa của lượt đấu
        private IEnumerator DuelActionBeatRoutine(DuelResult result, Action onComplete)
        {
            // Bật cờ đang chạy nhịp hiệu ứng và tạm khóa thao tác nhập liệu của người chơi
            IsPlayingBeat = true;
            ModalInputLock.Acquire(CombatBeatLockId);

            try
            {
                // Lấy tọa độ thế giới của người chơi và vị trí trước/sau di chuyển của quái
                Vector3 playerPos = result.playerWorldPos;
                Vector3 monsterStartPos = result.monsterWorldPosBeforeMove;
                Vector3 monsterEndPos = result.monsterWorldPosAfterMove;

                // Nhánh 1: Người chơi thắng lượt đấu xúc xắc
                if (result.isPlayerWinner)
                {
                    // 1. Hiệu ứng phát đòn từ phía người chơi
                    if (result.usedGun)
                    {
                        // Phát tiếng súng muối bạc và tạo tia lửa + đèn chớp ở nòng súng
                        AudioManager.Instance?.PlaySfx(SoundId.Sfx_Gun_ShotSalt);
                        SpawnMuzzleFlashAndLight(playerPos, monsterStartPos);
                        // Kéo tia đạn bay từ người chơi tới quái (xanh ngọc cho Ghost, vàng ấm cho mục tiêu khác)
                        yield return StartCoroutine(AnimateBulletTracer(playerPos, monsterStartPos, 0.14f,
                            result.monsterType == MonsterType.Ghost
                                ? new Color(0.45f, 0.96f, 1.0f, 1f)
                                : new Color(1.0f, 0.88f, 0.36f, 1f)));
                    }
                    else
                    {
                        // Nếu không dùng súng thì phát sóng tinh thần Sanity lan tới quái
                        AudioManager.Instance?.PlaySfx(SoundId.Sfx_Hit_SanityWave);
                        yield return StartCoroutine(AnimateExpandingRing(playerPos, monsterStartPos, new Color(0.40f, 0.92f, 1f, 0.9f), 0.16f));
                    }

                    // 2. Hiệu ứng va chạm lên Boss hoặc tay sai
                    if (result.gunWasImmune)
                    {
                        // Đạn bị miễn nhiễm: phát tiếng bật nảy, tóe tia lửa cam, chữ nổi và rung nhẹ camera
                        AudioManager.Instance?.PlaySfx(SoundId.Sfx_Hit_RicochetImmune);
                        SpawnBurstParticles(monsterStartPos, new Color(1.0f, 0.72f, 0.22f, 1f), 14, 3.6f, 0.38f);
                        FloatingWorldText.Spawn(monsterStartPos, "MIỄN NHIỄM ĐẠN!", new Color(1.0f, 0.82f, 0.25f, 1f), 5.2f, 1.15f);
                        TriggerCameraShake(0.10f, 0.10f);
                        // Nháy màu vàng kim trên sprite của quái để nhấn mạnh trạng thái kháng đạn
                        if (result.monsterRef != null)
                        {
                            StartCoroutine(FlashSpriteRoutine(result.monsterRef.GetComponentInChildren<SpriteRenderer>(), new Color(1f, 0.85f, 0.4f, 1f), 0.16f));
                        }
                    }
                    else
                    {
                        // Đòn đánh trúng đích: phát tiếng trúng muối, chọn màu theo loại quái và rung camera rõ rệt
                        AudioManager.Instance?.PlaySfx(SoundId.Sfx_Hit_SaltGhost);
                        Color impactColor = result.monsterType == MonsterType.Ghost
                            ? new Color(0.48f, 0.96f, 1.0f, 1f)
                            : new Color(1.0f, 0.55f, 0.42f, 1f);
                        SpawnBurstParticles(monsterStartPos, impactColor, 18, 4.2f, 0.42f);
                        TriggerCameraShake(0.16f, 0.15f);

                        // Hiển thị số sát thương HP nếu gây máu mất, ngược lại hiện chữ ĐẨY LÙI
                        if (result.damage > 0)
                        {
                            FloatingWorldText.Spawn(monsterStartPos, $"-{result.damage} HP", impactColor, 5.8f, 1.1f);
                        }
                        else
                        {
                            FloatingWorldText.Spawn(monsterStartPos, "ĐẨY LÙI!", new Color(0.55f, 0.96f, 1f, 1f), 5.2f, 1.0f);
                        }

                        // Chớp trắng sprite của quái khi bị đánh trúng
                        if (result.monsterRef != null)
                        {
                            StartCoroutine(FlashSpriteRoutine(result.monsterRef.GetComponentInChildren<SpriteRenderer>(), Color.white, 0.18f));
                        }
                    }

                    // 3. Hiệu ứng tan biến khi bị hạ gục HOẶC trượt đẩy lùi kèm choáng
                    if (result.monsterDefeated && result.monsterRef != null)
                    {
                        // Rung camera mạnh, nổ nhiều hạt xanh sáng, chạy hiệu ứng tan biến rồi chốt dọn xác
                        TriggerCameraShake(0.28f, 0.24f);
                        SpawnBurstParticles(monsterStartPos, new Color(0.55f, 0.95f, 1f, 1f), 26, 4.8f, 0.55f);
                        yield return StartCoroutine(DissolveMonsterRoutine(result.monsterRef, 0.42f));
                        result.monsterRef.FinalizeDeferredDeathVisuals();
                    }
                    else if (result.pushedBackToRoom != null && result.monsterRef != null)
                    {
                        // Nếu vị trí sau đẩy lùi cách xa đáng kể thì trượt quái kèm bụi bay
                        if (Vector2.Distance(monsterStartPos, monsterEndPos) > 0.2f)
                        {
                            FloatingWorldText.Spawn(monsterStartPos + Vector3.up * 0.55f, "ĐẨY LÙI!", new Color(1.0f, 0.88f, 0.45f, 1f), 4.8f, 0.9f);
                            yield return StartCoroutine(SlideTransformRoutine(result.monsterRef.transform, monsterStartPos, monsterEndPos, 0.26f, spawnDust: true));
                        }
                        else
                        {
                            // Quãng dịch chuyển quá ngắn thì đồng bộ thẳng về phòng hiện tại
                            result.monsterRef.SyncVisualToCurrentRoom();
                        }

                        // Nếu đòn đẩy lùi gây choáng thì phát âm thanh, hiện chữ CHOÁNG và bật icon choáng
                        if (result.monsterStunned)
                        {
                            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Knockback_Stun);
                            FloatingWorldText.Spawn(monsterEndPos + Vector3.up * 0.45f, "CHOÁNG!", new Color(1.0f, 0.92f, 0.28f, 1f), 5.4f, 1.05f);
                            GameFeedbackDirector.Instance?.EnsureStunIndicator(result.monsterRef, true);
                        }
                        // Chờ thêm một nhịp ngắn bằng thời gian thực để người chơi kịp quan sát
                        yield return new WaitForSecondsRealtime(0.14f);
                    }
                    else
                    {
                        // Trường hợp không hạ gục và không đẩy lùi: đồng bộ hình ảnh và chờ nhịp ngắn
                        if (result.monsterRef != null) result.monsterRef.SyncVisualToCurrentRoom();
                        yield return new WaitForSecondsRealtime(0.22f);
                    }
                }
                // Nhánh 2: Quái thắng lượt đấu xúc xắc
                else if (!result.isTie)
                {
                    // Quái lao vọt sang phòng người chơi nếu có dịch chuyển đáng kể
                    if (result.surgedToRoom != null && result.monsterRef != null && Vector2.Distance(monsterStartPos, monsterEndPos) > 0.2f)
                    {
                        yield return StartCoroutine(SlideTransformRoutine(result.monsterRef.transform, monsterStartPos, monsterEndPos, 0.22f, spawnDust: true));
                    }
                    else if (result.monsterRef != null)
                    {
                        // Nếu đứng nguyên chỗ thì chỉ đồng bộ hiển thị vào phòng hiện tại
                        result.monsterRef.SyncVisualToCurrentRoom();
                    }

                    // Phân biệt hiệu ứng đòn chém cận chiến của Maniac với sóng linh hồn của Ghost/Minion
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

                    // Xác định màu và tên tiếng Việt của chỉ số bị trừ để đồng bộ toàn bộ hiệu ứng phản hồi
                    Color statColor = ResolveStatColor(result.playerDamagedStat);
                    string statVn = VietnameseLocalization.GetStatDisplayName(result.playerDamagedStat);
                    // Chớp viền màn hình và rung camera mạnh dần theo lượng sát thương nhận vào
                    ScreenFlashOverlay.Instance?.FlashEdge(statColor, 0.62f, 0.48f);
                    TriggerCameraShake(0.16f + result.damage * 0.05f, 0.14f + result.damage * 0.05f);

                    // Tìm người chơi để nháy sprite theo màu chỉ số vừa bị tổn thất
                    PlayerMovement pm = FindAnyObjectByType<PlayerMovement>();
                    if (pm != null)
                    {
                        StartCoroutine(FlashSpriteRoutine(pm.GetComponentInChildren<SpriteRenderer>(), statColor, 0.22f));
                    }

                    // Bung hạt nổ và hiện chữ nổi thông báo số điểm chỉ số bị mất
                    SpawnBurstParticles(playerPos, statColor, 16, 3.6f, 0.38f);
                    FloatingWorldText.Spawn(playerPos, $"-{result.damage} {statVn}", statColor, 5.8f, 1.15f);

                    // Nếu áo giáp giảm bớt sát thương thì phát tiếng giáp, tia lửa thép và chữ nổi
                    if (result.armorBlocked > 0)
                    {
                        AudioManager.Instance?.PlaySfx(SoundId.Sfx_Player_ArmorBlock);
                        SpawnBurstParticles(playerPos, new Color(0.80f, 0.88f, 0.98f, 1f), 10, 2.8f, 0.32f);
                        FloatingWorldText.Spawn(playerPos + new Vector3(0.4f, 0.65f, 0f), $"GIÁP CHẶN -{result.armorBlocked}", new Color(0.82f, 0.90f, 1.0f, 1f), 4.6f, 1.0f);
                    }

                    // Nếu bị rơi mất vật phẩm thì hiện chữ nổi báo tên món đồ in hoa
                    if (!string.IsNullOrEmpty(result.droppedItemName))
                    {
                        FloatingWorldText.Spawn(playerPos + new Vector3(-0.3f, 0.9f, 0f), $"RƠI {result.droppedItemName.ToUpperInvariant()}!", new Color(1.0f, 0.68f, 0.22f, 1f), 4.8f, 1.15f);
                    }

                    // Nếu Ghost hút năng lượng linh hồn thì bắn quả cầu hồn bay từ người chơi về Ghost
                    if (result.ghostDrainedSoulPower && result.monsterRef != null)
                    {
                        AudioManager.Instance?.PlaySfx(SoundId.Sfx_SoulPower_Gain);
                        FloatingWorldText.Spawn(result.monsterRef.transform.position + Vector3.up * 0.5f, "+1 LINH HỒN!", new Color(0.72f, 0.42f, 1.0f, 1f), 5.2f, 1.1f);
                        yield return StartCoroutine(AnimateSoulOrb(playerPos, result.monsterRef.transform.position, 0.34f));
                    }
                    else
                    {
                        // Chờ một nhịp ngắn cho hiệu ứng trúng đòn hiển thị trọn vẹn
                        yield return new WaitForSecondsRealtime(0.38f);
                    }
                }
                // Nhánh 3: Hai bên hòa điểm xúc xắc
                else
                {
                    // Đồng bộ hình ảnh quái, bung hạt xám trung tính ở giữa hai bên và hiện chữ HÒA XÚC XẮC
                    if (result.monsterRef != null) result.monsterRef.SyncVisualToCurrentRoom();
                    Vector3 mid = (playerPos + monsterStartPos) * 0.5f;
                    SpawnBurstParticles(mid, new Color(0.85f, 0.88f, 0.95f, 1f), 10, 2.6f, 0.28f);
                    FloatingWorldText.Spawn(playerPos, "HÒA XÚC XẮC!", new Color(0.86f, 0.90f, 0.96f, 1f), 5.0f, 0.9f);
                    yield return new WaitForSecondsRealtime(0.28f);
                }
            }
            finally
            {
                // Luôn đảm bảo dọn dẹp hình ảnh quái và mở khóa điều khiển dù có lỗi phát sinh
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

                // Tắt cờ đang phát nhịp và nhả khóa nhập liệu
                IsPlayingBeat = false;
                ModalInputLock.Release(CombatBeatLockId);
            }

            // Báo hiệu kết thúc toàn bộ chuỗi hiệu ứng cho bên gọi
            onComplete?.Invoke();
        }

        // Quy đổi loại chỉ số bị mất thành màu sắc đặc trưng cho hiệu ứng hình ảnh
        private static Color ResolveStatColor(StatType stat)
        {
            switch (stat)
            {
                case StatType.Might: return new Color(0.95f, 0.16f, 0.22f, 1f); // Đỏ máu cho thể lực Might
                case StatType.Sanity: return new Color(0.68f, 0.24f, 0.98f, 1f); // Tím huyền bí cho tinh thần Sanity
                case StatType.Speed: return new Color(0.98f, 0.72f, 0.18f, 1f); // Vàng hổ phách cho tốc độ Speed
                default: return new Color(0.95f, 0.18f, 0.22f, 1f); // Màu đỏ mặc định cho trường hợp dự phòng
            }
        }

        // Tìm component CameraFollow hiện có và kích hoạt rung màn hình
        private static void TriggerCameraShake(float duration, float magnitude)
        {
            CameraFollow cam = FindAnyObjectByType<CameraFollow>();
            // Chỉ gọi hàm rung khi tìm thấy CameraFollow trong scene
            if (cam != null)
            {
                cam.TriggerShake(duration, magnitude);
            }
        }

        // Tạo hiệu ứng tia chớp nòng súng kèm nguồn sáng Light2D ngắn hạn hướng về phía mục tiêu
        private void SpawnMuzzleFlashAndLight(Vector3 origin, Vector3 target)
        {
            // Tính vector hướng bắn trên mặt phẳng 2D và chuẩn hóa (mặc định hướng phải nếu trùng vị trí)
            Vector3 dir = (target - origin);
            dir.z = 0f;
            if (dir.sqrMagnitude > 0.001f) dir.Normalize();
            else dir = Vector3.right;

            // Đặt điểm chớp lửa phía trước người chơi 0.45 đơn vị theo hướng bắn
            Vector3 muzzlePos = origin + dir * 0.45f;
            GameObject go = new GameObject("MuzzleFlashVFX");
            go.transform.position = muzzlePos;
            go.transform.localScale = Vector3.one * 0.85f;

            // Gắn SpriteRenderer dùng material Unlit trên lớp Foreground để luôn nổi rõ trong bóng tối
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetOrCreateStarSparkSprite();
            sr.sharedMaterial = PixelArtUIGenerator.GetUnlitSpriteMaterial();
            sr.sortingLayerName = "Foreground";
            sr.sortingOrder = 22;
            sr.color = new Color(1.0f, 0.92f, 0.55f, 1f);

            // Thêm đèn điểm Light2D vàng ấm bừng sáng thoáng qua tại nòng súng
            Light2D light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(1.0f, 0.85f, 0.45f, 1f);
            light.intensity = 2.6f;
            light.pointLightOuterRadius = 3.6f;
            // Cho phép đèn chiếu sáng mọi Sorting Layer của bản đồ
            PixelArtUIGenerator.ApplyAllSortingLayersToLight2D(light);

            // Tự động hủy hiệu ứng chớp lửa sau 0.11 giây
            Destroy(go, 0.11f);
        }

        // Coroutine kéo dài và di chuyển vệt tia đạn từ điểm bắn tới mục tiêu bằng LineRenderer
        private IEnumerator AnimateBulletTracer(Vector3 start, Vector3 end, float duration, Color color)
        {
            // Tạo LineRenderer gồm 2 điểm đầu - đuôi dùng material Unlit trên lớp Foreground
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

            // Nội suy vị trí đầu đạn và đuôi đạn theo thời gian thực không chịu ảnh hưởng timeScale
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duration);
                Vector3 head = Vector3.Lerp(start, end, u);
                // Đuôi đạn bám sau đầu đạn 35% tiến độ để tạo vệt sáng kéo dài
                Vector3 tail = Vector3.Lerp(start, end, Mathf.Max(0f, u - 0.35f));
                lr.SetPosition(0, head);
                lr.SetPosition(1, tail);
                yield return null;
            }

            // Xóa GameObject tia đạn sau khi chạm đích
            Destroy(go);
        }

        // Coroutine phóng to và làm mờ dần vòng sóng năng lượng trong lúc di chuyển từ điểm đầu đến điểm cuối
        private IEnumerator AnimateExpandingRing(Vector3 start, Vector3 end, Color color, float duration)
        {
            // Tạo sprite vòng tròn bụi ở lớp Foreground không bị ảnh hưởng bởi ánh sáng tối
            GameObject go = new GameObject("WaveRingVFX");
            go.transform.position = start;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PixelArtUIGenerator.GetDustRingSprite();
            sr.sharedMaterial = PixelArtUIGenerator.GetUnlitSpriteMaterial();
            sr.sortingLayerName = "Foreground";
            sr.sortingOrder = 20;
            sr.color = color;

            // Liên tục di chuyển, phóng kích thước từ 0.6 lên 2.5 và giảm độ mờ alpha về 0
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

            // Hủy đối tượng vòng sóng khi hết thời lượng
            Destroy(go);
        }

        // Coroutine hiển thị vệt chém vòng cung xoay ngẫu nhiên và mờ dần nhanh tại vị trí nạn nhân
        private IEnumerator AnimateSlashArc(Vector3 targetPos, Color color, float duration)
        {
            // Đặt vệt chém đúng vị trí người chơi và xoay lệch ngẫu nhiên trong khoảng [-28, 28] độ
            GameObject go = new GameObject("BossSlashVFX");
            go.transform.position = targetPos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(-28f, 28f));

            // Gắn sprite vệt chém vẽ bằng code với material Unlit ở lớp trên cùng
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetOrCreateSlashArcSprite();
            sr.sharedMaterial = PixelArtUIGenerator.GetUnlitSpriteMaterial();
            sr.sortingLayerName = "Foreground";
            sr.sortingOrder = 22;
            sr.color = color;

            // Mở rộng nhanh kích thước vệt chém và làm mờ theo bình phương tiến độ (mờ gấp về cuối)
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

            // Hủy vệt chém sau khi kết thúc hoạt ảnh
            Destroy(go);
        }

        // Coroutine cho quả cầu linh hồn bay theo đường cong Bezier bậc hai từ người chơi về phía Ghost
        private IEnumerator AnimateSoulOrb(Vector3 start, Vector3 end, float duration)
        {
            // Tạo quả cầu phát sáng dùng sprite đĩa tròn mềm ở lớp Foreground
            GameObject go = new GameObject("SoulDrainOrbVFX");
            go.transform.position = start;
            go.transform.localScale = Vector3.one * 0.72f;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetOrCreateSoftDiscSprite();
            sr.sharedMaterial = PixelArtUIGenerator.GetUnlitSpriteMaterial();
            sr.sortingLayerName = "Foreground";
            sr.sortingOrder = 23;
            sr.color = new Color(0.56f, 0.92f, 1.0f, 1f);

            // Gắn đèn Light2D màu tím nhạt đi theo quả cầu linh hồn
            Light2D glow = go.AddComponent<Light2D>();
            glow.lightType = Light2D.LightType.Point;
            glow.color = new Color(0.62f, 0.36f, 1.0f, 1f);
            glow.intensity = 1.8f;
            glow.pointLightOuterRadius = 2.6f;
            PixelArtUIGenerator.ApplyAllSortingLayersToLight2D(glow);

            // Tính điểm điều khiển nằm trên trung điểm 2.1 đơn vị để tạo đường bay vòng cung
            Vector3 ctrl = (start + end) * 0.5f + Vector3.up * 2.1f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duration);
                float inv = 1f - u;
                // Công thức Bezier bậc hai nội suy mượt vị trí quả cầu theo thời gian
                go.transform.position = (inv * inv) * start + (2f * inv * u) * ctrl + (u * u) * end;
                yield return null;
            }

            // Nổ cụm hạt tím tại vị trí Ghost khi hấp thụ xong linh hồn rồi hủy quả cầu
            SpawnBurstParticles(end, new Color(0.65f, 0.35f, 1f, 1f), 12, 3.0f, 0.32f);
            Destroy(go);
        }

        // Coroutine trượt mượt một Transform từ vị trí cũ sang mới (có thể thả bụi dọc đường)
        private IEnumerator SlideTransformRoutine(Transform target, Vector3 from, Vector3 to, float duration, bool spawnDust)
        {
            // Thoát ngay nếu đối tượng mục tiêu đã bị hủy
            if (target == null)
                yield break;

            // Nội suy vị trí theo hàm ease-out bậc ba (nhanh đầu chậm cuối) kèm sinh bụi định kỳ
            float t = 0f;
            float nextDust = 0.05f;
            while (t < duration && target != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duration);
                float eased = 1f - Mathf.Pow(1f - u, 3f);
                target.position = Vector3.Lerp(from, to, eased);
                // Cứ mỗi 0.09 giây sinh một cụm bụi nhỏ dưới chân nếu bật tùy chọn spawnDust
                if (spawnDust && t >= nextDust)
                {
                    nextDust += 0.09f;
                    SpawnBurstParticles(target.position + Vector3.down * 0.35f, new Color(0.75f, 0.72f, 0.65f, 0.7f), 3, 1.5f, 0.25f);
                }
                yield return null;
            }

            // Chốt chính xác tọa độ đích khi kết thúc trượt
            if (target != null)
            {
                target.position = to;
            }
        }

        // Coroutine làm quái nhấp nháy xanh-trắng, thu nhỏ và mờ dần khi bị tiêu diệt
        private IEnumerator DissolveMonsterRoutine(MonsterStats monster, float duration)
        {
            // Bỏ qua nếu đối tượng quái không còn tồn tại
            if (monster == null)
                yield break;

            // Lấy SpriteRenderer con của quái; nếu không có thì chỉ chờ hết thời lượng
            SpriteRenderer sr = monster.GetComponentInChildren<SpriteRenderer>();
            if (sr == null)
            {
                yield return new WaitForSecondsRealtime(duration);
                yield break;
            }

            // Lưu lại tỷ lệ và màu gốc để hoàn trả an toàn sau hoạt ảnh
            Vector3 baseScale = monster.transform.localScale;
            Color baseCol = sr.color;
            float t = 0f;
            while (t < duration && monster != null && sr != null)
            {
                t += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(t / duration);
                // Nháy qua lại liên tục giữa xanh ngọc và trắng trong lúc alpha giảm về 0
                float flash = Mathf.PingPong(t * 22f, 1f);
                sr.color = Color.Lerp(new Color(0.45f, 0.95f, 1f, 1f - u), new Color(1f, 1f, 1f, 1f - u), flash);
                // Thu nhỏ dần thân hình quái xuống còn 35% kích thước ban đầu
                monster.transform.localScale = baseScale * Mathf.Lerp(1.0f, 0.35f, u);
                yield return null;
            }

            // Khôi phục lại màu và scale gốc nếu object vẫn chưa bị destroy
            if (sr != null)
                sr.color = baseCol;
            if (monster != null)
                monster.transform.localScale = baseScale;
        }

        // Coroutine nháy đổi màu sprite trong chốc lát rồi trả về màu gốc
        private IEnumerator FlashSpriteRoutine(SpriteRenderer sr, Color flashColor, float duration)
        {
            // Không làm gì nếu sprite bị null
            if (sr == null)
                yield break;

            // Lưu màu cũ, áp màu nháy, chờ thời lượng thực rồi khôi phục lại màu gốc
            Color original = sr.color;
            sr.color = flashColor;
            yield return new WaitForSecondsRealtime(duration);
            if (sr != null)
            {
                sr.color = original;
            }
        }

        // Hàm tĩnh bắn ra cụm hạt đơn giản tỏa tròn xung quanh tâm va chạm
        public static void SpawnBurstParticles(Vector3 center, Color color, int count, float speed, float lifetime)
        {
            // Chỉ tạo hạt trong Play Mode để không làm bẩn scene trong Editor
            if (!Application.isPlaying)
                return;

            // Lấy sprite đĩa tròn mềm và material Unlit dùng chung cho tất cả hạt
            Sprite disc = GetOrCreateSoftDiscSprite();
            Material unlit = PixelArtUIGenerator.GetUnlitSpriteMaterial();
            for (int i = 0; i < count; i++)
            {
                // Tạo từng GameObject hạt và đặt tại vị trí tâm nổ
                GameObject p = new GameObject("VfxParticle");
                p.transform.position = center;
                // Phân bố góc đều vòng tròn kèm độ lệch ngẫu nhiên để tự nhiên hơn
                float angle = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.35f, 0.35f);
                // Tạo tốc độ bay và kích thước hạt ngẫu nhiên trong ngưỡng cho phép
                float spd = speed * UnityEngine.Random.Range(0.45f, 1.15f);
                Vector3 vel = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * spd;
                float sz = UnityEngine.Random.Range(0.18f, 0.42f);
                p.transform.localScale = new Vector3(sz, sz, 1f);

                // Cấu hình SpriteRenderer hiển thị rõ trên lớp Foreground
                SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
                sr.sprite = disc;
                sr.sharedMaterial = unlit;
                sr.sortingLayerName = "Foreground";
                sr.sortingOrder = 19;
                sr.color = color;

                // Gắn script ParticleRunner để hạt tự di chuyển, giảm tốc và tự hủy
                ParticleRunner runner = p.AddComponent<ParticleRunner>();
                runner.Init(vel, color, lifetime);
            }
        }

        // Component nhỏ gắn trên từng hạt hiệu ứng để tự điều khiển vận tốc, độ mờ và vòng đời
        private class ParticleRunner : MonoBehaviour
        {
            private Vector3 velocity; // Vận tốc hiện tại của hạt
            private Color baseColor; // Màu ban đầu của hạt để tính alpha mờ dần
            private float life; // Tổng thời gian tồn tại của hạt
            private float elapsed; // Thời gian đã trôi qua kể từ lúc sinh hạt
            private SpriteRenderer sr; // Tham chiếu SpriteRenderer của hạt

            // Khởi tạo thông số chuyển động, màu gốc và thời lượng sống cho hạt
            public void Init(Vector3 vel, Color col, float duration)
            {
                velocity = vel;
                baseColor = col;
                // Giới hạn tối thiểu 0.1 giây để tránh chia cho 0
                life = Mathf.Max(0.1f, duration);
                sr = GetComponent<SpriteRenderer>();
            }

            // Cập nhật vị trí, ma sát giảm tốc, độ trong suốt và tự hủy khi hết đời hạt
            private void Update()
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / life);
                // Dịch chuyển hạt theo vận tốc và hãm tốc dần theo lực cản giả lập
                transform.position += velocity * Time.unscaledDeltaTime;
                velocity *= Mathf.Max(0f, 1f - 3.5f * Time.unscaledDeltaTime);
                // Giảm dần alpha của hạt từ 100% xuống 0% theo tiến độ u
                if (sr != null)
                {
                    Color c = baseColor;
                    c.a = baseColor.a * (1f - u);
                    sr.color = c;
                }
                // Tự phá hủy GameObject khi hết vòng đời
                if (u >= 1f)
                {
                    Destroy(gameObject);
                }
            }
        }

        // Tạo hoặc lấy từ cache sprite đĩa tròn mềm 16x16 dùng cho hạt nổ và cầu linh hồn
        private static Sprite GetOrCreateSoftDiscSprite()
        {
            // Trả về ngay bản cache nếu đã tạo trước đó
            if (softDiscSprite != null) return softDiscSprite;
            const int s = 16;
            // Tạo texture 16x16 chế độ Point để giữ phong cách pixel art
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            float half = (s - 1) * 0.5f;
            // Quét từng pixel và tính alpha giảm dần từ tâm ra rìa
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / (s * 0.5f);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            // Áp dụng dữ liệu pixel và chuyển thành Sprite lưu vào cache tĩnh
            tex.Apply();
            softDiscSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
            return softDiscSprite;
        }

        // Tạo hoặc lấy từ cache sprite tia sáng hình ngôi sao chữ thập 16x16 cho chớp nòng súng
        private static Sprite GetOrCreateStarSparkSprite()
        {
            // Trả về sprite có sẵn nếu đã sinh trước đó
            if (starSparkSprite != null) return starSparkSprite;
            const int s = 16;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            int mid = 7;
            // Vẽ hình chữ thập sáng ở tâm và mờ dần ra các cánh ngôi sao
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    int dx = Mathf.Abs(x - mid);
                    int dy = Mathf.Abs(y - mid);
                    bool cross = (dx <= 1 && dy <= 6) || (dy <= 1 && dx <= 6) || (dx + dy <= 4);
                    float a = cross ? Mathf.Clamp01(1f - (dx + dy) / 8f) : 0f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            // Đẩy pixel lên GPU và đóng gói thành Sprite dùng lại
            tex.Apply();
            starSparkSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
            return starSparkSprite;
        }

        // Tạo hoặc lấy từ cache sprite vệt chém vòng cung parabol 32x32 cho đòn tấn công của Maniac
        private static Sprite GetOrCreateSlashArcSprite()
        {
            // Tái sử dụng sprite đã lưu trong biến tĩnh nếu có
            if (slashArcSprite != null) return slashArcSprite;
            const int s = 32;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            // Duyệt từng pixel quy chuẩn về [-1, 1] rồi vẽ đường cong parabol mỏng dần về hai đầu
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
            // Cập nhật texture và trả về sprite vệt chém
            tex.Apply();
            slashArcSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 20f);
            return slashArcSprite;
        }
    }
}
