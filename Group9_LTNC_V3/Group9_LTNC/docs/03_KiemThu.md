# Checklist kiểm thử giao diện — thực hiện trên Windows
Đánh dấu Đạt/Không đạt sau khi chạy thật; bảng này không phải kết quả đã chạy.

| Mã | Thao tác | Kết quả mong đợi |
|---|---|---|
| UI01 | Mở app cấu hình MySQL sai mật khẩu, sửa rồi kết nối | Thấy lỗi; sửa được, không khóa vĩnh viễn |
| UI02 | admin / sai, rồi admin / Admin123! | Sai bị từ chối, đúng vào portal |
| UI03 | Thử thu nhỏ/phóng to và chuyển menu | Không mất nút, bảng cuộn được, không mở nhiều cửa sổ |
| UI04 | Kho → Loại sản phẩm → Thêm mới, tên Test, Lưu | Test xuất hiện |
| UI05 | Chọn Test, sửa tên Test2, Lưu | Tên đổi, không sinh thêm dòng |
| UI06 | Thêm loại trùng tên | Báo lỗi |
| UI07 | Tổng quan kho → thêm món Test, Test2, giá 20000, tồn 10 | Có đúng 1 dòng tồn 10 |
| UI08 | Sửa giá 25000 và tên; nhập thêm 3 | Giá đổi, tồn 13 |
| UI09 | Xóa loại Test2 khi còn món | Bị từ chối |
| UI10 | Xóa món Test chưa bán, rồi xóa loại | Hai bản ghi mất khỏi bảng và không xuất hiện lại khi khởi động |
| UI11 | Thêm/sửa/xóa phòng trống và máy chưa chơi | Lưu đúng, xóa phòng còn máy bị chặn |
| UI12 | Thêm/sửa/xóa khách chưa chơi | Đúng dữ liệu |
| UI13 | Mở MAY01, chọn khách vãng lai | Trạng thái Đang chơi |
| UI14 | Gọi 2 Sting; gọi số lượng vượt kho | Order đúng, tồn giảm 2; order sai không trừ kho |
| UI15 | Thanh toán khi chưa giao | Báo còn món chờ |
| UI16 | Kho / Order chờ → chọn món → Đã giao | Order biến mất khỏi hàng chờ |
| UI17 | Trở lại phiên, thanh toán | Hóa đơn đúng, máy về Trống |
| UI18 | Hóa đơn & doanh thu, chọn hôm nay | Thấy hóa đơn vừa thanh toán |
| UI19 | Xóa Sting đã bán | Ngừng bán, không mất lịch sử hóa đơn |
| UI20 | Thoát, mở lại | Dữ liệu thay đổi vẫn còn |

Kiểm thử tự động: KIEM_THU_TU_DONG.bat sau khi cấu hình. Xem SelfTest.cs. Script chạy trên DB riêng. Không ghi kết quả Đạt nếu chưa chạy.
