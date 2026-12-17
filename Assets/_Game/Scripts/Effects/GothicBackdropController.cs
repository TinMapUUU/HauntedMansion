using UnityEngine;

namespace HauntedMansion.Effects
{
    /// <summary>
    /// Renders an unlit Gothic Hybrid backdrop behind all mansion rooms:
    /// 1) Midnight obsidian storm sky gradient (camera-locked, scales with orthographic size)
    /// 2) Slowly drifting parallax storm mist clouds
    /// 3) Subtle world-aligned 14x14m Gothic mansion blueprint / boardgame grid lines
    /// Uses Sprite-Unlit-Default / Sprites/Default so GlobalLight2D_Night and interior room lights never wash it out.
    /// </summary>
    public class GothicBackdropController : MonoBehaviour
    {
        [Header("Palette & Atmosphere")]
        [SerializeField] private Color cameraClearColor = new Color(0.031f, 0.031f, 0.063f, 1f); // #080810 midnight obsidian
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

        private void Awake()
        {
            InitializeBackdrop();
        }

        private void Start()
        {
            InitializeBackdrop();
            AutoAnchorGridToStartingRoom();
            SyncToCamera(0f);
        }

        /// <summary>
        /// Aligns the 14x14m Gothic blueprint grid to the mansion's actual room lattice
        /// (anchored to the starting room's visual center ± half room spacing).
        /// </summary>
        public void AnchorGridToRoomCenter(Vector2 roomCenter)
        {
            float half = Mathf.Max(1f, roomGridSpacing) * 0.5f;
            roomGridOriginOffset = new Vector2(
                Mathf.Repeat(roomCenter.x + half, roomGridSpacing),
                Mathf.Repeat(roomCenter.y + half, roomGridSpacing)
            );
            hasAutoAnchoredGrid = true;
        }

        private void AutoAnchorGridToStartingRoom()
        {
            if (hasAutoAnchoredGrid)
                return;

            RoomPiece startingRoom = FindAnyObjectByType<RoomPiece>();
            if (startingRoom != null)
            {
                Vector3 center = startingRoom.GetVisualCenter();
                AnchorGridToRoomCenter(new Vector2(center.x, center.y));
            }
        }

        public void InitializeBackdrop()
        {
            targetCamera = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
            if (targetCamera != null)
            {
                targetCamera.backgroundColor = cameraClearColor;
            }

            if (IsInitialized)
                return;

            unlitMaterial = ResolveUnlitMaterial();

            skyTex = BuildSkyTexture(64, 64);
            skySprite = Sprite.Create(skyTex, new Rect(0, 0, skyTex.width, skyTex.height), new Vector2(0.5f, 0.5f), 1f, 0, SpriteMeshType.FullRect);
            skyRenderer = CreateLayer("Backdrop_ObsidianSky", skySprite, Color.white, -100, SpriteDrawMode.Simple);

            mistTex = BuildMistTexture(128, 128);
            mistSprite = Sprite.Create(mistTex, new Rect(0, 0, mistTex.width, mistTex.height), new Vector2(0.5f, 0.5f), 12.8f, 0, SpriteMeshType.FullRect);
            mistRenderer = CreateLayer("Backdrop_StormMist", mistSprite, mistColor, -95, SpriteDrawMode.Tiled);

            gridTex = BuildBlueprintGridTexture(128, 128);
            // 128 pixels at PPU = 128 / 14 -> exactly 14m x 14m per tile!
            float gridPpu = 128f / Mathf.Max(1f, roomGridSpacing);
            gridSprite = Sprite.Create(gridTex, new Rect(0, 0, gridTex.width, gridTex.height), new Vector2(0.5f, 0.5f), gridPpu, 0, SpriteMeshType.FullRect);
            gridRenderer = CreateLayer("Backdrop_GothicGrid", gridSprite, blueprintGridColor, -90, SpriteDrawMode.Tiled);
        }

        private SpriteRenderer CreateLayer(string childName, Sprite sprite, Color tint, int sortingOrder, SpriteDrawMode drawMode)
        {
            Transform existing = transform.Find(childName);
            GameObject obj = existing != null ? existing.gameObject : new GameObject(childName);
            obj.transform.SetParent(transform, false);
            obj.transform.localPosition = new Vector3(0f, 0f, 10f);

            SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
            if (sr == null) sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint;
            sr.sortingLayerName = "Default";
            sr.sortingOrder = sortingOrder;
            sr.drawMode = drawMode;
            if (unlitMaterial != null)
            {
                sr.sharedMaterial = unlitMaterial;
            }
            return sr;
        }

        private void LateUpdate()
        {
            if (!IsInitialized)
                InitializeBackdrop();

            SyncToCamera(Time.time);
        }

        public void SyncToCamera(float elapsedTime)
        {
            if (targetCamera == null)
                targetCamera = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();

            if (targetCamera == null || !IsInitialized)
                return;

            Vector3 camPos = targetCamera.transform.position;
            float ortho = targetCamera.orthographic ? targetCamera.orthographicSize : 10f;
            float aspect = Mathf.Max(1.0f, targetCamera.aspect);
            float viewH = ortho * 2.4f;
            float viewW = viewH * aspect;

            // 1. Sky covers full camera frustum
            if (skyRenderer != null)
            {
                skyRenderer.transform.position = new Vector3(camPos.x, camPos.y, 12f);
                skyRenderer.transform.localScale = new Vector3(viewW / 64f, viewH / 64f, 1f);
            }

            // 2. Parallax drifting storm mist (even integer tile counts prevent center-pivot Tiled origin jumps on zoom)
            if (mistRenderer != null)
            {
                float tileSpan = 10f;
                float px = camPos.x * (1f - mistParallaxFactor) + elapsedTime * mistDriftSpeed.x;
                float py = camPos.y * (1f - mistParallaxFactor) + elapsedTime * mistDriftSpeed.y;
                float snappedX = camPos.x - Mathf.Repeat(px, tileSpan);
                float snappedY = camPos.y - Mathf.Repeat(py, tileSpan);
                mistRenderer.transform.position = new Vector3(snappedX, snappedY, 11f);
                int mistTilesX = Mathf.CeilToInt((viewW + tileSpan * 4f) / tileSpan);
                int mistTilesY = Mathf.CeilToInt((viewH + tileSpan * 4f) / tileSpan);
                if ((mistTilesX & 1) != 0) mistTilesX++;
                if ((mistTilesY & 1) != 0) mistTilesY++;
                mistRenderer.size = new Vector2(mistTilesX * tileSpan, mistTilesY * tileSpan);
            }

            // 3. World-anchored 14x14m Gothic mansion blueprint grid (even integer tile counts keep tile edges locked across zoom)
            if (gridRenderer != null)
            {
                float spacing = Mathf.Max(1f, roomGridSpacing);
                float gx = Mathf.Floor((camPos.x - roomGridOriginOffset.x) / spacing) * spacing + roomGridOriginOffset.x;
                float gy = Mathf.Floor((camPos.y - roomGridOriginOffset.y) / spacing) * spacing + roomGridOriginOffset.y;
                gridRenderer.transform.position = new Vector3(gx, gy, 10f);
                int gridTilesX = Mathf.CeilToInt((viewW + spacing * 4f) / spacing);
                int gridTilesY = Mathf.CeilToInt((viewH + spacing * 4f) / spacing);
                if ((gridTilesX & 1) != 0) gridTilesX++;
                if ((gridTilesY & 1) != 0) gridTilesY++;
                gridRenderer.size = new Vector2(gridTilesX * spacing, gridTilesY * spacing);
            }
        }

        private static Material ResolveUnlitMaterial()
        {
            Shader unlitShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (unlitShader == null)
                unlitShader = Shader.Find("Sprites/Default");

            return unlitShader != null ? new Material(unlitShader) : null;
        }

        private Texture2D BuildSkyTexture(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            for (int y = 0; y < height; y++)
            {
                float t = (float)y / Mathf.Max(1, height - 1);
                Color baseCol = Color.Lerp(skyBottomColor, skyTopColor, t);
                for (int x = 0; x < width; x++)
                {
                    // Subtle gothic vignette/horizon cloud variation + faint distant stars
                    float n = Mathf.PerlinNoise(x * 0.09f + 3.1f, y * 0.09f + 1.7f);
                    Color c = baseCol + new Color(0.012f, 0.010f, 0.024f, 0f) * n;

                    int hash = ((x * 73856093) ^ (y * 19349663)) & 0xFF;
                    if (hash == 7 && y > height / 3)
                    {
                        c = Color.Lerp(c, new Color(0.45f, 0.50f, 0.78f, 1f), 0.35f);
                    }
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D BuildMistTexture(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;

            // Seamless tileable soft storm cloud wisps using 2-pi periodic trigonometric noise
            for (int y = 0; y < height; y++)
            {
                float v = (float)y / height * Mathf.PI * 2f;
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width * Mathf.PI * 2f;
                    float w1 = Mathf.Sin(u + Mathf.Sin(v * 2f) * 0.7f) * Mathf.Cos(v + Mathf.Cos(u) * 0.5f);
                    float w2 = Mathf.Sin(u * 2f - v) * Mathf.Cos(v * 2f + u * 2f) * 0.5f;
                    float w3 = Mathf.Cos(u * 3f + v * 2f) * 0.25f;
                    float density = Mathf.Clamp01((w1 + w2 + w3) * 0.35f + 0.42f);
                    density = Mathf.SmoothStep(0.30f, 0.85f, density);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, density));
                }
            }

            tex.Apply();
            return tex;
        }

        private static Texture2D BuildBlueprintGridTexture(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Point;

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color majorLine = new Color(1f, 1f, 1f, 0.75f);
            Color cornerAccent = new Color(1f, 0.92f, 0.72f, 1f);
            Color minorTick = new Color(0.85f, 0.9f, 1f, 0.25f);

            int half = width / 2;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool onEdgeX = x == 0 || x == width - 1;
                    bool onEdgeY = y == 0 || y == height - 1;
                    bool nearCorner = (x <= 5 || x >= width - 6) && (y <= 5 || y >= height - 6);
                    bool dashedMid = (x == half && (y % 8) < 2) || (y == half && (x % 8) < 2);

                    if ((onEdgeX || onEdgeY) && nearCorner)
                    {
                        tex.SetPixel(x, y, cornerAccent);
                    }
                    else if (onEdgeX || onEdgeY)
                    {
                        // Subtle dotted gothic blueprint border
                        bool dash = onEdgeX ? ((y % 6) < 4) : ((x % 6) < 4);
                        tex.SetPixel(x, y, dash ? majorLine : clear);
                    }
                    else if (dashedMid)
                    {
                        tex.SetPixel(x, y, minorTick);
                    }
                    else
                    {
                        tex.SetPixel(x, y, clear);
                    }
                }
            }

            tex.Apply();
            return tex;
        }

        private void OnDestroy()
        {
            DestroyRuntimeObject(skySprite);
            DestroyRuntimeObject(mistSprite);
            DestroyRuntimeObject(gridSprite);
            DestroyRuntimeObject(skyTex);
            DestroyRuntimeObject(mistTex);
            DestroyRuntimeObject(gridTex);
            DestroyRuntimeObject(unlitMaterial);
        }

        private static void DestroyRuntimeObject(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
