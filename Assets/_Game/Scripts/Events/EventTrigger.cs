using UnityEngine;
using HauntedMansion.Scenario;

namespace HauntedMansion.Events
{
    public class EventTrigger : MonoBehaviour
    {
        [SerializeField] private ScenarioType scenarioAffinity = ScenarioType.None;
        [SerializeField] private RoomZone parentZone;

        private bool triggered = false;

        public void Configure(ScenarioType affinity, RoomZone zone)
        {
            scenarioAffinity = affinity;
            if (zone != null)
            {
                parentZone = zone;
            }
        }

        private void Awake()
        {
            if (parentZone == null)
            {
                parentZone = GetComponentInParent<RoomZone>() ?? GetComponent<RoomZone>();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (triggered)
                return;

            if (other.GetComponent<PlayerRoomTracker>() != null)
            {
                TriggerEvent();
            }
        }

        public void TriggerEvent()
        {
            if (triggered)
                return;

            triggered = true;
            Debug.Log($"[EventTrigger] Event Room Triggered: '{parentZone?.roomName}' (Affinity: {scenarioAffinity})");

            if (ScenarioManager.Instance != null && parentZone != null)
            {
                ScenarioManager.Instance.RegisterEventRoomDiscovery(parentZone, scenarioAffinity);
            }
        }
    }
}
