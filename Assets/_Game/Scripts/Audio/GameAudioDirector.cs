using System;
using UnityEngine;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Events;
using HauntedMansion.Items;
using HauntedMansion.Map;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

namespace HauntedMansion.Audio
{
    /// <summary>
    /// Centralized event-driven audio director for gameplay scenes.
    /// Lives under [System_Managers] (scene-scoped) and delegates playback to root DontDestroyOnLoad AudioManager.
    /// </summary>
    public class GameAudioDirector : MonoBehaviour
    {
        public static GameAudioDirector Instance { get; private set; }

        private float nextHeartbeatPollTime = 0f;
        private bool subscribed = false;
        private bool playedEntrySlam = false;

        public static void SetInstance(GameAudioDirector inst)
        {
            Instance = inst;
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

        private void Start()
        {
            if (!Application.isPlaying)
                return;

            AudioManager audio = AudioManager.EnsureInstance();
            SubscribeEvents();

            GamePhase phase = GameManager.Instance != null ? GameManager.Instance.CurrentPhase : GamePhase.Exploration;
            SyncMusicForPhase(phase);
            audio.PlayAmbience(SoundId.Amb_MansionWind);

            if (phase == GamePhase.Exploration && !playedEntrySlam)
            {
                playedEntrySlam = true;
                audio.PlaySfx(SoundId.Sfx_Door_SlamEntry);
            }
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.StopHeartbeat();
                AudioManager.Instance.StopLoopSfx();
            }
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (!Application.isPlaying)
                return;

            if (!subscribed)
            {
                SubscribeEvents();
            }

            if (Time.unscaledTime < nextHeartbeatPollTime)
                return;

            nextHeartbeatPollTime = Time.unscaledTime + 0.35f;
            UpdateBossProximityHeartbeat();
        }

        public void SubscribeEvents()
        {
            if (subscribed)
                return;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGamePhaseChanged -= HandleGamePhaseChanged;
                GameManager.Instance.OnGamePhaseChanged += HandleGamePhaseChanged;
            }

            if (ScenarioManager.Instance != null)
            {
                ScenarioManager.Instance.OnHauntTriggered -= HandleHauntTriggered;
                ScenarioManager.Instance.OnHauntTriggered += HandleHauntTriggered;

                ScenarioManager.Instance.OnScenarioClueRevealed -= HandleClueRevealed;
                ScenarioManager.Instance.OnScenarioClueRevealed += HandleClueRevealed;

                ScenarioManager.Instance.OnManiacTrapPinCollected -= HandleTrapPinCollected;
                ScenarioManager.Instance.OnManiacTrapPinCollected += HandleTrapPinCollected;
            }

            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            if (rpm != null)
            {
                rpm.OnRoomPlaced -= HandleRoomPlaced;
                rpm.OnRoomPlaced += HandleRoomPlaced;

                rpm.OnMansionLockdown -= HandleMansionLockdown;
                rpm.OnMansionLockdown += HandleMansionLockdown;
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

            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.OnItemDroppedToRoom -= HandleItemDropped;
                InventoryManager.Instance.OnItemDroppedToRoom += HandleItemDropped;
            }

            subscribed = true;
        }

        private void UnsubscribeEvents()
        {
            if (!subscribed)
                return;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGamePhaseChanged -= HandleGamePhaseChanged;
            }

            if (ScenarioManager.Instance != null)
            {
                ScenarioManager.Instance.OnHauntTriggered -= HandleHauntTriggered;
                ScenarioManager.Instance.OnScenarioClueRevealed -= HandleClueRevealed;
                ScenarioManager.Instance.OnManiacTrapPinCollected -= HandleTrapPinCollected;
            }

            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            if (rpm != null)
            {
                rpm.OnRoomPlaced -= HandleRoomPlaced;
                rpm.OnMansionLockdown -= HandleMansionLockdown;
            }

            if (RoomEventManager.Instance != null)
            {
                RoomEventManager.Instance.OnRoomEventResolved -= HandleRoomEventResolved;
            }

            if (RandomMansionEventManager.Instance != null)
            {
                RandomMansionEventManager.Instance.OnRandomCardResolved -= HandleRandomCardResolved;
            }

            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.OnItemDroppedToRoom -= HandleItemDropped;
            }

            subscribed = false;
        }

        private void HandleGamePhaseChanged(GamePhase phase)
        {
            SyncMusicForPhase(phase);
            if (phase == GamePhase.Victory || phase == GamePhase.GameOver)
            {
                AudioManager.Instance?.StopHeartbeat();
                AudioManager.Instance?.StopLoopSfx();
            }
        }

        private void SyncMusicForPhase(GamePhase phase)
        {
            if (AudioManager.Instance == null)
                return;

            switch (phase)
            {
                case GamePhase.Exploration:
                    AudioManager.Instance.PlayBgm(SoundId.Bgm_Exploration, 0.9f);
                    break;
                case GamePhase.Haunt:
                    ScenarioType scenario = ScenarioManager.Instance != null ? ScenarioManager.Instance.ActiveScenario : ScenarioType.Maniac;
                    SoundId hauntBgm = scenario == ScenarioType.Ghost ? SoundId.Bgm_Haunt_Ghost : SoundId.Bgm_Haunt_Maniac;
                    AudioManager.Instance.PlayBgm(hauntBgm, 0.75f);
                    break;
                case GamePhase.Victory:
                case GamePhase.GameOver:
                    AudioManager.Instance.StopBgm(1.1f);
                    break;
            }
        }

        private void HandleHauntTriggered(ScenarioType scenario)
        {
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Haunt_Trigger);
            SoundId hauntBgm = scenario == ScenarioType.Ghost ? SoundId.Bgm_Haunt_Ghost : SoundId.Bgm_Haunt_Maniac;
            AudioManager.Instance?.PlayBgm(hauntBgm, 0.85f);
        }

        private void HandleClueRevealed(string _)
        {
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Clue_Found);
        }

        private void HandleTrapPinCollected()
        {
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Item_Pickup);
        }

        private void HandleRoomPlaced(RoomDefinition _, RoomPiece __)
        {
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Room_PlaceThud);
        }

        private void HandleMansionLockdown()
        {
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Mansion_Lockdown);
        }

        private void HandleRoomEventResolved(RoomEventOutcomeResult outcome)
        {
            if (AudioManager.Instance == null)
                return;

            if (outcome.statDelta > 0)
            {
                AudioManager.Instance.PlaySfx(SoundId.Sfx_Event_BuffGood);
            }
            else if (outcome.statDelta < 0 || outcome.triggeredCryptSpikes)
            {
                AudioManager.Instance.PlaySfx(SoundId.Sfx_Event_CurseBad);
            }
            else
            {
                AudioManager.Instance.PlaySfx(SoundId.Sfx_Event_BuffGood, 0.65f);
            }
        }

        private void HandleRandomCardResolved(RandomMansionCardResult card)
        {
            if (AudioManager.Instance == null)
                return;

            if (card.passed)
            {
                AudioManager.Instance.PlaySfx(SoundId.Sfx_Event_BuffGood);
            }
            else
            {
                AudioManager.Instance.PlaySfx(SoundId.Sfx_Event_CurseBad);
            }
        }

        private void HandleItemDropped(ItemData _, RoomZone __)
        {
            AudioManager.Instance?.PlaySfx(SoundId.Sfx_Item_DropClatter);
        }

        private void UpdateBossProximityHeartbeat()
        {
            if (AudioManager.Instance == null)
                return;

            if (GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.Haunt)
            {
                AudioManager.Instance.StopHeartbeat();
                return;
            }

            if (UIManager.Instance != null && UIManager.Instance.BossProximityView != null && UIManager.Instance.BossProximityView.IsDistanceBadgeVisible)
            {
                AudioManager.Instance.SetHeartbeatIntensity(UIManager.Instance.BossProximityView.LastRoomDistance);
                return;
            }

            MonsterStats boss = HauntSpawnManager.Instance != null ? HauntSpawnManager.Instance.SpawnedBoss : null;
            PlayerRoomTracker tracker = FindAnyObjectByType<PlayerRoomTracker>();
            if (boss == null || boss.Health <= 0 || tracker == null || tracker.CurrentRoom == null || boss.CurrentRoom == null || MansionGraph.Instance == null)
            {
                AudioManager.Instance.StopHeartbeat();
                return;
            }

            int dist = MansionGraph.Instance.GetRoomDistance(tracker.CurrentRoom, boss.CurrentRoom);
            AudioManager.Instance.SetHeartbeatIntensity(dist);
        }
    }
}
