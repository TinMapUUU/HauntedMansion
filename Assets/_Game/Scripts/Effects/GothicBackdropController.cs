using UnityEngine;

namespace HauntedMansion.Effects
{
    // Điều khiển phông nền Gothic không chịu ánh sáng (unlit) phía sau toàn bộ các phòng dinh thự:
    // 1) Dải bầu trời đêm bão obsidian (bám theo camera và co giãn theo orthographic size)
    // 2) Lớp sương mù bão trôi chậm có hiệu ứng thị sai (parallax)
    // 3) Lưới bản vẽ dinh thự 14x14m căn theo tọa độ thế giới
    // Dùng shader Sprite-Unlit-Default / Sprites/Default để GlobalLight2D và đèn trong phòng không làm cháy sáng nền.
    public class GothicBackdropController : MonoBehaviour
    {
        [Header("Palette & Atmosphere")]
        // Màu nền camera xanh đen đậm (#080810 obsidian nửa đêm).
        [SerializeField] private Color cameraClearColor = new Color(0.031f, 0.031f, 0.063f, 1f);
        [SerializeField] private Color skyTopColor = new Color(0.028f, 0.028f, 0.058f, 1f);
        [SerializeField] private Color skyBottomColor = new Color(0.055f, 0.048f, 0.105f, 1f);
        [SerializeField] private Color mistColor = new Color(0.20f, 0.22f, 0.36f, 0.14f);
        [SerializeField] private Color blueprintGridColor = new Color(0.32f, 0.36f, 0.56f, 0.14f);

        [Header("Parallax & Boardgame Grid")]
        [SerializeField] private float mistParallaxFactor = 0.25f;
        [SerializeField] private Vector2 mistDriftSpeed = new Vector2(0.18f, 0.06f);
        [SerializeField] private float roomGridSpacing = 14f;
        [SerializeField] private Vector2 roomGridOriginOffset = new Vector2(7f, 7f);

        private Camera targetCamera;
        private SpriteRenderer skyRenderer;
        private SpriteRenderer mistRenderer;
        private SpriteRenderer gridRenderer;

        private Texture2D skyTex;
        private Texture2D mistTex;
        private Texture2D gridTex;
        private Sprite skySprite;
        private Sprite mistSprite;
        private Sprite gridSprite;
        private Material unlitMaterial;

        public Color CameraClearColor => cameraClearColor;
        public bool IsInitialized => skyRenderer != null && mistRenderer != null && gridRenderer != null;
        public Vector2 RoomGridOriginOffset => roomGridOriginOffset;
        public SpriteRenderer MistRenderer => mistRenderer;
        public SpriteRenderer GridRenderer => gridRenderer;

        private bool hasAutoAnchoredGrid = false;

        // Khởi tạo ngay các lớp phông nền khi object được đánh thức.
        private void Awake()
        {
            // Tạo texture, sprite, material unlit và 3 lớp SpriteRenderer.
            InitializeBackdrop();
        }

        // Đảm bảo phông nền sẵn sàng, căn lưới theo phòng khởi đầu và đồng bộ ngay với camera.
        private void Start()
        {
            // Bảo đảm không bị bỏ sót khởi tạo nếu Awake chưa hoàn tất đầy đủ.
            InitializeBackdrop();
            // Tự động neo gốc lưới bản vẽ vào tâm phòng bắt đầu của dinh thự.
            AutoAnchorGridToStartingRoom();
            // Đồng bộ vị trí và kích thước các lớp nền theo camera tại thời điểm t = 0.
            SyncToCamera(0f);
        }

        // Căn lưới bản vẽ Gothic 14x14m khớp với hệ ô phòng thực tế của dinh thự
        // (neo theo tâm hiển thị của phòng khởi đầu cộng trừ nửa bước ô).
        public void AnchorGridToRoomCenter(Vector2 roomCenter)
        {
            // Tính nửa khoảng cách ô phòng và chặn tối thiểu để tránh chia cho 0 hoặc số âm.
            float half = Mathf.Max(1f, roomGridSpacing) * 0.5f;
            // Đưa gốc lưới về phần dư trong chu kỳ [0, roomGridSpacing) theo hai trục X, Y.
            roomGridOriginOffset = new Vector2(
                Mathf.Repeat(roomCenter.x + half, roomGridSpacing),
                Mathf.Repeat(roomCenter.y + half, roomGridSpacing)
            );
            // Đánh dấu đã neo lưới để không tự động ghi đè lại nữa.
            hasAutoAnchoredGrid = true;
        }

        // Tìm phòng đầu tiên trong scene và tự động căn gốc lưới theo tâm của phòng đó.
        private void AutoAnchorGridToStartingRoom()
        {
            // Bỏ qua nếu lưới đã được neo thủ công hoặc đã căn trước đó.
            if (hasAutoAnchoredGrid)
                return;

            // Tìm một RoomPiece đang tồn tại trong scene để làm mốc tọa độ.
            RoomPiece startingRoom = FindAnyObjectByType<RoomPiece>();
            // Nếu tìm thấy phòng thì lấy tâm hiển thị và neo lưới theo vị trí này.
            if (startingRoom != null)
            {
                Vector3 center = startingRoom.GetVisualCenter();
                AnchorGridToRoomCenter(new Vector2(center.x, center.y));
            }
        }

        // Khởi tạo camera mục tiêu, vật liệu unlit và dựng 3 lớp phông nền: trời, sương mù, lưới bản vẽ.
        public void InitializeBackdrop()
        {
            // Ưu tiên Camera.main, nếu chưa có thì tìm camera bất kỳ trong scene.
            targetCamera = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
            // Gán màu nền cho camera để vùng ngoài viewport luôn đồng bộ tông tối Gothic.
            if (targetCamera != null)
            {
                targetCamera.backgroundColor = cameraClearColor;
            }

            // Nếu cả 3 lớp SpriteRenderer đã tồn tại thì không tạo trùng lặp.
            if (IsInitialized)
                return;

            // Tìm shader không nhận sáng để phông nền giữ nguyên độ sâu màu.
            unlitMaterial = ResolveUnlitMaterial();

            // Tạo lớp bầu trời đêm 64x64 ở thứ tự vẽ xa nhất (-100) với chế độ Simple.
            skyTex = BuildSkyTexture(64, 64);
            skySprite = Sprite.Create(skyTex, new Rect(0, 0, skyTex.width, skyTex.height), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
            skyRenderer = CreateLayer("Backdrop_ObsidianSky", skySprite, Color.white, -100, SpriteDrawMode.Simple);

            // Tạo lớp sương mù bão 128x128 lặp vô tận (Tiled) ở lớp -95.
            mistTex = BuildMistTexture(128, 128);
            mistSprite = Sprite.Create(mistTex, new Rect(0, 0, mistTex.width, mistTex.height), new Vector2(0.5f, 0.5f), 12.8f, 0, SpriteMeshType.FullRect);
            mistRenderer = CreateLayer("Backdrop_StormMist", mistSprite, mistColor, -95, SpriteDrawMode.Tiled);

            // Tạo lớp lưới bản vẽ 128x128 ở lớp -90 với PPU = 128 / 14 để mỗi ô đúng bằng 14m x 14m.
            gridTex = BuildBlueprintGridTexture(128, 128);
            float gridPpu = 128f / Mathf.Max(1f, roomGridSpacing);
            gridSprite = Sprite.Create(gridTex, new Rect(0, 0, gridTex.width, gridTex.height), new Vector2(0.5f, 0.5f), gridPpu, 0, SpriteMeshType.FullRect);
            gridRenderer = CreateLayer("Backdrop_GothicGrid", gridSprite, blueprintGridColor, -90, SpriteDrawMode.Tiled);
        }

        // Tạo mới hoặc tái sử dụng GameObject con và cấu hình SpriteRenderer cho từng lớp nền.
        private SpriteRenderer CreateLayer(string childName, Sprite sprite, Color tint, int sortingOrder, SpriteDrawMode drawMode)
        {
            // Kiểm tra object con đã tồn tại chưa để tránh sinh object thừa khi gọi lại.
            Transform existing = transform.Find(childName);
            GameObject obj = existing != null ? existing.gameObject : new GameObject(childName);
            // Gắn làm con của controller và đẩy ra phía sau theo trục Z cục bộ.
            obj.transform.SetParent(transform, false);
            obj.transform.localPosition = new Vector3(0f, 0f, 10f);

            // Lấy hoặc thêm SpriteRenderer rồi gán sprite, màu nhuộm, lớp vẽ và chế độ lặp.
            SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
            if (sr == null) sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint;
            sr.sortingLayerName = "Default";
            sr.sortingOrder = sortingOrder;
            sr.drawMode = drawMode;
            // Áp dụng material unlit nếu tạo thành công.
            if (unlitMaterial != null)
            {
                sr.sharedMaterial = unlitMaterial;
            }
            // Trả về renderer của lớp vừa thiết lập.
            return sr;
        }

        // Cập nhật vị trí các lớp nền sau khi camera đã di chuyển xong trong frame.
        private void LateUpdate()
        {
            // Tự phục hồi khởi tạo nếu renderer chưa sẵn sàng.
            if (!IsInitialized)
                InitializeBackdrop();

            // Đồng bộ bầu trời, sương mù parallax và lưới theo thời gian thực.
            SyncToCamera(Time.time);
        }

        // Đồng bộ kích thước, vị trí bầu trời, sương mù trôi thị sai và lưới theo vùng nhìn camera.
        public void SyncToCamera(float elapsedTime)
        {
            // Tìm lại camera nếu bị hủy hoặc chưa được gán.
            if (targetCamera == null)
                targetCamera = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();

            // Không thể đồng bộ nếu thiếu camera hoặc chưa tạo xong các lớp sprite.
            if (targetCamera == null || !IsInitialized)
                return;

            // Tính kích thước vùng nhìn rộng dư 2.4 lần orthographicSize để che kín mép màn hình.
            Vector3 camPos = targetCamera.transform.position;
            float ortho = targetCamera.orthographic ? targetCamera.orthographicSize : 10f;
            float aspect = Mathf.Max(1.0f, targetCamera.aspect);
            float viewH = ortho * 2.4f;
            float viewW = viewH * aspect;

            // 1. Lớp bầu trời luôn bám tâm camera và co giãn vừa khít khung nhìn.
            if (skyRenderer != null)
            {
                skyRenderer.transform.position = new Vector3(camPos.x, camPos.y, 12f);
                skyRenderer.transform.localScale = new Vector3(viewW / 64f, viewH / 64f, 1f);
            }

            // 2. Sương mù bão trôi parallax (dùng số ô chẵn để tâm Tiled không bị nhảy khi zoom).
            if (mistRenderer != null)
            {
                float tileSpan = 10f;
                // Cộng độ dịch thị sai theo vị trí camera và độ trôi theo thời gian.
                float px = camPos.x * (1f - mistParallaxFactor) + elapsedTime * mistDriftSpeed.x;
                float py = camPos.y * (1f - mistParallaxFactor) + elapsedTime * mistDriftSpeed.y;
                // Cuộn vị trí sprite theo chu kỳ 1 ô để sương mù nối liền vô tận.
                float snappedX = camPos.x - Mathf.Repeat(px, tileSpan);
                float snappedY = camPos.y - Mathf.Repeat(py, tileSpan);
                mistRenderer.transform.position = new Vector3(snappedX, snappedY, 11f);
                // Tính số ô phủ dư quanh camera và ép về số chẵn.
                int mistTilesX = Mathf.CeilToInt((viewW + tileSpan * 4f) / tileSpan);
                int mistTilesY = Mathf.CeilToInt((viewH + tileSpan * 4f) / tileSpan);
                if ((mistTilesX & 1) != 0) mistTilesX++;
                if ((mistTilesY & 1) != 0) mistTilesY++;
                mistRenderer.size = new Vector2(mistTilesX * tileSpan, mistTilesY * tileSpan);
            }

            // 3. Lưới bản vẽ Gothic 14x14m khóa cố định theo tọa độ thế giới (ép số ô chẵn để mép ô không trượt khi zoom).
            if (gridRenderer != null)
            {
                float spacing = Mathf.Max(1f, roomGridSpacing);
                // Làm tròn vị trí gốc lưới xuống bội số gần nhất của kích thước phòng quanh camera.
                float gx = Mathf.Floor((camPos.x - roomGridOriginOffset.x) / spacing) * spacing + roomGridOriginOffset.x;
                float gy = Mathf.Floor((camPos.y - roomGridOriginOffset.y) / spacing) * spacing + roomGridOriginOffset.y;
                gridRenderer.transform.position = new Vector3(gx, gy, 10f);
                // Tính số ô lưới cần vẽ phủ kín khung nhìn và ép thành số chẵn.
                int gridTilesX = Mathf.CeilToInt((viewW + spacing * 4f) / spacing);
                int gridTilesY = Mathf.CeilToInt((viewH + spacing * 4f) / spacing);
                if ((gridTilesX & 1) != 0) gridTilesX++;
                if ((gridTilesY & 1) != 0) gridTilesY++;
                gridRenderer.size = new Vector2(gridTilesX * spacing, gridTilesY * spacing);
            }
        }

        // Tìm shader unlit 2D của URP, dự phòng về Sprites/Default nếu không có.
        private static Material ResolveUnlitMaterial()
        {
            // Ưu tiên shader Sprite-Unlit-Default của URP 2D.
            Shader unlitShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            // Dùng Sprites/Default nếu project chưa có shader URP.
            if (unlitShader == null)
                unlitShader = Shader.Find("Sprites/Default");

            // Khởi tạo Material mới nếu tìm thấy shader hợp lệ.
            return unlitShader != null ? new Material(unlitShader) : null;
        }

        // Sinh texture bầu trời đêm chuyển sắc theo chiều dọc, thêm nhiễu mây mờ và sao xa.
        private Texture2D BuildSkyTexture(int width, int height)
        {
            // Tạo texture RGBA32 chế độ kẹp biên (Clamp) và lọc mượt (Bilinear).
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            // Quét từng hàng pixel để pha màu gradient từ chân trời lên đỉnh trời.
            for (int y = 0; y < height; y++)
            {
                float t = (float)y / Mathf.Max(1, height - 1);
                Color baseCol = Color.Lerp(skyBottomColor, skyTopColor, t);
                // Quét từng cột pixel để thêm biến thiên mây Perlin và chấm sao ngẫu nhiên bằng hàm băm.
                for (int x = 0; x < width; x++)
                {
                    // Nhiễu mây nhẹ tạo chiều sâu không gian Gothic.
                    float n = Mathf.PerlinNoise(x * 0.09f + 3.1f, y * 0.09f + 1.7f);
                    Color c = baseCol + new Color(0.012f, 0.010f, 0.024f, 0f) * n;

                    // Rải vài ngôi sao mờ ở phần trên bầu trời bằng hash tọa độ cố định.
                    int hash = ((x * 73856093) ^ (y * 19349663)) & 0xFF;
                    if (hash == 7 && y > height / 3)
                    {
                        c = Color.Lerp(c, new Color(0.45f, 0.50f, 0.78f, 1f), 0.35f);
                    }
                    // Đảm bảo alpha đặc hoàn toàn cho nền trời.
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }

            // Đẩy dữ liệu pixel lên GPU và trả về texture.
            tex.Apply();
            return tex;
        }

        // Sinh texture sương mù bão lặp liền mạch bằng tổng hợp sóng lượng giác chu kỳ 2*PI.
        private static Texture2D BuildMistTexture(int width, int height)
        {
            // Tạo texture RGBA32 lặp biên (Repeat) để tiled không bị lộ đường nối.
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;

            // Quét từng pixel và tính mật độ sương mù theo hàm Sin/Cos tuần hoàn 2*PI.
            for (int y = 0; y < height; y++)
            {
                float v = (float)y / height * Mathf.PI * 2f;
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width * Mathf.PI * 2f;
                    // Chồng 3 lớp sóng tần số khác nhau để tạo vân mây mềm tự nhiên.
                    float w1 = Mathf.Sin(u + Mathf.Sin(v * 2f) * 0.7f) * Mathf.Cos(v + Mathf.Cos(u) * 0.5f);
                    float w2 = Mathf.Sin(u * 2f - v) * Mathf.Cos(v * 2f + u * 2f) * 0.5f;
                    float w3 = Mathf.Cos(u * 3f + v * 2f) * 0.25f;
                    // Chuẩn hóa về [0..1] rồi làm mềm rìa mây bằng SmoothStep.
                    float density = Mathf.Clamp01((w1 + w2 + w3) * 0.35f + 0.42f);
                    density = Mathf.SmoothStep(0.30f, 0.85f, density);
                    // Lưu mật độ vào kênh alpha trên nền màu trắng để SpriteRenderer tự nhuộm màu.
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, density));
                }
            }

            // Áp dụng thay đổi và trả về texture sương mù.
            tex.Apply();
            return tex;
        }

        // Sinh texture một ô lưới bản vẽ Gothic gồm viền nét đứt, điểm nhấn góc vàng và đường chia giữa mờ.
        private static Texture2D BuildBlueprintGridTexture(int width, int height)
        {
            // Dùng FilterMode.Point để nét kẻ pixel luôn sắc gọn khi phóng to/thu nhỏ.
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Point;

            // Khai báo bảng màu cho nền trong suốt, đường biên chính, góc nhấn và vạch chia giữa.
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color majorLine = new Color(1f, 1f, 1f, 0.75f);
            Color cornerAccent = new Color(1f, 0.92f, 0.72f, 1f);
            Color minorTick = new Color(0.85f, 0.9f, 1f, 0.25f);

            int half = width / 2;

            // Quét toàn bộ pixel để vẽ khung ô bản vẽ.
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool onEdgeX = x == 0 || x == width - 1;
                    bool onEdgeY = y == 0 || y == height - 1;
                    bool nearCorner = (x <= 5 || x >= width - 6) && (y <= 5 || y >= height - 6);
                    bool dashedMid = (x == half && (y % 8) < 2) || (y == half && (x % 8) < 2);

                    // Vẽ dấu góc màu vàng kem tại bốn góc ô.
                    if ((onEdgeX || onEdgeY) && nearCorner)
                    {
                        tex.SetPixel(x, y, cornerAccent);
                    }
                    // Vẽ viền nét đứt quanh chu vi ô phòng.
                    else if (onEdgeX || onEdgeY)
                    {
                        bool dash = onEdgeX ? ((y % 6) < 4) : ((x % 6) < 4);
                        tex.SetPixel(x, y, dash ? majorLine : clear);
                    }
                    // Vẽ đường dấu chấm mảnh chia đôi ô theo trục ngang và dọc.
                    else if (dashedMid)
                    {
                        tex.SetPixel(x, y, minorTick);
                    }
                    // Các vùng bên trong để trong suốt.
                    else
                    {
                        tex.SetPixel(x, y, clear);
                    }
                }
            }

            // Áp dụng pixel và trả về texture lưới.
            tex.Apply();
            return tex;
        }

        // Dọn toàn bộ sprite, texture và material sinh lúc runtime để tránh rò rỉ bộ nhớ.
        private void OnDestroy()
        {
            // Hủy lần lượt các đối tượng GPU đã tạo.
            DestroyRuntimeObject(skySprite);
            DestroyRuntimeObject(mistSprite);
            DestroyRuntimeObject(gridSprite);
            DestroyRuntimeObject(skyTex);
            DestroyRuntimeObject(mistTex);
            DestroyRuntimeObject(gridTex);
            DestroyRuntimeObject(unlitMaterial);
        }

        // Hủy Unity Object an toàn tùy theo đang ở chế độ Play hay Edit.
        private static void DestroyRuntimeObject(Object obj)
        {
            // Bỏ qua nếu đối tượng đã rỗng.
            if (obj == null) return;
            // Dùng Destroy khi đang chơi, ngược lại dùng DestroyImmediate trong Editor.
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
