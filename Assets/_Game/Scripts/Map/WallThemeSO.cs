using UnityEngine;
using UnityEngine.Tilemaps;

// Định nghĩa 8 vị trí tường trên chu vi phòng (4 cạnh chính và 4 góc) theo thứ tự theo chiều kim đồng hồ.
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

// Chứa bộ 8 tile tường góc nhìn 3/4 định hướng theo thế giới (4 cạnh chính + 4 góc)
// cho một chủ đề phòng duy nhất trong Dinh Thự Ma Ám (Chiến lược A: thay skin tường theo hướng thế giới).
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

    // Trả về tile tương ứng với một vị trí tường (WallSlot) trong bộ chủ đề này.
    public TileBase GetTileForSlot(WallSlot slot)
    {
        // Chọn đúng asset tile theo từng hướng cạnh hoặc góc tường; mặc định trả về tường Bắc.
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

    // Ánh xạ vị trí tường cục bộ của một ô sang vị trí hướng thế giới mới
    // sau khi xoay phòng theo chiều kim đồng hồ một góc bằng rotationSteps * 90 độ.
    public static WallSlot RotateSlotClockwise(WallSlot localSlot, int rotationSteps)
    {
        // Chuẩn hóa số bước xoay về khoảng [0, 3] kể cả khi truyền vào số âm hoặc >= 4.
        int steps = ((rotationSteps % 4) + 4) % 4;
        // Đổi enum sang chỉ số nguyên để tính phép xoay vòng theo mô-đun 4.
        int raw = (int)localSlot;
        // Nhóm 0..3 là 4 cạnh chính: dịch vòng trong 4 hướng Bắc, Đông, Nam, Tây.
        if (raw < 4)
        {
            return (WallSlot)((raw + steps) % 4);
        }

        // Nhóm 4..7 là 4 góc: tách offset góc, xoay vòng 4 góc rồi cộng lại mốc 4.
        int cornerIndex = raw - 4;
        return (WallSlot)(4 + ((cornerIndex + steps) % 4));
    }
}
