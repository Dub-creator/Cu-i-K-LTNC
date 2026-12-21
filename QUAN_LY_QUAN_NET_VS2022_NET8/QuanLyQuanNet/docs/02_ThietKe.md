# Đặc tả và thiết kế hệ thống

## Mục đích
Hỗ trợ nhân viên quản lý trạng thái máy, thời gian chơi, khách hàng, dịch vụ và doanh thu tại một quán net. Giảm sai sót khi tính tiền và ghi chép.

## Mô hình ba tầng
Presentation (`NetCafe.WinForms`: Form, sự kiện Click, DataGridView) → Business (`NetCafe.Core/Business`: kiểm tra nghiệp vụ, tính phí, điều phối giao tác) → DataAccess (`NetCafe.Core/DataAccess`: DbContext, entity, mapping EF Core) → MySQL. UI gọi service qua DI; service dùng IDbContextFactory để mỗi thao tác có context riêng. Program đăng ký DI; không khởi tạo DbContext trong Form.

## ERD dạng văn bản
```
Room 1 ─── n Computer 1 ─── n PlaySession 1 ─── n ServiceLine n ─── 1 Product
                                  │
Customer 0..1 ────────────────────┤
Staff 1 ──────────────────────────┤
                                  └── 0..1 Invoice ─── n:1 Staff
```
Một khách có nhiều phiên; khách vãng lai thì CustomerId null. Một phiên có tối đa một hóa đơn. `ActiveComputerId` là chỉ mục duy nhất, bằng ComputerId khi phiên mở và null khi kết thúc, chống mở hai phiên trên cùng máy. Không xóa vật lý khách/phòng/dịch vụ trong UI để giữ tham chiếu. Lưu giá giờ tại lúc mở phiên và đơn giá/tên món tại lúc gọi để không làm thay đổi tiền đã ghi khi đổi giá danh mục. Tên máy/khách trong báo cáo lấy từ dữ liệu hiện tại, không phải snapshot tên lịch sử.

## Nghiệp vụ và transaction
- Mở phiên: đọc máy và phòng, kiểm tra trạng thái, khách hoạt động, không có phiên đang mở; thêm PlaySession. Transaction Serializable + unique index.
- Gọi dịch vụ: kiểm tra phiên còn mở, dịch vụ đang bán, tồn kho đủ; UPDATE Product.Stock, INSERT ServiceLine; SaveChangesAsync + CommitAsync. Khi lỗi, transaction không commit và dispose sẽ rollback.
- Thanh toán: lấy phiên và các dòng dịch vụ; `phút = max(1, ceil((kết thúc - bắt đầu).TotalMinutes))`, `tiền giờ = round(phút × giá giờ / 60)`; tổng = tiền giờ + tổng số lượng × đơn giá. UPDATE PlaySession (EndedAt, ActiveComputerId = null), INSERT Invoice; cùng transaction Serializable. Unique index trên Invoice.PlaySessionId tránh hóa đơn trùng. Trạng thái máy được suy ra từ phiên mở, bảo trì và phòng hoạt động, không lưu trùng cột trạng thái.
- Nhập kho: tăng tồn kho trong transaction; không có chứng từ nhập kho riêng trong phạm vi demo.

## Công nghệ
.NET 8, C# 12, Windows Forms, EF Core 8.0.13, Pomelo MySQL 8.0.3, Microsoft.Extensions.DependencyInjection. Code First dùng EnsureCreated, chưa có migration. Async/await cho truy vấn, lưu dữ liệu và giao tác. Password admin lưu PBKDF2 có salt, không lưu plaintext trong DB. Dữ liệu ví dụ phục vụ thử nghiệm.
