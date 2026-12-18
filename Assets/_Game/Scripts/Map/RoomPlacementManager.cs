using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using HauntedMansion.Core;
using HauntedMansion.Events;
using HauntedMansion.Items;
using HauntedMansion.Scenario;

// Quản lý toàn bộ việc bốc bài phòng, xem trước, xoay 90 độ, kiểm tra hợp lệ, nối đồ thị, bịt cửa cụt và phong tỏa dinh thự.
public class RoomPlacementManager : MonoBehaviour
{
    // =========================================================
    // CẤU HÌNH & BỘ BÀI PHÒNG
    // =========================================================

    [Header("Room Deck & Limits")]
    [Tooltip("Total rooms in the game including starting foyer (default 11: Foyer + 10 deck rooms).")]
    [SerializeField] private int maxTotalRooms = 11; // Giới hạn tổng số phòng tối đa trong dinh thự (gồm 1 sảnh và 10 phòng mở).
    [SerializeField] private RoomDefinition[] roomDeck; // Bộ bài dữ liệu các phòng dùng để bốc ngẫu nhiên khi mở cửa.

    [Header("Preview Camera Focus")] // Nhóm thông số điều chỉnh camera khi xem trước đặt phòng mới.
    [SerializeField] private float previewCameraOrthoSize = 10.0f; // Kích thước thu phóng camera (ortho size) để bao quát cả phòng preview.
    [SerializeField] private float previewCameraRoomWeight = 0.75f; // Trọng số kéo góc nhìn camera nghiêng về tâm phòng đang xem trước.

    [Header("Grid & Dimensions")] // Nhóm thông số kích thước chuẩn của lưới đặt phòng.
    [Tooltip("Distance from door threshold to room center (exact: 7.0m for 14x14 room).")] // Chú thích: khoảng cách từ ngưỡng cửa tới tâm phòng đúng bằng 7m cho ô 14x14.
    [SerializeField] private float doorSnapDistance = 7.0f; // Khoảng cách chuẩn 7m để căn tâm phòng nối khít với ngưỡng cửa.

    [Header("Dead End Walls")] // Nhóm cấu hình tài nguyên tường bít cho các cửa cụt.
    [SerializeField] private Sprite deadEndWallSprite; // Sprite tường gạch dùng để bịt kín những cánh cửa trở thành ngõ cụt.

    [Header("Item Pickups")] // Nhóm tham chiếu prefab vật phẩm sẽ sinh tự động trong phòng tương ứng.
    [SerializeField] private ItemPickup pistolPrefab; // Prefab khẩu Súng lục sẽ xuất hiện tại phòng Kho Vũ Khí (Armory).
    [SerializeField] private ItemPickup armorPrefab; // Prefab áo giáp giảm sát thương đặt trong phòng kho/gác mái (Attic).
    [SerializeField] private ItemPickup shoesPrefab; // Prefab đôi giày da tăng tốc độ di chuyển đặt trong phòng thí nghiệm (Laboratory).

    [Header("Trap & Scenario Visuals")] // Nhóm tài nguyên hiển thị cho bẫy và các sự kiện kịch bản trong phòng.
    [SerializeField] private WineCellarTrap wineCellarTrapPrefab; // Prefab bẫy đèn chùm rơi dành riêng cho Hầm Rượu (Wine Cellar).
    [SerializeField] private Sprite wineCellarChandelierSprite; // Sprite hình đèn chùm treo trên trần của bẫy Hầm Rượu.

    // Danh sách các lá bài phòng còn lại chưa được rút trong bộ bài.
    private readonly List<RoomDefinition> remainingRooms = new List<RoomDefinition>();

    // Ghi nhớ mẫu phòng đã bốc sẵn cho từng cánh cửa (hủy xem trước không bốc lại phòng khác).
    private readonly Dictionary<ExplorationDoor, RoomDefinition> chosenRoomByDoor
        = new Dictionary<ExplorationDoor, RoomDefinition>();

    // Đếm tổng số phòng đã đặt trên bản đồ (tính cả Sảnh xuất phát là phòng số 1).
    private int placedRoomsCount = 1;

    // =========================================================
    // TRẠNG THÁI ĐẶT PHÒNG HIỆN TẠI
    // =========================================================

    private RoomPiece previewRoom; // Bản sao phòng xem trước (bóng mờ) đang được người chơi căn xoay.
    private RoomDefinition activeRoomDefinition; // Dữ liệu định nghĩa của phòng đang xem trước hiện tại.
    private DoorDirection entranceDirection; // Hướng quay ra ngoài của cánh cửa người chơi đang mở.
    private ExplorationDoor activeDoor; // Cánh cửa đang chờ nối với phòng mới vừa bốc ra.
    private bool isPlacing = false; // Cờ cho biết hệ thống có đang trong chế độ đặt phòng xem trước hay không.
    private bool isLockdownTriggered = false; // Cờ đánh dấu sự kiện phong tỏa toàn bộ cửa mở đã kích hoạt chưa.
    private bool isLockdownInProgress = false; // Cờ tạm khi đang bịt hàng loạt cửa trong lúc phong tỏa (để tránh phát tiếng nhiều lần).

    public int PlacedRoomsCount => placedRoomsCount; // Trả về tổng số phòng đã được đặt trong dinh thự.
    public int MaxTotalRooms => maxTotalRooms; // Trả về giới hạn tối đa số phòng của bản đồ.
    public bool IsPlacing => isPlacing; // Cho biết người chơi có đang ở chế độ xem trước đặt phòng không.
    public bool IsLockdown => isLockdownTriggered; // Cho biết dinh thự đã bước vào trạng thái phong tỏa hay chưa.
    public Sprite DeadEndWallSprite => deadEndWallSprite; // Cung cấp sprite tường gạch dùng để bịt các cửa cụt.
    public IReadOnlyList<RoomDefinition> RemainingRooms => remainingRooms; // Cho phép bên ngoài đọc danh sách các phòng còn lại mà không sửa trực tiếp.

    // Cho phép ép khởi tạo và xáo trộn lại toàn bộ bộ bài phòng từ bên ngoài.
    public void ForceInitializeDeck() => InitializeWeightedRoomDeck();

    public event Action<RoomDefinition, RoomPiece> OnRoomPlaced; // Sự kiện phát ra mỗi khi một phòng mới được đặt hoàn tất.
    public event Action OnMansionLockdown; // Sự kiện phát ra khi dinh thự bị phong tỏa hoàn toàn.

    // =========================================================
    // KHỞI TẠO HỆ THỐNG
    // =========================================================

    // Khởi tạo bộ bài phòng có trọng số ngay khi object được nạp vào scene.
    private void Awake()
    {
        InitializeWeightedRoomDeck(); // Tạo, bổ sung phòng chuẩn và xáo trộn bộ bài ngay từ đầu trận.
    }

    // Khởi tạo và phân trọng số cho bộ bài phòng.
    // Đảm bảo phòng Súng/Vật phẩm và phòng Sự kiện luôn xuất hiện sớm trong 6-8 phòng đầu.
    private void InitializeWeightedRoomDeck()
    {
        remainingRooms.Clear(); // Xóa danh sách bài phòng cũ nếu hàm được gọi lại.
        chosenRoomByDoor.Clear(); // Xóa các phòng đã gắn trước cho từng cánh cửa.
        placedRoomsCount = 1; // Đặt lại bộ đếm vì Sảnh xuất phát luôn được tính là phòng thứ 1.
        isLockdownTriggered = false; // Reset cờ phong tỏa cho ván chơi mới.

        // Phân tách các lá bài phòng thành 3 nhóm theo loại phòng.
        List<RoomDefinition> itemRooms = new List<RoomDefinition>(); // Nhóm phòng chứa vật phẩm (Súng, Giáp, Giày...).
        List<RoomDefinition> eventRooms = new List<RoomDefinition>(); // Nhóm phòng kích hoạt sự kiện và ma ám.
        List<RoomDefinition> normalRooms = new List<RoomDefinition>(); // Nhóm phòng thường (Thư viện, Phòng làm việc...).

        RoomPiece fallbackPrefab = null; // Prefab dự phòng đầu tiên tìm được phòng trường hợp thiếu asset chuẩn.

        // Nếu bộ bài cấu hình trong Inspector khác null thì duyệt để phân loại.
        if (roomDeck != null)
        {
            foreach (var room in roomDeck)
            {
                // Bỏ qua phần tử trống hoặc chưa gán prefab phòng.
                if (room == null || room.prefab == null)
                    continue;

                // Lưu lại prefab hợp lệ đầu tiên làm phương án dự phòng.
                if (fallbackPrefab == null)
                    fallbackPrefab = room.prefab;

                // Đưa từng phòng vào đúng danh sách tương ứng theo loại phòng.
                switch (room.roomType)
                {
                    case RoomType.Item:
                        itemRooms.Add(room); // Thêm vào nhóm phòng vật phẩm.
                        break;
                    case RoomType.Event:
                        eventRooms.Add(room); // Thêm vào nhóm phòng sự kiện.
                        break;
                    default:
                        normalRooms.Add(room); // Các loại còn lại đưa vào nhóm phòng thường.
                        break;
                }
            }
        }

        // Nếu bộ bài thiếu các phòng chuẩn của game thì tự động bổ sung đủ:
        // 3 phòng Đồ (Súng, Giáp, Giày), 3 phòng Sự kiện (Hầm Rượu, Hầm Mộ, Phòng Gương),
        // và tối thiểu 4 phòng Thường (Thư viện, Phòng Làm Việc, Bếp, Nhà Kính).
        EnsureCanonicalDeckPools(itemRooms, eventRooms, normalRooms, fallbackPrefab);

        // Xáo trộn ngẫu nhiên từng nhóm phòng riêng biệt trước khi ghép bộ bài.
        ShuffleList(itemRooms); // Xáo trộn ngẫu nhiên thứ tự danh sách phòng chứa vật phẩm trang bị.
        ShuffleList(eventRooms); // Xáo trộn thứ tự các phòng chứa sự kiện ngẫu nhiên.
        ShuffleList(normalRooms); // Xáo trộn thứ tự các phòng hành lang hoặc phòng thường.

        // Đảm bảo trong 6-8 phòng đầu, người chơi sớm gặp phòng súng, đồ và sự kiện.
        // Mục tiêu bộ bài 9 phòng gồm 3 phòng Đồ, 3 phòng Sự kiện và 3 phòng Thường.
        // Lượt đầu từ ô 0 đến 4 gồm 1 Đồ ưu tiên Súng, 2 Sự kiện, 2 Thường.
        // Lượt thứ hai chứa các phòng Đồ, Sự kiện và phòng Thường còn lại.
        List<RoomDefinition> weightedDeck = new List<RoomDefinition>(); // Tạo danh sách bộ bài phòng có trọng số để chia theo từng giai đoạn.

        // Bước 1: Ưu tiên đưa phòng chứa Súng vào nhóm rút sớm.
        RoomDefinition gunRoom = itemRooms.Find(r => r.isGunRoom); // Tìm phòng được đánh dấu là phòng chứa Súng trong nhóm phòng vật phẩm.
        if (gunRoom != null) // Kiểm tra xem danh sách có tìm thấy phòng chứa Súng hợp lệ không.
        {
            weightedDeck.Add(gunRoom); // Thêm phòng Súng vào vị trí ưu tiên đầu tiên của bộ bài trọng số.
            itemRooms.Remove(gunRoom); // Loại phòng Súng khỏi nhóm cũ để không bị thêm trùng lần nữa.
        }
        else if (itemRooms.Count > 0) // Nếu không có phòng gắn cờ Súng thì lấy tạm phòng vật phẩm đầu tiên.
        {
            weightedDeck.Add(itemRooms[0]); // Đưa phòng vật phẩm thay thế vào nhóm rút sớm.
            itemRooms.RemoveAt(0); // Xóa phòng vừa lấy ra khỏi danh sách nguồn.
        }

        // Bước 2: Đưa sớm 2 phòng Sự kiện vào lô đầu để Ma ám (Haunt, cần 2 phòng sự kiện) có thể kích hoạt trong 6-8 phòng đầu.
        if (eventRooms.Count > 0) // Nếu vẫn còn phòng sự kiện thứ nhất.
        {
            weightedDeck.Add(eventRooms[0]); // Thêm phòng sự kiện đầu tiên vào lô rút sớm.
            eventRooms.RemoveAt(0); // Loại khỏi danh sách sự kiện còn lại.
        }
        if (eventRooms.Count > 0) // Nếu vẫn còn phòng sự kiện thứ hai.
        {
            weightedDeck.Add(eventRooms[0]); // Thêm phòng sự kiện thứ hai vào lô rút sớm.
            eventRooms.RemoveAt(0); // Loại khỏi danh sách sự kiện còn lại.
        }

        // Bước 3: Thêm 2 phòng Thường vào lô rút sớm để nhịp khám phá tự nhiên và cân bằng.
        if (normalRooms.Count > 0) // Nếu vẫn còn phòng thường thứ nhất.
        {
            weightedDeck.Add(normalRooms[0]); // Đưa phòng thường đầu tiên vào lô rút sớm.
            normalRooms.RemoveAt(0); // Xóa khỏi danh sách phòng thường nguồn.
        }
        if (normalRooms.Count > 0) // Nếu vẫn còn phòng thường thứ hai.
        {
            weightedDeck.Add(normalRooms[0]); // Đưa phòng thường thứ hai vào lô rút sớm.
            normalRooms.RemoveAt(0); // Xóa khỏi danh sách phòng thường nguồn.
        }

        // Xáo trộn lại thứ tự bên trong lô rút sớm để phòng Súng và Sự kiện không xuất hiện cố định một vị trí.
        ShuffleList(weightedDeck);

        // Gom tất cả các lá bài phòng còn lại vào lô rút sau.
        List<RoomDefinition> remainingPool = new List<RoomDefinition>(); // Danh sách tạm chứa các phòng của giai đoạn nửa sau.
        remainingPool.AddRange(itemRooms); // Thêm các phòng vật phẩm còn lại.
        remainingPool.AddRange(eventRooms); // Thêm các phòng sự kiện còn lại.
        remainingPool.AddRange(normalRooms); // Thêm các phòng thường còn lại.
        ShuffleList(remainingPool); // Xáo trộn ngẫu nhiên các phòng nửa sau.

        weightedDeck.AddRange(remainingPool); // Ghép lô sau vào ngay phía sau lô rút sớm.

        remainingRooms.AddRange(weightedDeck); // Nạp bộ bài hoàn chỉnh vào danh sách bài rút chính thức của ván.

        Debug.Log($"[RoomPlacementManager] Weighted Deck initialized with {remainingRooms.Count} rooms. Early batch guarantees gun and haunt event rooms."); // Ghi log xác nhận số lượng phòng sau khi khởi tạo bộ bài trọng số.
    }

    // Tự động tìm prefab chuẩn của một phòng theo tên trong Unity Editor; nếu không thấy thì dùng prefab dự phòng.
    private RoomPiece ResolveCanonicalRoomPrefab(string roomName, RoomPiece fallback)
    {
#if UNITY_EDITOR
        // Chỉ chạy tìm asset bằng AssetDatabase khi đang ở trong Unity Editor.
        if (!string.IsNullOrEmpty(roomName))
        {
            string sanitized = roomName.Replace(" ", ""); // Loại bỏ khoảng trắng để khớp quy ước đặt tên file prefab.
            if (sanitized == "Vault") sanitized = "Attic"; // Ánh xạ tên cũ Vault sang prefab Attic mới.
            if (sanitized == "RitualChamber") sanitized = "MirrorRoom"; // Ánh xạ tên cũ RitualChamber sang MirrorRoom.
            string path = $"Assets/_Game/Prefabs/Rooms/Room_{sanitized}.prefab"; // Dựng đường dẫn tới file prefab phòng tương ứng.
            RoomPiece found = UnityEditor.AssetDatabase.LoadAssetAtPath<RoomPiece>(path); // Tải prefab từ thư mục dự án.
            if (found != null)
                return found; // Nếu tìm thấy đúng prefab thì trả về ngay.
        }
#endif
        return fallback; // Trả về prefab dự phòng nếu chạy bản build hoặc không tìm thấy file.
    }

    // Đảm bảo bộ bài luôn có đủ các phòng cốt lõi của trò chơi (3 Đồ, 3 Sự kiện, tối thiểu 4 Thường).
    private void EnsureCanonicalDeckPools(
        List<RoomDefinition> itemRooms,
        List<RoomDefinition> eventRooms,
        List<RoomDefinition> normalRooms,
        RoomPiece fallbackPrefab)
    {
        // 1. Đảm bảo có ít nhất 3 phòng Vật phẩm: Armory (Súng), Attic (Giáp), Laboratory (Giày).
        bool hasGun = itemRooms.Exists(r => r.isGunRoom); // Kiểm tra nhóm phòng đồ đã có phòng Súng chưa.
        if (!hasGun)
        {
            // Nếu thiếu phòng Súng thì chèn Armory vào đầu danh sách.
            itemRooms.Insert(0, new RoomDefinition
            {
                roomName = "Armory",
                prefab = ResolveCanonicalRoomPrefab("Armory", fallbackPrefab),
                roomType = RoomType.Item,
                isGunRoom = true,
                description = "Ánh lửa lò than phản chiếu trên thanh kiếm gỉ và tủ súng cổ cất giữ khẩu súng lục bạc."
            });
        }

        // Bổ sung các phòng Vật phẩm còn thiếu (Attic rồi tới Laboratory) cho đủ 3 phòng.
        while (itemRooms.Count < 3)
        {
            int index = itemRooms.Count + 1; // Xác định thứ tự phòng đồ đang cần bổ sung (2 hoặc 3).
            string name = index == 2 ? "Attic" : "Laboratory"; // Phòng thứ 2 là Attic, phòng thứ 3 là Laboratory.
            itemRooms.Add(new RoomDefinition
            {
                roomName = name,
                prefab = ResolveCanonicalRoomPrefab(name, fallbackPrefab),
                roomType = RoomType.Item,
                isGunRoom = false,
                description = index == 2
                    ? "Dưới những xà gỗ mục và hòm đồ bỏ quên có giấu một chiếc áo giáp chống đạn gia cố."
                    : "Bình chưng cất sủi bọt xanh bên cạnh tinh thể tím — nhà giả kim đã bỏ lại đôi giày da nhẹ."
            });
        }

        // 2. Đảm bảo có ít nhất 3 phòng Sự kiện: Wine Cellar (Maniac), Crypt (Ghost), Mirror Room (Ghost).
        bool hasWineCellar = eventRooms.Exists(r => r.isWineCellar || r.roomName.ToLower().Contains("wine")); // Kiểm tra đã có Hầm Rượu chưa.
        if (!hasWineCellar)
        {
            // Nếu thiếu Hầm Rượu thì thêm vào để hỗ trợ kịch bản Kẻ Điên (Maniac).
            eventRooms.Add(new RoomDefinition
            {
                roomName = "Wine Cellar",
                prefab = ResolveCanonicalRoomPrefab("WineCellar", fallbackPrefab),
                roomType = RoomType.Event,
                scenarioAffinity = ScenarioType.Maniac,
                isWineCellar = true,
                description = "Những thùng rượu ẩm mốc bốc mùi rượu chua dưới chiếc đèn chùm sắt khổng lồ treo bằng sợi cáp sờn."
            });
        }

        // Bổ sung Crypt và Mirror Room cho tới khi đủ 3 phòng Sự kiện.
        while (eventRooms.Count < 3)
        {
            int index = eventRooms.Count + 1; // Thứ tự phòng sự kiện đang cần thêm (2 hoặc 3).
            string name = index == 2 ? "Crypt" : "Mirror Room"; // Tên hiển thị của phòng sự kiện bổ sung.
            string prefabKey = index == 2 ? "Crypt" : "MirrorRoom"; // Khóa tên file prefab tương ứng.
            eventRooms.Add(new RoomDefinition
            {
                roomName = name,
                prefab = ResolveCanonicalRoomPrefab(prefabKey, fallbackPrefab),
                roomType = RoomType.Event,
                scenarioAffinity = ScenarioType.Ghost,
                isWineCellar = false,
                description = index == 2
                    ? "Ánh đuốc chập chờn soi rọi những bia mộ cổ và chiếc quan tài đá bị cào xước từ bên trong."
                    : "Những tấm gương hư không phản chiếu bầu trời sao quanh tượng Lich cổ — mang 3 vật phẩm tới đây để mở khe phong ấn."
            });
        }

        // 3. Đảm bảo có ít nhất 4 phòng Thường (Library, Study, Kitchen, Conservatory) -> 10 lá + Sảnh = 11 phòng.
        bool hasLibrary = normalRooms.Exists(r => r.isLibrary || r.roomName.ToLower().Contains("library")); // Kiểm tra đã có Thư viện chưa.
        if (!hasLibrary)
        {
            // Nếu thiếu Thư viện thì thêm vào vì phòng này chứa manh mối (LibraryClue).
            normalRooms.Add(new RoomDefinition
            {
                roomName = "Library",
                prefab = ResolveCanonicalRoomPrefab("Library", fallbackPrefab),
                roomType = RoomType.Normal,
                isLibrary = true,
                description = "Ánh trăng lạnh rọi qua những giá sách cao vút nơi hồn ma vị quản thư vẫn lật giở các trang cổ thư cấm."
            });
        }

        // Danh sách tên và mô tả của 3 phòng thường còn lại dùng để bổ sung nếu thiếu.
        string[] canonicalNormalNames = new[] { "Study", "Kitchen", "Conservatory" };
        string[] canonicalNormalDescs = new[]
        {
            "Những sợi chỉ đỏ nối ảnh các điều tra viên mất tích trên bảng ghim bên cạnh chiếc két sắt khóa kín.",
            "Than hồng vẫn cháy rực trong bếp gang dù bữa tiệc nửa đêm đã bị bỏ dở trong hỗn loạn.",
            "Những tấm kính vỡ để mưa bão nuôi lớn bụi gai đen và hoa đỏ độc quanh đài phun nước phủ rêu."
        };
        // Lần lượt thêm các phòng thường còn thiếu cho tới khi đủ tối thiểu 4 phòng.
        for (int i = 0; i < canonicalNormalNames.Length && normalRooms.Count < 4; i++)
        {
            string candidate = canonicalNormalNames[i]; // Lấy tên phòng ứng viên hiện tại.
            // Chỉ thêm nếu trong danh sách chưa có phòng nào trùng tên (không phân biệt hoa/thường).
            if (!normalRooms.Exists(r => r.roomName.Equals(candidate, StringComparison.OrdinalIgnoreCase)))
            {
                normalRooms.Add(new RoomDefinition
                {
                    roomName = candidate,
                    prefab = ResolveCanonicalRoomPrefab(candidate, fallbackPrefab),
                    roomType = RoomType.Normal,
                    description = canonicalNormalDescs[i]
                });
            }
        }
    }

    // Xáo trộn ngẫu nhiên một danh sách tại chỗ bằng thuật toán Fisher-Yates.
    private void ShuffleList<T>(List<T> list)
    {
        // Duyệt ngược từ cuối danh sách về đầu, hoán đổi mỗi phần tử với một vị trí ngẫu nhiên <= i.
        for (int i = list.Count - 1; i > 0; i--)
        {
            int rnd = UnityEngine.Random.Range(0, i + 1); // Chọn ngẫu nhiên chỉ số từ 0 đến i (bao gồm cả i).
            T temp = list[i]; // Lưu tạm phần tử ở vị trí i.
            list[i] = list[rnd]; // Đưa phần tử ngẫu nhiên vào vị trí i.
            list[rnd] = temp; // Đưa phần tử tạm vào vị trí ngẫu nhiên.
        }
    }

    // =========================================================
    // VÒNG LẶP CẬP NHẬT ĐIỀU KHIỂN ĐẶT PHÒNG
    // =========================================================

    // Lắng nghe phím tắt khi người chơi đang xoay và xác nhận vị trí phòng xem trước.
    private void Update()
    {
        // Bỏ qua nếu không ở chế độ đặt phòng, thiếu bản xem trước hoặc UI khác đang khóa phím.
        if (!isPlacing || previewRoom == null || ModalInputLock.IsInputBlocked)
            return;

        // Tránh lỗi nếu thiết bị bàn phím hiện tại chưa sẵn sàng.
        if (Keyboard.current == null)
            return;

        // Phím R: xoay phòng xem trước 90 độ theo chiều kim đồng hồ rồi căn lại vào cửa.
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            previewRoom.Rotate90Clockwise(); // Xoay mô hình phòng thêm 90 độ theo chiều kim đồng hồ.
            SnapPreviewToDoor(); // Kéo phòng xem trước hít lại đúng vị trí cửa đang mở.
            UpdatePreviewVisualFeedback(); // Cập nhật màu báo hợp lệ/không hợp lệ và góc nhìn camera.
            HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Room_Rotate); // Phát âm thanh xoay phòng.
            Debug.Log(IsRotationValid() ? "VALID - Door connects properly" : "INVALID - Rotate again (R)"); // Ghi log trạng thái hướng cửa hiện tại.
        }

        // Phím Enter: xác nhận đặt phòng nếu vị trí và hướng cửa đều hợp lệ.
        if (Keyboard.current.enterKey.wasPressedThisFrame)
        {
            TryPlaceRoom(); // Kiểm tra hợp lệ và biến bản xem trước thành phòng thật.
        }

        // Phím Escape: hủy chế độ đặt phòng hiện tại (giữ nguyên lá phòng cho cánh cửa đó).
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ModalInputLock.MarkEscapeConsumedThisFrame(); // Đánh dấu đã dùng phím Esc để tránh mở đồng thời menu tạm dừng.
            CancelPlacement(); // Hủy bóng mờ xem trước và trả lại điều khiển cho người chơi.
        }
    }

    // =========================================================
    // BẮT ĐẦU ĐẶT PHÒNG MỚI
    // =========================================================

    public void BeginPlacement(ExplorationDoor door) // Hàm bắt đầu chế độ xem trước và đặt phòng mới từ cánh cửa đang chọn
    {
        if (isPlacing) // Kiểm tra hệ thống có đang trong quá trình đặt một phòng khác hay không
            return; // Dừng lại để tránh mở chồng hai phiên đặt phòng cùng lúc

        if (door.IsExplored) // Kiểm tra cánh cửa này đã được mở và nối phòng từ trước chưa
            return; // Thoát hàm vì cửa đã khám phá rồi, không thể đặt thêm phòng

        if (placedRoomsCount >= maxTotalRooms) // Kiểm tra tổng số phòng đã đặt có đạt giới hạn tối đa (11 phòng) chưa
        {
            Debug.LogWarning("[RoomPlacementManager] Mansion capacity reached! Cannot place more rooms."); // Cảnh báo trên Console rằng dinh thự đã đủ phòng, không thể mở thêm
            TriggerMansionLockdown(); // Kích hoạt phong tỏa dinh thự khi bản đồ đạt giới hạn sức chứa
            return; // Kết thúc hàm ngay, không tạo bản xem trước phòng mới nữa
        }

        activeDoor = door; // Lưu lại cánh cửa hiện đang được chọn để đặt phòng nối tiếp.
        entranceDirection = door.Direction; // Ghi nhận hướng mở ra ngoài của cánh cửa để tính hướng cửa đối diện.

        RoomDefinition selectedRoom = GetRoomForDoor(door); // Lấy phòng đã giữ chỗ cho cửa này (hoặc rút lá đầu tiên của bộ bài).
        // Nếu không rút được phòng hợp lệ hoặc thiếu prefab thì hủy phiên đặt phòng ngay.
        if (selectedRoom == null || selectedRoom.prefab == null)
        {
            Debug.LogError("[RoomPlacementManager] No valid room available in deck!"); // Báo lỗi không còn phòng hợp lệ trong bộ bài.
            activeDoor = null; // Xóa tham chiếu cánh cửa đang chọn.
            return; // Thoát sớm vì không có phòng để tạo bản xem trước.
        }

        activeRoomDefinition = selectedRoom; // Lưu dữ liệu định nghĩa của phòng sắp được xem trước.

        // Khởi tạo đối tượng phòng xem trước (preview) ở gốc tọa độ rồi đặt tên phân biệt.
        previewRoom = Instantiate(selectedRoom.prefab, Vector3.zero, Quaternion.identity);
        previewRoom.gameObject.name = selectedRoom.roomName + "_Preview";

        SnapPreviewToDoor(); // Kéo phòng xem trước hít khớp ngay sát cánh cửa đang mở.

        // Bật chế độ bóng mờ trong suốt và tắt va chạm để bản xem trước không cản trở nhân vật/vật lý.
        previewRoom.SetPreview(true);
        UpdatePreviewVisualFeedback(); // Tô màu xanh/đỏ theo tính hợp lệ và căn camera về phía phòng mới.

        isPlacing = true; // Đánh dấu hệ thống đã bước vào trạng thái đang xem trước đặt phòng.
        HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Door_CreakOpen); // Phát tiếng cửa kẽo kẹt mở ra.

        // Khóa tạm phím di chuyển WASD của người chơi trong lúc đang căn xoay phòng mới.
        PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (playerMovement != null)
        {
            playerMovement.SetMovementLocked(true); // Chặn người chơi đi lại khi đang đặt phòng.
        }

        Debug.Log($"[RoomPlacementManager] Previewing '{selectedRoom.roomName}' at door facing {entranceDirection}. Snap distance={doorSnapDistance}m."); // Ghi log tên phòng và hướng cửa đang xem trước.
    }

    // Đồng bộ vật lý, đổi màu báo hợp lệ/lỗi và kéo camera tập trung vào phòng xem trước.
    private void UpdatePreviewVisualFeedback()
    {
        // Không làm gì nếu hiện tại không có bản xem trước nào.
        if (previewRoom == null)
            return;

        Physics2D.SyncTransforms(); // Cập nhật lại vị trí collider 2D sau khi di chuyển hoặc xoay phòng preview.
        bool valid = IsPlacementValid(); // Kiểm tra cửa có khớp hướng và không bị chồng lên phòng khác.
        previewRoom.SetPreviewValidityTint(valid); // Đổi màu phủ bóng mờ sang hợp lệ (xanh) hoặc không hợp lệ (đỏ).

        // Kéo góc nhìn camera hơi nghiêng về tâm phòng đang xem trước để người chơi dễ quan sát.
        CameraFollow cam = FindAnyObjectByType<CameraFollow>();
        if (cam != null)
        {
            cam.SetPreviewFocus(previewRoom.GetVisualCenter(), previewCameraOrthoSize, previewCameraRoomWeight); // Đặt điểm tập trung và mức thu phóng xem trước cho camera.
        }
    }

    // Tắt chế độ tập trung camera xem trước để góc nhìn quay về bám theo người chơi.
    private void ClearPreviewCameraFocus()
    {
        CameraFollow cam = FindAnyObjectByType<CameraFollow>(); // Tìm bộ điều khiển camera chính trong scene.
        if (cam != null)
        {
            cam.ClearPreviewFocus(); // Xóa điểm tập trung preview khỏi camera.
        }
    }

    private void SnapPreviewToDoor() // Hàm hít khớp phòng xem trước sao cho cửa đối diện nối liền cửa đang mở.
    {
        DoorMarker matchingDoor = previewRoom.GetDoorFacing(Opposite(entranceDirection)); // Tìm cửa trên phòng preview quay ngược hướng với cửa vừa mở.
        if (matchingDoor != null) // Kiểm tra nếu phòng xem trước có cửa khớp hướng để nối trực tiếp.
        {
            previewRoom.transform.position += activeDoor.transform.position - matchingDoor.transform.position; // Dịch chuyển phòng preview để hai điểm cửa trùng khít nhau hoàn toàn.
            return; // Kết thúc hàm ngay sau khi ghép khớp hai cửa thành công.
        }

        Vector3 targetCenter = activeDoor.transform.position + (Vector3)(DirectionToVector(entranceDirection) * doorSnapDistance); // Dự phòng: tính tọa độ tâm phòng cách cửa một đoạn doorSnapDistance (7m).
        previewRoom.transform.position += targetCenter - previewRoom.GetVisualCenter(); // Dịch tâm hiển thị của phòng preview trùng với tọa độ tâm lưới chuẩn.
    }

    public RoomDefinition GetRoomForDoor(ExplorationDoor door) // Hàm tra cứu mẫu phòng đã được bốc sẵn cho một cánh cửa.
    {
        // Cánh cửa truyền vào rỗng thì không thể tra cứu hay rút bài.
        if (door == null)
            return null;

        // Nếu cửa này từng bốc phòng rồi (sau đó hủy xem trước) thì trả lại đúng lá phòng cũ, tránh rút lại.
        if (chosenRoomByDoor.TryGetValue(door, out RoomDefinition chosen))
        {
            return chosen; // Trả về phòng đã giữ chỗ trước đó cho cửa này.
        }

        // Nếu bộ bài phòng đã cạn sạch thì báo log và trả về null.
        if (remainingRooms.Count == 0)
        {
            Debug.Log("[RoomPlacementManager] Room Deck is completely empty."); // Thông báo bộ bài không còn lá phòng nào.
            return null; // Không còn phòng mới để mở.
        }

        // Rút lá phòng trên cùng của bộ bài và loại khỏi danh sách còn lại.
        RoomDefinition newRoom = remainingRooms[0];
        remainingRooms.RemoveAt(0);

        chosenRoomByDoor.Add(door, newRoom); // Gắn cố định lá phòng vừa rút vào cánh cửa này.
        return newRoom; // Trả về mẫu phòng mới rút.
    }

    // Trả lại lá phòng đã giữ chỗ của một cánh cửa về lại bộ bài (dùng khi cửa đó thành ngõ cụt hoặc nối với phòng có sẵn).
    private void ReleaseReservedRoom(ExplorationDoor door)
    {
        // Bỏ qua nếu tham chiếu cánh cửa bị rỗng.
        if (door == null)
            return;

        // Nếu cửa có đang giữ một lá phòng chưa đặt thì tháo ra và trả lại cuối bộ bài.
        if (chosenRoomByDoor.TryGetValue(door, out RoomDefinition unplaced))
        {
            chosenRoomByDoor.Remove(door); // Gỡ liên kết giữ chỗ giữa cửa và lá phòng.
            // Chỉ thêm lại vào bộ bài nếu phòng khác null và chưa có sẵn trong danh sách để tránh trùng lặp.
            if (unplaced != null && !remainingRooms.Contains(unplaced))
            {
                remainingRooms.Add(unplaced); // Đưa lá phòng chưa dùng trở lại cuối bộ bài.
            }
        }
    }

    // =========================================================
    // XÁC NHẬN ĐẶT PHÒNG
    // =========================================================

    // Kiểm tra hợp lệ lần cuối và biến phòng xem trước thành phòng thật trong dinh thự.
    private void TryPlaceRoom()
    {
        // Chặn đặt phòng nếu hướng cửa sai hoặc bị chồng lên phòng đã có sẵn.
        if (!IsPlacementValid())
        {
            HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Room_Invalid); // Phát âm báo không thể đặt phòng.
            Debug.LogWarning("[RoomPlacementManager] Cannot place room: door alignment invalid or overlapping an existing room!"); // Ghi cảnh báo lý do đặt thất bại.
            return; // Dừng hàm, giữ nguyên chế độ xem trước để người chơi xoay lại.
        }

        // Chuyển bản xem trước thành phòng thật (bật collider, bỏ độ mờ) và đồng bộ vật lý 2D.
        previewRoom.SetPreview(false);
        Physics2D.SyncTransforms();

        // Cập nhật tên GameObject, thông tin RoomZone và gắn các tương tác vật phẩm/sự kiện/manh mối của phòng.
        if (activeRoomDefinition != null)
        {
            previewRoom.gameObject.name = activeRoomDefinition.roomName; // Đặt tên object khớp đúng tên phòng.

            RoomZone roomZone = previewRoom.GetComponentInChildren<RoomZone>(); // Tìm vùng logic RoomZone bên trong phòng mới.
            if (roomZone != null)
            {
                roomZone.roomName = activeRoomDefinition.roomName; // Gán tên phòng cho RoomZone.
                roomZone.roomType = activeRoomDefinition.roomType; // Gán loại phòng (Đồ / Sự kiện / Thường).
            }

            SetupRoomInteractions(previewRoom, activeRoomDefinition); // Sinh vật phẩm, gắn bẫy, manh mối hoặc sự kiện tương tác.
        }

        DoorDirection connectingSide = Opposite(activeDoor.Direction); // Xác định hướng cửa nối vào trên phòng mới (ngược hướng cửa cũ).

        // Thiết lập các cánh cửa khám phá còn lại trên phòng mới (bỏ qua phía cửa vừa nối).
        previewRoom.SetupExplorationDoors(this, connectingSide);

        // Đánh dấu cánh cửa xuất phát là đã khám phá và bỏ giữ chỗ lá phòng của cửa đó.
        activeDoor.MarkExplored();
        chosenRoomByDoor.Remove(activeDoor);

        // Đăng ký phòng mới và nối cạnh liên thông giữa hai phòng trên đồ thị dinh thự (MansionGraph).
        RoomZone newRoomZone = previewRoom.GetComponentInChildren<RoomZone>(); // Lấy RoomZone của phòng mới đặt.
        RoomZone previousRoomZone = activeDoor.GetComponentInParent<RoomPiece>()?.GetComponentInChildren<RoomZone>(); // Tìm RoomZone của phòng chứa cánh cửa cũ.
        if (previousRoomZone == null)
        {
            // Trường hợp đặc biệt khi cửa nằm trên Sảnh xuất phát (không có RoomPiece cha).
            previousRoomZone = FindAnyObjectByType<PlayerRoomTracker>()?.CurrentRoom;
        }

        // Nếu đồ thị MansionGraph và RoomZone hợp lệ thì đăng ký nút mới và nối cạnh hai chiều.
        if (MansionGraph.Instance != null && newRoomZone != null)
        {
            MansionGraph.Instance.RegisterRoom(newRoomZone); // Thêm phòng mới vào danh sách nút của đồ thị.
            if (previousRoomZone != null)
            {
                MansionGraph.Instance.AddConnection(previousRoomZone, newRoomZone); // Tạo đường đi liên thông giữa phòng cũ và phòng mới.
            }
        }

        // Tăng bộ đếm tổng số phòng đã đặt thành công.
        placedRoomsCount++;
        Debug.Log($"[RoomPlacementManager] Room placed: '{previewRoom.name}'. Total rooms placed: {placedRoomsCount}/{maxTotalRooms}"); // Ghi log tiến độ số phòng đã mở.

        // Đồng bộ lại transform/collider 2D trước khi bắn truy vấn kiểm tra cửa kề cận.
        Physics2D.SyncTransforms();

        // Kiểm tra hai chiều để nối hoặc bịt tường gạch các cửa đối diện nhau giữa phòng mới và các phòng lân cận.
        ResolveDeadEndDoorsBidirectional(previewRoom);

        // Kiểm tra điều kiện phong tỏa dinh thự khi đạt đủ số phòng tối đa (11/11).
        if (placedRoomsCount >= maxTotalRooms)
        {
            TriggerMansionLockdown(); // Bịt kín toàn bộ các cánh cửa khám phá còn bỏ ngỏ.

            // Đảm bảo giai đoạn Ma Ám (Haunt) chắc chắn kích hoạt khi đặt phòng cuối (11/11) nếu chưa bắt đầu.
            // Truyền phòng hiện tại của người chơi (previousRoomZone) để Boss xuất hiện ở vị trí xa nhất.
            if (ScenarioManager.Instance != null && !ScenarioManager.Instance.HauntTriggered)
            {
                ScenarioManager.Instance.EnsureHauntTriggeredOnFinalRoom(previousRoomZone != null ? previousRoomZone : newRoomZone);
            }
        }

        // Hồi lại điểm bước đi trong giai đoạn Thám hiểm để người chơi tiếp tục di chuyển mượt mà.
        PlayerRoomTracker playerTracker = FindAnyObjectByType<PlayerRoomTracker>();
        if (playerTracker != null && (GameManager.Instance == null || GameManager.Instance.CurrentPhase == GamePhase.Exploration))
        {
            playerTracker.StartNewTurn(); // Bắt đầu lượt mới, nạp lại tốc độ/bước đi.
        }

        ClearPreviewCameraFocus(); // Trả camera về góc nhìn bám theo người chơi.

        // Lưu tạm thông tin phòng vừa đặt để truyền cho sự kiện OnRoomPlaced sau khi dọn trạng thái.
        RoomDefinition placedDef = activeRoomDefinition;
        RoomPiece placedPiece = previewRoom;

        // Dọn sạch trạng thái đặt phòng TRƯỚC khi đồng bộ khóa di chuyển để ModalInputLock thấy IsPlacing == false,
        // đồng thời vẫn giữ PlayerMovement bị khóa nếu Haunt vừa tự mở Sổ Nhiệm Vụ ở phòng 11/11.
        previewRoom = null;
        activeRoomDefinition = null;
        activeDoor = null;
        isPlacing = false;

        ModalInputLock.SyncPlayerMovementLock(); // Cập nhật lại khóa phím di chuyển theo trạng thái các UI hiện có.

        OnRoomPlaced?.Invoke(placedDef, placedPiece); // Thông báo cho các hệ thống khác biết phòng mới đã đặt xong.
    }

    // Thiết lập toàn bộ vật phẩm nhặt được, bộ kích hoạt sự kiện, bẫy, manh mối và tương tác theo chủ đề cho phòng vừa đặt.
    public void SetupRoomInteractions(RoomPiece placedPiece, RoomDefinition def)
    {
        // Bỏ qua nếu thiếu đối tượng phòng hoặc dữ liệu định nghĩa.
        if (placedPiece == null || def == null)
            return;

        RoomZone zone = placedPiece.GetRoomZone(); // Lấy RoomZone để biết tọa độ tâm của phòng.
        Vector2 center = zone != null ? zone.GetCenterPosition() : (Vector2)placedPiece.transform.position; // Tính vị trí trung tâm đặt vật phẩm/bẫy.

        // 1. PHÒNG VẬT PHẨM (Item): sinh ItemPickup ở giữa phòng tương ứng với loại phòng.
        if (def.roomType == RoomType.Item)
        {
            ResolveEditorFallbackItemPrefabs(); // Tự động nạp prefab Súng/Giáp/Giày trong Editor nếu chưa gán trên Inspector.
            string lowerName = def.roomName.ToLowerInvariant(); // Đưa tên phòng về chữ thường để so khớp từ khóa không phân biệt hoa/thường.
            ItemPickup chosenPrefab = null; // Prefab vật phẩm được chọn nếu có.
            ItemData fallbackItem = new ItemData(); // Dữ liệu vật phẩm dự phòng khi phải tự tạo GameObject bằng code.
            string fallbackSpritePath = null; // Đường dẫn sprite dự phòng cho vật phẩm tạo bằng code.
            Color fallbackTint = Color.white; // Màu phủ mặc định khi dùng icon tạm hình thoi.

            // Nhánh phòng Súng (Armory / Gun).
            if (def.isGunRoom || lowerName.Contains("gun") || lowerName.Contains("armory"))
            {
                chosenPrefab = pistolPrefab;
                fallbackItem.itemId = "revolver_" + Guid.NewGuid().ToString().Substring(0, 5);
                fallbackItem.itemName = "Pistol";
                fallbackItem.itemType = ItemType.Gun;
                fallbackItem.ammo = 4;
                fallbackItem.bonusDice = 2;
                fallbackItem.description = "A reliable revolver. Adds +2 bonus dice to combat duels.";
                fallbackSpritePath = "Assets/_Game/Art/Props/Item_Gun.png";
            }
            // Nhánh phòng Áo Giáp (Vault / Armor / Attic).
            else if (lowerName.Contains("vault") || lowerName.Contains("armor") || lowerName.Contains("attic"))
            {
                chosenPrefab = armorPrefab;
                fallbackItem.itemId = "armor_" + Guid.NewGuid().ToString().Substring(0, 5);
                fallbackItem.itemName = "Armor";
                fallbackItem.itemType = ItemType.Armor;
                fallbackItem.damageReduction = 1;
                fallbackItem.description = "Heavy Kevlar-weave vest. Reduces monster duel damage by 1.";
                fallbackSpritePath = "Assets/_Game/Art/Props/Item_Armor.png";
            }
            // Nhánh phòng Y Tế (Medical / Medkit).
            else if (lowerName.Contains("medical") || lowerName.Contains("medkit"))
            {
                fallbackItem.itemId = "medical_" + Guid.NewGuid().ToString().Substring(0, 5);
                fallbackItem.itemName = "First Aid Kit";
                fallbackItem.itemType = ItemType.Medical;
                fallbackItem.description = "Emergency medical supplies to treat wounds.";
                fallbackTint = new Color(0.3f, 1f, 0.4f); // Nhuộm màu xanh lá cho túi sơ cứu khi dùng icon tạm.
            }
            // Nhánh mặc định cho phòng vật phẩm còn lại (ví dụ Laboratory): sinh Đôi Giày Da.
            else
            {
                chosenPrefab = shoesPrefab;
                fallbackItem.itemId = "shoes_" + Guid.NewGuid().ToString().Substring(0, 5);
                fallbackItem.itemName = "Leather Shoes";
                fallbackItem.itemType = ItemType.Shoes;
                fallbackItem.speedBonus = 1;
                fallbackItem.description = "Sturdy boots. Grants +1 Speed movement.";
                fallbackSpritePath = "Assets/_Game/Art/Props/Item_Boot.png";
            }

            // Nếu có prefab vật phẩm sẵn thì Instantiate ngay tại tâm phòng.
            if (chosenPrefab != null)
            {
                ItemPickup spawnedPickup = Instantiate(chosenPrefab, center, Quaternion.identity, placedPiece.transform); // Sinh prefab vật phẩm làm con của phòng.
                spawnedPickup.name = "ItemPickup_" + def.roomName; // Đặt tên dễ nhận diện trong Hierarchy.
                SpriteRenderer spawnedSr = spawnedPickup.GetComponent<SpriteRenderer>(); // Lấy SpriteRenderer để chỉnh thứ tự hiển thị.
                if (spawnedSr != null)
                {
                    spawnedSr.sortingLayerName = "Props"; // Đưa vật phẩm lên layer đồ vật (Props).
                    if (spawnedSr.sortingOrder < 2)
                        spawnedSr.sortingOrder = 2; // Đảm bảo vật phẩm luôn hiển thị nổi lên trên mặt sàn/thảm.
                }
                Debug.Log($"[RoomPlacementManager] Spawned {spawnedPickup.Item.itemName} prefab in {def.roomName} at {center}"); // Ghi log sinh prefab vật phẩm thành công.
            }
            else
            {
                // Trường hợp dự phòng: chưa có prefab thì tự tạo GameObject vật phẩm bằng code.
                GameObject pickupObj = new GameObject("ItemPickup_" + def.roomName); // Tạo object rỗng mới cho vật phẩm.
                pickupObj.transform.SetParent(placedPiece.transform); // Gắn làm con của phòng để dọn gọn theo phòng.
                pickupObj.transform.position = center; // Đặt tại tâm phòng.

                BoxCollider2D col = pickupObj.AddComponent<BoxCollider2D>(); // Thêm collider dạng trigger để phát hiện người chơi bước vào nhặt.
                col.size = new Vector2(0.9f, 0.9f);
                col.isTrigger = true;

                SpriteRenderer sr = pickupObj.AddComponent<SpriteRenderer>(); // Thêm SpriteRenderer để hiển thị hình vật phẩm.
                sr.sprite = LoadEditorItemSprite(fallbackSpritePath) ?? CreateItemIconSprite(); // Ưu tiên nạp sprite thật trong Editor, thiếu thì tự vẽ icon hình thoi.
                sr.color = sr.sprite != null && fallbackSpritePath != null ? Color.white : fallbackTint; // Giữ màu gốc nếu có sprite thật, ngược lại phủ màu tạm.
                sr.sortingLayerName = "Props"; // Đặt lên layer Props.
                sr.sortingOrder = 2; // Hiển thị phía trên sàn phòng.

                ItemPickup pickup = pickupObj.AddComponent<ItemPickup>(); // Gắn script nhặt vật phẩm.
                pickup.Configure(fallbackItem); // Nạp dữ liệu thuộc tính vật phẩm vừa khởi tạo.
                Debug.Log($"[RoomPlacementManager] Spawned {fallbackItem.itemName} in {def.roomName} at {center}"); // Ghi log sinh vật phẩm dự phòng thành công.
            }
        }

        // 2. PHÒNG SỰ KIỆN (Event): gắn component EventTrigger để kích hoạt sự kiện khi người chơi bước vào.
        if (def.roomType == RoomType.Event)
        {
            GameObject triggerHost = zone != null ? zone.gameObject : placedPiece.gameObject; // Ưu tiên gắn lên object RoomZone.
            EventTrigger trigger = triggerHost.GetComponent<EventTrigger>(); // Kiểm tra xem đã có EventTrigger chưa để tránh gắn trùng.
            if (trigger == null)
            {
                trigger = triggerHost.AddComponent<EventTrigger>(); // Chưa có thì thêm mới EventTrigger.
            }
            trigger.Configure(def.scenarioAffinity, zone); // Cấu hình loại kịch bản ưu tiên (Ghost/Maniac) và vùng phòng.

            // Trường hợp đặc biệt: Hầm Rượu (Wine Cellar) có thêm bẫy đèn chùm rơi.
            if (def.isWineCellar || def.roomName.ToLowerInvariant().Contains("wine"))
            {
                WineCellarTrap existingTrap = placedPiece.GetComponentInChildren<WineCellarTrap>(true); // Tìm bẫy có sẵn trong prefab phòng (kể cả đang ẩn).
                Sprite chandelierSprite = ResolveWineCellarChandelierSprite(); // Lấy sprite đèn chùm treo trên trần.
                if (existingTrap == null)
                {
                    // Chưa có bẫy thì ưu tiên sinh từ prefab, thiếu prefab thì gắn trực tiếp component.
                    if (wineCellarTrapPrefab != null)
                    {
                        WineCellarTrap spawnedTrap = Instantiate(
                            wineCellarTrapPrefab,
                            center,
                            Quaternion.identity,
                            placedPiece.transform); // Sinh prefab bẫy đèn chùm tại tâm Hầm Rượu.
                        spawnedTrap.name = "Trap_Chandelier";
                        spawnedTrap.Configure(zone, chandelierSprite); // Liên kết vùng phòng và sprite đèn chùm cho bẫy.
                        Debug.Log($"[RoomPlacementManager] Trap_Chandelier prefab attached to {def.roomName}"); // Ghi log gắn prefab bẫy thành công.
                    }
                    else
                    {
                        WineCellarTrap addedTrap = triggerHost.AddComponent<WineCellarTrap>(); // Không có prefab thì gắn component trực tiếp lên triggerHost.
                        addedTrap.Configure(zone, chandelierSprite); // Cấu hình vùng phòng và sprite cho bẫy.
                        Debug.Log($"[RoomPlacementManager] WineCellarTrap attached to {def.roomName}"); // Ghi log gắn script bẫy trực tiếp.
                    }
                }
                else
                {
                    existingTrap.Configure(zone, chandelierSprite); // Đã có bẫy sẵn thì chỉ cần cấu hình lại liên kết RoomZone và sprite.
                }
            }
        }

        // 3. PHÒNG THƯ VIỆN (Library): gắn manh mối LibraryClue nếu chưa có.
        if (def.isLibrary || def.roomName.ToLowerInvariant().Contains("library"))
        {
            GameObject libHost = zone != null ? zone.gameObject : placedPiece.gameObject; // Ưu tiên gắn lên RoomZone.
            if (placedPiece.GetComponentInChildren<LibraryClue>() == null)
            {
                libHost.AddComponent<LibraryClue>(); // Thêm component manh mối thư viện.
                Debug.Log($"[RoomPlacementManager] LibraryClue attached to {def.roomName}"); // Ghi log gắn manh mối thành công.
            }
        }

        // 4. 7 SỰ KIỆN PHÒNG KIỂU BETRAYAL: đảm bảo RoomEventInteractable được gắn vào đúng đạo cụ theo chủ đề.
        if (RoomEventCatalog.TryGetEvent(def.roomName, out RoomEventDefinition evtDef))
        {
            RoomEventInteractable existingEvt = placedPiece.GetComponentInChildren<RoomEventInteractable>(true); // Kiểm tra sự kiện tương tác đã tồn tại sẵn trong phòng chưa.
            if (existingEvt == null)
            {
                Transform targetProp = FindRoomEventPropTransform(placedPiece.transform, evtDef.targetPropName); // Tìm đạo cụ mục tiêu theo tên trong phòng.
                GameObject host = targetProp != null ? targetProp.gameObject : (zone != null ? zone.gameObject : placedPiece.gameObject); // Chọn object nhận script: ưu tiên đạo cụ -> RoomZone -> gốc phòng.
                RoomEventInteractable evtComp = host.AddComponent<RoomEventInteractable>(); // Gắn component tương tác sự kiện phòng.
                evtComp.Configure(evtDef.roomKey, 2.8f); // Cấu hình mã sự kiện và bán kính tương tác 2.8m.
                Debug.Log($"[RoomPlacementManager] Attached RoomEventInteractable ({evtDef.roomKey}) to {host.name}"); // Ghi log đã gắn tương tác sự kiện.
            }
            else
            {
                existingEvt.Configure(evtDef.roomKey, 2.8f); // Đã tồn tại thì cấu hình lại mã sự kiện và bán kính tương tác.
            }
        }
    }

    // Tìm Transform con trong phòng có tên chứa chuỗi tên đạo cụ mục tiêu (không phân biệt hoa/thường).
    private static Transform FindRoomEventPropTransform(Transform roomRoot, string propName)
    {
        // Trả về null nếu thiếu gốc phòng hoặc tên đạo cụ rỗng.
        if (roomRoot == null || string.IsNullOrEmpty(propName))
            return null;

        // Duyệt toàn bộ Transform con (bao gồm cả object đang tắt).
        foreach (Transform t in roomRoot.GetComponentsInChildren<Transform>(true))
        {
            if (t != null && t.name.IndexOf(propName, StringComparison.OrdinalIgnoreCase) >= 0)
                return t; // Trả về đạo cụ đầu tiên khớp tên.
        }
        return null; // Không tìm thấy đạo cụ nào khớp tên.
    }

    // Lấy sprite đèn chùm cho bẫy Hầm Rượu; nếu chưa gán trên Inspector thì tự nạp trong Unity Editor.
    private Sprite ResolveWineCellarChandelierSprite()
    {
        // Đã có sẵn sprite thì trả về ngay.
        if (wineCellarChandelierSprite != null)
            return wineCellarChandelierSprite;

#if UNITY_EDITOR
        // Nạp sprite đèn chùm treo mặc định bằng AssetDatabase khi chạy trong Editor.
        wineCellarChandelierSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
            "Assets/_Game/Art/Props/Trap_Chandelier_Hanging.png");
#endif
        return wineCellarChandelierSprite; // Trả về sprite tìm được (hoặc null nếu không có).
    }

    // Tự động nạp prefab Súng, Áo Giáp và Giày Da mặc định trong Unity Editor nếu chưa kéo thả vào Inspector.
    private void ResolveEditorFallbackItemPrefabs()
    {
#if UNITY_EDITOR
        // Nạp từng prefab còn trống từ thư mục prefabs/Items.
        if (pistolPrefab == null)
            pistolPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemPickup>("Assets/_Game/Prefabs/Items/Pistol.prefab");
        if (armorPrefab == null)
            armorPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemPickup>("Assets/_Game/Prefabs/Items/Armor.prefab");
        if (shoesPrefab == null)
            shoesPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemPickup>("Assets/_Game/Prefabs/Items/LeatherShoes.prefab");
#endif
    }

    // Nạp nhanh sprite vật phẩm từ đường dẫn asset khi đang chạy trong Unity Editor.
    private static Sprite LoadEditorItemSprite(string assetPath)
    {
#if UNITY_EDITOR
        // Nếu đường dẫn không rỗng thì tải Sprite tương ứng từ dự án.
        if (!string.IsNullOrEmpty(assetPath))
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
#endif
        return null; // Ở bản build hoặc đường dẫn rỗng thì trả về null.
    }

    // Tự vẽ một sprite hình thoi trắng 16x16 làm icon tạm khi không tìm được sprite vật phẩm thật.
    private Sprite CreateItemIconSprite()
    {
        Texture2D tex = new Texture2D(16, 16); // Tạo ảnh trống kích thước 16x16 pixel.
        // Duyệt từng pixel theo hàng (y) và cột (x) để vẽ hình thoi theo khoảng cách Manhattan.
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                int dx = Mathf.Abs(x - 7); // Khoảng cách ngang tới tâm (7,7).
                int dy = Mathf.Abs(y - 7); // Khoảng cách dọc tới tâm (7,7).
                tex.SetPixel(x, y, (dx + dy <= 6) ? Color.white : Color.clear); // Tô trắng bên trong hình thoi, trong suốt bên ngoài.
            }
        }
        tex.filterMode = FilterMode.Point; // Giữ nét pixel sắc cạnh, không làm mờ.
        tex.Apply(); // Áp dụng các thay đổi pixel lên texture.
        return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f); // Tạo và trả về Sprite với tâm neo giữa ảnh.
    }

    // =========================================================
    // XỬ LÝ CỬA CỤT HAI CHIỀU GIỮA CÁC PHÒNG KỀ NHAU
    // =========================================================

    // Kiểm tra toàn bộ cửa trên phòng mới đặt và các phòng xung quanh.
    // Khi một cửa quay thẳng vào tường đặc của phòng bên cạnh (không có cửa khớp đối diện), bịt thành tường gạch phẳng lì.
    public void ResolveDeadEndDoorsBidirectional(RoomPiece placedPiece)
    {
        // Bỏ qua nếu tham chiếu phòng mới đặt bị rỗng.
        if (placedPiece == null)
            return;

        Physics2D.SyncTransforms(); // Đồng bộ lại vị trí collider 2D trước khi quét các phòng lân cận.

        ExplorationDoor[] doorsOnNewPiece = placedPiece.GetExplorationDoors(); // Lấy tất cả cửa khám phá thuộc phòng mới đặt.
        RoomZone newZone = placedPiece.GetRoomZone(); // Lấy RoomZone của phòng mới đặt để loại trừ chính nó khi kiểm tra va chạm.

        // 1. Kiểm tra các cánh cửa nằm trên phòng vừa mới đặt.
        foreach (var door in doorsOnNewPiece)
        {
            // Bỏ qua những cửa đã được khám phá hoặc đã bịt từ trước.
            if (door.IsExplored)
                continue;

            Vector2 dirVec = DirectionToVector(door.Direction); // Vector đơn vị theo hướng cánh cửa quay ra ngoài.
            Vector2 probePoint = (Vector2)door.transform.position + dirVec * 1.5f; // Điểm dò đặt phía ngoài cửa 1.5m để xem có phòng kề cận hay không.

            Collider2D[] hits = Physics2D.OverlapPointAll(probePoint); // Quét mọi collider 2D tại điểm dò.
            RoomZone adjacentZone = null; // Lưu phòng kề cận tìm được (nếu có).
            foreach (var hit in hits)
            {
                RoomZone z = hit.GetComponentInParent<RoomZone>(); // Tìm RoomZone gắn ở collider cha.
                if (z != null && z != newZone)
                {
                    adjacentZone = z; // Tìm thấy một phòng khác nằm ngay sát phía bên ngoài cánh cửa này.
                    break;
                }
            }

            // Nếu có phòng kề cận ngay bên ngoài cửa thì kiểm tra xem hai phòng có cửa đối diện nhau không.
            if (adjacentZone != null)
            {
                ExplorationDoor matchingDoor = FindMatchingOppositeDoor(door); // Tìm cánh cửa đối diện khớp hướng trong phạm vi gần.
                if (matchingDoor != null)
                {
                    // Có cửa khớp đối diện: giải phóng lá phòng giữ chỗ, đánh dấu cả hai cửa đã mở và nối cạnh trên đồ thị.
                    ReleaseReservedRoom(door);
                    ReleaseReservedRoom(matchingDoor);
                    door.MarkExplored();
                    matchingDoor.MarkExplored();
                    if (MansionGraph.Instance != null && newZone != null)
                    {
                        MansionGraph.Instance.AddConnection(newZone, adjacentZone); // Tạo đường đi liên thông giữa hai phòng.
                    }
                }
                else
                {
                    // Quay thẳng vào bức tường đặc của phòng kề bên -> trở thành ngõ cụt!
                    Debug.Log($"[RoomPlacementManager] Dead-end detected: Door '{door.name}' faces solid wall of '{adjacentZone.roomName}'. Sealing into solid wall.");
                    ReleaseReservedRoom(door); // Trả lá phòng đã giữ chỗ (nếu có) về bộ bài.
                    door.SealAsDeadEnd(); // Biến cánh cửa thành mảng tường gạch phẳng lì.
                    if (!isLockdownInProgress)
                        HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Wall_Seal); // Phát âm thanh bịt tường khi không phải lúc phong tỏa hàng loạt.
                }
            }
        }

        // 2. Kiểm tra chiều ngược lại: mọi cửa cũ trong dinh thự giờ có thể đang quay vào tường của phòng mới đặt.
        ExplorationDoor[] allDoors = FindObjectsByType<ExplorationDoor>();
        foreach (var door in allDoors)
        {
            // Bỏ qua cửa đã mở hoặc cửa thuộc chính phòng mới (đã kiểm tra ở bước 1).
            if (door.IsExplored || door.transform.IsChildOf(placedPiece.transform))
                continue;

            Vector2 dirVec = DirectionToVector(door.Direction); // Vector hướng ra ngoài của cánh cửa cũ.
            Vector2 probePoint = (Vector2)door.transform.position + dirVec * 1.5f; // Điểm dò cách cửa 1.5m về phía ngoài.

            // Nếu điểm dò nằm gọn bên trong vùng RoomZone của phòng mới đặt thì cửa cũ đang đối diện phòng mới.
            if (newZone != null && newZone.ContainsPoint(probePoint))
            {
                ExplorationDoor matchingOnNew = FindMatchingOppositeDoor(door); // Kiểm tra phòng mới có cửa quay ngược lại không.
                if (matchingOnNew != null)
                {
                    // Khớp cửa hai chiều: trả phòng giữ chỗ, đánh dấu cả hai cửa đã khám phá và nối cạnh MansionGraph.
                    ReleaseReservedRoom(door);
                    ReleaseReservedRoom(matchingOnNew);
                    door.MarkExplored();
                    matchingOnNew.MarkExplored();
                    RoomZone otherZone = door.GetComponentInParent<RoomPiece>()?.GetRoomZone(); // Lấy RoomZone của phòng cũ chứa cánh cửa này.
                    if (MansionGraph.Instance != null && otherZone != null && newZone != null)
                    {
                        MansionGraph.Instance.AddConnection(otherZone, newZone); // Nối thông phòng cũ và phòng mới trên đồ thị.
                    }
                }
                else
                {
                    // Cửa cũ quay vào tường bao đặc của phòng mới -> bịt kín thành ngõ cụt!
                    Debug.Log($"[RoomPlacementManager] Dead-end detected: Existing door '{door.name}' faces solid wall of new room '{newZone.roomName}'. Sealing into solid wall.");
                    ReleaseReservedRoom(door); // Trả lá phòng đã giữ chỗ của cửa cũ về bộ bài.
                    door.SealAsDeadEnd(); // Bịt cửa cũ thành tường gạch kín.
                    if (!isLockdownInProgress)
                        HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Wall_Seal); // Phát tiếng bịt tường nếu chưa phong tỏa hàng loạt.
                }
            }
        }
    }

    // Dò tìm một cánh cửa khám phá khác nằm sát phía trước và quay đúng hướng ngược lại với cánh cửa truyền vào.
    private ExplorationDoor FindMatchingOppositeDoor(ExplorationDoor door)
    {
        Vector2 dirVec = DirectionToVector(door.Direction); // Vector hướng ra ngoài của cửa cần tìm cặp.
        Vector2 targetDoorPos = (Vector2)door.transform.position + dirVec * 0.8f; // Tâm vùng quét cách ngưỡng cửa 0.8m về phía trước.

        Collider2D[] nearby = Physics2D.OverlapCircleAll(targetDoorPos, 1.2f); // Quét các collider trong bán kính 1.2m quanh vị trí cửa đối diện.
        DoorDirection requiredOpposite = Opposite(door.Direction); // Hướng bắt buộc của cánh cửa đối diện để nối thông hợp lệ.

        foreach (var hit in nearby)
        {
            ExplorationDoor otherDoor = hit.GetComponentInParent<ExplorationDoor>(); // Lấy component cửa nếu collider thuộc một ExplorationDoor.
            // Bỏ qua chính cánh cửa đang xét và chỉ nhận cánh cửa quay đúng hướng ngược lại.
            if (otherDoor != null && otherDoor != door)
            {
                if (otherDoor.Direction == requiredOpposite)
                {
                    return otherDoor; // Trả về cánh cửa khớp đôi đầu tiên tìm thấy.
                }
            }
        }

        return null; // Không có cánh cửa đối diện nào phù hợp.
    }

    // =========================================================
    // PHONG TỎA DINH THỰ (KHI ĐẠT ĐỦ GIỚI HẠN PHÒNG)
    // =========================================================

    // Khi đặt tới phòng giới hạn cuối cùng, tự động bịt kín toàn bộ các cánh cửa khám phá còn mở thành tường đặc.
    public void TriggerMansionLockdown() // Hàm phong tỏa dinh thự, biến mọi cửa chưa mở thành tường gạch kín.
    {
        if (isLockdownTriggered) // Kiểm tra cờ để chắc chắn lệnh phong tỏa chỉ chạy đúng một lần.
            return; // Thoát sớm nếu dinh thự đã được phong tỏa từ trước.

        isLockdownTriggered = true; // Đánh dấu đã kích hoạt phong tỏa dinh thự vĩnh viễn trong ván.
        isLockdownInProgress = true; // Bật cờ đang xử lý phong tỏa để khóa thao tác mở cửa song song.
        Debug.LogWarning("[RoomPlacementManager] *** MANSION LOCKDOWN TRIGGERED *** All open doors are now sealed into solid brick walls."); // Ghi log cảnh báo báo hiệu sự kiện phong tỏa toàn bộ cửa mở.

        ExplorationDoor[] allDoors = FindObjectsByType<ExplorationDoor>(); // Quét toàn bộ các cửa khám phá đang tồn tại trong dinh thự.
        int sealedCount = 0; // Khởi tạo biến đếm số lượng cửa đã bị bịt kín thành công.
        foreach (var door in allDoors) // Duyệt qua từng cánh cửa tìm được trong danh sách.
        {
            if (!door.IsExplored) // Chỉ xử lý những cánh cửa vẫn chưa được người chơi mở ra.
            {
                ReleaseReservedRoom(door); // Thu hồi lại lá phòng đã giữ chỗ của cửa (nếu có).
                door.SealAsDeadEnd(); // Bịt kín cánh cửa thành bức tường gạch.
                sealedCount++; // Tăng bộ đếm số cửa vừa bị bịt.
            }
        }

        isLockdownInProgress = false; // Hoàn tất vòng bịt cửa hàng loạt, tắt cờ tạm.
        Debug.Log($"[RoomPlacementManager] Mansion Lockdown: Sealed {sealedCount} open exploration doors."); // Ghi log tổng số cửa đã bị phong tỏa.
        OnMansionLockdown?.Invoke(); // Phát sự kiện báo hiệu dinh thự đã bị khóa kín.
    }

    // =========================================================
    // HỦY ĐẶT PHÒNG XEM TRƯỚC
    // =========================================================

    public void CancelPlacement() // Hàm hủy quá trình đặt phòng mới và dọn sạch bản xem trước
    {
        if (!isPlacing) // Kiểm tra xem người chơi có đang ở chế độ chọn vị trí đặt phòng
            return; // Nếu chưa ở chế độ đặt phòng thì thoát hàm ngay lập tức

        if (previewRoom != null) // Kiểm tra đối tượng phòng xem trước (preview) có đang tồn tại trong scene
        {
            Destroy(previewRoom.gameObject); // Hủy GameObject phòng xem trước để không còn hiển thị bóng mờ trên lưới
        }

        activeDoor = null; // Xóa tham chiếu đến cánh cửa đang chờ mở để đặt phòng mới
        previewRoom = null; // Đưa biến giữ bản xem trước về null tránh giữ tham chiếu rác
        activeRoomDefinition = null; // Xóa dữ liệu định nghĩa của lá phòng vừa rút khỏi phiên đặt hiện tại
        isPlacing = false; // Tắt cờ trạng thái đặt phòng để trả lại quyền điều khiển bình thường

        // Mở lại điều khiển di chuyển WASD cho người chơi sau khi thoát chế độ xem trước.
        PlayerMovement playerMovement = FindAnyObjectByType<PlayerMovement>();
        if (playerMovement != null)
        {
            playerMovement.SetMovementLocked(false); // Cho phép nhân vật di chuyển trở lại.
        }
        ClearPreviewCameraFocus(); // Trả camera về góc nhìn bám theo nhân vật.

        Debug.Log("[RoomPlacementManager] Room preview cancelled. Reserved room remains assigned to this door."); // Ghi log hủy xem trước (lá phòng vẫn giữ nguyên ở cửa).
    }

    // =========================================================
    // NỐI CỬA VỚI PHÒNG ĐÃ TỒN TẠI SẴN
    // =========================================================

    // Thử nối một cánh cửa chưa mở thẳng sang phòng có sẵn kế bên; nếu gặp tường đặc thì bịt thành ngõ cụt.
    public bool TryConnectToExistingRoom(ExplorationDoor door, PlayerRoomTracker player)
    {
        Physics2D.SyncTransforms(); // Đồng bộ lại collider 2D trước khi dò phòng kề cận.
        Vector2 direction = DirectionToVector(door.Direction); // Vector hướng ra ngoài của cánh cửa.
        Vector2 probePoint = (Vector2)door.transform.position + direction * 1.5f; // Điểm dò cách cửa 1.5m về phía phòng bên cạnh.

        Collider2D[] hits = Physics2D.OverlapPointAll(probePoint); // Quét toàn bộ collider 2D tại điểm dò.
        foreach (Collider2D hit in hits)
        {
            RoomZone room = hit.GetComponentInParent<RoomZone>(); // Tìm vùng RoomZone thuộc collider chạm phải.
            // Bỏ qua nếu không phải phòng hoặc trùng với phòng người chơi đang đứng.
            if (room == null || room == player.CurrentRoom)
                continue;

            // Kiểm tra phía phòng kia có cánh cửa đối diện quay ngược lại không.
            ExplorationDoor matchingDoor = FindMatchingOppositeDoor(door);
            if (matchingDoor != null)
            {
                // Hai cửa khớp nhau: giải phóng lá phòng giữ chỗ, đánh dấu cả hai đã khám phá và nối đồ thị.
                ReleaseReservedRoom(door);
                ReleaseReservedRoom(matchingDoor);
                door.MarkExplored();
                matchingDoor.MarkExplored();

                if (MansionGraph.Instance != null && player.CurrentRoom != null)
                {
                    MansionGraph.Instance.AddConnection(player.CurrentRoom, room); // Nối thông phòng hiện tại với phòng kề bên trên MansionGraph.
                }

                Debug.Log($"[RoomPlacementManager] Door connected to existing room: {room.roomName}"); // Ghi log nối cửa thành công sang phòng có sẵn.
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Room_Connect); // Phát âm thanh nối phòng.
                return true; // Đã xử lý xong cánh cửa này (không cần rút phòng mới).
            }
            else
            {
                // Phía bên kia là bức tường đặc -> bịt cửa thành ngõ cụt.
                ReleaseReservedRoom(door); // Trả lá phòng đã giữ chỗ về bộ bài.
                door.SealAsDeadEnd(); // Biến cánh cửa thành tường gạch.
                HauntedMansion.Audio.AudioManager.Instance?.PlaySfx(HauntedMansion.Audio.SoundId.Sfx_Wall_Seal); // Phát âm thanh bịt tường.
                return true; // Đã xử lý xong cánh cửa này.
            }
        }

        return false; // Phía trước còn trống, chưa có phòng nào kề cận.
    }

    // =========================================================
    // KIỂM TRA HỢP LỆ & HÀM HỖ TRỢ HƯỚNG
    // =========================================================

    // Kiểm tra tổng thể xem phòng xem trước có được phép đặt xuống không (đúng hướng cửa và không chồng phòng khác).
    private bool IsPlacementValid()
    {
        // Không hợp lệ nếu không có phòng xem trước.
        if (previewRoom == null)
            return false;

        // Không hợp lệ nếu phòng chưa xoay có cửa quay đúng hướng đối diện.
        if (!IsRotationValid())
            return false;

        // Không hợp lệ nếu phần thân phòng đang đè chồng lên một phòng đã đặt trước đó.
        if (previewRoom.IsOverlappingPlacedRoom())
            return false;

        return true; // Đáp ứng đủ mọi điều kiện, có thể đặt phòng!
    }

    // Kiểm tra phòng xem trước có cánh cửa quay ngược lại hướng cửa đang mở hay không.
    private bool IsRotationValid()
    {
        // Thiếu phòng xem trước thì coi như hướng xoay không hợp lệ.
        if (previewRoom == null)
            return false;

        DoorDirection requiredDoor = Opposite(entranceDirection); // Tính hướng cửa bắt buộc phải có trên phòng xem trước.
        return previewRoom.GetDoorFacing(requiredDoor) != null; // Hợp lệ nếu tìm thấy ít nhất một cửa khớp hướng đó.
    }

    // Trả về hướng la bàn đối diện với hướng truyền vào (Bắc<->Nam, Đông<->Tây).
    public DoorDirection Opposite(DoorDirection direction)
    {
        switch (direction)
        {
            case DoorDirection.North:
                return DoorDirection.South; // Đối diện hướng Bắc là hướng Nam.
            case DoorDirection.East:
                return DoorDirection.West; // Đối diện hướng Đông là hướng Tây.
            case DoorDirection.South:
                return DoorDirection.North; // Đối diện hướng Nam là hướng Bắc.
            case DoorDirection.West:
                return DoorDirection.East; // Đối diện hướng Tây là hướng Đông.
            default:
                return DoorDirection.North; // Giá trị dự phòng mặc định là hướng Bắc.
        }
    }

    // Chuyển đổi hướng la bàn (DoorDirection) thành vector đơn vị 2D tương ứng.
    public Vector2 DirectionToVector(DoorDirection direction)
    {
        switch (direction)
        {
            case DoorDirection.North:
                return Vector2.up; // Hướng Bắc tương ứng vector lên trên (0, 1).
            case DoorDirection.East:
                return Vector2.right; // Hướng Đông tương ứng vector sang phải (1, 0).
            case DoorDirection.South:
                return Vector2.down; // Hướng Nam tương ứng vector xuống dưới (0, -1).
            case DoorDirection.West:
                return Vector2.left; // Hướng Tây tương ứng vector sang trái (-1, 0).
            default:
                return Vector2.zero; // Mặc định trả về vector không nếu hướng không xác định.
        }
    }
}
