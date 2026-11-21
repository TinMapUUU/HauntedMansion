# Bàn giao Tuần 3 — thành viên A (Core & Map)

- Người thực hiện: **Thái Văn Quý — thành viên A, Lead Core & Map**.
- Ngày chạy kiểm thử gần nhất: **20/11/2026**; ngày rà và hoàn thiện bàn giao: **21/11/2026**.
- Workspace nghiệm thu: `HauntedMansion-Week2`; nhánh local `feature/quy-week3-pushback-respawn`.
- Nền lấy từ `origin/develop`: **222f41a6c1b9f8d4d3d03e8ecd8322d66c878441**. HEAD thực tế khi bắt đầu đóng gói ngày 21/11/2026 cũng là SHA này. SHA commit mã sau đóng gói được ghi ở mục 6.
- Unity theo [ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt): **6000.5.9f1**, revision **b57deb96f08d**.

**Tình trạng nghiệm thu của Thái Văn Quý: CHƯA chơi thử/nghiệm thu ván tự nhiên Tuần 3 bằng bàn phím vật lý.** Các PASS dưới đây thuộc kiểm thử tự động hoặc Game view do agent điều khiển với bố trí kiểm thử; không phải xác nhận chơi tay của người dùng.

## 1. Phạm vi bản sửa

### Pushback và Stun

[MansionGraph.PushMonsterBack](../Assets/_Game/Scripts/Map/MansionGraph.cs) chỉ đi qua cạnh hiện có, tối đa hai cạnh, luôn loại phòng Player và phòng vừa đi qua; hết đường hợp lệ thì dừng. Giữ cách chọn nhánh theo khoảng cách tâm phòng hiện có. Sửa lỗi chuỗi `Player—A—B(cụt)` đi `A→B→A` thay vì dừng ở B.

[DiceCombatSystem](../Assets/_Game/Scripts/Combat/DiceCombatSystem.cs) vẫn chịu trách nhiệm gây sát thương, chỉ đẩy quái còn sống và gán `Stun(1)` khi lùi vào ngõ cụt. [MonsterController](../Assets/_Game/Scripts/Enemy/MonsterController.cs) bỏ đúng một lượt rồi hoạt động lại. Không thay công thức chiến đấu hoặc AI truy đuổi.

### Spawn khi Respawn

[HauntSpawnManager](../Assets/_Game/Scripts/Scenario/HauntSpawnManager.cs) ghi lần spawn đầu của ván: phòng, vị trí, rotation/scale, prefab, loại quái, HP/Might/Speed/Soul Power/immunity ban đầu. Các bản ghi tách khỏi instance đang di chuyển hoặc đã chết/tế lễ.

[GameManager.RestoreSetpointSnapshot](../Assets/_Game/Scripts/Core/GameManager.cs) dừng lượt cũ trước khi hồi sinh. Spawner tắt rồi hủy cả instance active/inactive, tạo lại đúng spawn đã lưu và gắn minion với Ghost mới. Không gọi lại BFS để chọn phòng theo bản đồ đã mở rộng. Giữ cách tái tạo hai minion của checkout hiện hành, không thêm luật sinh mới.

Respawn giữ map/deck của ván. Restart tải scene mới, xóa Setpoint/spawn cũ; Haunt tiếp theo ghi dữ liệu mới. Nếu dữ liệu spawn không còn hợp lệ, không âm thầm chọn phòng khác.

### Tách hoàn đạn khỏi danh sách đồ

[InventoryManager.RestoreAmmo](../Assets/_Game/Scripts/Items/InventoryManager.cs) chỉ gán lại quỹ đạn và phát sự kiện cập nhật đạn. Respawn không còn gọi full `RestoreSnapshot` của inventory; danh sách và đối tượng vật phẩm hiện tại được giữ nguyên. Không thêm lại đồ đã mất, không clone/nhân đôi đồ, không phát lại thay đổi inventory để cộng bonus.

Chỉ số gốc và vị trí Player vẫn khôi phục từ Setpoint. [TurnManager](../Assets/_Game/Scripts/Core/TurnManager.cs) gieo lượt hồi sinh theo Speed hiệu dụng sau phục hồi, tối thiểu một bước. Giày được tính một lần trên Speed gốc, không cộng vào kết quả bước lần nữa.

## 2. Luật Respawn được chốt bổ sung

**Nguồn quyết định: yêu cầu trực tiếp của người dùng ngày 20/11/2026**, áp dụng cho bản sửa này:

| Dữ liệu | Luật đã chốt |
|---|---|
| Vị trí và chỉ số gốc Player | Khôi phục theo Setpoint |
| Vật phẩm | Giữ hành trang lúc chết, gồm đồ nhặt sau Haunt; không rollback danh sách |
| Đạn | Hoàn về số lượng lúc lưu Setpoint |
| Bước di chuyển | Gieo lại theo Speed hiệu dụng, tối thiểu một bước |
| Quái | Phục hồi đúng spawn ban đầu của ván |
| Restart | Ván mới với cấu hình đầu ván, Player 3/3/3 và hành trang khởi tạo |

**Hoàn đạn về Setpoint là quyết định bổ sung của người dùng**, vì tài liệu trước chưa quy định rõ. Giữ đồ hiện tại bám yêu cầu “giữ nguyên đồ” trong [phân công Tuần 3](../KE_HOACH_PHAN_CONG_THEO_THANH_VIEN.md) và [kế hoạch chi tiết](../KE_HOACH_CHI_TIET_4_TUAN.md). Mô tả rollback inventory trong báo cáo Tuần 2 là hành vi lịch sử, không còn là kỳ vọng cho Respawn sau quyết định này. Chức năng full `InventoryManager.RestoreSnapshot` vẫn tồn tại cho các nơi cần khôi phục toàn bộ inventory; Respawn không dùng nó.

## 3. Nghiệm thu tự động của lượt luật mới

Bảng dưới là kết quả gần nhất ngày 20/11/2026, được rà lại ngày 21/11/2026; không trình bày như một lượt chạy mới ngày 21. Đã kiểm tra log xác nhận đúng Unity 6000.5.9f1, các tên ca/runner và sáu assertion AmmoRestore khớp mã đóng gói. Các file gameplay/test được đối chiếu nội dung và thời điểm ghi trước lượt chạy này; lượt đóng gói không sửa mã, nên không chạy lại test. Log không nhúng SHA commit vì lúc chạy mã chưa commit; commit mã ở mục 6 cố định nội dung đã đối chiếu. Bộ chính bổ sung sáu assertion về hoàn đạn, giữ tham chiếu đồ, đồ đã mất không được thêm lại, bonus ổn định và sự kiện đạn không làm đổi inventory.

| Bộ | Cách chạy | Kết quả mới | Tên log ngoài repo |
|---|---|---|---|
| Respawn trước sửa luật | Batchmode vào Play Mode, kỳ vọng giữ Giày và hoàn đạn | **0 pass, 2 fail**: code cũ rollback mất Giày ở Ghost/Maniac | `HauntedMansion-Week3-respawn-law-before-20261120.log` |
| Bộ chính | `HauntedMansion.Tests.HauntedMansionTestRunner.Run` | **557 pass, 0 fail** | `HauntedMansion-Week3-respawn-law-main-20261120.log` |
| Respawn | `HauntedMansion.Tests.HauntedMansionRespawnRegression.Run`, vào Play Mode | **2 pass, 0 fail** | `HauntedMansion-Week3-respawn-law-respawn-20261120.log` |
| Restart | `HauntedMansion.Tests.HauntedMansionRestartRegression.Run`, vào Play Mode | **2 pass, 0 fail** | `HauntedMansion-Week3-respawn-law-restart-20261120.log` |
| TurnManager | `HauntedMansion.Tests.HauntedMansionTurnRegression.Run`, vào Play Mode | **3 pass, 0 fail** | `HauntedMansion-Week3-respawn-law-turn-20261120.log` |
| Pushback | `HauntedMansion.Tests.HauntedMansionPushbackRegression.Run` | **7 pass, 0 fail** | `HauntedMansion-Week3-respawn-law-pushback-20261120.log` |

Lệnh chung: `Unity.exe -batchmode -nographics -projectPath <repo> -executeMethod <runner> -logFile <log-ngoai-repo>`. Bộ chính dùng thêm `-quit`; các hồi quy riêng tự thoát sau khi về Edit Mode. Dùng đúng Unity nêu trên, không mở batch Editor nếu project đang được Editor khác sử dụng.

Các log được lưu ngoài repository trên máy nghiệm thu; không commit log hoặc dùng liên kết ổ đĩa cục bộ làm bằng chứng cho đồng đội. Mã hồi quy và cách tái hiện được giữ trong repo để nhóm chạy lại.

## 4. Ca Respawn được kiểm tra và phần mô phỏng

[Hồi quy Respawn](../Assets/_Game/Scripts/Tests/HauntedMansionRespawnRegression.cs) giữ các kiểm tra spawn/map/deck/lượt của chặng trước, bổ sung luật đồ/đạn mới:

1. Dùng lá thật Crypt → Ritual Chamber cho Ghost; Wine Cellar → Ritual Chamber cho Maniac. Bộ thử sắp thứ tự lá, ghép qua validation và đặt Player vào vùng phòng để physics/tracker xác nhận khám phá. Không gọi trực tiếp Haunt hoặc đổi affinity.
2. Setpoint lưu súng với 4 đạn và chỉ số gốc **2/3/3** trong bố trí kiểm thử, để phân biệt với mặc định Restart 3/3/3. Nhặt Giày sau Haunt. Ca Ghost dùng ba lần `PlayerGunCombat.TryAttackMonsterInRoom`, điều khiển vị trí gặp và seed gieo để có hòa, còn 1 đạn. Đây là API gameplay, không phải bấm E tay. Ca Maniac trừ ba đạn qua Inventory API vì đường súng hiện tại từ chối Maniac miễn nhiễm; không tuyên bố đã bắn Maniac.
3. Sau Respawn vẫn giữ đúng hai đối tượng đồ, Giày +1 và 4 đạn. Speed gốc 3 cộng Giày thành **4 xúc xắc**. Bộ thử tạm điều khiển mặt xúc xắc trong RAM: lần đầu tổng 0 → 1 bước; lần hai tổng 4 → 4 bước. Khôi phục bộ mặt xúc xắc sau phép đo.
4. Lặp hai lần cùng ván, kiểm tra không nhân đồ/bonus, không sinh trùng quái, không còn instance/coroutine cũ, không ghi đè Setpoint hoặc reset map/deck. Player đúng phòng, không bị khóa/kẹt; dịch chuyển thực qua D của Input System.
5. Restart kiểm tra Foyer/Exploration, 3/3/3, chỉ còn súng khởi tạo với 4 đạn và không còn Giày. Ván mới tiêu hai đạn trước Haunt để lưu **2 đạn**, tiêu tiếp rồi Respawn phải về **2**, không dùng lại 4 của ván trước; đồng thời phục hồi spawn mới.

**Game view theo luật mới: PASS hai ca Ghost và Maniac**, log mới `HauntedMansion-Week3-respawn-law-gameview-20261120.log`. Đã bấm trực tiếp **6 lần Respawn Setpoint và 2 lần Restart Run** (nút Restart Game), do agent điều khiển, không phải thao tác chơi tay của Quý. Lượt Game view này bấm nút trực tiếp; batchmode có thể gọi callback UI để tự động hóa.

| Ca qua nút thật | Kết quả quan sát/đo bởi bộ hồi quy |
|---|---|
| Ghost, Respawn lần 1 và 2 cùng ván | Giữ súng + Giày, đúng hai đối tượng đồ và 4 đạn. Gốc 2/3/3; Speed hiệu dụng 4. Lần 1: bốn xúc xắc tổng 0 → 1 bước; lần 2: tổng 4 → 4 bước. Đúng ba quái gốc, không còn instance cũ/lượt thừa. |
| Maniac, Respawn lần 1 và 2 cùng ván | Cùng kết quả đồ/đạn/chỉ số/xúc xắc; đúng một Maniac, không sinh trùng. |
| Player sau mỗi Respawn cùng ván | Đúng tracker Ritual Chamber tại (2.5, 7.5), không khóa/chồng collider được kiểm tra; D qua Input System làm dịch chuyển thực khoảng 0,96–1,04 m trong phòng. |
| Restart và Haunt tiếp theo, cả hai kịch bản | Factory về Foyer/Exploration 3/3/3, súng khởi tạo 4 đạn, không còn Giày/spawn cũ. Setpoint mới lưu 2 đạn; sau tiêu xuống 1 rồi bấm Respawn, nhận đúng 2. Spawn mới cũng được ghi và phục hồi đúng. |

Nút bấm được thao tác trực tiếp trong Game view. Sắp lá, đặt Player, ghép qua API validation, nhặt bằng `ItemPickup.Pickup`, tạo sát thương, vị trí quái/seed đòn hòa và ép tổng xúc xắc là bố trí của bộ thử. Ba phát Ghost đi qua API combat thật; không phải nhấn E bằng bàn phím vật lý. Di chuyển D được gửi qua Input System. Các trạng thái/assertion và số đo do mã hồi quy ghi lại, không suy ra toàn bộ ván chơi tay tự nhiên đã PASS.

### Bằng chứng Pushback/Stun và các ca chưa xác nhận

- **Ghost — PASS trong Game view có mô phỏng:** đòn đánh đi qua `PlayerGunCombat`/`DiceCombatSystem`, Ghost sống và lùi vào cụt sau một hoặc hai cạnh, nhận Stun(1), bỏ lượt Monster kế tiếp rồi di chuyển/tấn công ở lượt sau. Chặng này dùng bộ dò bố trí phòng/quái/seed và E/Space qua Input System; không phải Quý chơi tay. Log chặng trước: `HauntedMansion-Week3-pushback-playmode-20261120.log`; bộ Pushback 7/0 gần nhất được rà ở bảng trên.
- **Maniac/Minion — CHƯA XÁC NHẬN Pushback/Stun trong Game view.** Ca Respawn Maniac PASS không phải bằng chứng cho Pushback/Stun Maniac.
- **Không lùi được bước nào:** hồi quy chỉ xác nhận đứng nguyên, không teleport. Luật/cách nghiệm thu Stun ở mốc 0 bước **CHƯA CHỐT/CHƯA XÁC NHẬN**, không gán PASS cho Stun ở ca này.

Cách tái hiện có kiểm soát: vào Game.unity trong Play Mode, dùng Ghost còn sống và đồ thị `Player/Ghost—A(cụt)` hoặc `Player/Ghost—A—B(cụt)`; đánh thắng qua luồng gun/duel, ghi HP/phòng cuối/Stun. Kết thúc lượt Player hai lần: lượt Monster đầu không di chuyển/tấn công, lượt sau được hoạt động lại. Ca bắt lỗi thuật toán riêng: `Player—A—B(cụt)`, quái ở A phải dừng B, không quay về A. Muốn tái hiện tự động từ Edit Mode, dùng menu **Tools → Haunted Mansion → Run Pushback Regression**; fixture tạo/bỏ đối tượng thử, không lưu prefab/scene.

## 5. Giới hạn và điểm còn chờ chốt

- Mô hình súng hiện tại: `ItemType.Gun` nhận diện súng; `itemId` là dữ liệu vật phẩm, chưa có cơ chế chọn khẩu đang dùng hoặc băng đạn theo từng ID. Nhặt nhiều súng cộng vào một `gunAmmo` chung; bonus chiến đấu lấy giá trị lớn nhất. `ItemData.ammo` là lượng cấp khi nhặt, không được cập nhật như đạn còn lại từng khẩu. Bản sửa hoàn quỹ chung theo Setpoint và không tạo/thêm súng. Nếu chuyển sang nhiều băng hoặc loại đạn, cách phân bổ/hoàn theo từng khẩu chưa được đặc tả.
- Giữ đồ lúc chết và hoàn đạn Setpoint **đã chốt**, không còn là câu hỏi mở.
- Cần nhóm chốt: Stun khi không lùi được bước nào; luật Esc giữ lá hay trả deck; yêu cầu tách ba vùng sảnh hay chỉ giữ Speed. Không đổi các luật này trong bản sửa.
- **Quý CHƯA nghiệm thu ván tự nhiên Tuần 3 bằng bàn phím vật lý.** CHƯA THỬ/xác nhận: toàn bộ nhặt/bắn E và WASD tự nhiên, Pushback/Stun Maniac/Minion trong Game view, toàn bộ luồng Maniac → Victory → Play Again. Ca 0 bước lùi có Stun vẫn chờ chốt.
- Không nhận là đã hoàn tất toàn bộ AI/asset/phần việc Tuần 3 của thành viên khác. Không sửa prefab, nội dung roomDeck hoặc AI chiến đấu trong chặng luật Respawn này.

## 6. Đóng gói và cách rà lại

- Commit mã: **13efe0d0d6f6a7f44417d0db18be5e8765067a0a** — HEAD thực tế khi đóng gói mã ngày 21/11/2026; gồm 9 file gameplay/test/.meta đã rà, không gồm font.
- Commit tài liệu riêng gồm README và báo cáo này; xem lịch sử nhánh `quy` để lấy SHA tài liệu. Đích bàn giao là `refs/heads/quy`, giữ lịch sử remote; main/develop không là đích push.
- Log gần nhất nêu trên đã được đối chiếu tại máy nghiệm thu; không commit raw log. Nhóm có thể chạy lại từ các runner và menu **Tools → Haunted Mansion → Verify Respawn With Game View Buttons**. Trong chế độ menu này, bộ thử dựng ca rồi chờ agent/người kiểm tra bấm các nút Respawn/Restart thật; không phải một ván tự nhiên.
- Kiểm tra không có script probe tạm hoặc tham chiếu bộ hồi quy lưu trong scene/prefab. Các fixture, Keyboard/InputSettings/mặt xúc xắc tạm được cleanup; giữ mã hồi quy Editor để tái hiện.
- Font `PixelGothic_SDF.asset` là diff có sẵn ngoài phạm vi, giữ local và loại khỏi commit. Bản sửa Pushback/spawn có sẵn được bảo toàn trong gói mã. Mọi thay đổi ngoài phạm vi được giữ nguyên.
- Rà `git diff --check`, link tương đối và danh sách staged trước từng commit. Trạng thái push cuối được xác minh bằng SHA `refs/heads/quy` trên remote, ghi trong kết quả bàn giao của phiên làm việc.