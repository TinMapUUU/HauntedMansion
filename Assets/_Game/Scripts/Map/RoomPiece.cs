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
    private int rotationSteps = 0;
    private bool isPreview = false;
    [SerializeField] private BoxCollider2D placementBounds;

    public int RotationSteps => rotationSteps;
    public bool IsPreview => isPreview;
    public BoxCollider2D PlacementBounds => placementBounds;
    public Light2D PreviewHighlightLight => previewHighlightLight;

    private void Awake()
    {
        colliders = GetComponentsInChildren<Collider2D>(true);
        tilemaps = GetComponentsInChildren<Tilemap>(true);
        renderers = GetComponentsInChildren<Renderer>(true);
        doors = GetComponentsInChildren<DoorMarker>(true);
        wallReskin = GetComponent<WorldOrientedWallReskin>();
        SyncRotationStepsFromTransform();
    }

    /// <summary>
    /// Synchronizes <see cref="rotationSteps"/> from the room's current Z Euler angle so
    /// pre-rotated room instances report accurate world door directions and wall slots.
    /// </summary>
    public int SyncRotationStepsFromTransform()
    {
        rotationSteps = ComputeRotationStepsFromEulerZ(transform.eulerAngles.z);
        return rotationSteps;
    }

    public static int ComputeRotationStepsFromEulerZ(float eulerZ)
    {
        int rawSteps = Mathf.RoundToInt(-eulerZ / 90f);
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
                col.enabled = false;
                continue;
            }

            col.enabled = !preview;
            if (!preview && col is TilemapCollider2D tilemapCollider)
            {
                tilemapCollider.ProcessTilemapChanges();
            }
        }

        foreach (Tilemap tilemap in tilemaps)
        {
            if (tilemap == null)
                continue;

            Color color = preview ? new Color(1f, 1f, 1f, 0.45f) : Color.white;
            tilemap.color = color;
        }

        SpriteRenderer[] spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        foreach (SpriteRenderer sr in spriteRenderers)
        {
            if (sr == null)
                continue;

            if (preview)
            {
                if (!cachedSpriteColors.ContainsKey(sr))
                {
                    cachedSpriteColors[sr] = sr.color;
                }
                Color c = cachedSpriteColors[sr];
                c.a = 0.45f;
                sr.color = c;
            }
            else
            {
                if (cachedSpriteColors.TryGetValue(sr, out Color origColor))
                {
                    sr.color = origColor;
                }
                else
                {
                    Color c = sr.color;
                    c.a = 1f;
                    sr.color = c;
                }
            }
        }

        if (!preview)
        {
            cachedSpriteColors.Clear();
            ClearPreviewHighlightLight();
        }
        else
        {
            EnsurePreviewHighlightLight();
            SetPreviewValidityTint(true);
        }
    }

    /// <summary>
    /// Illuminates the preview room's walls and doorways clearly before placement confirmation,
    /// tinting walls luminous silver-mint when valid vs crimson when invalid/overlapping,
    /// while preserving alpha=0.45 and leaving interior fire/light prop Light2Ds naturally lit.
    /// </summary>
    public void SetPreviewValidityTint(bool isValid)
    {
        if (tilemaps == null || tilemaps.Length == 0)
            tilemaps = GetComponentsInChildren<Tilemap>(true);

        Color wallTint = isValid
            ? new Color(0.84f, 1.0f, 0.90f, 0.45f)
            : new Color(1.0f, 0.42f, 0.42f, 0.45f);
        Color floorTint = isValid
            ? new Color(0.95f, 0.98f, 1.0f, 0.45f)
            : new Color(1.0f, 0.68f, 0.68f, 0.45f);

        foreach (Tilemap tilemap in tilemaps)
        {
            if (tilemap == null)
                continue;

            bool isWallMap = tilemap.name.IndexOf("Wall", System.StringComparison.OrdinalIgnoreCase) >= 0;
            tilemap.color = isWallMap ? wallTint : floorTint;
        }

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

    private void EnsurePreviewHighlightLight()
    {
        if (previewHighlightLight != null)
            return;

        Transform existing = transform.Find("__PreviewRoomLight2D");
        GameObject lightObj = existing != null ? existing.gameObject : new GameObject("__PreviewRoomLight2D");
        lightObj.transform.SetParent(transform, false);
        lightObj.transform.position = GetVisualCenter();

        previewHighlightLight = lightObj.GetComponent<Light2D>();
        if (previewHighlightLight == null)
            previewHighlightLight = lightObj.AddComponent<Light2D>();

        previewHighlightLight.lightType = Light2D.LightType.Point;
        previewHighlightLight.pointLightInnerRadius = 5.5f;
        previewHighlightLight.pointLightOuterRadius = 11.5f;
        previewHighlightLight.intensity = 1.15f;
        previewHighlightLight.falloffIntensity = 0.45f;

        SortingLayer[] allLayers = SortingLayer.layers;
        if (allLayers != null && allLayers.Length > 0)
        {
            int[] layerIds = new int[allLayers.Length];
            for (int i = 0; i < allLayers.Length; i++)
                layerIds[i] = allLayers[i].id;
            previewHighlightLight.targetSortingLayers = layerIds;
        }
    }

    private void ClearPreviewHighlightLight()
    {
        if (previewHighlightLight != null)
        {
            GameObject obj = previewHighlightLight.gameObject;
            previewHighlightLight = null;
            if (Application.isPlaying)
                Destroy(obj);
            else
                DestroyImmediate(obj);
        }
    }

    public Vector3 GetVisualCenter()
    {
        if (placementBounds != null)
            return placementBounds.transform.TransformPoint(placementBounds.offset);

        if (renderers == null || renderers.Length == 0)
            renderers = GetComponentsInChildren<Renderer>(true);

        bool foundRenderer = false;
        Bounds combinedBounds = new Bounds();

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

        return foundRenderer ? combinedBounds.center : transform.position;
    }

    public void Rotate90Clockwise()
    {
        Vector3 center = GetVisualCenter();

        transform.RotateAround(
            center,
            Vector3.forward,
            -90f
        );

        rotationSteps = (rotationSteps + 1) % 4;

        if (wallReskin == null)
            wallReskin = GetComponent<WorldOrientedWallReskin>();
        if (wallReskin != null)
            wallReskin.ApplyForRotationSteps(rotationSteps);

        CounterRotateProps(center);

        UprightPropVisual[] uprights = GetComponentsInChildren<UprightPropVisual>(true);
        foreach (UprightPropVisual upright in uprights)
        {
            if (upright != null)
                upright.AlignUpright();
        }

        Physics2D.SyncTransforms();
    }

    /// <summary>
    /// Counter-rotates props containers and standalone props around the room center so their
    /// world positions and orientations remain stationary instead of orbiting when the room rotates.
    /// E.g. A table at West remains at West even as a West door rotates to North.
    /// </summary>
    public void CounterRotateProps(Vector3 center)
    {
        int propsLayer = LayerMask.NameToLayer("Props");
        System.Collections.Generic.HashSet<Transform> counterRotated = new System.Collections.Generic.HashSet<Transform>();

        // 1. Counter-rotate dedicated Props containers (e.g. "Props", "props", "Props_...")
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

        // 2. Also counter-rotate any standalone prop objects directly parented to the room root
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (counterRotated.Contains(child))
                continue;

            // Never counter-rotate room core structures (Grid, DoorMarkers, RoomZone, PlacementBounds, Tilemaps, Doors)
            // or spatially paired trap levers (which must stay co-located with LeverInteractionZone; UprightPropVisual keeps them upright).
            if (child.name == "Grid" || child.name == "DoorMarkers" || child.name == "RoomZone" ||
                child.name == "PlacementBounds" || child.name == "Lever" ||
                child.name == "LeverInteractionZone" || child.GetComponent<Tilemap>() != null ||
                child.GetComponent<DoorMarker>() != null)
            {
                continue;
            }

            // Identify prop objects by UprightPropVisual, Props layer, or child collider/renderer on Props layer
            bool isProp = child.GetComponentInChildren<UprightPropVisual>(true) != null;
            if (!isProp && propsLayer != -1)
            {
                if (child.gameObject.layer == propsLayer)
                {
                    isProp = true;
                }
                else
                {
                    Collider2D col = child.GetComponentInChildren<Collider2D>(true);
                    if (col != null && col.gameObject.layer == propsLayer)
                    {
                        isProp = true;
                    }
                    else
                    {
                        Renderer rend = child.GetComponentInChildren<Renderer>(true);
                        if (rend != null && rend.gameObject.layer == propsLayer)
                        {
                            isProp = true;
                        }
                    }
                }
            }

            if (isProp)
            {
                child.RotateAround(center, Vector3.forward, 90f);
                counterRotated.Add(child);
            }
        }
    }

    public DoorMarker GetDoorFacing(DoorDirection worldDirection)
    {
        if (doors == null || doors.Length == 0)
            doors = GetComponentsInChildren<DoorMarker>(true);

        foreach (DoorMarker door in doors)
        {
            if (door == null || !door.HasDoor)
                continue;

            DoorDirection rotatedDirection = RotateDirection(door.Direction, rotationSteps);
            if (rotatedDirection == worldDirection)
                return door;
        }

        return null;
    }

    public DoorDirection RotateDirection(DoorDirection direction, int steps)
    {
        int value = (int)direction;
        value = (value + steps) % 4;
        return (DoorDirection)value;
    }

    public void SetupExplorationDoors(RoomPlacementManager manager, DoorDirection connectedDirection)
    {
        if (doors == null || doors.Length == 0)
            doors = GetComponentsInChildren<DoorMarker>(true);

        foreach (DoorMarker door in doors)
        {
            if (door == null || !door.HasDoor)
                continue;

            DoorDirection worldDirection = RotateDirection(door.Direction, rotationSteps);

            BoxCollider2D trigger = door.GetComponent<BoxCollider2D>();
            if (trigger == null)
            {
                trigger = door.gameObject.AddComponent<BoxCollider2D>();
                trigger.size = new Vector2(0.8f, 0.8f);
            }

            trigger.isTrigger = true;

            ExplorationDoor explorationDoor = door.GetComponent<ExplorationDoor>();
            if (explorationDoor == null)
            {
                explorationDoor = door.gameObject.AddComponent<ExplorationDoor>();
            }

            bool isConnectingDoor = worldDirection == connectedDirection;
            explorationDoor.Configure(worldDirection, manager, isConnectingDoor);
        }
    }

    public bool IsOverlappingPlacedRoom()
    {
        if (placementBounds == null)
            return false;

        Vector2 center = placementBounds.transform.TransformPoint(placementBounds.offset);
        Vector3 scale = placementBounds.transform.lossyScale;
        Vector2 size = new Vector2(
            placementBounds.size.x * Mathf.Abs(scale.x),
            placementBounds.size.y * Mathf.Abs(scale.y)
        );

        float angle = placementBounds.transform.eulerAngles.z;
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, angle);

        foreach (Collider2D hit in hits)
        {
            RoomZone room = hit.GetComponent<RoomZone>();
            if (room == null)
                continue;

            // Nếu RoomZone này thuộc chính preview room, không tính là overlap.
            if (room.transform.IsChildOf(transform))
                continue;

            return true;
        }

        return false;
    }

    public RoomZone GetRoomZone()
    {
        return GetComponentInChildren<RoomZone>();
    }

    public ExplorationDoor[] GetExplorationDoors()
    {
        return GetComponentsInChildren<ExplorationDoor>(true);
    }
}
