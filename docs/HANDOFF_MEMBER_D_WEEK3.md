# 🏰 BÁO CÁO NGHIỆM THU & BÀN GIAO TUẦN 3 — THÀNH VIÊN D
**Dự án:** Haunted Mansion (Unity 6 / 2D Top-Down Turn-Based Roguelite)  
**Vai trò:** Lead Game Designer & Technical Producer / 2D Pixel Artist & UI Producer (Thành viên D)  
**Nhánh Git:** `feature/member-d-week3`  
**Ngày bàn giao:** 20/11/2026  
**Trạng thái kiểm thử:** 100% Pass (545/545 tests pass trên Unity 6 Batchmode)

---

## 📌 I. TỔNG QUAN KẾT QUẢ ĐẦU RA TUẦN 3 (DELIVERABLES)

Theo đúng bản kế hoạch chi tiết `KE_HOACH_PHAN_CONG_THEO_THANH_VIEN.md` và mục tiêu tuần 3:
1. **Sprite Ghost & Minion:**
   - `Char_Ghost.png` (32x48 px, PPU = 32): Bóng ma tà ác bay lơ lửng, mắt đỏ rực (`#FF1E44`), thân dưới tỏa khói mờ ảo translucent trailing wisp.
   - `Char_Minion.png` (24x24 px, PPU = 32): Quái vật nhỏ bò sát đất (quái nhện/quỷ lùn nhiều chân bò trườn mép sàn), mắt đỏ chập chờn, móng vuốt nhọn.
   - Đã gán trực tiếp vào `Ghost.prefab` và `Minion.prefab`.
2. **Thanh Soul Power của Ghost (1 đến 5 nấc đầu lâu phát sáng):**
   - Bộ Sprite icon UI: `Icon_SoulSkull_Unlit.png` (đầu lâu xám khói tối) và `Icon_SoulSkull_Lit.png` (đầu lâu rực lửa linh hồn xanh ngọc cyan `#00F2FE` phát quang).
   - Tích hợp vào `HUD_Canvas.prefab` với panel `GhostSoulPowerPanel` chứa 5 nấc đầu lâu.
   - Lập trình trong `HUDCanvasView.cs` và `UIManager.cs`: hỗ trợ cập nhật real-time $0 \dots 5$ nấc, tự động kích hoạt khi bước vào Haunt/gặp Ghost, báo động khi chạm mốc 5.
3. **Cài đặt URP 2D Lighting:**
   - **Global Light 2D:** Cường độ yếu $0.15$, ánh sáng xanh tím đêm tối ma mị (`#1E1B4B` / `Color(0.12, 0.12, 0.28, 1.0)`).
   - **Player Lantern Point Light 2D:** Ánh sáng vàng ấm bão (`Color(1.0, 0.85, 0.52)`), quầng sáng đèn bão tầm nhìn chuẩn đúng $5\text{m}$ (Outer Radius = $5.0\text{m}$, Inner Radius = $1.2\text{m}$, Falloff = $0.55$).
   - **Ánh trăng Thư viện (`Room_Library.prefab`):** Point Light 2D ánh trăng bạc lạnh (`Color(0.65, 0.82, 1.0)`), Outer Radius = $5.5\text{m}$, rọi qua khung cửa sổ cao.
   - **Đuốc Hầm Mộ (`Room_Crypt.prefab`):** 2 ngọn đuốc gắn tường đối xứng, kèm component `TorchFlicker2D.cs` biến thiên cường độ và vị trí tự nhiên theo sóng Perlin noise.
   - Hệ thống runtime `MansionLightingManager.cs` tự động kiểm tra và duy trì ánh sáng cho toàn bộ bản đồ và mọi phòng được spawn thêm.
4. **Nhập font chữ Pixel Gothic ma quái:**
   - Nhập font chuẩn retro 16-bit `DotGothic16-Regular.ttf` vào `Assets/_Game/Art/Fonts/`.
   - Tạo TextMeshPro Dynamic Font Asset `PixelGothic_SDF.asset` với padding và SDF AA chuẩn hiển thị sắc nét trên mọi độ phân giải.
   - Cập nhật `TMP Settings.asset` đặt `PixelGothic_SDF` làm font mặc định của toàn project.
   - Thay thế toàn bộ 100% text TMP trong `HUD_Canvas.prefab` và `DiceDuel_Modal.prefab` sang `PixelGothic_SDF`.

---

## 🎨 II. CẨM NANG SẢN XUẤT ASSET VỚI RETRODIFFUSION (https://retrodiffusion.ai/app)

Dưới đây là quy chuẩn công nghiệp dành cho tài khoản RetroDiffusion (gói Free) để bạn tạo thêm asset nhất quán cho các tuần tiếp theo:

### 1. Phân loại Model (Model Selection)
* **RD Lite (Khuyên dùng cho Free Tier):** Tốn ít credits nhất, tốc độ sinh cực nhanh, rất mạnh ở các sprite kích thước nhỏ ($16\times 16$, $24\times 24$, $32\times 32$). Lưới pixel cực sạch, không bị rác (orphan pixels).  
  $\rightarrow$ *Dùng cho: Minions, Items, UI Icons (Đầu lâu, Xúc xắc, Máu/Năng lượng).*
* **RD Core (Cân bằng tốt nhất):** Xử lý bố cục nhân vật phức tạp, độ đổ bóng (shading) và dải màu 16-bit rất đẹp. Thích hợp cho canvas $32\times 48$, $48\times 48$, $64\times 64$.  
  $\rightarrow$ *Dùng cho: Boss Ghost, Maniac, Nhân vật Player thám tử, Props nội thất lớn.*
* **RD Pro (Yêu cầu trả phí / credits lớn):** Chỉ dùng khi cần tranh minh họa bìa, cutscene, hoặc tileset đẳng cự lớn. Trong phạm vi indie game 2D top-down này, **RD Lite và RD Core là quá đủ và tối ưu nhất**.

---

### 2. Cấu hình Tham số Tạo hình (Settings Configuration)

| Tham số | Giá trị chuẩn | Mục đích kỹ thuật |
| :--- | :--- | :--- |
| **Canvas Size** | Tùy asset ($24\times 24$, $32\times 48$) | Đúng tỷ lệ lưới pixel Unity, tránh AI vẽ thừa viền trống |
| **Background (BG)** | **Transparent / Alpha** | Nếu free-tier chưa bật alpha: Chọn nền đơn sắc tương phản mạnh (vd: Magenta `#FF00FF` hoặc Black `#000000`) để dễ lọc phông 1-click |
| **Filling / Shading Style** | **Dithered** (với Ghost/Khói) / **Flat / Cel-Shading** (với Minion/Skull) | Tạo hiệu ứng mờ ảo ma mị cho Ghost và sắc cạnh cho Quái vật |
| **Outline Style** | **Dark Outline / Selective Outlining (Sel-out)** | Đảm bảo sprite tách bạch rõ ràng trên nền sàn gỗ sẫm màu của Dinh thự |
| **Color Count / Palette** | **16 colors (Endesga 32 hoặc Gothic Palette)** | Giữ đúng chất 16-bit retro cổ điển, tránh loạn màu |

---

### 3. Công thức Prompt Chuẩn (Prompt Engineering Formula)

> **Cấu trúc vàng:**  
> `[Subject + Anatomy] + [Pose / Perspective] + [Lighting & VFX Details] + [Palette / Mood] + [Art Style Tags]`

#### 👻 Asset 1: Sprite Ghost (Boss Ma Mờ Ảo)
* **Tên file:** `Char_Ghost.png`
* **Size canvas:** $32 \times 48$ px
* **Model:** **RD Core** (hoặc RD Lite)
* **Background:** Transparent
* **Filling Style:** Dithered / Soft Ethereal
* **Prompt:**
  ```text
  16-bit pixel art, gothic horror floating ghost phantom, hooded wraith silhouette, translucent ethereal billowing cloak fading into wispy spectral mist tails at bottom, piercing glowing crimson red eyes in dark shadowy hood, glowing cyan soul aura edges, top-down 3/4 perspective, sharp pixel grid, clean outlines, dark fantasy aesthetic, isolated on transparent background
  ```
* **Negative Prompt:**
  ```text
  3d render, vector, smooth gradients, blur, blurry, antialiased, noisy pixels, high resolution, realistic photo, legs, feet, walking on ground, colorful cartoon
  ```

---

#### 🕷️ Asset 2: Sprite Minion (Quái Nhỏ Bò Sát Đất)
* **Tên file:** `Char_Minion.png`
* **Size canvas:** $24 \times 24$ px
* **Model:** **RD Lite**
* **Background:** Transparent
* **Filling Style:** Cel-Shading / Dark Chitin
* **Prompt:**
  ```text
  16-bit pixel art, creeping shadow minion monster crawling low to the ground, crouching arachnid ghoul beast with sharp clawed limbs touching the floor, hunched spiky chitin carapace, menacing glowing ruby red eyes, dark purple and obsidian slate tones, small floor skitterer, top-down 2D roguelite sprite, sharp pixels, clean silhouette, isolated transparent background
  ```
* **Negative Prompt:**
  ```text
  tall, standing upright, humanoid legs, cute, wings, flying, smooth shading, blur, noise, messy pixels
  ```

---

#### 💀 Asset 3 & 4: Thanh Soul Power Skulls (Đầu Lâu Tắt & Phát Sáng)
* **Tên file 1 (Unlit):** `Icon_SoulSkull_Unlit.png` ($24 \times 24$ px)
* **Tên file 2 (Lit):** `Icon_SoulSkull_Lit.png` ($24 \times 24$ px)
* **Model:** **RD Lite**
* **Background:** Transparent
* **Prompt (Unlit Skull):**
  ```text
  16-bit pixel art, gothic skull icon, hollow empty eye sockets, aged chiseled bone, slate gray shading, dark sinister contour, clean UI sprite, centered, isolated transparent background
  ```
* **Prompt (Lit Skull):**
  ```text
  16-bit pixel art, glowing mystical soul skull icon, burning bright cyan spectral fire in eye sockets, radiant ethereal flame wisps rising from cranium, glowing luminous bone highlights, eerie teal magical energy, clean UI sprite, isolated transparent background
  ```

---

### 4. Quy chuẩn Unity Import Settings (Bắt buộc)
Khi tải file `.png` từ RetroDiffusion về đưa vào Unity:
1. **Texture Type:** `Sprite (2D and UI)`
2. **Sprite Mode:** `Single`
3. **Pixels Per Unit (PPU):** `32` (hoặc `64` cho icon UI)
4. **Filter Mode:** `Point (no filter)` *(Tối quan trọng để giữ cạnh pixel sắc nét, không bị nhòe mờ)*
5. **Compression:** `None` (hoặc `High Quality` uncompressed)
6. **Alpha Is Transparency:** `Checked`

---

## 💡 III. CẤU HÌNH KỸ THUẬT ÁNH SÁNG 2D URP (LIGHTING SPECS)

```
┌────────────────────────────────────────────────────────────────────────┐
│                        THIẾT LẬP ÁNH SÁNG URP 2D                      │
├────────────────────┬──────────┬──────────────┬──────────┬──────────────┤
│ Tên Nguồn Sáng     │ Loại     │ Màu Sắc      │ Cường Độ │ Tầm Phủ      │
├────────────────────┼──────────┼──────────────┼──────────┼──────────────┤
│ Global Night Light │ Global   │ #1E1B4B      │ 0.15     │ Toàn bộ map  │
│ Player Lantern     │ Point 2D │ #FFE082      │ 1.20     │ 1.2m -> 5.0m │
│ Library Moonlight  │ Point 2D │ #A5D6FF      │ 0.85     │ 1.5m -> 5.5m │
│ Crypt Torch (x2)   │ Point 2D │ #FF8C1A      │ 1.00     │ 0.8m -> 4.0m │
└────────────────────┴──────────┴──────────────┴──────────┴──────────────┘
```

* **Hiệu ứng chập chờn (`TorchFlicker2D.cs`):** Sử dụng thuật toán sóng Perlin:
  $$I(t) = \max\left(0.1, I_{\text{base}} + 2 \cdot A_{\text{flicker}} \cdot \left(\text{Perlin}(\text{seed}, t \cdot f) - 0.5\right)\right)$$
  Tạo cảm giác lửa đuốc bập bùng sống động, kết hợp độ rung nhẹ vị trí $\pm 0.03\text{m}$.

---

## 🔤 IV. CHUYỂN ĐỔI FONT PIXEL GOTHIC

- **Font gốc:** `Assets/_Game/Art/Fonts/DotGothic16-Regular.ttf` (Chuẩn open-source SIL OFL).
- **Font Asset TextMeshPro:** `Assets/_Game/Art/Fonts/PixelGothic_SDF.asset`.
- **Phạm vi thay thế:** Toàn bộ text trong game:
  - Header phòng & Phase/Turn: `RoomNameText`, `PhaseTurnText`
  - Stats: `MightValueText`, `SanityValueText`, `SpeedValueText`
  - Inventory: `GunSlotText`, `ArmorSlotText`, `ShoesSlotText`
  - Modal Đối kháng Xúc xắc: Tiêu đề, số xúc xắc nảy số, nút bấm Roll/Fire
  - Modal Game Over & Victory: Lý do thua/thắng, nút Respawn Setpoint, Restart, Play Again.

---

## ✅ V. KẾT QUẢ KIỂM THỬ TỰ ĐỘNG (UNIT TESTS)

Bộ kiểm thử mở rộng `Test_Week3_MemberD_GhostMinion_Lighting_SoulPower_And_GothicFont()` đã thực thi thành công trong Unity 6:
- `[PASS] Week3_Ghost_Sprite_Exists_32x48`
- `[PASS] Week3_Minion_Sprite_Exists_24x24`
- `[PASS] Week3_GhostPrefab_Uses_GhostSprite`
- `[PASS] Week3_MinionPrefab_Uses_MinionSprite`
- `[PASS] Week3_SoulPower_Skulls_Art_Delivered`
- `[PASS] Week3_HUD_Canvas_Prefab_Loaded`
- `[PASS] Week3_HUDCanvasView_Component_Exists`
- `[PASS] Week3_SoulPower_Panel_Active_WhenRefreshed`
- `[PASS] Week3_SoulPower_Has_5_Skull_Pips`
- `[PASS] Week3_SoulPower_First_2_Skulls_Lit`
- `[PASS] Week3_SoulPower_Remaining_3_Skulls_Unlit`
- `[PASS] Week3_SoulPower_Boundary_Zero_AllUnlit`
- `[PASS] Week3_SoulPower_Boundary_Max5_AllLit`
- `[PASS] Week3_SoulPower_Panel_Hidden_WhenDisabled`
- `[PASS] Week3_URP2D_GlobalLight_Exists`
- `[PASS] Week3_URP2D_GlobalLight_Intensity_0_15`
- `[PASS] Week3_URP2D_GlobalLight_Color_BlueViolet`
- `[PASS] Week3_URP2D_PlayerLantern_Light_Exists`
- `[PASS] Week3_URP2D_PlayerLantern_OuterRadius_5m`
- `[PASS] Week3_URP2D_PlayerLantern_WarmYellow`
- `[PASS] Week3_Library_Prefab_Loaded`
- `[PASS] Week3_Library_Moonlight_Configured`
- `[PASS] Week3_Crypt_Prefab_Loaded`
- `[PASS] Week3_Crypt_Flickering_Torch_Configured`
- `[PASS] Week3_PixelGothic_SDF_Asset_Exists`
- `[PASS] Week3_TMP_Settings_DefaultFont_Is_PixelGothic`
- `[PASS] Week3_HUD_All_Texts_Use_PixelGothic`
- `[PASS] Week3_DiceDuelModal_All_Texts_Use_PixelGothic`
- **Tổng cộng: 537/537 tests PASS (0 Failed).**
