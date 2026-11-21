using UnityEngine;
using UnityEngine.InputSystem;
using HauntedMansion.Combat;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.Scenario;

namespace HauntedMansion.Enemy
{
    /// <summary>
    /// Interactive Workspace Test Controller for Member B (Week 3 - Ghost & Minions Combat).
    /// Provides OnGUI buttons and keyboard shortcuts for rapid playtesting.
    /// </summary>
    public class MemberBWeek3Tester : MonoBehaviour
    {
        [Header("Testing Overlay Settings")]
        [SerializeField] private bool showGuiButtons = true;

        private void Update()
        {
            if (Keyboard.current == null) return;

            // [G] Spawn Ghost & 2 Minions immediately
            if (Keyboard.current.gKey.wasPressedThisFrame)
            {
                SpawnGhostAndMinions();
            }

            // [R] Give Player Revolver + Ammo
            if (Keyboard.current.rKey.wasPressedThisFrame)
            {
                GiveRevolver();
            }

            // [1] Set 1 item (Minions chase Player)
            if (Keyboard.current.digit1Key.wasPressedThisFrame)
            {
                SetPlayerItems(1);
            }

            // [2] Set 2 items (Minions flee to Ghost)
            if (Keyboard.current.digit2Key.wasPressedThisFrame)
            {
                SetPlayerItems(2);
            }

            // [5] Add Soul Power to Ghost
            if (Keyboard.current.digit5Key.wasPressedThisFrame)
            {
                AddGhostSoulPower();
            }
        }

        public void SpawnGhostAndMinions()
        {
            PlayerRoomTracker tracker = FindAnyObjectByType<PlayerRoomTracker>();
            RoomZone currentRoom = tracker != null ? tracker.CurrentRoom : null;

            if (HauntSpawnManager.Instance != null)
            {
                if (GameManager.Instance != null)
                {
                    GameManager.Instance.SetGamePhase(GamePhase.Haunt);
                }
                HauntSpawnManager.Instance.SpawnHaunt(ScenarioType.Ghost, currentRoom);
                Debug.Log("[MemberB Tester] Ghost & 2 Minions spawned for Week 3 testing!");
            }
            else
            {
                Debug.LogWarning("[MemberB Tester] HauntSpawnManager instance not found in scene!");
            }
        }

        public void GiveRevolver()
        {
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.AddItem(new ItemData
                {
                    itemId = "member_b_gun",
                    itemName = "Revolver",
                    itemType = ItemType.Gun,
                    ammo = 5,
                    bonusDice = 2
                });
                Debug.Log("[MemberB Tester] Gave Player Revolver with 5 ammo!");
            }
        }

        public void SetPlayerItems(int count)
        {
            if (InventoryManager.Instance == null) return;

            InventoryManager.Instance.ResetInventory();
            for (int i = 0; i < count; i++)
            {
                InventoryManager.Instance.AddItem(new ItemData
                {
                    itemId = $"item_{i + 1}",
                    itemName = i == 0 ? "Leather Boots" : "Body Armor",
                    itemType = i == 0 ? ItemType.Shoes : ItemType.Armor,
                    speedBonus = i == 0 ? 1 : 0,
                    damageReduction = i == 1 ? 1 : 0
                });
            }
            Debug.Log($"[MemberB Tester] Set Player items to {count}. Minion AI target: {(count <= 1 ? "CHASE PLAYER" : "FLEE TO GHOST")}.");
        }

        public void AddGhostSoulPower()
        {
            MonsterStats[] monsters = FindObjectsByType<MonsterStats>();
            foreach (var m in monsters)
            {
                if (m.Type == MonsterType.Ghost && m.Health > 0)
                {
                    m.AddSoulPower(1);
                    Debug.Log($"[MemberB Tester] Added +1 Soul Power to Ghost! Current: {m.SoulPower}/5");
                    return;
                }
            }
            Debug.LogWarning("[MemberB Tester] No active Ghost found! Press [G] to spawn Ghost first.");
        }

        private void OnGUI()
        {
            if (!showGuiButtons) return;

            GUILayout.BeginArea(new Rect(10, 80, 260, 240), GUI.skin.box);
            GUILayout.Label("<b>⚔️ TESTER TUẦN 3 (MEMBER B)</b>");

            if (GUILayout.Button("[G] Spawn Ghost + 2 Minions"))
            {
                SpawnGhostAndMinions();
            }

            if (GUILayout.Button("[R] Nhận Súng Revolver (5 đạn)"))
            {
                GiveRevolver();
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("[1] Set 1 Đồ (Minion Săn)"))
            {
                SetPlayerItems(1);
            }
            if (GUILayout.Button("[2] Set 2 Đồ (Minion Tế)"))
            {
                SetPlayerItems(2);
            }
            GUILayout.EndHorizontal();

            if (GUILayout.Button("[5] +1 Soul Power (5 = Thua)"))
            {
                AddGhostSoulPower();
            }

            MonsterStats ghost = null;
            MonsterStats[] monsters = FindObjectsByType<MonsterStats>();
            int minionCount = 0;
            foreach (var m in monsters)
            {
                if (m.Type == MonsterType.Ghost && m.Health > 0) ghost = m;
                if (m.Type == MonsterType.Minion && m.Health > 0) minionCount++;
            }

            GUILayout.Space(5);
            if (ghost != null)
            {
                GUILayout.Label($"Ghost: HP {ghost.Health}/6 | Soul: {ghost.SoulPower}/5");
            }
            else
            {
                GUILayout.Label("Ghost: Chưa spawn (Bấm [G])");
            }
            GUILayout.Label($"Minions sống trên map: {minionCount}/2");

            GUILayout.EndArea();
        }
    }
}
