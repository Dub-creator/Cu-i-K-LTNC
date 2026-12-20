# ĐỒ ÁN CUỐI KỲ — QUẢN LÝ CỬA HÀNG ĐIỆN THOẠI

**Phiên bản:** mã nguồn C# Windows Forms V2 (dùng 3 Project, 10 Form, 9 chức năng).
**Bản này dành cho Visual Studio 2022 17.8+ và .NET 8.** Nếu buộc dùng .NET 10, hãy dùng gói riêng cho Visual Studio 2026.

> **Cần đọc:** Đây là mã nguồn của đồ án để mở, build và chạy; không phải file EXE đã biên dịch. Chưa thể xác minh Build hoặc chạy thực tế trên Windows từ môi trường tạo file, vì môi trường hiện tại không có .NET SDK/Windows/MySQL. Nếu Restore/Build còn lỗi, chụp Error List để sửa tiếp. Hãy kiểm thử toàn bộ nghiệp vụ trước khi nộp.

## A. Cách mở và chạy nhanh (không tạo Project thủ công)

1. Cài **Visual Studio 2022 phiên bản 17.8 trở lên**, workload **.NET desktop development**, **.NET 8 SDK**. Máy cần có MySQL Server đang chạy.
2. Giải nén ZIP; mở file **QuanLyCuaHangDienThoai.sln** ở thư mục gốc.
3. Nhấn chuột phải **Solution** → **Restore NuGet Packages** (cần Internet lần đầu).
4. Nhấn chuột phải **QuanLyCuaHangDienThoai.View** → **Set as Startup Project**.
5. Chọn **Build → Rebuild Solution** hoặc **Ctrl+Shift+B**. Nếu không có lỗi, nhấn **F5**.
6. **Lần đầu**, ứng dụng bật cửa sổ **Kết nối MySQL**: Server = localhost; Port = 3306; Database = phone_store_ltnc; User = root; Password = mật khẩu MySQL trên máy em. Chọn **Lưu kết nối và mở chương trình**.
7. Chương trình dùng **EF Core Code First / EnsureCreatedAsync** để tạo database và các bảng từ lớp Entity. Tài khoản MySQL cần quyền CREATE DATABASE/CREATE TABLE.
8. Đăng nhập tài khoản mẫu **admin / Admin123!**. Chỉ dùng để kiểm thử môn học; đổi mật khẩu tại **Quản lý → Nhân viên** sau lần đăng nhập đầu.

Nếu MySQL không kết nối và muốn nhập lại: xóa file `%LOCALAPPDATA%\PhoneStoreCourse\mysql.local.json`, rồi mở chương trình lần nữa. Mật khẩu MySQL nằm trong file LOCAL và KHÔNG nằm trong project/ZIP/GitHub.

### Nếu chỉ muốn chạy ngay bằng dòng lệnh
Có thể dùng `CHAY_NGAY.bat` (chỉ khi máy đã cài .NET 8 SDK, MySQL và có Internet để Restore NuGet). Đây là cách thay cho Visual Studio, không phải file EXE đóng gói sẵn.

## B. Các project và form

- **DataAccess** (Class Library): Entity, StoreDb, IStoreRepository/StoreRepository, Entity Framework Core và MySQL.
- **Business** (Class Library): IStoreService, StoreService, quy tắc nghiệp vụ, async/await, Transaction, PBKDF2 mật khẩu.
- **View** (Windows Forms App): các Form và Dependency Injection trong Program.cs.

| Form | Nghiệp vụ | Người phụ trách |
|---|---|---|
| frmMain, frmLogin | F1 Đăng nhập / phân quyền | A |
| frmStaff | F2 Nhân viên | A |
| frmReport | F3 Thống kê | A |
| frmBrand | F4 Thương hiệu | B |
| frmPhone | F5 Điện thoại | B |
| frmSupplier | F6 Nhà cung cấp | B |
| frmPurchase | F7 Nhập hàng | C |
| frmCustomer | F8 Khách hàng | C |
| frmSale | F9 Bán hàng | C |

**Quan trọng:** Giao diện được tạo trực tiếp bằng C# trong constructor (code-only WinForms), không có `.Designer.cs`. Form vẫn hiển thị khi F5 nhưng VS Designer không kéo-thả được cho các form này. Để thêm vào dự án khác, phải thêm đủ 3 project và references; không chỉ add một file Form đơn lẻ.

## C. Kịch bản kiểm thử từ đầu

1. Đăng nhập `admin / Admin123!`.
2. Vào **Danh mục → Thương hiệu**: có Apple, Samsung, Xiaomi.
3. Vào **Danh mục → Điện thoại**: có iPhone 15 128GB, Galaxy A55 128GB, tồn ban đầu = 0.
4. Vào **Danh mục → Nhà cung cấp**: có nhà cung cấp mẫu.
5. Vào **Nghiệp vụ → Nhập hàng**: chọn nhà cung cấp mẫu, iPhone 15, số lượng 5, giá nhập 12.000.000, Thêm dòng, Xác nhận. Tồn kho phải thành 5.
6. Vào **Nghiệp vụ → Bán hàng**: chọn khách lẻ, iPhone 15, số lượng 2, Thêm dòng, nhập tiền 30.000.000, Thanh toán. Tồn kho phải còn 3.
7. Vào **Quản lý → Thống kê**: chọn hôm nay đến hôm nay, doanh thu phải là 30.000.000 đồng.
8. Thử bán thêm 4 máy: không thể hoàn thành giao dịch vì thiếu tồn kho.
9. Tạo một nhân viên Employee, đăng xuất rồi đăng nhập nhân viên: không được mở menu Nhân viên, Thống kê, Nhập hàng; danh mục chỉ xem.
10. Khi có lỗi MySQL trong giao tác, phải kiểm tra dữ liệu rollback bằng công cụ bên ngoài (MySQL Workbench). Chưa có unit test tự động cho rollback.

## D. Đối chiếu yêu cầu thầy/cô

| Yêu cầu | Triển khai |
|---|---|
| 3 thành viên, mỗi người >=2 chức năng | A: F1–F3; B: F4–F6; C: F7–F9 |
| Windows Forms | View (`net8.0-windows`) |
| Ít nhất 2 Project | 3 Project |
| Three Layer | View → Business → DataAccess |
| Code First | EF Entity/DbContext + EnsureCreatedAsync |
| DI | ServiceCollection trong Program.cs, constructor injection |
| Async | ToListAsync, SaveChangesAsync, ExecuteUpdateAsync, event await |
| Transaction trên nhiều bảng | Nhập hàng: Purchase, PurchaseDetail, Phone; Bán: Sale, SaleDetail, Phone |
| Một Form >=120 LOC mỗi người | frmStaff (A), frmPhone (B), frmSale (C); kiểm đếm LOC theo tiêu chí của giảng viên |

## E. Những giới hạn cần biết

- Đã kiểm tra cấu trúc source, tham chiếu và định dạng XML; **chưa xác minh build thực tế** trong môi trường Windows/Visual Studio của em.
- Database lần đầu dùng `EnsureCreatedAsync`, **chưa có EF Migration**. Nếu giảng viên yêu cầu lệnh `Add-Migration`/`Update-Database`, cần bổ sung migrations trên database mới (không dùng migrations trực tiếp trên database đã tạo bằng EnsureCreated).
- Không có quản lý IMEI, trả hàng, đổi trả, bảo hành, in bill, thanh toán thẻ và VAT.
- Không nên dùng mật khẩu mặc định hoặc lưu mật khẩu MySQL thô ở môi trường sản xuất.
- Chưa kiểm thử chịu tải đồng thời ở MySQL, chưa kiểm tra an ninh chuyên sâu; đây là chương trình mục đích học tập.

## F. Khắc phục các lỗi phổ biến

- **NETSDK1045 / NETSDK1209**: Visual Studio 2022 không hỗ trợ net10; mở đúng ZIP .NET 8 này, cài SDK .NET 8 và cập nhật VS2022 đến ít nhất 17.8.
- **NU1605/NU1603**: dùng dự án gốc của ZIP, không trộn thư viện từ solution cũ. Trong Visual Studio: Build → Clean Solution, đóng VS, xóa mọi thư mục `bin/` và `obj/`, mở lại Restore NuGet.
- **Access denied / Unable to connect**: kiểm tra User/Password/Port, chạy MySQL Server, xóa `%LOCALAPPDATA%\PhoneStoreCourse\mysql.local.json` để nhập lại.
- **Table doesn't exist/schema mismatch**: tên database đã có và có cấu trúc cũ; dùng database mới khác tên (ví dụ `phone_store_ltnc_2`) thay vì xóa dữ liệu cũ.
- **Program does not contain Main**: chọn View làm Startup Project, không chọn DataAccess/Business.
