# Kế hoạch code game RoadGame (Unity 3D URP)

Ghi chú nền tảng:
- Project Unity 3D URP, đã cài sẵn New Input System (InputSystem_Actions.inputactions).
- Kiến trúc đề xuất: Grid-based Top-Down. Mọi nhà, đường và tìm đường dùng tọa độ lưới Vector2Int, sau đó quy đổi sang 3D theo công thức (x * cellSize, 0, y * cellSize).

## 1. Luồng gameplay chính (Core Loop)

1. Khởi tạo game: Spawn Nhà 1 tại (0, 0).
2. Tự động random spawn Nhà 2 trong phạm vi từ minRadius đến maxRadius.
3. Người chơi kéo chuột lắp đường trên lưới.
4. Mỗi khi đặt đường, hệ thống kiểm tra xem nhà chưa nối đã thông tới nhà khác chưa (dùng BFS).
5. Khi đã nối thành công:
   - Đánh dấu nhà đó là Connected.
   - Kích hoạt hoặc spawn phương tiện lưu thông giữa các nhà đã nối.
   - Random spawn thêm 1 nhà mới trong phạm vi hợp lệ.
6. Lặp lại từ bước 3.

## 2. Cấu trúc thư mục và Script (Assets/2.Script/)

- Core/GameManager.cs: Điều phối luồng game, nhận sự kiện nối đường để gọi spawn nhà và kích hoạt xe.
- Grid/GridManager.cs: Quản lý các ô lưới, quy đổi WorldToGrid và GridToWorld, kiểm tra ô trống.
- Grid/CellData.cs: Lưu trạng thái 1 ô (Empty, House, Road) và tham chiếu tới House hoặc RoadTile.
- House/House.cs: Đại diện 1 căn nhà, lưu GridPos, IsConnected, HasSpawnedSuccessor.
- House/HouseSpawner.cs: Tìm ô hợp lệ trong bán kính từ minRadius đến maxRadius và spawn nhà mới.
- Road/RoadBuilder.cs: Đọc input chuột (New Input System), raycast xuống mặt phẳng y = 0 để đặt hoặc xóa đường.
- Road/RoadTile.cs: Cập nhật hình dạng và góc xoay ô đường theo 4 ô hàng xóm (Bitmask).
- Traffic/Pathfinder.cs: Chạy BFS để kiểm tra kết nối và tìm đường ngắn nhất cho xe.
- Traffic/TrafficManager.cs: Quản lý danh sách xe, phân công lộ trình cho xe chạy qua lại giữa các nhà đã nối.
- Traffic/Vehicle.cs: Di chuyển mượt theo danh sách điểm (waypoints), xoay đầu xe, xử lý khi đường bị xóa.

## 3. Kế hoạch triển khai từng Phase

### Phase 1: Nền tảng Grid (GridManager, CellData) - Đã hoàn thành
Mục tiêu: Có hệ tọa độ lưới ổn định và nhìn thấy được trong Scene View.

Công việc:
1. Tạo enum CellType gồm Empty, House, Road.
2. Trong GridManager, dùng Dictionary với key Vector2Int và value CellData để map có thể mở rộng vô hạn ra 4 phía.
3. Viết các hàm cơ bản:
   - WorldToGrid(Vector3 worldPos) trả về Vector2Int.
   - GridToWorld(Vector2Int gridPos) trả về Vector3 tâm ô với y = 0.
   - IsCellEmpty(Vector2Int pos).
   - GetNeighbor4(Vector2Int pos) trả về 4 ô Trên, Phải, Dưới, Trái.
4. Viết OnDrawGizmos() để vẽ lưới và tô màu theo trạng thái ô giúp dễ debug.

Điều kiện xong Phase 1:
- Nhập hoặc click tọa độ bất kỳ ra đúng ô lưới, Gizmos hiển thị chuẩn.

### Phase 2: Spawn Nhà và quy tắc phạm vi (House, HouseSpawner) - Đã hoàn thành
Mục tiêu: Bắt đầu game có Nhà 1 và tự động spawn Nhà 2 trong phạm vi quy định.

Công việc:
1. Tạo Prefab nhà tạm bằng Cube.
2. Trong House, tạo các biến:
   - Vector2Int GridPos.
   - bool IsConnected.
   - bool HasSpawnedSuccessor để tránh việc xóa đường rồi nối lại làm spawn nhà vô hạn.
3. Trong HouseSpawner, cấu hình tham số:
   - minSpawnRadius (ví dụ 3).
   - maxSpawnRadius (ví dụ 7).
   - minDistanceBetweenHouses (ví dụ 2, để luôn chừa chỗ lắp đường).
   - maxAttempts (ví dụ 50).
4. Viết hàm SpawnInitialHouses():
   - Đặt Nhà 1 tại (0, 0), gán IsConnected = true và HasSpawnedSuccessor = true.
   - Gọi SpawnHouseNear tại (0, 0) để tạo Nhà 2 với IsConnected = false.
5. Viết thuật toán TryFindValidSpawnCell(Vector2Int center):
   - Random vị trí trong bán kính từ minSpawnRadius đến maxSpawnRadius.
   - Ô hợp lệ khi IsCellEmpty(pos) là true và khoảng cách tới mọi nhà đã có lớn hơn hoặc bằng minDistanceBetweenHouses.
   - Nếu thử hết maxAttempts mà không tìm được, tăng tạm maxSpawnRadius thêm 2 rồi tìm lại.

Điều kiện xong Phase 2:
- Bấm Play luôn xuất hiện 2 nhà không đè nhau, khoảng cách nằm đúng trong phạm vi đã cấu hình.

### Phase 3: Lắp đường và phát hiện nối thông (RoadBuilder, RoadTile, Pathfinder) - Đang triển khai (đã xong Chặng 3.1)
Mục tiêu: Kéo chuột đặt đường, tự động phát hiện khi nhà mới đã nối thông và spawn thêm nhà.

Công việc:
1. Input đặt đường trong RoadBuilder (Đã hoàn thành và đã kiểm thử trên scene):
   - Dùng Plane(Vector3.up, Vector3.zero) kết hợp Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue()) để lấy vị trí chuột trên mặt đất.
   - Giữ chuột trái và kéo để đặt đường liên tục vào các ô Empty.
   - Chuột phải để xóa đường.
2. Auto-tile đường trong RoadTile bằng 4-bit Bitmask (Đã có RoadTile cơ bản, hoãn phần Bitmask sang Phase 5):
   - Gán trọng số 4 hướng: North = 1, East = 2, South = 4, West = 8.
   - Cộng tổng các hướng có Road hoặc House.
   - Dựa vào giá trị từ 0 đến 15 để chọn mesh và góc xoay (đường cụt, thẳng, cua, ngã 3, ngã 4).
3. Kiểm tra kết nối trong Pathfinder (Chặng 3.2 - Tiếp theo):
   - Mỗi khi đặt hoặc xóa đường, RoadBuilder phát sự kiện OnRoadChanged (và đã có sẵn OnRoadRemoved cho Phase 4).
   - Chạy BFS từ các nhà có IsConnected bằng false, đi qua các ô Road và House.
   - Nếu chạm được vào ít nhất 1 nhà đang Connected:
     - Đổi IsConnected thành true.
     - Nếu HasSpawnedSuccessor đang là false thì đặt thành true và bắn sự kiện OnNewHouseConnected(house).
4. Nối vòng lặp mở rộng (Chặng 3.3 - Chưa làm):
   - GameManager lắng nghe OnNewHouseConnected và gọi HouseSpawner.SpawnHouseNear(house.GridPos) để spawn nhà tiếp theo.

Điều kiện xong Phase 3:
- Kéo đường nối Nhà 1 và Nhà 2 thì log Connected và Nhà 3 tự động xuất hiện. Nối tiếp Nhà 3 thì ra Nhà 4.

### Phase 4: Phương tiện lưu thông (Pathfinder, TrafficManager, Vehicle)
Mục tiêu: Khi có từ 2 nhà nối thông trở lên, xe tự chạy qua lại mượt mà.

Công việc:
1. Tìm đường trong Pathfinder.FindPath:
   - Dùng BFS (hoặc A*) từ startHouse.GridPos đến targetHouse.GridPos.
   - Trả về danh sách các ô Vector2Int đi qua.
   - Chỉ cho phép đi qua ô Road; ô House chỉ là điểm bắt đầu và điểm kết thúc để xe không chạy xuyên qua nhà thứ 3.
2. Di chuyển xe trong Vehicle:
   - Đổi danh sách Vector2Int thành danh sách Vector3 waypoints.
   - Để xe 2 chiều không đâm xuyên nhau, dịch mỗi waypoint sang bên phải hướng đi một đoạn nhỏ:
     right = Vector3.Cross(Vector3.up, dir).normalized
     offsetPos = pos + right * laneOffset (ví dụ laneOffset = cellSize * 0.2f).
   - Trong Update(): dùng Vector3.MoveTowards để di chuyển và Quaternion.Slerp để xoay đầu xe.
   - Khi đến đích, gọi callback OnReachedDestination cho TrafficManager.
3. Điều phối xe trong TrafficManager:
   - Khi có từ 2 nhà Connected trở lên, spawn số xe tương ứng (ví dụ mỗi nhà nối xong thêm 1 xe).
   - Khi 1 xe tới Nhà B, chọn ngẫu nhiên 1 nhà khác có đường đi tới từ B, tìm đường mới và cho chạy tiếp.
   - Xử lý khi xóa đường: lắng nghe sự kiện OnRoadRemoved(pos). Nếu ô bị xóa nằm trong lộ trình còn lại của xe thì tìm lại đường từ ô hiện tại; nếu không còn đường thì despawn xe.

Điều kiện xong Phase 4:
- Nối Nhà 1 và 2 thấy xe chạy qua lại liên tục. Nối thêm Nhà 3 thấy xe chạy sang Nhà 3. Xóa đường giữa chừng không gây lỗi hoặc kẹt xe.

### Phase 5: Hoàn thiện (Polish)
Làm sau khi 4 Phase trên chạy ổn định:
- Auto-tile đường trong RoadTile bằng 4-bit Bitmask (North = 1, East = 2, South = 4, West = 8).
- Camera Top-Down: Di chuyển bằng WASD hoặc kéo chuột giữa, zoom bằng con lăn chuột.
- Phản hồi hình ảnh: Hiệu ứng scale khi nhà mới spawn, dấu hiệu báo nhà chưa được nối đường.
- Tối ưu: Object Pooling cho Vehicle khi thành phố lớn.
- Giao thông nâng cao (tùy chọn): Raycast phía trước mũi xe để xe sau tự giảm tốc hoặc dừng chờ xe trước.

## 4. Các lỗi hay gặp cần tránh

1. Xe chạy xuyên nhà: Trong FindPath, chỉ duyệt qua ô Road, chỉ chấp nhận ô House ở điểm đầu và điểm cuối.
2. Bị kẹt không có chỗ đặt đường: Luôn giữ minDistanceBetweenHouses từ 2 trở lên.
3. Lỗi Input System: Project đang dùng New Input System, nên dùng UnityEngine.InputSystem (Mouse.current hoặc InputSystem_Actions) thay vì Input.GetMouseButton cũ.
4. Tách logic khỏi hiển thị: Giữ GridManager và Pathfinder là dữ liệu thuần Vector2Int để sau này dễ thay đổi model 3D và thêm luật mới.
