using System;
using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Core;
using HauntedMansion.Enemy;

namespace HauntedMansion.Scenario
{
    public class ScenarioManager : MonoBehaviour
    {
        public static ScenarioManager Instance { get; private set; }

        public static void SetInstance(ScenarioManager instance)
        {
            Instance = instance;
        }

        [Header("Haunt Trigger Requirements")]
        [Tooltip("Number of event rooms of the same scenario needed to trigger the Haunt.")]
        [SerializeField] private int requiredEventRooms = 2;

        private readonly Dictionary<ScenarioType, int> discoveredEventCounts = new Dictionary<ScenarioType, int>();
        private readonly HashSet<string> visitedEventRoomNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private bool hauntTriggered = false;
        private ScenarioType activeScenario = ScenarioType.None;
        private bool hasManiacTrapPin = false;
        private RoomZone maniacTrapPinRoom = null;
        private TrapLockingPinPickup activeTrapPinPickup = null;

        public bool HauntTriggered => hauntTriggered;
        public ScenarioType ActiveScenario => activeScenario;
        public bool HasManiacTrapPin => hasManiacTrapPin;
        public RoomZone ManiacTrapPinRoom => maniacTrapPinRoom;
        public string ManiacTrapPinRoomNameVn => maniacTrapPinRoom != null
            ? VietnameseLocalization.GetRoomDisplayName(maniacTrapPinRoom.roomName)
            : "Kho Vũ Khí / Nhà Bếp";

        public event Action<ScenarioType> OnHauntTriggered;
        public event Action<string> OnScenarioClueRevealed;
        public event Action OnManiacTrapPinCollected;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            ResetScenarios();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void ResetScenarios()
        {
            discoveredEventCounts.Clear();
            discoveredEventCounts[ScenarioType.Ghost] = 0;
            discoveredEventCounts[ScenarioType.Maniac] = 0;
            visitedEventRoomNames.Clear();
            hauntTriggered = false;
            activeScenario = ScenarioType.None;
            ResetManiacTrapPin();
        }

        public void ResetManiacTrapPin()
        {
            hasManiacTrapPin = false;
            maniacTrapPinRoom = null;
            if (activeTrapPinPickup != null && activeTrapPinPickup.gameObject != null)
            {
                if (Application.isPlaying) Destroy(activeTrapPinPickup.gameObject);
                else DestroyImmediate(activeTrapPinPickup.gameObject);
            }
            activeTrapPinPickup = null;
        }

        public void MarkManiacTrapPinCollected()
        {
            if (hasManiacTrapPin)
                return;
            hasManiacTrapPin = true;
            activeTrapPinPickup = null;
            Debug.Log("[ScenarioManager] Maniac Trap Locking Pin collected! Wine Cellar lever is now unlocked.");
            OnManiacTrapPinCollected?.Invoke();
            QuestJournalManager.Instance?.NotifyJournalStateChanged();
        }

        /// <summary>
        /// Spawns the blinking Trap Locking Pin in Armory or Kitchen (preferring placed rooms,
        /// with a guaranteed safe fallback so Maniac Haunt can NEVER soft-lock).
        /// </summary>
        public TrapLockingPinPickup SpawnManiacTrapPin(RoomZone fallbackRoom = null, MansionGraph graphOverride = null)
        {
            if (hasManiacTrapPin)
                return null;

            if (activeTrapPinPickup != null && activeTrapPinPickup.gameObject != null && !activeTrapPinPickup.IsCollected)
                return activeTrapPinPickup;

            MansionGraph graph = graphOverride != null ? graphOverride : MansionGraph.Instance;
            RoomZone chosenRoom = null;

            if (graph != null && graph.AllRooms.Count > 0)
            {
                RoomZone armory = null;
                RoomZone kitchen = null;
                RoomZone anyNonCellarNonFoyer = null;
                RoomZone anyNonCellar = null;

                foreach (RoomZone r in graph.AllRooms)
                {
                    if (r == null) continue;
                    string norm = VietnameseLocalization.NormalizeRoomKey(r.roomName);
                    if (norm == "armory") armory = r;
                    else if (norm == "kitchen") kitchen = r;
                    else if (norm != "winecellar")
                    {
                        if (!r.IsSafeFoyerZone && anyNonCellarNonFoyer == null)
                            anyNonCellarNonFoyer = r;
                        if (anyNonCellar == null)
                            anyNonCellar = r;
                    }
                }

                chosenRoom = armory ?? kitchen ?? anyNonCellarNonFoyer ?? anyNonCellar ?? graph.AllRooms[0];
            }

            if (chosenRoom == null)
                chosenRoom = fallbackRoom;

            if (chosenRoom == null)
                return null;

            maniacTrapPinRoom = chosenRoom;
            activeTrapPinPickup = TrapLockingPinPickup.SpawnInRoom(chosenRoom);
            Debug.Log($"[ScenarioManager] Spawned Maniac Trap Locking Pin in '{chosenRoom.roomName}'.");
            QuestJournalManager.Instance?.NotifyJournalStateChanged();
            return activeTrapPinPickup;
        }

        /// <summary>
        /// Guarantees Haunt triggers when exploration reaches the final room (11/11) if Haunt has not started yet.
        /// </summary>
        public void EnsureHauntTriggeredOnFinalRoom(RoomZone finalRoom)
        {
            if (hauntTriggered)
                return;

            int ghostCount = discoveredEventCounts.ContainsKey(ScenarioType.Ghost) ? discoveredEventCounts[ScenarioType.Ghost] : 0;
            int maniacCount = discoveredEventCounts.ContainsKey(ScenarioType.Maniac) ? discoveredEventCounts[ScenarioType.Maniac] : 0;

            ScenarioType chosen;
            if (maniacCount > ghostCount)
                chosen = ScenarioType.Maniac;
            else if (ghostCount > maniacCount)
                chosen = ScenarioType.Ghost;
            else
                chosen = UnityEngine.Random.value < 0.5f ? ScenarioType.Maniac : ScenarioType.Ghost;

            RoomZone triggerZone = finalRoom;
            if (triggerZone == null)
            {
                PlayerRoomTracker tracker = FindAnyObjectByType<PlayerRoomTracker>();
                if (tracker != null) triggerZone = tracker.CurrentRoom;
            }
            if (triggerZone == null && MansionGraph.Instance != null && MansionGraph.Instance.AllRooms.Count > 0)
            {
                triggerZone = MansionGraph.Instance.AllRooms[0];
            }

            Debug.LogWarning($"[ScenarioManager] Final room reached without Haunt! Forcing Haunt activation ({chosen}).");
            TriggerHaunt(chosen, triggerZone);
        }

        /// <summary>
        /// Called when player enters an Event room for the first time.
        /// Triggers Haunt when 2 Event rooms of the same scenario OR 2 distinct Event rooms are discovered!
        /// </summary>
        public void RegisterEventRoomDiscovery(RoomZone eventRoom, ScenarioType affinity)
        {
            if (hauntTriggered || eventRoom == null)
                return;

            if (affinity == ScenarioType.None)
            {
                // Reinforce the leading scenario, or choose evenly on a tie so both Ghost and Maniac remain reachable
                int ghostCount = discoveredEventCounts[ScenarioType.Ghost];
                int maniacCount = discoveredEventCounts[ScenarioType.Maniac];
                if (maniacCount > ghostCount)
                {
                    affinity = ScenarioType.Maniac;
                }
                else if (ghostCount > maniacCount)
                {
                    affinity = ScenarioType.Ghost;
                }
                else
                {
                    affinity = UnityEngine.Random.value < 0.5f ? ScenarioType.Ghost : ScenarioType.Maniac;
                }
            }

            if (!visitedEventRoomNames.Add(eventRoom.roomName))
            {
                // Already visited this specific event room
                return;
            }

            if (!discoveredEventCounts.ContainsKey(affinity))
            {
                discoveredEventCounts[affinity] = 0;
            }

            discoveredEventCounts[affinity]++;
            Debug.Log($"[ScenarioManager] Discovered Event room '{eventRoom.roomName}' (Affinity: {affinity}). Count: {discoveredEventCounts[affinity]}/{requiredEventRooms} (Total distinct events: {visitedEventRoomNames.Count})");

            if (discoveredEventCounts[affinity] >= requiredEventRooms || visitedEventRoomNames.Count >= requiredEventRooms)
            {
                TriggerHaunt(affinity, eventRoom);
            }
        }

        public void TriggerHaunt(ScenarioType scenario, RoomZone triggerRoom)
        {
            if (hauntTriggered)
                return;

            hauntTriggered = true;
            activeScenario = scenario;
            ResetManiacTrapPin();
            Debug.LogWarning($"[ScenarioManager] *** HAUNT TRIGGERED: {scenario} SCENARIO ***");

            // 1. Save Setpoint Snapshot at player position!
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SaveSetpointSnapshot();
            }

            // 2. Spawn Haunt Boss & Minions (and Trap Locking Pin for Maniac Haunt)
            if (HauntSpawnManager.Instance != null)
            {
                HauntSpawnManager.Instance.SpawnHaunt(scenario, triggerRoom);
            }
            if (scenario == ScenarioType.Maniac)
            {
                SpawnManiacTrapPin(triggerRoom);
            }

            // 3. Switch Game State & Enable Turn-based phase
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetGamePhase(GamePhase.Haunt);
            }

            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.StartHauntTurns();
            }

            OnHauntTriggered?.Invoke(scenario);
        }

        public void RevealClue(string clueText)
        {
            Debug.Log($"[ScenarioManager] Clue Revealed: {clueText}");
            OnScenarioClueRevealed?.Invoke(clueText);
        }

        private void Update()
        {
            if (!hauntTriggered || GameManager.Instance == null || GameManager.Instance.CurrentPhase != GamePhase.Haunt)
                return;

            // Check scenario-specific win/loss conditions
            if (activeScenario == ScenarioType.Ghost)
            {
                MonsterStats ghost = HauntSpawnManager.Instance?.SpawnedBoss;
                if (ghost != null)
                {
                    // Ghost condition 1: Soul Power reaches 5 => Ghost wins! (Player loses)
                    if (ghost.SoulPower >= 5)
                    {
                        Debug.LogWarning("[ScenarioManager] Ghost reached 5 Soul Power! Evil triumphs!");
                        GameManager.Instance.TriggerGameOver(Player.StatType.Sanity, "Ác Linh đã tích đủ 5/5 Sức Mạnh Linh Hồn và nuốt chửng dinh thự!");
                    }
                    // Ghost condition 2: Ghost HP <= 0 => Player wins!
                    else if (ghost.Health <= 0)
                    {
                        Debug.LogWarning("[ScenarioManager] Ghost boss was banished! Player WINS!");
                        GameManager.Instance.TriggerVictory("Bạn đã tiêu diệt Ác Linh bằng đạn muối thiêng và giải thoát dinh thự!");
                    }
                }
            }
        }
    }
}
