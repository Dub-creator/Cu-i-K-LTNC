using Microsoft.Extensions.DependencyInjection;
using NetCafe.Core.Business;
using System.Drawing;
namespace NetCafe.WinForms;
public class MainForm : CafeForm
{
    public MainForm(IServiceProvider provider, UserInfo user) : base("NET CAFE | Quản lý quán net")
    {
        var header = new Label { Dock = DockStyle.Top, Height = 78, BackColor = Navy, ForeColor = Color.White, Font = new Font("Segoe UI", 23, FontStyle.Bold), Text = "   NET CAFE MANAGER  |  HỆ THỐNG QUẢN LÝ QUÁN NET", TextAlign = ContentAlignment.MiddleLeft };
        var content = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(35), FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true };
        content.Controls.Add(new Label { Text = $"Xin chào, {user.FullName}", Font = new Font("Segoe UI", 19, FontStyle.Bold), ForeColor = Navy, AutoSize = true });
        content.Controls.Add(LabelFor("Chọn chức năng quản lý. Dữ liệu lưu tại MySQL."));
        void Menu(string title, string description, Action open)
        {
            var b = new Button { Text = title, TextAlign = ContentAlignment.MiddleLeft, Width = 420, Height = 55, BackColor = Teal, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 13, FontStyle.Bold), Margin = new Padding(4, 15, 4, 0) };
            b.FlatAppearance.BorderSize = 0; b.Click += (_, _) => open(); content.Controls.Add(b); content.Controls.Add(LabelFor(description));
        }
        Menu("01   Máy tính & phòng", "Thêm/sửa phòng, giá giờ, máy tính và trạng thái bảo trì.", () => { using var f = provider.GetRequiredService<MachineForm>(); f.ShowDialog(this); });
        Menu("02   Khách hàng & dịch vụ", "Quản lý khách hàng, đồ ăn, nước uống, nhập kho.", () => { using var f = provider.GetRequiredService<CatalogForm>(); f.ShowDialog(this); });
        Menu("03   Phiên chơi & thanh toán", "Mở máy, gọi món, tính tiền, trả máy.", () => { using var f = provider.GetRequiredService<SessionForm>(); f.User = user; f.ShowDialog(this); });
        Menu("04   Hóa đơn & doanh thu", "Tra cứu theo ngày, xem tổng doanh thu tiền giờ và dịch vụ.", () => { using var f = provider.GetRequiredService<ReportForm>(); f.ShowDialog(this); });
        Menu("05   Thoát", "Đóng chương trình.", Close);
        Controls.Add(content); Controls.Add(header);
    }
}
