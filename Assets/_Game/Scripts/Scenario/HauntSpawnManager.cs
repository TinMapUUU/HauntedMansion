using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Enemy;

namespace HauntedMansion.Scenario
{
    // Lớp quản lý việc sinh Boss (Ghost/Maniac) và tay sai (Minion) khi kích hoạt kịch bản Haunt
    public class HauntSpawnManager : MonoBehaviour
    {
        // Thể hiện Singleton toàn cục của trình quản lý sinh quái Haunt
        public static HauntSpawnManager Instance { get; private set; }

        public const int MaxActiveMinions = 2; // Giới hạn cứng tối đa 2 tay sai tồn tại cùng lúc trên bản đồ

        // Gán trực tiếp thể hiện Singleton (dùng cho khởi tạo chủ động hoặc kiểm thử)
        public static void SetInstance(HauntSpawnManager instance)
        {
            Instance = instance;
        }

        [Header("Monster Prefabs")]
        // Prefab Boss Ma Ám (Ghost)
        [SerializeField] private GameObject ghostPrefab;
        // Prefab quái tay sai (Minion) của Ghost
        [SerializeField] private GameObject minionPrefab;
        // Prefab Boss Kẻ Sát Nhân (Maniac)
        [SerializeField] private GameObject maniacPrefab;

        private MonsterStats spawnedBoss; // Tham chiếu tới Boss hiện đang tồn tại trên bản đồ
        private readonly List<MinionController> spawnedMinions = new List<MinionController>(); // Danh sách tay sai đang được theo dõi

        public MonsterStats SpawnedBoss => spawnedBoss; // Thuộc tính chỉ đọc trả về Boss hiện tại
        public IReadOnlyList<MinionController> SpawnedMinions => spawnedMinions; // Danh sách chỉ đọc các tay sai đã sinh

        // Loại bỏ các tham chiếu tay sai đã bị hủy hoặc hết máu khỏi danh sách theo dõi
        public void CleanUpMinionsList()
        {
            spawnedMinions.RemoveAll(m => m == null || m.gameObject == null || (m.Stats != null && m.Stats.Health <= 0));
        }

        // Đếm số lượng tay sai đang còn sống trên scene (đồng bộ cả các tay sai có sẵn ngoài danh sách)
        public int ActiveMinionCount
        {
            get
            {
                // Dọn các phần tử chết hoặc null trước khi quét scene
                CleanUpMinionsList();
                // Tìm toàn bộ MinionController đang active trong scene hiện tại
                MinionController[] sceneMinions = Object.FindObjectsByType<MinionController>(FindObjectsInactive.Exclude);
                foreach (var m in sceneMinions)
                {
                    if (m == null || m.gameObject == null) continue;
#if UNITY_EDITOR
                    // Trong Editor, bỏ qua prefab asset lưu trên ổ đĩa để tránh đếm nhầm
                    if (UnityEditor.EditorUtility.IsPersistent(m.gameObject)) continue;
#endif
                    // Chỉ ghi nhận tay sai thuộc scene hợp lệ và vẫn còn sống
                    if (m.gameObject.scene.IsValid() && (m.Stats == null || m.Stats.Health > 0))
                    {
                        if (!spawnedMinions.Contains(m))
                        {
                            spawnedMinions.Add(m);
                        }
                    }
                }
                // Dọn lại danh sách lần cuối rồi trả về tổng số lượng tay sai đang sống
                CleanUpMinionsList();
                return spawnedMinions.Count;
            }
        }

        // Kiểm tra xem hiện tại còn chỗ trống dưới mức giới hạn cứng để sinh thêm tay sai không
        public bool CanSpawnMinion => ActiveMinionCount < MaxActiveMinions;

        // Thiết lập Singleton khi object khởi tạo và nạp trước prefab dự phòng trong Editor
        private void Awake()
        {
            // Giữ object này nếu chưa có Singleton, ngược lại phá hủy bản sao trùng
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

        // Tự động nạp prefab quái từ AssetDatabase nếu chạy trong Unity Editor mà chưa kéo thả sẵn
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

        // Xóa tham chiếu Singleton nếu chính object này bị hủy
        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // Xóa toàn bộ Boss và tay sai đã sinh ra khỏi bản đồ
        public void ClearSpawnedMonsters()
        {
            // Hủy GameObject Boss nếu còn tồn tại (phân biệt Destroy và DestroyImmediate theo chế độ chạy)
            if (spawnedBoss != null && spawnedBoss.gameObject != null)
            {
                if (Application.isPlaying)
                    Destroy(spawnedBoss.gameObject);
                else
                    DestroyImmediate(spawnedBoss.gameObject);
                spawnedBoss = null;
            }

            // Duyệt ngược danh sách tay sai và hủy từng GameObject còn sống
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
            // Xóa sạch danh sách theo dõi tay sai sau khi hủy xong
            spawnedMinions.Clear();
        }

        // Đặt lại trạng thái trình sinh quái khi bắt đầu một ván chơi mới
        public void ResetForNewRun()
        {
            // Dọn hết toàn bộ quái cũ của ván trước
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

                default: // Trường hợp loại kịch bản không xác định hoặc bằng None
                    Debug.LogWarning($"[HauntSpawnManager] Unknown or None scenario type: {scenario}"); // Ghi cảnh báo để dễ kiểm tra lỗi cấu hình
                    break;
            }
        }

        // Sinh Boss Ghost ở phòng xa người chơi nhất theo đồ thị BFS kèm tối đa 2 tay sai ở phòng Event
        private void SpawnGhostScenario(RoomZone playerCurrentRoom)
        {
            // 1. Tìm phòng xa nhất tính từ vị trí người chơi bằng duyệt BFS trên MansionGraph
            RoomZone furthestRoom = playerCurrentRoom;
            if (MansionGraph.Instance != null && playerCurrentRoom != null)
            {
                furthestRoom = MansionGraph.Instance.GetFurthestRoom(playerCurrentRoom);
            }

            // Tạo Boss Ghost từ prefab, hoặc sinh đối tượng hình vuông tạm màu xanh ngọc nếu thiếu prefab
            GameObject ghostObj = ghostPrefab != null
                ? Instantiate(ghostPrefab, furthestRoom.GetCenterPosition(), Quaternion.identity)
                : CreateDefaultMonsterObject("Ghost_Boss", furthestRoom.GetCenterPosition(), Color.cyan);

            // Lấy hoặc gắn MonsterStats rồi thiết lập chỉ số mặc định của Ghost và phòng xuất phát
            MonsterStats ghostStats = ghostObj.GetComponent<MonsterStats>();
            if (ghostStats == null)
            {
                ghostStats = ghostObj.AddComponent<MonsterStats>();
            }
            ghostStats.Configure(MonsterType.Ghost, mightVal: GhostController.DefaultMight, speedVal: GhostController.DefaultSpeed, soulVal: GhostController.DefaultSoulPower, gunImmunity: false);
            ghostStats.SetCurrentRoom(furthestRoom);

            // Đảm bảo object Boss luôn có component GhostController điều khiển AI
            GhostController ghostController = ghostObj.GetComponent<GhostController>();
            if (ghostController == null)
            {
                ghostController = ghostObj.AddComponent<GhostController>();
            }

            // Ghi nhận Boss hiện tại và in log phòng vừa spawn
            spawnedBoss = ghostStats;
            Debug.Log($"[HauntSpawnManager] GHOST SPAWNED at furthest room: '{furthestRoom.roomName}'.");

            // 2. Chọn tối đa 2 phòng hợp lệ (ưu tiên phòng Event) để sinh tay sai trong giới hạn MaxActiveMinions
            List<RoomZone> validSpawnRooms = new List<RoomZone>();
            if (MansionGraph.Instance != null)
            {
                // Lượt 1: ưu tiên các phòng loại Event khác với phòng người chơi đang đứng
                foreach (var r in MansionGraph.Instance.AllRooms)
                {
                    if (r.roomType == RoomType.Event && r != playerCurrentRoom)
                    {
                        validSpawnRooms.Add(r);
                    }
                }

                // Lượt 2: nếu chưa đủ số phòng Event thì lấy thêm phòng không phải khu vực an toàn Foyer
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

            // Tính số tay sai còn được phép sinh thêm và lần lượt gọi SpawnMinion
            int minionsToSpawn = Mathf.Max(0, MaxActiveMinions - ActiveMinionCount);
            for (int i = 0; i < minionsToSpawn; i++)
            {
                // Nếu danh sách phòng hợp lệ ít hơn chỉ số i thì sinh tạm cùng phòng với Ghost
                RoomZone minionRoom = validSpawnRooms.Count > i ? validSpawnRooms[i] : furthestRoom;
                SpawnMinion(minionRoom, ghostStats);
            }
        }

        // Sinh một tay sai (Minion) duy nhất nhưng vẫn tuân thủ nghiêm ngặt giới hạn tối đa 2 tay sai.
        // Trả về MinionController vừa tạo, hoặc null nếu đã chạm giới hạn hoặc phòng bị null.
        public MinionController SpawnMinion(RoomZone minionRoom, MonsterStats ghostRef = null)
        {
            // Đảm bảo prefab dự phòng đã được nạp khi gọi trong Editor
            ResolveEditorFallbackPrefabs();

            // Từ chối sinh thêm nếu số lượng tay sai đang hoạt động đã đạt trần MaxActiveMinions
            if (ActiveMinionCount >= MaxActiveMinions)
            {
                Debug.LogWarning($"[HauntSpawnManager] HARD CAP REACHED! Cannot spawn minion (Active: {ActiveMinionCount}/{MaxActiveMinions}). Spawn rejected.");
                return null;
            }

            // Kiểm tra phòng đích hợp lệ trước khi tạo đối tượng tay sai
            if (minionRoom == null)
            {
                Debug.LogWarning("[HauntSpawnManager] Cannot spawn minion: minionRoom is null.");
                return null;
            }

            // Đánh số thứ tự tay sai mới và khởi tạo từ prefab hoặc object tạm
            int minionIndex = ActiveMinionCount + 1;
            GameObject minionObj = minionPrefab != null
                ? Instantiate(minionPrefab, minionRoom.GetCenterPosition(), Quaternion.identity)
                : CreateDefaultMonsterObject($"Ghost_Minion_{minionIndex}", minionRoom.GetCenterPosition(), new Color(0.6f, 0.8f, 1f, 0.7f));

            // Lấy hoặc gắn MonsterStats và đặt chỉ số chuẩn cho Minion (Might=1, Speed=1, không miễn nhiễm đạn)
            MonsterStats minionStats = minionObj.GetComponent<MonsterStats>();
            if (minionStats == null)
            {
                minionStats = minionObj.AddComponent<MonsterStats>();
            }
            minionStats.Configure(MonsterType.Minion, mightVal: 1, speedVal: 1, soulVal: 0, gunImmunity: false);
            minionStats.SetCurrentRoom(minionRoom);

            // Lấy hoặc gắn MinionController điều khiển hành vi tay sai
            MinionController minionCtrl = minionObj.GetComponent<MinionController>();
            if (minionCtrl == null)
            {
                minionCtrl = minionObj.AddComponent<MinionController>();
            }

            // Liên kết tay sai với Boss Ghost được truyền vào hoặc Boss Ghost đang hoạt động trong scene
            MonsterStats targetGhost = ghostRef != null ? ghostRef : (spawnedBoss != null && spawnedBoss.Type == MonsterType.Ghost ? spawnedBoss : null);
            if (targetGhost != null)
            {
                minionCtrl.SetGhostReference(targetGhost);
            }

            // Dọn danh sách và ghi nhận tay sai mới vào danh sách quản lý
            CleanUpMinionsList();
            if (!spawnedMinions.Contains(minionCtrl))
            {
                spawnedMinions.Add(minionCtrl);
            }

            // Ghi log thông tin sinh và phát âm thanh triệu hồi tay sai khi đang chạy game
            Debug.Log($"[HauntSpawnManager] MINION {minionIndex} spawned at '{minionRoom.roomName}'. Active: {ActiveMinionCount}/{MaxActiveMinions}.");
            if (Application.isPlaying)
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Minion_Spawn);
            return minionCtrl;
        }

        // Sinh Boss Maniac tại phòng xa người chơi nhất với chỉ số mạnh và khả năng miễn nhiễm đạn
        private void SpawnManiacScenario(RoomZone playerCurrentRoom)
        {
            // Mặc định dùng phòng người chơi nếu đồ thị chưa sẵn sàng, ngược lại chọn phòng xa nhất
            RoomZone furthestRoom = playerCurrentRoom;
            if (MansionGraph.Instance != null && playerCurrentRoom != null)
            {
                furthestRoom = MansionGraph.Instance.GetFurthestRoom(playerCurrentRoom);
            }

            // Khởi tạo Boss Maniac từ prefab, hoặc sinh hình vuông đỏ tạm nếu chưa có prefab
            GameObject maniacObj = maniacPrefab != null
                ? Instantiate(maniacPrefab, furthestRoom.GetCenterPosition(), Quaternion.identity)
                : CreateDefaultMonsterObject("Maniac_Boss", furthestRoom.GetCenterPosition(), Color.red);

            // Lấy hoặc thêm MonsterStats để gán chỉ số riêng của Maniac
            MonsterStats maniacStats = maniacObj.GetComponent<MonsterStats>();
            if (maniacStats == null)
            {
                maniacStats = maniacObj.AddComponent<MonsterStats>();
            }

            // Chỉ số Maniac: Might 5, Speed 2 (đổ 3 xúc xắc di chuyển, tối thiểu 1) và miễn nhiễm súng thường
            maniacStats.Configure(MonsterType.Maniac, mightVal: 5, speedVal: 2, soulVal: 0, gunImmunity: true);
            maniacStats.SetCurrentRoom(furthestRoom);

            // Đảm bảo có component MonsterController điều khiển AI truy đuổi
            MonsterController maniacCtrl = maniacObj.GetComponent<MonsterController>();
            if (maniacCtrl == null)
            {
                maniacCtrl = maniacObj.AddComponent<MonsterController>();
            }

            // Lưu tham chiếu Boss và ghi log xác nhận thông số spawn
            spawnedBoss = maniacStats;
            Debug.Log($"[HauntSpawnManager] MANIAC SPAWNED at '{furthestRoom.roomName}'. Might=5, Speed=2 (3 move dice), Immune to Gun=TRUE.");
        }

        // Tạo GameObject quái vật tạm bằng hình vuông màu trơn khi không tìm thấy prefab
        private GameObject CreateDefaultMonsterObject(string name, Vector2 position, Color color)
        {
            // Tạo object mới tại đúng vị trí phòng đích
            GameObject obj = new GameObject(name);
            obj.transform.position = position;

            // Gắn SpriteRenderer dùng sprite ô vuông trắng rồi tô màu phân biệt loại quái
            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = FindDefaultSquare();
            sr.color = color;
            sr.sortingOrder = 10;

            // Thêm vùng va chạm dạng Trigger tròn bán kính 0.5
            CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
            col.radius = 0.5f;
            col.isTrigger = true;

            return obj;
        }

        // Sinh sprite ô vuông trắng 16x16 bằng code dùng cho đối tượng quái dự phòng
        private Sprite FindDefaultSquare()
        {
            // Tạo texture 16x16 và tô trắng toàn bộ các pixel
            Texture2D tex = new Texture2D(16, 16);
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                    tex.SetPixel(x, y, Color.white);
            // Dùng bộ lọc Point để cạnh vuông sắc nét rồi tạo Sprite trả về
            tex.filterMode = FilterMode.Point;
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        }
    }
}
