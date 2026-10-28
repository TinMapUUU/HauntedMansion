using UnityEngine;
using HauntedMansion.Combat;
using HauntedMansion.Enemy;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

namespace HauntedMansion.Core
{
    /// <summary>
    /// Automatic zero-config bootstrap that guarantees all singletons and player components
    /// are initialized and wired as soon as any scene is loaded in Editor or Build.
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnSceneLoaded()
        {
            EnsureManagers();
            EnsurePlayerComponents();
        }

        public static void EnsureManagers()
        {
            GameObject managersRoot = GameObject.Find("[System_Managers]");
            if (managersRoot == null)
            {
                managersRoot = new GameObject("[System_Managers]");
                Object.DontDestroyOnLoad(managersRoot);
            }

            if (MansionGraph.Instance == null)
            {
                GameObject obj = new GameObject("MansionGraph");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<MansionGraph>();
            }

            if (GameManager.Instance == null)
            {
                GameObject obj = new GameObject("GameManager");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<GameManager>();
            }

            if (TurnManager.Instance == null)
            {
                GameObject obj = new GameObject("TurnManager");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<TurnManager>();
            }

            if (ScenarioManager.Instance == null)
            {
                GameObject obj = new GameObject("ScenarioManager");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<ScenarioManager>();
            }

            if (HauntSpawnManager.Instance == null)
            {
                GameObject obj = new GameObject("HauntSpawnManager");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<HauntSpawnManager>();
            }

            if (DiceCombatSystem.Instance == null)
            {
                GameObject obj = new GameObject("DiceCombatSystem");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<DiceCombatSystem>();
            }

            if (InventoryManager.Instance == null)
            {
                GameObject obj = new GameObject("InventoryManager");
                obj.transform.SetParent(managersRoot.transform);
                InventoryManager inv = obj.AddComponent<InventoryManager>();

                // Provide starting investigator equipment
                ItemData startingGun = new ItemData
                {
                    itemId = "starting_revolver",
                    itemName = "Old Revolver",
                    itemType = ItemType.Gun,
                    ammo = 4,
                    bonusDice = 1,
                    description = "A reliable snub-nosed revolver. Consumes 1 ammo per duel."
                };
                inv.AddItem(startingGun);
            }

            if (UIManager.Instance == null)
            {
                GameObject obj = new GameObject("UIManager");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<UIManager>();
            }

            Debug.Log("[GameBootstrap] All Haunted Mansion core systems and runtime HUD bootstrapped successfully.");
        }

        public static void EnsurePlayerComponents()
        {
            PlayerRoomTracker tracker = Object.FindAnyObjectByType<PlayerRoomTracker>();
            if (tracker == null)
                return;

            GameObject playerObj = tracker.gameObject;

            if (playerObj.GetComponent<PlayerStats>() == null)
            {
                playerObj.AddComponent<PlayerStats>();
                Debug.Log("[GameBootstrap] Added PlayerStats to Player GameObject.");
            }

            if (playerObj.GetComponent<PlayerGunCombat>() == null)
            {
                playerObj.AddComponent<PlayerGunCombat>();
                Debug.Log("[GameBootstrap] Added PlayerGunCombat to Player GameObject.");
            }
        }
    }
}
