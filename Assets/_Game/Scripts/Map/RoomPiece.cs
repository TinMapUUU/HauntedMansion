using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.Rendering.Universal;

public class RoomPiece : MonoBehaviour // Component đại diện cho một mảnh ghép phòng vật lý trên lưới bản đồ
{
    private Collider2D[] colliders; // Mảng lưu các collider của phòng để bật tắt va chạm khi đặt phòng
    private Tilemap[] tilemaps; // Mảng chứa các Tilemap nền, tường và trang trí bên trong prefab phòng
    private Renderer[] renderers; // Mảng các thành phần vẽ giúp đổi màu bóng mờ lúc xem trước vị trí
    private DoorMarker[] doors; // Mảng lưu tất cả điểm đánh dấu cửa của phòng để xoay và ghép nối
    private WorldOrientedWallReskin wallReskin; // Tham chiếu bộ đổi sprite tường theo hướng thế giới sau khi xoay phòng
    private Light2D previewHighlightLight; // Đèn 2D chiếu sáng nhẹ làm nổi bật phòng khi đang ở chế độ preview
    private readonly System.Collections.Generic.Dictionary<SpriteRenderer, Color> cachedSpriteColors // Từ điển ghi nhớ màu gốc của các SpriteRenderer trước khi tô màu preview
        = new System.Collections.Generic.Dictionary<SpriteRenderer, Color>(); // Khởi tạo ngay từ điển màu gốc để tránh lỗi null khi truy cập

    // Quy ước chỉ số xoay 0 tương ứng phòng giữ nguyên góc 0 độ
    // Quy ước chỉ số xoay 1 tương ứng xoay phòng 90 độ theo chiều kim đồng hồ
    // Quy ước chỉ số xoay 2 tương ứng xoay ngược phòng 180 độ
    // Quy ước chỉ số xoay 3 tương ứng xoay phòng 270 độ theo chiều kim đồng hồ
    private int rotationSteps = 0; // Số bước xoay 90 độ hiện tại theo chiều kim đồng hồ
    private bool isPreview = false; // Cờ cho biết phòng đang là bóng mờ xem trước hay đã đặt cố định
    [SerializeField] private BoxCollider2D placementBounds; // Vùng hộp dùng kiểm tra chồng lấn khi đặt phòng

    public int RotationSteps => rotationSteps; // Thuộc tính chỉ đọc trả về số bước xoay hiện tại (0..3)
    public bool IsPreview => isPreview; // Thuộc tính chỉ đọc trả về trạng thái xem trước của phòng
    public BoxCollider2D PlacementBounds => placementBounds; // Thuộc tính chỉ đọc trả về collider ranh giới đặt phòng
    public Light2D PreviewHighlightLight => previewHighlightLight; // Thuộc tính chỉ đọc trả về đèn chiếu sáng xem trước

    // Thu thập trước các component con cần thiết và đồng bộ số bước xoay từ góc transform hiện tại
    private void Awake()
    {
        colliders = GetComponentsInChildren<Collider2D>(true);
        tilemaps = GetComponentsInChildren<Tilemap>(true);
        renderers = GetComponentsInChildren<Renderer>(true);
        doors = GetComponentsInChildren<DoorMarker>(true);
        wallReskin = GetComponent<WorldOrientedWallReskin>();
        // Tính lại rotationSteps để khớp nếu phòng được xoay sẵn trong scene/prefab
        SyncRotationStepsFromTransform();
    }

    // Đồng bộ biến rotationSteps theo góc Euler trục Z hiện tại của phòng
    // giúp các phòng xoay sẵn báo đúng hướng cửa thế giới và hướng tường
    public int SyncRotationStepsFromTransform()
    {
        rotationSteps = ComputeRotationStepsFromEulerZ(transform.eulerAngles.z);
        return rotationSteps;
    }

    // Đổi góc xoay Euler trục Z sang số bước xoay 90 độ theo chiều kim đồng hồ trong khoảng 0..3
    public static int ComputeRotationStepsFromEulerZ(float eulerZ)
    {
        // Đảo dấu góc Z vì xoay theo chiều kim đồng hồ trong 2D là góc âm
        int rawSteps = Mathf.RoundToInt(-eulerZ / 90f);
        // Chuẩn hóa kết quả chia dư luôn nằm trong đoạn [0, 3]
        return ((rawSteps % 4) + 4) % 4;
    }

    public void SetPreview(bool preview) // Bật hoặc tắt chế độ xem trước phòng trước khi người chơi đặt thật.
    {
        isPreview = preview; // Lưu trạng thái hiện tại xem phòng có đang ở chế độ preview không.
        if (colliders == null || colliders.Length == 0) // Kiểm tra danh sách Collider2D của phòng đã được thu thập sẵn hay chưa.
            colliders = GetComponentsInChildren<Collider2D>(true); // Lấy toàn bộ Collider2D nằm trong phòng và cả các object con đang ẩn.

        if (tilemaps == null || tilemaps.Length == 0) // Kiểm tra mảng Tilemap của phòng đã được lưu cache hay chưa.
            tilemaps = GetComponentsInChildren<Tilemap>(true); // Thu thập tất cả Tilemap con của phòng để đổi màu xem trước.

        foreach (Collider2D col in colliders) // Duyệt qua từng Collider2D có trong cấu trúc của mảnh phòng.
        {
            if (col == null) // Kiểm tra đề phòng phần tử collider trong mảng bị rỗng.
                continue; // Bỏ qua phần tử null và chuyển sang collider tiếp theo.

            if (col == placementBounds) // Kiểm tra xem collider đang xét có phải vùng ranh giới kiểm tra va chạm không.
            {
                // Luôn tắt collider placementBounds để nhân vật không bị va vào vùng kiểm tra đặt phòng
                col.enabled = false;
                continue;
            }

            // Tắt va chạm vật lý khi đang xem trước và bật lại khi phòng đã đặt thật
            col.enabled = !preview;
            // Ép TilemapCollider2D cập nhật lại hình dạng va chạm sau khi kích hoạt lại
            if (!preview && col is TilemapCollider2D tilemapCollider)
            {
                tilemapCollider.ProcessTilemapChanges();
            }
        }

        // Duyệt toàn bộ Tilemap để giảm độ trong suốt xuống 45% lúc preview hoặc trả về trắng gốc
        foreach (Tilemap tilemap in tilemaps)
        {
            if (tilemap == null)
                continue;

            Color color = preview ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
            tilemap.color = color;
        }

        // Lấy tất cả SpriteRenderer con (nội thất, cửa, trang trí) để làm mờ đồng bộ với Tilemap
        SpriteRenderer[] spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        foreach (SpriteRenderer sr in spriteRenderers)
        {
            if (sr == null)
                continue;

            if (preview)
            {
                // Lưu lại màu gốc lần đầu để khi đặt phòng còn khôi phục chính xác
                if (!cachedSpriteColors.ContainsKey(sr))
                {
                    cachedSpriteColors[sr] = sr.color;
                }
                // Giữ nguyên sắc độ màu gốc và chỉ hạ độ đục alpha xuống 0.45
                Color c = cachedSpriteColors[sr];
                c.a = 0.45f;
                sr.color = c;
            }
            else
            {
                // Khi thoát preview thì trả lại màu gốc đã cache nếu có
                if (cachedSpriteColors.TryGetValue(sr, out Color origColor))
                {
                    sr.color = origColor;
                }
                else
                {
                    // Nếu không có cache thì chỉ đảm bảo khôi phục alpha về 1
                    Color c = sr.color;
                    c.a = 1f;
                    sr.color = c;
                }
            }
        }

        // Dọn cache màu và tắt đèn highlight khi đặt xong phòng
        if (!preview)
        {
            cachedSpriteColors.Clear();
            ClearPreviewHighlightLight();
        }
        else
        {
            // Khi đang xem trước thì tạo đèn soi sáng phòng và mặc định tô màu hợp lệ
            EnsurePreviewHighlightLight();
            SetPreviewValidityTint(true);
        }
    }

    // Chiếu sáng rõ tường và cửa của phòng đang xem trước trước khi xác nhận đặt:
    // tô màu bạc-xanh ngọc sáng khi vị trí hợp lệ hoặc đỏ thẫm khi chồng lấn/lỗi,
    // vẫn giữ alpha = 0.45 và để các đèn lửa nội thất hoạt động tự nhiên.
    public void SetPreviewValidityTint(bool isValid)
    {
        // Đảm bảo mảng Tilemap luôn sẵn sàng trước khi tô màu
        if (tilemaps == null || tilemaps.Length == 0)
            tilemaps = GetComponentsInChildren<Tilemap>(true);

        // Xác định màu tường và màu sàn tùy thuộc trạng thái đặt phòng hợp lệ hay không
        Color wallTint = isValid
            ? new Color(0.84f, 1.0f, 0.90f, 0.45f)
            : new Color(1.0f, 0.42f, 0.42f, 0.45f);
        Color floorTint = isValid
            ? new Color(0.95f, 0.98f, 1.0f, 0.45f)
            : new Color(1.0f, 0.68f, 0.68f, 0.45f);

        // Áp màu tường cho Tilemap có chữ "Wall" trong tên, các Tilemap còn lại dùng màu sàn
        foreach (Tilemap tilemap in tilemaps)
        {
            if (tilemap == null)
                continue;

            bool isWallMap = tilemap.name.IndexOf("Wall", System.StringComparison.OrdinalIgnoreCase) >= 0;
            tilemap.color = isWallMap ? wallTint : floorTint;
        }

        // Đồng bộ màu sắc, cường độ và bán kính của đèn Light2D soi phòng xem trước
        EnsurePreviewHighlightLight();
        if (previewHighlightLight != null)
        {
            previewHighlightLight.color = isValid
                ? new Color(0.82f, 0.95f, 0.92f, 1.0f)
                : new Color(1.0f, 0.42f, 0.42f, 1.0f);
            previewHighlightLight.intensity = isValid ? 1.15f : 0.95f;
            previewHighlightLight.pointLightInnerRadius = 5.5f;
            previewHighlightLight.pointLightOuterRadius = 11.5f;
            previewHighlightLight.falloffIntensity = 0.45f;
            previewHighlightLight.enabled = true;
        }
    }

    // Tạo hoặc tái sử dụng nguồn sáng Light2D tạm thời đặt tại tâm phòng để soi rõ khi xem trước
    private void EnsurePreviewHighlightLight()
    {
        // Bỏ qua nếu đèn highlight đã được tạo và gán sẵn
        if (previewHighlightLight != null)
            return;

        // Tìm object đèn cũ cùng tên trong phòng con, nếu chưa có thì tạo mới
        Transform existing = transform.Find("__PreviewRoomLight2D");
        GameObject lightObj = existing != null ? existing.gameObject : new GameObject("__PreviewRoomLight2D");
        lightObj.transform.SetParent(transform, false);
        lightObj.transform.position = GetVisualCenter();

        // Lấy hoặc thêm component Light2D cho object đèn xem trước
        previewHighlightLight = lightObj.GetComponent<Light2D>();
        if (previewHighlightLight == null)
            previewHighlightLight = lightObj.AddComponent<Light2D>();

        // Cấu hình thông số đèn điểm phủ sáng rộng khắp mảnh phòng
        previewHighlightLight.lightType = Light2D.LightType.Point;
        previewHighlightLight.pointLightInnerRadius = 5.5f;
        previewHighlightLight.pointLightOuterRadius = 11.5f;
        previewHighlightLight.intensity = 1.15f;
        previewHighlightLight.falloffIntensity = 0.45f;

        // Gán tất cả Sorting Layer vào đèn để mọi lớp sàn, tường và đồ vật đều nhận sáng
        SortingLayer[] allLayers = SortingLayer.layers;
        if (allLayers != null && allLayers.Length > 0)
        {
            int[] layerIds = new int[allLayers.Length];
            for (int i = 0; i < allLayers.Length; i++)
                layerIds[i] = allLayers[i].id;
            previewHighlightLight.targetSortingLayers = layerIds;
        }
    }

    // Xóa bỏ object đèn soi sáng xem trước khi phòng đã được đặt xuống hoặc hủy preview
    private void ClearPreviewHighlightLight()
    {
        if (previewHighlightLight != null)
        {
            // Giữ tham chiếu cục bộ và xóa biến trường trước khi destroy
            GameObject obj = previewHighlightLight.gameObject;
            previewHighlightLight = null;
            // Dùng Destroy khi đang chơi thật, hoặc DestroyImmediate khi chạy công cụ Editor
            if (Application.isPlaying)
                Destroy(obj);
            else
                DestroyImmediate(obj);
        }
    }

    // Tính tâm hình học của phòng theo placementBounds hoặc gộp toàn bộ bounds của các Renderer
    public Vector3 GetVisualCenter()
    {
        // Ưu tiên tâm của BoxCollider2D placementBounds nếu đã gán sẵn
        if (placementBounds != null)
            return placementBounds.transform.TransformPoint(placementBounds.offset);

        // Nếu chưa có placementBounds thì lấy mảng Renderer con để tính bounds bao quanh
        if (renderers == null || renderers.Length == 0)
            renderers = GetComponentsInChildren<Renderer>(true);

        bool foundRenderer = false;
        Bounds combinedBounds = new Bounds();

        // Gộp bounds của tất cả các renderer đang bật
        foreach (Renderer rend in renderers)
        {
            if (rend == null || !rend.enabled)
                continue;

            if (!foundRenderer)
            {
                combinedBounds = rend.bounds;
                foundRenderer = true;
            }
            else
            {
                combinedBounds.Encapsulate(rend.bounds);
            }
        }

        // Trả về tâm vùng gộp, fallback về vị trí transform phòng nếu không tìm thấy renderer nào
        return foundRenderer ? combinedBounds.center : transform.position;
    }

    // Xoay phòng 90 độ theo chiều kim đồng hồ quanh tâm hình học và cập nhật tường cùng đồ đạc đứng thẳng
    public void Rotate90Clockwise()
    {
        // Xác định tâm xoay trực quan của phòng
        Vector3 center = GetVisualCenter();

        // Xoay toàn bộ đối tượng phòng một góc -90 độ quanh trục Z
        transform.RotateAround(
            center,
            Vector3.forward,
            -90f
        );

        // Tăng chỉ số bước xoay theo vòng lặp 0 -> 1 -> 2 -> 3 -> 0
        rotationSteps = (rotationSteps + 1) % 4;

        // Cập nhật lại hình dạng/sprite tường theo hướng thế giới sau khi xoay
        if (wallReskin == null)
            wallReskin = GetComponent<WorldOrientedWallReskin>();
        if (wallReskin != null)
            wallReskin.ApplyForRotationSteps(rotationSteps);

        // Xoay ngược lại đồ nội thất để chúng giữ nguyên vị trí thế giới thay vì quay tròn theo phòng
        CounterRotateProps(center);

        // Căn chỉnh lại tất cả prop có UprightPropVisual luôn đứng thẳng đúng chiều nhìn 2D
        UprightPropVisual[] uprights = GetComponentsInChildren<UprightPropVisual>(true);
        foreach (UprightPropVisual upright in uprights)
        {
            if (upright != null)
                upright.AlignUpright();
        }

        // Đồng bộ ngay biến đổi Transform sang hệ thống vật lý Physics2D để kiểm tra va chạm chuẩn xác
        Physics2D.SyncTransforms();
    }

    // Xoay ngược các container Props và đồ vật độc lập quanh tâm phòng để vị trí thế giới và hướng của chúng
    // đứng yên thay vì quay quỹ đạo theo phòng (ví dụ cái bàn ở hướng Tây vẫn ở Tây khi cửa Tây xoay lên Bắc).
    public void CounterRotateProps(Vector3 center)
    {
        // Lấy mã layer "Props" và khởi tạo tập hợp ghi nhớ các child đã được xoay ngược
        int propsLayer = LayerMask.NameToLayer("Props");
        System.Collections.Generic.HashSet<Transform> counterRotated = new System.Collections.Generic.HashSet<Transform>();

        // 1. Xoay ngược các nhóm chứa chuyên dụng cho đồ nội thất (ví dụ "Props", "props", "Props_...")
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child.name.Equals("Props", System.StringComparison.OrdinalIgnoreCase) ||
                child.name.StartsWith("Props", System.StringComparison.OrdinalIgnoreCase))
            {
                child.RotateAround(center, Vector3.forward, 90f);
                counterRotated.Add(child);
            }
        }

        // 2. Xoay ngược thêm các prop đứng lẻ được đặt làm con trực tiếp của root phòng
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            // Bỏ qua nếu child này đã được xoay ngược ở bước 1
            if (counterRotated.Contains(child))
                continue;

            // Tuyệt đối không xoay ngược cấu trúc lõi phòng (Grid, DoorMarkers, RoomZone, PlacementBounds, Tilemaps, Doors)
            // hoặc cần gạt bẫy đi kèm vùng tương tác LeverInteractionZone (UprightPropVisual sẽ tự giữ cần gạt đứng thẳng).
            if (child.name == "Grid" || child.name == "DoorMarkers" || child.name == "RoomZone" ||
                child.name == "PlacementBounds" || child.name == "Lever" ||
                child.name == "LeverInteractionZone" || child.GetComponent<Tilemap>() != null ||
                child.GetComponent<DoorMarker>() != null)
            {
                continue;
            }

            // Nhận diện prop dựa trên component UprightPropVisual hoặc layer "Props" ở chính nó/con nó
            bool isProp = child.GetComponentInChildren<UprightPropVisual>(true) != null;
            if (!isProp && propsLayer != -1)
            {
                // Kiểm tra layer của bản thân object trước
                if (child.gameObject.layer == propsLayer)
                {
                    isProp = true;
                }
                else
                {
                    // Kiểm tra tiếp Collider2D con có nằm trên layer Props không
                    Collider2D col = child.GetComponentInChildren<Collider2D>(true);
                    if (col != null && col.gameObject.layer == propsLayer)
                    {
                        isProp = true;
                    }
                    else
                    {
                        // Cuối cùng kiểm tra Renderer con có nằm trên layer Props không
                        Renderer rend = child.GetComponentInChildren<Renderer>(true);
                        if (rend != null && rend.gameObject.layer == propsLayer)
                        {
                            isProp = true;
                        }
                    }
                }
            }

            // Nếu xác định là prop thì xoay ngược +90 độ quanh tâm phòng và đánh dấu đã xử lý
            if (isProp)
            {
                child.RotateAround(center, Vector3.forward, 90f);
                counterRotated.Add(child);
            }
        }
    }

    // Tìm DoorMarker của phòng đang hướng về một hướng thế giới nhất định (sau khi tính góc xoay)
    public DoorMarker GetDoorFacing(DoorDirection worldDirection)
    {
        // Lấy cache toàn bộ DoorMarker con nếu mảng rỗng
        if (doors == null || doors.Length == 0)
            doors = GetComponentsInChildren<DoorMarker>(true);

        // Duyệt qua từng cửa hợp lệ và quy đổi hướng cục bộ sang hướng thế giới
        foreach (DoorMarker door in doors)
        {
            if (door == null || !door.HasDoor)
                continue;

            DoorDirection rotatedDirection = RotateDirection(door.Direction, rotationSteps);
            // Trả về ngay cửa khớp với hướng thế giới đang tìm
            if (rotatedDirection == worldDirection)
                return door;
        }

        // Không có cửa nào hướng về phía đó
        return null;
    }

    // Tính hướng cửa mới sau khi xoay theo chiều kim đồng hồ một số bước 90 độ
    public DoorDirection RotateDirection(DoorDirection direction, int steps)
    {
        int value = (int)direction;
        // Cộng số bước rồi chia dư cho 4 để vòng lặp quanh Bắc-Đông-Nam-Tây
        value = (value + steps) % 4;
        return (DoorDirection)value;
    }

    // Thiết lập trigger va chạm và component ExplorationDoor cho toàn bộ cửa của phòng sau khi đặt xuống
    public void SetupExplorationDoors(RoomPlacementManager manager, DoorDirection connectedDirection)
    {
        // Đảm bảo đã thu thập đầy đủ các DoorMarker trong phòng
        if (doors == null || doors.Length == 0)
            doors = GetComponentsInChildren<DoorMarker>(true);

        foreach (DoorMarker door in doors)
        {
            if (door == null || !door.HasDoor)
                continue;

            // Tính hướng thực tế trên bản đồ thế giới của cánh cửa
            DoorDirection worldDirection = RotateDirection(door.Direction, rotationSteps);

            // Lấy hoặc tạo mới BoxCollider2D kích thước 0.8x0.8 làm vùng kích hoạt cửa
            BoxCollider2D trigger = door.GetComponent<BoxCollider2D>();
            if (trigger == null)
            {
                trigger = door.gameObject.AddComponent<BoxCollider2D>();
                trigger.size = new Vector2(0.8f, 0.8f);
            }

            // Đảm bảo collider luôn là Trigger để người chơi bước vào mà không bị chặn
            trigger.isTrigger = true;

            // Lấy hoặc thêm component ExplorationDoor xử lý tương tác mở phòng kế tiếp
            ExplorationDoor explorationDoor = door.GetComponent<ExplorationDoor>();
            if (explorationDoor == null)
            {
                explorationDoor = door.gameObject.AddComponent<ExplorationDoor>();
            }

            // Đánh dấu cửa nối thẳng vào phòng cũ là đã kết nối và cấu hình manager
            bool isConnectingDoor = worldDirection == connectedDirection;
            explorationDoor.Configure(worldDirection, manager, isConnectingDoor);
        }
    }

    // Kiểm tra xem vùng đặt của phòng này có đang đè lên RoomZone của phòng khác đã đặt hay không
    public bool IsOverlappingPlacedRoom()
    {
        // Không thể phát hiện đè nếu thiếu collider ranh giới placementBounds
        if (placementBounds == null)
            return false;

        // Quy đổi tâm, kích thước (theo lossyScale) và góc xoay của hộp kiểm tra sang tọa độ thế giới
        Vector2 center = placementBounds.transform.TransformPoint(placementBounds.offset);
        Vector3 scale = placementBounds.transform.lossyScale;
        Vector2 size = new Vector2(
            placementBounds.size.x * Mathf.Abs(scale.x),
            placementBounds.size.y * Mathf.Abs(scale.y)
        );

        float angle = placementBounds.transform.eulerAngles.z;
        // Quét toàn bộ collider nằm chồng lên vùng hộp của phòng đang xem trước
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, angle);

        foreach (Collider2D hit in hits)
        {
            // Bỏ qua các collider không gắn RoomZone
            RoomZone room = hit.GetComponent<RoomZone>();
            if (room == null)
                continue;

            // Nếu RoomZone này thuộc chính preview room, không tính là overlap.
            if (room.transform.IsChildOf(transform))
                continue;

            // Phát hiện đè lên một phòng khác đã tồn tại trên bản đồ
            return true;
        }

        // Không có va chạm chồng lấn nào
        return false;
    }

    // Trả về component RoomZone gắn bên trong mảnh phòng này
    public RoomZone GetRoomZone()
    {
        return GetComponentInChildren<RoomZone>();
    }

    // Trả về toàn bộ các component ExplorationDoor gắn bên trong mảnh phòng (kể cả object con đang tắt)
    public ExplorationDoor[] GetExplorationDoors()
    {
        return GetComponentsInChildren<ExplorationDoor>(true);
    }
}
