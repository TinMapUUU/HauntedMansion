# 🏰 HUỚNG DẪN DỰ ÁN HAUNTED MANSION (BẢN KẾ HOẠCH & TÀI LIỆU KỸ THUẬT)
> Vui lòng xem tài liệu chi tiết đầy đủ tại: [README.md](file:///d:/Study/Sofware/Unity_HUb/HauntedMansion/README.md)

Tài liệu này tóm tắt các điểm then chốt nhất cho 4 thành viên đội ngũ phát triển:

### 1. Bản Đồ & Phòng
- Kích thước chuẩn: **14x14m** (Sàn chơi 12x12m, viền tường 1 tile).
- Bắt dính cửa: **7.0m** (`doorSnapDistance = 7.0f`).
- Quy mô: **10 phòng** (1 sảnh xuất phát + 9 phòng bốc từ bộ bài gồm 3 Item, 3 Normal, 3 Event).
- Sảnh an toàn: `FoyerZone`, `EntranceHallZone`, `GrandHallZone` không trừ điểm Speed khi đi qua lại.
- Cửa ngõ cụt: Chuyển đổi 2 chiều thành tường gạch phẳng lì (`DeadEndDoorHandler`).
- Đủ 10 phòng: Phong tỏa toàn bộ cửa hở còn lại (`MansionLockdown`).

### 2. Xúc Xắc & Di Chuyển
- Xúc xắc D6 đặc biệt Betrayal: `[0, 0, 1, 1, 1, 2]`. Giá trị kỳ vọng: 0.833.
- Di chuyển vi mô: Tự do bằng WASD bên trong phòng.
- Di chuyển vĩ mô: Bước qua cửa tốn 1 Speed. Hết Speed thì chỉ được đi lại trong phòng hiện tại.
- Trong giai đoạn Haunt: Đổ xúc xắc Speed mỗi đầu lượt, luôn có sàn tối thiểu là 1 bước.

### 3. Chiến Đấu & Súng
- Nhấn phím 'E' khi cùng phòng với quái để bắn súng (tốn 1 viên đạn).
- Đấu tay đôi (Duel):
  - Player thắng: Gây `2 + Delta` sát thương, đẩy lùi quái 2 phòng né Player, quái bị Stun nếu phòng lùi đến là ngõ cụt.
  - Quái thắng: Gây `Delta` sát thương, giáp giảm 1 sát thương.

### 4. Hai Kịch Bản Haunt & Điểm Lưu (Setpoint)
- Khi phát hiện đủ 2 phòng Event cùng kịch bản: Kích hoạt Haunt và lưu ngay Setpoint Snapshot.
- Ghost: Xuất hiện ở phòng xa nhất (BFS). 2 Minions đuổi Player nếu ít đồ ($\le 1$), chạy về hợp thể với Ghost nếu Player nhiều đồ ($> 1$).
- Maniac: Might 4, Speed 2, miễn nhiễm súng đạn. Thắng bằng cách dụ vào Hầm Rượu và thả đèn chùm đè bẹp (nhấn 'E', Might $\ge 2$ hoặc có súng).
- Thư Viện: Nhấn 'E' đổ Sanity $\ge 2$ nhận +1 Sanity và hé lộ manh mối.
- Hồi sinh: Chọn "Respawn at Setpoint" để quay lại thời điểm bắt đầu Haunt.

### 5. Phân Công 4 Thành Viên
- **Thành viên A:** Gameplay & Combat (`Core/`, `Combat/`, `Player/`, `Dice/`, `Items/`)
- **Thành viên B:** Level Design & Room Prefabs (`Map/`, `Prefabs/Rooms/`, `Tiles/`)
- **Thành viên C:** AI & Kịch Bản Haunt (`Enemy/`, `Scenario/`, `Events/`)
- **Thành viên D:** UI/UX, Âm Thanh & Polish (`UI/`, `Art/`, `Audio/`)

Chi tiết roadmap 4 tuần và checklist cấu hình xem tại: [README.md](file:///d:/Study/Sofware/Unity_HUb/HauntedMansion/README.md).
