# PHÂN CÔNG + CÂU HỎI VẤN ĐÁP CHO NHÓM 3 NGƯỜI

## Thành viên A — Hệ thống & nhân viên & báo cáo

**File cần hiểu:** `View/Forms/frmMain.cs`, `frmLogin.cs`, `frmStaff.cs`, `frmReport.cs`, `View/Program.cs`, `Business/Models.cs`, `Business/StoreService.cs` phần InitializeAsync/LoginAsync/SaveStaffAsync/ReportAsync.

**Trình bày 1 phút:** Em phụ trách F1–F3. Khi chạy, Program đăng ký DbContext, repository, service bằng DI. frmMain gọi frmLogin, login gửi tài khoản/mật khẩu đến StoreService.LoginAsync. Service so sánh PBKDF2 salted hash, lưu trạng thái đăng nhập trong SessionState và phân quyền menu. frmStaff gọi SaveStaffAsync kiểm tra trùng tài khoản, không lộ PasswordHash và không cho tự khóa admin. frmReport gọi ReportAsync, lọc thời gian theo ngày thanh toán, cộng doanh thu theo `Sale.Total` và tính món bán chạy từ `SaleDetail`.

- **Hỏi:** Dependency Injection là gì? **Đáp:** Program đăng ký `AddDbContext`, `AddScoped<IStoreRepository,StoreRepository>` và `AddScoped<IStoreService,StoreService>`. Form nhận `UiRunner` qua constructor, `UiRunner` tạo scope rồi nhận `IStoreService` từ ServiceProvider.
- **Hỏi:** Tại sao không đưa mật khẩu lên DataGridView? **Đáp:** Service trả `StaffView` chỉ có ID, tài khoản, họ tên, vai trò và trạng thái; không có PasswordHash.
- **Hỏi:** Vì sao không dùng `Password == "123"`? **Đáp:** Lưu PBKDF2 salted hash; `VerifyPassword` tính lại hash và so sánh constant time.
- **Hỏi:** Thống kê ngày kết thúc? **Đáp:** Lọc `PaidAt >= from.Date` và `PaidAt < to.Date.AddDays(1)` để lấy trọn ngày cuối.

## Thành viên B — Danh mục

**File:** `View/Forms/frmBrand.cs`, `frmPhone.cs`, `frmSupplier.cs`, `DataAccess/Entities.cs`, `DataAccess/StoreDb.cs`, `Business/StoreService.cs` phần `SaveAsync/DeleteAsync`.

**Trình bày 1 phút:** Em phụ trách F4–F6, đặc biệt màn hình frmPhone. Form sử dụng DataGridView hiển thị dữ liệu, TextBox nhập SKU/tên, ComboBox chọn thương hiệu, NumericUpDown giới hạn giá và dung lượng, CheckBox để ngừng kinh doanh. Khi bấm Lưu, handler async gọi IStoreService. Service kiểm tra SKU không trùng, giá/dung lượng dương, BrandId tồn tại, sau đó Repository lưu bằng SaveChangesAsync. Em không cho sửa trường Stock bằng form; tồn kho chỉ tăng/giảm sau nghiệp vụ nhập/bán. Khi xóa điện thoại đã có lịch sử, hệ thống từ chối và hướng dẫn ngừng bán.

- **Hỏi:** `SelectedValue` của ComboBox? **Đáp:** `ValueMember = BrandId`, `DisplayMember = Name`; `SelectedValue` lấy khóa ngoại BrandId.
- **Hỏi:** Vì sao không cho sửa Stock bằng CRUD? **Đáp:** Nếu cho sửa tay, chứng từ và tồn kho có thể mâu thuẫn. Chỉ transaction nhập/bán mới thay đổi.
- **Hỏi:** Code First là gì? **Đáp:** Entity và quan hệ FK/PK/index cấu hình trong StoreDb, EF tạo bảng tương ứng qua EnsureCreatedAsync (bản V2 chưa dùng migrations).
- **Hỏi:** Vì sao dùng `decimal` cho tiền? **Đáp:** Độ chính xác số thập phân tốt hơn float/double đối với giá và doanh thu.

## Thành viên C — Khách hàng, nhập hàng và bán hàng

**File:** `View/Forms/frmCustomer.cs`, `frmPurchase.cs`, `frmSale.cs`, `Business/Models.cs`, `Business/StoreService.cs` phần `PurchaseAsync`, `SaleAsync`, `ValidateCart`.

**Trình bày 1 phút:** Em phụ trách F7–F9. Giỏ hàng là danh sách CartLine chưa ghi xuống database. Khi nhập hàng, Service mở Transaction, kiểm tra nhà cung cấp/sản phẩm, tăng tồn bằng ExecuteUpdateAsync có điều kiện, tạo Purchase và PurchaseDetail rồi Commit. Khi bán, Service cũng mở Transaction, cập nhật tồn bằng điều kiện `Stock >= Quantity && SalePrice == UnitPrice`, ghi Sale và SaleDetail rồi Commit. Nếu bất kỳ bước nào lỗi, Rollback để chứng từ và tồn kho không bị lệch. Trong Form, sự kiện Click dùng async/await và khóa nút khi đang xử lý.

- **Hỏi:** Transaction là gì? **Đáp:** Một giao tác gồm nhiều cập nhật phải thành công cùng nhau. Nếu lỗi sẽ Rollback, ngăn dữ liệu dở dang.
- **Hỏi:** Nghiệp vụ chạm mấy bảng? **Đáp:** Nhập: Purchase, PurchaseDetail, Phone. Bán: Sale, SaleDetail, Phone.
- **Hỏi:** Vì sao cần kiểm tra tồn tại Service? **Đáp:** Vì có thể còn người khác bán máy sau khi giao diện tải dữ liệu; cập nhật có điều kiện ở DB đảm bảo không âm tồn.
- **Hỏi:** Vì sao lưu UnitPrice trong SaleDetail? **Đáp:** Giá sau này thay đổi nhưng hóa đơn cũ vẫn giữ đúng giá lúc bán.
- **Hỏi:** Khi lỗi thanh toán, giỏ có bị mất không? **Đáp:** Không. Chỉ ResetCart sau khi Commit và nhận success; lỗi thì giỏ vẫn còn.

## Luồng code chung có thể vẽ trên slide

```
Người dùng Click Button
        ↓
WinForms Event Handler async
        ↓
UiRunner tạo Dependency Injection scope
        ↓
IStoreService / StoreService (validate, nghiệp vụ, transaction)
        ↓
IStoreRepository / StoreRepository
        ↓
StoreDb / EF Core / MySQL
        ↓
SaveChangesAsync → CommitAsync (hoặc RollbackAsync)
        ↓
View nạp lại DataGridView và hiển thị thông báo
```

## Hạn chế phải trả lời đúng

- Các Form xây bằng C# code, không có Designer; không nên nói có drag-and-drop.
- Code First ở bản này dùng EnsureCreatedAsync, chưa tạo EF Migration.
- Có đầy đủ cấu trúc nguồn nhưng chưa thử build/chạy ở máy Windows từ môi trường soạn.
- Chưa có bộ kiểm thử tự động; cần kiểm thử thực tế và chụp kết quả trước bảo vệ.
