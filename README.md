## Bàn giao Tuần 3 — thành viên A

- **Thái Văn Quý — Core & Map.** Nền triển khai `develop 222f41a`; Pushback tối đa hai phòng, Respawn về Setpoint và spawn ban đầu.
- Respawn giữ đồ lúc chết; hoàn đạn về Setpoint là quyết định bổ sung người dùng đã chốt. Gieo lại bước theo Speed hiệu dụng, tối thiểu một bước.
- Kết quả gần nhất ngày 20/11/2026: **557/0** bộ chính; Respawn **2/0**, Restart **2/0**, TurnManager **3/0**, Pushback **7/0**; đã rà lại log/mã khi đóng gói.
- Game view có bộ dò/API/Input System và nút bấm thật do agent điều khiển. **Quý CHƯA nghiệm thu ván tự nhiên Tuần 3 bằng bàn phím vật lý**; Pushback/Stun Maniac/Minion trong Game view và Stun khi 0 bước lùi chưa xác nhận/chốt.
- [Xem bàn giao Tuần 3, luật bổ sung, bằng chứng và giới hạn kiểm thử](docs/HANDOFF_MEMBER_A_WEEK3.md). Các mục Tuần 1/2 và README cũ được giữ bên dưới làm lịch sử; luật hiện hành xem báo cáo Tuần 3.

## Nghiệm thu Tuần 2 — thành viên A

- **Thái Văn Quý — Core & Map.** Đã kiểm tra Ghost và Maniac, Setpoint, lượt Player và Monster, Lockdown ở phòng thứ 10 và Restart.
- Unity `6000.5.9f1` đạt **248/248** ở bộ chính, **2/2** hồi quy Restart và **3/3** hồi quy TurnManager.
- [Xem báo cáo nghiệm thu Tuần 2 và cách chạy kiểm thử](docs/HANDOFF_MEMBER_A_WEEK2.md)

## Bàn giao Tuần 1 — thành viên A

- **Thái Văn Quý — Lead Core & Map.** Mục này dùng phân công A hiện tại. Phần phân công trong README cũ bên dưới có thể đã lỗi thời.
- Phạm vi gồm snap cửa 7 m, ba vùng sảnh an toàn và xử lý cửa cụt hai chiều. A tích hợp và kiểm tra bốn prefab do C bàn giao.
- Bộ kiểm thử sau tích hợp đạt **99 pass, 0 fail** trước đợt chỉnh hình tường/cửa hiện tại.
- [Xem bản bàn giao Tuần 1 của thành viên A](docs/HANDOFF_MEMBER_A_WEEK1.md)

# 🏰 HAUNTED MANSION — GAME DESIGN & TECHNICAL ARCHITECTURE BIBLE
> **Dự án:** Haunted Mansion (Digital Boardgame / Turn-Based Mystery Survival Roguelite)  
> **Nền tảng:** Unity 6 (`6000.5.9f1`), 2D Top-Down URP  
> **Vai trò:** Lead Game Designer & Technical Producer (10+ năm kinh nghiệm Indie Unity)  
> **Trạng thái:** Base Code & Prefabs Tuần 1-2 Hoàn Thiện, 295/295 Automated Unit Tests Đạt Chuẩn Pass Tuyệt Đối.

---

## 📑 MỤC LỤC
1. [TỔNG QUAN DỰ ÁN & GAME DESIGN CORE LOOP](#1-tổng-quan-dự-án--game-design-core-loop)
2. [CÁC QUYẾT ĐỊNH THIẾT KẾ ĐÃ CHỐT (LOCKED DESIGN DECISIONS)](#2-các-quyết-định-thiết-kế-đã-chốt-locked-design-decisions)
3. [CẤU TRÚC THƯ MỤC & KIẾN TRÚC MÃ NGUỒN](#3-cấu-trúc-thư-mục--kiến-trúc-mã-nguồn)
4. [CHI TIẾT CÁC HỆ THỐNG ĐÃ CODE & SỬA LỖI](#4-chi-tiết-các-hệ-thống-đã-code--sửa-lỗi)
5. [HƯỚNG DẪN SETUP SCENE & COMPONENT CHECKLIST](#5-hướng-dẫn-setup-scene--component-checklist)
6. [HƯỚNG DẪN CHẠY AUTOMATED UNIT TESTS](#6-hướng-dẫn-chạy-automated-unit-tests)
7. [KẾ HOẠCH PHÂN CÔNG 4 THÀNH VIÊN (A, B, C, D) — ROADMAP 4 TUẦN](#7-kế-hoạch-phân-công-4-thành-viên-a-b-c-d--roadmap-4-tuần)
8. [QUY CHUẨN LẬP TRÌNH UNITY 6 (CODING CONVENTIONS)](#8-quy-chuẩn-lập-trình-unity-6-coding-conventions)

---

## 1. TỔNG QUAN DỰ ÁN & GAME DESIGN CORE LOOP

**Haunted Mansion** là một tựa game indie kết hợp giữa **boardgame số hóa (lấy cảm hứng cốt lõi từ Betrayal at House on the Hill)**, **sinh tồn kinh dị 2D top-down**, và **cơ chế roguelite theo lượt**.

### 🔄 The Core Gameplay Loop
```
[GIAI ĐOẠN 1: THÁM HIỂM (EXPLORATION)]
Di chuyển tự do bên trong phòng (WASD)
              ↓
Bước qua cửa phòng mới (-1 Speed Point)
              ↓
Xoay & Ghép phòng hợp lệ (Snap 7.0m, phím R, Enter)
              ↓
Nhặt Trang Bị (Súng, Giáp) / Kích hoạt Phòng Sự Kiện
              ↓
[ĐỦ 2 PHÒNG SỰ KIỆN CÙNG LOẠI HOẶC ĐỦ 10 PHÒNG]
              ↓
[LƯU SETPOINT SNAPSHOT TẠI VỊ TRÍ HIỆN TẠI]
              ↓
[GIAI ĐOẠN 2: THẢM HỌA BÙNG PHÁT (HAUNT PHASE)]
Khóa Cung Điện (Mansion Lockdown: Bịt kín mọi cửa hở thành tường gạch)
Turn-Based: Lượt Player (Roll Speed Dice) ↔ Lượt Quái (Ghost/Maniac + 2 Minions)
              ↓
Chiến Đấu Xúc Xắc (Press [E]): Súng vs Might, Đẩy Lùi 2 Phòng, Stun Ngõ Cụt
Giải Đố / Bẫy: Thư viện (Sanity Clue), Hầm rượu (Thả đèn chùm đè Maniac)
              ↓
[KẾT THÚC]: CHIẾN THẮNG (Victory) hoặc TỬ TRẬN (Game Over)
              ↓
Hồi sinh tại Setpoint Snapshot (Respawn) hoặc Restart Game
```

---

## 2. CÁC QUYẾT ĐỊNH THIẾT KẾ ĐÃ CHỐT (LOCKED DESIGN DECISIONS)

### 2.1. Bản Đồ & Lưới Phòng (Map & Grid)
1. **Kích thước chuẩn của phòng:**  
   - Kích thước tổng: **14x14 tiles (14m x 14m)** trong Unity World Unit (1 unit = 1m = 1 tile).  
   - Sàn có thể đi lại (Playable floor): **12x12 tiles**.  
   - Tường bao quanh (Perimeter wall): Dày đúng **1 tile** (0.5m - 1m viền xung quanh).
2. **Khoảng cách bắt dính cửa (Door Snap Distance):**  
   - Từ tâm phòng đến ngưỡng cửa là đúng **7.0m** (`Vector3 targetPos = door.transform.position + (Vector3)(dir * 7.0f)`).  
   - Đã loại bỏ hoàn toàn giá trị hardcode `2.5f` cũ.
3. **Quy mô dinh thự:**  
   - Tổng cộng **10 phòng** (1 phòng Foyer/Sảnh xuất phát + 9 phòng bốc từ Room Deck: 3 Item, 3 Normal, 3 Event).
4. **Sửa lỗi hao Speed ở Sảnh Xuất Phát (Starting Safe Area Bug Fix):**  
   - Các zone `FoyerZone`, `EntranceHallZone`, `GrandHallZone` trong scene được định danh là **Vùng Sảnh An Toàn (`isSafeFoyerZone = true`)**.  
   - Khi người chơi đi qua lại giữa các phòng này, **tuyệt đối không bị trừ điểm Speed**.
5. **Xử lý Cửa Ngõ Cụt 2 Chiều (Dead-End Bidirectional Resolution):**  
   - Khi một cửa trổ ra đối diện với mảng tường liền của phòng bên cạnh (hoặc phòng bên cạnh không có cửa đối xứng), cửa đó lập tức được chuyển đổi thành **"Mảng tường gạch phẳng lì" (`DeadEndDoorHandler`)**.  
   - Tắt Trigger khám phá, kích hoạt Solid Blocker Collider (chặn va chạm), đổi visual thành tường gạch.  
   - Cơ chế kiểm tra 2 chiều: cả cửa của phòng mới đặt lẫn các cửa cũ xung quanh đều được quét và xử lý chuẩn xác.
6. **Phong Tỏa Dinh Thự (Mansion Lockdown):**  
   - Khi đặt xong phòng thứ 10, hệ thống tự động kích hoạt `MansionLockdown()`, niêm phong toàn bộ các cửa thám hiểm còn sót lại thành tường đặc. Không thể mở thêm phòng, không gian khép kín phục vụ Haunt.
7. **Trọng số Rút Bài (Deck Weighting):**  
   - Đảm bảo chắc chắn phòng súng/item và 2 phòng sự kiện xuất hiện sớm trong vòng **6 - 8 phòng đầu tiên**, giúp người chơi kịp trang bị và kích hoạt Haunt tự nhiên.

### 2.2. Di Chuyển & Cơ Chế Xúc Xắc (Macro/Micro Movement & Dice)
1. **Micro-Movement (Vi mô):** Di chuyển tự do bằng WASD bên trong phòng hiện tại.
2. **Macro-Movement (Vĩ mô):** Bước qua ngưỡng cửa sang phòng khác tiêu tốn **1 điểm Speed**. Khi hết Speed, người chơi chỉ được đi lại bên trong phòng hiện tại, không thể bước sang phòng khác cho đến lượt kế tiếp.
3. **Xúc Xắc Đặc Biệt D6 của Betrayal:**  
   - Mặt xúc xắc: `[0, 0, 1, 1, 1, 2]`.  
   - Giá trị kỳ vọng: $E = \frac{0 + 0 + 1 + 1 + 1 + 2}{6} = \frac{5}{6} \approx 0.833$.
4. **Tung Xúc Xắc Tốc Độ Lượt Đi (Speed Dice Roll):**  
   - Ở giai đoạn Haunt, mỗi đầu lượt, Player tung số xúc xắc tương ứng chỉ số Speed hiện tại.  
   - **Quy tắc sàn tối thiểu (Minimum Floor):** Kết quả luôn $\ge 1$ bước (không bao giờ bị 0 bước).
5. **Khóa Di Chuyển (Movement Lock):** Khóa chuyển động khi đang tung xúc xắc, đấu súng, xem bảng thông báo, hoặc preview phòng.

### 2.3. Chỉ Số & Hệ Thống Chiến Đấu (Stats & Combat)
1. **PlayerStats:** Might (Sức mạnh), Sanity (Tỉnh táo), Speed (Tốc độ). Mặc định **3 / 3 / 3**. Bất kỳ chỉ số nào chạm về 0 $\rightarrow$ **Game Over (Tử trận)**.
2. **MonsterStats:** Might, Soul Power (Cấp độ Linh Hồn), Speed, Health.
3. **Chiến Đấu Bằng Súng (`PlayerGunCombat`):**  
   - Đứng cùng phòng với Quái vật $\rightarrow$ Nhấn **'E'** để khai hỏa.  
   - Tiêu tốn 1 viên đạn, khóa di chuyển, mở trận đấu xúc xắc tay đôi (Duel).
4. **Quy Tắc Đấu Xúc Xắc (`DiceCombatSystem`):**  
   - Player tung xúc xắc (Might + Bonus từ súng).  
   - Quái vật tung xúc xắc (Monster Might).  
   - **Nếu Player Thắng:**  
     - Sát thương gây ra = **Base Damage (2) + Delta** (trong đó Delta = PlayerRoll - MonsterRoll).  
     - Nếu Quái còn sống, Quái bị **đẩy lùi 2 phòng** né phòng người chơi (`MansionGraph.PushMonsterBack`).  
     - Nếu phòng lùi đến là ngõ cụt (không còn lối thoát khác) $\rightarrow$ Quái bị **STUN (choáng) trong 1 lượt**!  
   - **Nếu Quái Thắng:**  
     - Player chịu sát thương = Delta.  
     - Nếu có trang bị Giáp (Armor), sát thương nhận vào được **giảm đi 1**.

### 2.4. Kịch Bản Haunt & Trí Tuệ Nhân Tạo (Scenarios & AI)
1. **Kích hoạt Haunt:** Tự động kích hoạt khi người chơi khám phá **2 phòng Event cùng một kịch bản** (Ghost hoặc Maniac). Lưu ngay snapshot vị trí, chỉ số, hành trang làm **Setpoint**.
2. **Kịch Bản 1: Bóng Ma Cổ Xưa (Ghost Scenario):**  
   - Ghost xuất hiện tại phòng **xa người chơi nhất** tính theo thuật toán BFS (`MansionGraph.GetFurthestRoom`).  
   - Xuất hiện đúng **2 Minions** tại các phòng Event.  
   - Minion di chuyển bằng 1 xúc xắc đặc biệt D6.  
   - **Hành vi Minion:**  
     - Nếu Player có $\le 1$ Item $\rightarrow$ Minion **đuổi theo Player** (trừ 1 chỉ số khi tiếp cận).  
     - Nếu Player có $> 1$ Item $\rightarrow$ Minion **bỏ chạy về phía Ghost** (hợp thể cộng +1 Soul Power cho Ghost).  
   - **Điều kiện thắng/thua:** Ghost thắng nếu Player chết hoặc Soul Power đạt **5**. Player thắng nếu tiêu diệt được Ghost (hết máu).
3. **Kịch Bản 2: Tên Đồ Tể Điên Loạn (Maniac Scenario):**  
   - Chỉ số Maniac: Might 4, Speed 2. **Miễn nhiễm hoàn toàn với súng đạn thường**!  
   - Player chiến thắng bằng cách **dụ Maniac vào Hầm Rượu (Wine Cellar)** và kích hoạt bẫy rơi đèn chùm (`WineCellarTrap`: Nhấn **'E'**, kiểm tra Might $\ge 2$ hoặc có súng để cắt/bắn đứt dây cáp).  
   - Đèn chùm đè bẹp Maniac $\rightarrow$ Chiến thắng ngay lập tức!
4. **Manh Mối Thư Viện (`LibraryClue`):**  
   - Tại phòng Library, nhấn **'E'** để thử thách Sanity. Roll Sanity $\ge 2$ $\rightarrow$ Nhận **+1 Sanity** và hé lộ manh mối chiến thuật của kịch bản.
5. **Hồi Sinh Tại Setpoint & Restart:**  
   - Khi Game Over, người chơi có nút **"Respawn at Setpoint"** để khôi phục lại snapshot lúc bắt đầu Haunt, hoặc chọn **"Restart"** để chơi lại từ đầu.

---

## 3. CẤU TRÚC THƯ MỤC & KIẾN TRÚC MÃ NGUỒN

Mã nguồn được tổ chức module hóa, phân tách trách nhiệm rõ ràng (Single Responsibility Principle) trong thư mục `Assets/_Game/Scripts/`:

```
Assets/_Game/Scripts/
│
├── Core/                        # Quản lý vòng lặp game, lượt đi, khởi tạo
│   ├── GameBootstrap.cs         # Tự động spawn singletons & components (zero-setup)
│   ├── GameManager.cs           # State machine: Exploration, Haunt, GameOver, Victory
│   └── TurnManager.cs           # Turn-based loop: Lượt Player, Lượt Monster
│
├── Dice/                        # Hệ thống xúc xắc boardgame
│   └── DiceSystem.cs            # Xúc xắc D6 [0,0,1,1,1,2], Expected Value 0.833, Speed Floor 1
│
├── Player/                      # Thực thể người chơi
│   ├── PlayerStats.cs           # Might, Sanity, Speed, Snapshot state, Game Over event
│   ├── PlayerRoomTracker.cs     # Theo dõi phòng, xử lý trừ speed, fix bug sảnh xuất phát
│   └── PlayerMovement.cs        # Điều khiển WASD, khóa di chuyển khi combat/roll
│
├── Map/                         # Hệ thống lưới phòng, cửa, đồ thị BFS
│   ├── RoomDefinition.cs        # Định nghĩa phòng, loại phòng (Item/Event/Normal), kịch bản
│   ├── RoomPiece.cs             # Quản lý prefab phòng 14x14m, xoay 90 độ, bounds
│   ├── RoomZone.cs              # Trigger zone của phòng, nhận diện Foyer an toàn
│   ├── DoorMarker.cs            # Đánh dấu hướng cửa (North, East, South, West)
│   ├── ExplorationDoor.cs       # Cửa thám hiểm, blocker, kết nối phòng
│   ├── DeadEndDoorHandler.cs    # Đóng kín ngõ cụt thành mảng tường gạch phẳng lì
│   ├── RoomPlacementManager.cs  # Ghép phòng snap 7m, deck weighting, mansion lockdown
│   ├── MansionGraph.cs          # Đồ thị phòng, BFS pathfinding, phòng xa nhất, đẩy lùi quái
│   └── RoomPlacementTest.cs     # Script test ghép phòng độc lập
│
├── Combat/                      # Hệ thống giao tranh
│   ├── DiceCombatSystem.cs      # Tay đôi xúc xắc: BaseDamage 2 + Delta, Đẩy lùi 2 phòng, Stun
│   └── PlayerGunCombat.cs       # Bắn súng bằng phím 'E', trừ đạn, kiểm tra miễn nhiễm Maniac
│
├── Enemy/                       # Quái vật & Kẻ địch
│   ├── MonsterStats.cs          # Chỉ số quái (Might, SoulPower, Speed, Stun, Health)
│   ├── MonsterController.cs     # AI Ghost & Maniac di chuyển theo BFS truy vết người chơi
│   └── MinionController.cs     # AI Minion: 1 D6, đuổi nếu item <= 1, chạy về Boss nếu item > 1
│
├── Items/                       # Đồ vật & Kho đồ
│   ├── ItemData.cs              # Model vật phẩm (Gun, Armor, Clue), đạn, chỉ số giáp
│   ├── InventoryManager.cs      # Quản lý kho đồ, số lượng items, snapshot/restore
│   └── ItemPickup.cs            # Nhặt đồ trong phòng bằng phím 'E'
│
├── Events/                      # Sự kiện môi trường
│   └── EventTrigger.cs          # Kích hoạt sự kiện phòng và báo cáo ScenarioManager
│
├── Scenario/                    # Kịch bản Haunt & Giải đố
│   ├── ScenarioManager.cs       # Đếm 2 phòng Event $\rightarrow$ Kích hoạt Haunt & lưu Setpoint
│   ├── HauntSpawnManager.cs     # Spawn Ghost tại phòng xa nhất + 2 Minions / Maniac
│   ├── WineCellarTrap.cs        # Bẫy đèn chùm 1 sprite (rơi 0.2s, nghiêng 45°, scale.y 0.6, tắt nến + bụi) đè bẹp Maniac
│   └── LibraryClue.cs           # Manh mối Thư Viện: Roll Sanity >= 2 nhận +1 Sanity
│
├── UI/                          # Giao diện người dùng
│   ├── UIManager.cs             # Điều phối HUD Canvas, DiceDuel Modal, banner, Game Over/Victory
│   ├── HUDCanvasView.cs         # Binding HUD_Canvas (Might/Sanity/Speed, 3 slot đồ, End Modals)
│   └── DiceDuelModalView.cs     # Popup kết quả đấu xúc xắc dùng Dice_Face_0/1/2
│
└── Tests/                       # Kiểm thử tự động (Quality Assurance)
    ├── HauntedMansionUnitTests.cs # Bộ 295 automated assertions bao quát domain, trap, UI & scene wiring
    └── HauntedMansionTestRunner.cs# CLI runner cho Unity batchmode
```

---

## 4. CHI TIẾT CÁC HỆ THỐNG ĐÃ CODE & SỬA LỖI

### 4.1. Sửa Lỗi Ngõ Cụt 2 Chiều (`DeadEndDoorHandler.cs` & `RoomPlacementManager.cs`)
- **Vấn đề cũ:** Khi đặt phòng mới giáp phòng cũ, cửa của phòng mới hoặc cửa cũ có thể nhìn vào bức tường kín của phòng đối diện nhưng vẫn để hở trigger khám phá.
- **Giải pháp:** Trong `RoomPlacementManager.ResolveDeadEndDoorsBidirectional()`:
  - Quét mọi cửa của phòng mới: Nếu hướng ra một phòng đã có nhưng phòng đó không có cửa đón tương ứng $\rightarrow$ Biến ngay thành tường đặc.
  - Quét ngược lại mọi cửa của các phòng lân cận: Nếu cửa cũ nhìn vào mảng tường của phòng mới $\rightarrow$ Biến ngay thành tường đặc.
  - Tắt trigger khám phá, bật `BoxCollider2D` chặn vật lý, thêm visual tường gạch sẫm màu.

### 4.2. Khắc Phục Lỗi Sảnh Xuất Phát (`PlayerRoomTracker.cs` & `RoomZone.cs`)
- **Vấn đề cũ:** Bước giữa `FoyerZone`, `EntranceHallZone`, và `GrandHallZone` bị mất 1 điểm Speed cho mỗi lần chuyển vùng.
- **Giải pháp:** `RoomZone.IsSafeFoyerZone` tự động nhận diện từ khóa `"foyer"`, `"entrance"`, `"grand hall"` hoặc cờ Inspector. `PlayerRoomTracker.OnTriggerStay2D` kiểm tra: nếu cả phòng cũ và phòng mới đều thuộc safe foyer zone thì **hoàn toàn không trừ Speed**.

### 4.3. Sửa Khoảng Cách Snap Cửa Chuẩn 7.0m (`RoomPlacementManager.cs`)
- **Vấn đề cũ:** Code cũ sử dụng `dir * 2.5f`, không khớp với phòng kích thước 14x14m.
- **Giải pháp:** Tâm phòng 14m cách ngưỡng cửa đúng 7m. Công thức chuẩn:
  $$\text{targetRoomCenter} = \text{door.position} + (\text{directionVector} \times 7.0\text{f})$$

### 4.4. Cơ Chế Phong Tỏa Dinh Thự (`MansionLockdown`)
- Đặt biến đếm `placedRoomsCount` (Sảnh = 1). Khi đặt đến phòng thứ 10 (`placedRoomsCount >= 10`):
  - Kích hoạt sự kiện `TriggerMansionLockdown()`.
  - Toàn bộ các `ExplorationDoor` còn hở trên toàn bộ dinh thự tự động chuyển thành mảng tường gạch kiên cố.
  - Người chơi tập trung 100% vào giải đố và tiêu diệt trùm.

### 4.5. Cơ Chế Xúc Xắc Độc Quyền & Chiến Đấu Đẩy Lùi
- `DiceSystem`: Mảng xúc xắc `[0, 0, 1, 1, 1, 2]`. Hàm `RollSpeedDice` dùng `Mathf.Max(1, roll)` đảm bảo tối thiểu 1 bước.
- `DiceCombatSystem`: Sát thương thắng = `2 + (PlayerRoll - MonsterRoll)`. Quái lùi 2 phòng bằng thuật toán tìm đường trên đồ thị, né phòng người chơi. Nếu phòng lùi đến là ngõ cụt (bậc liên thông $\le 1$), quái nhận hiệu ứng `Stun(1)` (mất lượt tiếp theo).
- Giáp giảm 1 sát thương khi thua xúc xắc.

### 4.6. Cơ Chế Bẫy Hầm Rượu & Manh Mối Thư Viện
- `WineCellarTrap`: Khi Maniac bị dụ vào Hầm Rượu, người chơi nhấn 'E'. Điều kiện: Might $\ge 2$ hoặc có súng trong kho $\rightarrow$ Rơi đèn chùm gây 999 sát thương, Maniac tử trận ngay lập tức!
- `LibraryClue`: Nhấn 'E' trong thư viện $\rightarrow$ Roll Sanity. Đạt $\ge 2$ $\rightarrow$ Thưởng +1 Sanity và hiện banner thông tin kịch bản.

### 4.7. Auto-Bootstrap Tự Động (`GameBootstrap.cs`)
- Sử dụng thuộc tính `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]`.
- Khi bất kỳ ai ấn Play trong Editor, script tự động kiểm tra và khởi tạo toàn bộ: `GameManager`, `TurnManager`, `MansionGraph`, `ScenarioManager`, `HauntSpawnManager`, `DiceCombatSystem`, `InventoryManager`, `UIManager`, đồng thời gắn `PlayerStats` và `PlayerGunCombat` vào Player nếu chưa có.
- Người làm mỹ thuật hay level design chỉ cần bấm Play là game chạy mượt mà ngay lập tức!

---

## 5. HƯỚNG DẪN SETUP SCENE & COMPONENT CHECKLIST

Mở Scene chính tại: `Assets/_Game/Scenes/Game.unity`.

### Checklist GameObjects trong Hierarchy:
| Tên GameObject | Components Bắt Buộc | Mô Tả & Lưu Ý |
|---|---|---|
| **Player** | `Transform`, `SpriteRenderer`, `CircleCollider2D`, `Rigidbody2D` (Dynamic, freeze rotation), `PlayerMovement`, `PlayerRoomTracker`, `PlayerStats`, `PlayerGunCombat` | Tâm nhân vật phải có Collider trigger nhận diện phòng. `GameBootstrap` sẽ tự gắn thêm `PlayerStats` & `PlayerGunCombat` nếu thiếu. |
| **RoomPlacementManager** | `RoomPlacementManager` | Gắn danh sách 9 phòng vào `roomDeck`. Snap distance = 7.0. |
| **FoyerZone / EntranceHallZone / GrandHallZone** | `BoxCollider2D` (IsTrigger = true), `RoomZone` | Đặt tên chứa chữ "Foyer", "Entrance" hoặc tick `isSafeFoyerZone = true`. |
| **[System_Managers]** | `GameManager`, `TurnManager`, `MansionGraph`, `ScenarioManager`, `HauntSpawnManager`, `DiceCombatSystem`, `InventoryManager`, `UIManager` | **Tùy chọn:** Nếu bạn không tạo, `GameBootstrap` sẽ tự động tạo ngay khi nhấn Play! |

### Checklist Cấu Hình Room Prefabs (14x14m):
Mỗi Prefab phòng trong `Assets/_Game/Prefabs/Rooms/`:
1. Gốc đối tượng có script `RoomPiece`.
2. Có con `RoomZone` mang `BoxCollider2D` trigger bao trùm 12x12m sàn chơi.
3. Có `PlacementBounds` mang `BoxCollider2D` kích thước 14x14m để kiểm tra va chạm chồng phòng.
4. Mỗi cửa có `DoorMarker` định hướng (North, East, South, West) và `hasDoor = true`.

---

## 6. HƯỚNG DẪN CHẠY AUTOMATED UNIT TESTS

Hệ thống đi kèm **295 automated assertions (Unit & Integration Tests)** chứng minh tính đúng đắn của logic game, prefabs và scene wiring mà không cần bật game thủ công.

### Cách 1: Chạy trực tiếp trong Unity Editor
1. Mở Unity Editor với project `HauntedMansion`.
2. Trong hierarchy, tạo 1 GameObject mới đặt tên `TestHost`.
3. Gắn component `HauntedMansionUnitTests` (nằm ở `Assets/_Game/Scripts/Tests/`).
4. Click chuột phải vào component $\rightarrow$ Chọn **"Run All Unit Tests"** (hoặc tick `Run Tests On Start` rồi ấn Play).
5. Mở Console: Bạn sẽ thấy dòng chữ xanh:  
   `<color=green>ALL TESTS PASSED! Total: 295/295</color>`.

### Cách 2: Chạy kiểm thử tự động từ Command Line (CLI / CI-CD)
Chạy lệnh PowerShell sau tại thư mục gốc của project:
```powershell
Start-Process -FilePath "D:\Study\Sofware\Unity\6000.5.9f1\Editor\Unity.exe" `
  -ArgumentList '-projectPath "d:\Study\Sofware\Unity_HUb\HauntedMansion" -batchmode -executeMethod HauntedMansion.Tests.HauntedMansionTestRunner.Run -quit -logFile "test_run.log"' -Wait
```
Mở file `test_run.log` để kiểm tra kết quả `ALL TESTS PASSED! Total: 295/295`.

---

## 7. KẾ HOẠCH PHÂN CÔNG 4 THÀNH VIÊN (A, B, C, D) — ROADMAP 4 TUẦN

> 📌 **Tài liệu chi tiết theo từng người:** Xem bản phân việc chi tiết từng file và checklist tại: [KE_HOACH_PHAN_CONG_THEO_THANH_VIEN.md](KE_HOACH_PHAN_CONG_THEO_THANH_VIEN.md)  
> 📌 **Tài liệu theo ngày (Day-by-Day):** Xem lịch trình 20 ngày chi tiết tại: [KE_HOACH_CHI_TIET_4_TUAN.md](KE_HOACH_CHI_TIET_4_TUAN.md)

Dưới vai trò Technical Producer, đây là bản phân công nhiệm vụ (Sprint Plan) rõ ràng, độc lập, không dẫm chân lên code của nhau cho team 4 người:

```
┌────────────────────────────────────────────────────────────────────────┐
│                        TEAM MEMBER MATRIX                              │
├────────────────────┬───────────────────────────────────────────────────┤
│ THÀNH VIÊN A       │ Gameplay Programmer (Core, Combat, Dice, Player)  │
│ THÀNH VIÊN B       │ Level Designer & Technical Artist (Map, Tilemap)  │
│ THÀNH VIÊN C       │ AI & Systems Programmer (Enemy AI, Scenarios)     │
│ THÀNH VIÊN D       │ UI/UX, Audio & Polish Producer (HUD, SFX, Polish) │
└────────────────────┴───────────────────────────────────────────────────┘
```

---

### 👤 THÀNH VIÊN A: Gameplay Programmer (Core & Combat)
> **Phạm vi quản lý:** `Assets/_Game/Scripts/Core/`, `Combat/`, `Player/`, `Dice/`, `Items/`

- **Tuần 1: Cân Bằng Chiến Đấu & Hiệu Ứng Súng:**
  - Kết nối animation bắn súng của Player khi nhấn 'E'.
  - Thêm hiệu ứng âm thanh khai hỏa (AudioSource trigger) và tia lửa nòng súng (Muzzle Flash particle).
  - Tích hợp thêm vũ khí cận chiến: Dao săn (Dagger: Might +1 die, không tốn đạn nhưng không đẩy lùi quái).
- **Tuần 2: Nâng Cấp Hệ Thống Hành Trang (Inventory UX):**
  - Hỗ trợ phím số 1, 2, 3 để chọn trang bị cầm tay.
  - Thêm cơ chế rơi trang bị (Drop Item) để chủ động giảm số lượng đồ nếu cần điều hướng Minion.
  - Viết Unit Tests cho các loại vũ khí mới.
- **Tuần 3: Tinh Chỉnh Xúc Xắc 3D / Hiệu Ứng Nảy:**
  - Bổ sung sự kiện `OnDiceRolling` để truyền mảng xúc xắc qua Thành viên D hiển thị UI.
  - Thêm cơ chế "Re-roll" tiêu hao 1 điểm Sanity nếu người chơi muốn đổ lại xúc xắc sinh mệnh.
- **Tuần 4: Bug Fixing, Profiling & Polish:**
  - Tối ưu GC Alloc trong vòng lặp Update và FixedUpdate của Player.
  - Đảm bảo cơ chế Setpoint Restore khôi phục mượt mà không bị giật camera.

---

### 👤 THÀNH VIÊN B: Level Designer & Technical Artist (Map & Grid)
> **Phạm vi quản lý:** `Assets/_Game/Prefabs/Rooms/`, `Tiles/`, `Art/`, `Map/`

- **Tuần 1: Thiết Kế Bộ Prefab 9 Phòng Mới Chuẩn 14x14m:**
  - Dựa trên quy chuẩn: Sàn 12x12, viền tường 1 tile, ngưỡng cửa cách tâm 7m.
  - Tạo 3 phòng Item: `Room_Armory` (Kho vũ khí có súng), `Room_WineCellar` (Hầm rượu có đèn chùm), `Room_Vault`.
  - Tạo 3 phòng Event: `Room_Attic` (Gác mái), `Room_Crypt` (Hầm mộ), `Room_Chapel` (Nhà nguyện).
  - Tạo 3 phòng Normal: `Room_Library` (Thư viện có sách cổ), `Room_Kitchen`, `Room_Study`.
- **Tuần 2: Trang Trí Môi Trường & Đồ Đạc (Props & Colliders):**
  - Rải bàn ghế, thảm, tủ sách, thùng rượu, mạng nhện vào các phòng nhưng đảm bảo lối đi thông thoáng.
  - Gắn component `ItemPickup` vào kệ súng trong Armory và tủ đồ trong Vault.
  - Gắn component `WineCellarTrap` vào móc treo đèn chùm trong Hầm Rượu.
  - Gắn component `LibraryClue` vào kệ sách cổ trong Thư Viện.
- **Tuần 3: Tinh Chỉnh Cửa & Tường Gạch Dead-End:**
  - Vẽ sprite riêng cho "Mảng tường gạch phẳng lì" (`brickWallSprite`) để thay thế sprite tạm màu nâu gạch.
  - Vẽ animation mở cửa khi kết nối phòng thành công.
- **Tuần 4: Kiểm Thử Ánh Sáng 2D URP & Polish Level:**
  - Bổ sung 2D Light (Point Light ngọn đuốc, ánh trăng chiếu qua cửa sổ).
  - Đảm bảo không có góc kẹt (nav mesh / collision check) cho nhân vật và quái vật.

---

### 👤 THÀNH VIÊN C: AI & Systems Programmer (Quái Vật & Kịch Bản)
> **Phạm vi quản lý:** `Assets/_Game/Scripts/Enemy/`, `Scenario/`, `Events/`

- **Tuần 1: Hoàn Thiện Hành Vi Bóng Ma & Minions (Ghost AI):**
  - Tạo Prefab cho Ghost và Minion (có Sprite, Animation bay lơ lửng, Collider trigger).
  - Kiểm tra thuật toán Minion: Đảm bảo khi Player nhặt $> 1$ item, Minion quay đầu chạy về phía Ghost ngay lập tức.
  - Thêm hiệu ứng mờ ảo (Alpha fade) khi Ghost di chuyển xuyên tường nếu người chơi không chú ý.
- **Tuần 2: Hoàn Thiện Tên Đồ Tể Maniac & Bẫy Đèn Chùm:**
  - Tạo Prefab cho Maniac (dáng đi nặng nề, to lớn, cầm rìu).
  - Tinh chỉnh AI Maniac: Luôn tìm đường ngắn nhất truy đuổi người chơi, tốc độ 2 phòng/lượt.
  - Hoàn thiện animation đèn chùm rơi tự do đè bẹp Maniac khi kích hoạt `WineCellarTrap`.
- **Tuần 3: Xây Dựng Kịch Bản Thứ 3 (Mở Rộng):**
  - Kịch bản "Xà Nữ Độc Xà" (Medusa / Serpent Queen): Miễn nhiễm sát thương vật lý, người chơi phải tìm gương soi trong phòng Phòng Tranh để phản đòn.
  - Tích hợp thêm vào `ScenarioManager`.
- **Tuần 4: AI Polish & Cân Bằng Độ Khó:**
  - Điều chỉnh xác suất và tốc độ của Minions sao cho tạo được áp lực sinh tồn nghẹt thở.
  - Kiểm tra các trường hợp quái bị kẹt trong phòng không có lối ra.

---

### 👤 THÀNH VIÊN D: UI/UX, Audio & Polish Producer
> **Phạm vi quản lý:** `Assets/_Game/Scripts/UI/`, `UI/`, `Audio/`, Game Polish

- **Tuần 1: Thiết Kế Bộ Canvas UI UGUI Hoàn Chỉnh:**
  - Thiết kế HUD phong cách Gothic kinh dị (thanh máu, chỉ số Might/Sanity/Speed với biểu tượng Trái Tim, Não Bộ, Đôi Giày).
  - Thiết kế bảng kho đồ hiển thị icon súng và số lượng đạn trực quan.
  - Kết nối các TMP_Text có sẵn trong `UIManager` với Canvas UI mới.
- **Tuần 2: Thiết Kế Modal Đấu Xúc Xắc & Thông Báo Banner:**
  - Làm cửa sổ popup khi đấu tay đôi: hiển thị hình ảnh 2 viên xúc xắc lắc lư, hiện kết quả Roll Player vs Monster.
  - Làm banner kinh dị chuyển động giật gân khi Haunt bùng phát: *"HAUNT TRIGGERED: GHOST HAS AWAKENED!"*.
- **Tuần 3: Hệ Thống Âm Thanh (Audio Implementation):**
  - BGM Ambient: Tiếng gió hú, tiếng sấm sét, tiếng đàn piano rùng rợn.
  - SFX: Tiếng bước chân trên sàn gỗ, tiếng kẹt cửa mở phòng, tiếng xúc xắc va chạm, tiếng súng nổ vang, tiếng quái gầm rú, tiếng đèn chùm rơi nát vụn.
- **Tuần 4: Màn Hình Thắng / Thua & Game Feel:**
  - Hoàn thiện màn hình Game Over rỉ máu với 2 nút: "Hồi Sinh Tại Điểm Nhớ (Setpoint)" và "Chơi Lại Từ Đầu".
  - Thêm hiệu ứng rung camera (Camera Shake) khi bắn súng hoặc khi đèn chùm rơi.

---

## 8. QUY CHUẨN LẬP TRÌNH UNITY 6 (CODING CONVENTIONS)

Để code của 4 thành viên đồng nhất và không phát sinh lỗi deprecated của Unity 6:

1. **API Tìm Kiếm Đối Tượng (Unity 6 Deprecation Rule):**
   - ❌ **CẤM DÙNG:** `FindFirstObjectByType<T>()` (bị cảnh báo CS0618 do phụ thuộc thứ tự instance ID).
   - ❌ **CẤM DÙNG:** `FindObjectsByType<T>(FindObjectsSortMode.None)`.
   - ✅ **BẮT BUỘC DÙNG:** `FindAnyObjectByType<T>()` cho tìm 1 đối tượng.
   - ✅ **BẮT BUỘC DÙNG:** `FindObjectsByType<T>()` không truyền sort mode cho tìm danh sách.
2. **Khai Báo Biến & Thuộc Tính:**
   - Field private cần serialize lên Inspector: `[SerializeField] private int speedPoints;`
   - Field public getter: `public int SpeedPoints => speedPoints;`
   - Tránh dùng biến static tự do ngoại trừ Pattern Singleton hoặc Pure Utility methods.
3. **Quản Lý Bộ Nhớ & Garbage Collection (GC):**
   - Không gọi `GetComponent<T>()` liên tục trong `Update()` hoặc `FixedUpdate()`. Cache toàn bộ tại `Awake()`.
   - Sử dụng `OverlapPointNonAlloc` hoặc `OverlapCircleNonAlloc` nếu kiểm tra va chạm tần suất cao.
4. **Git Workflow:**
   - Mỗi thành viên làm việc trên branch riêng: `feature/member-a-combat`, `feature/member-b-rooms`, `feature/member-c-ai`, `feature/member-d-ui`.
   - Trước khi tạo Pull Request, bắt buộc chạy lại `HauntedMansionUnitTests` đảm bảo không làm gãy bất kỳ assertion nào trong số 295 tests!

---
> *Tài liệu này được biên soạn bởi Lead Game Designer & Technical Producer cho dự án Haunted Mansion.*  
> *Chúc toàn team hoàn thành xuất sắc bản Build Alpha trong 4 tuần tới!*
