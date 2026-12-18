using UnityEngine;
using UnityEngine.Tilemaps;

// Xử lý biến đổi một cánh cửa cụt (không thể nối sang phòng khác) thành bức tường đặc khít với phòng cha.
public class DeadEndDoorHandler : MonoBehaviour
{
    [Header("Dead End Wall Visuals")]
    [SerializeField] private Sprite brickWallSprite; // Sprite tường gạch dự phòng khi phòng không có theme tường riêng.
    [SerializeField] private Color wallColor = new Color(0.35f, 0.28f, 0.25f, 1f); // Tông màu gạch tối dùng khi không có sprite riêng.

    private bool isSealed = false; // Cờ đánh dấu cửa này đã bị bịt kín thành tường hay chưa.
    public bool IsSealed => isSealed; // Thuộc tính chỉ đọc báo trạng thái đã niêm phong tường.

    // Chuyển đổi cửa này thành bức tường đặc đồng bộ với WallThemeSO của WorldOrientedWallReskin trên phòng cha
    // (đúng hướng thế giới, thẳng đứng, SpriteDrawMode.Tiled, khớp mép ±6.5m), hoặc dùng tường gạch dự phòng nếu không có theme.
    public void ConvertToSolidWall(Sprite defaultWallSprite = null) // Biến một cửa cụt không nối được thành bức tường kín chặn lối đi.
    {
        if (isSealed) // Kiểm tra xem cánh cửa này đã bị niêm phong thành tường trước đó chưa.
            return; // Thoát hàm ngay để tránh xử lý biến đổi tường lặp lại lần hai.

        isSealed = true; // Đánh dấu trạng thái cửa đã bị bịt kín hoàn toàn.

        // Bước 1: Vô hiệu hóa script khám phá và vùng trigger của cửa.
        ExplorationDoor explorationDoor = GetComponent<ExplorationDoor>(); // Lấy component ExplorationDoor gắn trên cùng GameObject cửa hiện tại.
        if (explorationDoor != null) // Kiểm tra xem cửa này có gắn script ExplorationDoor hay không.
        {
            explorationDoor.enabled = false; // Tắt script ExplorationDoor để người chơi không kích hoạt mở phòng qua cửa cụt.
        }

        Collider2D[] allColliders = GetComponents<Collider2D>(); // Lấy tất cả Collider2D trên cửa để chuyển từ trigger sang tường cứng.
        // Tắt mọi trigger collider trên cửa để ngăn sự kiện va chạm mở phòng kích hoạt nữa.
        foreach (var col in allColliders)
        {
            if (col.isTrigger)
            {
                col.enabled = false;
            }
        }

        // Bước 2: Bật hoặc tạo mới BoxCollider2D đặc (không phải trigger) làm vật cản cứng chặn lối.
        Transform blockerTransform = transform.Find("Blocker");
        GameObject blockerObject = blockerTransform != null ? blockerTransform.gameObject : gameObject;
        BoxCollider2D solidCollider = blockerObject.GetComponent<BoxCollider2D>();
        // Nếu chưa có collider chặn trên Blocker (hoặc cửa) thì tạo mới với kích thước mặc định 1.2x1.2.
        if (solidCollider == null)
        {
            solidCollider = blockerObject.AddComponent<BoxCollider2D>();
            solidCollider.size = new Vector2(1.2f, 1.2f);
        }
        // Chuyển thành collider đặc và kích hoạt ngay.
        solidCollider.isTrigger = false;
        solidCollider.enabled = true;

        // Bước 3: Tạo hoặc tái sử dụng GameObject hình ảnh tường gạch phủ kín ô cửa.
        Transform visual = transform.Find("BrickWallVisual") ?? solidCollider.transform.Find("BrickWallVisual");
        if (visual == null)
        {
            visual = new GameObject("BrickWallVisual").transform;
        }
        // Gắn hình tường làm con của collider chặn và đặt lại góc xoay cục bộ.
        visual.SetParent(solidCollider.transform, false);
        visual.localRotation = Quaternion.identity;
        visual.gameObject.SetActive(true);

        // Lấy hoặc thêm SpriteRenderer cho hình tường và đặt nằm đúng lớp hiển thị Walls.
        SpriteRenderer renderer = visual.GetComponent<SpriteRenderer>();
        if (renderer == null)
            renderer = visual.gameObject.AddComponent<SpriteRenderer>();

        renderer.sortingLayerName = "Walls";
        renderer.sortingOrder = 5;
        renderer.enabled = true;

        // Dùng chung material chiếu sáng URP 2D của Tilemap_Walls phòng cha để tường bịt không bị phát sáng unlit lạc lõng.
        Material wallMaterial = ResolveParentWallMaterial();
        if (wallMaterial != null && (renderer.sharedMaterial == null || renderer.sharedMaterial.name == "Sprites-Default"))
        {
            renderer.sharedMaterial = wallMaterial;
        }

        // Kiểm tra phòng cha có dùng hệ thống tường định hướng WorldOrientedWallReskin + WallThemeSO hay không.
        WorldOrientedWallReskin reskin = GetComponentInParent<WorldOrientedWallReskin>();
        if (reskin != null && reskin.WallTheme != null)
        {
            // Suy ra hướng cửa trong không gian thế giới rồi lấy đúng Tile/Sprite tường tương ứng theo theme.
            DoorDirection worldDir = ResolveWorldDoorDirection(explorationDoor);
            WallSlot worldSlot = DoorDirectionToWallSlot(worldDir);
            Tile themedTile = reskin.WallTheme.GetTileForSlot(worldSlot) as Tile;
            Sprite themedSprite = themedTile != null ? themedTile.sprite : null;

            // Nếu tìm thấy sprite tường phù hợp thì dùng chế độ Tiled để ghép khít vào ô cửa.
            if (themedSprite != null)
            {
                // Cửa ngang (Bắc/Nam) có ô mở 2x1; cửa dọc (Đông/Tây) có ô mở 1x2.
                bool isHorizontal = worldDir == DoorDirection.North || worldDir == DoorDirection.South;
                Vector2 worldOpeningSize = isHorizontal ? new Vector2(2f, 1f) : new Vector2(1f, 2f);
                Vector2 worldDirVec = DoorDirectionToVector(worldDir);

                renderer.sprite = themedSprite;
                renderer.color = Color.white;
                renderer.drawMode = SpriteDrawMode.Tiled;
                renderer.size = worldOpeningSize;

                // Giữ hình tường luôn thẳng đứng theo tọa độ thế giới bất kể phòng cha có xoay góc nào.
                visual.rotation = Quaternion.identity;
                visual.localScale = Vector3.one;

                // Dịch vào trong 0.5m theo hướng -worldDir để tường dày 1m nằm phẳng trên viền ±6.5m, không tràn qua khe ±7.0m giữa hai phòng.
                Vector3 blockerWorldCenter = solidCollider.transform.TransformPoint(solidCollider.offset);
                Vector3 inwardOffset = new Vector3(-worldDirVec.x * 0.5f, -worldDirVec.y * 0.5f, 0f);
                visual.position = blockerWorldCenter + inwardOffset;

                // Ẩn SpriteRenderer cánh cửa cũ để chỉ còn mảng tường đặc.
                SpriteRenderer themedDoorRenderer = GetComponent<SpriteRenderer>();
                if (themedDoorRenderer != null)
                    themedDoorRenderer.enabled = false;

                // Đổi tên GameObject để dễ nhận diện cửa đã bị niêm phong khi debug trong Hierarchy.
                gameObject.name = gameObject.name + "_DeadEndSealed";
                Debug.Log($"[DeadEndDoorHandler] Door '{gameObject.name}' sealed with themed {worldSlot} wall sprite ({reskin.WallTheme.name}).");
                return;
            }
        }

        // Nhánh dự phòng cho phòng đứng lẻ hoặc chưa gắn theme tường: dùng brickWallSprite hoặc texture gạch tạo bằng code.
        if (brickWallSprite == null)
            brickWallSprite = defaultWallSprite;

        renderer.sprite = brickWallSprite != null
            ? brickWallSprite
            : Resources.Load<Sprite>("Square") ?? FindDefaultSquare();
        // Nếu có sprite riêng thì giữ màu gốc trắng; nếu dùng ô vuông mặc định thì nhuộm màu gạch tối.
        renderer.color = brickWallSprite != null ? Color.white : wallColor;
        renderer.drawMode = SpriteDrawMode.Simple;

        // Căn kích thước hình tường phủ kín toàn bộ ô cửa (2m), không thu nhỏ theo collider vật lý mỏng (0.2m).
        BoxCollider2D triggerCol = null;
        // Tìm trigger collider cũ để lấy kích thước thật của ô cửa.
        foreach (var col in allColliders)
        {
            if (col is BoxCollider2D box && box.isTrigger)
            {
                triggerCol = box;
                break;
            }
        }

        // Nếu blocker là object con có scale riêng thì quy đổi lại kích thước cho đúng tỷ lệ cục bộ.
        Vector2 baseSize = triggerCol != null ? triggerCol.size : solidCollider.size;
        if (triggerCol != null && solidCollider.transform != transform)
        {
            Vector3 blockerScale = solidCollider.transform.localScale;
            if (Mathf.Abs(blockerScale.x) > 0.0001f) baseSize.x /= Mathf.Abs(blockerScale.x);
            if (Mathf.Abs(blockerScale.y) > 0.0001f) baseSize.y /= Mathf.Abs(blockerScale.y);
        }
        // Đảm bảo kích thước hiển thị không nhỏ hơn collider chặn và tối thiểu 1m mỗi chiều.
        Vector2 openingSize = new Vector2(
            Mathf.Max(baseSize.x, solidCollider.size.x, 1f),
            Mathf.Max(baseSize.y, solidCollider.size.y, 1f)
        );

        // Tính tỉ lệ scale dựa trên bounds thực của sprite và bù tâm lệch của sprite để ảnh nằm đúng giữa ô cửa.
        Vector2 spriteSize = renderer.sprite.bounds.size;
        float safeSpriteX = spriteSize.x > 0.0001f ? spriteSize.x : 1f;
        float safeSpriteY = spriteSize.y > 0.0001f ? spriteSize.y : 1f;
        visual.localScale = new Vector3(openingSize.x / safeSpriteX, openingSize.y / safeSpriteY, 1f);
        visual.localPosition = (Vector3)solidCollider.offset - Vector3.Scale(renderer.sprite.bounds.center, visual.localScale);

        // Ẩn hình ảnh cửa cũ sau khi đã dựng mảng tường gạch dự phòng.
        SpriteRenderer doorRenderer = GetComponent<SpriteRenderer>();
        if (doorRenderer != null)
            doorRenderer.enabled = false;

        // Đánh dấu hậu tố trên tên object và ghi log xác nhận hoàn tất bịt cửa.
        gameObject.name = gameObject.name + "_DeadEndSealed";
        Debug.Log($"[DeadEndDoorHandler] Door '{gameObject.name}' successfully converted into solid wall ('Mảng tường gạch phẳng lì').");
    }

    // Xác định hướng Bắc/Đông/Nam/Tây của cánh cửa trong không gian thế giới sau khi tính cả góc xoay của phòng cha.
    private DoorDirection ResolveWorldDoorDirection(ExplorationDoor explorationDoor)
    {
        RoomPiece parentRoom = GetComponentInParent<RoomPiece>();
        DoorMarker marker = GetComponent<DoorMarker>();
        // Ưu tiên tính từ hướng gốc DoorMarker cộng số bước xoay thực tế của phòng cha.
        if (parentRoom != null && marker != null)
        {
            int steps = parentRoom.SyncRotationStepsFromTransform();
            return parentRoom.RotateDirection(marker.Direction, steps);
        }

        // Tiếp theo dùng hướng lưu trên ExplorationDoor nếu có.
        if (explorationDoor != null)
        {
            return explorationDoor.Direction;
        }

        // Hoặc hướng thô trên DoorMarker nếu không tìm được phòng cha.
        if (marker != null)
        {
            return marker.Direction;
        }

        // Cuối cùng suy đoán hướng dựa trên vị trí tương đối của cửa so với tâm hình ảnh phòng cha.
        if (parentRoom != null)
        {
            Vector2 delta = (Vector2)(transform.position - parentRoom.GetVisualCenter());
            if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
                return delta.x >= 0f ? DoorDirection.East : DoorDirection.West;
            return delta.y >= 0f ? DoorDirection.North : DoorDirection.South;
        }

        // Mặc định trả về hướng Bắc nếu không có đủ dữ liệu.
        return DoorDirection.North;
    }

    // Chuyển đổi enum hướng cửa (DoorDirection) sang ô tường tương ứng (WallSlot) trong WallThemeSO.
    private static WallSlot DoorDirectionToWallSlot(DoorDirection dir)
    {
        switch (dir)
        {
            case DoorDirection.North: return WallSlot.North;
            case DoorDirection.East: return WallSlot.East;
            case DoorDirection.South: return WallSlot.South;
            case DoorDirection.West: return WallSlot.West;
            default: return WallSlot.North;
        }
    }

    // Chuyển đổi hướng cửa sang vector đơn vị 2D để tính offset đẩy tường vào trong phòng.
    private static Vector2 DoorDirectionToVector(DoorDirection dir)
    {
        switch (dir)
        {
            case DoorDirection.North: return Vector2.up;
            case DoorDirection.East: return Vector2.right;
            case DoorDirection.South: return Vector2.down;
            case DoorDirection.West: return Vector2.left;
            default: return Vector2.up;
        }
    }

    // Tìm Material đang gắn trên Tilemap_Walls của phòng cha để đồng bộ ánh sáng URP 2D.
    private Material ResolveParentWallMaterial()
    {
        RoomPiece parentRoom = GetComponentInParent<RoomPiece>();
        if (parentRoom == null)
            return null;

        // Quét cả các con đang ẩn để lấy đúng sharedMaterial của Tilemap_Walls.
        TilemapRenderer[] tilemapRenderers = parentRoom.GetComponentsInChildren<TilemapRenderer>(true);
        foreach (var tr in tilemapRenderers)
        {
            if (tr != null && tr.name == "Tilemap_Walls" && tr.sharedMaterial != null)
            {
                return tr.sharedMaterial;
            }
        }

        return null;
    }

    // Tự sinh một sprite tường gạch pixel 16x16 bằng code khi không có sẵn brickWallSprite lẫn asset Square.
    private Sprite FindDefaultSquare()
    {
        Texture2D tex = new Texture2D(16, 16);
        Color brickColor = wallColor;
        // Màu vữa tối hơn 35% so với màu gạch để tạo đường mạch gạch rõ ràng.
        Color mortarColor = new Color(wallColor.r * 0.65f, wallColor.g * 0.65f, wallColor.b * 0.65f, 1f);

        // Vẽ từng pixel theo kiểu gạch so le: mạch ngang mỗi 4 pixel, mạch dọc lệch nửa viên theo hàng.
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                // Xác định pixel hiện tại nằm trên mạch vữa ngang hoặc vữa dọc so le hay không.
                bool isHorizontalMortar = (y % 4 == 0);
                bool isVerticalMortar = ((y / 4) % 2 == 0) ? (x % 8 == 0) : ((x + 4) % 8 == 0);
                bool isMortar = isHorizontalMortar || isVerticalMortar;

                tex.SetPixel(x, y, isMortar ? mortarColor : brickColor);
            }
        }
        // Giữ chế độ lọc Point để nét pixel sắc cạnh và đóng gói thành Sprite với PPU = 16.
        tex.filterMode = FilterMode.Point;
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
    }
}
