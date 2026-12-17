using UnityEngine;
using UnityEngine.SceneManagement;
using HauntedMansion.Combat;
using HauntedMansion.Enemy;
using HauntedMansion.Events;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.Scenario;
using HauntedMansion.UI;

namespace HauntedMansion.Core
{
    /// <summary>
    /// Initializes the managers and Player for each single-scene game load.
    /// </summary>
    public static class GameBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void InitializeGame()
        {
            // Bootstrap the first scene directly and listen for subsequent single-scene loads.
            // Re-register safely when entering Play Mode with domain reload disabled.
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            InitializeScene();
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single)
                InitializeScene();
        }

        private static void InitializeScene()
        {
            ModalInputLock.ReleaseAll();
            HauntedMansion.Audio.AudioManager.EnsureInstance();
            if (!IsGameplayScene(SceneManager.GetActiveScene()))
                return;

            EnsureManagers();
            EnsurePlayerComponents();
        }

        public static bool IsGameplayScene(Scene scene)
        {
            if (scene.IsValid() &&
                string.Equals(scene.name, GameManager.MainMenuSceneName, System.StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (Object.FindAnyObjectByType<MainMenuController>() != null)
            {
                return false;
            }

            return true;
        }

        public static void EnsureManagers()
        {
            GameObject managersRoot = GameObject.Find("[System_Managers]");
            if (managersRoot == null)
            {
                // The scene owns the whole run, including state, subscriptions and turn coroutines.
                managersRoot = new GameObject("[System_Managers]");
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
                GrantStartingRevolver(inv);
            }
            else if (InventoryManager.Instance.ItemCount == 0)
            {
                GrantStartingRevolver(InventoryManager.Instance);
            }

            if (RoomEventManager.Instance == null)
            {
                GameObject obj = new GameObject("RoomEventManager");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<RoomEventManager>();
            }

            if (RandomMansionEventManager.Instance == null)
            {
                GameObject obj = new GameObject("RandomMansionEventManager");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<RandomMansionEventManager>();
            }

            if (QuestJournalManager.Instance == null)
            {
                GameObject obj = new GameObject("QuestJournalManager");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<QuestJournalManager>();
            }

            if (UIManager.Instance == null)
            {
                GameObject obj = new GameObject("UIManager");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<UIManager>();
            }

            if (HauntedMansion.Effects.MansionLightingManager.Instance == null)
            {
                GameObject obj = new GameObject("MansionLightingManager");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<HauntedMansion.Effects.MansionLightingManager>();
            }

            if (HauntedMansion.Audio.GameAudioDirector.Instance == null)
            {
                GameObject obj = new GameObject("GameAudioDirector");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<HauntedMansion.Audio.GameAudioDirector>();
            }

            if (HauntedMansion.Effects.CombatFeedbackController.Instance == null)
            {
                GameObject obj = new GameObject("CombatFeedbackController");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<HauntedMansion.Effects.CombatFeedbackController>();
            }

            if (HauntedMansion.Effects.GameFeedbackDirector.Instance == null)
            {
                GameObject obj = new GameObject("GameFeedbackDirector");
                obj.transform.SetParent(managersRoot.transform);
                obj.AddComponent<HauntedMansion.Effects.GameFeedbackDirector>();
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
                description = "Súng lục cổ đạn VÔ HẠN. Cộng +1 viên xúc xắc khi giao tranh và cho phép bắn tầm xa 1–2 phòng (hồi chiêu 1 lượt)."
            };
            inv.AddItem(startingGun);
        }
    }
}
