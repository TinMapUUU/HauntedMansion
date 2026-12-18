using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HauntedMansion.UI
{
    // Sinh và lưu đệm (cache) các sprite pixel-art sắc nét (FilterMode.Point) ngay lúc runtime cho:
    // - Khay gieo xúc xắc bằng đá góc nhìn đẳng cự phẳng mặt
    // - Dấu sáp đỏ niêm phong thư Phản bội
    // - Mũi tên đỏ máu chỉ hướng Boss
    // - Chấm tròn pixel sắc nét cho các thực thể trên Minimap
    // - Bóng đổ mặt đất cho viên xúc xắc 2.5D
    // - Tranh pixel-art minh họa riêng cho kết cục thắng Maniac & thắng Ghost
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

        // Trả về sprite hình vuông trắng 4x4 dùng làm nền tô màu linh hoạt cho thanh máu/viền UI.
        public static Sprite GetWhitePixelSprite()
        {
            // Dùng lại sprite đã lưu đệm nếu có.
            if (whitePixelSprite != null) return whitePixelSprite;
            // Tạo texture 4x4 và tô trắng toàn bộ các pixel.
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    tex.SetPixel(x, y, Color.white);
            // Đẩy pixel lên GPU, tạo sprite neo giữa và lưu cache.
            tex.Apply();
            whitePixelSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return whitePixelSprite;
        }

        // Tạo biểu tượng phím tương tác [E] kiểu Gothic 20x22 pixel kèm mũi tên nhỏ chỉ xuống dưới.
        // Mặt phím để tông trắng sáng để nơi gọi có thể nhuộm màu theo trạng thái (khóa/sẵn sàng/huyền thuật).
        public static Sprite GetInteractKeyBadgeSprite()
        {
            // Trả về ngay bản cache nếu đã vẽ trước đó.
            if (interactKeyBadgeSprite != null) return interactKeyBadgeSprite;

            // Khai báo kích thước canvas và bảng màu cho viền, vát sáng/tối, mặt phím và chữ 'E'.
            const int w = 20;
            const int h = 22;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color clear = Color.clear;
            Color outline = new Color(0.10f, 0.07f, 0.06f, 1f);
            Color bevelTop = new Color(1.00f, 1.00f, 1.00f, 1f);
            Color face = new Color(0.92f, 0.90f, 0.86f, 1f);
            Color bevelBottom = new Color(0.68f, 0.64f, 0.58f, 1f);
            Color letterInk = new Color(0.11f, 0.08f, 0.06f, 1f);

            // Xóa trong suốt toàn bộ texture trước khi vẽ.
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, clear);

            // Vẽ thân phím: x trong [1..18], y trong [4..20] có vát bốn góc.
            for (int y = 4; y <= 20; y++)
            {
                for (int x = 1; x <= 18; x++)
                {
                    // Bỏ qua 4 pixel góc ngoài cùng để bo góc kiểu pixel.
                    bool corner = (x == 1 || x == 18) && (y == 4 || y == 20);
                    if (corner) continue;

                    // Xác định viền tối ngoài cùng và 4 pixel góc vát bên trong.
                    bool isBorder = (x == 1 || x == 18 || y == 4 || y == 20) ||
                                    ((x == 2 || x == 17) && (y == 5 || y == 19));
                    if (isBorder)
                    {
                        tex.SetPixel(x, y, outline);
                    }
                    // Cạnh trên bắt sáng hơn.
                    else if (y >= 18)
                    {
                        tex.SetPixel(x, y, bevelTop);
                    }
                    // Cạnh dưới đổ bóng tạo cảm giác phím nổi.
                    else if (y <= 6)
                    {
                        tex.SetPixel(x, y, bevelBottom);
                    }
                    // Mặt phím chính màu kem trắng dễ nhuộm màu.
                    else
                    {
                        tex.SetPixel(x, y, face);
                    }
                }
            }

            // Vẽ mũi nhọn chỉ xuống ở chính giữa đáy phím (y=1..4).
            for (int x = 7; x <= 12; x++) tex.SetPixel(x, 4, bevelBottom);
            tex.SetPixel(7, 3, outline); tex.SetPixel(8, 3, bevelBottom); tex.SetPixel(9, 3, bevelBottom);
            tex.SetPixel(10, 3, bevelBottom); tex.SetPixel(11, 3, bevelBottom); tex.SetPixel(12, 3, outline);
            tex.SetPixel(8, 2, outline); tex.SetPixel(9, 2, bevelBottom); tex.SetPixel(10, 2, bevelBottom); tex.SetPixel(11, 2, outline);
            tex.SetPixel(9, 1, outline); tex.SetPixel(10, 1, outline);

            // Vẽ chữ 'E' đậm căn giữa trong mặt phím: x trong [6..13], y trong [8..16].
            FillRect(tex, 6, 8, 2, 9, letterInk);   // Nét dọc bên trái
            FillRect(tex, 6, 15, 8, 2, letterInk);  // Nét ngang trên cùng
            FillRect(tex, 6, 12, 7, 2, letterInk);  // Nét ngang giữa
            FillRect(tex, 6, 8, 8, 2, letterInk);   // Nét ngang dưới cùng

            // Áp dụng texture, tạo sprite và lưu đệm.
            tex.Apply();
            interactKeyBadgeSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 20f);
            return interactKeyBadgeSprite;
        }

        // Trả về vật liệu URP 2D Sprite-Unlit được cache để các biểu tượng [E] và quầng sáng
        // luôn rõ nét ngay cả trong phòng tối hoặc khi đèn lồng người chơi bị giảm sáng.
        public static Material GetUnlitSpriteMaterial()
        {
            // Dùng lại vật liệu đã tạo nếu còn hợp lệ.
            if (unlitSpriteMaterial != null)
                return unlitSpriteMaterial;

            // Tìm shader unlit URP 2D, dự phòng về Sprites/Default nếu thiếu.
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                         ?? Shader.Find("Sprites/Default");
            // Khởi tạo material ẩn không lưu vào asset nếu tìm được shader.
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

        // Tạo sprite quầng sáng tỏa tròn mềm (màu trắng để nhuộm màu) đặt sau cần gạt,
        // cổng nghi lễ và vật phẩm nhặt được giúp dấu hiệu tương tác luôn nổi bật bất kể lớp Light2D.
        public static Sprite GetSoftGlowHaloSprite()
        {
            // Tái sử dụng sprite đã cache nếu tồn tại.
            if (softGlowHaloSprite != null)
                return softGlowHaloSprite;

            // Khởi tạo texture 32x32 lọc mượt (Bilinear) và kẹp biên (Clamp).
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float maxDist = size * 0.5f;
            // Tính độ mờ alpha suy giảm mượt từ tâm ra rìa hình tròn.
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
            // Áp dụng pixel và tạo sprite neo tâm.
            tex.Apply();
            softGlowHaloSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
            return softGlowHaloSprite;
        }

        // Cấu hình một Light2D tạo lúc runtime chiếu sáng lên TẤT CẢ các sorting layer đang có
        // (Floor, Walls, Props, Characters, Foreground, Default) thay vì chỉ chiếu lên Default.
        public static void ApplyAllSortingLayersToLight2D(Light2D light)
        {
            // Bỏ qua nếu đèn truyền vào rỗng.
            if (light == null)
                return;

            // Lấy danh sách tất cả SortingLayer đã cấu hình trong project.
            SortingLayer[] layers = SortingLayer.layers;
            if (layers == null || layers.Length == 0)
                return;

            // Gom toàn bộ ID lớp sắp xếp vào mảng int[].
            int[] ids = new int[layers.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                ids[i] = layers[i].id;
            }

            // Lấy trường nội bộ m_ApplyToSortingLayers bằng reflection và lưu cache lại.
            if (light2DSortingLayersField == null)
            {
                light2DSortingLayersField = typeof(Light2D).GetField(
                    "m_ApplyToSortingLayers",
                    BindingFlags.NonPublic | BindingFlags.Instance);
            }

            // Ghi mảng ID vào Light2D rồi tắt/bật lại component để đăng ký lại với Light2DManager.
            if (light2DSortingLayersField != null)
            {
                light2DSortingLayersField.SetValue(light, ids);
                // Tắt rồi bật lại giúp Light2DManager cập nhật đúng khi đèn đang hoạt động.
                if (light.enabled && light.gameObject.activeInHierarchy)
                {
                    light.enabled = false;
                    light.enabled = true;
                }
            }
        }

        // Vẽ khay gieo xúc xắc bằng đá đẳng cự mặt phẳng (lấy cảm hứng từ bệ đá Gothic,
        // giữ phần giữa hoàn toàn thoáng để viên xúc xắc 2.5D nảy rõ ràng).
        public static Sprite GetIsometricStoneTraySprite()
        {
            // Dùng lại sprite đã cache nếu có.
            if (isometricStoneTraySprite != null) return isometricStoneTraySprite;

            // Thiết lập kích thước 160x96 và bảng màu đá, rêu, viền và rune vàng.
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

            // Làm trong suốt toàn bộ ảnh nền trước khi vẽ.
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, clear);

            // Vẽ bệ đá hình bát giác-kim cương đẳng cự vát cạnh:
            // Mặt phẳng trên có tâm (80, 54), nửa rộng 72, nửa cao 34, thành đá dày 14px phía dưới.
            float cx = w * 0.5f;
            float topCy = 54f;
            float rx = 72f;
            float ry = 34f;

            // Hàm cục bộ kiểm tra điểm (px, py) có nằm trong hình bát giác đẳng cự hay không.
            bool InsideIso(float px, float py, float radX, float radY)
            {
                float nx = Mathf.Abs(px - cx) / radX;
                float ny = Mathf.Abs(py - topCy) / radY;
                // Cắt góc tạo hình bát giác đẳng cự giúp lòng khay rộng hơn cho xúc xắc.
                return (nx + ny <= 1.28f) && (nx <= 1.0f) && (ny <= 1.0f);
            }

            // 1. Vẽ độ dày thành đá dựng đứng phía dưới (dịch y xuống 14px).
            for (int y = 4; y < h; y++)
            {
                for (int x = 2; x < w - 2; x++)
                {
                    bool inBottom = InsideIso(x, y + 14f, rx, ry);
                    bool inTop = InsideIso(x, y, rx, ry);
                    // Chỉ tô vùng lộ ra giữa đáy bệ và mặt trên, thêm đường mạch gạch đá.
                    if (inBottom && !inTop && y < topCy)
                    {
                        bool brickLine = ((x + (y / 4) * 7) % 14 == 0) || (y % 5 == 0);
                        Color c = (x < cx) ? stoneSideMid : stoneSideDark;
                        if (brickLine) c = Color.Lerp(c, outline, 0.45f);
                        tex.SetPixel(x, y, c);
                    }
                }
            }

            // 2. Vẽ vành đá vát trên cùng và lòng khay đá phẳng lõm xuống.
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // Bỏ qua pixel nằm ngoài chu vi bệ đá.
                    if (!InsideIso(x, y, rx, ry)) continue;

                    bool inInner = InsideIso(x, y, rx - 8f, ry - 5f);
                    bool inBorder = !InsideIso(x, y, rx - 2f, ry - 2f);

                    // Viền tối dày 2px ngoài cùng.
                    if (inBorder)
                    {
                        tex.SetPixel(x, y, outline);
                    }
                    // Vành đá xung quanh (sáng hơn ở phía trên, điểm vài mảng rêu và vết nứt).
                    else if (!inInner)
                    {
                        bool topBevel = y > topCy;
                        Color rim = topBevel ? rimLight : rimMid;
                        if (((x * 13 + y * 7) & 31) == 0) rim = mossAccent;
                        else if (((x + y) % 11) == 0) rim = Color.Lerp(rim, outline, 0.25f);
                        tex.SetPixel(x, y, rim);
                    }
                    // Lòng khay đá phẳng kẻ ô bàn cờ nhẹ kèm bóng đổ sát mép trong phía trên.
                    else
                    {
                        bool tileEdge = ((x % 16) == 0) || ((y % 12) == 0);
                        bool checker = (((x / 16) + (y / 12)) & 1) == 0;
                        Color floor = checker ? trayFloorA : trayFloorB;
                        if (tileEdge) floor = Color.Lerp(floor, outline, 0.28f);

                        // Bóng lõm nhẹ sát thành trong phía trên của khay.
                        if (!InsideIso(x, y - 2f, rx - 9f, ry - 6f))
                            floor = Color.Lerp(floor, outline, 0.45f);

                        tex.SetPixel(x, y, floor);
                    }
                }
            }

            // 3. Điểm 4 dấu rune vàng hình thoi nhỏ ở bốn đỉnh trên vành khay.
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

            // Hoàn tất texture và lưu cache sprite khay đá.
            tex.Apply();
            isometricStoneTraySprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            return isometricStoneTraySprite;
        }

        // Vẽ sprite dấu sáp đỏ hình tròn mép gợn sóng kèm phù hiệu kim cương vàng ở tâm.
        public static Sprite GetRedWaxSealSprite()
        {
            // Dùng lại sprite đã cache nếu có.
            if (redWaxSealSprite != null) return redWaxSealSprite;

            // Thiết lập kích thước 32x32 và các sắc độ đỏ sáp niêm phong + vàng phù hiệu.
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color clear = new Color(0, 0, 0, 0);
            Color outline = Hex("#3A0A12");
            Color waxDark = Hex("#7A1220");
            Color waxMain = Hex("#B81D2E");
            Color waxLight = Hex("#E04554");
            Color crestGold = Hex("#E8C476");

            float c = (size - 1) * 0.5f;
            // Quét từng pixel tính khoảng cách và độ gợn sóng theo góc để tạo biên sáp chảy tự nhiên.
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - c;
                    float dy = y - c;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float wobble = Mathf.Sin(Mathf.Atan2(dy, dx) * 7f) * 0.9f;
                    float radius = 13.0f + wobble;

                    // Ngoài bán kính gợn sóng thì để trong suốt.
                    if (dist > radius)
                    {
                        tex.SetPixel(x, y, clear);
                    }
                    // Viền tối sát mép ngoài dấu sáp.
                    else if (dist > radius - 1.5f)
                    {
                        tex.SetPixel(x, y, outline);
                    }
                    // Vành nổi bên ngoài có ánh sáng hắt từ góc trên trái.
                    else if (dist > 9.2f)
                    {
                        tex.SetPixel(x, y, (dy > 0 && dx < 4) ? waxLight : waxMain);
                    }
                    // Rãnh lõm tối bao quanh lòng con dấu.
                    else if (dist > 7.8f)
                    {
                        tex.SetPixel(x, y, waxDark);
                    }
                    // Mặt dập nổi ở tâm với biểu tượng kim cương Gothic màu vàng.
                    else
                    {
                        bool emblem = (Mathf.Abs(dx) + Mathf.Abs(dy) <= 4.2f && Mathf.Abs(dx) + Mathf.Abs(dy) >= 2.2f)
                                   || (Mathf.Abs(dx) <= 1.0f && Mathf.Abs(dy) <= 1.0f);
                        tex.SetPixel(x, y, emblem ? crestGold : waxMain);
                    }
                }
            }

            // Áp dụng texture và lưu cache sprite dấu sáp.
            tex.Apply();
            redWaxSealSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
            return redWaxSealSprite;
        }

        // Vẽ mũi tên pixel-art đỏ máu sắc nét hướng sang PHẢI (+X) khi góc xoay bằng 0 độ.
        public static Sprite GetBloodRedArrowSprite()
        {
            // Dùng lại sprite đã cache nếu tồn tại.
            if (bloodRedArrowSprite != null) return bloodRedArrowSprite;

            // Tạo texture 32x32 và bảng màu đỏ máu có viền sẫm và vệt sáng cạnh trên.
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color clear = new Color(0, 0, 0, 0);
            Color outline = Hex("#2B0308");
            Color darkRed = Hex("#8C0E1B");
            Color bloodRed = Hex("#C9182B");
            Color highlight = Hex("#FF4D5E");

            // Làm trong suốt nền trước khi vẽ.
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, clear);

            // Hình dạng mũi tên chĩa phải: mũi tại (29, 16), hai ngạnh ở (8, 4)/(8, 28), khuyết đuôi ở (14, 16).
            for (int y = 2; y < size - 2; y++)
            {
                float dy = Mathf.Abs(y - 15.5f);
                for (int x = 4; x < size - 2; x++)
                {
                    // Nửa chiều cao tối đa của tam giác ngoài thu hẹp dần từ x=6 đến x=29.
                    float maxHalfH = Mathf.Lerp(12.5f, 0f, (x - 6f) / 23f);
                    // Biên khuyết đuôi hình chữ V ở phía sau.
                    float minX = 13f - dy * 0.55f;
                    // Tô pixel nếu nằm trong hình mũi tên, phân lớp viền, highlight, bóng dưới và màu chính.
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

            // Đẩy pixel lên GPU và lưu cache sprite mũi tên đỏ.
            tex.Apply();
            bloodRedArrowSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
            return bloodRedArrowSprite;
        }

        // Tạo sprite chấm tròn pixel trắng có viền tối mỏng 16x16 dùng đánh dấu thực thể trên Minimap.
        public static Sprite GetCircleDotSprite()
        {
            // Trả về bản cache nếu đã khởi tạo.
            if (circleDotSprite != null) return circleDotSprite;

            const int size = 16;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            float c = (size - 1) * 0.5f;
            // Tô trắng lõi tròn bán kính 5.8, viền tối tới 7.2, phần ngoài để trong suốt.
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
            // Áp dụng texture và lưu cache.
            tex.Apply();
            circleDotSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
            return circleDotSprite;
        }

        // Tạo sprite bóng hình bầu dục mờ dần từ tâm ra viền đặt dưới viên xúc xắc 2.5D.
        public static Sprite GetDieShadowSprite()
        {
            // Dùng lại bản cache nếu có.
            if (dieShadowSprite != null) return dieShadowSprite;

            const int w = 24;
            const int h = 12;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            // Quét từng pixel theo phương trình elip chuẩn hóa để làm mờ dần alpha từ 0.65 về 0.15.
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
            // Đẩy pixel lên GPU và lưu cache.
            tex.Apply();
            dieShadowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            return dieShadowSprite;
        }

        // Tạo sprite vòng bụi va chạm pixel-art lan ra khi viên xúc xắc rơi trúng mặt khay đá.
        public static Sprite GetDustRingSprite()
        {
            // Dùng lại bản cache nếu có.
            if (dustRingSprite != null) return dustRingSprite;

            const int w = 32;
            const int h = 16;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            Color dustLight = Hex("#E8E2D0");
            Color dustMid = Hex("#A9A295");

            // Vẽ vành elip rỗng trong khoảng bán kính [0.62..1.0] có ngắt quãng vài pixel cho giống khói bụi.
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
                        // Bỏ trống ngẫu nhiên vài điểm ở rìa ngoài để vòng bụi trông tơi hơn.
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

            // Áp dụng pixel và lưu cache sprite vòng bụi.
            tex.Apply();
            dustRingSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            return dustRingSprite;
        }

        // Trả về sprite khối lập phương xúc xắc đẳng cự 3/4 (32x32) với mặt Trên/Trái/Phải đổ bóng,
        // cạnh vát màu ngà xương và ký hiệu 0 / 1 / 2 khắc rõ trên mặt trên.
        public static Sprite GetIsoDieFaceSprite(int faceValue)
        {
            // Khởi tạo đủ 3 mặt (0, 1, 2) vào mảng cache ở lần gọi đầu tiên.
            if (isoDieFaces == null || isoDieFaces.Length < 3 || isoDieFaces[0] == null)
            {
                isoDieFaces = new Sprite[3];
                isoDieFaces[0] = BuildIsoDieCubeSprite(0);
                isoDieFaces[1] = BuildIsoDieCubeSprite(1);
                isoDieFaces[2] = BuildIsoDieCubeSprite(2);
            }

            // Kẹp chỉ số trong [0..2] để tránh truy cập vượt biên mảng.
            int idx = Mathf.Clamp(faceValue, 0, 2);
            return isoDieFaces[idx];
        }

        // Sinh 8 frame xúc xắc đẳng cự 3/4 xoay lộn trên không (32x32) giúp chuyển động tung xúc xắc
        // trông có chiều sâu 3D thật thay vì chỉ quay một hình vuông 2D phẳng.
        public static Sprite[] GetIsoDieTumbleFrames()
        {
            // Trả về mảng 8 frame đã cache nếu còn hợp lệ.
            if (isoDieTumbleFrames != null && isoDieTumbleFrames.Length == 8 && isoDieTumbleFrames[0] != null)
                return isoDieTumbleFrames;

            // Vẽ lần lượt từng frame xoay 3D tương ứng 8 góc độ khác nhau.
            isoDieTumbleFrames = new Sprite[8];
            for (int f = 0; f < 8; f++)
            {
                isoDieTumbleFrames[f] = BuildIsoDieTumbleFrame(f);
            }
            return isoDieTumbleFrames;
        }

        // Dựng sprite khối lập phương xúc xắc đẳng cự 32x32 cho giá trị mặt trên (0, 1 hoặc 2).
        private static Sprite BuildIsoDieCubeSprite(int faceValue)
        {
            // Khai báo kích thước 32x32 và bảng màu cho mặt trên, mặt trái, mặt phải và màu nét khắc.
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

            // Xóa nền trong suốt toàn bộ khung vẽ.
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, clear);

            // Hình học khối lập phương đẳng cự trên lưới pixel 32x32:
            // Tâm mặt thoi trên: (15.5, 22), nửa rộng 12, nửa cao 7 (y từ 15..29)
            // Mặt trái: x từ 3..15, hạ xuống 11.5px dưới cạnh dưới-trái mặt thoi trên
            // Mặt phải: x từ 16..28, hạ xuống 11.5px dưới cạnh dưới-phải mặt thoi trên
            float cx = 15.5f;
            float topCy = 22.0f;
            float halfW = 12.0f;
            float halfH = 7.0f;
            float wallH = 11.5f;

            // Quét toàn bộ lưới 1..s-2 để tô viền ngoài, mặt trên và hai mặt đứng trái/phải.
            for (int y = 1; y < s - 1; y++)
            {
                for (int x = 1; x < s - 1; x++)
                {
                    float dx = x - cx;
                    float adx = Mathf.Abs(dx);
                    // Bỏ qua nếu vượt quá biên ngang khối xúc xắc.
                    if (adx > halfW + 1.0f) continue;

                    // Tính biên trên/dưới của hình thoi mặt trên và đáy khối tại hoành độ x hiện tại.
                    float spanY = halfH * (1f - adx / halfW);
                    float topMaxY = topCy + spanY;
                    float topMinY = topCy - spanY;
                    float botMinY = topMinY - wallH;

                    // Chỉ vẽ các pixel thuộc phạm vi chiếu của khối lập phương.
                    if (y >= botMinY - 1.0f && y <= topMaxY + 1.0f && adx <= halfW + 0.9f)
                    {
                        bool outerEdge = (adx >= halfW - 0.55f) ||
                                         (y >= topMaxY - 0.65f) ||
                                         (y <= botMinY + 0.65f);

                        // Vẽ viền tối bao quanh khối.
                        if (outerEdge)
                        {
                            tex.SetPixel(x, y, outline);
                        }
                        // Tô mặt trên đẳng cự với vát sáng ở đỉnh và vát đậm nhẹ ở mép dưới.
                        else if (y >= topMinY - 0.35f)
                        {
                            bool topBevel = (y >= topMaxY - 1.8f && dx < 2f);
                            bool bottomBevel = (y <= topMinY + 0.9f);
                            Color c = topBevel ? topHighlight : (bottomBevel ? topEdge : topBright);
                            tex.SetPixel(x, y, c);
                        }
                        // Tô hai mặt đứng trái/phải ngăn cách bởi sống dọc ở giữa (x = 15/16).
                        else
                        {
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

            // Chấm vài nút nhỏ khắc chìm trên hai mặt bên để tăng cảm giác khối xúc xắc 3D.
            DrawTinyPip(tex, 9, 11, Hex("#695A48"));
            DrawTinyPip(tex, 22, 11, Hex("#3F352B"));
            DrawTinyPip(tex, 25, 13, Hex("#3F352B"));

            // Vẽ ký số khắc sắc nét trên mặt trên (quanh x=15..16, y=22).
            if (faceValue == 0)
            {
                // Vòng bầu dục số '0' màu xám đá chìm để nhận ra ngay kết quả 0.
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
                // Chữ số '1' đậm ở giữa mặt trên bằng mực đen obsidian kèm điểm vàng ở đỉnh.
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
                // Chữ số '2' màu đỏ thẫm nổi bật kèm điểm ánh vàng trên nét ngang đỉnh.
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
                // Tạo điểm lóe vàng ở đỉnh chữ số 2.
                tex.SetPixel(14, 25, pipGold);
                tex.SetPixel(15, 25, pipGold);
            }

            // Áp dụng texture và trả về sprite mặt xúc xắc.
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
        }

        // Render bằng phần mềm một frame khối lập phương 3D xoay theo frameIndex (0..7) để tạo hoạt ảnh tung xúc xắc.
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

            // Xóa trong suốt khung vẽ trước khi chiếu khối 3D.
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                    tex.SetPixel(x, y, clear);

            // Chiếu phép trực giao 3/4 của một khối lập phương đơn vị đang quay qua 8 góc độ khác nhau.
            float yaw = frameIndex * (Mathf.PI * 0.25f) + 0.35f;
            float pitch = 0.52f + Mathf.Sin(frameIndex * Mathf.PI * 0.5f) * 0.48f;
            float roll = Mathf.Cos(frameIndex * Mathf.PI * 0.25f) * 0.55f;

            // Khởi tạo quaternion xoay cùng 6 bộ vector pháp tuyến và tiếp tuyến (U, V) cho 6 mặt khối.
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

            // Mảng đánh dấu pixel đã được tô mặt để vẽ viền ngoài 1px sau cùng.
            bool[,] filled = new bool[s, s];

            // Duyệt 6 mặt của khối lập phương để lọc mặt khuất và rasterize mặt hướng về camera.
            for (int f = 0; f < 6; f++)
            {
                Vector3 n = rot * normals[f];
                // Camera nhìn dọc trục +Z về gốc nên chỉ vẽ các mặt trước có n.z < 0.
                if (n.z >= -0.02f) continue;

                Vector3 u = rot * tangentsU[f];
                Vector3 v = rot * tangentsV[f];

                // Tính độ sáng Lambert đơn giản theo tích vô hướng pháp tuyến và hướng sáng.
                float ndl = Vector3.Dot(n, lightDir);
                Color faceCol = ndl > 0.35f ? lightFace : (ndl > -0.15f ? midFace : darkFace);

                // Lấy mẫu UV trong [-1, 1] để tô kín mặt tứ giác và vẽ các chấm xúc xắc tương ứng.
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
                        // Mặt 1 chấm đặt ở chính giữa.
                        if (fvVal == 1)
                        {
                            isPip = (fu * fu + fv * fv) < 0.09f;
                        }
                        // Mặt 2 chấm đặt chéo ở hai góc đối nhau.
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

            // Vẽ đường viền pixel 1px sắc nét bao quanh hình bóng khối xúc xắc.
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

            // Áp dụng pixel và tạo sprite cho frame xoay.
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 16f);
        }

        // Vẽ một dấu chấm nhỏ kích thước 2x1 pixel lên mặt bên xúc xắc nếu nằm trong biên ảnh.
        private static void DrawTinyPip(Texture2D tex, int x, int y, Color c)
        {
            if (x > 0 && x < tex.width - 1 && y > 0 && y < tex.height - 1)
            {
                tex.SetPixel(x, y, c);
                tex.SetPixel(x + 1, y, c);
            }
        }

        // Tranh pixel-art minh họa riêng cho kết cục thắng Maniac:
        // Vòm hầm rượu đỏ thẫm pha đồng, dây cáp tời đứt, đèn chùm sắt rơi vỡ và thùng gỗ sồi.
        public static Sprite GetManiacVictoryArtworkSprite()
        {
            // Dùng lại sprite đã cache nếu có.
            if (maniacVictoryArtSprite != null) return maniacVictoryArtSprite;

            const int w = 128;
            const int h = 72;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };

            // Khai báo bảng màu hầm rượu, gỗ thùng, sắt rèn, đồng và tia lửa đỏ cam.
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

            // Vẽ nền sàn gạch caro ở dưới (y < 24) và tường gạch hầm có quầng sáng đỏ ấm ở giữa.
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
                        // Tạo hiệu ứng vignette đỏ ấm tỏa ra từ trung tâm.
                        float dist = Vector2.Distance(new Vector2(x, y), new Vector2(64, 34)) / 65f;
                        wallCol = Color.Lerp(Color.Lerp(wallCol, crimsonGlow, 0.25f), bgWall, Mathf.Clamp01(dist));
                        tex.SetPixel(x, y, wallCol);
                    }
                }
            }

            // Vẽ hai thùng rượu gỗ sồi cùng đai sắt ở bên trái và bên phải.
            FillRect(tex, 12, 16, 18, 22, barrelWood);
            FillRect(tex, 12, 20, 18, 2, barrelRim);
            FillRect(tex, 12, 31, 18, 2, barrelRim);
            FillRect(tex, 98, 16, 18, 22, barrelWood);
            FillRect(tex, 98, 20, 18, 2, barrelRim);
            FillRect(tex, 98, 31, 18, 2, barrelRim);

            // Vẽ đoạn dây xích sắt bị đứt lơ lửng từ trần nhà.
            for (int y = 44; y < h - 2; y++)
            {
                int sway = (y % 4 < 2) ? 0 : 1;
                tex.SetPixel(64 + sway, y, (y % 3 == 0) ? ironLight : ironDark);
                tex.SetPixel(65 + sway, y, ironDark);
            }

            // Vẽ chiếc đèn chùm sắt rèn vỡ nát nằm giữa sàn hầm.
            FillRect(tex, 38, 13, 52, 5, ironDark);
            FillRect(tex, 42, 18, 44, 4, ironLight);
            FillRect(tex, 48, 22, 32, 3, brassGold);
            // Vẽ các tay nến đồng cong gãy và đốm lửa tàn màu cam.
            FillRect(tex, 43, 21, 3, 7, brassGold);
            FillRect(tex, 62, 24, 4, 8, brassGold);
            FillRect(tex, 82, 20, 3, 7, brassGold);
            tex.SetPixel(44, 29, emberOrange);
            tex.SetPixel(64, 33, emberOrange);
            tex.SetPixel(83, 28, emberOrange);

            // Vẽ khung viền vàng đồng 2px rồi lưu cache sprite.
            DrawBorder(tex, w, h, brassGold, 2);
            tex.Apply();
            maniacVictoryArtSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            return maniacVictoryArtSprite;
        }

        // Tranh pixel-art minh họa riêng cho kết cục thắng Ghost:
        // Cổng hư không ánh trăng tím huyền bí phong ấn Bóng ma giữa các mảnh gương obsidian vỡ.
        public static Sprite GetGhostVictoryArtworkSprite()
        {
            // Dùng lại sprite đã cache nếu có.
            if (ghostVictoryArtSprite != null) return ghostVictoryArtSprite;

            const int w = 128;
            const int h = 72;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };

            // Khai báo bảng màu bầu trời đêm, vòng xoáy cổng tím-xanh và ánh trăng bạc.
            Color nightVoid = Hex("#0D0B1E");
            Color arcaneIndigo = Hex("#1F163D");
            Color portalOuter = Hex("#6D2FD6");
            Color portalMid = Hex("#A95CFF");
            Color portalCore = Hex("#52E8FF");
            Color moonSilver = Hex("#E8F3FF");
            Color mirrorFrame = Hex("#5B6380");

            Vector2 center = new Vector2(64f, 36f);
            // Vẽ xoáy cổng năng lượng ở tâm (bán kính < 24) và nền vũ trụ sao bên ngoài.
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
                        // Điểm các hạt sao lấp lánh trên nền trời đêm bằng phép chia lấy dư cố định.
                        if (((x * 37 + y * 91) % 193) == 0)
                            bg = moonSilver;
                        tex.SetPixel(x, y, bg);
                    }
                }
            }

            // Vẽ vòm đá Gothic bao quanh miệng cổng năng lượng.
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

            // Vẽ trăng lưỡi liềm ở góc trên bên trái bằng hiệu của hai hình tròn lệch tâm.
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

            // Vẽ các mảnh pha lê gương vỡ lơ lửng hai bên trái và phải.
            FillRect(tex, 102, 22, 6, 12, portalCore);
            FillRect(tex, 108, 38, 5, 9, portalMid);
            FillRect(tex, 16, 20, 5, 10, portalMid);

            // Vẽ viền xanh sáng 2px quanh tranh và lưu cache sprite.
            DrawBorder(tex, w, h, portalCore, 2);
            tex.Apply();
            ghostVictoryArtSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 16f);
            return ghostVictoryArtSprite;
        }

        // Tạo mũi tên ngắm bắn màu xanh chanh bán trong suốt 64x20 pixel (9-slice dọc thân
        // với pivot sát mép trái giữa để kéo dài ngang mà không làm biến dạng đầu mũi tên).
        public static Sprite GetLimeAimArrowSprite()
        {
            // Dùng lại sprite đã cache nếu có.
            if (limeAimArrowSprite != null) return limeAimArrowSprite;

            const int w = 64;
            const int h = 20;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color outline = new Color(53f / 255f, 150f / 255f, 20f / 255f, 230f / 255f);
            Color fill = new Color(140f / 255f, 255f / 255f, 56f / 255f, 158f / 255f);
            Color core = new Color(216f / 255f, 255f / 255f, 138f / 255f, 199f / 255f);

            // Xóa nền trong suốt toàn bộ texture.
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    tex.SetPixel(x, y, clear);

            // Vẽ thân mũi tên: x trong [1..44], y trong [6..13] có lõi sáng ở giữa.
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

            // Vẽ đầu mũi tên tam giác: x trong [44..62] thu hẹp dần về đỉnh phải.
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

            // Đẩy pixel lên GPU, tạo sprite 9-slice (chừa biên trái 6px, phải 20px cho đầu tên).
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

        // Tô đặc một vùng hình chữ nhật (x0, y0, rw, rh) trên texture và tự kẹp biên an toàn.
        private static void FillRect(Texture2D tex, int x0, int y0, int rw, int rh, Color col)
        {
            for (int y = y0; y < y0 + rh && y < tex.height; y++)
            {
                // Bỏ qua tọa độ âm.
                if (y < 0) continue;
                for (int x = x0; x < x0 + rw && x < tex.width; x++)
                {
                    if (x < 0) continue;
                    tex.SetPixel(x, y, col);
                }
            }
        }

        // Vẽ khung viền hình chữ nhật với độ dày thickness quanh toàn bộ ảnh.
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

        // Chuyển chuỗi mã màu hex (ví dụ "#FF0000") sang Color; trả về màu trắng nếu chuỗi không hợp lệ.
        private static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
        }
    }
}
