using UnityEngine;
using UnityEngine.SceneManagement;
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
        private static bool sceneLoadedSubscribed = false;

        private static GameObject activeManagersRoot = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnSceneLoaded()
        {
            EnsureManagers();
            EnsurePlayerComponents();

            if (!sceneLoadedSubscribed)
            {
                sceneLoadedSubscribed = true;
                SceneManager.sceneLoaded += OnUnitySceneLoaded;
            }
        }

        private static void OnUnitySceneLoaded(Scene scene, LoadSceneMode mode)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == "[System_Managers]" && activeManagersRoot != null && root != activeManagersRoot)
                {
                    Object.Destroy(root);
                }
            }

            EnsureManagers();
            MansionGraph.Instance?.ResetAndRegisterExistingRooms();
            ScenarioManager.Instance?.ResetScenarios();
            HauntSpawnManager.Instance?.ResetForNewRun();
            TurnManager.Instance?.ResetForNewRun();

            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.ResetInventory();
                if (InventoryManager.Instance.ItemCount == 0)
                {
                    GrantStartingRevolver(InventoryManager.Instance);
                }
            }

            EnsurePlayerComponents();
            GameManager.Instance?.ResetForNewRun();
            UIManager.Instance?.ResetForNewRun();
        }

        public static void EnsureManagers()
        {
            GameObject managersRoot = activeManagersRoot != null ? activeManagersRoot : GameObject.Find("[System_Managers]");
            if (managersRoot == null)
            {
                managersRoot = new GameObject("[System_Managers]");
            }
            activeManagersRoot = managersRoot;
            Object.DontDestroyOnLoad(managersRoot);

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
                GrantStartingRevolver(inv);
            }
            else if (InventoryManager.Instance.ItemCount == 0)
            {
                GrantStartingRevolver(InventoryManager.Instance);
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

        private static void GrantStartingRevolver(InventoryManager inv)
        {
            if (inv == null)
                return;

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
    }
}
