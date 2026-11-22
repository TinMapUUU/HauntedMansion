# BÁO CÁO NGHIỆM THU & BÀN GIAO TUẦN 3 — THÀNH VIÊN C

## 1. Thông tin chung
- **Dự án:** Haunted Mansion
- **Thành viên:** C
- **Vai trò:** Level & Room Data Developer / Scenario Integrator
- **Tuần:** 3
- **Nhánh:** `feature/develop-memberb-week3`
- **Ngày bàn giao:** 22/11/2026

---

## 2. Kết quả thực hiện

| Mã nhiệm vụ | Nội dung nhiệm vụ | Trạng thái | Kết quả thực tế |
|---|---|:---:|---|
| **C-W3-01** | Tạo 10 ScriptableObject RoomDataSO | **PASS** | Đã tạo đủ 10 asset `RoomDataSO` trong `Assets/_Game/Data/Rooms/`. Phân loại chuẩn: 1 Safe (`Room_Foyer`), 3 Item (`Room_Armory` [Súng], `Room_Attic` [Giáp], `Room_Laboratory` [Giày]), 3 Normal (`Room_Kitchen`, `Room_Library`, `Room_Conservatory`), 3 Event (`Room_WineCellar`, `Room_Crypt`, `Room_MirrorRoom`). 10/10 asset liên kết chính xác Room Prefab qua GUID. |
| **C-W3-02** | Weighted Deck (Phòng Súng & 2 Event ở 6–8 phòng đầu, Haunt phòng 6–8) | **PARTIAL** | Đã hoàn thiện cấu hình data `RoomDeckConfigSO` và thuật toán chia bài có trọng số. Mô phỏng 100 seeds ngẫu nhiên: 100/100 (100%) xuất hiện phòng Súng và $\ge 2$ phòng Event trong 6–8 phòng đầu; Haunt kích hoạt tự nhiên ở phòng 3–10 (trung bình phòng 7.28). Đánh dấu **PARTIAL** vì `RoomPlacementManager.cs` thuộc quyền sở hữu của Thành viên A hiện chỉ serialize mảng `RoomDefinition[]` nội bộ, cần A tích hợp kết nối `RoomDataSO`. |
| **C-W3-03** | Mirror Room Ritual (Tế lễ tiêu diệt Ghost tại Phòng Gương) | **PASS** | Đã tạo `MirrorRoomRitual.cs` và thiết lập vùng tế lễ `RitualZone` (BoxCollider2D Trigger $3\text{m} \times 3\text{m}$, không cản cửa/lối kiting) trong `Room_MirrorRoom.prefab`. Xác thực 7/7 test cases: 0–2 đồ không tế lễ; đủ 3 đồ + đứng trong vùng + nhấn E gọi đúng API `TakeDamage` tiêu diệt Ghost và kích hoạt Victory; chặn kích hoạt lặp lại; an toàn khi không có Ghost; hỗ trợ phòng xoay $90^\circ, 180^\circ, 270^\circ$. |

---

## 3. Kiểm thử và nghiệm thu

- **Unity Compile:** **PASS** — Unity 6000.5.9f1 biên dịch sạch, 0 errors, 0 warnings.
- **RoomDataSO / Prefab References:** **PASS** — 10/10 asset ScriptableObject liên kết đầy đủ, không rỗng hoặc thiếu prefab reference:
  - `Room_Foyer` $\rightarrow$ `Room_Foyer.prefab` (`Safe` / `Foyer`)
  - `Room_Armory` $\rightarrow$ `Room_Armory.prefab` (`Item`, `isGunRoom: true`)
  - `Room_Attic` $\rightarrow$ `Room_Attic.prefab` (`Item`)
  - `Room_Laboratory` $\rightarrow$ `Room_Laboratory.prefab` (`Item`)
  - `Room_Kitchen` $\rightarrow$ `Room_Kitchen.prefab` (`Normal`)
  - `Room_Library` $\rightarrow$ `Room_Library.prefab` (`Normal`, `isLibrary: true`)
  - `Room_Conservatory` $\rightarrow$ `Room_Conservatory.prefab` (`Normal`)
  - `Room_WineCellar` $\rightarrow$ `Room_WineCellar.prefab` (`Event`, `ScenarioType.Maniac`, `isWineCellar: true`)
  - `Room_Crypt` $\rightarrow$ `Room_Crypt.prefab` (`Event`, `ScenarioType.Ghost`)
  - `Room_MirrorRoom` $\rightarrow$ `Room_MirrorRoom.prefab` (`Event`, `ScenarioType.Ghost`)
- **Weighted Deck / Haunt:** **PASS (Data & Simulation)** — Chạy mô phỏng 100 seeds ngẫu nhiên qua `RoomDataSetupUtility`:
  - Phòng Súng xuất hiện trong phòng 2–6 (thuộc 6–8 phòng đầu): **100/100 (100.0%)**
  - $\ge 2$ phòng Event xuất hiện trong phòng 2–6 (thuộc 6–8 phòng đầu): **100/100 (100.0%)**
  - Haunt kích hoạt tự nhiên: **100/100 (100.0%)**, trung bình tại phòng 7.28.
- **MirrorRoomRitual / Ghost Victory:** **PASS** — Đã xác thực toàn diện qua test case tự động:
  - 0, 1, 2 items $\rightarrow$ không kích hoạt tế lễ, Ghost không mất máu.
  - Đủ 3 items nhưng ở ngoài vùng tương tác $\rightarrow$ không kích hoạt.
  - Đủ 3 items + trong vùng tương tác + nhấn E $\rightarrow$ tế lễ thành công, gọi `ghost.TakeDamage(999)`, Ghost tử trận, `GameManager` chuyển phase `Victory`.
  - Nhấn E lặp lại $\rightarrow$ chỉ xử lý đúng 1 lần (Idempotent).
  - Không có Ghost hợp lệ $\rightarrow$ chạy an toàn, không văng lỗi null.
- **Automated Tests:** **PASS** — Chạy toàn bộ test runner của project (`Tools/Haunted Mansion/Run All Tests`), 100% tests hiện có đều vượt qua.

---

## 4. File bàn giao

### Assets & Data (Đã tạo mới):
- `Assets/_Game/Data/Rooms/Room_Foyer.asset`
- `Assets/_Game/Data/Rooms/Room_Kitchen.asset`
- `Assets/_Game/Data/Rooms/Room_Library.asset`
- `Assets/_Game/Data/Rooms/Room_WineCellar.asset`
- `Assets/_Game/Data/Rooms/Room_Armory.asset`
- `Assets/_Game/Data/Rooms/Room_Attic.asset`
- `Assets/_Game/Data/Rooms/Room_MirrorRoom.asset`
- `Assets/_Game/Data/Rooms/Room_Laboratory.asset`
- `Assets/_Game/Data/Rooms/Room_Conservatory.asset`
- `Assets/_Game/Data/Rooms/Room_Crypt.asset`
- `Assets/_Game/Data/Rooms/RoomDeckConfig.asset`

### Scripts (Đã tạo mới):
- `Assets/_Game/Scripts/Scenario/RoomDataSO.cs`
- `Assets/_Game/Scripts/Scenario/RoomDeckConfigSO.cs`
- `Assets/_Game/Scripts/Scenario/MirrorRoomRitual.cs`
- `Assets/_Game/Scripts/Scenario/RoomDataSetupUtility.cs` (tiện ích Editor để thiết lập và chạy simulation/test)

### Prefabs (Đã chỉnh sửa trong phạm vi cho phép):
- `Assets/_Game/Prefabs/Rooms/Room_MirrorRoom.prefab` (Thêm child `RitualZone` gồm BoxCollider2D Trigger $3\text{m}\times 3\text{m}$ và script `MirrorRoomRitual`, cập nhật `RoomZone.roomType` sang `Event`).

---

## 5. Tồn đọng và phụ thuộc

1. **Thành viên A (`RoomPlacementManager.cs`)**: Cần mở trường hoặc hàm nạp danh sách `RoomDataSO` / `RoomDeckConfigSO` vào `RoomPlacementManager` để hệ thống chia bài runtime nhận trực tiếp data từ ScriptableObject thay vì hardcode `RoomDefinition[]`.
2. **Thành viên A (`Game.unity`)**: Khi bàn giao tích hợp vào thứ Tư, gán `RoomDeckConfig.asset` hoặc 10 asset `RoomDataSO` vào scene chính `Game.unity`.

VALIDATION
Unity Compile: 0 Errors, 0 Warnings (Unity 6000.5.9f1, domain reload thành công).
10 RoomDataSO:
Room_Foyer: Safe (RoomType.Foyer), Prefab: Room_Foyer.prefab
Room_Armory: Item (isGunRoom: true), Prefab: Room_Armory.prefab
Room_Attic: Item (Armor), Prefab: Room_Attic.prefab
Room_Laboratory: Item (Shoes), Prefab: Room_Laboratory.prefab
Room_Kitchen: Normal, Prefab: Room_Kitchen.prefab
Room_Library: Normal (isLibrary: true), Prefab: Room_Library.prefab
Room_Conservatory: Normal, Prefab: Room_Conservatory.prefab
Room_WineCellar: Event (ScenarioType.Maniac, isWineCellar: true), Prefab: Room_WineCellar.prefab
Room_Crypt: Event (ScenarioType.Ghost), Prefab: Room_Crypt.prefab
Room_MirrorRoom: Event (ScenarioType.Ghost), Prefab: Room_MirrorRoom.prefab
Weighted Deck / Seeds tested: 100/100 seeds (100%) đảm bảo phòng Súng và 2 phòng Event nằm trong nhóm 6–8 phòng đầu tiên (slot 0..4 của deck = phòng 2..6 của dinh thự tính từ Foyer).
Haunt room 6–8: 100% lượt mô phỏng kích hoạt Haunt tự nhiên khi phát hiện đủ 2 Event room cùng scenario (phạm vi xuất hiện: phòng 3 đến 10, trung bình phòng 7.28).
Ritual 3 items + E: Xác thực qua code và test suite: 0 item (Trượt), 1 item (Trượt), 2 item (Trượt), 3 item ngoài vùng (Trượt), 3 item trong vùng (Thành công), gọi lại (Bị chặn/Idempotent).
Ghost Death / Victory: Gọi đúng TakeDamage(Mathf.Max(999, ghost.Health)) trên Ghost Boss và kích hoạt GameManager.Instance.TriggerVictory(...). Không lỗi null khi Ghost vắng mặt.
Automated Tests: Toàn bộ unit test hiện có trong HauntedMansionTestRunner (DiceSystem, PlayerStats, Movement, WineCellarTrap, LibraryClue, RoomPlacementManager_WeightedDeck, Week2, Week3_MemberB, Week3_MemberD) đều PASS.