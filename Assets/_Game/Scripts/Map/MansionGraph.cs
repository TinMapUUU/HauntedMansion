using System;
using System.Collections.Generic;
using UnityEngine;

// Đồ thị vô hướng quản lý danh sách các phòng đã đặt trong dinh thự, kết nối cửa thông nhau,
// tìm đường ngắn nhất BFS, tính khoảng cách phòng, đẩy lùi quái vật và kiểm tra tầm nhìn thẳng.
public class MansionGraph : MonoBehaviour
{
    public static MansionGraph Instance { get; private set; }

    private readonly List<RoomZone> allRooms = new List<RoomZone>();
    private readonly Dictionary<RoomZone, HashSet<RoomZone>> adjacencyList = new Dictionary<RoomZone, HashSet<RoomZone>>();

    public IReadOnlyList<RoomZone> AllRooms => allRooms;
    public event Action OnGraphChanged;

    // Gán lại Singleton Instance từ bên ngoài (phục vụ kiểm thử hoặc khởi tạo đặc biệt).
    public static void SetInstance(MansionGraph instance)
    {
        Instance = instance;
    }

    // Khởi tạo Singleton cho đồ thị dinh thự và hủy bản sao trùng lặp nếu có.
    private void Awake()
    {
        // Chưa có thực thể nào thì nhận chính đối tượng này làm Instance
        if (Instance == null)
        {
            Instance = this;
        }
        // Đã có thực thể khác thì hủy GameObject trùng để đảm bảo duy nhất
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
    }

    // Giải phóng tham chiếu Singleton khi chính đối tượng này bị phá hủy.
    private void OnDestroy()
    {
        // Chỉ đặt lại null nếu chính đối tượng này đang giữ Instance
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // Quét và đăng ký các phòng có sẵn trong scene ngay khi trò chơi bắt đầu.
    private void Start()
    {
        RegisterExistingRooms();
    }

    // Xóa sạch dữ liệu đồ thị hiện tại rồi quét và đăng ký lại toàn bộ phòng có sẵn trong scene.
    public void ResetAndRegisterExistingRooms()
    {
        // Làm trống danh sách phòng và bảng kề cũ
        allRooms.Clear();
        adjacencyList.Clear();
        // Đăng ký lại các phòng đang tồn tại
        RegisterExistingRooms();
    }

    // Đăng ký tất cả các phòng khởi đầu tìm thấy trong scene (như Sảnh Trước, Đại Sảnh...).
    public void RegisterExistingRooms()
    {
        // Tìm toàn bộ RoomZone đang hiện diện trong scene
        RoomZone[] existingRooms = FindObjectsByType<RoomZone>();
        // Đăng ký từng phòng làm một đỉnh của đồ thị
        foreach (var room in existingRooms)
        {
            RegisterRoom(room);
        }

        // Nối thông các vùng sảnh an toàn ban đầu nếu chúng nằm gần sát nhau
        for (int i = 0; i < existingRooms.Length; i++)
        {
            for (int j = i + 1; j < existingRooms.Length; j++)
            {
                // Chỉ tự động nối hai vùng đều thuộc khu vực sảnh an toàn (Foyer)
                if (existingRooms[i].IsSafeFoyerZone && existingRooms[j].IsSafeFoyerZone)
                {
                    // Kiểm tra khoảng cách tâm giữa hai vùng nếu đủ gần (dưới 12m) thì thêm cạnh nối
                    float distance = Vector2.Distance(existingRooms[i].GetCenterPosition(), existingRooms[j].GetCenterPosition());
                    if (distance < 12f)
                    {
                        AddConnection(existingRooms[i], existingRooms[j]);
                    }
                }
            }
        }
    }

    // Thêm một phòng mới vào đồ thị nếu chưa tồn tại và phát sự kiện OnGraphChanged.
    public void RegisterRoom(RoomZone room)
    {
        // Bỏ qua nếu tham chiếu phòng rỗng
        if (room == null)
            return;

        // Chỉ khởi tạo đỉnh và danh sách kề mới khi phòng chưa từng được đăng ký
        if (!adjacencyList.ContainsKey(room))
        {
            adjacencyList[room] = new HashSet<RoomZone>();
            // Đảm bảo không thêm trùng phòng vào danh sách allRooms
            if (!allRooms.Contains(room))
            {
                allRooms.Add(room);
            }
            Debug.Log($"[MansionGraph] Registered room: {room.roomName}");
            // Báo cho các hệ thống liên quan biết đồ thị vừa có thêm phòng mới
            OnGraphChanged?.Invoke();
        }
    }

    public void ConnectRooms(RoomZone a, RoomZone b) => AddConnection(a, b); // Hàm bọc ngắn gọn gọi AddConnection để nối hai phòng thông nhau.

    public void AddConnection(RoomZone a, RoomZone b) // Hàm thêm cạnh nối hai chiều giữa hai phòng trong đồ thị đường đi.
    {
        if (a == null || b == null || a == b) // Bỏ qua nếu một trong hai phòng rỗng hoặc trùng cùng một phòng.
            return; // Thoát sớm khi dữ liệu phòng đầu vào không hợp lệ.

        RegisterRoom(a); // Đảm bảo phòng thứ nhất đã có nút trong danh sách kề.
        RegisterRoom(b); // Đảm bảo phòng thứ hai đã có nút trong danh sách kề.

        bool addedA = adjacencyList[a].Add(b); // Thêm phòng b vào danh sách hàng xóm kề của phòng a.
        bool addedB = adjacencyList[b].Add(a); // Thêm phòng a vào danh sách hàng xóm của phòng b (đồ thị vô hướng).

        Debug.Log($"[MansionGraph] Connected: '{a.roomName}' <---> '{b.roomName}'"); // In log xác nhận tên hai phòng vừa được nối thông với nhau.
        if (addedA || addedB) // Kiểm tra có kết nối mới thực sự được thêm để phát sự kiện.
        {
            // Thông báo cho các hệ thống lắng nghe rằng cấu trúc liên thông của đồ thị đã đổi
            OnGraphChanged?.Invoke();
        }
    }

    // Trả về tập hợp các phòng kề thông trực tiếp với phòng được hỏi (trả về tập rỗng nếu chưa có).
    public HashSet<RoomZone> GetNeighbors(RoomZone room)
    {
        // Tra cứu danh sách kề nếu phòng hợp lệ và tồn tại trong đồ thị
        if (room != null && adjacencyList.TryGetValue(room, out var neighbors))
        {
            return neighbors;
        }
        // Trả về tập rỗng khi phòng null hoặc chưa được đăng ký
        return new HashSet<RoomZone>();
    }

    public List<RoomZone> FindShortestPath(RoomZone start, RoomZone goal) // Tìm đường đi ngắn nhất giữa hai phòng trên đồ thị dinh thự bằng BFS.
    {
        if (start == null || goal == null) // Kiểm tra phòng xuất phát hoặc phòng đích có bị rỗng hay không.
            return new List<RoomZone>(); // Trả về danh sách rỗng vì không thể tìm đường khi thiếu đầu mút.

        if (start == goal) // Kiểm tra trường hợp điểm xuất phát và điểm đích là cùng một phòng.
            return new List<RoomZone> { start }; // Trả về danh sách chỉ chứa chính phòng đó vì đã ở đích sẵn.

        Queue<RoomZone> queue = new Queue<RoomZone>(); // Khởi tạo hàng đợi phục vụ thuật toán duyệt theo chiều rộng BFS.
        Dictionary<RoomZone, RoomZone> cameFrom = new Dictionary<RoomZone, RoomZone>(); // Từ điển ghi nhớ phòng cha liền trước để truy vết lại đường đi.
        HashSet<RoomZone> visited = new HashSet<RoomZone>(); // Tập hợp đánh dấu các phòng đã duyệt qua nhằm tránh lặp vô tận.

        queue.Enqueue(start); // Đưa phòng xuất phát vào hàng đợi để bắt đầu quá trình tìm kiếm.
        visited.Add(start); // Đánh dấu phòng xuất phát là đã thăm để thuật toán không quay lại.

        // Cờ đánh dấu đã tìm thấy đường tới phòng đích hay chưa
        bool found = false;
        // Lặp duyệt từng lớp phòng theo đúng thứ tự BFS cho đến khi hết hàng đợi
        while (queue.Count > 0)
        {
            // Lấy phòng đầu hàng đợi để xét
            RoomZone current = queue.Dequeue();
            // Đã chạm tới đích thì đánh dấu thành công và ngắt vòng lặp ngay
            if (current == goal)
            {
                found = true;
                break;
            }

            // Duyệt qua toàn bộ các phòng kề thông với phòng hiện tại
            foreach (RoomZone neighbor in GetNeighbors(current))
            {
                // Chỉ xếp hàng những phòng chưa từng ghé qua
                if (!visited.Contains(neighbor))
                {
                    visited.Add(neighbor);
                    cameFrom[neighbor] = current;
                    queue.Enqueue(neighbor);
                }
            }
        }

        // Nếu không tồn tại đường nối tới đích thì trả về danh sách rỗng
        if (!found)
            return new List<RoomZone>();

        // Truy vết ngược từ đích về phòng xuất phát dựa trên từ điển cameFrom
        List<RoomZone> path = new List<RoomZone>();
        RoomZone curr = goal;
        while (curr != null)
        {
            path.Add(curr);
            // Dừng lại ngay khi đã quay về đúng phòng xuất phát
            if (curr == start)
                break;
            cameFrom.TryGetValue(curr, out curr);
        }

        // Đảo ngược danh sách để được lộ trình đúng chiều từ start đến goal
        path.Reverse();
        return path;
    }

    // Tìm phòng có khoảng cách BFS xa nhất so với phòng xuất phát.
    // Thường dùng để xác định nơi xuất hiện của Boss Ác Linh ở xa người chơi nhất trong dinh thự.
    public RoomZone GetFurthestRoom(RoomZone start)
    {
        // Trả về chính phòng start nếu đầu vào null hoặc đồ thị chưa có phòng nào
        if (start == null || allRooms.Count == 0)
            return start;

        // Khởi tạo hàng đợi BFS và từ điển lưu khoảng cách theo số bước phòng
        Queue<RoomZone> queue = new Queue<RoomZone>();
        Dictionary<RoomZone, int> distances = new Dictionary<RoomZone, int>();

        queue.Enqueue(start);
        distances[start] = 0;

        // Biến theo dõi phòng xa nhất và độ dài lớn nhất tìm được
        RoomZone furthest = start;
        int maxDist = 0;

        // Duyệt BFS qua toàn bộ thành phần liên thông xuất phát từ start
        while (queue.Count > 0)
        {
            RoomZone current = queue.Dequeue();
            int currentDist = distances[current];

            // Cập nhật kết quả nếu tìm được phòng có khoảng cách lớn hơn kỷ lục hiện tại
            if (currentDist > maxDist)
            {
                maxDist = currentDist;
                furthest = current;
            }

            // Đưa các phòng kề chưa đo khoảng cách vào hàng đợi với khoảng cách tăng thêm 1
            foreach (RoomZone neighbor in GetNeighbors(current))
            {
                if (!distances.ContainsKey(neighbor))
                {
                    distances[neighbor] = currentDist + 1;
                    queue.Enqueue(neighbor);
                }
            }
        }

        // Ghi log phòng xa nhất cùng số phòng cách biệt rồi trả về kết quả
        Debug.Log($"[MansionGraph] Furthest room from '{start.roomName}' is '{furthest.roomName}' (Distance: {maxDist} rooms)");
        return furthest;
    }

    public RoomZone PushMonsterBack(RoomZone currentRoom, RoomZone playerRoom, int steps, out bool isDeadEnd) // Tính phòng đích khi đẩy lùi quái vật ra xa người chơi theo số bước.
    {
        isDeadEnd = false; // Khởi tạo cờ báo quái bị dồn vào ngõ cụt mặc định là sai.
        if (currentRoom == null) // Kiểm tra phòng hiện tại của quái vật có bị rỗng hay không.
            return null; // Trả về null nếu không xác định được phòng đứng ban đầu.

        RoomZone destination = currentRoom; // Bắt đầu hành trình đẩy lùi từ chính phòng hiện tại của quái.
        RoomZone previous = playerRoom; // Lưu phòng vừa rời khỏi để tránh quái bị đẩy quay ngược lại phía người chơi.

        for (int step = 0; step < steps; step++) // Lặp từng bước tương ứng với số phòng quái vật bị đẩy lùi.
        {
            HashSet<RoomZone> neighbors = GetNeighbors(destination); // Lấy danh sách các phòng kề thông cửa với vị trí đang xét.
            RoomZone bestNext = null; // Biến tạm lưu phòng kế tiếp tối ưu nhất giúp quái lùi xa hơn.
            float maxDistFromPlayer = -1f; // Lưu khoảng cách xa người chơi nhất tìm được, khởi tạo bằng âm một.

            // Duyệt tất cả các phòng hàng xóm để chọn phòng nằm xa người chơi nhất
            foreach (var n in neighbors)
            {
                // Không được phép đẩy lùi ngược vào phòng đang có người chơi
                if (n == playerRoom)
                    continue;

                // Không bao giờ quay lại đúng phòng vừa rời khỏi, kể cả khi đó là lối thoát duy nhất
                if (n == previous)
                    continue;

                // So sánh khoảng cách tâm phòng tới phòng người chơi để ưu tiên đẩy xa tối đa
                float dist = Vector2.Distance(n.GetCenterPosition(), playerRoom.GetCenterPosition());
                if (dist > maxDistFromPlayer)
                {
                    maxDistFromPlayer = dist;
                    bestNext = n;
                }
            }

            // Nếu không còn hướng nào để lùi tiếp thì quái chạm ngõ cụt sớm và dừng vòng lặp
            if (bestNext == null)
            {
                isDeadEnd = true;
                break;
            }

            // Tiến sang phòng lùi mới và cập nhật phòng vừa đi qua
            previous = destination;
            destination = bestNext;
        }

        // Kiểm tra phòng dừng chân cuối cùng có tối đa 1 lối ra (ngõ cụt) hay không để kích hoạt choáng
        HashSet<RoomZone> finalNeighbors = GetNeighbors(destination);
        if (finalNeighbors.Count <= 1)
        {
            isDeadEnd = true;
        }

        // Ghi log phòng cũ, phòng bị đẩy tới và trạng thái choáng ngõ cụt rồi trả về phòng đích
        Debug.Log($"[MansionGraph] Monster pushed back from '{currentRoom.roomName}' to '{destination.roomName}'. Dead-end stun: {isDeadEnd}");
        return destination;
    }

    // Trả về khoảng cách số phòng ngắn nhất theo BFS giữa hai phòng đã nối thông.
    // Trả về 0 nếu cùng phòng, hoặc -1 nếu không thể đi tới nhau.
    public int GetRoomDistance(RoomZone start, RoomZone goal)
    {
        // Thiếu một trong hai phòng thì không xác định được khoảng cách
        if (start == null || goal == null)
            return -1;
        // Cùng một phòng thì khoảng cách bằng 0
        if (start == goal)
            return 0;

        // Tìm đường ngắn nhất BFS; số cạnh bằng số đỉnh trừ 1
        List<RoomZone> path = FindShortestPath(start, goal);
        return path != null && path.Count >= 2 ? path.Count - 1 : -1;
    }

    // Kiểm tra phòng toRoom có nằm trên đường thẳng ngang hoặc dọc tính từ fromRoom trong giới hạn maxRoomDistance hay không,
    // đảm bảo mọi phòng trung gian đều đã đặt và nối thông bằng cửa mở (không bị tường/khoảng trống chắn tầm nhìn).
    public bool TryGetStraightLineOfSight(
        RoomZone fromRoom,
        RoomZone toRoom,
        int maxRoomDistance,
        out int roomDistance,
        out Vector2Int cardinalDirection)
    {
        // Khởi tạo giá trị đầu ra mặc định trước khi dò
        roomDistance = 0;
        cardinalDirection = Vector2Int.zero;

        // Từ chối nếu thiếu phòng, hai phòng trùng nhau hoặc giới hạn tầm bắn không dương
        if (fromRoom == null || toRoom == null || fromRoom == toRoom || maxRoomDistance <= 0)
            return false;

        // Khai báo 4 hướng chính: phải, trái, lên, xuống
        Vector2Int[] axes =
        {
            new Vector2Int(1, 0),
            new Vector2Int(-1, 0),
            new Vector2Int(0, 1),
            new Vector2Int(0, -1)
        };

        // Lần lượt bắn tia logic theo từng hướng chính
        foreach (Vector2Int axis in axes)
        {
            RoomZone current = fromRoom;
            // Tiến tối đa maxRoomDistance bước theo từng hướng
            for (int step = 1; step <= maxRoomDistance; step++)
            {
                // Tìm phòng kề đã nối cửa nằm đúng theo hướng axis
                RoomZone next = FindConnectedNeighborInDirection(current, axis);
                // Bị ngắt kết nối hoặc không có phòng theo hướng này thì dừng dò nhánh hiện tại
                if (next == null)
                    break;

                // Trùng với phòng mục tiêu thì ghi nhận khoảng cách, hướng và trả về true
                if (next == toRoom)
                {
                    roomDistance = step;
                    cardinalDirection = axis;
                    return true;
                }

                // Chuyển sang phòng tiếp theo để dò tiếp tầm nhìn thẳng
                current = next;
            }
        }

        // Không tìm thấy tầm nhìn thẳng hợp lệ trên cả 4 hướng
        return false;
    }

    // Tìm phòng hàng xóm đã nối cửa nằm thẳng hàng gần nhất theo trục hướng chỉ định (ngang hoặc dọc).
    private RoomZone FindConnectedNeighborInDirection(RoomZone origin, Vector2Int axis)
    {
        // Bỏ qua nếu phòng gốc không tồn tại
        if (origin == null)
            return null;

        // Lưu tâm phòng gốc và các biến theo dõi ứng viên thẳng hàng gần nhất
        Vector2 originCenter = origin.GetCenterPosition();
        RoomZone bestMatch = null;
        float bestDist = float.MaxValue;

        // Duyệt qua tất cả các phòng đang nối thông trực tiếp với phòng gốc
        foreach (RoomZone neighbor in GetNeighbors(origin))
        {
            if (neighbor == null)
                continue;

            // Tính độ lệch tọa độ tâm giữa phòng hàng xóm và phòng gốc
            Vector2 delta = neighbor.GetCenterPosition() - originCenter;
            bool aligned;
            float primaryDist;

            // Kiểm tra độ thẳng hàng trên trục ngang X (cùng chiều trục và lệch Y nhỏ)
            if (axis.x != 0)
            {
                aligned = (delta.x * axis.x) >= 3.0f && Mathf.Abs(delta.y) <= 2.5f;
                primaryDist = Mathf.Abs(delta.x);
            }
            // Kiểm tra độ thẳng hàng trên trục dọc Y (cùng chiều trục và lệch X nhỏ)
            else
            {
                aligned = (delta.y * axis.y) >= 3.0f && Mathf.Abs(delta.x) <= 2.5f;
                primaryDist = Mathf.Abs(delta.y);
            }

            // Giữ lại phòng thẳng hàng có khoảng cách dọc trục nhỏ nhất
            if (aligned && primaryDist < bestDist)
            {
                bestDist = primaryDist;
                bestMatch = neighbor;
            }
        }

        // Trả về phòng phù hợp nhất (hoặc null nếu không có phòng nào theo hướng đó)
        return bestMatch;
    }
}
