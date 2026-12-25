# Phân công nhóm 3 thành viên
- A — MachineForm: quản lý phòng, giá giờ, máy trạm, trạng thái bảo trì; thêm, sửa, xóa có kiểm tra quan hệ; tìm/lọc và hiển thị tiền/giờ tạm tính.
- B — CatalogForm: CRUD loại sản phẩm, sản phẩm, khách hàng, nhập kho; xác nhận giao món. Nắm luồng dữ liệu từ UI → CatalogService → EF Core → MySQL.
- C — SessionForm và ReportForm: mở phiên, gọi món, checkout, hóa đơn và thống kê; giải thích transaction, async/await, DI và cách tính phí.
Mỗi thành viên có màn hình quản lý riêng; kiểm tra số dòng code theo cách giảng viên quy định, tự hiểu và có thể giải thích code. Không tính tài liệu hoặc mã kiểm thử là tính năng UI.
