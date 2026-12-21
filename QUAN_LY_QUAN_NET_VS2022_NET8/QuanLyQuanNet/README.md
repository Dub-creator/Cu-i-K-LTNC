# NET CAFE MANAGER — Quản lý quán net
Đồ án cuối kỳ Lập trình nâng cao | Ứng dụng Windows Forms, C#, .NET 8, MySQL 8, EF Core Code First, Dependency Injection, async/await và transaction.

## 1. Mở project và chạy trên Windows
1. Giải nén ZIP vào thư mục ví dụ `D:\DoAn\QuanLyQuanNet`. Không mở trực tiếp từ trong ZIP.
2. Trong Visual Studio Installer, kiểm tra workload **.NET desktop development** và **.NET 8 SDK**. Dùng Visual Studio 2022 đã cập nhật. Bản này chọn .NET 8 giống bản đồ án điện thoại gần nhất.
3. Bật MySQL Server 8 (dịch vụ MySQL80 hoặc tên đã cài). Nếu dùng MySQL Workbench, thử đăng nhập `root` trước.
4. Mở `QuanLyQuanNet.sln` bằng Visual Studio 2022. Đợi NuGet restore các package (cần Internet lần đầu). Nếu restore chưa chạy: bấm phải Solution → Restore NuGet Packages.
5. Trong project `NetCafe.WinForms`, mở `appsettings.json`. Thay `CHANGE_ME` bằng mật khẩu MySQL thật; nếu root không có mật khẩu, dùng `Password=;`. Nếu dùng port khác 3306 thì sửa port. Cách an toàn hơn: sao chép file thành `appsettings.local.json` trong cùng thư mục, sửa mật khẩu ở bản local (đã được gitignore). Nếu mật khẩu chứa dấu `;` hoặc ký tự đặc biệt cần dùng quy tắc quote của connection string và escape JSON.
6. Bấm phải `NetCafe.WinForms` → Set as Startup Project. Build → Build Solution. Nhấn F5.
7. Lần đầu ứng dụng gọi `EnsureCreatedAsync()` để tạo database `quanlyquannet` và các bảng từ entity C# (Code First), rồi thêm dữ liệu mẫu. Tài khoản MySQL cần quyền tạo database/bảng và đọc ghi. Không dùng database của cửa hàng điện thoại.
8. Đăng nhập tài khoản ứng dụng `admin`, mật khẩu `Admin123!` (khác mật khẩu MySQL). Tài khoản này dành cho demo trong lớp; không triển khai công khai với mật khẩu mặc định.

**Chú ý:** Nếu dùng `appsettings.local.json` và sau đó xóa file, cần xóa bản local ở thư mục output `bin\Debug\net8.0-windows` trước khi chạy lại. Không đẩy file có mật khẩu MySQL thật lên GitHub. File cấu hình trong ZIP chỉ có placeholder.

## 2. Demo nhanh
- Máy tính & phòng: có 2 phòng, 8 máy mẫu; chọn phòng VIP giá 12.000 đ/h hoặc phòng thường 8.000 đ/h. Tạo phòng/máy, sửa, tìm, lọc trạng thái, bật bảo trì.
- Khách hàng & dịch vụ: tạo khách, tìm theo tên/số điện thoại, thêm món, chỉnh giá, nhập thêm hàng. Ngừng hoạt động thay vì xóa dữ liệu lịch sử.
- Phiên chơi & thanh toán: chọn máy trống, khách vãng lai hoặc khách đã đăng ký → Mở phiên chơi. Chọn dòng phiên → chọn nước/mì và số lượng → Gọi dịch vụ. Bấm cập nhật giờ để tính tiền tạm tính, chọn phiên → Thanh toán. Máy trở lại Trống, hóa đơn được lưu.
- Hóa đơn & doanh thu: chọn khoảng ngày → Thống kê, đối chiếu tiền giờ, tiền dịch vụ, tổng tiền. Thời gian tính theo phút làm tròn lên (tối thiểu 1 phút); tiền giờ làm tròn đến đồng. Không tính VAT, chiết khấu, ví trả trước.

## 3. Kiến trúc và phân công
Solution có đúng 2 project: `NetCafe.Core` (Class Library gồm DataAccess và Business) và `NetCafe.WinForms` (Presentation). Xem `docs/01_PhanCong.md`, `docs/02_ThietKe.md`, `docs/03_KiemThu.md`.

## 4. Nếu gặp lỗi
- `NETSDK1045`: thiếu SDK .NET 8 hoặc VS chưa cập nhật, mở Installer cài SDK/workload. Kiểm tra `dotnet --list-sdks`.
- `Access denied`: sửa username/password MySQL, kiểm tra tài khoản có quyền. Không dùng mật khẩu ứng dụng thay cho mật khẩu MySQL.
- `Unable to connect`: kiểm tra dịch vụ MySQL đang chạy, port và host.
- NuGet restore lỗi: kiểm tra mạng và nguồn nuget.org trong Tools → NuGet Package Manager → Package Manager Settings.
- Database đã tồn tại nhưng khác cấu trúc: đổi tên database sang database mới trong cấu hình. EnsureCreated không nâng cấp schema hiện hữu; không xóa database có dữ liệu thật. Bản này chưa cung cấp EF migration nâng cấp.
- Giao diện được viết bằng C# (không có .Designer.cs), vì vậy chạy F5 để xem màn hình. Có thể chỉnh layout trong các file Form tương ứng.

## 5. Trạng thái bàn giao
Đây là mã nguồn dự án demo, chưa được biên dịch/chạy trên Visual Studio Windows hoặc MySQL thật trong môi trường tạo file. Các thao tác trong checklist là các ca kiểm thử cần chạy, chưa phải kết quả kiểm thử đạt. Nhóm cần build, chạy, sửa lỗi môi trường nếu có, chụp ảnh demo và nắm luồng code trước khi nộp. Phạm vi chỉ quản lý tại quầy, không điều khiển/tắt/mở máy khách từ xa, không quản lý tài khoản Windows trên các PC, không tích hợp thanh toán trực tuyến.
