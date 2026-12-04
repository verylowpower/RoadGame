# Ghi chú bàn giao phiên làm việc - Dự án RoadGame

## 1. Mục tiêu (Goal)
Phát triển game xây đường trên Unity 3D (URP) tại workspace f:/UnityProject/RoadGame theo vòng lặp gameplay:
- Khởi đầu có 1 căn nhà tại (0, 0), sau đó tự động random spawn thêm 1 căn nhà trong phạm vi bán kính quy định.
- Người chơi kéo chuột lắp đường nối giữa các căn nhà trên lưới.
- Khi nối thông đường, phương tiện bắt đầu lưu thông qua lại giữa các nhà đã kết nối.
- Sau khi nối xong nhà mới, hệ thống tiếp tục random spawn thêm nhà mới trong phạm vi nhất định và lặp lại vòng chơi.

Quy tắc làm việc bắt buộc với AI:
- Người dùng tự code hoàn toàn. AI đóng vai trò lên kế hoạch, giải thích khái niệm, review lỗi và hỗ trợ khi được yêu cầu (không tự ý sửa hay viết code gameplay thay trừ khi người dùng bảo).
- Quy tắc mới quan trọng: Từ lần sau KHÔNG gợi ý hẳn code (không viết sẵn đoạn code mẫu hay code đáp án). Chỉ gợi ý hướng đi, phân tích vấn đề và cách tư duy để người dùng tự viết code.
- Định dạng tài liệu ghi chú và kế hoạch: hạn chế ký tự đặc biệt (không dùng bảng markdown, mermaid, emoji hay ký hiệu trang trí).

## 2. Trạng thái hiện tại (Current status)
Tài liệu kế hoạch 5 Phase nằm tại f:/UnityProject/RoadGame/plan.md.
Cấu trúc thư mục thực tế trong Assets gồm 1.Scenes, 2.Script và 3.Prefab.

Đã hoàn thành:
- Phase 1 (Nền tảng Grid):
  - Assets/2.Script/Grid/CellData.cs: Đã định nghĩa enum CellType (Empty, House, Road) và class CellData (type, house, roadTile, GridPos).
  - Assets/2.Script/Grid/GridManager.cs: Đã hoàn thiện Dictionary<Vector2Int, CellData>, WorldToGrid, GridToWorld, IsCellEmpty, GetNeighbor4, SetCell(pos, type, house = null, roadTile = null), GetCell và OnDrawGizmos vẽ lưới 21x21 kèm tô màu ô.
- Phase 2 (Spawn Nhà và quy tắc phạm vi):
  - Assets/3.Prefab/House.prefab: Prefab nhà tạm đã tạo.
  - Assets/2.Script/House/House.cs: Đã hoàn thiện GridPos, IsConnected, HasSpawnedSuccessor và Init.
  - Assets/2.Script/House/HouseSpawner.cs: Đã hoàn thiện SpawnedHouses, SpawnHouseAt, TryFindValidSpawnCell (có kiểm tra bán kính, ô trống, khoảng cách tối thiểu giữa các nhà và tự mở rộng bán kính tối đa 5 lần), SpawnHouseNear, SpawnInitialHouses và Start.
- Phase 3 Chặng 3.1 (Kéo chuột đặt và xóa đường):
  - Assets/3.Prefab/Road.prefab: Prefab đường tạm đã tạo.
  - Assets/2.Script/Road/RoadTile.cs: Đã có bản cơ bản lưu GridPos và Init (phần Bitmask auto-tile hoãn sang Phase 5).
  - Assets/2.Script/Road/RoadBuilder.cs: Đã hoàn thiện TryGetMouseToGrid (New Input System Mouse.current kết hợp Plane raycast y = 0), Update (nhánh loại trừ đặt và xóa), PlaceRoad (đặt đường, cập nhật GridManager và phát OnRoadChanged), RemoveRoad (lấy CellData qua GetCell, kiểm tra loại ô Road, hủy GameObject của roadTile, dọn ô về Empty qua SetCell, phát OnRoadRemoved và OnRoadChanged), và đã gắn kiểm thử thành công trên scene Assets/1.Scenes/Propotype.unity.

Chưa làm:
- Phase 3 Chặng 3.2: Assets/2.Script/Traffic/Pathfinder.cs (BFS kiểm tra nối thông nhà).
- Phase 3 Chặng 3.3: Assets/2.Script/Core/GameManager.cs (lắng nghe sự kiện đặt đường để đánh dấu Connected và spawn nhà mới).
- Phase 4: Tìm đường FindPath, TrafficManager, Vehicle.
- Phase 5: Hoàn thiện (Bitmask auto-tile cho RoadTile, camera top-down, hiệu ứng, tối ưu).

## 3. Các quyết định quan trọng và lý do (Key decisions and why)
- Kiến trúc Grid-based Top-Down dùng Vector2Int quy đổi sang 3D theo (x * cellSize, 0, y * cellSize): Dễ snap đường, kiểm tra ô trống, chạy BFS hoặc A* và mở rộng auto-tile 4-bit Bitmask.
- Dùng Dictionary với key Vector2Int và value CellData trong GridManager: Cho phép bản đồ mở rộng vô hạn ra 4 phía.
- CellData là class (không phải struct): Dễ lưu tham chiếu trực tiếp tới House và RoadTile để phục vụ xóa đường và kiểm tra kết nối.
- Giữ thứ tự tham số trong GridManager.SetCell là (pos, type, House house = null, RoadTile roadTile = null): Tránh làm lỗi lời gọi 3 tham số hiện có trong HouseSpawner.cs.
- GetNeighbor4 trả về 4 hướng cố định theo thứ tự up, right, down, left (North, East, South, West): Để khớp sẵn thứ tự khi làm 4-bit Bitmask ở giai đoạn sau.
- Dùng New Input System (UnityEngine.InputSystem với Mouse.current) kết hợp Plane(Vector3.up, Vector3.zero) raycast: Tương thích sẵn với package cài trong project và không cần collider sàn.
- Chống exploit và chống kẹt (soft-lock):
  - Mỗi House có cờ HasSpawnedSuccessor để tránh xóa đường rồi nối lại làm spawn nhà vô hạn.
  - Giữ minDistanceBetweenHouses từ 2 trở lên để luôn chừa chỗ đặt đường.
  - Pathfinder.FindPath chỉ đi qua ô Road (House chỉ là điểm đầu và điểm cuối) để xe không chạy xuyên nhà trung gian.
- Tách làn 2 chiều cho xe (Phase 4): Dịch waypoint sang phải hướng đi bằng Vector3.Cross(Vector3.up, dir).normalized * laneOffset.
- Hoãn 4-bit Bitmask auto-tile của RoadTile sang sau: Ưu tiên chạy thông vòng lặp gameplay Phase 3 bằng khối đường đơn giản trước.
- Tên sự kiện hiện tại trong RoadBuilder là OnRoadChanged và OnRoadRemoved (lưu ý khi kết nối với GameManager và TrafficManager sau này).

## 4. Các hướng đã loại bỏ và lý do (Ruled out)
- AI tự viết code thay hoặc gợi ý sẵn đoạn code mẫu hoàn chỉnh: Loại bỏ vì người dùng muốn tự rèn tư duy lập trình và tự viết toàn bộ code.
- Legacy Input (Input.GetMouseButton): Loại bỏ vì project dùng New Input System.
- Mảng 2D kích thước cố định cho Grid: Loại bỏ vì khó mở rộng vô hạn khi thành phố phát triển.
- Dùng struct cho CellData: Loại bỏ để tránh bất tiện khi cập nhật trạng thái và lưu tham chiếu object.
- Cho pathfinding đi xuyên qua ô House trung gian: Loại bỏ để tránh xe chạy cắt ngang qua nhà khác.

## 5. Bước tiếp theo ngay lập tức (Immediate next step)
Triển khai Chặng 3.2 và Chặng 3.3 để hoàn thành vòng lặp Phase 3 (chỉ hướng dẫn tư duy, không viết sẵn code cho người dùng):
1. Tạo Assets/2.Script/Traffic/Pathfinder.cs (giữ tham chiếu GridManager).
2. Viết logic BFS kiểm tra một căn nhà chưa nối (IsConnected == false) đã nối thông tới ít nhất một căn nhà đang Connected hay chưa (dùng Queue<Vector2Int>, HashSet<Vector2Int> để tránh duyệt lặp, lấy 4 ô kề bằng GridManager.GetNeighbor4, duyệt qua ô Road và dừng trả về true khi gặp nhà khác đang IsConnected == true).
3. Tạo Assets/2.Script/Core/GameManager.cs lắng nghe RoadBuilder.OnRoadChanged, duyệt danh sách HouseSpawner.SpawnedHouses, cập nhật IsConnected = true cho nhà vừa nối thông và nếu HasSpawnedSuccessor == false thì bật thành true rồi gọi HouseSpawner.SpawnHouseNear để sinh nhà tiếp theo.
4. Gắn Pathfinder và GameManager vào scene Assets/1.Scenes/Propotype.unity để kiểm thử trọn vòng lặp Phase 3 (nối Nhà 1 với Nhà 2 sinh ra Nhà 3, nối tiếp sinh Nhà 4).
