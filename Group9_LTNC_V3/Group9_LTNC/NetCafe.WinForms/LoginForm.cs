using NetCafe.Core.Business;
using System.Drawing;
namespace NetCafe.WinForms;
public class LoginForm : CafeForm
{
    public UserInfo? User { get; private set; }
    public LoginForm(AuthService auth) : base("NET CAFE | Đăng nhập - Layout V2.1")
    {
        WindowState = FormWindowState.Normal;
        MinimumSize = new Size(520, 540); ClientSize = new Size(540, 550);
        MaximizeBox = false;
        var user = Input(); user.Text = "admin"; user.Anchor = AnchorStyles.Left | AnchorStyles.Right; user.Margin = new Padding(0, 0, 0, 12);
        var pass = Input(); pass.UseSystemPasswordChar = true; pass.Anchor = AnchorStyles.Left | AnchorStyles.Right; pass.Margin = new Padding(0, 0, 0, 12);
        var status = new Label { Text = "Đang kết nối MySQL...", AutoSize = true, Anchor = AnchorStyles.Top | AnchorStyles.Left, Margin = new Padding(0, 10, 0, 0), ForeColor = Teal, AutoEllipsis = false };
        var login = ButtonFor("ĐĂNG NHẬP", async () => {
            User = await auth.LoginAsync(user.Text, pass.Text);
            if (User == null) { status.ForeColor = Color.Firebrick; status.Text = "Sai tài khoản hoặc mật khẩu."; pass.SelectAll(); pass.Focus(); return; }
            DialogResult = DialogResult.OK; Close();
        });
        login.Enabled = false; login.Dock = DockStyle.Top; login.Margin = new Padding(0, 0, 0, 8); login.MinimumSize = new Size(0, 40);
        async Task ConnectAsync()
        {
            login.Enabled = false; status.ForeColor = Teal; status.Text = "Đang kết nối và tạo dữ liệu...";
            try { await auth.InitializeAsync(); status.Text = "MySQL đã kết nối. Sẵn sàng đăng nhập."; login.Enabled = true; pass.Focus(); }
            catch (Exception ex) { status.ForeColor = Color.Firebrick; status.Text = "Không kết nối được MySQL. Kiểm tra appsettings.json, mật khẩu và dịch vụ MySQL.\n" + ex.GetBaseException().Message; MessageBox.Show(this, status.Text, "Lỗi kết nối", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
        var retry = ButtonFor("Thử kết nối lại", ConnectAsync); retry.Dock = DockStyle.Top; retry.Margin = new Padding(0, 0, 0, 0); retry.MinimumSize = new Size(0, 36);
        AcceptButton = login;
        // AutoSize rows follow the font and DPI instead of clipping labels.
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, Padding = new Padding(34, 24, 34, 18),
            ColumnCount = 1, RowCount = 10, AutoScroll = true,
            GrowStyle = TableLayoutPanelGrowStyle.FixedSize
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 9; i++)
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Label FieldLabel(string caption) => new Label
        {
            Text = caption, AutoSize = true, Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 6, 0, 4), ForeColor = Navy,
            Font = this.Font
        };
        layout.Controls.Add(new Label
        {
            Text = "NET CAFE  /  PORTAL", AutoSize = true,
            Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, 0, 6),
            Font = new Font("Segoe UI", 20, FontStyle.Bold), ForeColor = Navy
        }, 0, 0);
        layout.Controls.Add(new Label
        {
            Text = "Hệ thống điều hành phòng máy", AutoSize = true,
            Anchor = AnchorStyles.Left, Margin = new Padding(0, 0, 0, 18),
            ForeColor = Color.DimGray
        }, 0, 1);
        layout.Controls.Add(FieldLabel("Tài khoản"), 0, 2);
        layout.Controls.Add(user, 0, 3);
        layout.Controls.Add(FieldLabel("Mật khẩu"), 0, 4);
        layout.Controls.Add(pass, 0, 5);
        layout.Controls.Add(login, 0, 6);
        layout.Controls.Add(retry, 0, 7);
        layout.Controls.Add(status, 0, 8);
        Controls.Add(layout);
        FormClosing += (_, e) => { if (IsBusy && DialogResult != DialogResult.OK) e.Cancel = true; };
        Shown += async (_, _) => await RunAsync(ConnectAsync);
    }
}
