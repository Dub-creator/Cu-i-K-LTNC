# CHECKLIST KIỂM THỬ TRƯỚC KHI NỘP

- [ ] Visual Studio 2022 (17.8+) có .NET desktop workload và .NET 8 SDK.
- [ ] Restore NuGet thành công, Build 0 Errors.
- [ ] Đăng nhập admin đúng/sai hoạt động; mật khẩu không lộ trên giao diện.
- [ ] Form con MDI mở đúng; không tạo trùng form khi nhấn menu nhiều lần.
- [ ] F2 nhân viên: thêm, sửa, khóa và phân quyền; không tự khóa quản lý.
- [ ] F3 thống kê hôm nay hiển thị doanh thu và sản phẩm bán chạy.
- [ ] F4 thương hiệu: thêm, sửa, tìm, chặn xóa có sản phẩm.
- [ ] F5 điện thoại: thêm, sửa, tìm, lọc, không sửa Stock trực tiếp.
- [ ] F6 nhà cung cấp: CRUD, chặn xóa có phiếu nhập.
- [ ] F7 nhập 5 máy, tồn tăng đúng 5.
- [ ] F8 khách hàng: CRUD, chặn SĐT trùng, chặn xóa có hóa đơn.
- [ ] F9 bán 2 máy, tồn giảm đúng 2, tiền thừa đúng.
- [ ] Bán quá tồn bị chặn, số lượng không âm.
- [ ] Lỗi giữa Transaction phải rollback, thử bằng DB riêng.
- [ ] Tài khoản Employee không xem menu quản lý, service kiểm tra quyền.
- [ ] Kiểm đếm 120 LOC màn hình frmStaff / frmPhone / frmSale theo quy định thực tế của giảng viên.
- [ ] Chụp màn hình ứng dụng chạy, các Form, DB, Build thành công để làm báo cáo.
- [ ] Nộp ZIP mã nguồn và README, KHÔNG nộp password hay mysql.local.json.
