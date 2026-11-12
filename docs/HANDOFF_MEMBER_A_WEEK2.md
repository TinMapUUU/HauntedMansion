# Nghiệm thu Tuần 2 — thành viên A

**Người bàn giao** — Thái Văn Quý, thành viên A — Core & Map.

Mốc nền Tuần 1 `6e6b07d`. Bản sửa Tuần 2 nằm trong commit `00a4e7a`.

## Kết quả nghiệm thu

### Haunt và Setpoint

- Đã kích hoạt **Ghost** qua Crypt → Ritual Chamber và **Maniac** qua Wine Cellar → Ritual Chamber. Bộ dò sắp thứ tự các lá có sẵn trong bộ nhớ. Cả hai ca đều ghép phòng và kích hoạt qua luồng khám phá trong `Game.unity`.
- Cho Player chạm trigger khi tâm còn ngoài phòng rồi lùi lại. Game vẫn ở Exploration và chưa có Setpoint. Khi Player qua hẳn cửa, tracker xác nhận phòng mới và tính bước khám phá, sau đó game lưu Setpoint một lần và bắt đầu `PlayerTurn #1`.
- Setpoint lưu vị trí, Might/Sanity/Speed hiện tại, hành trang và đạn. Quay lại phòng sự kiện giữ nguyên snapshot. Nút **Respawn at Setpoint** đưa Player về đúng tọa độ trong Ritual Chamber ở cả hai ca. Vị trí hồi sinh không chồng collider rắn và Player đi tiếp được. Bản đồ, deck và kịch bản của ván đang chơi được giữ lại.

Mã liên quan gồm [PlayerRoomTracker.cs](../Assets/_Game/Scripts/Player/PlayerRoomTracker.cs), [EventTrigger.cs](../Assets/_Game/Scripts/Events/EventTrigger.cs), [ScenarioManager.cs](../Assets/_Game/Scripts/Scenario/ScenarioManager.cs) và [GameManager.cs](../Assets/_Game/Scripts/Core/GameManager.cs).

### Lượt Player, Monster và Speed

- Đầu lượt Player, số xúc xắc bằng Speed hiệu dụng, gồm bonus Giày. Ca không có Giày dùng 3 xúc xắc, tổng 0 cấp 1 bước. Ca có Giày `+1` dùng 4 xúc xắc, tổng 5 cấp đúng 5 bước.
- Dùng bước cuối để qua từ Ritual Chamber sang Library. Ở 0 bước, Player dừng trong Library trước cửa Kitchen. Sang lượt mới, Player qua được cửa đó và bị trừ đúng 1 bước.
- Bấm liên tiếp rồi giữ Space qua Unity Input System. Quan sát một lượt Monster và đúng một lần gieo cho lượt Player kế tiếp.
- Đã sửa lỗi coroutine Monster tiếp tục hành động sau Game Over hoặc gieo thêm sau khi Respawn ngay. Ca hồi quy xác nhận Game Over và Victory giữ pha kết thúc. Respawn giữ `PlayerTurn #1` của ván vừa hồi sinh, với đúng một lần gieo cho lượt đó.

Mã liên quan gồm [TurnManager.cs](../Assets/_Game/Scripts/Core/TurnManager.cs), [DiceSystem.cs](../Assets/_Game/Scripts/Dice/DiceSystem.cs) và [InventoryManager.cs](../Assets/_Game/Scripts/Items/InventoryManager.cs).

### Lockdown

- Khi đã đặt 9 phòng, kể cả Foyer, map chưa khóa. Đặt phòng thứ 10 làm số cửa khám phá còn hở giảm từ 3 xuống 0.
- Khi Lockdown xảy ra, game vẫn ở Exploration và chưa có Setpoint. Haunt chỉ bắt đầu sau khi khám phá đủ phòng sự kiện theo luật kịch bản.

Mã liên quan nằm trong [RoomPlacementManager.cs](../Assets/_Game/Scripts/Map/RoomPlacementManager.cs).

### Restart

- Đã bấm **Restart Game** hai lần trong cùng một phiên Play Mode. Mỗi lần, ván mới bắt đầu tại Foyer trong Exploration, HUD hết Game Over, trạng thái Haunt, Setpoint và lượt cũ được xóa. Player và các manager được khởi tạo lại. Map, deck và hành trang trở về cấu hình đầu ván.
- Sau mỗi lần Restart, Player di chuyển, mở và ghép được cửa mới, rồi kích hoạt Haunt với Setpoint và lượt mới. Đã kiểm tra riêng **Respawn at Setpoint** tiếp tục cùng ván.

Mã liên quan nằm trong [GameBootstrap.cs](../Assets/_Game/Scripts/Core/GameBootstrap.cs) và [GameManager.cs](../Assets/_Game/Scripts/Core/GameManager.cs).

## Kiểm thử và cách chạy

Đã chạy bằng **Unity 6000.5.9f1** sau bản sửa TurnManager.

| Bộ kiểm thử | Cách chạy | Kết quả |
| --- | --- | --- |
| [Bộ chính](../Assets/_Game/Scripts/Tests/HauntedMansionTestRunner.cs) | Batchmode, gồm hồi quy sự kiện chỉ kích hoạt sau khi tracker xác nhận phòng | **248 pass, 0 fail** |
| [Hồi quy Restart](../Assets/_Game/Scripts/Tests/HauntedMansionRestartRegression.cs) | Batchmode vào Play Mode và tải lại scene hai lần trong cùng phiên | **2 pass, 0 fail** |
| [Hồi quy TurnManager](../Assets/_Game/Scripts/Tests/HauntedMansionTurnRegression.cs) | Batchmode vào Play Mode, kiểm tra Game Over, Respawn ngay và Victory trong lượt Monster | **3 pass, 0 fail** |

Chạy PowerShell từ thư mục gốc của repo khi Unity Editor đang đóng project này. Mỗi lượt ghi log vào thư mục tạm của hệ điều hành. Hai bộ hồi quy tự thoát sau Play Mode nên chỉ bộ chính nhận `-quit`. Đọc số pass/fail trong log của bộ chính để xác nhận kết quả.

```powershell
$unity = Read-Host 'Đường dẫn đầy đủ tới Unity.exe 6000.5.9f1'
$project = '"{0}"' -f (Get-Location).Path
$common = @('-batchmode', '-nographics', '-projectPath', $project)
$stamp = Get-Date -Format yyyyMMdd-HHmmss
$cases = @(
    @{ Name = 'suite'; Method = 'HauntedMansion.Tests.HauntedMansionTestRunner.Run'; Quit = $true }
    @{ Name = 'restart'; Method = 'HauntedMansion.Tests.HauntedMansionRestartRegression.Run'; Quit = $false }
    @{ Name = 'turn'; Method = 'HauntedMansion.Tests.HauntedMansionTurnRegression.Run'; Quit = $false }
)

foreach ($case in $cases) {
    $log = Join-Path ([IO.Path]::GetTempPath()) "haunted-mansion-week2-$($case.Name)-$stamp.log"
    $arguments = $common + @('-executeMethod', $case.Method, '-logFile', ('"{0}"' -f $log))
    if ($case.Quit) { $arguments += '-quit' }
    $process = Start-Process -FilePath $unity -ArgumentList $arguments -Wait -PassThru
    Write-Output "$log (Unity exit $($process.ExitCode))"
}
```

### Phạm vi bằng chứng Play Mode

Các ca Play Mode ở trên được kiểm tra theo từng bản sửa trong [Game.unity](../Assets/_Game/Scenes/Game.unity). Bộ dò tạm sắp lá, đặt Player gần ngưỡng, gửi WASD, `R`, `Enter` và Space qua Input System, cố định kết quả gieo khi cần và tạo sát thương cho ca Game Over hoặc Victory. Các nút **Restart Game** và **Respawn at Setpoint** trong các ca kiểm chứng riêng đã được bấm trực tiếp trong Game view. Bộ dò đã được gỡ. Editor ghi lỗi Input System lúc dọn hoặc thoát Play Mode sau khi các phép đo gameplay hoàn tất.

Quý đã chơi thử tay và báo **“tạm ổn”**. Phản hồi này là nhận xét chung cho phiên chơi tay. Kết quả theo từng ca ở trên đến từ batchmode hoặc Play Mode có bộ dò.

## Chưa xác nhận và chờ nhóm chốt

- **Chưa xác nhận** luồng Maniac → Victory → Play Again và một lượt nghiệm thu đầy đủ bằng bàn phím vật lý với deck xáo tự nhiên.
- **Esc khi preview** hiện đóng preview và giữ lá cho đúng cửa. Nhóm cần chốt giữ lá theo cửa hay trả lá về deck.
- **Ba vùng sảnh** cần chốt là tiêu chí nghiệm thu riêng hay chỉ cần giữ Speed khi đi trong sảnh. [Bàn giao Tuần 1](HANDOFF_MEMBER_A_WEEK1.md) ghi ba vùng có tên riêng. Scene hiện tại ghi nhận một vùng Foyer và di chuyển trong sảnh vẫn giữ Speed.
