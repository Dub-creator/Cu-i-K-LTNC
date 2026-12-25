# V3 — Chuột phải và tài khoản khách

## 1. Chạy thử trên máy quầy (không cần máy thứ hai)
- Sao lưu database `quanlyquannet_v2` trước khi nâng cấp. Giải nén bản mới vào thư mục khác, mở Group9_LTNC.sln, chọn NetCafe.WinForms làm Startup Project, build rồi chạy. Cần .NET 8 SDK, Windows Desktop Runtime và ASP.NET Core Runtime 8 (SDK .NET 8 đã bao gồm runtime). Nếu được hỏi, nhập cấu hình MySQL như bản cũ, giữ tên database. Bản mới tự thêm bảng `MemberAccounts` nếu chưa có; không xóa bảng/dữ liệu cũ. Tài khoản MySQL cần quyền CREATE TABLE.
- Admin đăng nhập như cũ. Chuột phải MAY02 (hoặc máy Trống khác) → Mở máy cho khách vãng lai → xác nhận. Máy chuyển Đang chơi; chuột phải → Kết thúc phiên / thanh toán. Nếu có món chờ giao thì xác nhận giao món trước như bản cũ.
- Vào Tài khoản khách → Tạo khách hàng mới (hoặc chọn hồ sơ khách có sẵn) → họ tên, điện thoại, tên đăng nhập, mật khẩu và nhập lại → Tạo tài khoản. Ví dụ dùng username `khach01`, mật khẩu tự chọn từ 8 ký tự. Username không dấu, 3–50 ký tự; không dùng admin. Mật khẩu băm PBKDF2 có salt, không hiển thị lại mật khẩu. Chọn tài khoản để khóa/mở hoặc nhập mật khẩu mới 2 lần và bấm Đặt lại mật khẩu. Khóa chỉ ngăn phiên mới, không tự dừng phiên hiện tại.
- Quay lại Máy trạm, chuột phải một máy Trống → Mở trang đăng nhập khách (trình duyệt). Trên trình duyệt nhập tài khoản khách vừa tạo. Không cần nhân viên bấm mở phiên. Khi đăng nhập đúng, trang báo Đang chơi và máy quầy tự cập nhật trong khoảng 5 giây. Trang trạng thái có nút cập nhật sau khi thanh toán. Nếu muốn trình bày trên 2 cửa sổ, dùng trình duyệt ở cạnh WinForms.
- Khách thanh toán tại quầy theo thời gian thực tế + dịch vụ; chưa có ví trả trước/nạp tiền. Trang client là cổng đăng nhập web, không khóa Windows, không bật máy vật lý, không quản lý tiến trình game. Tắt chương trình quầy thì API dừng; các phiên đã mở vẫn lưu MySQL.

## 2. Dùng máy khách thật qua LAN HTTPS (tùy chọn)
Mặc định máy chủ chỉ nghe 127.0.0.1:5080, không thể truy cập từ máy khác. Không mở cổng MySQL hoặc chia sẻ cấu hình admin cho máy khách. Muốn dùng qua LAN:
1. Chuẩn bị hostname/IP của máy quầy, chứng chỉ TLS dạng PFX có SAN đúng hostname/IP, và thiết lập máy khách tin cậy chứng chỉ/CA theo quy định của mạng. Không bỏ qua cảnh báo chứng chỉ.
2. Trên máy quầy, mở PowerShell, đặt các biến môi trường trong phiên đó rồi chạy file exe đã build:
```powershell
$env:NETCAFE_CLIENT_HOST = 'netcafe.local' # thay bằng hostname/IP thực đã cấu hình
$env:NETCAFE_CLIENT_CERT = 'C:\NetCafe\server.pfx' # đường dẫn thật
$env:NETCAFE_CLIENT_CERT_PASSWORD = Read-Host 'Mat khau PFX'
& '.\NetCafe.WinForms\bin\Debug\net8.0-windows\NetCafe.WinForms.exe'
```
3. Cho phép TCP 5443 trong Windows Firewall cho mạng Private và các máy được phép; không mở cổng ra Internet. Hostname phải phân giải đúng về máy quầy. Máy chủ sẽ dùng HTTPS, không phục vụ HTTP LAN. Chuột phải đúng mã máy → Sao chép link đăng nhập của máy, mở link đó trên máy tương ứng. Không đăng link/token công khai; token nhận diện máy, không phải chứng thực phần cứng. Khi đổi mã máy cần lấy link mới. Giữ file `station-key.local` riêng trên máy quầy để link ổn định giữa các lần chạy, không commit hoặc chia sẻ file. Khi nghi lộ link, đóng app và xóa file key để tạo lại toàn bộ link (các link cũ mất hiệu lực).
4. Cổng web dùng chính business services và DB của app tại quầy, không có kết nối MySQL trên máy khách. Tự mở phiên cần quầy đang chạy và đăng nhập admin; StaffId lưu người đang vận hành quầy. Chưa triển khai khóa hệ điều hành, xác thực thiết bị bằng phần cứng hay cơ chế thanh toán trước; chỉ dùng cho đồ án/demo, không phải hệ thống billing sản xuất.

## 3. Kiểm thử
Chạy KIEM_THU_TU_DONG.bat sau khi cấu hình MySQL và đóng app quầy. V3 bổ sung kiểm thử tạo tài khoản, hash, trùng username, liên kết khách, sai mật khẩu, khóa, đổi mật khẩu, một tài khoản một máy, nâng cấp bảng, HTTP form, sai token, login thật qua HTTP loopback cổng 5081 và trả máy. Script dùng database ngẫu nhiên riêng. Không chạy test đồng thời với bản test khác. Đọc KET_QUA_KIEM_THU.txt; chỉ ca thực sự PASS mới tính đạt. Kiểm thử menu chuột phải và giao diện vẫn phải làm trực tiếp trên Windows. Chưa có kết quả chạy từ môi trường tạo ZIP.
