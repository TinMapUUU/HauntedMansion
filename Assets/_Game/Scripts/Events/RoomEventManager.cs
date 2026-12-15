using System;
using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Core;
using HauntedMansion.Dice;
using HauntedMansion.Items;
using HauntedMansion.Map;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

namespace HauntedMansion.Events
{
    /// <summary>
    /// Manages the 7 Betrayal-style Room Events:
    /// - Each of the 7 rooms triggers at most 1 time per run.
    /// - Resolves dice rolls (High >= 4: +1 stat, Mid = 3: neutral, Low <= 2: -1 stat).
    /// - Hardcore roguelite rule: if a stat drops to 0 (even during Exploration), triggers immediate Game Over.
    /// - Triggers 5-frame FloorSpikeTrapVisual in Crypt on failure, grants LibraryClue in Library,
    ///   and logs every completed event into QuestJournalManager.
    /// </summary>
    public class RoomEventManager : MonoBehaviour
    {
        public static RoomEventManager Instance { get; private set; }

        private readonly HashSet<string> completedRoomKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public int CompletedEventsCount => completedRoomKeys.Count;

        public event Action<RoomEventOutcomeResult> OnRoomEventResolved;
        public event Action<string> OnRoomEventCompletedKey;

        public static void SetInstance(RoomEventManager instance)
        {
            Instance = instance;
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
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void ResetForNewRun()
        {
            completedRoomKeys.Clear();
        }

        public bool IsEventCompleted(string roomName)
        {
            string norm = VietnameseLocalization.NormalizeRoomKey(roomName);
            return !string.IsNullOrEmpty(norm) && completedRoomKeys.Contains(norm);
        }

        public int GetPlayerDiceCountForEvent(RoomEventDefinition def, PlayerStats stats, InventoryManager inv = null)
        {
            if (def == null)
                return 1;

            if (stats == null)
                return 3;

            switch (def.rollStat)
            {
                case StatType.Might:
                    return Mathf.Max(1, stats.Might);
                case StatType.Sanity:
                    return Mathf.Max(1, stats.Sanity);
                case StatType.Speed:
                    return Mathf.Max(1, stats.GetEffectiveSpeed(inv != null ? inv : InventoryManager.Instance));
                default:
                    return 3;
            }
        }

        /// <summary>
        /// Opens the Parchment Event Letter UI for the specified room event.
        /// When the player confirms the roll, launches the 2.5D Dice Tray and applies the outcome.
        /// </summary>
        public bool BeginRoomEventInteraction(
            string roomName,
            RoomPiece roomPiece = null,
            PlayerStats playerStats = null,
            Action<RoomEventOutcomeResult> onCompleted = null)
        {
            if (!RoomEventCatalog.TryGetEvent(roomName, out RoomEventDefinition def))
                return false;

            if (IsEventCompleted(roomName))
                return false;

            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
                return false;

            PlayerStats stats = playerStats != null ? playerStats : FindAnyObjectByType<PlayerStats>();
            if (stats != null && stats.IsDead)
                return false;

            int diceCount = GetPlayerDiceCountForEvent(def, stats);

            if (Application.isPlaying && UIManager.Instance != null)
            {
                UIManager.Instance.ShowRoomEventLetter(
                    def,
                    diceCount,
                    onRollConfirmed: () =>
                    {
                        ExecuteRoomEventRollWithTray(def, roomPiece, stats, onCompleted);
                    });
                return true;
            }

            // EditMode / headless fallback: resolve synchronously
            RoomEventOutcomeResult outcome = ResolveRoomEventImmediate(roomName, roomPiece, stats);
            onCompleted?.Invoke(outcome);
            return true;
        }

        private void ExecuteRoomEventRollWithTray(
            RoomEventDefinition def,
            RoomPiece roomPiece,
            PlayerStats stats,
            Action<RoomEventOutcomeResult> onCompleted)
        {
            if (IsEventCompleted(def.roomKey))
                return;

            int diceCount = GetPlayerDiceCountForEvent(def, stats);
            int total = DiceSystem.RollTotal(diceCount, $"Room Event Roll: {def.roomKey}", out int[] rolls);
            RoomEventOutcomeResult outcome = RoomEventCatalog.EvaluateOutcome(def, rolls, total);

            string subtitle = $"Tung {diceCount} xúc xắc {VietnameseLocalization.GetStatDisplayName(def.rollStat)} " +
                              $"(Cao >= {RoomEventCatalog.HighTierMinRoll} | TB = {RoomEventCatalog.MidTierRoll} | Thấp <= {RoomEventCatalog.LowTierMaxRoll})";

            if (Application.isPlaying && UIManager.Instance != null)
            {
                UIManager.Instance.ShowSingleRollDiceTray(
                    title: $"{def.roomDisplayNameVn.ToUpperInvariant()} — {def.eventTitleVn}",
                    subtitle: subtitle,
                    rolls: rolls,
                    total: total,
                    outcomeSummary: outcome.outcomeTextVn,
                    autoDismissSeconds: 0f,
                    onFinished: () =>
                    {
                        ApplyResolvedOutcome(def, outcome, roomPiece, stats);
                        onCompleted?.Invoke(outcome);
                    });
            }
            else
            {
                ApplyResolvedOutcome(def, outcome, roomPiece, stats);
                onCompleted?.Invoke(outcome);
            }
        }

        /// <summary>
        /// Synchronous deterministic entry point (ideal for unit tests and headless resolution).
        /// </summary>
        public RoomEventOutcomeResult ResolveRoomEventImmediate(
            string roomName,
            RoomPiece roomPiece = null,
            PlayerStats playerStats = null,
            int[] forcedRolls = null,
            int? forcedTotal = null)
        {
            if (!RoomEventCatalog.TryGetEvent(roomName, out RoomEventDefinition def))
            {
                return default;
            }

            if (IsEventCompleted(roomName))
            {
                return default;
            }

            PlayerStats stats = playerStats != null ? playerStats : FindAnyObjectByType<PlayerStats>();
            int diceCount = GetPlayerDiceCountForEvent(def, stats);

            int[] rolls;
            int total;
            if (forcedRolls != null)
            {
                rolls = forcedRolls;
                total = 0;
                for (int i = 0; i < rolls.Length; i++) total += rolls[i];
            }
            else if (forcedTotal.HasValue)
            {
                total = Mathf.Max(0, forcedTotal.Value);
                rolls = DecomposeTotal(total);
            }
            else
            {
                total = DiceSystem.RollTotal(diceCount, $"Room Event Roll: {def.roomKey}", out rolls);
            }

            RoomEventOutcomeResult outcome = RoomEventCatalog.EvaluateOutcome(def, rolls, total);
            ApplyResolvedOutcome(def, outcome, roomPiece, stats);
            return outcome;
        }

        private void ApplyResolvedOutcome(
            RoomEventDefinition def,
            RoomEventOutcomeResult outcome,
            RoomPiece roomPiece,
            PlayerStats stats)
        {
            string norm = VietnameseLocalization.NormalizeRoomKey(def.roomKey);
            if (!completedRoomKeys.Add(norm))
                return;

            // Ensure GameManager is bound to PlayerStats so hardcore stat=0 death ALWAYS triggers Game Over (even in Exploration!)
            if (GameManager.Instance != null)
            {
                GameManager.Instance.BindPlayerEvents();
            }

            // 1. Trigger 5-stage floor spike trap in Crypt on failure
            if (outcome.triggeredCryptSpikes)
            {
                FloorSpikeTrapVisual spike = null;
                if (roomPiece != null)
                {
                    spike = roomPiece.GetComponentInChildren<FloorSpikeTrapVisual>(true);
                }
                if (spike == null)
                {
                    // Find spike trap belonging to a Crypt room
                    FloorSpikeTrapVisual[] allSpikes = FindObjectsByType<FloorSpikeTrapVisual>(FindObjectsInactive.Exclude);
                    foreach (var s in allSpikes)
                    {
                        RoomZone z = s.GetComponentInParent<RoomPiece>()?.GetRoomZone() ?? s.GetComponentInParent<RoomZone>();
                        if (z != null && VietnameseLocalization.NormalizeRoomKey(z.roomName) == "crypt")
                        {
                            spike = s;
                            break;
                        }
                    }
                    if (spike == null && allSpikes.Length > 0)
                        spike = allSpikes[0];
                }

                if (spike != null)
                {
                    spike.PlayTriggerSequence(0.65f);
                }
            }

            // 2. Grant Library clue if Library event
            if (outcome.grantedLibraryClue)
            {
                LibraryClue clue = roomPiece != null
                    ? roomPiece.GetComponentInChildren<LibraryClue>(true)
                    : FindAnyObjectByType<LibraryClue>();
                if (clue != null)
                {
                    clue.MarkCollectedFromRoomEvent();
                }
                else
                {
                    ScenarioManager.Instance?.RevealClue(LibraryClue.ClueText);
                }
            }

            // 3. Apply stat delta (Hardcore roguelite: if stat reaches 0 in Exploration, GameManager triggers GameOver!)
            if (stats != null && outcome.statDelta != 0)
            {
                stats.ModifyStat(outcome.affectedStat, outcome.statDelta);
            }

            // 4. Record into Quest Journal Story Archive
            if (QuestJournalManager.Instance != null)
            {
                QuestJournalManager.Instance.RecordRoomEventStory(outcome);
            }

            // 5. Show result banner if player survived
            if (UIManager.Instance != null &&
                (GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.GameOver))
            {
                UIManager.Instance.ShowBanner($"{def.roomDisplayNameVn}: {outcome.outcomeTextVn}", 5.0f);
            }

            OnRoomEventCompletedKey?.Invoke(norm);
            OnRoomEventResolved?.Invoke(outcome);

            Debug.Log($"[RoomEventManager] Resolved '{def.roomKey}' (Total={outcome.totalRoll}, Tier={outcome.tier}, Delta={outcome.statDelta} {outcome.affectedStat}).");
        }

        private static int[] DecomposeTotal(int total)
        {
            if (total <= 0) return new[] { 0 };
            int twos = total / 2;
            int ones = total % 2;
            int[] arr = new int[twos + ones];
            for (int i = 0; i < twos; i++) arr[i] = 2;
            if (ones > 0) arr[twos] = 1;
            return arr;
        }
    }
}
