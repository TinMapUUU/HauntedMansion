# 👥 BẢNG PHÂN CHIA CÔNG VIỆC THEO TỪNG THÀNH VIÊN (MEMBER-CENTRIC WORK BREAKDOWN)
**Dự án:** Haunted Mansion (Unity 6 / 2D Top-Down Mystery Survival)  
**Vai trò:** Lead Game Designer & Technical Producer  
**Thời gian:** 4 Tuần (Deadline: Thứ Sáu hàng tuần lúc 18:00)

---

## 🧭 MA TRẬN PHÂN VAI & PHẠM VI TRÁCH NHIỆM

```
┌────────────────────────────────────────────────────────────────────────┐
│                      ĐỘI NGŨ DỰ ÁN (4 THÀNH VIÊN)                     │
├──────────────┬────────────────────────┬────────────────────────────────┤
│ THÀNH VIÊN   │ CHỨC DANH CHÍNH        │ TRỌNG TÂM CÔNG VIỆC            │
├──────────────┼────────────────────────┼────────────────────────────────┤
│ **A (BẠN)**  │ Lead Core & Map Dev    │ Core Loop, Map Snap 7m, BFS,   │
│              │ (Kỹ thuật trưởng)      │ Setpoint Snapshot, Git & Build │
├──────────────┼────────────────────────┼────────────────────────────────┤
│ **B**        │ Combat & AI Programmer │ Xúc xắc D6, Súng 'E', Maniac,  │
│              │ (Gameplay & Đấu quái)  │ Ghost & Minions, Stun/Knockback│
├──────────────┼────────────────────────┼────────────────────────────────┤
│ **C**        │ Game Designer & Level  │ Dựng 10 Prefab Phòng 14x14m,   │
│              │ (Màn chơi & Bố cục)    │ Bẫy Hầm Rượu, SO Deck, Playtest│
├──────────────┼────────────────────────┼────────────────────────────────┤
│ **D**        │ 2D Pixel Artist & UI   │ Tileset Gothic, Sprite Quái,   │
│              │ (Đồ họa & Âm thanh)    │ Canvas HUD, URP Light, SFX/BGM │
└──────────────┴────────────────────────┴────────────────────────────────┘
```

---

# 👤 THÀNH VIÊN A (BẠN) — LEAD CORE & MAP PROGRAMMER

> **Mục tiêu tối thượng:** Đảm bảo xương sống kỹ thuật vận hành trơn tru: Bản đồ mở rộng khít 100%, đồ thị BFS chuẩn xác, State Machine chuyển nhịp mượt mà, Unit Tests luôn xanh 100%, không xung đột code.

### 📁 Thư Mục & Files Phụ Trách:
* `Assets/_Game/Scripts/Core/` (`GameManager.cs`, `TurnManager.cs`, `GameBootstrap.cs`, `CameraFollow.cs`)
* `Assets/_Game/Scripts/Map/` (`RoomPlacementManager.cs`, `DeadEndDoorHandler.cs`, `MansionGraph.cs`, `ExplorationDoor.cs`, `RoomPiece.cs`, `DoorMarker.cs`)
* `Assets/_Game/Scripts/Player/` (`PlayerRoomTracker.cs`, `PlayerStats.cs`)
* `Assets/_Game/Scripts/Tests/` (`HauntedMansionUnitTests.cs`, `HauntedMansionTestRunner.cs`)
* **Scene Quản Lý Độc Quyền:** `Assets/_Game/Scenes/Game.unity` *(Chỉ Thành viên A được sửa và commit file này)*

### 📝 Chi Tiết Công Việc Của Thành Viên A:

#### Tuần 1: Khung Lưới Bản Đồ & Vùng Sảnh An Toàn
* **Công việc cụ thể:**
  1. Kiểm tra và duy trì bộ 48 Automated Unit Tests luôn đạt 100% Pass.
  2. Cấu hình snap distance chuẩn `7.0f` trong `RoomPlacementManager.cs` (tâm phòng $14\times 14\text{m}$ ra mép cửa đúng $7\text{m}$).
  3. Gộp cụm sảnh khởi đầu (`FoyerZone`, `EntranceHallZone`, `GrandHallZone`) thành Vùng An Toàn (`isSafeFoyerZone = true`): Người chơi chạy qua lại trong sảnh **tuyệt đối không bị trừ Speed**.
  4. Hoàn thiện cơ chế cửa cụt 2 chiều trong `DeadEndDoorHandler.cs`: Khi cửa nhìn vào tường phẳng $\rightarrow$ Tự động đổi sprite thành tường gạch phẳng, bật collider cản vật lý, tắt trigger khám phá.
* **Đầu ra bàn giao (Deliverable):** Scene chính chạy được vòng lặp khám phá 4 phòng đầu tiên, đi trong sảnh không mất điểm, cửa cụt biến thành tường gạch.

#### Tuần 2: Turn Manager & Snapshot Setpoint
* **Công việc cụ thể:**
  1. Lập trình State Machine cho `GameManager`: `Exploration` $\rightarrow$ `HauntTrigger` $\rightarrow$ `CombatTurn` $\rightarrow$ `Victory / GameOver`.
  2. Viết cơ chế lưu **Snapshot Setpoint**: Ngay khoảnh khắc nổ Haunt, lưu tọa độ Player, chỉ số 3/3/3 và toàn bộ vật phẩm trong túi.
  3. Lập trình cơ chế **Mansion Lockdown**: Khi biến đếm đặt phòng chạm mốc 10 phòng $\rightarrow$ Quét toàn bộ cửa hở còn lại trên bản đồ và niêm phong thành tường đặc.
  4. Chuyển đổi luật di chuyển Giai đoạn 2: Đầu lượt Player gieo số xúc xắc = Speed, áp dụng mức sàn tối thiểu 1 bước.
* **Đầu ra bàn giao:** Hệ thống chuyển lượt Player $\leftrightarrow$ Monster hoạt động mượt mà; Setpoint được lưu an toàn; phòng thứ 10 tự động khóa map.

#### Tuần 3: Đẩy Lùi 2 Phòng, Stun Ngõ Cụt & Hồi Sinh Setpoint
* **Công việc cụ thể:**
  1. Tinh chỉnh thuật toán `MansionGraph.PushMonsterBack()`: Quái bị đẩy lùi 2 phòng né phòng Player, loại bỏ phòng vừa đi qua để không bao giờ quay lại cắn Player.
  2. Xử lý ngõ cụt: Nếu phòng lùi đến không còn cửa thoát $\rightarrow$ Gán cờ `monster.ApplyStun(1)` (quái mất lượt kế tiếp).
  3. Hoàn thiện logic màn hình Game Over:
     - Nút `[Respawn at Setpoint]`: Khôi phục Player về vị trí và chỉ số lúc nổ kịch bản, quái về điểm spawn ban đầu, giữ nguyên đồ.
     - Nút `[Restart Game]`: Xóa map, reset 3/3/3, làm mới từ đầu.
* **Đầu ra bàn giao:** Quái bị đẩy lùi 2 phòng chuẩn xác; quái dồn góc cụt bị Stun; hồi sinh Setpoint không văng lỗi null.

#### Tuần 4: Cheat Panel, Tối Ưu Hiệu Năng & Đóng Gói Final Build
* **Công việc cụ thể:**
  1. Viết `DebugCheatPanel.cs` phím tắt F1–F8 để cả team test nhanh mọi tình huống (F1 hồi máu, F2 nhặt súng, F3 nổ Ghost, F4 nổ Maniac, F6 giết quái).
  2. Chạy stress-test 100 lượt ghép map tự động bằng script, đảm bảo không bao giờ bị nghẽn bản đồ ở phòng 9–10.
  3. Mở Unity Profiler tối ưu hóa bộ nhớ: Triệt tiêu GC Alloc trong vòng lặp `Update`, khóa cố định 60 FPS.
  4. Đóng gói bản cài đặt Release Windows x64: `HauntedMansion_v1.0_Final.zip`.
* **Đầu ra bàn giao:** Bản build `.exe` hoàn chỉnh, không crash, phím F1–F8 hỗ trợ nghiệm thu tức thì.

---

# 👤 THÀNH VIÊN B — COMBAT & ENEMY AI PROGRAMMER

> **Mục tiêu tối thượng:** Xây dựng hệ thống chiến đấu xúc xắc kịch tính, thao tác phím 'E' bắn súng mượt mà, và lập trình AI thông minh cho Maniac, Ghost và Minions.

### 📁 Thư Mục & Files Phụ Trách:
* `Assets/_Game/Scripts/Dice/` (`DiceSystem.cs`)
* `Assets/_Game/Scripts/Combat/` (`PlayerGunCombat.cs`, `DiceCombatSystem.cs`)
* `Assets/_Game/Scripts/Enemy/` (`MonsterStats.cs`, `MonsterController.cs`, `MinionController.cs`)
* `Assets/_Game/Scripts/Items/` (`InventoryManager.cs`, `ItemData.cs`, `ItemPickup.cs`)
* **Workspace Scene Riêng:** `Assets/_Game/Scenes/Workspaces/Sandbox_Combat.unity`

### 📝 Chi Tiết Công Việc Của Thành Viên B:

#### Tuần 1: Xúc Xắc Betrayal D6 & Hệ Thống Kho Đồ (Inventory)
* **Công việc cụ thể:**
  1. Viết `DiceSystem.cs`: Xúc xắc D6 `[0, 0, 1, 1, 1, 2]` (kỳ vọng $0.833$, bảo hiểm tối thiểu 1 bước).
  2. Viết `InventoryManager.cs` và `ItemData.cs`: Quản lý 3 món đồ:
     - Súng lục: Might +2 xúc xắc khi bắn, tiêu tốn đạn.
     - Áo giáp: Giảm 1 sát thương nhận vào khi thua xúc xắc.
     - Giày da: Speed +1 phòng di chuyển.
  3. Viết `ItemPickup.cs`: Đứng gần vật phẩm bấm 'E' để nhặt vào túi đồ.
* **Đầu ra bàn giao:** Test 1000 lượt roll xúc xắc đúng tỷ lệ; nhặt đồ vào túi hiển thị đúng chỉ số.

#### Tuần 2: Bắn Súng Phím 'E', Đấu Xúc Xắc & AI Maniac Săn Đuổi
* **Công việc cụ thể:**
  1. Lập trình `PlayerGunCombat.cs`:
     - Khi đứng chung phòng với quái $\rightarrow$ Bấm phím **'E'** để nổ súng.
     - Trừ 1 viên đạn, khóa di chuyển nhân vật, mở popup đấu xúc xắc.
  2. Lập trình `DiceCombatSystem.cs`: Đấu tay đôi (Player Roll vs Monster Roll). Sát thương $= \text{Base (2)} + \text{Delta}$.
  3. Lập trình `MonsterController.cs` cho **Maniac**:
     - Might 4, Speed 2.
     - Miễn nhiễm hoàn toàn với sát thương súng đạn thường (bắn súng chỉ có tác dụng đẩy lùi).
     - AI tìm đường ngắn nhất (BFS Door Graph) đuổi theo Player 2 phòng/lượt.
* **Đầu ra bàn giao:** Bấm 'E' nổ súng vào Maniac kích hoạt đối kháng xúc xắc; Maniac biết tìm đường truy đuổi Player qua các cửa.

#### Tuần 3: AI Ghost Chủ & Ma Con (Minions) Thông Minh
* **Công việc cụ thể:**
  1. Lập trình `MonsterController.cs` cho **Ghost**: Might 2, Speed 3, Soul Power khởi điểm 2 (tối đa 5). Giao tranh bằng Sanity.
  2. Lập trình `MinionController.cs`: Di chuyển bằng 1 xúc xắc D6 mỗi lượt.
     - **Nếu Player $\le 1$ đồ:** Minion rượt theo Player; cuối lượt đứng chung phòng trừ 1 chỉ số ngẫu nhiên.
     - **Nếu Player $> 1$ đồ:** Minion quay đầu chạy về phía Ghost; chạm Ghost thì Minion biến mất và Ghost +1 Soul Power!
  3. Điều kiện Ghost thắng: Giết Player HOẶC tích lũy đủ 5 Soul Power $\rightarrow$ Game Over.
  4. Hard Cap: Khống chế tối đa **2 Minions** cùng lúc trên toàn bản đồ.
* **Đầu ra bàn giao:** Minion tự đổi hướng thông minh khi nhặt đồ thứ 2; chạm Ghost tự tế lễ; Ghost đạt 5 Power game báo thua.

#### Tuần 4: Sửa Lỗi Biên (Edge Cases) & Cân Bằng Độ Khó
* **Công việc cụ thể:**
  1. Bắt các trường hợp lỗi biên: Chết khi đang mở popup xúc xắc, nhặt đồ khi túi đầy, hết đạn khi bấm 'E'.
  2. Phối hợp với Thành viên C điều chỉnh lượng máu của Ghost/Maniac và số xúc xắc quái vật.
  3. Đảm bảo tỷ lệ người chơi chiến thắng đạt khoảng **40% – 50%** (chuẩn cảm giác căng thẳng roguelite).
* **Đầu ra bàn giao:** Hệ thống chiến đấu hoàn toàn sạch bug, không có exception nào trong Console.

---

# 👤 THÀNH VIÊN C — GAME DESIGNER & LEVEL CONTENT SETUP

> **Mục tiêu tối thượng:** Dựng hoàn chỉnh 10 Prefab phòng chuẩn $14\times 14\text{m}$, sắp đặt Props cản đường tạo hành lang kiting kiểu *Soul Knight*, cấu hình bẫy phòng và trực tiếp kiểm thử cân bằng game.

### 📁 Thư Mục & Files Phụ Trách:
* `Assets/_Game/Prefabs/Rooms/` (Bộ 10 Prefab phòng)
* `Assets/_Game/Data/Rooms/` (10 file `RoomDataSO.asset`)
* `Assets/_Game/Data/Items/` (3 file `ItemDataSO.asset`)
* `Assets/_Game/Scripts/Scenario/` (`WineCellarTrap.cs`, `LibraryClue.cs`, `MirrorRoomRitual.cs`)
* **Workspace Scene Riêng:** `Assets/_Game/Scenes/Workspaces/Sandbox_Rooms.unity`

### 📝 Chi Tiết Công Việc Của Thành Viên C:

#### Tuần 1: Cài Đặt Tile Palette & Dựng 4 Phòng Đầu Tiên
* **Công việc cụ thể:**
  1. Nhận Tileset từ Thành viên D, tạo **Tile Palette** trong Unity với PPU = 16 (hoặc 32).
  2. Quy chuẩn kích thước: Bao ngoài $14\times 14\text{m}$, sàn trong $12\times 12\text{m}$, tường bao dày $1\text{m}$.
  3. Dựng 4 Prefabs phòng đầu tiên:
     - `Room_Foyer.prefab` (Sảnh an toàn)
     - `Room_Kitchen.prefab` (Nhà bếp)
     - `Room_Library.prefab` (Thư viện)
     - `Room_WineCellar.prefab` (Hầm rượu)
  4. Gắn `RoomPiece`, `RoomZone`, `PlacementBounds` và 4 `DoorMarker` ở 4 hướng (cách tâm đúng $7.0\text{m}$).
* **Đầu ra bàn giao:** 4 Prefab phòng hoàn chỉnh, đặt cạnh nhau snap khít 100%, không lệch trục.

#### Tuần 2: Dựng 6 Phòng Còn Lại, Bố Trí Props Kiting & Bẫy Hầm Rượu
* **Công việc cụ thể:**
  1. Dựng tiếp 6 Prefabs phòng: `Room_Armory`, `Room_Attic`, `Room_MirrorRoom`, `Room_Laboratory`, `Room_Conservatory`, `Room_Crypt`.
  2. **Bố trí Props cản đường (Kiting Cover):** Đặt bàn tiệc dài ($2\times 6$), kệ sách ($1\times 4$), thùng rượu đôi sao cho hành lang chạy trốn rộng tối thiểu **$2.5\text{m}$** (đủ cho 2 nhân vật tránh nhau).
  3. Cài đặt bẫy trong `Room_WineCellar`: Gắn component `WineCellarTrap.cs` (kết nối sprite `Trap_Chandelier_Hanging.png` treo trên cao, `Light2D` nến vàng ấm, và `ParticleSystem` khói bụi). Người chơi bấm 'E' (Might $\ge 2$ hoặc có Súng) thả đèn chùm lao xuống đè chết Maniac!
  4. Cài đặt `LibraryClue.cs` trong `Room_Library`: Gieo Sanity $\ge 2$ nhận +1 Sanity và manh mối diệt quái.
* **Đầu ra bàn giao:** Đủ bộ 10 Prefabs phòng có chướng ngại vật kiting; bẫy đèn chùm Hầm Rượu kích hoạt đè chết Maniac mượt mà.

#### Tuần 3: ScriptableObjects, Weighted Deck & Tế Đàn Phòng Gương
* **Công việc cụ thể:**
  1. Tạo 10 file ScriptableObject `RoomDataSO` đại diện cho 10 phòng (phân loại rõ: Safe, Item, Normal, Event).
  2. Cấu hình **Weighted Deck**: Đảm bảo phòng Súng và 2 phòng Event luôn xuất hiện trong vòng **6 – 8 phòng đầu tiên**.
  3. Cài đặt vùng tế lễ trong `Room_MirrorRoom`: Gắn script kiểm tra nếu người chơi có đủ 3 món đồ $\rightarrow$ Bấm 'E' tế lễ tiêu diệt Ghost.
* **Đầu ra bàn giao:** Hệ thống chia bài luôn kích hoạt Haunt tự nhiên ở phòng 6–8; cơ chế thắng tại Phòng Gương hoạt động chuẩn.

#### Tuần 4: 20 Ván Playtest Cân Bằng & Viết Hướng Dẫn Chơi
* **Công việc cụ thể:**
  1. Trực tiếp chơi thử 20 ván game liên tục trên bản build máy tính.
  2. Đo đạc thời gian kiting trong phòng (mục tiêu: 8 – 15 giây cho một pha rượt đuổi).
  3. Tinh chỉnh lại vị trí props nếu phát hiện bất kỳ góc hẹp nào khiến nhân vật bị kẹt chân collider.
  4. Viết file tóm tắt luật chơi ngắn gọn (`HowToPlay.txt`) gửi cho Thành viên D đưa vào Menu game.
* **Đầu ra bàn giao:** Bản nhật ký 20 ván Playtest; không còn góc chết collider trong toàn bộ 10 phòng.

---

# 👤 THÀNH VIÊN D — 2D PIXEL ARTIST & UI/AUDIO PRODUCER

> **Mục tiêu tối thượng:** Đem lại diện mạo thẩm mỹ Gothic Pixel 16-bit u tối, thiết kế giao diện HUD trực quan, ánh sáng 2D URP rùng rợn và hiệu ứng âm thanh sống động.

### 📁 Thư Mục & Files Phụ Trách:
* `Assets/_Game/Art/Tiles/` (Tileset sàn, tường, `Wall_DeadEnd_Flat.png`)
* `Assets/_Game/Art/Props/` (Bàn ghế, kệ sách, rương, đèn chùm, thùng rượu)
* `Assets/_Game/Art/Characters/` (Player, Maniac, Ghost, Minion)
* `Assets/_Game/Prefabs/UI/` (HUD Canvas, Modal Xúc xắc, Màn hình Win/Lose)
* `Assets/_Game/Audio/` (`BGM/`, `SFX/`)
* `Assets/_Game/Settings/URP/` (Cấu hình Ánh Sáng 2D Light)

### 📝 Chi Tiết Công Việc Của Thành Viên D:

#### Tuần 1: Chốt Master Tileset, Sprite Tường Cụt & Sprite Nhân Vật
* **Công việc cụ thể:**
  1. Tìm/tải bộ Master Tileset Gothic 16-bit (chuẩn PPU = 16 hoặc 32).
  2. **Nhiệm vụ tối quan trọng:** Vẽ sprite **"Mảng tường gạch phẳng lì"** (`Wall_DeadEnd_Flat.png`) khớp 100% với màu sắc và vân gạch của tường bao để dùng cho cửa cụt.
  3. Cắt các Sprite Props nội thất: Kệ sách, bàn ăn dài, tủ gỗ, bếp gang, thùng rượu.
  4. Vẽ Sprite nhân vật Player thám tử (Idle và Walk 4 hướng).
  5. Cài đặt Import Settings: `Filter Mode = Point`, `Compression = None`, `PPU = 16` (hoặc 32).
* **Đầu ra bàn giao:** Bộ Sprite hoàn chỉnh bàn giao cho Thành viên C làm Prefab phòng; sprite tường cụt khớp 100%.

#### Tuần 2: Thiết Kế HUD Pixel, Sprite Maniac & Modal Xúc Xắc
* **Công việc cụ thể:**
  1. Thiết kế Canvas UI HUD:
     - 3 Thanh chỉ số: Might (icon Nắm đấm/Kiếm), Sanity (icon Não bộ), Speed (icon Đôi giày).
     - 3 Ô kho đồ: Hiển thị icon Súng kèm số lượng đạn (vd: 6/6), Giáp, Giày.
  2. Vẽ Sprite **Maniac**: Tên sát nhân đồ tể to lớn, áo dính máu, tay cầm rìu sắt.
  3. Thiết kế Modal Tung Xúc Xắc Đối Kháng: Khung popup 2 bên hiển thị xúc xắc nảy số sinh động khi bấm 'E' nổ súng.
  4. Vẽ Animation đèn chùm rơi vỡ vụn trên sàn đá.
* **Đầu ra bàn giao:** HUD hiển thị real-time số liệu của Player; popup xúc xắc mở lên kịch tính; sprite Maniac hoàn thiện.

#### Tuần 3: Sprite Ghost/Minion, Ánh Sáng 2D URP & Font Chữ Gothic
* **Công việc cụ thể:**
  1. Vẽ Sprite **Ghost** (bóng ma mờ ảo bay lơ lửng, mắt đỏ) và **Minion** (quái nhỏ bò sát đất).
  2. Thiết kế thanh Soul Power của Ghost (1 đến 5 nấc đầu lâu phát sáng).
  3. Cài đặt **URP 2D Lighting**:
     - Global Light 2D cường độ yếu màu xanh tím đêm tối ($0.15$).
     - Point Light 2D vàng ấm gắn vào Player (quầng sáng đèn bão tầm nhìn 5m).
     - Ánh trăng chiếu qua cửa sổ Thư viện, đuốc chập chờn ở Hầm mộ.
  4. Nhập font chữ Pixel Gothic ma quái thay thế toàn bộ font Arial/TextMeshPro mặc định.
* **Đầu ra bàn giao:** Biệt thự có chiều sâu ánh sáng ma mị; Sprite Ghost & Minion hoàn thiện; giao diện Gothic đồng nhất.

#### Tuần 4: Hệ Thống Âm Thanh (SFX/BGM), Game Feel & Màn Hình Thắng/Thua
* **Công việc cụ thể:**
  1. Tích hợp 15 hiệu ứng âm thanh cốt lõi:
     - BGM: Nhạc nền ambient gió rít, tiếng đàn piano rải rác ma quái.
     - SFX: Tiếng bước chân cọt kẹt, tiếng mở cửa gỗ, tiếng xúc xắc va chạm giòn tan, tiếng súng nổ vang, tiếng quái gầm, tiếng đèn chùm rơi vỡ.
  2. Hiệu ứng Game Feel: Thêm rung chấn Camera Shake khi bắn súng hoặc khi đèn chùm rơi.
  3. Vẽ màn hình Game Over rỉ máu và Màn hình Chiến Thắng hé lộ toàn bộ văn bản bí mật của kịch bản.
  4. Thiết kế Logo game và Icon ứng dụng trên Windows.
* **Đầu ra bàn giao:** Game có âm thanh sống động, tương tác lực đã tay, màn hình kết thúc chuyên nghiệp.

---

## 📅 LỊCH TRÌNH BÀN GIAO CHÉO GIỮA CÁC THÀNH VIÊN (CROSS-HANDOFF SCHEDULE)

| Ngày | Người Gửi $\rightarrow$ Người Nhận | Nội Dung Bàn Giao | Tác Vụ Kế Tiếp |
| :---: | :--- | :--- | :--- |
| **T3 Tuần 1** | **D $\rightarrow$ C** | Bộ Tileset PPU=16/32 & Sprite Tường Cụt | Thành viên C bắt đầu dựng Prefab phòng. |
| **T4 Tuần 1** | **C $\rightarrow$ A** | 4 Prefab phòng đầu tiên ($14\times 14\text{m}$) | Thành viên A kéo vào Scene kiểm tra snap 7.0m. |
| **T3 Tuần 2** | **D $\rightarrow$ B** | Sprite Maniac & Modal Popup Xúc Xắc | Thành viên B kết nối AI quái và hệ thống bắn súng. |
| **T4 Tuần 2** | **C $\rightarrow$ B** | Prefab Hầm Rượu có cần gạt bẫy đèn | Thành viên B lập trình code đè bẹp Maniac. |
| **T3 Tuần 3** | **D $\rightarrow$ B** | Sprite Ghost, Minion & Thanh Soul Power | Thành viên B lập trình AI săn người / về tế lễ. |
| **T4 Tuần 3** | **A $\rightarrow$ C** | Scene hoàn chỉnh đồ thị 10 phòng & Setpoint | Thành viên C bắt đầu chu kỳ 20 lượt Playtest. |
| **T3 Tuần 4** | **D $\rightarrow$ A** | Bộ Audio SFX/BGM & UI Win/Lose hoàn chỉnh | Thành viên A tích hợp và xuất bản Build Final. |
