using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Strategy A (World-Oriented Wall Reskinning):
/// When a RoomPiece rotates by 90-degree clockwise steps, each occupied perimeter cell
/// on Tilemap_Walls is swapped to the WallThemeSO tile matching its NEW world-facing direction
/// and given a counter-rotation tile transform matrix (+90 * steps) so 3/4-perspective wall art
/// always renders upright in world space while door openings stay untouched.
/// </summary>
public class WorldOrientedWallReskin : MonoBehaviour // Lớp tự động đổi sprite tường theo đúng hướng Bắc Nam Đông Tây sau khi xoay phòng.
{
    [SerializeField] private WallThemeSO wallTheme; // Tham chiếu đến dữ liệu bộ sprite tường theo bốn hướng của phòng.
    [SerializeField] private Tilemap wallTilemap; // Tham chiếu đến Tilemap chứa các ô tường cần thay đổi hình ảnh.

    private struct PerimeterCell // Cấu trúc lưu tọa độ một ô tường viền kèm vị trí hướng gốc ban đầu.
    {
        public Vector3Int position; // Tọa độ ô lưới của viên gạch tường nằm trên Tilemap.
        public WallSlot localSlot; // Hướng gốc ban đầu (Trên, Dưới, Trái, Phải) của ô tường trước khi xoay.
    }

    private readonly List<PerimeterCell> cachedPerimeterCells = new List<PerimeterCell>(); // Danh sách lưu cache các ô tường viền để không phải quét lại nhiều lần.
    private bool cacheBuilt = false; // Cờ đánh dấu danh sách các ô tường viền đã được quét và lưu chưa.
    private int lastAppliedRotationSteps = -1; // Lưu góc xoay gần nhất đã áp dụng để tránh vẽ lại tường dư thừa.

    public WallThemeSO WallTheme => wallTheme;
    public Tilemap WallTilemap => wallTilemap;
    public int LastAppliedRotationSteps => lastAppliedRotationSteps;

    public void Configure(WallThemeSO theme, Tilemap tilemap = null)
    {
        wallTheme = theme;
        if (tilemap != null)
            wallTilemap = tilemap;
        cacheBuilt = false;
        lastAppliedRotationSteps = -1;
    }

    public void InvalidateCache()
    {
        cacheBuilt = false;
    }

    private void Awake()
    {
        SyncFromTransformRotation();
    }

    /// <summary>
    /// Synchronizes rotation steps from the room's current Z Euler rotation and
    /// applies world-oriented wall reskinning if rotated (safe regardless of Awake order).
    /// </summary>
    public void SyncFromTransformRotation()
    {
        EnsureReferences();
        if (wallTheme == null || wallTilemap == null)
            return;

        RoomPiece piece = GetComponent<RoomPiece>();
        int initialSteps = piece != null
            ? piece.SyncRotationStepsFromTransform()
            : RoomPiece.ComputeRotationStepsFromEulerZ(transform.eulerAngles.z);

        if (initialSteps != 0)
        {
            ApplyForRotationSteps(initialSteps);
        }
    }

    public void ApplyForRotationSteps(int rotationSteps)
    {
        EnsureReferences();
        if (wallTheme == null || wallTilemap == null)
            return;

        if (!cacheBuilt)
            BuildPerimeterCache();

        int steps = ((rotationSteps % 4) + 4) % 4;
        Matrix4x4 counterRotationMatrix = Matrix4x4.TRS(
            Vector3.zero,
            Quaternion.Euler(0f, 0f, 90f * steps),
            Vector3.one
        );

        for (int i = 0; i < cachedPerimeterCells.Count; i++)
        {
            PerimeterCell cell = cachedPerimeterCells[i];
            WallSlot worldSlot = WallThemeSO.RotateSlotClockwise(cell.localSlot, steps);
            TileBase targetTile = wallTheme.GetTileForSlot(worldSlot);
            if (targetTile == null)
                continue;

            wallTilemap.SetTile(cell.position, targetTile);
            wallTilemap.RemoveTileFlags(cell.position, TileFlags.LockTransform);
            wallTilemap.SetTransformMatrix(cell.position, counterRotationMatrix);
        }

        TilemapCollider2D tilemapCollider = wallTilemap.GetComponent<TilemapCollider2D>();
        if (tilemapCollider != null && tilemapCollider.enabled)
        {
            tilemapCollider.ProcessTilemapChanges();
        }

        lastAppliedRotationSteps = steps;
    }

    private void EnsureReferences()
    {
        if (wallTilemap != null)
            return;

        Tilemap[] tilemaps = GetComponentsInChildren<Tilemap>(true);
        foreach (Tilemap tm in tilemaps)
        {
            if (tm != null && tm.name == "Tilemap_Walls")
            {
                wallTilemap = tm;
                break;
            }
        }
    }

    private void BuildPerimeterCache()
    {
        cachedPerimeterCells.Clear();
        if (wallTilemap == null)
            return;

        wallTilemap.CompressBounds();
        BoundsInt bounds = wallTilemap.cellBounds;

        int minX = int.MaxValue;
        int maxX = int.MinValue;
        int minY = int.MaxValue;
        int maxY = int.MinValue;
        List<Vector3Int> occupiedCells = new List<Vector3Int>();

        for (int y = bounds.yMin; y < bounds.yMax; y++)
        {
            for (int x = bounds.xMin; x < bounds.xMax; x++)
            {
                Vector3Int pos = new Vector3Int(x, y, 0);
                if (wallTilemap.GetTile(pos) != null)
                {
                    occupiedCells.Add(pos);
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
        }

        if (occupiedCells.Count == 0)
        {
            cacheBuilt = true;
            return;
        }

        // Fall back to standard 14x14 room perimeter bounds if the tilemap only contains a single row/column.
        if (minX >= maxX || minY >= maxY)
        {
            minX = -7;
            maxX = 6;
            minY = -7;
            maxY = 6;
        }

        for (int i = 0; i < occupiedCells.Count; i++)
        {
            Vector3Int pos = occupiedCells[i];
            if (TryClassifyPerimeterCell(pos.x, pos.y, minX, maxX, minY, maxY, out WallSlot slot))
            {
                cachedPerimeterCells.Add(new PerimeterCell
                {
                    position = pos,
                    localSlot = slot
                });
            }
        }

        cacheBuilt = true;
    }

    public static bool TryClassifyPerimeterCell(
        int x, int y,
        int minX, int maxX, int minY, int maxY,
        out WallSlot slot)
    {
        bool isWest = x == minX;
        bool isEast = x == maxX;
        bool isSouth = y == minY;
        bool isNorth = y == maxY;

        if (isWest && isNorth)
        {
            slot = WallSlot.NorthWest;
            return true;
        }
        if (isEast && isNorth)
        {
            slot = WallSlot.NorthEast;
            return true;
        }
        if (isEast && isSouth)
        {
            slot = WallSlot.SouthEast;
            return true;
        }
        if (isWest && isSouth)
        {
            slot = WallSlot.SouthWest;
            return true;
        }
        if (isNorth)
        {
            slot = WallSlot.North;
            return true;
        }
        if (isEast)
        {
            slot = WallSlot.East;
            return true;
        }
        if (isSouth)
        {
            slot = WallSlot.South;
            return true;
        }
        if (isWest)
        {
            slot = WallSlot.West;
            return true;
        }

        slot = WallSlot.North;
        return false;
    }
}
