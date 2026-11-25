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

        public bool HauntTriggered => hauntTriggered;
        public ScenarioType ActiveScenario => activeScenario;

        public event Action<ScenarioType> OnHauntTriggered;
        public event Action<string> OnScenarioClueRevealed;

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
        }

        /// <summary>
        /// Called when player enters an Event room for the first time.
        /// When 2 Event rooms of the same scenario are discovered, Haunt triggers!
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
            Debug.Log($"[ScenarioManager] Discovered Event room '{eventRoom.roomName}' (Affinity: {affinity}). Count: {discoveredEventCounts[affinity]}/{requiredEventRooms}");

            if (discoveredEventCounts[affinity] >= requiredEventRooms)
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
            Debug.LogWarning($"[ScenarioManager] *** HAUNT TRIGGERED: {scenario} SCENARIO ***");

            // 1. Save Setpoint Snapshot at player position!
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SaveSetpointSnapshot();
            }

            // 2. Spawn Haunt Boss & Minions
            if (HauntSpawnManager.Instance != null)
            {
                HauntSpawnManager.Instance.SpawnHaunt(scenario, triggerRoom);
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
