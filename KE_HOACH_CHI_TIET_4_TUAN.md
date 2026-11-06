# 📋 KẾ HOẠCH SẢN XUẤT CHI TIẾT THEO NGÀY (DAY-BY-DAY SPRINT PLAN) — 4 TUẦN
**Dự án:** Haunted Mansion (Unity 6 / 2D Top-Down Mystery Survival)  
**Vai trò:** Lead Game Designer & Technical Producer  
**Quy mô:** 4 Thành viên (A, B, C, D) × 4 Tuần × 5 Ngày/Tuần = 80 Man-Days (320 Giờ làm việc)

---

## 🛡️ CHIẾN LƯỢC QUẢN TRỊ GIT & TRÁNH XUNG ĐỘT (ANTI-CONFLICT WORKFLOW)

> [!CAUTION]
> **Quy Tắc Sống Còn Số 1 Của Unity Team:**
> **TUYỆT ĐỐI KHÔNG 2 NGƯỜI CÙNG SỬA FILE `Assets/_Game/Scenes/Game.unity` CÙNG MỘT LÚC!**
> Xung đột Merge YAML Scene là nguyên nhân số 1 làm hỏng project và trễ deadline.

### 1. Phân Tách Nhánh Git (Git Branching Model)
* `main`: Nhánh ổn định, chỉ Lead (Thành viên A) được merge vào lúc 18:00 Thứ Sáu sau khi đã pass 48/48 Unit Tests.
* `develop`: Nhánh làm việc chung.
* Nhánh tính năng cá nhân:
  * `feature/member-a-core-map`
  * `feature/member-b-combat-ai`
  * `feature/member-c-level-prefabs`
  * `feature/member-d-art-ui-audio`

### 2. Quy Tắc Prefab-First (Làm Việc Trên Prefab Độc Lập)
* **Thành viên B & C**: Khi dựng phòng, vẽ bẫy, tạo quái $\rightarrow$ Mở một Scene tạm (ví dụ `Assets/_Game/Scenes/Workspaces/Sandbox_Rooms.unity` hoặc `Sandbox_Combat.unity`), lưu thành **Prefab** tại `Assets/_Game/Prefabs/Rooms/` hoặc `Prefabs/Enemies/`.
* **Thành viên A**: Là người DUY NHẤT kéo các Prefab hoàn thiện vào Scene chính `Game.unity` và cập nhật Inspector của `RoomPlacementManager`.

---

# TUẦN 1: NỀN TẢNG KHUNG BẢN ĐỒ, CHUẨN 14x14m & CORE INPUT

### 🎯 Mục Tiêu Tuần 1:
Player di chuyển WASD mượt mà trong phòng 14x14m, bước qua cửa trừ 1 Speed (Sảnh không trừ Speed), bốc ghép thử nghiệm 4 phòng đầu tiên, các cửa cụt tự biến thành tường gạch phẳng.

---

### 📅 THỨ HAI (NGÀY 1) — ĐỒNG BỘ MÔI TRƯỜNG & CHỐT ASSETS

| Thành viên | Nhiệm vụ chi tiết (Input $\rightarrow$ Process $\rightarrow$ Output) | File / Thư mục đích | Output nghiệm thu cuối ngày |
| :--- | :--- | :--- | :--- |
| **A (Bạn - Core)** | • Pull code mới nhất, kiểm tra 48 Unit Tests chạy xanh 100%.<br>• Cấu hình Git repository, tạo 4 nhánh cá nhân và file `.gitignore` Unity chuẩn.<br>• Họp Kick-off 30 phút giao đầu việc và tài liệu PPU cho cả team. | `README.md`<br>`.gitignore`<br>`Git Branches` | Repo sẵn sàng, 4 thành viên checkout đúng nhánh của mình không lỗi. |
| **B (Combat)** | • Nghiên cứu `PlayerGunCombat.cs` và `DiceCombatSystem.cs` đã code sẵn.<br>• Tạo scene test riêng `Sandbox_Combat.unity` để chạy thử các hàm đổ xúc xắc mà không động vào Scene chính. | `Scenes/Workspaces/`<br>`Sandbox_Combat.unity` | Scene test riêng hoạt động, nhấn Space in ra console kết quả roll D6 `[0,0,1,1,1,2]`. |
| **C (Level)** | • Tạo scene test riêng `Sandbox_Rooms.unity`.<br>• Chuẩn bị sẵn Grid 2D với Cell Size = (1, 1, 0) trong Unity.<br>• Phác thảo trên giấy sơ đồ layout vị trí cản đường (cover) cho 4 phòng đầu: Foyer, Kitchen, Library, Wine Cellar. | `Scenes/Workspaces/`<br>`Sandbox_Rooms.unity` | Bản vẽ layout 4 phòng với lối đi kiting rộng $\ge 2.5\text{m}$. |
| **D (Artist)** | • Lên itch.io / Kenney tìm gói Tileset Gothic Mansion (chuẩn 16x16 hoặc 32x32).<br>• Chốt gói tileset và tải về máy.<br>• Kiểm tra các mảng sàn gỗ, tường gạch, cửa gỗ xem có đồng nhất phong cách không. | `Assets/_Game/Art/`<br>`Source_Tilesets/` | Gói Tileset chuẩn được duyệt bởi Lead (Thành viên A). |

---

### 📅 THỨ BA (NGÀY 2) — IMPORT ASSET MASTER & THIẾT LẬP TILE PALETTE

| Thành viên | Nhiệm vụ chi tiết (Input $\rightarrow$ Process $\rightarrow$ Output) | File / Thư mục đích | Output nghiệm thu cuối ngày |
| :--- | :--- | :--- | :--- |
| **A (Core)** | • Kiểm tra lại `RoomPlacementManager.cs` đảm bảo snap distance là `7.0f`.<br>• Đảm bảo `GameBootstrap.cs` tự khởi tạo các manager không bị duplicate khi chuyển scene test. | `Scripts/Map/`<br>`RoomPlacementManager.cs` | Snap distance = 7.0f, camera bám mượt mà. |
| **B (Combat)** | • Viết logic nhặt đồ cơ bản trong `InventoryManager.cs`.<br>• Tạo class dữ liệu `ItemData` với 3 loại: Súng (Gun), Giáp (Armor), Giày (Boots). | `Scripts/Items/`<br>`InventoryManager.cs` | Nhặt item vào kho, console in ra: "+1 Gun / +1 Boots". |
| **C (Level)** | • Nhận Tileset từ Thành viên D.<br>• Tạo **Tile Palette** trong Unity (Window $\rightarrow$ 2D $\rightarrow$ Tile Palette) đặt tên `Palette_Mansion`.<br>• Cấu hình các Tile cho Sàn (Floor) và Tường (Wall có collider). | `Assets/_Game/Tiles/`<br>`Palette_Mansion/` | Palette đầy đủ gạch sàn và tường có thể vẽ được ngay bằng cọ Tilemap. |
| **D (Artist)** | • Import toàn bộ Tileset vào Unity: Cài đặt **Texture Type: Sprite (2D and UI)**, **PPU = 16** (hoặc 32), **Filter: Point**, **Compression: None**.<br>• **VẼ NGAY:** Sprite **"Mảng tường gạch phẳng lì"** (`Wall_DeadEnd_Flat.png`) kích thước đúng $32\times 32$ (hoặc $64\times 64$ nếu 32px) khớp màu với tường bao. | `Assets/_Game/Art/Tiles/`<br>`Wall_DeadEnd_Flat.png` | Sprite mảng tường gạch phẳng lì hoàn thiện 100%, sẵn sàng cho cửa cụt. |

---

### 📅 THỨ TƯ (NGÀY 3) — DỰNG 4 PREFABS PHÒNG ĐẦU TIÊN & TƯỜNG CỤT

| Thành viên | Nhiệm vụ chi tiết (Input $\rightarrow$ Process $\rightarrow$ Output) | File / Thư mục đích | Output nghiệm thu cuối ngày |
| :--- | :--- | :--- | :--- |
| **A (Core)** | • Gắn `DeadEndDoorHandler.cs` vào prefab cửa.<br>• Kiểm tra tính năng đồng bộ 2 chiều: Khi đặt phòng A cạnh phòng B mà phòng B không có cửa $\rightarrow$ Cửa phòng A đổi sprite thành `Wall_DeadEnd_Flat.png`, bật blocker vật lý. | `Scripts/Map/`<br>`DeadEndDoorHandler.cs` | Cửa ngõ cụt tự động khóa và biến thành mảng tường gạch đặc khi test. |
| **B (Combat)** | • Kết nối `InventoryManager` với `PlayerStats.cs`: Nhặt Giày $\rightarrow$ Speed tăng lên 4; Nhặt Súng $\rightarrow$ Might cộng thêm 2 xúc xắc khi bắn. | `Scripts/Player/`<br>`PlayerStats.cs` | Chỉ số Player tự động cập nhật đúng khi nhặt trang bị. |
| **C (Level)** | • Dựng hoàn chỉnh 4 Prefabs phòng kích thước bao ngoài $14\times 14\text{m}$, sàn trong $12\times 12\text{m}$:<br>  1. `Room_Foyer.prefab` (Sảnh xuất phát)<br>  2. `Room_Kitchen.prefab` (Nhà bếp)<br>  3. `Room_Library.prefab` (Thư viện)<br>  4. `Room_WineCellar.prefab` (Hầm rượu).<br>• Gắn `RoomPiece`, `RoomZone`, `PlacementBounds` (14x14) và 4 `DoorMarker` ở 4 hướng ($7.0\text{m}$ từ tâm). | `Assets/_Game/Prefabs/Rooms/`<br>`Room_Foyer.prefab`<br>`Room_Kitchen.prefab`<br>`Room_Library.prefab`<br>`Room_WineCellar.prefab` | 4 Prefab phòng hoàn chỉnh, đúng chuẩn snap và collider. |
| **D (Artist)** | • Cắt và hoàn thiện bộ Sprite Props cản đường: Bàn tiệc dài ($2\times 6$ tiles), Kệ sách ($1\times 4$ tiles), Tủ kính nhà bếp, Thùng ủ rượu.<br>• Sprite Player (nhân vật thám tử pixel 16-bit). | `Assets/_Game/Art/Props/`<br>`Assets/_Game/Art/Characters/` | Bộ Props cơ bản đã cắt xong Sprite sẵn sàng cho Thành viên C rải vào phòng. |

---

### 📅 THỨ NĂM (NGÀY 4) — GHÉP NỐI TOÀN DIỆN & SỬA BUG SẢNH CHÍNH

| Thành viên | Nhiệm vụ chi tiết (Input $\rightarrow$ Process $\rightarrow$ Output) | File / Thư mục đích | Output nghiệm thu cuối ngày |
| :--- | :--- | :--- | :--- |
| **A (Core)** | • Kéo 4 Prefab phòng của Thành viên C vào danh sách `roomDeck` của `RoomPlacementManager` trong scene chính `Game.unity`.<br>• Kiểm tra vùng an toàn của `Room_Foyer`: Đi lại trong sảnh không tốn điểm Speed. | `Scenes/Game.unity`<br>`Scripts/Player/`<br>`PlayerRoomTracker.cs` | Người chơi chạy qua lại trong sảnh chính không bị trừ Speed; qua cửa mới trừ 1 Speed. |
| **B (Combat)** | • Viết cơ chế tương tác phím 'E' cơ bản để nhặt đồ từ các hòm/tủ trong phòng (`ItemPickup.cs`). | `Scripts/Items/`<br>`ItemPickup.cs` | Đi lại gần tủ/kệ hiện gợi ý `[E] Nhặt đồ`, bấm 'E' đồ bay vào kho. |
| **C (Level)** | • Rải các Props cản đường vào 4 phòng: Kệ sách thư viện tạo hành lang ziczac, thùng rượu hầm rượu che chắn góc nhìn.<br>• Kiểm tra đảm bảo không có khoảng cách nào giữa 2 vật cản nhỏ hơn $2.0\text{m}$ (tránh kẹt nhân vật). | `Prefabs/Rooms/` (Cập nhật) | Cả 4 phòng đều có chướng ngại vật kiting mượt mà. |
| **D (Artist)** | • Thiết kế khung HUD tối giản tạm thời bằng TextMeshPro: Hiển thị 3 chỉ số Might: 3, Sanity: 3, Speed: 3 và Túi đồ (3 ô trống). | `Prefabs/UI/`<br>`HUD_Canvas.prefab` | HUD hiển thị góc trên màn hình, nhảy số real-time. |

---

### 📅 THỨ SÁU (NGÀY 5) — SPRINT 1 REVIEW & MILESTONE 1 BUILD (18:00)

| Thành viên | Nhiệm vụ chi tiết (Nghiệm thu tuần 1) | Output nghiệm thu cuối ngày |
| :--- | :--- | :--- |
| **CẢ 4 NGƯỜI** | • **15:00 - 17:00:** Chạy kiểm thử tích hợp chéo (Cross-Testing Session).<br>• **17:00 - 17:30:** Chạy lại toàn bộ bộ Unit Tests bằng `HauntedMansionTestRunner`.<br>• **17:30 - 18:00:** Thành viên A merge code 4 nhánh vào `main`, build file `.exe` **Milestone 1**. | **BẢN BUILD TUẦN 1 CHẠY MƯỢT:**<br>1. Player WASD chạy mượt trong phòng 14x14m.<br>2. Ra khỏi sảnh qua cửa trừ đúng 1 Speed.<br>3. Ghép được 4 phòng khít nhau 100% nhờ snap 7.0m.<br>4. Cửa đâm vào tường tự động biến thành mảng tường gạch phẳng lì. |

---

# TUẦN 2: VERTICAL SLICE KỊCH BẢN MANIAC, BẮN SÚNG 'E' & BẪY HẦM RƯỢU

### 🎯 Mục Tiêu Tuần 2:
Hoàn thiện Kịch bản 2 (Sát nhân Maniac): Mở 2 phòng Event $\rightarrow$ Nổ Haunt $\rightarrow$ Lưu Setpoint $\rightarrow$ Maniac xuất hiện cách xa Player $\rightarrow$ Bắn súng 'E' đối kháng $\rightarrow$ Dụ vào Hầm Rượu giật cần gạt đè chết Maniac $\rightarrow$ Màn hình Chiến Thắng.

---

### 📅 THỨ HAI (NGÀY 6) — AI MANIAC TRUY VẾT & STATE MACHINE LƯỢT

| Thành viên | Nhiệm vụ chi tiết | File / Thư mục đích | Output nghiệm thu |
| :--- | :--- | :--- | :--- |
| **A (Core)** | • Viết State Machine cho `GameManager`: `Exploration` $\rightarrow$ `HauntTrigger` $\rightarrow$ `CombatTurn` $\rightarrow$ `Victory / GameOver`.<br>• Lập trình lưu snapshot Setpoint (tọa độ Player, chỉ số 3/3/3, danh sách items). | `Scripts/Core/`<br>`GameManager.cs` | Console in: "Haunt Triggered! Setpoint Saved at (X, Y)". |
| **B (Combat)** | • Hoàn thiện `MonsterController.cs` cho Maniac: Might 4, Speed 2.<br>• Tích hợp thuật toán BFS: Tìm đường ngắn nhất qua các phòng để tiếp cận Player. | `Scripts/Enemy/`<br>`MonsterController.cs` | Maniac mỗi lượt đi 2 phòng, luôn chọn hướng ngắn nhất tới người chơi. |
| **C (Level)** | • Dựng thêm 3 Prefabs phòng mới: `Room_Armory.prefab` (Giáp), `Room_Attic.prefab` (Giày), `Room_Crypt.prefab` (Hầm mộ).<br>• Đánh dấu `RoomType` trong `RoomPiece`: Crypt = Event, Armory = Item. | `Prefabs/Rooms/` | Đã có 7/10 phòng trong game. |
| **D (Artist)** | • Vẽ Sprite Maniac: Tên đồ tể to lớn, áo tạp dề dính máu, cầm rìu sắt.<br>• Vẽ Sprite Vũ khí Súng Lục (Revolver) hiển thị trên tay Player. | `Art/Characters/`<br>`Maniac_Sprite.png` | Sprite Maniac 16-bit sẵn sàng cho Thành viên B gắn Prefab. |

---

### 📅 THỨ BA (NGÀY 7) — CƠ CHẾ BẮN SÚNG PHÍM 'E' & MODAL ĐỐI KHÁNG

| Thành viên | Nhiệm vụ chi tiết | File / Thư mục đích | Output nghiệm thu |
| :--- | :--- | :--- | :--- |
| **A (Core)** | • Bổ sung hàm khóa di chuyển trong `PlayerMovement.cs`: `SetMovementLocked(true)` khi đang mở popup xúc xắc để tránh trôi nhân vật. | `Scripts/Player/`<br>`PlayerMovement.cs` | Khi xúc xắc đang tung, bấm WASD nhân vật đứng yên. |
| **B (Combat)** | • Lập trình `PlayerGunCombat.cs`: Bấm 'E' kiểm tra chung phòng với Maniac $\rightarrow$ Trừ 1 đạn $\rightarrow$ Bật `DiceCombatSystem`.<br>• Nhắc nhở: Maniac miễn nhiễm sát thương súng thường! Bắn chỉ đẩy lùi, không làm giảm máu. | `Scripts/Combat/`<br>`PlayerGunCombat.cs` | Bấm 'E' nổ súng thành công, trừ 1 đạn, console báo: "Maniac miễn nhiễm đạn thường!". |
| **C (Level)** | • Cài đặt móc treo đèn chùm trong `Room_WineCellar.prefab`.<br>• Gắn component `WineCellarTrap.cs` vào cần gạt bẫy gần cửa ra vào. | `Prefabs/Rooms/`<br>`Room_WineCellar.prefab` | Hầm rượu có cần gạt bẫy hiển thị biểu tượng bánh răng tương tác. |
| **D (Artist)** | • Thiết kế giao diện Modal Tung Xúc Xắc Đối Kháng (`DiceDuel_Popup`): Hai bên hiển thị xúc xắc của Player và Quái vật với các chấm tròn 0, 1, 2. | `Prefabs/UI/`<br>`DiceDuel_Modal.prefab` | Popup xuất hiện mượt mà khi bấm 'E' khai hỏa. |

---

### 📅 THỨ TƯ (NGÀY 8) — BẪY ĐÈ ĐÈN CHÙM HẦM RƯỢU & WIN CONDITION

| Thành viên | Nhiệm vụ chi tiết | File / Thư mục đích | Output nghiệm thu |
| :--- | :--- | :--- | :--- |
| **A (Core)** | • Viết cơ chế Victory: Khi Maniac bị tiêu diệt $\rightarrow$ Dừng TurnManager, mở màn hình Chiến Thắng, hé lộ 100% tài liệu luật ẩn của kịch bản Maniac. | `Scripts/Core/`<br>`GameManager.cs` | Game kết thúc mượt mà, văn bản bí mật hiện lên màn hình. |
| **B (Combat)** | • Xử lý va chạm bẫy: Khi người chơi đứng tại cần gạt hầm rượu bấm 'E' $\rightarrow$ Check `Might >= 2` hoặc có Súng $\rightarrow$ Đèn chùm rơi gây 999 sát thương lên Maniac! | `Scripts/Scenario/`<br>`WineCellarTrap.cs` | Dụ được Maniac vào hầm rượu, bấm 'E' đèn rơi đè chết Maniac ngay lập tức. |
| **C (Level)** | • Dựng 3 Prefabs cuối cùng để hoàn thiện đủ 10 phòng: `Room_MirrorRoom`, `Room_Laboratory`, `Room_Conservatory`.<br>• Cấu hình các collider chuẩn để hoàn tất Room Deck 10 phòng. | `Prefabs/Rooms/` | Đủ 100% bộ 10 Prefabs phòng trong Game. |
| **D (Artist)** | • Vẽ Animation đèn chùm rơi vỡ vụn trên sàn đá.<br>• Vẽ icon súng, giáp, giày hiển thị trong 3 ô kho đồ trên HUD. | `Art/VFX/`<br>`Chandelier_Crash.anim` | Hiệu ứng đèn chùm rơi hoành tráng tạo cảm giác thoả mãn cực cao. |

---

### 📅 THỨ NĂM (NGÀY 9) — DI CHUYỂN GIAI ĐOẠN 2 & MANSION LOCKDOWN

| Thành viên | Nhiệm vụ chi tiết | File / Thư mục đích | Output nghiệm thu |
| :--- | :--- | :--- | :--- |
| **A (Core)** | • Đếm số phòng đã đặt: Khi đặt xong phòng 10 $\rightarrow$ Kích hoạt `MansionLockdown()`: Bịt kín toàn bộ cửa hở còn lại.<br>• Chuyển sang luật di chuyển Giai đoạn 2: Đầu lượt Player gieo số xúc xắc = Speed (tối thiểu 1 bước). | `Scripts/Map/`<br>`RoomPlacementManager.cs` | Đặt xong phòng 10 dinh thự tự động khóa chặt; đầu lượt tự đổ xúc xắc lấy Speed. |
| **B (Combat)** | • Xử lý khi Maniac bắt được Player (đứng cùng phòng cuối lượt): Maniac tung 4 xúc xắc Might, Player chống đỡ $\rightarrow$ Trừ thẳng vào Might của Player. Player Might = 0 $\rightarrow$ Gọi Game Over. | `Scripts/Enemy/`<br>`MonsterController.cs` | Maniac tấn công khi áp sát, trừ chỉ số của Player chuẩn theo GDD. |
| **C (Level)** | • Cài đặt `LibraryClue.cs` vào `Room_Library`: Nhấn 'E' gieo Sanity $\ge 2$ nhận +1 Sanity và hiện gợi ý: *"Hãy dụ hắn vào căn hầm chứa rượu!"*. | `Scripts/Scenario/`<br>`LibraryClue.cs` | Người chơi có thể giải đố tìm gợi ý cách giết Maniac tại Thư viện. |
| **D (Artist)** | • Thiết kế Màn hình Game Over (Tử trận rỉ máu) với 2 nút bấm: `[Respawn at Setpoint]` và `[Restart Game]`. | `Prefabs/UI/`<br>`GameOver_Modal.prefab` | Màn hình Game Over hiện lên mượt mà khi Player hết máu. |

---

### 📅 THỨ SÁU (NGÀY 10) — SPRINT 2 REVIEW & VERTICAL SLICE BUILD (18:00)

| Thành viên | Nhiệm vụ chi tiết (Nghiệm thu tuần 2) | Output nghiệm thu cuối ngày |
| :--- | :--- | :--- |
| **CẢ 4 NGƯỜI** | • **15:00 - 17:00:** Chơi thử nghiệm liên tục Kịch bản Maniac từ đầu đến cuối.<br>• **17:00 - 17:30:** Kiểm tra Unit Tests (48/48 tests xanh).<br>• **17:30 - 18:00:** Build file `.exe` **Milestone 2 (Vertical Slice)**. | **VERTICAL SLICE HOÀN HẢO:**<br>Khám phá map $\rightarrow$ Mở 2 Event Maniac $\rightarrow$ Nổ Haunt $\rightarrow$ Maniac đuổi $\rightarrow$ Bắn súng cản bước $\rightarrow$ Dụ vào Hầm Rượu gạt cần đè bẹp Maniac $\rightarrow$ Màn hình Thắng! |

---

# TUẦN 3: KỊCH BẢN GHOST & MINIONS, ĐẨY LÙI 2 PHÒNG, TẾ LỄ PHÒNG GƯƠNG

### 🎯 Mục Tiêu Tuần 3:
Hoàn thiện Kịch bản 1: Ghost xuất hiện ở phòng BFS xa nhất + 2 Minions ở phòng Event. Minions tự đổi hướng thông minh ($\le 1$ đồ thì săn Player, $> 1$ đồ thì về tế lễ Ghost). Đấu Sanity đẩy lùi Ghost 2 phòng (ngõ cụt thì Stun). Tế lễ phòng Gương khi đủ 3 đồ.

---

### 📅 THỨ HAI (NGÀY 11) — SPAWN GHOST & 2 MINIONS THEO BFS ĐỒ THỊ

| Thành viên | Nhiệm vụ chi tiết | File / Thư mục đích | Output nghiệm thu |
| :--- | :--- | :--- | :--- |
| **A (Core)** | • Kiểm tra `MansionGraph.GetFurthestRoomBFS()`: Đảm bảo Ghost luôn xuất hiện ở phòng xa Player nhất.<br>• Tích hợp `HauntSpawnManager.cs`: Spawn Ghost + 2 Minions tại các phòng Event (hoặc phòng thường trừ Sảnh). | `Scripts/Scenario/`<br>`HauntSpawnManager.cs` | Nổ kịch bản Ghost: Quái xuất hiện đúng vị trí chiến lược, không đè vị trí lên nhau. |
| **B (Combat)** | • Lập trình `GhostController`: Might 2, Sanity (Soul Power) 2 (tối đa 5), Speed 3.<br>• Tạo thanh năng lượng Soul Power cho Ghost hiển thị trên HUD (1 đến 5 vạch). | `Scripts/Enemy/`<br>`MonsterController.cs` | Ghost có thanh Soul Power riêng, xuất hiện trên góc màn hình. |
| **C (Level)** | • Cài đặt Tế Đàn Gương Cổ trong `Room_MirrorRoom.prefab`: Vùng trigger ở giữa 3 tấm gương đồng. | `Prefabs/Rooms/`<br>`Room_MirrorRoom.prefab` | Phòng Gương có vòng sáng ma thuật chờ người chơi mang đủ 3 món đồ tới tế lễ. |
| **D (Artist)** | • Vẽ Sprite Ghost: Bóng ma trắng mờ bay lơ lửng, mắt đỏ phát sáng.<br>• Vẽ Sprite Minion: Ma con tí hon bò sát mặt đất. | `Art/Characters/`<br>`Ghost_Sprite.png` | Bộ đôi Sprite Ghost & Minion hoàn thiện đậm chất u ám. |

---

### 📅 THỨ BA (NGÀY 12) — AI MINION THÔNG MINH (SĂN PLAYER $\leftrightarrow$ TẾ LỄ GHOST)

| Thành viên | Nhiệm vụ chi tiết | File / Thư mục đích | Output nghiệm thu |
| :--- | :--- | :--- | :--- |
| **A (Core)** | • Viết cơ chế kiểm tra điều kiện thua: Nếu Ghost đạt Soul Power = 5 $\rightarrow$ Kích hoạt Game Over ngay lập tức ("Ghost đã hấp thụ đủ linh hồn để thống trị dinh thự!"). | `Scripts/Enemy/`<br>`MonsterStats.cs` | Ghost chạm mốc 5 Soul Power game lập tức báo tử trận. |
| **B (Combat)** | • Hoàn thiện `MinionController.cs`: Mỗi lượt gieo 1 xúc xắc để di chuyển.<br>• **Nếu Player $\le 1$ item**: Minion tìm đường đuổi theo Player, chạm Player trừ 1 chỉ số ngẫu nhiên.<br>• **Nếu Player $> 1$ item**: Minion quay đầu chạy về phía Ghost, chạm Ghost thì Minion tự biến mất và Ghost +1 Soul Power! | `Scripts/Enemy/`<br>`MinionController.cs` | Minion đổi AI mượt mà ngay khoảnh khắc người chơi nhặt món đồ thứ 2. |
| **C (Level)** | • Rải các bẫy phụ môi trường: Bụi hoa độc ở Nhà Kính (trừ 1 Speed), Quan tài đá ở Hầm Mộ. | `Prefabs/Rooms/` | Các phòng Event có tính tương tác môi trường sống động. |
| **D (Artist)** | • Thiết kế hiệu ứng hào quang tế lễ khi Minion chạm vào Ghost (luồng sáng xanh nhập thể).<br>• Vẽ UI 5 nấc đầu lâu cho thanh Soul Power của Ghost. | `Art/VFX/`<br>`SoulAbsorb_VFX.prefab` | Hiệu ứng hấp thụ linh hồn rõ ràng, cảnh báo người chơi quái sắp mạnh nhất. |

---

### 📅 THỨ TƯ (NGÀY 13) — ĐẨY LÙI 2 PHÒNG & CHOÁNG (STUN) NGÕ CỤT

| Thành viên | Nhiệm vụ chi tiết | File / Thư mục đích | Output nghiệm thu |
| :--- | :--- | :--- | :--- |
| **A (Core)** | • Tinh chỉnh thuật toán `MansionGraph.PushMonsterBack()`: Loại bỏ phòng cũ để quái không bao giờ quay ngược lại phòng Player.<br>• Nếu phòng lùi đến không có cửa thoát khác $\rightarrow$ Gán cờ `monster.ApplyStun(1)`. | `Scripts/Map/`<br>`MansionGraph.cs` | Quái bị đẩy lùi 2 phòng; nếu dồn vào góc cụt quái dính Stun và mất lượt di chuyển tiếp theo. |
| **B (Combat)** | • Lập trình giao tranh với Ghost: Player đấu bằng **Sanity** gieo xúc xắc.<br>• Nếu Player thắng: Đẩy lùi Ghost 2 phòng. Nếu có Súng: Bắn đạn muối xua đuổi làm Ghost mất máu trực tiếp! | `Scripts/Combat/`<br>`DiceCombatSystem.cs` | Đấu Sanity với Ghost thành công đẩy lùi Ghost ra xa, tạo không gian an toàn. |
| **C (Level)** | • Cài đặt Script kiểm tra điều kiện thắng tại Phòng Gương: Nếu Player đứng trong tế đàn và `inventory.ItemCount >= 3` $\rightarrow$ Nhấn 'E' làm lễ trừ tà tiêu diệt Ghost! | `Scripts/Scenario/`<br>`MirrorRoomRitual.cs` | Thu thập đủ 3 đồ chạy về Phòng Gương tế lễ thành công game báo Chiến Thắng. |
| **D (Artist)** | • Thiết kế hiệu ứng ánh sáng 2D (Light 2D URP): Point Light vàng ấm bám theo Player (đèn bão), ánh sáng lạnh phòng Gương, ánh trăng chiếu rọi Thư Viện. | `Settings/URP/`<br>`2D_Light_Profile` | Căn nhà có độ tương phản sáng tối ma mị, bóng đổ chân thực. |

---

### 📅 THỨ NĂM (NGÀY 14) — HOÀN THIỆN ĐỒ THỊ 10 PHÒNG & LOCKDOWN

| Thành viên | Nhiệm vụ chi tiết | File / Thư mục đích | Output nghiệm thu |
| :--- | :--- | :--- | :--- |
| **A (Core)** | • Tối ưu hóa toàn bộ hệ thống Snapshot Setpoint: Khi chết chọn `Respawn at Setpoint` $\rightarrow$ Player về lại phòng cũ, khôi phục máu, giữ nguyên đồ, Quái vật về điểm spawn ban đầu. | `Scripts/Core/`<br>`GameManager.cs` | Nút Respawn khôi phục trạng thái chuẩn xác 100%, không bị văng lỗi null reference. |
| **B (Combat)** | • Cân bằng số lượng Minion: Áp dụng Hard Cap tối đa **2 Minions** cùng lúc trên toàn map, không sinh thêm nếu đã đủ 2 con. | `Scripts/Scenario/`<br>`HauntSpawnManager.cs` | Không bị tình trạng spam quái tràn ngập bản đồ làm game bế tắc. |
| **C (Level)** | • Kiểm tra lại toàn bộ 10 phòng: Xoay các hướng 0, 90, 180, 270 độ đảm bảo các cửa bắt dính chuẩn xác không bị lệch pixel nào. | `Prefabs/Rooms/` | Cả 10 phòng xoay hướng nào cũng khớp cửa tuyệt đối. |
| **D (Artist)** | • Hoàn thiện toàn bộ hệ thống UI Canvas: Thay thế toàn bộ text tạm bằng font chữ Pixel Gothic ma quái. | `Prefabs/UI/`<br>`MasterCanvas.prefab` | Giao diện chuẩn phong cách retro 16-bit cổ điển. |

---

### 📅 THỨ SÁU (NGÀY 15) — SPRINT 3 REVIEW & MILESTONE 3 BUILD (18:00)

| Thành viên | Nhiệm vụ chi tiết (Nghiệm thu tuần 3) | Output nghiệm thu cuối ngày |
| :--- | :--- | :--- |
| **CẢ 4 NGƯỜI** | • **15:00 - 17:00:** Chơi thử nghiệm chéo cả 2 Kịch bản: Kịch bản Ghost và Kịch bản Maniac.<br>• **17:00 - 17:30:** Chạy lại 48 Unit Tests.<br>• **17:30 - 18:00:** Build file `.exe` **Milestone 3 (Feature Complete)**. | **BẢN BUILD TUẦN 3 ĐẦY ĐỦ 100% TÍNH NĂNG:**<br>Đủ 10 phòng, đủ 2 kịch bản, AI quái thông minh, bẫy đèn chùm, tế lễ phòng gương, hồi sinh tại Setpoint mượt mà! |

---

# TUẦN 4: POLISH ÂM THANH, CÂN BẰNG ĐỘ KHÓ, TEST TẬN RĂNG & SHIP GAME

### 🎯 Mục Tiêu Tuần 4:
Chơi thử nghiệm 20 lượt liên tục, cân bằng chỉ số xúc xắc, lồng ghép âm thanh tiếng bước chân/súng/quái, tinh chỉnh ánh sáng, sửa sạch lỗi và đóng gói bản Golden Master Final Build.

---

### 📅 THỨ HAI (NGÀY 16) — TÍCH HỢP HỆ THỐNG ÂM THANH (AUDIO IMPLEMENTATION)

| Thành viên | Nhiệm vụ chi tiết | File / Thư mục đích | Output nghiệm thu |
| :--- | :--- | :--- | :--- |
| **A (Core)** | • Viết `AudioManager.cs` dạng Singleton với 2 kênh: BGM (nhạc nền lặp) và SFX (âm thanh hiệu ứng phát đè). | `Scripts/Core/`<br>`AudioManager.cs` | Có thể gọi âm thanh ở bất kỳ đâu: `AudioManager.PlaySFX("GunShot")`. |
| **B (Combat)** | • Gắn âm thanh súng nổ vang, tiếng xúc xắc va chạm lách cách, tiếng quái gầm gừ khi tiếp cận người chơi. | `Scripts/Combat/`<br>`DiceCombatSystem.cs` | Bắn súng có tiếng nổ đanh thép vang vọng trong phòng kín. |
| **C (Level)** | • Bắt đầu đợt Playtest 1: Chơi 5 ván game, ghi lại thời gian hoàn thành trung bình và các điểm người chơi bị bối rối. | `Docs/Playtest_Log.md` | Bảng ghi nhận 5 ván chơi đầu tiên. |
| **D (Artist)** | • Thu thập và biên tập âm thanh: Tiếng bước chân trên sàn gỗ cọt kẹt, tiếng cửa kẹt mở, tiếng đèn chùm rơi vỡ vụn, BGM gió rít ma quái. | `Assets/_Game/Audio/`<br>`BGM/` & `SFX/` | Thư viện âm thanh đầy đủ 15 hiệu ứng âm thanh cốt lõi. |

---

### 📅 THỨ BA (NGÀY 17) — CHEAT PANEL & CÂN BẰNG THÔNG SỐ GAME

| Thành viên | Nhiệm vụ chi tiết | File / Thư mục đích | Output nghiệm thu |
| :--- | :--- | :--- | :--- |
| **A (Core)** | • Xây dựng Cheat / Debug Panel (phím tắt F1–F8) để cả team test nhanh:<br>  - F1: Hồi đầy máu 3/3/3.<br>  - F2: Nhặt đủ 3 đồ.<br>  - F3: Nổ nhanh Ghost.<br>  - F4: Nổ nhanh Maniac.<br>  - F5: +1 Soul Power Ghost.<br>  - F6: Giết quái ngay (Test Win).<br>  - F7: Tự sát (Test GameOver/Respawn). | `Scripts/Core/`<br>`DebugCheatPanel.cs` | Bấm phím F1–F8 test được mọi ngóc ngách của game trong 2 giây. |
| **B (Combat)** | • Cân bằng lại thông số sát thương dựa trên phản hồi của Thành viên C: Đảm bảo tỷ lệ thắng của người chơi đạt khoảng **40% – 50%** (chuẩn cảm giác căng thẳng roguelite). | `Scripts/Combat/` | Game có độ khó vừa vặn, không quá dễ cũng không quá ức chế. |
| **C (Level)** | • Chạy Playtest từ ván 6 đến ván 12: Kiểm tra xem các vật cản bàn ghế có làm kẹt nhân vật khi chạy trốn quái không. Nếu có, dịch chuyển props ra rộng hơn. | `Prefabs/Rooms/` | Toàn bộ lối đi quanh bàn ghế rộng $\ge 2.5\text{m}$, chạy mượt mà không vướng collider. |
| **D (Artist)** | • Thêm hiệu ứng rung camera (Camera Shake) khi nổ súng hoặc khi đèn chùm hầm rượu rơi xuống sàn. | `Scripts/Core/`<br>`CameraFollow.cs` | Cảm giác tương tác lực cực kỳ đã tay (Juicy Game Feel). |

---

### 📅 THỨ TƯ (NGÀY 18) — STRESS TEST 100 LƯỢT GHÉP BẢN ĐỒ & SỬA LỖI

| Thành viên | Nhiệm vụ chi tiết | File / Thư mục đích | Output nghiệm thu |
| :--- | :--- | :--- | :--- |
| **A (Core)** | • Viết vòng lặp test tự động ghép ngẫu nhiên 100 bản đồ liên tục: Kiểm tra xem có trường hợp nào bị kẹt không khép được map ở phòng 9–10 không. | `Scripts/Tests/` | 100/100 bản đồ tạo ngẫu nhiên đều khép kín hợp lệ, không crash. |
| **B (Combat)** | • Kiểm tra toàn bộ các trường hợp cạnh biên (Edge Cases): Chết khi đang mở popup xúc xắc, nhặt đồ khi túi đầy, quái bị stun ở góc hẹp. | `Scripts/Combat/` | Không còn bất kỳ lỗi Exception hay đứng hình nào. |
| **C (Level)** | • Chạy Playtest từ ván 13 đến ván 20: Kiểm tra độ rõ ràng của các manh mối gợi ý ở Thư Viện. | `Docs/Playtest_Log.md` | Hoàn thành đủ 20 ván Playtest thực tế có chữ ký xác nhận của team. |
| **D (Artist)** | • Rà soát toàn bộ Sprite Sorting Layers: Đảm bảo nhân vật và quái đứng sau bàn thì bị bàn che, đứng trước bàn thì che bàn (Y-sorting chuẩn). | `Scenes/Game.unity` | Trực quan hình ảnh hoàn hảo, không bị lỗi chồng đè sprite vô lý. |

---

### 📅 THỨ NĂM (NGÀY 19) — PROFILE HIỆU NĂNG & ĐÓNG GÓI BẢN CANDIDATE

| Thành viên | Nhiệm vụ chi tiết | File / Thư mục đích | Output nghiệm thu |
| :--- | :--- | :--- | :--- |
| **A (Core)** | • Mở Unity Profiler: Kiểm tra bộ nhớ, đảm bảo không có rò rỉ bộ nhớ (Memory Leak), FPS ổn định vững chắc ở mức **60 FPS** trên máy cấu hình yếu. | `Build/Profiling/` | Profiler hiển thị đường màu xanh mượt mà, GC Alloc $< 1\text{KB}$ mỗi frame. |
| **B (Combat)** | • Rà soát lại toàn bộ mã nguồn, xóa bỏ các dòng `Debug.Log` rác không cần thiết để tăng tốc độ game. | `Scripts/` | Code sạch bóng, tối ưu tốc độ thực thi. |
| **C (Level)** | • Viết tài liệu tóm tắt cốt truyện và cách chơi (How to Play) đính kèm vào menu game. | `Docs/HowToPlay.txt` | Người chơi mới mở game lên đọc 1 phút là hiểu luật chơi. |
| **D (Artist)** | • Thiết kế Icon game và Splash Screen khởi động mang phong cách retro pixel kinh dị. | `ProjectSettings/`<br>`PlayerSettings` | Icon game hiển thị đẹp mắt trên Desktop Windows. |

---

### 📅 THỨ SÁU (NGÀY 20) — GOLDEN MASTER SHIPMENT (XUẤT XƯỞNG DỰ ÁN)!

| Thời gian | Hoạt động của cả 4 thành viên | Tiêu chí nghiệm thu xuất xưởng (Definition of Done) |
| :---: | :--- | :--- |
| **09:00 - 12:00** | Cả 4 thành viên ngồi test chéo phiên bản Release Candidate lần cuối cùng. | Không phát sinh bất kỳ lỗi nghiêm trọng (Critical Bug) nào. |
| **13:00 - 14:00** | Chạy toàn bộ 48 Automated Unit Tests lần cuối cùng: Đạt **48/48 PASS**! | File log test xanh sạch 100%. |
| **14:00 - 16:00** | Thành viên A xuất bản Build chính thức (Build Release Windows x64) nén thành file `HauntedMansion_v1.0_Final.zip`. | Bản game tự chạy độc lập, mở lên chơi mượt từ Sảnh đến Chiến Thắng. |
| **16:00 - 18:00** | **HỌP TỔNG KẾT DỰ ÁN (PROJECT RETROSPECTIVE):** Đánh giá thành quả 4 tuần, liên hoan ăn mừng dự án hoàn thành đúng tiến độ! | 🏆 **GAME ĐÃ SẴN SÀNG UPLOAD LÊN ITCH.IO / STEAM!** |

---

## 📌 BẢNG ĐỐI CHIẾU TRÁCH NHIỆM & OUTPUT CUỐI CÙNG

```
┌────────────────────────────────────────────────────────────────────────┐
│                      MA TRẬN TRÁCH NHIỆM 4 THÀNH VIÊN                  │
├──────────────┬────────────────────────┬────────────────────────────────┤
│ THÀNH VIÊN   │ TRÁCH NHIỆM CHÍNH      │ SẢN PHẨM BÀN GIAO CUỐI CÙNG    │
├──────────────┼────────────────────────┼────────────────────────────────┤
│ **A (Bạn)**  │ Core, Map, Graph, Git  │ Master Scene, Đồ thị BFS 10m,  │
│              │ & Build Pipeline       │ 48 Unit Tests, Bản Build Final │
├──────────────┼────────────────────────┼────────────────────────────────┤
│ **B**        │ Combat, Súng, Quái AI, │ Bắn Súng 'E', Xúc Xắc Đối Kháng│
│              │ Dice System & Turns    │ AI Maniac/Ghost, Stun 2 phòng  │
├──────────────┼────────────────────────┼────────────────────────────────┤
│ **C**        │ Level Design, Prefabs, │ 10 Prefabs Phòng Chuẩn 14x14m, │
│              │ Bẫy Hầm Rượu & QA Play │ Bố trí Props Kiting, 20 Playtest│
├──────────────┼────────────────────────┼────────────────────────────────┤
│ **D**        │ Pixel Art, Tilesets,   │ Bộ Tileset Gothic, Sprite Quái,│
│              │ UI Canvas & Âm Thanh   │ Canvas HUD Gothic, 15 SFX/BGM  │
└──────────────┴────────────────────────┴────────────────────────────────┘
```
