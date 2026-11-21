# 🏰 BÁO CÁO NGHIỆM THU & BÀN GIAO TUẦN 3 — THÀNH VIÊN B
**Dự án:** Haunted Mansion (Unity 6 / 2D Top-Down Turn-Based Roguelite)  
**Vai trò:** Combat & Enemy AI Programmer (Thành viên B)  
**Ngày bàn giao:** 21/11/2026  
**Scene bàn giao & nghiệm thu:**
- Scene chính thức: `Assets/_Game/Scenes/Game.unity`
- Scene Sandbox nghiệm thu nhanh: `Assets/_Game/Scenes/Workspaces/ Game_Week3_MemberB.unity`
**Trạng thái kiểm thử:** 100% Pass (557/557 automated unit tests trên Unity 6 Batchmode)

---

## 📌 I. TỔNG QUAN KẾT QUẢ ĐẦU RA TUẦN 3 (DELIVERABLES)

Theo đúng bản kế hoạch chi tiết `KE_HOACH_PHAN_CONG_THEO_THANH_VIEN.md` và `KE_HOACH_CHI_TIET_4_TUAN.md`:

### 1. Cấu hình & Thông số Kịch Bản Ghost (`HauntSpawnManager.cs` & `MonsterStats.cs`)
- Ghost xuất hiện tại phòng BFS xa Player nhất khi nổ Haunt.
- Thông số kỹ thuật chuẩn Tuần 3:
  - **Might:** 2 xúc xắc.
  - **Speed:** 3 phòng di chuyển/lượt theo thuật toán BFS đường đi ngắn nhất.
  - **Soul Power khởi điểm:** 2 vạch (tối đa 5 vạch đầu lâu).
  - **Kháng súng:** `false` (Ghost có thể bị sát thương trực tiếp bởi đạn súng lục/đạn muối).
  - **Sát thương áp sát:** Tấn công trực tiếp vào **Sanity** của Player (trừ 1 Sanity khi vào cùng phòng).

### 2. AI Minion Thông Minh Đảo Mục Tiêu Theo Túi Đồ (`MinionController.cs`)
- Minion di chuyển bằng 1 xúc xắc đặc biệt D6 `[0, 0, 1, 1, 1, 2]` mỗi lượt (`DiceSystem.RollSingleDie()`).
- **Khi Player $\le 1$ món đồ:** Minion xác định mục tiêu là Player, rượt đuổi qua các cửa phòng. Khi đứng chung phòng với Player cuối lượt $\rightarrow$ Gây sát thương trừ 1 Sanity.
- **Khi Player $\ge 2$ món đồ:** Minion tự động đảo hướng 180 độ, chuyển mục tiêu tháo chạy về phía Ghost. Khi tiếp xúc với Ghost $\rightarrow$ Minion tự biến mất (Destroy) và hiến tế nạp **+1 Soul Power** cho Ghost.

### 3. Khống chế số lượng Minion (Hard Cap)
- Hard Cap cố định tối đa **2 Minions** trên toàn bản đồ cùng lúc khi nổ Haunt.

### 4. Cơ chế Đấu Xúc Xắc Bằng Sanity Với Ghost (`DiceCombatSystem.cs`)
- Khi người chơi bấm phím **E** nổ súng vào Ghost trong cùng phòng:
  - Số xúc xắc của người chơi được tính theo chỉ số **Sanity** (thay vì Might) cộng với bonus xúc xắc súng.
  - Nếu người chơi thắng: Gây sát thương trực tiếp lên Ghost và đẩy lùi Ghost 2 phòng né phòng Player (nếu dồn vào ngõ cụt thì Ghost bị Stun 1 lượt).
  - Nếu Ghost thắng: Người chơi nhận sát thương trừ vào **Sanity**.

### 5. Điều kiện Ghost Thắng Cuộc Khi Đạt 5 Soul Power
- Khi Minion tế lễ nâng Soul Power của Ghost lên chạm mốc 5/5:
  - Hệ thống tự động kích hoạt `GameManager.Instance.TriggerGameOver(StatType.Sanity, "Ghost đã hấp thụ đủ 5 linh hồn để thống trị dinh thự!")`.

---

## 🎮 II. QUY TRÌNH  REVIEW  (LIVE PLAYTEST)

Leader có thể mở scene `Assets/_Game/Scenes/Workspaces/Sandbox_Combat.unity` hoặc `Assets/_Game/Scenes/Game.unity` và nhấn **Play ▶** để kiểm tra trực quan:

```
┌───────────────────────────┬───────────────────────────────────┬────────────────────────────────────┐
│ TÌNH HUỐNG KIỂM THỬ       │ THAO TÁC CỦA LEADER               │ KẾT QUẢ ĐẠT CHUẨN ĐẦU RA           │
├───────────────────────────┼───────────────────────────────────┼────────────────────────────────────┤
│ 1. Spawn Ghost & Minions  │ Nhấn phím [G] (hoặc nút [G] GUI)  │ Ghost spawn ở phòng xa nhất        │
│                           │                                   │ và đúng 2 Minions xuất hiện.       │
│                           │                                   │ HUD hiển thị 2/5 đầu lâu xanh.     │
├───────────────────────────┼───────────────────────────────────┼────────────────────────────────────┤
│ 2. Minion Săn Player      │ Bấm phím [1] (túi đồ = 1 item)    │ Minion di chuyển rượt đuổi Player; │
│    (Khi túi đồ <= 1)      │ Bấm SPACE kết thúc lượt di chuyển │ Chạm phòng Player trừ 1 Sanity.    │
├───────────────────────────┼───────────────────────────────────┼────────────────────────────────────┤
│ 3. Minion Tế Lễ Ghost     │ Bấm phím [2] (túi đồ = 2 items)   │ Minion quay đầu chạy về Ghost;     │
│    (Khi túi đồ >= 2)      │ Bấm SPACE kết thúc lượt di chuyển │ Chạm Ghost tự biến mất và          │
│                           │                                   │ HUD Ghost tăng +1 đầu lâu xanh.    │
├───────────────────────────┼───────────────────────────────────┼────────────────────────────────────┤
│ 4. Bắn Ghost Bằng Sanity  │ Bấm phím [R] nhận Revolver (5 đạn)│ Mở Modal đấu xúc xắc bằng Sanity;  │
│    (Phím 'E' trong phòng) │ Chạy vào phòng Ghost và bấm 'E'   │ Thắng đẩy lùi Ghost 2 phòng;       │
│                           │                                   │ Thua người chơi bị trừ Sanity.     │
├───────────────────────────┼───────────────────────────────────┼────────────────────────────────────┤
│ 5. Điều Kiện Thua Cuộc    │ Bấm phím [5] nạp đủ 5 Soul Power  │ Ngay lập tức hiện bảng Game Over   │
│    (Ghost 5 Soul Power)   │ cho Ghost                         │ do linh hồn bị Ghost thống trị.    │
└───────────────────────────┴───────────────────────────────────┴────────────────────────────────────┘
```

---

## 🧪 III. KẾT QUẢ AUTOMATED UNIT TESTS

Đã chạy kiểm thử tự động toàn diện trên **Unity 6000.5.9f1 Batchmode** và Unity Editor:

- **Tổng số tests:** 557 assertions
- **Kết quả:** **557 PASSED, 0 FAILED (100% Pass tuyệt đối)**
- **Menu chạy nhanh:** `Tools` $\rightarrow$ `Haunted Mansion` $\rightarrow$ `Run All Tests`

Các test trọng tâm khẳng định logic Tuần 3 của Thành viên B:
1. `Inventory_ItemCount_1_MinionsShouldChase` — **PASS**
2. `Inventory_ItemCount_2_MinionsShouldFleeToGhost` — **PASS**
3. `MonsterStats_SoulPower_Tracking` — **PASS**
4. `Week3_MemberB_GhostWinsDuel` — **PASS**
5. `Week3_MemberB_PlayerSanity_ReducedTo_1_From_3` — **PASS**
6. `Week3_MemberB_Ghost_Reaches_5_SoulPower` — **PASS**
7. `Week3_MemberB_5SoulPower_Triggers_GameOver` — **PASS**
