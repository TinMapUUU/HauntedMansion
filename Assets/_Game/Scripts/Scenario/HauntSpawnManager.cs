using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Enemy;

namespace HauntedMansion.Scenario
{
    public class HauntSpawnManager : MonoBehaviour
    {
        public static HauntSpawnManager Instance { get; private set; }

        public const int MaxActiveMinions = 2; // Member B: Hard Cap at 2 active minions simultaneously

        public static void SetInstance(HauntSpawnManager instance)
        {
            Instance = instance;
        }

        [Header("Monster Prefabs")]
        [SerializeField] private GameObject ghostPrefab;
        [SerializeField] private GameObject minionPrefab;
        [SerializeField] private GameObject maniacPrefab;

        private MonsterStats spawnedBoss;
        private readonly List<MinionController> spawnedMinions = new List<MinionController>();

        public MonsterStats SpawnedBoss => spawnedBoss;
        public IReadOnlyList<MinionController> SpawnedMinions => spawnedMinions;

        public void CleanUpMinionsList()
        {
            spawnedMinions.RemoveAll(m => m == null || m.gameObject == null || (m.Stats != null && m.Stats.Health <= 0));
        }

        public int ActiveMinionCount
        {
            get
            {
                CleanUpMinionsList();
                MinionController[] sceneMinions = Object.FindObjectsByType<MinionController>(FindObjectsInactive.Exclude);
                foreach (var m in sceneMinions)
                {
                    if (m == null || m.gameObject == null) continue;
#if UNITY_EDITOR
                    if (UnityEditor.EditorUtility.IsPersistent(m.gameObject)) continue;
#endif
                    if (m.gameObject.scene.IsValid() && (m.Stats == null || m.Stats.Health > 0))
                    {
                        if (!spawnedMinions.Contains(m))
                        {
                            spawnedMinions.Add(m);
                        }
                    }
                }
                CleanUpMinionsList();
                return spawnedMinions.Count;
            }
        }

        public bool CanSpawnMinion => ActiveMinionCount < MaxActiveMinions;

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

        public void ClearSpawnedMonsters()
        {
            if (spawnedBoss != null && spawnedBoss.gameObject != null)
            {
                if (Application.isPlaying)
                    Destroy(spawnedBoss.gameObject);
                else
                    DestroyImmediate(spawnedBoss.gameObject);
                spawnedBoss = null;
            }

            for (int i = spawnedMinions.Count - 1; i >= 0; i--)
            {
                if (spawnedMinions[i] != null && spawnedMinions[i].gameObject != null)
                {
                    if (Application.isPlaying)
                        Destroy(spawnedMinions[i].gameObject);
                    else
                        DestroyImmediate(spawnedMinions[i].gameObject);
                }
            }
            spawnedMinions.Clear();
        }

        public void ResetForNewRun()
        {
            ClearSpawnedMonsters();
        }

        public void SpawnHaunt(ScenarioType scenario, RoomZone playerCurrentRoom) // Hàm sinh Boss và tay sai tương ứng với kịch bản Haunt vừa kích hoạt
        {
            ResolveEditorFallbackPrefabs(); // Tự động nạp prefab dự phòng nếu các trường kéo thả trong Inspector bị thiếu
            ClearSpawnedMonsters(); // Xóa sạch các quái vật cũ còn sót lại trước khi sinh Boss mới

            switch (scenario) // Rẽ nhánh lựa chọn đội hình sinh quái theo loại kịch bản đã kích hoạt
            {
                case ScenarioType.Ghost: // Trường hợp kích hoạt kịch bản Ma Ám (Ghost) trên bản đồ dinh thự
                    SpawnGhostScenario(playerCurrentRoom); // Sinh thực thể Ghost và thiết lập mục tiêu phá đèn hoặc săn người chơi
                    break; // Kết thúc nhánh sinh quái của kịch bản Ghost

                case ScenarioType.Maniac: // Trường hợp kích hoạt kịch bản Kẻ Sát Nhân (Maniac) điên cuồng
                    SpawnManiacScenario(playerCurrentRoom); // Sinh Boss Maniac cùng các Tay Sai tại những phòng phù hợp cách xa người chơi
                    break; // Kết thúc nhánh sinh quái của kịch bản Maniac

                default:
                    Debug.LogWarning($"[HauntSpawnManager] Unknown or None scenario type: {scenario}");
                    break;
            }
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
            ghostStats.Configure(MonsterType.Ghost, mightVal: GhostController.DefaultMight, speedVal: GhostController.DefaultSpeed, soulVal: GhostController.DefaultSoulPower, gunImmunity: false);
            ghostStats.SetCurrentRoom(furthestRoom);

            GhostController ghostController = ghostObj.GetComponent<GhostController>();
            if (ghostController == null)
            {
                ghostController = ghostObj.AddComponent<GhostController>();
            }

            spawnedBoss = ghostStats;
            Debug.Log($"[HauntSpawnManager] GHOST SPAWNED at furthest room: '{furthestRoom.roomName}'.");

            // 2. Up to 2 Minions spawn in Event rooms respecting Hard Cap (MaxActiveMinions = 2)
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

                if (validSpawnRooms.Count < MaxActiveMinions)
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

            int minionsToSpawn = Mathf.Max(0, MaxActiveMinions - ActiveMinionCount);
            for (int i = 0; i < minionsToSpawn; i++)
            {
                RoomZone minionRoom = validSpawnRooms.Count > i ? validSpawnRooms[i] : furthestRoom;
                SpawnMinion(minionRoom, ghostStats);
            }
        }

        /// <summary>
        /// Member B: Spawns a single Minion respecting the 2-minion hard cap.
        /// Returns the spawned MinionController, or null if the hard cap is reached or room is null.
        /// </summary>
        public MinionController SpawnMinion(RoomZone minionRoom, MonsterStats ghostRef = null)
        {
            ResolveEditorFallbackPrefabs();

            if (ActiveMinionCount >= MaxActiveMinions)
            {
                Debug.LogWarning($"[HauntSpawnManager] HARD CAP REACHED! Cannot spawn minion (Active: {ActiveMinionCount}/{MaxActiveMinions}). Spawn rejected.");
                return null;
            }

            if (minionRoom == null)
            {
                Debug.LogWarning("[HauntSpawnManager] Cannot spawn minion: minionRoom is null.");
                return null;
            }

            int minionIndex = ActiveMinionCount + 1;
            GameObject minionObj = minionPrefab != null
                ? Instantiate(minionPrefab, minionRoom.GetCenterPosition(), Quaternion.identity)
                : CreateDefaultMonsterObject($"Ghost_Minion_{minionIndex}", minionRoom.GetCenterPosition(), new Color(0.6f, 0.8f, 1f, 0.7f));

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

            MonsterStats targetGhost = ghostRef != null ? ghostRef : (spawnedBoss != null && spawnedBoss.Type == MonsterType.Ghost ? spawnedBoss : null);
            if (targetGhost != null)
            {
                minionCtrl.SetGhostReference(targetGhost);
            }

            CleanUpMinionsList();
            if (!spawnedMinions.Contains(minionCtrl))
            {
                spawnedMinions.Add(minionCtrl);
            }

            Debug.Log($"[HauntSpawnManager] MINION {minionIndex} spawned at '{minionRoom.roomName}'. Active: {ActiveMinionCount}/{MaxActiveMinions}.");
            if (Application.isPlaying)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Minion_Spawn);
            return minionCtrl;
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

            // Maniac stats: Might 5, Speed 2 (moves 3 dice, min 1). Immune to standard gun.
            maniacStats.Configure(MonsterType.Maniac, mightVal: 5, speedVal: 2, soulVal: 0, gunImmunity: true);
            maniacStats.SetCurrentRoom(furthestRoom);

            MonsterController maniacCtrl = maniacObj.GetComponent<MonsterController>();
            if (maniacCtrl == null)
            {
                maniacCtrl = maniacObj.AddComponent<MonsterController>();
            }

            spawnedBoss = maniacStats;
            Debug.Log($"[HauntSpawnManager] MANIAC SPAWNED at '{furthestRoom.roomName}'. Might=5, Speed=2 (3 move dice), Immune to Gun=TRUE.");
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
