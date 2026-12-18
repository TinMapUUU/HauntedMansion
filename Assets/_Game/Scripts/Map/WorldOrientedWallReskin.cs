using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Chiến lược A (Đổi ảnh tường theo hướng thế giới thực):
// Khi một RoomPiece xoay theo từng nấc 90 độ theo chiều kim đồng hồ, mỗi ô viền trên Tilemap_Walls
// sẽ được thay bằng ô WallThemeSO khớp với hướng MỚI trong thế giới và xoay ngược lại (+90 * steps)
// để tranh tường góc nhìn 3/4 luôn đứng thẳng đúng chiều mà vẫn giữ nguyên các lối cửa mở.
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

    public WallThemeSO WallTheme => wallTheme; // Thuộc tính đọc bộ chủ đề tường đang sử dụng.
    public Tilemap WallTilemap => wallTilemap; // Thuộc tính đọc Tilemap tường hiện tại.
    public int LastAppliedRotationSteps => lastAppliedRotationSteps; // Thuộc tính đọc số bước xoay 90 độ đã áp dụng gần nhất.

    // Gán cấu hình bộ sprite tường và Tilemap (nếu có), đồng thời làm mới cache để áp dụng lại từ đầu.
    public void Configure(WallThemeSO theme, Tilemap tilemap = null)
    {
        wallTheme = theme; // Lưu chủ đề tường mới
        // Chỉ ghi đè Tilemap khi tham số truyền vào không null
        if (tilemap != null)
            wallTilemap = tilemap;
        // Xóa trạng thái cache và bước xoay cũ để lần sau buộc quét và vẽ lại
        cacheBuilt = false;
        lastAppliedRotationSteps = -1;
    }

    // Đánh dấu bộ nhớ đệm các ô tường viền cần được quét lại ở lần áp dụng tiếp theo.
    public void InvalidateCache()
    {
        cacheBuilt = false; // Bắt buộc BuildPerimeterCache() chạy lại
    }

    // Khởi chạy Awake để đồng bộ giao diện tường ngay khi phòng được sinh ra.
    private void Awake()
    {
        SyncFromTransformRotation(); // Áp dụng sprite tường theo góc xoay Z hiện tại của Transform
    }

    // Đồng bộ số bước xoay từ góc Euler Z hiện tại của phòng và áp dụng đổi sprite tường theo hướng thế giới
    // nếu phòng đang bị xoay (an toàn bất kể thứ tự chạy Awake của các script).
    public void SyncFromTransformRotation()
    {
        // Đảm bảo đã có tham chiếu tới Tilemap_Walls
        EnsureReferences();
        // Thiếu chủ đề tường hoặc Tilemap thì không thể đổi ảnh tường
        if (wallTheme == null || wallTilemap == null)
            return;

        // Lấy RoomPiece nếu có để đồng bộ luôn bộ đếm xoay trên RoomPiece; nếu không thì tính trực tiếp từ góc Z
        RoomPiece piece = GetComponent<RoomPiece>();
        int initialSteps = piece != null
            ? piece.SyncRotationStepsFromTransform()
            : RoomPiece.ComputeRotationStepsFromEulerZ(transform.eulerAngles.z);

        // Nếu phòng đã xoay khác góc mặc định (khác 0) thì đổi lại tường theo đúng hướng thế giới
        if (initialSteps != 0)
        {
            ApplyForRotationSteps(initialSteps);
        }
    }

    // Thay đổi tile và ma trận xoay ngược cho toàn bộ ô tường viền ứng với số bước xoay 90 độ theo chiều kim đồng hồ.
    public void ApplyForRotationSteps(int rotationSteps)
    {
        // Bảo đảm tham chiếu wallTilemap đã sẵn sàng
        EnsureReferences();
        // Thoát sớm nếu thiếu dữ liệu chủ đề hoặc Tilemap
        if (wallTheme == null || wallTilemap == null)
            return;

        // Quét và lưu danh sách các ô viền nếu cache chưa được xây
        if (!cacheBuilt)
            BuildPerimeterCache();

        // Chuẩn hóa số bước xoay về khoảng [0..3] ngay cả khi truyền số âm
        int steps = ((rotationSteps % 4) + 4) % 4;
        // Tạo ma trận xoay ngược +90° * steps quanh trục Z để giữ tranh tường luôn đứng thẳng
        Matrix4x4 counterRotationMatrix = Matrix4x4.TRS(
            Vector3.zero,
            Quaternion.Euler(0f, 0f, 90f * steps),
            Vector3.one
        );

        // Duyệt qua từng ô tường viền đã lưu cache để thay đúng tile theo hướng mới
        for (int i = 0; i < cachedPerimeterCells.Count; i++)
        {
            PerimeterCell cell = cachedPerimeterCells[i];
            // Tính hướng thực tế trên bản đồ sau khi xoay localSlot theo chiều kim đồng hồ steps lần
            WallSlot worldSlot = WallThemeSO.RotateSlotClockwise(cell.localSlot, steps);
            // Lấy tile đồ họa tương ứng với hướng mới trong bộ chủ đề
            TileBase targetTile = wallTheme.GetTileForSlot(worldSlot);
            // Nếu hướng đó chưa gán tile thì bỏ qua để không làm mất ô tường hiện có
            if (targetTile == null)
                continue;

            // Đặt tile mới, gỡ cờ khóa Transform và gán ma trận xoay ngược để sprite hiển thị thẳng đứng
            wallTilemap.SetTile(cell.position, targetTile);
            wallTilemap.RemoveTileFlags(cell.position, TileFlags.LockTransform);
            wallTilemap.SetTransformMatrix(cell.position, counterRotationMatrix);
        }

        // Cập nhật lại hình dạng collider của Tilemap nếu có và đang bật
        TilemapCollider2D tilemapCollider = wallTilemap.GetComponent<TilemapCollider2D>();
        if (tilemapCollider != null && tilemapCollider.enabled)
        {
            tilemapCollider.ProcessTilemapChanges();
        }

        // Lưu lại bước xoay vừa áp dụng xong
        lastAppliedRotationSteps = steps;
    }

    // Tự tìm Tilemap con tên "Tilemap_Walls" nếu chưa được gán sẵn trong Inspector.
    private void EnsureReferences()
    {
        // Đã có tham chiếu thì bỏ qua
        if (wallTilemap != null)
            return;

        // Quét cả các GameObject con đang ẩn để tìm đúng Tilemap tường
        Tilemap[] tilemaps = GetComponentsInChildren<Tilemap>(true);
        foreach (Tilemap tm in tilemaps)
        {
            if (tm != null && tm.name == "Tilemap_Walls")
            {
                wallTilemap = tm;
                break; // Dừng vòng lặp ngay khi tìm thấy
            }
        }
    }

    // Quét Tilemap tường để xác định khung bao phòng và lưu cache tất cả các ô tường nằm trên viền chu vi.
    private void BuildPerimeterCache()
    {
        // Xóa dữ liệu cache cũ trước khi quét lại
        cachedPerimeterCells.Clear();
        if (wallTilemap == null)
            return;

        // Thu gọn vùng giới hạn Tilemap sát với các ô thực sự có tile
        wallTilemap.CompressBounds();
        BoundsInt bounds = wallTilemap.cellBounds;

        // Khởi tạo giá trị biên cực trị để tìm min/max tọa độ có gạch tường
        int minX = int.MaxValue;
        int maxX = int.MinValue;
        int minY = int.MaxValue;
        int maxY = int.MinValue;
        List<Vector3Int> occupiedCells = new List<Vector3Int>();

        // Quét toàn bộ lưới trong cellBounds để thu thập mọi ô đang có tile tường và cập nhật khung bao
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

        // Nếu không có viên gạch nào thì vẫn đánh dấu cache đã dựng rồi thoát
        if (occupiedCells.Count == 0)
        {
            cacheBuilt = true;
            return;
        }

        // Dùng khung viền chuẩn của phòng 14x14 nếu Tilemap chỉ có duy nhất một hàng hoặc một cột.
        if (minX >= maxX || minY >= maxY)
        {
            minX = -7;
            maxX = 6;
            minY = -7;
            maxY = 6;
        }

        // Phân loại từng ô đã chiếm chỗ xem có nằm trên 4 cạnh/4 góc viền không và lưu vào cache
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

        // Đánh dấu đã hoàn tất dựng cache để các lần đổi hướng sau dùng lại ngay
        cacheBuilt = true;
    }

    // Kiểm tra tọa độ (x, y) có nằm trên chu vi (minX..maxX, minY..maxY) hay không và trả về hướng WallSlot tương ứng.
    public static bool TryClassifyPerimeterCell(
        int x, int y,
        int minX, int maxX, int minY, int maxY,
        out WallSlot slot)
    {
        // Xác định ô có chạm cạnh Tây, Đông, Nam hoặc Bắc không
        bool isWest = x == minX;
        bool isEast = x == maxX;
        bool isSouth = y == minY;
        bool isNorth = y == maxY;

        // Ưu tiên xét 4 góc trước vì góc chạm cùng lúc 2 cạnh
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
        // Tiếp theo xét 4 cạnh thẳng Bắc, Đông, Nam, Tây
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

        // Ô nằm bên trong phòng, không thuộc đường viền: gán giá trị mặc định và trả về false
        slot = WallSlot.North;
        return false;
    }
}
