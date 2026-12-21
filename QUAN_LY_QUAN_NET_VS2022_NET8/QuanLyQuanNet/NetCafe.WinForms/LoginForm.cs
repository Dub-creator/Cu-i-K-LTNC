using NetCafe.Core.Business;
using System.Drawing;
namespace NetCafe.WinForms;
public class LoginForm : CafeForm
{
    public UserInfo? User { get; private set; }
    public LoginForm(AuthService auth) : base("NET CAFE | Đăng nhập")
    {
        MinimumSize = new Size(480, 360); Size = new Size(530, 420); WindowState = FormWindowState.Normal; MaximizeBox = false;
        var user = Input(360); user.Text = "admin";
        var pass = Input(360); pass.UseSystemPasswordChar = true;
        var status = new Label { Text = "Đang chuẩn bị cơ sở dữ liệu...", AutoSize = true, ForeColor = Teal };
        var login = ButtonFor("Đăng nhập", async () => {
            User = await auth.LoginAsync(user.Text, pass.Text);
            if (User == null) { status.Text = "Sai tài khoản hoặc mật khẩu."; return; }
            DialogResult = DialogResult.OK; Close();
        });
        login.Enabled = false; AcceptButton = login;
        var layout = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(45, 25, 20, 20) };
        layout.Controls.Add(new Label { Text = "NET CAFE MANAGER", AutoSize = true, Font = new Font("Segoe UI", 23, FontStyle.Bold), ForeColor = Navy });
        layout.Controls.Add(LabelFor("Tài khoản")); layout.Controls.Add(user); layout.Controls.Add(LabelFor("Mật khẩu")); layout.Controls.Add(pass);
        layout.Controls.Add(login); layout.Controls.Add(status); Controls.Add(layout);
        Shown += async (_, _) => await RunAsync(async () => { await auth.InitializeAsync(); status.Text = "Sẵn sàng đăng nhập"; login.Enabled = true; });
    }
}
