# Kiến trúc
- NetCafe.WinForms: Presentation (Form, sự kiện, hiển thị). MainForm nhúng từng màn hình vào portal.
- NetCafe.Core/Business: CatalogService, SessionService, AuthService; xác thực, kiểm tra dữ liệu, transaction.
- NetCafe.Core/DataAccess: CafeDbContext, entity, EF Core Code First, khóa ngoại Restrict.
- Room 1-n Computer, Computer 1-n PlaySession, Customer 1-n PlaySession (nullable), Staff 1-n PlaySession/Invoice; ProductCategory 1-n Product; PlaySession 1-n ServiceLine; Product 1-n ServiceLine; PlaySession 1-0..1 Invoice. SeedMarker tránh tạo lại dữ liệu mẫu đã xóa.
- Unique: tên phòng, mã máy, tên loại, tên sản phẩm, username, ActiveComputerId (null khi đóng phiên), Invoice.PlaySessionId.
- Transaction Serializable: mở phiên, gọi món (ServiceLine + Product.Stock), giao món, thanh toán (Invoice + PlaySession), nhập kho, xóa sản phẩm/phòng/máy/loại. Không xóa lịch sử hóa đơn; giá món được lưu snapshot.
- CSDL mới quanlyquannet_v2; không migrate hoặc xóa V1.
