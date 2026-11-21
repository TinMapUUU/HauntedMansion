using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Enemy;

namespace HauntedMansion.Scenario
{
    public class HauntSpawnManager : MonoBehaviour
    {
        public static HauntSpawnManager Instance { get; private set; }

        [Header("Monster Prefabs")]
        [SerializeField] private GameObject ghostPrefab;
        [SerializeField] private GameObject minionPrefab;
        [SerializeField] private GameObject maniacPrefab;

        private MonsterStats spawnedBoss;
        private readonly List<MinionController> spawnedMinions = new List<MinionController>();

        // Origins belong to this run, not to the moving/dying enemy instances.
        private readonly List<InitialMonsterSpawn> initialSpawns = new List<InitialMonsterSpawn>();
        private ScenarioType initialScenario = ScenarioType.None;

        private sealed class InitialMonsterSpawn
        {
            public readonly GameObject prefab;
            public readonly RoomZone room;
            public readonly Vector3 position;
            public readonly Quaternion rotation;
            public readonly Vector3 scale;
            public readonly string name;
            public readonly MonsterType type;
            public readonly int might, speed, soulPower, health;
            public readonly bool immuneToGun;

            public InitialMonsterSpawn(MonsterStats monster, GameObject sourcePrefab)
            {
                prefab = sourcePrefab; room = monster.CurrentRoom;
                position = monster.transform.position; rotation = monster.transform.rotation;
                scale = monster.transform.localScale; name = monster.name; type = monster.Type;
                might = monster.Might; speed = monster.Speed; soulPower = monster.SoulPower;
                health = monster.Health; immuneToGun = monster.ImmuneToGun;
            }
        }
        public MonsterStats SpawnedBoss => spawnedBoss;
        public IReadOnlyList<MinionController> SpawnedMinions => spawnedMinions;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                ResolveEditorFallbackPrefabs();
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void ResolveEditorFallbackPrefabs()
        {
#if UNITY_EDITOR
            if (ghostPrefab == null)
                ghostPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemies/Ghost.prefab");
            if (minionPrefab == null)
                minionPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemies/Minion.prefab");
            if (maniacPrefab == null)
                maniacPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Enemies/Maniac.prefab");
#endif
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void ResetForNewRun()
        {
            spawnedBoss = null;
            spawnedMinions.Clear();
            initialSpawns.Clear();
            initialScenario = ScenarioType.None;
        }

        public void SpawnHaunt(ScenarioType scenario, RoomZone playerCurrentRoom)
        {
            // ScenarioManager calls this once when discovery starts a Haunt. Respawn uses the saved origins.
            if (initialSpawns.Count > 0)
            {
                Debug.LogWarning("[HauntSpawnManager] Initial Haunt spawn already recorded for this run.");
                return;
            }
            if (playerCurrentRoom == null)
            {
                Debug.LogWarning("[HauntSpawnManager] Cannot spawn a Haunt without a valid Player room.");
                return;
            }
            ResolveEditorFallbackPrefabs();
            spawnedMinions.Clear();

            switch (scenario)
            {
                case ScenarioType.Ghost:
                    SpawnGhostScenario(playerCurrentRoom);
                    break;

                case ScenarioType.Maniac:
                    SpawnManiacScenario(playerCurrentRoom);
                    break;

                default:
                    Debug.LogWarning($"[HauntSpawnManager] Unknown or None scenario type: {scenario}");
                    break;
            }
            if (spawnedBoss != null)
            {
                initialScenario = scenario;
                initialSpawns.Add(new InitialMonsterSpawn(spawnedBoss, scenario == ScenarioType.Ghost ? ghostPrefab : maniacPrefab));
                foreach (MinionController minion in spawnedMinions)
                    initialSpawns.Add(new InitialMonsterSpawn(minion.GetComponent<MonsterStats>(), minionPrefab));
            }
        }

        public bool CanRestoreInitialSpawn(ScenarioType scenario)
        {
            if (initialScenario != scenario || initialSpawns.Count == 0)
                return false;
            foreach (InitialMonsterSpawn origin in initialSpawns)
                if (origin.room == null) return false;
            return true;
        }

        public bool RestoreInitialSpawn(ScenarioType scenario)
        {
            // A missing/unloaded origin must never silently choose a different room.
            if (!CanRestoreInitialSpawn(scenario))
            {
                Debug.LogWarning("[HauntSpawnManager] No valid initial spawn snapshot for this Haunt.");
                return false;
            }

            foreach (MonsterStats oldMonster in FindObjectsByType<MonsterStats>(FindObjectsInactive.Include))
            {
                // Destroy is deferred; retire the old instance now so it cannot act this frame.
                oldMonster.gameObject.SetActive(false);
                Destroy(oldMonster.gameObject);
            }
            spawnedBoss = null;
            spawnedMinions.Clear();

            foreach (InitialMonsterSpawn origin in initialSpawns)
            {
                Color color = origin.type == MonsterType.Ghost ? Color.cyan :
                    origin.type == MonsterType.Maniac ? Color.red : new Color(0.6f, 0.8f, 1f, 0.7f);
                GameObject obj = origin.prefab != null
                    ? Instantiate(origin.prefab, origin.position, origin.rotation)
                    : CreateDefaultMonsterObject(origin.name, origin.position, color);
                obj.name = origin.name;
                MonsterStats stats = obj.GetComponent<MonsterStats>() ?? obj.AddComponent<MonsterStats>();
                if (origin.type == MonsterType.Minion)
                {
                    MinionController controller = obj.GetComponent<MinionController>() ?? obj.AddComponent<MinionController>();
                    spawnedMinions.Add(controller);
                }
                else
                {
                    if (obj.GetComponent<MonsterController>() == null) obj.AddComponent<MonsterController>();
                    spawnedBoss = stats;
                }
                // Recreate the initial configuration, not the enemy's health/Soul Power/Stun at death.
                stats.Configure(origin.type, origin.might, origin.speed, origin.soulPower, origin.immuneToGun, origin.health);
                stats.SetCurrentRoom(origin.room);
                obj.transform.SetPositionAndRotation(origin.position, origin.rotation);
                obj.transform.localScale = origin.scale;
                Debug.Log($"[HauntSpawnManager] Restored {origin.type} to initial spawn '{origin.room.roomName}' at {origin.position}.");
            }
            foreach (MinionController minion in spawnedMinions)
                minion.SetGhostReference(spawnedBoss);
            return true;
        }
        private void SpawnGhostScenario(RoomZone playerCurrentRoom)
        {
            // 1. Ghost spawns at furthest room via BFS graph
            RoomZone furthestRoom = playerCurrentRoom;
            if (MansionGraph.Instance != null && playerCurrentRoom != null)
            {
                furthestRoom = MansionGraph.Instance.GetFurthestRoom(playerCurrentRoom);
            }

            GameObject ghostObj = ghostPrefab != null
                ? Instantiate(ghostPrefab, furthestRoom.GetCenterPosition(), Quaternion.identity)
                : CreateDefaultMonsterObject("Ghost_Boss", furthestRoom.GetCenterPosition(), Color.cyan);

            MonsterStats ghostStats = ghostObj.GetComponent<MonsterStats>();
            if (ghostStats == null)
            {
                ghostStats = ghostObj.AddComponent<MonsterStats>();
            }
            ghostStats.Configure(MonsterType.Ghost, mightVal: 3, speedVal: 2, soulVal: 0, gunImmunity: false);
            ghostStats.SetCurrentRoom(furthestRoom);

            MonsterController ghostController = ghostObj.GetComponent<MonsterController>();
            if (ghostController == null)
            {
                ghostController = ghostObj.AddComponent<MonsterController>();
            }

            spawnedBoss = ghostStats;
            Debug.Log($"[HauntSpawnManager] GHOST SPAWNED at furthest room: '{furthestRoom.roomName}'.");

            // 2. Exactly 2 Minions spawn in Event rooms (or non-foyer rooms if < 2 Event rooms)
            List<RoomZone> validSpawnRooms = new List<RoomZone>();
            if (MansionGraph.Instance != null)
            {
                foreach (var r in MansionGraph.Instance.AllRooms)
                {
                    if (r.roomType == RoomType.Event && r != playerCurrentRoom)
                    {
                        validSpawnRooms.Add(r);
                    }
                }

                if (validSpawnRooms.Count < 2)
                {
                    foreach (var r in MansionGraph.Instance.AllRooms)
                    {
                        if (!r.IsSafeFoyerZone && r != playerCurrentRoom && !validSpawnRooms.Contains(r))
                        {
                            validSpawnRooms.Add(r);
                        }
                    }
                }
            }

            for (int i = 0; i < 2; i++)
            {
                RoomZone minionRoom = validSpawnRooms.Count > i ? validSpawnRooms[i] : furthestRoom;

                GameObject minionObj = minionPrefab != null
                    ? Instantiate(minionPrefab, minionRoom.GetCenterPosition(), Quaternion.identity)
                    : CreateDefaultMonsterObject($"Ghost_Minion_{i + 1}", minionRoom.GetCenterPosition(), new Color(0.6f, 0.8f, 1f, 0.7f));

                MonsterStats minionStats = minionObj.GetComponent<MonsterStats>();
                if (minionStats == null)
                {
                    minionStats = minionObj.AddComponent<MonsterStats>();
                }
                minionStats.Configure(MonsterType.Minion, mightVal: 1, speedVal: 1, soulVal: 0, gunImmunity: false);
                minionStats.SetCurrentRoom(minionRoom);

                MinionController minionCtrl = minionObj.GetComponent<MinionController>();
                if (minionCtrl == null)
                {
                    minionCtrl = minionObj.AddComponent<MinionController>();
                }
                minionCtrl.SetGhostReference(ghostStats);

                spawnedMinions.Add(minionCtrl);
                Debug.Log($"[HauntSpawnManager] MINION {i + 1} spawned at '{minionRoom.roomName}'.");
            }
        }

        private void SpawnManiacScenario(RoomZone playerCurrentRoom)
        {
            RoomZone furthestRoom = playerCurrentRoom;
            if (MansionGraph.Instance != null && playerCurrentRoom != null)
            {
                furthestRoom = MansionGraph.Instance.GetFurthestRoom(playerCurrentRoom);
            }

            GameObject maniacObj = maniacPrefab != null
                ? Instantiate(maniacPrefab, furthestRoom.GetCenterPosition(), Quaternion.identity)
                : CreateDefaultMonsterObject("Maniac_Boss", furthestRoom.GetCenterPosition(), Color.red);

            MonsterStats maniacStats = maniacObj.GetComponent<MonsterStats>();
            if (maniacStats == null)
            {
                maniacStats = maniacObj.AddComponent<MonsterStats>();
            }

            // Maniac stats: Might 4, Speed 2. Immune to standard gun.
            maniacStats.Configure(MonsterType.Maniac, mightVal: 4, speedVal: 2, soulVal: 0, gunImmunity: true);
            maniacStats.SetCurrentRoom(furthestRoom);

            MonsterController maniacCtrl = maniacObj.GetComponent<MonsterController>();
            if (maniacCtrl == null)
            {
                maniacCtrl = maniacObj.AddComponent<MonsterController>();
            }

            spawnedBoss = maniacStats;
            Debug.Log($"[HauntSpawnManager] MANIAC SPAWNED at '{furthestRoom.roomName}'. Might=4, Speed=2, Immune to Gun=TRUE.");
        }

        private GameObject CreateDefaultMonsterObject(string name, Vector2 position, Color color)
        {
            GameObject obj = new GameObject(name);
            obj.transform.position = position;

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = FindDefaultSquare();
            sr.color = color;
            sr.sortingOrder = 10;

            CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
            col.radius = 0.5f;
            col.isTrigger = true;

            return obj;
        }

        private Sprite FindDefaultSquare()
        {
            Texture2D tex = new Texture2D(16, 16);
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                    tex.SetPixel(x, y, Color.white);
            tex.filterMode = FilterMode.Point;
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        }
    }
}
