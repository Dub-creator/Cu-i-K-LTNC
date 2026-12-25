using Microsoft.Extensions.DependencyInjection;
using NetCafe.Core.Business;
using System.Drawing;
namespace NetCafe.WinForms;
public class MainForm : CafeForm
{
    private readonly Panel content = new() { Dock = DockStyle.Fill };
    private readonly System.Windows.Forms.Timer clock = new() { Interval = 1000 };
    private CafeForm? current;
    internal MainForm(IServiceProvider provider, UserInfo user, StationPortal? portal) : base("NET CAFE PORTAL | Điều hành phòng máy")
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Margin = Padding.Empty, Padding = Padding.Empty };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 215)); root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 55)); root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        var top = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, BackColor = Color.FromArgb(12, 20, 37), Margin = Padding.Empty };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 75)); top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        top.Controls.Add(new Label { Text = $"   NET CAFE PORTAL    •    ADMIN / {user.FullName}", Dock = DockStyle.Fill, ForeColor = Color.White, Font = new Font("Segoe UI", 13, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
        var time = new Label { Dock = DockStyle.Fill, ForeColor = Color.White, TextAlign = ContentAlignment.MiddleRight, Padding = new Padding(0,0,18,0) };
        top.Controls.Add(time, 1, 0); clock.Tick += (_, _) => time.Text = DateTime.Now.ToString("dd/MM/yyyy  HH:mm:ss"); time.Text = DateTime.Now.ToString("dd/MM/yyyy  HH:mm:ss"); clock.Start();
        root.Controls.Add(top, 0, 0); root.SetColumnSpan(top, 2);
        var nav = new FlowLayoutPanel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(18, 30, 50), FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(10), Margin = Padding.Empty };
        root.Controls.Add(nav, 0, 1); root.Controls.Add(content, 1, 1);
        var footer = new Label { Text = "   NET CAFE 3.0   |   Quản lý tại quầy  •  MySQL / EF Core  •  Dữ liệu lưu trên máy chủ cơ sở dữ liệu", Dock = DockStyle.Fill, BackColor = Color.FromArgb(225,231,242), ForeColor = Navy, TextAlign = ContentAlignment.MiddleLeft, Margin = Padding.Empty };
        root.Controls.Add(footer, 0, 2); root.SetColumnSpan(footer, 2); Controls.Add(root);
        void Section(string text) => nav.Controls.Add(new Label { Text = text, ForeColor = Color.FromArgb(151,166,191), Width = 190, Height = 35, TextAlign = ContentAlignment.BottomLeft, Font = new Font("Segoe UI", 9, FontStyle.Bold) });
        Button? active = null;
        void Open(Button b, Func<CafeForm> create)
        {
            if (active == b && current != null) return;
            if (current?.IsBusy == true) { MessageBox.Show(this, "Đang xử lý dữ liệu. Hãy thử lại sau khi thao tác kết thúc."); return; }
            if (active != null) active.BackColor = nav.BackColor;
            active = b; b.BackColor = Teal;
            if (current != null) { current.Close(); current.Dispose(); }
            content.Controls.Clear(); current = create(); current.EmbedIn(content);
        }
        Button Menu(string text, Func<CafeForm> create)
        {
            var b = new Button { Text = "   " + text, Width = 190, Height = 47, TextAlign = ContentAlignment.MiddleLeft, BackColor = nav.BackColor, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Margin = new Padding(0, 3, 0, 3), Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            b.FlatAppearance.BorderSize = 0; b.Click += (_, _) => Open(b, create); nav.Controls.Add(b); return b;
        }
        Section("PHÒNG MÁY"); var first = Menu("Máy trạm & phòng", () => { var f = provider.GetRequiredService<MachineForm>(); f.User = user; f.Portal = portal; return f; });
        Menu("Phiên chơi & thanh toán", () => { var f = provider.GetRequiredService<SessionForm>(); f.User = user; return f; });
        Section("DANH MỤC"); Menu("Tài khoản khách", () => provider.GetRequiredService<MemberForm>()); Menu("Kho & dịch vụ", () => provider.GetRequiredService<CatalogForm>());
        Section("KINH DOANH"); Menu("Hóa đơn & doanh thu", () => provider.GetRequiredService<ReportForm>());
        var exit = new Button { Text = "Thoát", Width = 190, Height = 42, BackColor = nav.BackColor, ForeColor = Color.White, FlatStyle = FlatStyle.Flat }; exit.FlatAppearance.BorderSize = 0; exit.Click += (_, _) => Close(); nav.Controls.Add(exit);
        Shown += (_, _) => first.PerformClick(); FormClosing += (_, e) => { if (current?.IsBusy == true) e.Cancel = true; }; FormClosed += (_, _) => { clock.Dispose(); current?.Dispose(); };
    }
}
