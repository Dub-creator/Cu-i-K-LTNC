# Phân công nhóm 3 thành viên
Tên đề tài: Xây dựng ứng dụng quản lý quán net bằng Windows Forms và MySQL.

| Thành viên | Màn hình phụ trách | Tính năng chính | File |
|---|---|---|---|
| A | Máy tính & phòng | Thêm/sửa phòng và giá giờ; thêm/sửa máy, bảo trì; tìm/lọc trạng thái | MachineForm.cs, CatalogService.cs (Rooms/Computers) |
| B | Khách hàng & dịch vụ | Thêm/sửa/tìm khách; thêm/sửa dịch vụ; nhập kho và ngừng bán | CatalogForm.cs, CatalogService.cs (Customers/Products/Restock) |
| C | Phiên chơi & thanh toán; báo cáo | Mở phiên; gọi dịch vụ; tính phí và thanh toán; tra cứu hóa đơn/doanh thu | SessionForm.cs, ReportForm.cs, SessionService.cs |

Phần chung: LoginForm, MainForm, Ui, Program, CafeDbContext, Entities, AuthService. Mỗi thành viên phải đọc và giải thích phần mã mình phụ trách, tự kiểm thử ít nhất 2 tính năng. Các form quản lý cá nhân có hơn 120 dòng vật lý; giảng viên có thể đếm LOC theo quy tắc khác (không tính comment/dòng trống hoặc khai báo), nên nhóm cần kiểm tra theo tiêu chí cụ thể.

Nhánh Git gợi ý: `feature/a-machines`, `feature/b-catalog`, `feature/c-sessions`, hợp nhất về `main`. Tạo repo mới hoặc nhánh riêng nếu muốn giữ lịch sử đồ án điện thoại; không ghi đè repo cũ.
