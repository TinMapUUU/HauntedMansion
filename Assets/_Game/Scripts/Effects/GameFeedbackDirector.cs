using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Events;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

namespace HauntedMansion.Effects
{
    /// <summary>
    /// World & event VFX coordinator under [System_Managers]:
    /// - Boss Haunt spawn burst + screen flash + camera shake
    /// - Maniac 'Sát Khí Gầm Rú' shockwave
    /// - Room & Random Event buff/curse flashes + floating stat popups
    /// - Hazard bursts (Toxic Flower spores, Crypt Spikes sparks, Rotten Floor splinters)
    /// - Orbiting stun-stars indicator on stunned Boss/Minion
    /// - Smooth room-to-room Boss glide during monster turns
    /// </summary>
    public class GameFeedbackDirector : MonoBehaviour // Lớp điều phối hiệu ứng hình ảnh VFX và phản hồi trạng thái khi có sự kiện
    {
        public static GameFeedbackDirector Instance { get; private set; } // Thuộc tính Singleton giúp các hệ thống khác gọi phát hiệu ứng phản hồi

        private bool subscribed = false; // Cờ đánh dấu đã đăng ký lắng nghe các sự kiện game hay chưa để tránh lặp
        private readonly Dictionary<MonsterStats, GameObject> stunIndicators = new Dictionary<MonsterStats, GameObject>(); // Từ điển ánh xạ từng quái vật với biểu tượng sao choáng bay trên đầu
        private static Sprite stunStarSprite; // Biến tĩnh lưu sprite ngôi sao dùng chung cho biểu tượng choáng của mọi quái

        public static void SetInstance(GameFeedbackDirector inst) // Hàm thiết lập thực thể Instance cho GameFeedbackDirector từ bên ngoài
        {
            Instance = inst; // Gán tham chiếu inst vào thuộc tính tĩnh Instance dùng chung
        }

        private void Awake() // Hàm Awake chạy khi khởi tạo object để thiết lập Singleton và đăng ký sự kiện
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

        private void Start()
        {
            if (!Application.isPlaying)
                return;

            ScreenFlashOverlay.EnsureInstance();
            SubscribeEvents();
        }

        private void Update()
        {
            if (!Application.isPlaying)
                return;

            if (!subscribed)
            {
                SubscribeEvents();
            }

            UpdateStunIndicators();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SubscribeEvents()
        {
            if (subscribed)
                return;

            if (ScenarioManager.Instance != null)
            {
                ScenarioManager.Instance.OnHauntTriggered -= HandleHauntTriggered;
                ScenarioManager.Instance.OnHauntTriggered += HandleHauntTriggered;
            }

            if (RoomEventManager.Instance != null)
            {
                RoomEventManager.Instance.OnRoomEventResolved -= HandleRoomEventResolved;
                RoomEventManager.Instance.OnRoomEventResolved += HandleRoomEventResolved;
            }

            if (RandomMansionEventManager.Instance != null)
            {
                RandomMansionEventManager.Instance.OnRandomCardResolved -= HandleRandomCardResolved;
                RandomMansionEventManager.Instance.OnRandomCardResolved += HandleRandomCardResolved;
            }

            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            if (rpm != null)
            {
                rpm.OnRoomPlaced -= HandleRoomPlaced;
                rpm.OnRoomPlaced += HandleRoomPlaced;
            }

            subscribed = true;
        }

        private void UnsubscribeEvents()
        {
            if (!subscribed)
                return;

            if (ScenarioManager.Instance != null)
            {
                ScenarioManager.Instance.OnHauntTriggered -= HandleHauntTriggered;
            }
            if (RoomEventManager.Instance != null)
            {
                RoomEventManager.Instance.OnRoomEventResolved -= HandleRoomEventResolved;
            }
            if (RandomMansionEventManager.Instance != null)
            {
                RandomMansionEventManager.Instance.OnRandomCardResolved -= HandleRandomCardResolved;
            }

            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            if (rpm != null)
            {
                rpm.OnRoomPlaced -= HandleRoomPlaced;
            }

            subscribed = false;
        }

        private void HandleHauntTriggered(ScenarioType scenario)
        {
            if (!Application.isPlaying)
                return;

            Color flashCol = scenario == ScenarioType.Ghost
                ? new Color(0.58f, 0.22f, 0.96f, 1f)
                : new Color(0.92f, 0.12f, 0.16f, 1f);

            ScreenFlashOverlay.EnsureInstance().FlashEdge(flashCol, 0.72f, 0.75f);

            CameraFollow cam = FindAnyObjectByType<CameraFollow>();
            if (cam != null)
            {
                cam.TriggerShake(0.42f, 0.24f);
            }

            MonsterStats boss = HauntSpawnManager.Instance != null ? HauntSpawnManager.Instance.SpawnedBoss : null;
            if (boss != null)
            {
                CombatFeedbackController.SpawnBurstParticles(boss.transform.position, flashCol, 22, 4.5f, 0.65f);
                BindBossStunListener(boss);
            }
        }

        private void BindBossStunListener(MonsterStats monster)
        {
            if (monster == null)
                return;
            monster.OnStunStateChanged -= HandleBossStunChanged;
            monster.OnStunStateChanged += HandleBossStunChanged;
        }

        private void HandleBossStunChanged(bool stunned)
        {
            MonsterStats boss = HauntSpawnManager.Instance != null ? HauntSpawnManager.Instance.SpawnedBoss : null;
            if (boss != null)
            {
                EnsureStunIndicator(boss, stunned);
            }
        }

        private void HandleRoomEventResolved(RoomEventOutcomeResult outcome)
        {
            if (!Application.isPlaying)
                return;

            PlayerRoomTracker tracker = FindAnyObjectByType<PlayerRoomTracker>();
            Vector3 pos = tracker != null ? tracker.transform.position : Vector3.zero;

            if (outcome.triggeredCryptSpikes)
            {
                PlaySpikeTrapBurst(pos);
            }

            if (outcome.statDelta > 0)
            {
                ScreenFlashOverlay.Instance?.FlashEdge(new Color(0.18f, 0.88f, 0.52f, 1f), 0.45f, 0.42f);
                string statVn = VietnameseLocalization.GetStatDisplayName(outcome.affectedStat);
                FloatingWorldText.Spawn(pos, $"+{outcome.statDelta} {statVn}", new Color(0.38f, 1.0f, 0.62f, 1f), 5.6f, 1.15f);
            }
            else if (outcome.statDelta < 0)
            {
                ScreenFlashOverlay.Instance?.FlashEdge(new Color(0.75f, 0.14f, 0.35f, 1f), 0.52f, 0.45f);
                string statVn = VietnameseLocalization.GetStatDisplayName(outcome.affectedStat);
                FloatingWorldText.Spawn(pos, $"{outcome.statDelta} {statVn}", new Color(1.0f, 0.35f, 0.42f, 1f), 5.6f, 1.15f);
            }
        }

        private void HandleRandomCardResolved(RandomMansionCardResult card)
        {
            if (!Application.isPlaying)
                return;

            PlayerRoomTracker tracker = FindAnyObjectByType<PlayerRoomTracker>();
            Vector3 pos = tracker != null ? tracker.transform.position : Vector3.zero;

            if (card.passed)
            {
                ScreenFlashOverlay.Instance?.FlashEdge(new Color(0.22f, 0.86f, 0.55f, 1f), 0.38f, 0.38f);
                FloatingWorldText.Spawn(pos, "VƯỢT QUA!", new Color(0.45f, 1.0f, 0.68f, 1f), 5.2f, 1.0f);
                return;
            }

            ScreenFlashOverlay.Instance?.FlashEdge(new Color(0.68f, 0.14f, 0.52f, 1f), 0.55f, 0.48f);
            if (card.cardId == RandomMansionCardId.RottenFloorboards)
            {
                PlayRottenFloorBurst(pos);
            }
            if (card.damageAmount > 0)
            {
                string statVn = VietnameseLocalization.GetStatDisplayName(card.damagedStat);
                FloatingWorldText.Spawn(pos, $"-{card.damageAmount} {statVn}", new Color(1.0f, 0.36f, 0.46f, 1f), 5.6f, 1.15f);
            }
            else if (card.droppedItem)
            {
                FloatingWorldText.Spawn(pos, $"RƠI {card.droppedItemName.ToUpperInvariant()}!", new Color(1.0f, 0.72f, 0.24f, 1f), 5.2f, 1.15f);
            }
        }

        private void HandleRoomPlaced(RoomDefinition _, RoomPiece piece)
        {
            if (!Application.isPlaying || piece == null)
                return;
            CombatFeedbackController.SpawnBurstParticles(piece.GetVisualCenter(), new Color(0.75f, 0.72f, 0.66f, 0.65f), 12, 2.8f, 0.45f);
        }

        public void PlayBossRoarShockwave(Vector3 worldPos)
        {
            if (!Application.isPlaying)
                return;
            ScreenFlashOverlay.Instance?.FlashEdge(new Color(0.92f, 0.14f, 0.18f, 1f), 0.52f, 0.50f);
            FindAnyObjectByType<CameraFollow>()?.TriggerShake(0.32f, 0.22f);
            CombatFeedbackController.SpawnBurstParticles(worldPos, new Color(0.95f, 0.20f, 0.24f, 1f), 18, 4.6f, 0.52f);
            FloatingWorldText.Spawn(worldPos, "SÁT KHÍ GẦM RÚ!", new Color(1.0f, 0.32f, 0.34f, 1f), 5.5f, 1.15f);
        }

        public void PlayToxicFlowerBurst(Vector3 worldPos)
        {
            if (!Application.isPlaying)
                return;
            CombatFeedbackController.SpawnBurstParticles(worldPos, new Color(0.86f, 0.22f, 0.68f, 1f), 16, 3.2f, 0.52f);
            ScreenFlashOverlay.Instance?.FlashEdge(new Color(0.78f, 0.18f, 0.58f, 1f), 0.42f, 0.42f);
        }

        public void PlaySpikeTrapBurst(Vector3 worldPos)
        {
            if (!Application.isPlaying)
                return;
            CombatFeedbackController.SpawnBurstParticles(worldPos, new Color(0.82f, 0.86f, 0.94f, 1f), 14, 3.5f, 0.36f);
            FindAnyObjectByType<CameraFollow>()?.TriggerShake(0.20f, 0.16f);
        }

        public void PlayRottenFloorBurst(Vector3 worldPos)
        {
            if (!Application.isPlaying)
                return;
            CombatFeedbackController.SpawnBurstParticles(worldPos, new Color(0.62f, 0.40f, 0.22f, 1f), 14, 3.4f, 0.42f);
            FindAnyObjectByType<CameraFollow>()?.TriggerShake(0.22f, 0.18f);
        }

        public void GlideMonsterToPosition(MonsterStats monster, Vector3 fromPos, Vector3 toPos, float duration = 0.28f)
        {
            if (!Application.isPlaying || monster == null || !gameObject.activeInHierarchy)
                return;
            if (Vector2.Distance(fromPos, toPos) < 0.05f)
                return;
            StartCoroutine(GlideRoutine(monster, fromPos, toPos, duration));
        }

        private IEnumerator GlideRoutine(MonsterStats monster, Vector3 fromPos, Vector3 toPos, float duration)
        {
            float t = 0f;
            while (t < duration && monster != null && monster.Health > 0)
            {
                if (CombatFeedbackController.Instance != null && CombatFeedbackController.Instance.IsPlayingBeat)
                    yield break;

                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float smooth = u * u * (3f - 2f * u);
                monster.transform.position = Vector3.Lerp(fromPos, toPos, smooth);
                yield return null;
            }

            if (monster != null && monster.Health > 0 &&
                (CombatFeedbackController.Instance == null || !CombatFeedbackController.Instance.IsPlayingBeat))
            {
                monster.transform.position = toPos;
            }
        }

        public void EnsureStunIndicator(MonsterStats monster, bool visible)
        {
            if (monster == null)
                return;

            if (!visible)
            {
                if (stunIndicators.TryGetValue(monster, out GameObject existing) && existing != null)
                {
                    existing.SetActive(false);
                }
                return;
            }

            if (!stunIndicators.TryGetValue(monster, out GameObject indicator) || indicator == null)
            {
                indicator = new GameObject("StunStarsIndicator");
                indicator.transform.SetParent(monster.transform, false);
                indicator.transform.localPosition = new Vector3(0f, 1.05f, 0f);
                indicator.transform.localScale = new Vector3(0.65f, 0.65f, 1f);

                SpriteRenderer sr = indicator.AddComponent<SpriteRenderer>();
                sr.sprite = GetOrCreateStunStarSprite();
                sr.sharedMaterial = PixelArtUIGenerator.GetUnlitSpriteMaterial();
                sr.sortingLayerName = "Foreground";
                sr.sortingOrder = 22;
                sr.color = new Color(1.0f, 0.92f, 0.28f, 1f);

                stunIndicators[monster] = indicator;
            }

            indicator.SetActive(true);
        }

        private void UpdateStunIndicators()
        {
            MonsterStats boss = HauntSpawnManager.Instance != null ? HauntSpawnManager.Instance.SpawnedBoss : null;
            if (boss != null && boss.IsStunned && boss.Health > 0)
            {
                EnsureStunIndicator(boss, true);
            }
            else if (boss != null && (!boss.IsStunned || boss.Health <= 0))
            {
                EnsureStunIndicator(boss, false);
            }

            if (stunIndicators.Count == 0)
                return;

            List<MonsterStats> toRemove = null;
            foreach (var kv in stunIndicators)
            {
                if (kv.Key == null || kv.Value == null)
                {
                    if (toRemove == null) toRemove = new List<MonsterStats>();
                    toRemove.Add(kv.Key);
                    continue;
                }

                if (!kv.Key.IsStunned || kv.Key.Health <= 0)
                {
                    kv.Value.SetActive(false);
                }
                else if (kv.Value.activeSelf)
                {
                    float bob = Mathf.Sin(Time.unscaledTime * 5f) * 0.10f;
                    kv.Value.transform.localPosition = new Vector3(Mathf.Cos(Time.unscaledTime * 4f) * 0.15f, 1.05f + bob, 0f);
                    kv.Value.transform.Rotate(0f, 0f, 180f * Time.unscaledDeltaTime);
                }
            }

            if (toRemove != null)
            {
                for (int i = 0; i < toRemove.Count; i++)
                    stunIndicators.Remove(toRemove[i]);
            }
        }

        private static Sprite GetOrCreateStunStarSprite()
        {
            if (stunStarSprite != null) return stunStarSprite;
            const int s = 18;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color clear = Color.clear;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, clear);

            void DrawMiniStar(int cx, int cy, Color col)
            {
                for (int dy = -2; dy <= 2; dy++)
                    for (int dx = -2; dx <= 2; dx++)
                        if (Mathf.Abs(dx) + Mathf.Abs(dy) <= 2)
                            tex.SetPixel(Mathf.Clamp(cx + dx, 0, s - 1), Mathf.Clamp(cy + dy, 0, s - 1), col);
            }

            DrawMiniStar(4, 10, new Color(1f, 0.94f, 0.32f, 1f));
            DrawMiniStar(13, 11, new Color(1f, 0.88f, 0.25f, 1f));
            DrawMiniStar(9, 4, new Color(1f, 0.98f, 0.65f, 1f));
            tex.Apply();
            stunStarSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 18f);
            return stunStarSprite;
        }
    }
}
