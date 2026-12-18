using UnityEngine;
using UnityEngine.Tilemaps;

public enum WallSlot
{
    North = 0,
    East = 1,
    South = 2,
    West = 3,
    NorthWest = 4,
    NorthEast = 5,
    SouthEast = 6,
    SouthWest = 7
}

/// <summary>
/// Holds the 8 world-oriented 3/4-perspective wall tiles (4 cardinal edges + 4 corners)
/// for a single Haunted Mansion room theme (Strategy A: World-Oriented Wall Reskinning).
/// </summary>
[CreateAssetMenu(fileName = "WallTheme_New", menuName = "Haunted Mansion/Wall Theme")] // Thêm tùy chọn tạo Asset bộ chủ đề tường mới ngay trong menu Unity Editor.
public class WallThemeSO : ScriptableObject // ScriptableObject chứa bộ 8 tile tường định hướng chuẩn theo góc nhìn 3/4.
{
    [Header("Cardinal Walls (World-Oriented 3/4 View)")] // Nhóm 4 tile tường thẳng theo bốn hướng thế giới Bắc, Nam, Đông, Tây.
    public TileBase northWall; // Tile tường cạnh phía Bắc (mép trên phòng theo góc nhìn trên xuống).
    public TileBase southWall; // Tile tường cạnh phía Nam (mép dưới phòng).
    public TileBase eastWall; // Tile tường cạnh phía Đông (mép phải phòng).
    public TileBase westWall; // Tile tường cạnh phía Tây (mép trái phòng).

    [Header("Corner Walls")] // Nhóm 4 tile góc tường giúp ghép liền mạch bốn góc căn phòng.
    public TileBase northWestCorner; // Tile góc tường hướng Tây Bắc (góc trên bên trái phòng).
    public TileBase northEastCorner; // Tile góc tường hướng Đông Bắc (góc trên bên phải phòng).
    public TileBase southWestCorner; // Tile góc tường hướng Tây Nam (góc dưới bên trái phòng).
    public TileBase southEastCorner; // Tile góc tường hướng Đông Nam (góc dưới bên phải phòng).

    public bool IsComplete => // Thuộc tính kiểm tra bộ chủ đề đã gán đủ cả 8 tile tường chưa.
        northWall != null &&
        southWall != null &&
        eastWall != null &&
        westWall != null &&
        northWestCorner != null &&
        northEastCorner != null &&
        southWestCorner != null &&
        southEastCorner != null;

    public TileBase GetTileForSlot(WallSlot slot)
    {
        switch (slot)
        {
            case WallSlot.North: return northWall;
            case WallSlot.East: return eastWall;
            case WallSlot.South: return southWall;
            case WallSlot.West: return westWall;
            case WallSlot.NorthWest: return northWestCorner;
            case WallSlot.NorthEast: return northEastCorner;
            case WallSlot.SouthEast: return southEastCorner;
            case WallSlot.SouthWest: return southWestCorner;
            default: return northWall;
        }
    }

    /// <summary>
    /// Maps a cell's local perimeter slot to its current world-space slot after
    /// rotating the room clockwise by <paramref name="rotationSteps"/> * 90 degrees.
    /// </summary>
    public static WallSlot RotateSlotClockwise(WallSlot localSlot, int rotationSteps)
    {
        int steps = ((rotationSteps % 4) + 4) % 4;
        int raw = (int)localSlot;
        if (raw < 4)
        {
            return (WallSlot)((raw + steps) % 4);
        }

        int cornerIndex = raw - 4;
        return (WallSlot)(4 + ((cornerIndex + steps) % 4));
    }
}
