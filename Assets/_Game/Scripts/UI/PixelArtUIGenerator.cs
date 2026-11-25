using UnityEngine;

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
        private static Sprite maniacVictoryArtSprite;
        private static Sprite ghostVictoryArtSprite;
        private static Sprite whitePixelSprite;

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
