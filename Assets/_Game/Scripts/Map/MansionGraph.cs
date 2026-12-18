using System;
using System.Collections.Generic;
using UnityEngine;

public class MansionGraph : MonoBehaviour
{
    public static MansionGraph Instance { get; private set; }

    private readonly List<RoomZone> allRooms = new List<RoomZone>();
    private readonly Dictionary<RoomZone, HashSet<RoomZone>> adjacencyList = new Dictionary<RoomZone, HashSet<RoomZone>>();

    public IReadOnlyList<RoomZone> AllRooms => allRooms;
    public event Action OnGraphChanged;

    public static void SetInstance(MansionGraph instance)
    {
        Instance = instance;
    }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Start()
    {
        RegisterExistingRooms();
    }

    public void ResetAndRegisterExistingRooms()
    {
        allRooms.Clear();
        adjacencyList.Clear();
        RegisterExistingRooms();
    }

    /// <summary>
    /// Registers all starting rooms found in the scene (such as Foyer, Entrance Hall, Grand Hall).
    /// </summary>
    public void RegisterExistingRooms()
    {
        RoomZone[] existingRooms = FindObjectsByType<RoomZone>();
        foreach (var room in existingRooms)
        {
            RegisterRoom(room);
        }

        // Connect starting foyer zones if they are adjacent
        for (int i = 0; i < existingRooms.Length; i++)
        {
            for (int j = i + 1; j < existingRooms.Length; j++)
            {
                if (existingRooms[i].IsSafeFoyerZone && existingRooms[j].IsSafeFoyerZone)
                {
                    // If bounding boxes touch or are within proximity
                    float distance = Vector2.Distance(existingRooms[i].GetCenterPosition(), existingRooms[j].GetCenterPosition());
                    if (distance < 12f)
                    {
                        AddConnection(existingRooms[i], existingRooms[j]);
                    }
                }
            }
        }
    }

    public void RegisterRoom(RoomZone room)
    {
        if (room == null)
            return;

        if (!adjacencyList.ContainsKey(room))
        {
            adjacencyList[room] = new HashSet<RoomZone>();
            if (!allRooms.Contains(room))
            {
                allRooms.Add(room);
            }
            Debug.Log($"[MansionGraph] Registered room: {room.roomName}");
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
            OnGraphChanged?.Invoke();
        }
    }

    public HashSet<RoomZone> GetNeighbors(RoomZone room)
    {
        if (room != null && adjacencyList.TryGetValue(room, out var neighbors))
        {
            return neighbors;
        }
        return new HashSet<RoomZone>();
    }

    /// <summary>
    /// Shortest path between two rooms using BFS.
    /// </summary>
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

        bool found = false;
        while (queue.Count > 0)
        {
            RoomZone current = queue.Dequeue();
            if (current == goal)
            {
                found = true;
                break;
            }

            foreach (RoomZone neighbor in GetNeighbors(current))
            {
                if (!visited.Contains(neighbor))
                {
                    visited.Add(neighbor);
                    cameFrom[neighbor] = current;
                    queue.Enqueue(neighbor);
                }
            }
        }

        if (!found)
            return new List<RoomZone>();

        List<RoomZone> path = new List<RoomZone>();
        RoomZone curr = goal;
        while (curr != null)
        {
            path.Add(curr);
            if (curr == start)
                break;
            cameFrom.TryGetValue(curr, out curr);
        }

        path.Reverse();
        return path;
    }

    /// <summary>
    /// Finds the room with the greatest BFS distance from the start room.
    /// Used for spawning Ghost at the furthest room in the mansion.
    /// </summary>
    public RoomZone GetFurthestRoom(RoomZone start)
    {
        if (start == null || allRooms.Count == 0)
            return start;

        Queue<RoomZone> queue = new Queue<RoomZone>();
        Dictionary<RoomZone, int> distances = new Dictionary<RoomZone, int>();

        queue.Enqueue(start);
        distances[start] = 0;

        RoomZone furthest = start;
        int maxDist = 0;

        while (queue.Count > 0)
        {
            RoomZone current = queue.Dequeue();
            int currentDist = distances[current];

            if (currentDist > maxDist)
            {
                maxDist = currentDist;
                furthest = current;
            }

            foreach (RoomZone neighbor in GetNeighbors(current))
            {
                if (!distances.ContainsKey(neighbor))
                {
                    distances[neighbor] = currentDist + 1;
                    queue.Enqueue(neighbor);
                }
            }
        }

        Debug.Log($"[MansionGraph] Furthest room from '{start.roomName}' is '{furthest.roomName}' (Distance: {maxDist} rooms)");
        return furthest;
    }

    /// <summary>
    /// Pushes the monster back 2 rooms, actively avoiding the player's room.
    /// Returns the new destination room and sets isDeadEnd to true if the retreat room has no further exit.
    /// </summary>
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

            foreach (var n in neighbors)
            {
                // Cannot retreat into player's room
                if (n == playerRoom)
                    continue;

                // Never return to the room just left, even when it is the only exit.
                if (n == previous)
                    continue;

                float dist = Vector2.Distance(n.GetCenterPosition(), playerRoom.GetCenterPosition());
                if (dist > maxDistFromPlayer)
                {
                    maxDistFromPlayer = dist;
                    bestNext = n;
                }
            }

            if (bestNext == null)
            {
                // Dead end reached early during retreat
                isDeadEnd = true;
                break;
            }

            previous = destination;
            destination = bestNext;
        }

        // Check if the final retreat room has no further exits (dead end)
        HashSet<RoomZone> finalNeighbors = GetNeighbors(destination);
        if (finalNeighbors.Count <= 1)
        {
            isDeadEnd = true;
        }

        Debug.Log($"[MansionGraph] Monster pushed back from '{currentRoom.roomName}' to '{destination.roomName}'. Dead-end stun: {isDeadEnd}");
        return destination;
    }

    /// <summary>
    /// Returns shortest BFS room distance between two connected rooms.
    /// Returns 0 if same room, or -1 if unreachable.
    /// </summary>
    public int GetRoomDistance(RoomZone start, RoomZone goal)
    {
        if (start == null || goal == null)
            return -1;
        if (start == goal)
            return 0;

        List<RoomZone> path = FindShortestPath(start, goal);
        return path != null && path.Count >= 2 ? path.Count - 1 : -1;
    }

    /// <summary>
    /// Checks whether toRoom lies on a straight horizontal or vertical line from fromRoom
    /// within maxRoomDistance (1..maxRoomDistance rooms away), with every intermediate room
    /// placed AND connected through open doors (no walls/gaps blocking line of sight).
    /// </summary>
    public bool TryGetStraightLineOfSight(
        RoomZone fromRoom,
        RoomZone toRoom,
        int maxRoomDistance,
        out int roomDistance,
        out Vector2Int cardinalDirection)
    {
        roomDistance = 0;
        cardinalDirection = Vector2Int.zero;

        if (fromRoom == null || toRoom == null || fromRoom == toRoom || maxRoomDistance <= 0)
            return false;

        Vector2Int[] axes =
        {
            new Vector2Int(1, 0),
            new Vector2Int(-1, 0),
            new Vector2Int(0, 1),
            new Vector2Int(0, -1)
        };

        foreach (Vector2Int axis in axes)
        {
            RoomZone current = fromRoom;
            for (int step = 1; step <= maxRoomDistance; step++)
            {
                RoomZone next = FindConnectedNeighborInDirection(current, axis);
                if (next == null)
                    break;

                if (next == toRoom)
                {
                    roomDistance = step;
                    cardinalDirection = axis;
                    return true;
                }

                current = next;
            }
        }

        return false;
    }

    private RoomZone FindConnectedNeighborInDirection(RoomZone origin, Vector2Int axis)
    {
        if (origin == null)
            return null;

        Vector2 originCenter = origin.GetCenterPosition();
        RoomZone bestMatch = null;
        float bestDist = float.MaxValue;

        foreach (RoomZone neighbor in GetNeighbors(origin))
        {
            if (neighbor == null)
                continue;

            Vector2 delta = neighbor.GetCenterPosition() - originCenter;
            bool aligned;
            float primaryDist;

            if (axis.x != 0)
            {
                aligned = (delta.x * axis.x) >= 3.0f && Mathf.Abs(delta.y) <= 2.5f;
                primaryDist = Mathf.Abs(delta.x);
            }
            else
            {
                aligned = (delta.y * axis.y) >= 3.0f && Mathf.Abs(delta.x) <= 2.5f;
                primaryDist = Mathf.Abs(delta.y);
            }

            if (aligned && primaryDist < bestDist)
            {
                bestDist = primaryDist;
                bestMatch = neighbor;
            }
        }

        return bestMatch;
    }
}
