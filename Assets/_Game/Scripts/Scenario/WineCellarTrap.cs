using UnityEngine;
using UnityEngine.InputSystem;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;

namespace HauntedMansion.Scenario
{
    public class WineCellarTrap : MonoBehaviour
    {
        [SerializeField] private RoomZone wineCellarRoom;
        [SerializeField] private string trapSuccessMessage = "The massive iron chandelier crashes down, crushing the Maniac!";

        private bool trapTriggered = false;

        public void Configure(RoomZone room)
        {
            wineCellarRoom = room;
        }

        private void Awake()
        {
            if (wineCellarRoom == null)
            {
                wineCellarRoom = GetComponentInParent<RoomZone>() ?? GetComponent<RoomZone>();
            }
        }

        private void Update()
        {
            if (trapTriggered)
                return;

            if (Keyboard.current == null || !Keyboard.current.eKey.wasPressedThisFrame)
                return;

            CheckAndTriggerTrap();
        }

        public bool CheckAndTriggerTrap(PlayerRoomTracker player = null, MonsterStats targetManiac = null)
        {
            if (trapTriggered)
                return false;

            if (wineCellarRoom == null)
            {
                wineCellarRoom = GetComponentInParent<RoomZone>() ?? GetComponent<RoomZone>();
            }

            if (player == null)
            {
                player = FindAnyObjectByType<PlayerRoomTracker>();
            }

            if (player == null || player.CurrentRoom == null)
                return false;

            // Player must be in Wine Cellar
            bool inWineCellar = player.CurrentRoom == wineCellarRoom ||
                               (!string.IsNullOrEmpty(player.CurrentRoom.roomName) && player.CurrentRoom.roomName.ToLowerInvariant().Contains("wine"));

            if (!inWineCellar)
                return false;

            // Find Maniac in the same room
            MonsterStats maniac = targetManiac;
            if (maniac == null)
            {
                MonsterStats[] monsters = FindObjectsByType<MonsterStats>();
                foreach (var m in monsters)
                {
                    if (m.Type == MonsterType.Maniac && m.Health > 0 && m.CurrentRoom == player.CurrentRoom)
                    {
                        maniac = m;
                        break;
                    }
                }
            }

            if (maniac == null)
            {
                return false;
            }

            // Check requirements: Might >= 2 OR has gun (to cut or shoot the rope)
            PlayerStats playerStats = player.GetComponent<PlayerStats>();
            bool hasMight = playerStats != null && playerStats.Might >= 2;
            bool hasGun = InventoryManager.Instance != null && InventoryManager.Instance.HasGun;

            if (!hasMight && !hasGun)
            {
                Debug.LogWarning("[WineCellarTrap] You lack the strength (Might < 2) and have no gun to sever the heavy chandelier cable!");
                return false;
            }

            // Trigger Chandelier Trap!
            trapTriggered = true;
            Debug.LogWarning($"[WineCellarTrap] CHANDELIER DROPPED! {trapSuccessMessage}");

            // Maniac is crushed
            maniac.TakeDamage(999);

            // Victory!
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TriggerVictory(trapSuccessMessage);
            }

            return true;
        }
    }
}
