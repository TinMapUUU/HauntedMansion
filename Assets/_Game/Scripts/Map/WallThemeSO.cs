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
[CreateAssetMenu(fileName = "WallTheme_New", menuName = "Haunted Mansion/Wall Theme")]
public class WallThemeSO : ScriptableObject
{
    [Header("Cardinal Walls (World-Oriented 3/4 View)")]
    public TileBase northWall;
    public TileBase southWall;
    public TileBase eastWall;
    public TileBase westWall;

    [Header("Corner Walls")]
    public TileBase northWestCorner;
    public TileBase northEastCorner;
    public TileBase southWestCorner;
    public TileBase southEastCorner;

    public bool IsComplete =>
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
