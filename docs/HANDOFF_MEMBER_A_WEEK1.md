# Bàn giao Tuần 1 — thành viên A

**Người bàn giao**

Thái Văn Quý — thành viên A, Lead Core & Map.

## Phạm vi Tuần 1

- Snap cửa theo mốc 7 m từ tâm phòng đến ngưỡng cửa.
- Player đi giữa `FoyerZone`, `EntranceHallZone` và `GrandHallZone` mà không bị trừ Speed.
- Xử lý cửa cụt hai chiều, kiểm tra cả cửa của phòng mới và cửa của phòng đã đặt. Khi bịt cửa, hệ thống hiển thị sprite tường, tắt trigger khám phá và bật collider chặn.

## Tích hợp bàn giao của C

Thành viên C bàn giao bốn prefab `Room_Foyer`, `Room_Library`, `Room_Kitchen` và `Room_WineCellar` trong commit `27fda1c`. Thành viên A chọn lọc prefab và các tài sản phụ thuộc để tích hợp vào `Game.unity`, đồng thời kiểm tra mối ghép và giữ cơ chế cửa cụt cùng ba vùng sảnh an toàn. Foyer là phòng xuất phát. Ba phòng còn lại được gán vào các lá bài tương ứng.

## Kết quả đã xác nhận

- Cả bốn `PlacementBounds` đều có kích thước 14 × 14 m. Hướng cửa khớp bảng bàn giao. Foyer mở Bắc, Đông và Tây. Library mở Bắc và Nam. Kitchen mở Đông và Nam. WineCellar mở Bắc và Tây.
- Lần kiểm tra sau import không phát hiện Missing Reference trong `Game.unity` và bốn prefab. Kiểm tra GUID trong `Assets` không phát hiện trùng.
- Trong Play Mode, đã ghép Library ở phía Bắc, Kitchen ở phía Đông và WineCellar ở phía Tây của Foyer. Tâm phòng mới cách ngưỡng 7 m và hai ngưỡng cửa trùng vị trí. Player đi qua và quay lại ở cả ba mối ghép bằng input WASD qua Unity Input System.
- Bộ kiểm thử sau tích hợp đạt **99 pass, 0 fail**. Log nằm tại `D:\HauntedMansion-week1-handoff-20261109-140549Z.log`. Kết quả này có trước đợt chỉnh hình tường/cửa thủ công hiện tại. Bộ kiểm thử chưa được chạy lại sau đợt chỉnh hình.

## Trạng thái chỉnh hình tường và cửa

Trong bản đang chỉnh ở máy, tilemap tường của `Room_Foyer` dùng `Wall_DeadEnd_Flat` và các đối tượng `DoorVisual` tham chiếu sprite `Door_Gothic_Closed`. Các chỉnh sửa dùng lại sprite có sẵn để phân biệt tường gạch và cửa Gothic. Phần chỉnh này cùng palette `Foyer_Walls` và tile `Wall_DeadEnd_Flat` đang nằm ngoài commit bàn giao.

`Room_Library`, `Room_Kitchen` và `Room_WineCellar` có thay đổi tile tường trong bản đang chỉnh. Việc chỉnh hình tường và cửa đồng bộ ở ba prefab này chưa được xác nhận.

## Việc còn kiểm tra

- Chơi toàn bộ luồng với sáu lá bài prototype.
- Quan sát hình cửa trong Game view khi cửa mở và khi bịt thành tường.
- Chạy lại Play Mode và bộ kiểm thử sau khi hoàn thiện chỉnh hình.

## Commit triển khai

- `5ddc656` — cơ chế và hình tường bịt cửa cụt của A.
- `d00d68a` — tích hợp chọn lọc bốn prefab do C bàn giao và các tài sản phụ thuộc.
