# Group9_LTNC — NET CAFE PORTAL V3 (Tài khoản khách & máy trạm)

**Mới:** Chuột phải vào máy để mở khách vãng lai, thanh toán, mở hoặc sao chép link đăng nhập khách. Menu Tài khoản khách cho phép tạo, khóa/mở khóa và đặt lại mật khẩu. Máy khách đăng nhập qua trình duyệt, hệ thống tự mở phiên. Bảng máy trạm cập nhật dữ liệu tự động khoảng 5 giây. Đã chỉnh hai nhãn bị cắt ở màn hình Phiên chơi. Giữ nguyên 2 project và database V2, tự thêm bảng MemberAccounts (sao lưu database trước khi nâng cấp). Mặc định demo localhost; LAN dùng HTTPS theo hướng dẫn.

**Hướng dẫn V3:** [docs/05_TaiKhoan_MayTram.md](docs/05_TaiKhoan_MayTram.md). Cần thêm ASP.NET Core Runtime 8 (có trong .NET 8 SDK). Bản dưới đây mô tả các chức năng V2 được giữ lại; phần nào xung đột thì ưu tiên hướng dẫn V3.

# Group9_LTNC – Quản lý quán net (Layout V2.1)

Bản đóng gói cập nhật LoginForm.cs: các hàng tự điều chỉnh theo font/DPI, nhãn tài khoản và mật khẩu có khoảng cách riêng. Mở **Group9_LTNC.sln**. Database vẫn là `quanlyquannet_v2`; bản giải nén mới có thể yêu cầu nhập lại mật khẩu MySQL. Không sao chép file cấu hình chứa mật khẩu vào Git.

Kiểm tra phát hành: cấu trúc ZIP, đường dẫn solution/project và script đã được kiểm tra; chưa biên dịch hoặc kiểm chứng giao diện trên Windows/MySQL.

# NET CAFE PORTAL 2.0
Đồ án Lập trình nâng cao — C# WinForms, .NET 8, Visual Studio 2022, MySQL 8, EF Core Code First, DI, async/await, transaction. Hai project, kiến trúc Three-layer. Giao diện tham khảo GCafe Portal và Billing Classic do nhóm cung cấp; đây là phần mềm độc lập, không kết nối GCafe thật.

## 1. Chạy lần đầu
1. Giải nén vào thư mục mới (không ghi đè bản V1). Mở Group9_LTNC.sln bằng Visual Studio 2022 có workload .NET desktop development và .NET 8 SDK. Chọn NetCafe.WinForms làm Startup Project.
2. Bật dịch vụ MySQL (thường MySQL80). Restore NuGet packages, Build Solution, F5.
3. Nếu chưa cấu hình, cửa sổ MySQL xuất hiện. Điền server localhost, port 3306, tài khoản root, mật khẩu MySQL đã cài. Database mặc định **quanlyquannet_v2** (không dùng database V1). Bấm Kiểm tra & lưu. Tài khoản MySQL phải có quyền tạo database/bảng, đọc ghi; kiểm thử cần thêm quyền DROP database riêng. Mật khẩu cấu hình được lưu trong appsettings.local.json ở thư mục output (không commit file này).
4. Chờ thông báo MySQL đã kết nối rồi đăng nhập ứng dụng: admin / Admin123! (mật khẩu ứng dụng khác mật khẩu MySQL). Đây là tài khoản demo, không dùng mặc định trong triển khai thật.
5. Muốn đổi mật khẩu MySQL/cấu hình: tắt app, chạy CAU_HINH_LAI_MYSQL.bat hoặc sửa appsettings.json và xóa appsettings.local.json cũ ở thư mục bin\\Debug\\net8.0-windows. Không chia sẻ mật khẩu. Database V2 được tạo mới vì schema có thêm bảng loại sản phẩm và trạng thái giao món; không tự migrate dữ liệu V1. V3 thêm bảng tài khoản vào database V2.

## 2. Giao diện và sử dụng
- Máy trạm & phòng: bảng trạng thái xanh dương đang chơi, xanh lá trống, cam bảo trì/phòng đóng. Có 20 máy mẫu, 3 nhóm thường/VIP/thi đấu. Tìm/lọc, thêm/sửa/xóa máy, phòng; thời gian, tiền tạm tính và trạng thái đồng bộ khoảng 5 giây một lần. Bấm Làm mới để đồng bộ thủ công. Không có điều khiển PC khách từ xa.
- Kho & dịch vụ: tab Order chờ, Tổng quan kho, Loại sản phẩm, Khách hàng. Tạo loại mới bằng Thêm mới → nhập tên → Lưu loại. Chọn dòng để sửa → Lưu. Xóa loại chỉ khi không còn sản phẩm thuộc loại. Để thêm món: chọn Tổng quan kho → Thêm mới → nhập tên, loại, giá, tồn đầu → Lưu sản phẩm. Chọn dòng để sửa tên, loại, giá, trạng thái; tồn kho được cập nhật qua Nhập kho, không ghi đè bằng tồn kho cũ. Xóa sản phẩm chưa bán là xóa thật; sản phẩm đã có giao dịch chuyển Ngừng bán để bảo toàn hóa đơn. Nếu đang lọc danh mục, chọn Tất cả loại để thấy mọi sản phẩm. Tên rỗng, trùng tên, giá âm, số lượng nhập sai đều bị chặn.
- Phiên chơi & thanh toán: chọn máy trống và khách → Mở phiên chơi; chọn phiên trong bảng → chọn món và số lượng → Gọi dịch vụ. Qua Kho & dịch vụ / Order chờ → chọn order → Đã giao món. Trở lại Phiên chơi & thanh toán, chọn phiên → Thanh toán. Không thanh toán khi còn món chờ giao. Tính giờ theo phút làm tròn lên, tối thiểu 1 phút; tiền làm tròn đến đồng. Giá giờ và giá món được chốt khi mở phiên/đặt món.
- Hóa đơn & doanh thu: chọn khoảng ngày, bấm Thống kê. Dữ liệu thật lưu MySQL; không có chức năng nạp tiền trả trước, game server, điều khiển máy khách hoặc đồng bộ GCafe.

## 3. Kiểm thử tự động (quan trọng)
Sau khi mở ứng dụng và cấu hình MySQL thành công, đóng app rồi chạy `KIEM_THU_TU_DONG.bat`. Script build solution, chạy cùng các business service mà WinForms gọi, ghi KET_QUA_KIEM_THU.txt (PASS/FAIL). Test tự tạo database ngẫu nhiên `netcafe_test_<guid>` và dọn database đó cuối bài test; không thao tác database chính. Nếu build/test lỗi, gửi nội dung lỗi và file kết quả cho người sửa. Không chạy test trên hệ thống sản xuất. Các ca test dừng tại lỗi đầu tiên; những ca chưa chạy không được tính PASS.

Bộ test bao gồm đăng nhập đúng/sai, CRUD loại/sản phẩm/máy/phòng/khách, tên trùng, dữ liệu sai, nhập kho, xóa an toàn, mở phiên, từ chối order quá tồn, transaction, giao món, hóa đơn và trả máy. Xem docs/03_KiemThu.md để test giao diện thực tế sau khi integration test thành công.

## 4. Trạng thái kiểm chứng
Đã rà soát mã và kiểm tra cấu trúc XML/JSON, cân bằng dấu ngoặc C# và nội dung ZIP bằng công cụ tĩnh. Lệnh dotnet build đã thử nhưng môi trường Linux tạo file không có dotnet (exit 127), không có Windows/MySQL server; do đó CHƯA có kết quả build, chạy WinForms hay integration test. File KET_QUA_KIEM_THU.txt chỉ được sinh từ lần chạy trên máy Windows; không có kết quả PASS giả. Không cam kết chưa còn lỗi runtime. Nhóm cần chạy script và kiểm thử UI.

## 5. Khi lỗi
NETSDK1045: cài SDK .NET 8. Access denied: kiểm tra tài khoản/mật khẩu MySQL. Unable to connect: bật dịch vụ MySQL, kiểm tra port. NuGet restore lỗi: kiểm tra mạng và nuget.org. Nếu schema khác, dùng database mới không chứa dữ liệu cần giữ. Không xóa database của nhóm để thử sửa lỗi.
