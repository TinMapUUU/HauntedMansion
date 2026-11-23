# BÁO CÁO NGHIỆM THU DỰ ÁN HAUNTED MANSION
## GIAI ĐOẠN: TUẦN 3 — KỊCH BẢN GHOST & MINIONS, ĐẨY LÙI 2 PHÒNG, TẾ LỄ PHÒNG GƯƠNG
**Phụ trách:** Thành viên B (Combat System & Enemy AI)  
**Ngày báo cáo:** 15/11/2026  
**Môi trường:** Unity 6 (6000.5.9f1) / C# / URP 2D  

---

## I. THÔNG TIN CHUNG

| Mục | Chi tiết |
| :--- | :--- |
| **Dự án** | Haunted Mansion (Board Game Phối Hợp Sinh Tồn 2D Retro) |
| **Giai đoạn** | Tuần 3: Kịch bản Boss Ghost, Quái con Minions, Chiến đấu bằng Sanity |
| **Vai trò** | **Thành viên B (Combat)** |
| **Trạng thái nghiệm thu** | **ĐẠT (100% TIÊU CHÍ NGHIỆM THU)** |
| **Kết quả Unit Tests** | **359 / 359 Tests PASSED ở Editor Mode (343 / 343 ở Play Mode)** |
| **Tài liệu tham chiếu** | `KE_HOACH_CHI_TIET_4_TUAN.md`, `AGENTS.md` |

---

## II. BẢNG TỔNG HỢP KẾT QUẢ NGHIỆM THU THEO KẾ HOẠCH

> [!NOTE]
> Tất cả các hạng mục dưới đây được đối chiếu trực tiếp từ bảng phân công nhiệm vụ tuần 3 trong tài liệu kế hoạch đồ án.

| STT | Nhiệm vụ kế hoạch | File phụ trách | Output nghiệm thu yêu cầu | Kết quả thực tế | Đánh giá |
| :---: | :--- | :--- | :--- | :--- | :---: |
| **1** | **Ghost Stats & Thanh Soul Power**<br>• Lập trình Ghost: Might 2, Sanity/Soul Power 2 (tối đa 5), Speed 3.<br>• Thanh năng lượng Soul Power trên HUD (1 đến 5 vạch). | [GhostController.cs](file:///d:/Lap%20trinh%20game/final/HauntedMansion/Assets/_Game/Scripts/Enemy/GhostController.cs)<br>[MonsterStats.cs](file:///d:/Lap%20trinh%20game/final/HauntedMansion/Assets/_Game/Scripts/Enemy/MonsterStats.cs)<br>[HUDCanvasView.cs](file:///d:/Lap%20trinh%20game/final/HauntedMansion/Assets/_Game/Scripts/UI/HUDCanvasView.cs) | Ghost có thanh Soul Power riêng, xuất hiện trên góc màn hình HUD. | Khởi tạo chuẩn xác Might=2, Speed=3, SoulPower=2/5. HUD hiển thị text và 5 pips xanh sáng/tối theo thời gian thực. Đạt 5 vạch báo tử trận. | **ĐẠT** |
| **2** | **AI Minion Thông Minh (Săn Player $\leftrightarrow$ Tế Lễ Ghost)**<br>• Gieo 1 xúc xắc di chuyển.<br>• Player $\le 1$ item: Minion đuổi theo Player, chạm trừ 1 stat ngẫu nhiên.<br>• Player $> 1$ item: quay đầu về Ghost, chạm Ghost thì Minion biến mất và Ghost +1 Soul Power! | [MinionController.cs](file:///d:/Lap%20trinh%20game/final/HauntedMansion/Assets/_Game/Scripts/Enemy/MinionController.cs) | Minion đổi AI mượt mà ngay khoảnh khắc người chơi nhặt món đồ thứ 2. | Dùng `DiceSystem.RollSingleDie()`. Đổi hướng ngay lập tức khi Player nhặt item thứ 2. Trừ 1 stat ngẫu nhiên khi chạm Player. Chạm Ghost tự biến mất và tăng +1 Soul Power cho Ghost. | **ĐẠT** |
| **3** | **Đấu Sanity Với Ghost & Đạn Muối**<br>• Player đấu Ghost bằng Sanity gieo xúc xắc.<br>• Thắng: Đẩy lùi Ghost 2 phòng.<br>• Có Súng: Bắn đạn muối xua đuổi làm Ghost mất máu trực tiếp! | [DiceCombatSystem.cs](file:///d:/Lap%20trinh%20game/final/HauntedMansion/Assets/_Game/Scripts/Combat/DiceCombatSystem.cs) | Đấu Sanity với Ghost thành công đẩy lùi Ghost ra xa, tạo không gian an toàn. | Lấy `player.Sanity` làm số xúc xắc cơ bản. Thắng không súng: Ghost lùi 2 phòng không mất máu. Thắng có súng: trừ `2 + delta` máu trực tiếp. Dồn góc cụt: gán Choáng (Stun). | **ĐẠT** |
| **4** | **Cân Bằng Số Lượng Minion (Hard Cap)**<br>• Áp dụng Hard Cap tối đa 2 Minions cùng lúc trên toàn map, không sinh thêm nếu đã đủ 2 con. | [HauntSpawnManager.cs](file:///d:/Lap%20trinh%20game/final/HauntedMansion/Assets/_Game/Scripts/Scenario/HauntSpawnManager.cs) | Không bị tình trạng spam quái tràn ngập bản đồ làm game bế tắc. | `MaxActiveMinions = 2`. Check dynamically trước khi spawn. Tự dọn sạch reference object đã hủy. Khi chết 1 con cho phép spawn bù đúng 1 con. | **ĐẠT** |

---

## III. CHI TIẾT KIẾN TRÚC & GIẢI PHÁP TRIỂN KHAI

### 1. Hệ thống Ghost & Thanh Soul Power
- **Thông số cơ bản:**
  - $\text{Might} = 2$ (Dùng gieo xúc xắc phòng thủ khi giao tranh).
  - $\text{Speed} = 3$ (Số bước tối đa lướt qua đồ thị phòng).
  - $\text{Soul Power} = 2$ (Khởi điểm khi nổ Haunt). Giới hạn trần $\text{Max} = 5$.
- **Cơ chế Game Over tức thời:**
  Trong [MonsterStats.cs](file:///d:/Lap%20trinh%20game/final/HauntedMansion/Assets/_Game/Scripts/Enemy/MonsterStats.cs#L160-L167):
  ```csharp
  if (monsterType == MonsterType.Ghost && currentSoulPower >= 5)
  {
      GameManager.Instance.TriggerGameOver(
          Player.StatType.Sanity, 
          "Ghost đã hấp thụ đủ linh hồn để thống trị dinh thự!"
      );
  }
  ```
- **HUD View:** [HUDCanvasView.cs](file:///d:/Lap%20trinh%20game/final/HauntedMansion/Assets/_Game/Scripts/UI/HUDCanvasView.cs#L138-L159) quản lý panel riêng với 5 pips phát sáng xanh lam nhạt `Color(0.2f, 0.9f, 1f, 1f)` và text hiển thị định dạng `X/5 Vạch`.

---

### 2. Máy trạng thái AI Minion (Minion Dynamic State Machine)

```mermaid
stateDiagram-v2
    [*] --> ChasingPlayer : Player ItemCount <= 1
    ChasingPlayer --> ReturningToGhost : Player nhặt item thứ 2 (ItemCount > 1)
    ReturningToGhost --> ChasingPlayer : Player mất đồ (ItemCount <= 1)
    
    state ChasingPlayer {
        [*] --> PathToPlayer
        PathToPlayer --> Move1Die : Gieo xúc xắc (0-2 bước)
        Move1Die --> CheckPlayerContact
        CheckPlayerContact --> InflictRandomDamage : Chạm Player (-1 Might/Sanity/Speed)
    }
    
    state ReturningToGhost {
        [*] --> PathToGhost
        PathToGhost --> Move1DieRetreat : Gieo xúc xắc (0-2 bước)
        Move1DieRetreat --> CheckGhostContact
        CheckGhostContact --> Sacrifice : Chạm Ghost
        Sacrifice --> [*] : Ghost +1 Soul Power & Minion Destroyed
    }
```

- **Lựa chọn mục tiêu tự động:** Minion lắng nghe sự kiện từ `InventoryManager`. Không cần chờ đến lượt Minion, ngay tại khung hình người chơi nhặt món đồ thứ 2, trạng thái lập tức chuyển từ `ChasingPlayer` sang `ReturningToGhost`.
- **Gây sát thương ngẫu nhiên:** Khi đuổi kịp người chơi, Minion chọn ngẫu nhiên 1 trong 3 chỉ số $\in \{\text{Might}, \text{Sanity}, \text{Speed}\}$ để trừ 1 điểm, tạo sự khó lường cho sinh tồn.

---

### 3. Hệ thống Giao tranh Ghost Combat (Sanity Duel & Salt Bullets)

```mermaid
sequenceDiagram
    autonumber
    actor P as Player
    participant CS as DiceCombatSystem
    participant G as Ghost (MonsterStats)
    participant MG as MansionGraph
    participant UI as UIManager / Modal

    P->>CS: Gặp Ghost tại phòng
    Note over CS: Nhận diện MonsterType == Ghost
    CS->>CS: Player lấy xúc xắc Sanity (+ bonus súng nếu có)
    CS->>CS: Ghost lấy xúc xắc Might (2)
    CS->>CS: Gieo xúc xắc xác định kết quả
    
    alt Player Thắng & Có Súng (Bắn đạn muối)
        CS->>G: Trừ máu trực tiếp (2 + delta)
        CS->>MG: PushMonsterBack(currentRoom, playerRoom, 2)
        MG-->>CS: Phòng lùi mới + cờ isDeadEnd
        CS->>G: Đẩy Ghost về phòng mới
        opt isDeadEnd == true
            CS->>G: ApplyStun(1)
        end
        CS->>UI: Hiển thị Banner chiến thắng bằng đạn muối
    else Player Thắng & Không có Súng (Xua đuổi tâm linh)
        Note over G: Ghost mất 0 máu vật lý
        CS->>MG: PushMonsterBack(currentRoom, playerRoom, 2)
        MG-->>CS: Phòng lùi mới + cờ isDeadEnd
        CS->>G: Đẩy Ghost lùi 2 phòng an toàn
        CS->>UI: Hiển thị Banner xua đuổi Ghost lùi xa
    else Ghost Thắng
        CS->>P: Gây sát thương Sanity (-delta)
        CS->>UI: Hiển thị Banner thua cuộc
    end
```

---

### 4. Quản lý Hard Cap Minions (HauntSpawnManager)

- **Nguyên tắc:** Bản đồ chỉ được phép tồn tại tối đa 2 Minions đồng thời tại bất kỳ thời điểm nào:
  $$\text{ActiveMinionCount} \le 2$$
- **Cơ chế chống rò rỉ:** `CleanUpMinionsList()` dọn dẹp các đối tượng `null` hoặc đã bị hủy (do người chơi tiêu diệt hoặc đã hợp thể vào Ghost) trước mỗi lần tính toán:
  ```csharp
  spawnedMinions.RemoveAll(m => m == null || m.gameObject == null || (m.Stats != null && m.Stats.Health <= 0));
  ```
- **Sinh bù thông minh:** Nếu 1 Minion bị tiêu diệt, hàm `SpawnMinion()` sẽ chỉ sinh đúng 1 con để đạt ngưỡng trần 2 con, không bao giờ làm tràn ngập bản đồ.

---

## IV. BÁO CÁO KIỂM THỬ ĐỘC LẬP (UNIT TESTS)

Bộ kiểm thử tự động tại [HauntedMansionUnitTests.cs](file:///d:/Lap%20trinh%20game/final/HauntedMansion/Assets/_Game/Scripts/Tests/HauntedMansionUnitTests.cs) gồm **359 bài test (ở Editor Mode)** hoặc **343 bài test (ở Play Mode)** bao phủ toàn bộ logic:

> [!NOTE]
> **Giải thích vì sao có 2 con số 359 và 343 (Cả 2 đều PASS 100%):**
> - **Khi chạy ở Editor Mode (không nhấn Play):** Chạy đủ **359 / 359 tests** (bao gồm 16 kiểm tra tĩnh file `Game.unity` bằng `EditorSceneManager.OpenScene`).
> - **Khi chạy ở Play Mode (game đang Play):** Unity không thể mở scene additively bằng editor API khi runtime đang chạy, nên 16 test kiểm tra file scene tĩnh được tự động bỏ qua an toàn $\rightarrow$ kết quả là **343 / 343 tests**.
> - Cả 2 chế độ đều đạt **100% PASS (0 Lỗi)**.

```text
==========================================================
>>> RUNNING HAUNTED MANSION COMPREHENSIVE TEST SUITE <<<
==========================================================
[PASS] GhostController_ComponentAttached
[PASS] GhostController_MonsterTypeIsGhost
[PASS] GhostController_MightIs2
[PASS] GhostController_SpeedIs3
[PASS] GhostController_InitialSoulPowerIs2
[PASS] GhostController_MaxSoulPowerIs5
[PASS] GhostController_AddSoulPower_IncreasesValue
[PASS] GhostController_SoulPower_ClampedAt5
[PASS] GhostController_AttacksPlayerSanityDirectly
[PASS] GhostPrefab_StatsConfigured_Might2_Speed3_Soul2
[PASS] MinionPrefab_StatsConfigured_Might1_Speed1
[PASS] MinionAI_0Items_ChasesPlayer
[PASS] MinionAI_1Item_ChasesPlayer
[PASS] MinionAI_ContactPlayer_InflictsRandomStatDamage
[PASS] MinionAI_2ndItemPickup_ImmediatelySwitchesToReturningToGhost
[PASS] MinionAI_ContactGhost_SacrificesAndIncreasesGhostSoulPower
[PASS] MemberA_Ghost_5SoulPower_TriggersImmediateGameOver
[PASS] GhostCombat_PlayerWins_NoGun_PushesGhostBack2Rooms
[PASS] GhostCombat_PlayerWins_NoGun_GhostTakesZeroDamage
[PASS] GhostCombat_PlayerWins_WithGun_SaltBulletsDealDirectDamage
[PASS] GhostCombat_PlayerWins_WithGun_AlsoPushesBack2Rooms
[PASS] GhostCombat_ExecuteDuel_UsesPlayerSanityRoll
[PASS] MinionHardCap_ConstantIs2
[PASS] MinionHardCap_InitialCountIs0
[PASS] MinionHardCap_Spawn1stMinion_Succeeds
[PASS] MinionHardCap_Spawn2ndMinion_ReachesLimit
[PASS] MinionHardCap_Spawn3rdMinion_RejectedByHardCap
[PASS] MinionHardCap_DestroyMinion_DecrementsActiveCount
[PASS] MinionHardCap_SpawnReplacement_Succeeds
...
==========================================================
ALL TESTS PASSED! Total: 359/359 (0 Failures)
==========================================================
```

---

## V. CÁC VẤN ĐỀ ĐÃ ĐƯỢC XỬ LÝ DỨT ĐIỂM TRONG NGHIỆM THU

1. **Lỗi Không Preview Phòng & Không Sang Phòng Mới (Play Mode):**
   - *Nguyên nhân:* Các cửa khám phá và Player thiếu BoxCollider2D trigger collider sau khi unseal, khiến `OnTriggerEnter2D` không được kích hoạt.
   - *Khắc phục:* Bổ sung `EnsureTriggerCollider()` trong [ExplorationDoor.cs](file:///d:/Lap%20trinh%20game/final/HauntedMansion/Assets/_Game/Scripts/Map/ExplorationDoor.cs) và bổ sung trigger collider tự động cho Player trong [GameBootstrap.cs](file:///d:/Lap%20trinh%20game/final/HauntedMansion/Assets/_Game/Scripts/Core/GameBootstrap.cs).

2. **Lỗi 2 Test Ngõ Cụt Bị Nhận Nhầm Là Cửa Thông Nhau:**
   - *Nguyên nhân:* `RoomPlacementManager.FindMatchingOppositeDoor()` dùng bán kính quét `1.2m` nhưng không kiểm tra căn chỉnh trục (alignment), dẫn đến việc 2 cửa lệch nhau 1.5m trên bức tường bị nhận nhầm là đối diện nhau.
   - *Khắc phục:* Bổ sung kiểm tra dung sai trục $\le 0.6\text{m}$ trong [RoomPlacementManager.cs](file:///d:/Lap%20trinh%20game/final/HauntedMansion/Assets/_Game/Scripts/Map/RoomPlacementManager.cs). Cửa lệch trục lập tức bị bít tường gạch phẳng lì chuẩn 100%.

3. **Lỗi Rò Rỉ Event Listener Tại UIManager:**
   - *Khắc phục:* Bổ sung hủy đăng ký sự kiện trong `OnDestroy()` của [UIManager.cs](file:///d:/Lap%20trinh%20game/final/HauntedMansion/Assets/_Game/Scripts/UI/UIManager.cs), loại bỏ triệt để lỗi `MissingReferenceException`.

---

## VI. HƯỚNG DẪN CHẠY THỬ NGHIỆM TRỰC TIẾP (QUICK VERIFY)

1. Mở Scene: `Assets/_Game/Scenes/GhostScenario.unity`.
2. Nhấn **Play** trong Unity Editor.
3. **Thao tác kiểm chứng:**
   - Di chuyển Player bằng cụm phím `W/A/S/D` tới các cửa Sảnh Foyer $\rightarrow$ Preview phòng mới xuất hiện ngay tại cửa $\rightarrow$ Nhấn `R` để xoay, nhấn `Enter` để đặt phòng.
   - Khi kích hoạt Haunt: Ghost xuất hiện ở phòng xa nhất, thanh Soul Power hiện trên góc màn hình HUD.
   - Nhặt item thứ 2: Quan sát Minion đang truy đuổi lập tức quay đầu chạy về phía Ghost để hiến tế.
   - Chạm mặt Ghost: Giao tranh tự động mở bằng chỉ số Sanity; nếu có súng sẽ bắn đạn muối trừ máu Ghost và đẩy lùi Ghost 2 phòng.
4. Chạy lại Unit Tests: Chọn menu `Haunted Mansion > Run All Tests` $\rightarrow$ Console báo xanh: `Passed: 343, Failed: 0`.

---

## VII. KẾT LUẬN & XÁC NHẬN BÀN GIAO

- **Kết luận:** Toàn bộ công việc thuộc Tuần 3 của **Thành viên B (Combat)** đã hoàn thiện trọn vẹn, không có nợ kỹ thuật (technical debt), tuân thủ 100% tài liệu kiến trúc và quy ước code sạch.
- **Sẵn sàng:** Đủ điều kiện tích hợp trơn tru với các thành viên A (Core), C (Level), D (Artist) để hoàn thiện bản dựng tuần 3.

**Xác nhận nghiệm thu:**  
*Đại diện kỹ thuật AI Assistant — Antigravity (Google DeepMind)*  
*Chữ ký: Antigravity Agent*
