using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HauntedMansion.UI
{
    /// <summary>
    /// Generates crisp, cached FilterMode.Point pixel-art sprites at runtime for:
    /// - Flat-topped isometric stone dice tray
    /// - Crimson wax seal for Betrayal parchment letters
    /// - Blood-red directional Boss arrow
    /// - Crisp pixel circle marker for Minimap entities
    /// - 2.5D die ground shadow
    /// - Dedicated Maniac Victory & Ghost Victory pixel-art illustrations
    /// </summary>
    public static class PixelArtUIGenerator
    {
        private static Sprite isometricStoneTraySprite;
        private static Sprite redWaxSealSprite;
        private static Sprite bloodRedArrowSprite;
        private static Sprite circleDotSprite;
        private static Sprite dieShadowSprite;
        private static Sprite dustRingSprite;
        private static Sprite[] isoDieFaces;
        private static Sprite[] isoDieTumbleFrames;
        private static Sprite maniacVictoryArtSprite;
        private static Sprite ghostVictoryArtSprite;
        private static Sprite whitePixelSprite;
        private static Sprite interactKeyBadgeSprite;
        private static Sprite softGlowHaloSprite;
        private static Sprite limeAimArrowSprite;
        private static Material unlitSpriteMaterial;
        private static FieldInfo light2DSortingLayersField;

        public static Sprite GetWhitePixelSprite()
        {
            if (whitePixelSprite != null) return whitePixelSprite;
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    tex.SetPixel(x, y, Color.white);
            tex.Apply();
            whitePixelSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return whitePixelSprite;
        }

        /// <summary>
        /// Crisp 20x22 pixel-art gothic [E] interaction keycap badge with a tiny downward pointer.
        /// White-tintable face so callers can color-code it by readiness state (locked/armed/ready/arcane).
        /// </summary>
        public static Sprite GetInteractKeyBadgeSprite()
        {
            if (interactKeyBadgeSprite != null) return interactKeyBadgeSprite;

            const int w = 20;
            const int h = 22;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color clear = Color.clear;
            Color outline = new Color(0.10f, 0.07f, 0.06f, 1f);
            Color bevelTop = new Color(1.00f, 1.00f, 1.00f, 1f);
            Color face = new Color(0.92f, 0.90f, 0.86f, 1f);
            Color bevelBottom = new Color(0.68f, 0.64f, 0.58f, 1f);
            Color letterInk = new Color(0.11f, 0.08f, 0.06f, 1f);

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, clear);

            // Keycap body: x in [1..18], y in [4..20] (chamfered corners)
            for (int y = 4; y <= 20; y++)
            {
                for (int x = 1; x <= 18; x++)
                {
                    bool corner = (x == 1 || x == 18) && (y == 4 || y == 20);
                    if (corner) continue;

                    bool isBorder = (x == 1 || x == 18 || y == 4 || y == 20) ||
                                    ((x == 2 || x == 17) && (y == 5 || y == 19));
                    if (isBorder)
                    {
                        tex.SetPixel(x, y, outline);
                    }
                    else if (y >= 18)
                    {
                        tex.SetPixel(x, y, bevelTop);
                    }
                    else if (y <= 6)
                    {
                        tex.SetPixel(x, y, bevelBottom);
                    }
                    else
                    {
                        tex.SetPixel(x, y, face);
                    }
                }
            }

            // Downward pointer notch at bottom center (y=1..4)
            for (int x = 7; x <= 12; x++) tex.SetPixel(x, 4, bevelBottom);
            tex.SetPixel(7, 3, outline); tex.SetPixel(8, 3, bevelBottom); tex.SetPixel(9, 3, bevelBottom);
            tex.SetPixel(10, 3, bevelBottom); tex.SetPixel(11, 3, bevelBottom); tex.SetPixel(12, 3, outline);
            tex.SetPixel(8, 2, outline); tex.SetPixel(9, 2, bevelBottom); tex.SetPixel(10, 2, bevelBottom); tex.SetPixel(11, 2, outline);
            tex.SetPixel(9, 1, outline); tex.SetPixel(10, 1, outline);

            // Bold pixel letter 'E' centered inside keycap: x in [6..13], y in [8..16]
            FillRect(tex, 6, 8, 2, 9, letterInk);   // Left vertical stem
            FillRect(tex, 6, 15, 8, 2, letterInk);  // Top horizontal bar
            FillRect(tex, 6, 12, 7, 2, letterInk);  // Middle horizontal bar
            FillRect(tex, 6, 8, 8, 2, letterInk);   // Bottom horizontal bar

            tex.Apply();
            interactKeyBadgeSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 20f);
            return interactKeyBadgeSprite;
        }

        /// <summary>
        /// Cached URP 2D Sprite-Unlit material so floating [E] interaction badges and glow halos
        /// remain vivid and readable even in dark rooms or when the player's lantern is dimmed.
        /// </summary>
        public static Material GetUnlitSpriteMaterial()
        {
            if (unlitSpriteMaterial != null)
                return unlitSpriteMaterial;

            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                         ?? Shader.Find("Sprites/Default");
            if (shader != null)
            {
                unlitSpriteMaterial = new Material(shader)
                {
                    name = "Runtime_InteractCue_Unlit",
                    hideFlags = HideFlags.HideAndDontSave
                };
            }
            return unlitSpriteMaterial;
        }

        /// <summary>
        /// Cached soft radial glow halo sprite (white-tintable) used behind interactive levers,
        /// ritual portals, and pickups so visual cues glow unmistakably regardless of Light2D layers.
        /// </summary>
        public static Sprite GetSoftGlowHaloSprite()
        {
            if (softGlowHaloSprite != null)
                return softGlowHaloSprite;

            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float maxDist = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center) / maxDist;
                    float falloff = Mathf.Clamp01(1f - d);
                    float alpha = falloff * falloff * (0.35f + 0.65f * falloff);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            softGlowHaloSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
            return softGlowHaloSprite;
        }

        /// <summary>
        /// Configures a runtime-created URP 2D Light2D to illuminate ALL configured sorting layers
        /// (Floor, Walls, Props, Characters, Foreground, Default) instead of only Default.
        /// </summary>
        public static void ApplyAllSortingLayersToLight2D(Light2D light)
        {
            if (light == null)
                return;

            SortingLayer[] layers = SortingLayer.layers;
            if (layers == null || layers.Length == 0)
                return;

            int[] ids = new int[layers.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                ids[i] = layers[i].id;
            }

            if (light2DSortingLayersField == null)
            {
                light2DSortingLayersField = typeof(Light2D).GetField(
                    "m_ApplyToSortingLayers",
                    BindingFlags.NonPublic | BindingFlags.Instance);
            }

            if (light2DSortingLayersField != null)
            {
                light2DSortingLayersField.SetValue(light, ids);
                // Re-enable toggles internal Light2DManager registration cleanly when active
                if (light.enabled && light.gameObject.activeInHierarchy)
                {
                    light.enabled = false;
                    light.enabled = true;
                }
            }
        }

        /// <summary>
        /// Flat-topped isometric pixel-art stone dice tray (inspired by gothic stone pedestal,
        /// completely clear center for bouncing 2.5D dice).
        /// </summary>
        public static Sprite GetIsometricStoneTraySprite()
        {
            if (isometricStoneTraySprite != null) return isometricStoneTraySprite;

            const int w = 160;
            const int h = 96;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color clear = new Color(0, 0, 0, 0);
            Color outline = Hex("#14111A");
            Color stoneSideDark = Hex("#2B2C38");
            Color stoneSideMid = Hex("#3E4252");
            Color rimLight = Hex("#737B91");
            Color rimMid = Hex("#52586B");
            Color trayFloorA = Hex("#242632");
            Color trayFloorB = Hex("#2D3040");
            Color runeGold = Hex("#B89048");
            Color mossAccent = Hex("#3A5A46");

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, clear);

            // Draw beveled isometric octagon-diamond platform:
            // Top flat surface centered at (80, 54), half-width 72, half-height 34, side thickness 14px below.
            float cx = w * 0.5f;
            float topCy = 54f;
            float rx = 72f;
            float ry = 34f;

            bool InsideIso(float px, float py, float radX, float radY)
            {
                float nx = Mathf.Abs(px - cx) / radX;
                float ny = Mathf.Abs(py - topCy) / radY;
                // Chamfered isometric octagon for wider dice space
                return (nx + ny <= 1.28f) && (nx <= 1.0f) && (ny <= 1.0f);
            }

            // 1. Extruded stone base thickness (y shifted down by 14px)
            for (int y = 4; y < h; y++)
            {
                for (int x = 2; x < w - 2; x++)
                {
                    bool inBottom = InsideIso(x, y + 14f, rx, ry);
                    bool inTop = InsideIso(x, y, rx, ry);
                    if (inBottom && !inTop && y < topCy)
                    {
                        bool brickLine = ((x + (y / 4) * 7) % 14 == 0) || (y % 5 == 0);
                        Color c = (x < cx) ? stoneSideMid : stoneSideDark;
                        if (brickLine) c = Color.Lerp(c, outline, 0.45f);
                        tex.SetPixel(x, y, c);
                    }
                }
            }

            // 2. Top beveled rim & flat recessed slate floor
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (!InsideIso(x, y, rx, ry)) continue;

                    bool inInner = InsideIso(x, y, rx - 8f, ry - 5f);
                    bool inBorder = !InsideIso(x, y, rx - 2f, ry - 2f);

                    if (inBorder)
                    {
                        tex.SetPixel(x, y, outline);
                    }
                    else if (!inInner)
                    {
                        // Stone bevel rim (lighter on north-west, darker on south-east)
                        bool topBevel = y > topCy;
                        Color rim = topBevel ? rimLight : rimMid;
                        if (((x * 13 + y * 7) & 31) == 0) rim = mossAccent;
                        else if (((x + y) % 11) == 0) rim = Color.Lerp(rim, outline, 0.25f);
                        tex.SetPixel(x, y, rim);
                    }
                    else
                    {
                        // Recessed inner flat stone felt surface with subtle grid tiles
                        bool tileEdge = ((x % 16) == 0) || ((y % 12) == 0);
                        bool checker = (((x / 16) + (y / 12)) & 1) == 0;
                        Color floor = checker ? trayFloorA : trayFloorB;
                        if (tileEdge) floor = Color.Lerp(floor, outline, 0.28f);

                        // Inner bevel shadow near top edge
                        if (!InsideIso(x, y - 2f, rx - 9f, ry - 6f))
                            floor = Color.Lerp(floor, outline, 0.45f);

                        tex.SetPixel(x, y, floor);
                    }
                }
            }

            // 3. Subtle golden corner rune pips on the rim
            int[,] runePoints = { { 80, 84 }, { 80, 24 }, { 14, 54 }, { 146, 54 } };
            for (int i = 0; i < 4; i++)
            {
                int rxp = runePoints[i, 0];
                int ryp = runePoints[i, 1];
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        if (Mathf.Abs(dx) + Mathf.Abs(dy) <= 1)
                            tex.SetPixel(rxp + dx, ryp + dy, runeGold);
            }

            tex.Apply();
            isometricStoneTraySprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            return isometricStoneTraySprite;
        }

        public static Sprite GetRedWaxSealSprite()
        {
            if (redWaxSealSprite != null) return redWaxSealSprite;

            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color clear = new Color(0, 0, 0, 0);
            Color outline = Hex("#3A0A12");
            Color waxDark = Hex("#7A1220");
            Color waxMain = Hex("#B81D2E");
            Color waxLight = Hex("#E04554");
            Color crestGold = Hex("#E8C476");

            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float wobble = Mathf.Sin(Mathf.Atan2(dy, dx) * 7f) * 0.9f;
                    float radius = 13.0f + wobble;

                    if (dist > radius)
                    {
                        tex.SetPixel(x, y, clear);
                    }
                    else if (dist > radius - 1.5f)
                    {
                        tex.SetPixel(x, y, outline);
                    }
                    else if (dist > 9.2f)
                    {
                        tex.SetPixel(x, y, (dy > 0 && dx < 4) ? waxLight : waxMain);
                    }
                    else if (dist > 7.8f)
                    {
                        tex.SetPixel(x, y, waxDark);
                    }
                    else
                    {
                        // Inner embossed disc with gothic diamond emblem
                        bool emblem = (Mathf.Abs(dx) + Mathf.Abs(dy) <= 4.2f && Mathf.Abs(dx) + Mathf.Abs(dy) >= 2.2f)
                                   || (Mathf.Abs(dx) <= 1.0f && Mathf.Abs(dy) <= 1.0f);
                        tex.SetPixel(x, y, emblem ? crestGold : waxMain);
                    }
                }
            }

            tex.Apply();
            redWaxSealSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
            return redWaxSealSprite;
        }

        /// <summary>
        /// Sharp pixel-art blood-red arrow pointing RIGHT (+X) at rotation 0 degrees.
        /// </summary>
        public static Sprite GetBloodRedArrowSprite()
        {
            if (bloodRedArrowSprite != null) return bloodRedArrowSprite;

            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color clear = new Color(0, 0, 0, 0);
            Color outline = Hex("#2B0308");
            Color darkRed = Hex("#8C0E1B");
            Color bloodRed = Hex("#C9182B");
            Color highlight = Hex("#FF4D5E");

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, clear);

            // Arrow pointing right: tip at (29, 16), barb corners at (8, 4) and (8, 28), inner notch at (14, 16)
            for (int y = 2; y < size - 2; y++)
            {
                float dy = Mathf.Abs(y - 15.5f);
                for (int x = 4; x < size - 2; x++)
                {
                    // Outer triangle x from 6 to 29
                    float maxHalfH = Mathf.Lerp(12.5f, 0f, (x - 6f) / 23f);
                    // Inner tail notch
                    float minX = 13f - dy * 0.55f;
                    if (x >= minX && dy <= maxHalfH && x >= 6)
                    {
                        bool edge = (dy > maxHalfH - 1.6f) || (x < minX + 1.6f);
                        if (edge) tex.SetPixel(x, y, outline);
                        else if (y > 16 && dy < maxHalfH - 3f) tex.SetPixel(x, y, highlight);
                        else if (y < 14) tex.SetPixel(x, y, darkRed);
                        else tex.SetPixel(x, y, bloodRed);
                    }
                }
            }

            tex.Apply();
            bloodRedArrowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
            return bloodRedArrowSprite;
        }

        public static Sprite GetCircleDotSprite()
        {
            if (circleDotSprite != null) return circleDotSprite;

            const int size = 16;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            float c = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                    if (d <= 5.8f) tex.SetPixel(x, y, Color.white);
                    else if (d <= 7.2f) tex.SetPixel(x, y, new Color(0.08f, 0.08f, 0.12f, 0.95f));
                    else tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            circleDotSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
            return circleDotSprite;
        }

        public static Sprite GetDieShadowSprite()
        {
            if (dieShadowSprite != null) return dieShadowSprite;

            const int w = 24;
            const int h = 12;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x - cx) / (w * 0.45f);
                    float ny = (y - cy) / (h * 0.45f);
                    float d = nx * nx + ny * ny;
                    if (d <= 1.0f)
                        tex.SetPixel(x, y, new Color(0f, 0f, 0f, Mathf.Lerp(0.65f, 0.15f, d)));
                    else
                        tex.SetPixel(x, y, Color.clear);
                }
            }
            tex.Apply();
            dieShadowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            return dieShadowSprite;
        }

        /// <summary>
        /// Pixel-art impact dust ring that puffs outward when a 3/4 die hits the stone tray.
        /// </summary>
        public static Sprite GetDustRingSprite()
        {
            if (dustRingSprite != null) return dustRingSprite;

            const int w = 32;
            const int h = 16;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            Color dustLight = Hex("#E8E2D0");
            Color dustMid = Hex("#A9A295");

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = (x - cx) / 14.0f;
                    float ny = (y - cy) / 6.2f;
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    if (r >= 0.62f && r <= 1.0f)
                    {
                        bool puffBreak = ((x * 7 + y * 13) % 11) == 0 && r > 0.85f;
                        if (puffBreak)
                        {
                            tex.SetPixel(x, y, Color.clear);
                        }
                        else
                        {
                            float alpha = Mathf.Lerp(0.85f, 0.25f, (r - 0.62f) / 0.38f);
                            Color c = r < 0.80f ? dustLight : dustMid;
                            c.a = alpha;
                            tex.SetPixel(x, y, c);
                        }
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }

            tex.Apply();
            dustRingSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            return dustRingSprite;
        }

        /// <summary>
        /// Chunky 3/4 isometric pixel-art die cube sprite (32x32) with shaded Top/Left/Right faces,
        /// beveled bone-ivory edges, and crisp carved 0 / 1 / 2 markings on the top face.
        /// </summary>
        public static Sprite GetIsoDieFaceSprite(int faceValue)
        {
            if (isoDieFaces == null || isoDieFaces.Length < 3 || isoDieFaces[0] == null)
            {
                isoDieFaces = new Sprite[3];
                isoDieFaces[0] = BuildIsoDieCubeSprite(0);
                isoDieFaces[1] = BuildIsoDieCubeSprite(1);
                isoDieFaces[2] = BuildIsoDieCubeSprite(2);
            }

            int idx = Mathf.Clamp(faceValue, 0, 2);
            return isoDieFaces[idx];
        }

        /// <summary>
        /// 8 distinct 3/4 isometric mid-air tumbling cube frames (32x32) so dice look genuinely 3D
        /// while tumbling through the air rather than spinning a flat 2D square.
        /// </summary>
        public static Sprite[] GetIsoDieTumbleFrames()
        {
            if (isoDieTumbleFrames != null && isoDieTumbleFrames.Length == 8 && isoDieTumbleFrames[0] != null)
                return isoDieTumbleFrames;

            isoDieTumbleFrames = new Sprite[8];
            for (int f = 0; f < 8; f++)
            {
                isoDieTumbleFrames[f] = BuildIsoDieTumbleFrame(f);
            }
            return isoDieTumbleFrames;
        }

        private static Sprite BuildIsoDieCubeSprite(int faceValue)
        {
            const int s = 32;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color clear = Color.clear;
            Color outline = Hex("#19131F");
            Color topBright = Hex("#F7EEDB");
            Color topHighlight = Hex("#FFF9EC");
            Color topEdge = Hex("#DFD0B4");
            Color leftMid = Hex("#C9B798");
            Color leftShadow = Hex("#B19E7E");
            Color rightDark = Hex("#87765D");
            Color rightDeep = Hex("#6B5C47");
            Color pipBlank = Hex("#7A7065");
            Color pipInk = Hex("#221720");
            Color pipCrimson = Hex("#C9182B");
            Color pipGold = Hex("#F0B84B");

            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, clear);

            // Isometric cube geometry in 32x32 pixel grid:
            // Top diamond center: (15.5, 22), halfW=12, halfH=7  (y from 15..29)
            // Left face: x from 3..15, y drops 11px below top diamond lower-left edge
            // Right face: x from 16..28, y drops 11px below top diamond lower-right edge
            float cx = 15.5f;
            float topCy = 22.0f;
            float halfW = 12.0f;
            float halfH = 7.0f;
            float wallH = 11.5f;

            for (int y = 1; y < s - 1; y++)
            {
                for (int x = 1; x < s - 1; x++)
                {
                    float dx = x - cx;
                    float adx = Mathf.Abs(dx);
                    if (adx > halfW + 1.0f) continue;

                    // Top diamond bounds at this x
                    float spanY = halfH * (1f - adx / halfW);
                    float topMaxY = topCy + spanY;
                    float topMinY = topCy - spanY;
                    float botMinY = topMinY - wallH;

                    if (y >= botMinY - 1.0f && y <= topMaxY + 1.0f && adx <= halfW + 0.9f)
                    {
                        bool outerEdge = (adx >= halfW - 0.55f) ||
                                         (y >= topMaxY - 0.65f) ||
                                         (y <= botMinY + 0.65f);

                        if (outerEdge)
                        {
                            tex.SetPixel(x, y, outline);
                        }
                        else if (y >= topMinY - 0.35f)
                        {
                            // Top isometric face
                            bool topBevel = (y >= topMaxY - 1.8f && dx < 2f);
                            bool bottomBevel = (y <= topMinY + 0.9f);
                            Color c = topBevel ? topHighlight : (bottomBevel ? topEdge : topBright);
                            tex.SetPixel(x, y, c);
                        }
                        else
                        {
                            // Vertical extruded faces (Left vs Right separated by center vertical ridge at x=15/16)
                            bool ridge = Mathf.Abs(dx) < 0.7f;
                            if (ridge)
                            {
                                tex.SetPixel(x, y, Hex("#524536"));
                            }
                            else if (dx < 0f)
                            {
                                bool lowerShade = y < botMinY + 3.0f;
                                tex.SetPixel(x, y, lowerShade ? leftShadow : leftMid);
                            }
                            else
                            {
                                bool lowerShade = y < botMinY + 3.0f;
                                tex.SetPixel(x, y, lowerShade ? rightDeep : rightDark);
                            }
                        }
                    }
                }
            }

            // Subtle carved side pips on left/right faces for unmistakable 3D die look
            DrawTinyPip(tex, 9, 11, Hex("#695A48"));
            DrawTinyPip(tex, 22, 11, Hex("#3F352B"));
            DrawTinyPip(tex, 25, 13, Hex("#3F352B"));

            // Crisp carved face marking on top diamond (centered around x=15..16, y=22)
            if (faceValue == 0)
            {
                // Carved isometric '0' oval ring (slate-recessed) so 0 reads instantly as ZERO
                int[,] zeroPixels =
                {
                    { 14, 25 }, { 15, 25 }, { 16, 25 }, { 17, 25 },
                    { 13, 24 }, { 18, 24 },
                    { 13, 23 }, { 18, 23 },
                    { 13, 22 }, { 18, 22 },
                    { 13, 21 }, { 18, 21 },
                    { 13, 20 }, { 18, 20 },
                    { 14, 19 }, { 15, 19 }, { 16, 19 }, { 17, 19 }
                };
                for (int i = 0; i < zeroPixels.GetLength(0); i++)
                    tex.SetPixel(zeroPixels[i, 0], zeroPixels[i, 1], pipBlank);
            }
            else if (faceValue == 1)
            {
                // Bold central carved '1' glyph / emblem in deep obsidian ink
                int[,] onePixels =
                {
                    { 15, 25 }, { 16, 25 },
                    { 14, 24 }, { 15, 24 }, { 16, 24 },
                    { 15, 23 }, { 16, 23 },
                    { 15, 22 }, { 16, 22 },
                    { 15, 21 }, { 16, 21 },
                    { 15, 20 }, { 16, 20 },
                    { 13, 19 }, { 14, 19 }, { 15, 19 }, { 16, 19 }, { 17, 19 }, { 18, 19 }
                };
                for (int i = 0; i < onePixels.GetLength(0); i++)
                    tex.SetPixel(onePixels[i, 0], onePixels[i, 1], pipInk);
                tex.SetPixel(15, 25, pipGold);
            }
            else
            {
                // Bold carved crimson-gold '2' glyph + twin flanking pips so rolling 2 pops!
                int[,] twoPixels =
                {
                    { 13, 25 }, { 14, 25 }, { 15, 25 }, { 16, 25 }, { 17, 25 },
                    { 12, 24 }, { 17, 24 }, { 18, 24 },
                    { 16, 23 }, { 17, 23 },
                    { 14, 22 }, { 15, 22 }, { 16, 22 },
                    { 13, 21 }, { 14, 21 },
                    { 12, 20 }, { 13, 20 },
                    { 12, 19 }, { 13, 19 }, { 14, 19 }, { 15, 19 }, { 16, 19 }, { 17, 19 }, { 18, 19 }
                };
                for (int i = 0; i < twoPixels.GetLength(0); i++)
                    tex.SetPixel(twoPixels[i, 0], twoPixels[i, 1], pipCrimson);
                // Gold accent glint on top stroke of 2
                tex.SetPixel(14, 25, pipGold);
                tex.SetPixel(15, 25, pipGold);
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
        }

        private static Sprite BuildIsoDieTumbleFrame(int frameIndex)
        {
            const int s = 32;
            Texture2D tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color clear = Color.clear;
            Color outline = Hex("#19131F");
            Color lightFace = Hex("#F5EBD6");
            Color midFace = Hex("#C6B494");
            Color darkFace = Hex("#827158");
            Color pipCol = (frameIndex % 3 == 2) ? Hex("#C9182B") : Hex("#261B24");

            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, clear);

            // Project a genuine rotating 3D unit cube in 3/4 orthographic perspective across 8 tumble angles!
            float yaw = frameIndex * (Mathf.PI * 0.25f) + 0.35f;
            float pitch = 0.52f + Mathf.Sin(frameIndex * Mathf.PI * 0.5f) * 0.48f;
            float roll = Mathf.Cos(frameIndex * Mathf.PI * 0.25f) * 0.55f;

            Quaternion rot = Quaternion.Euler(pitch * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg, roll * Mathf.Rad2Deg);
            Vector3[] normals =
            {
                Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.forward, Vector3.back
            };
            Vector3[] tangentsU =
            {
                Vector3.right, Vector3.right, Vector3.up, Vector3.up, Vector3.right, Vector3.right
            };
            Vector3[] tangentsV =
            {
                Vector3.forward, Vector3.back, Vector3.forward, Vector3.back, Vector3.up, Vector3.down
            };
            int[] faceValues = { 2, 0, 1, 1, 0, 0 };

            float scale = 9.2f;
            Vector2 center = new Vector2(15.5f, 15.5f);
            Vector3 lightDir = new Vector3(-0.45f, 0.78f, -0.43f).normalized;

            bool[,] filled = new bool[s, s];

            for (int f = 0; f < 6; f++)
            {
                Vector3 n = rot * normals[f];
                // Camera looks along +Z toward origin (front faces have n.z < 0)
                if (n.z >= -0.02f) continue;

                Vector3 u = rot * tangentsU[f];
                Vector3 v = rot * tangentsV[f];

                float ndl = Vector3.Dot(n, lightDir);
                Color faceCol = ndl > 0.35f ? lightFace : (ndl > -0.15f ? midFace : darkFace);

                // Rasterize face quad by sampling UV in [-1, 1]
                for (float fv = -1f; fv <= 1f; fv += 0.04f)
                {
                    for (float fu = -1f; fu <= 1f; fu += 0.04f)
                    {
                        Vector3 pt = (n + u * fu + v * fv) * scale;
                        int px = Mathf.RoundToInt(center.x + pt.x);
                        int py = Mathf.RoundToInt(center.y + pt.y);
                        if (px < 1 || px >= s - 1 || py < 1 || py >= s - 1) continue;

                        bool isSeam = Mathf.Abs(fu) > 0.90f || Mathf.Abs(fv) > 0.90f;
                        bool isPip = false;
                        int fvVal = faceValues[f];
                        if (fvVal == 1)
                        {
                            isPip = (fu * fu + fv * fv) < 0.09f;
                        }
                        else if (fvVal == 2)
                        {
                            float d1 = (fu - 0.36f) * (fu - 0.36f) + (fv - 0.36f) * (fv - 0.36f);
                            float d2 = (fu + 0.36f) * (fu + 0.36f) + (fv + 0.36f) * (fv + 0.36f);
                            isPip = d1 < 0.07f || d2 < 0.07f;
                        }

                        tex.SetPixel(px, py, isSeam ? outline : (isPip ? pipCol : faceCol));
                        filled[px, py] = true;
                    }
                }
            }

            // Crisp 1px pixel-art outer outline around projected cube silhouette
            for (int y = 1; y < s - 1; y++)
            {
                for (int x = 1; x < s - 1; x++)
                {
                    if (filled[x, y]) continue;
                    if (filled[x - 1, y] || filled[x + 1, y] || filled[x, y - 1] || filled[x, y + 1])
                    {
                        tex.SetPixel(x, y, outline);
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
        }

        private static void DrawTinyPip(Texture2D tex, int x, int y, Color c)
        {
            if (x > 0 && x < tex.width - 1 && y > 0 && y < tex.height - 1)
            {
                tex.SetPixel(x, y, c);
                tex.SetPixel(x + 1, y, c);
            }
        }

        /// <summary>
        /// Dedicated pixel-art illustration for Maniac Victory:
        /// Crimson-brass wine cellar arch, snapped winch cable, shattered iron chandelier & broken barrels.
        /// </summary>
        public static Sprite GetManiacVictoryArtworkSprite()
        {
            if (maniacVictoryArtSprite != null) return maniacVictoryArtSprite;

            const int w = 128;
            const int h = 72;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };

            Color bgWall = Hex("#241118");
            Color brick = Hex("#3A1B24");
            Color floorDark = Hex("#1C151B");
            Color floorLight = Hex("#2E232B");
            Color barrelWood = Hex("#6B3A26");
            Color barrelRim = Hex("#3B2016");
            Color ironDark = Hex("#2B2F3B");
            Color ironLight = Hex("#6D768C");
            Color brassGold = Hex("#D6A647");
            Color crimsonGlow = Hex("#B8293D");
            Color emberOrange = Hex("#F08A3C");

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (y < 24)
                    {
                        bool tile = ((x / 8 + y / 4) & 1) == 0;
                        tex.SetPixel(x, y, tile ? floorLight : floorDark);
                    }
                    else
                    {
                        bool mortar = (y % 6 == 0) || ((x + (y / 6) * 4) % 10 == 0);
                        Color wallCol = mortar ? bgWall : brick;
                        // Warm vignette glow from center
                        float dist = Vector2.Distance(new Vector2(x, y), new Vector2(64, 34)) / 65f;
                        wallCol = Color.Lerp(Color.Lerp(wallCol, crimsonGlow, 0.25f), bgWall, Mathf.Clamp01(dist));
                        tex.SetPixel(x, y, wallCol);
                    }
                }
            }

            // Left & right oak wine barrels
            FillRect(tex, 12, 16, 18, 22, barrelWood);
            FillRect(tex, 12, 20, 18, 2, barrelRim);
            FillRect(tex, 12, 31, 18, 2, barrelRim);
            FillRect(tex, 98, 16, 18, 22, barrelWood);
            FillRect(tex, 98, 20, 18, 2, barrelRim);
            FillRect(tex, 98, 31, 18, 2, barrelRim);

            // Snapped iron chain hanging from ceiling
            for (int y = 44; y < h - 2; y++)
            {
                int sway = (y % 4 < 2) ? 0 : 1;
                tex.SetPixel(64 + sway, y, (y % 3 == 0) ? ironLight : ironDark);
                tex.SetPixel(65 + sway, y, ironDark);
            }

            // Shattered wrought-iron chandelier crashed on cellar floor (center)
            FillRect(tex, 38, 13, 52, 5, ironDark);
            FillRect(tex, 42, 18, 44, 4, ironLight);
            FillRect(tex, 48, 22, 32, 3, brassGold);
            // Bent candle arms & extinguished/ember sparks
            FillRect(tex, 43, 21, 3, 7, brassGold);
            FillRect(tex, 62, 24, 4, 8, brassGold);
            FillRect(tex, 82, 20, 3, 7, brassGold);
            tex.SetPixel(44, 29, emberOrange);
            tex.SetPixel(64, 33, emberOrange);
            tex.SetPixel(83, 28, emberOrange);

            // Crimson case-closed wax seal corner accents & frame
            DrawBorder(tex, w, h, brassGold, 2);
            tex.Apply();
            maniacVictoryArtSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            return maniacVictoryArtSprite;
        }

        /// <summary>
        /// Dedicated pixel-art illustration for Ghost Victory:
        /// Arcane violet-moonlight void portal sealing the Spectre amid shattered obsidian mirrors.
        /// </summary>
        public static Sprite GetGhostVictoryArtworkSprite()
        {
            if (ghostVictoryArtSprite != null) return ghostVictoryArtSprite;

            const int w = 128;
            const int h = 72;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };

            Color nightVoid = Hex("#0D0B1E");
            Color arcaneIndigo = Hex("#1F163D");
            Color portalOuter = Hex("#6D2FD6");
            Color portalMid = Hex("#A95CFF");
            Color portalCore = Hex("#52E8FF");
            Color moonSilver = Hex("#E8F3FF");
            Color mirrorFrame = Hex("#5B6380");

            Vector2 center = new Vector2(64f, 36f);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x - center.x;
                    float dy = y - center.y;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);

                    if (dist < 24f)
                    {
                        float swirl = Mathf.Sin(angle * 4f + dist * 0.45f);
                        if (dist < 7f) tex.SetPixel(x, y, portalCore);
                        else if (dist < 15f) tex.SetPixel(x, y, swirl > 0f ? portalCore : portalMid);
                        else tex.SetPixel(x, y, swirl > 0f ? portalMid : portalOuter);
                    }
                    else
                    {
                        Color bg = Color.Lerp(arcaneIndigo, nightVoid, Mathf.Clamp01((dist - 24f) / 42f));
                        // Starlit void specks
                        if (((x * 37 + y * 91) % 193) == 0)
                            bg = moonSilver;
                        tex.SetPixel(x, y, bg);
                    }
                }
            }

            // Gothic stone arch around portal
            for (int y = 8; y <= 58; y++)
            {
                for (int x = 34; x <= 94; x++)
                {
                    float dArch = Vector2.Distance(new Vector2(x, y), new Vector2(64f, 36f));
                    if (dArch >= 24f && dArch <= 28f && y >= 14)
                    {
                        tex.SetPixel(x, y, ((x + y) % 5 == 0) ? portalMid : mirrorFrame);
                    }
                }
            }

            // Crescent moon top-left
            for (int y = 50; y <= 65; y++)
            {
                for (int x = 10; x <= 25; x++)
                {
                    float d1 = Vector2.Distance(new Vector2(x, y), new Vector2(17, 58));
                    float d2 = Vector2.Distance(new Vector2(x, y), new Vector2(20, 59));
                    if (d1 <= 6f && d2 > 5f)
                        tex.SetPixel(x, y, moonSilver);
                }
            }

            // Shattered mirror crystal shards floating on right & left
            FillRect(tex, 102, 22, 6, 12, portalCore);
            FillRect(tex, 108, 38, 5, 9, portalMid);
            FillRect(tex, 16, 20, 5, 10, portalMid);

            DrawBorder(tex, w, h, portalCore, 2);
            tex.Apply();
            ghostVictoryArtSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            return ghostVictoryArtSprite;
        }

        /// <summary>
        /// Crisp 64x20 pixel-art translucent lime-green directional aim arrow (9-sliced on shaft
        /// with left-center pivot so it stretches horizontally without distorting the arrowhead).
        /// </summary>
        public static Sprite GetLimeAimArrowSprite()
        {
            if (limeAimArrowSprite != null) return limeAimArrowSprite;

            const int w = 64;
            const int h = 20;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color outline = new Color(53f / 255f, 150f / 255f, 20f / 255f, 230f / 255f);
            Color fill = new Color(140f / 255f, 255f / 255f, 56f / 255f, 158f / 255f);
            Color core = new Color(216f / 255f, 255f / 255f, 138f / 255f, 199f / 255f);

            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, clear);

            // Shaft: x in [1..44], y in [6..13]
            for (int y = 6; y <= 13; y++)
            {
                for (int x = 1; x <= 44; x++)
                {
                    if (y == 6 || y == 13 || x == 1)
                        tex.SetPixel(x, y, outline);
                    else if ((y == 9 || y == 10) && x >= 3)
                        tex.SetPixel(x, y, core);
                    else
                        tex.SetPixel(x, y, fill);
                }
            }

            // Arrowhead: x in [44..62]
            for (int x = 44; x <= 62; x++)
            {
                int t = x - 44;
                int halfH = Mathf.Max(0, (18 - t) / 2);
                int yBot = 9 - halfH;
                int yTop = 10 + halfH;
                for (int y = yBot; y <= yTop; y++)
                {
                    bool isEdge = (y == yBot || y == yTop || (x == 44 && (y < 6 || y > 13)) || x >= 61);
                    if (isEdge)
                        tex.SetPixel(x, y, outline);
                    else if (Mathf.Abs(y - 9.5f) <= 1.6f && x <= 57)
                        tex.SetPixel(x, y, core);
                    else
                        tex.SetPixel(x, y, fill);
                }
            }

            tex.Apply();
            limeAimArrowSprite = Sprite.Create(
                tex,
                new Rect(0, 0, w, h),
                new Vector2(0f, 0.5f),
                16f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(6f, 0f, 20f, 0f));
            return limeAimArrowSprite;
        }

        private static void FillRect(Texture2D tex, int x0, int y0, int rw, int rh, Color col)
        {
            for (int y = y0; y < y0 + rh && y < tex.height; y++)
            {
                if (y < 0) continue;
                for (int x = x0; x < x0 + rw && x < tex.width; x++)
                {
                    if (x < 0) continue;
                    tex.SetPixel(x, y, col);
                }
            }
        }

        private static void DrawBorder(Texture2D tex, int w, int h, Color col, int thickness)
        {
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (x < thickness || x >= w - thickness || y < thickness || y >= h - thickness)
                        tex.SetPixel(x, y, col);
                }
            }
        }

        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
        }
    }
}
