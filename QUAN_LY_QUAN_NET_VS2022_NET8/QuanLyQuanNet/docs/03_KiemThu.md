# Checklist kiểm thử trên máy nhóm
Chưa có ca nào được xác nhận PASS trên môi trường Windows/MySQL; điền cột Kết quả sau khi chạy.

| Mã | Thao tác | Kỳ vọng | Kết quả |
|---|---|---|---|
| T01 | F5 lần đầu, đăng nhập admin/Admin123! | DB riêng được tạo, 2 phòng và 8 máy | Chưa chạy |
| T02 | Nhập sai mật khẩu ứng dụng | Không vào màn hình chính | Chưa chạy |
| T03 | Thêm phòng 10.000đ/h, sửa giá | Dữ liệu hiển thị đúng sau refresh | Chưa chạy |
| T04 | Thêm mã PC-09; thêm lại mã đó | Lần hai báo trùng | Chưa chạy |
| T05 | Bật bảo trì PC-09 | Máy không xuất hiện trong combo máy trống | Chưa chạy |
| T06 | Thêm khách, tìm theo số điện thoại | Hiện đúng bản ghi | Chưa chạy |
| T07 | Thêm món 12.000đ, tồn 5; nhập thêm 3 | Tồn 8 | Chưa chạy |
| T08 | Mở phiên trên máy trống | Máy Đang chơi và không chọn mở lại được | Chưa chạy |
| T09 | Gọi 2 món giá 12.000đ | Tồn từ 8 xuống 6, chi tiết 24.000đ | Chưa chạy |
| T10 | Gọi 7 món khi tồn 6 | Báo lỗi, tồn và chi tiết không đổi | Chưa chạy |
| T11 | Sửa máy/đóng phòng còn phiên | Báo không được phép | Chưa chạy |
| T12 | Thanh toán phiên, xem hóa đơn | Phí giờ + 24.000đ, máy trở lại Trống | Chưa chạy |
| T13 | Mở báo cáo ngày hiện tại | Hóa đơn xuất hiện đúng tổng tiền | Chưa chạy |
| T14 | Thoát rồi mở lại | Dữ liệu vẫn lưu trong MySQL | Chưa chạy |
| T15 | Mở cùng một máy từ 2 ứng dụng | Chỉ một phiên được tạo; ứng dụng kia báo lỗi | Chưa chạy |

Ví dụ đối chiếu công thức: 30 phút × 12.000/60 = 6.000đ; 2 món × 12.000 = 24.000đ; tổng = 30.000đ. Với phiên chạy nhanh trong demo, mức tối thiểu 1 phút ở phòng VIP là 200đ.

Khi nộp: chụp màn hình đăng nhập, 3 màn hình quản lý, phiên chơi có dịch vụ, thông báo thanh toán, báo cáo và MySQL Workbench (bảng Sessions, ServiceLines, Products, Invoices). Không chụp hoặc nộp file chứa mật khẩu thật.
