using System.Collections.Generic;
using UnityEngine;

public class MansionGraph : MonoBehaviour
{
    public static MansionGraph Instance { get; private set; }

    private readonly List<RoomZone> allRooms = new List<RoomZone>();
    private readonly Dictionary<RoomZone, HashSet<RoomZone>> adjacencyList = new Dictionary<RoomZone, HashSet<RoomZone>>();

    public IReadOnlyList<RoomZone> AllRooms => allRooms;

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
        }
    }

    public void ConnectRooms(RoomZone a, RoomZone b) => AddConnection(a, b);

    public void AddConnection(RoomZone a, RoomZone b)
    {
        if (a == null || b == null || a == b)
            return;

        RegisterRoom(a);
        RegisterRoom(b);

        adjacencyList[a].Add(b);
        adjacencyList[b].Add(a);

        Debug.Log($"[MansionGraph] Connected: '{a.roomName}' <---> '{b.roomName}'");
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
    public List<RoomZone> FindShortestPath(RoomZone start, RoomZone goal)
    {
        if (start == null || goal == null)
            return new List<RoomZone>();

        if (start == goal)
            return new List<RoomZone> { start };

        Queue<RoomZone> queue = new Queue<RoomZone>();
        Dictionary<RoomZone, RoomZone> cameFrom = new Dictionary<RoomZone, RoomZone>();
        HashSet<RoomZone> visited = new HashSet<RoomZone>();

        queue.Enqueue(start);
        visited.Add(start);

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
    public RoomZone PushMonsterBack(RoomZone currentRoom, RoomZone playerRoom, int steps, out bool isDeadEnd)
    {
        isDeadEnd = false;
        if (currentRoom == null)
            return null;

        RoomZone destination = currentRoom;
        RoomZone previous = playerRoom;

        for (int step = 0; step < steps; step++)
        {
            HashSet<RoomZone> neighbors = GetNeighbors(destination);
            RoomZone bestNext = null;
            float maxDistFromPlayer = -1f;

            foreach (var n in neighbors)
            {
                // Cannot retreat into player's room
                if (n == playerRoom)
                    continue;

                // Prefer not to backtrack immediately in the same push
                if (n == previous && neighbors.Count > 1)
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
}
