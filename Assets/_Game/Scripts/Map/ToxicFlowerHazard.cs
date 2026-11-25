using UnityEngine;
using HauntedMansion.Core;
using HauntedMansion.UI;

namespace HauntedMansion.Map
{
    /// <summary>
    /// Conservatory floor hazard (toxic red flowers):
    /// Stepping on it deducts -1 Speed for the current turn (capped to once per turn/visit)
    /// and displays a toxic pollen warning toast.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ToxicFlowerHazard : MonoBehaviour
    {
        [SerializeField] private int speedPenalty = 1;
        [SerializeField] private string warningTitle = "PHẤN HOA ĐỘC";
        [SerializeField] private string warningMessage = "Bào tử hoa đỏ thẫm làm bạn nghẹt thở! (-1 Tốc Độ lượt này)";
        [SerializeField] private float explorationCooldownSeconds = 6f;

        private int lastTriggeredTurn = int.MinValue;
        private float lastTriggerTime = -999f;
        private bool playerCurrentlyInside = false;

        public int SpeedPenalty => speedPenalty;
        public int LastTriggeredTurn => lastTriggeredTurn;

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null || playerCurrentlyInside)
                return;

            PlayerRoomTracker tracker = other.GetComponent<PlayerRoomTracker>();
            if (tracker == null) tracker = other.GetComponentInParent<PlayerRoomTracker>();
            if (tracker == null)
                return;

            playerCurrentlyInside = true;
            TryApplyHazard(tracker);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other == null)
                return;

            PlayerRoomTracker tracker = other.GetComponent<PlayerRoomTracker>();
            if (tracker == null) tracker = other.GetComponentInParent<PlayerRoomTracker>();
            if (tracker != null)
            {
                playerCurrentlyInside = false;
            }
        }

        /// <summary>
        /// Applies -1 Speed penalty once per turn (or once per cooldown window during Exploration).
        /// Returns true if the penalty was applied.
        /// </summary>
        public bool TryApplyHazard(PlayerRoomTracker tracker, int? turnOverride = null)
        {
            if (tracker == null || speedPenalty <= 0)
                return false;

            if (GameManager.Instance != null &&
                (GameManager.Instance.CurrentPhase == GamePhase.GameOver ||
                 GameManager.Instance.CurrentPhase == GamePhase.Victory))
            {
                return false;
            }

            int currentTurn = turnOverride ?? (TurnManager.Instance != null ? TurnManager.Instance.TurnNumber : 0);
            if (currentTurn > 0)
            {
                // Haunt turn-based mode: cap to once per turn
                if (lastTriggeredTurn == currentTurn)
                    return false;
                lastTriggeredTurn = currentTurn;
            }
            else
            {
                // Exploration mode (TurnNumber == 0): prevent repeated rapid triggers
                if (Application.isPlaying && Time.time - lastTriggerTime < explorationCooldownSeconds)
                    return false;
                if (!Application.isPlaying && lastTriggeredTurn == 0)
                    return false;
                lastTriggeredTurn = 0;
                lastTriggerTime = Time.time;
            }

            int newSpeed = Mathf.Max(0, tracker.SpeedPoints - speedPenalty);
            tracker.SetSpeedPoints(newSpeed);

            Debug.LogWarning($"[ToxicFlowerHazard] {warningTitle}: {warningMessage} (Speed -> {newSpeed})");

            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowLoreToast(warningTitle, warningMessage, 4.0f);
            }

            return true;
        }

        public void ResetHazardCooldown()
        {
            lastTriggeredTurn = int.MinValue;
            lastTriggerTime = -999f;
            playerCurrentlyInside = false;
        }
    }
}
