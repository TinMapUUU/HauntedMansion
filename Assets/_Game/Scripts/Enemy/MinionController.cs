using System;
using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Dice;
using HauntedMansion.Items;
using HauntedMansion.Player;

namespace HauntedMansion.Enemy
{
    public enum MinionAIState
    {
        ChasingPlayer,
        ReturningToGhost
    }

    [RequireComponent(typeof(MonsterStats))]
    public class MinionController : MonoBehaviour
    {
        private MonsterStats stats;
        private MonsterStats ghostReference;

        public MonsterStats Stats
        {
            get
            {
                if (stats == null)
                {
                    stats = GetComponent<MonsterStats>();
                    if (stats == null)
                    {
                        stats = gameObject.AddComponent<MonsterStats>();
                        stats.Configure(MonsterType.Minion, mightVal: 1, speedVal: 1, soulVal: 0, gunImmunity: false);
                    }
                }
                return stats;
            }
        }
        public MonsterStats GhostReference => ghostReference;
        public MinionAIState CurrentAIState { get; private set; } = MinionAIState.ChasingPlayer;
        public int[] LastMovementRolls { get; private set; } = System.Array.Empty<int>();
        public int LastMovementSteps { get; private set; } = 0;

        public event Action<MinionAIState> OnAIStateChanged;
        public event Action OnSacrificedToGhost;

        private void Awake()
        {
            stats = GetComponent<MonsterStats>();
            stats.Configure(MonsterType.Minion, mightVal: 1, speedVal: 1, soulVal: 0, gunImmunity: false);
        }

        private void Start()
        {
            SubscribeToInventory();
            EvaluateAIState();
        }

        private void OnEnable()
        {
            SubscribeToInventory();
            EvaluateAIState();
        }

        private void OnDisable()
        {
            UnsubscribeFromInventory();
        }

        private void OnDestroy()
        {
            UnsubscribeFromInventory();
        }

        public void SubscribeToInventory()
        {
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.OnInventoryChanged -= EvaluateAIState;
                InventoryManager.Instance.OnInventoryChanged += EvaluateAIState;
            }
        }

        public void UnsubscribeFromInventory()
        {
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.OnInventoryChanged -= EvaluateAIState;
            }
        }

        public void SetGhostReference(MonsterStats ghost)
        {
            ghostReference = ghost;
        }

        /// <summary>
        /// Real-time evaluation of Minion AI state:
        /// - Player has < 2 non-starting chest items (ignoring starting_revolver): ChasingPlayer
        /// - Player has >= 2 non-starting chest items: ReturningToGhost (switches immediately upon 2nd chest pickup)
        /// </summary>
        public void EvaluateAIState()
        {
            SubscribeToInventory();
            int chestItemCount = InventoryManager.Instance != null ? InventoryManager.Instance.NonStartingItemCount : 0;
            MinionAIState targetState = chestItemCount >= 2 ? MinionAIState.ReturningToGhost : MinionAIState.ChasingPlayer;

            if (targetState != CurrentAIState)
            {
                CurrentAIState = targetState;
                Debug.LogWarning($"[MinionController] Minion AI state dynamically shifted to: {CurrentAIState} (Non-Starting Chest Items = {chestItemCount})");
                OnAIStateChanged?.Invoke(CurrentAIState);
            }
        }

        /// <summary>
        /// Executes minion turn using 1 special D6 die [0, 0, 1, 1, 1, 2].
        /// - If Player <= 1 item: Chases Player, contact inflicts -1 to a random Player stat.
        /// - If Player > 1 item: Runs towards Ghost, contact sacrifices Minion (+1 Soul Power to Ghost).
        /// </summary>
        public void ExecuteTurn(PlayerRoomTracker playerTracker, PlayerStats playerStats, StatType? forcedStatDamage = null, int? forcedDieRoll = null)
        {
            if (stats == null || stats.Health <= 0)
                return;

            if (stats.IsStunned)
            {
                stats.TickStun();
                Debug.Log("[MinionController] Minion is stunned and skips turn.");
                return;
            }

            if (playerTracker == null || playerTracker.CurrentRoom == null)
                return;

            EvaluateAIState();

            // Roll 1 special D6 for movement steps [0, 0, 1, 1, 1, 2]
            int steps;
            if (forcedDieRoll.HasValue)
            {
                steps = forcedDieRoll.Value;
                LastMovementRolls = new[] { steps };
            }
            else
            {
                steps = DiceSystem.RollTotal(1, "Minion Movement Roll", out int[] mRolls);
                LastMovementRolls = mRolls;
            }
            LastMovementSteps = steps;
            Debug.Log($"[MinionController] Minion rolled {steps} movement steps.");

            // Resolve Ghost reference if missing
            if (ghostReference == null)
            {
                MonsterStats[] allMonsters = FindObjectsByType<MonsterStats>();
                foreach (var m in allMonsters)
                {
                    if (m != null && m.Type == MonsterType.Ghost && m.Health > 0)
                    {
                        ghostReference = m;
                        break;
                    }
                }
            }

            RoomZone targetRoom = (CurrentAIState == MinionAIState.ChasingPlayer || ghostReference == null || ghostReference.CurrentRoom == null)
                ? playerTracker.CurrentRoom
                : ghostReference.CurrentRoom;

            Debug.Log($"[MinionController] Minion AI: {CurrentAIState}. Target room: '{targetRoom?.roomName}'. Steps: {steps}.");

            if (steps > 0 && MansionGraph.Instance != null && stats.CurrentRoom != null && targetRoom != null)
            {
                for (int i = 0; i < steps; i++)
                {
                    if (stats.CurrentRoom == targetRoom)
                        break;

                    List<RoomZone> path = MansionGraph.Instance.FindShortestPath(stats.CurrentRoom, targetRoom); // Tìm đường đi ngắn nhất theo BFS từ phòng tay sai tới phòng mục tiêu.
                    if (path != null && path.Count > 1) // Đảm bảo tìm thấy lộ trình hợp lệ và còn ít nhất một bước đi.
                    {
                        stats.SetCurrentRoom(path[1]); // Cho tay sai bước tiến 1 ô vào phòng kế tiếp path[1].
                    }
                    else // Nhánh khi không còn đường đi tiếp hoặc đã chạm mục tiêu.
                    {
                        break; // Ngắt vòng lặp di chuyển của tay sai trong lượt hiện tại.
                    }
                }
            }

            // Kiểm tra điều kiện chạm mặt sau khi tay sai di chuyển xong.
            if (CurrentAIState == MinionAIState.ChasingPlayer) // Kiểm tra xem tay sai có đang ở trạng thái săn đuổi người chơi không.
            {
                if (stats.CurrentRoom == playerTracker.CurrentRoom && playerStats != null)
                {
                    StatType statToDamage = forcedStatDamage ?? (StatType)UnityEngine.Random.Range(0, 3);
                    Debug.LogWarning($"[MinionController] Minion caught Player! Inflicting -1 {statToDamage}.");
                    playerStats.TakeDamage(statToDamage, 1);
                }
            }
            else // ReturningToGhost
            {
                if (ghostReference != null && stats.CurrentRoom == ghostReference.CurrentRoom)
                {
                    Debug.LogWarning("[MinionController] Minion returned to Ghost! Ghost gains +1 Soul Power (Sacrifice).");
                    HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Minion_Sacrifice);
                    ghostReference.AddSoulPower(1);
                    OnSacrificedToGhost?.Invoke();

                    // Minion self-destructs upon absorption
                    if (Application.isPlaying)
                        Destroy(gameObject);
                    else
                        DestroyImmediate(gameObject);
                }
            }
        }
    }
}
