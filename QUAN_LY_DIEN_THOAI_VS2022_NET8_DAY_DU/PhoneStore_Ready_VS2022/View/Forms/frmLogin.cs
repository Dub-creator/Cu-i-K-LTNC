using PhoneStore.View.Infrastructure;

namespace PhoneStore.View.Forms;

public sealed class frmLogin : Form
{
    private readonly UiRunner _runner;
    private readonly TextBox _user;
    private readonly TextBox _pass;
    private readonly Button _login;

    public frmLogin(UiRunner runner)
    {
        _runner = runner;
        Ui.ConfigureForm(this, "Đăng nhập cửa hàng", 410, 280);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ControlBox = false;
        StartPosition = FormStartPosition.CenterParent;
        var p = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(18) };
        _user = Ui.Text(p, "Tài khoản", 345);
        _pass = Ui.Text(p, "Mật khẩu", 345, password: true);
        _login = Ui.Button(p, "Đăng nhập", async (_, _) => await DoLoginAsync(), primary: true);
        Ui.Button(p, "Thoát", (_, _) => { DialogResult = DialogResult.Cancel; Close(); });
        Controls.Add(p);
        AcceptButton = _login;
        _user.Text = "admin";
    }

    private async Task DoLoginAsync()
    {
        bool ok = await Ui.TryAsync(() => _runner.InvokeAsync(s => s.LoginAsync(_user.Text, _pass.Text)), _login);
        if (ok)
        {
            DialogResult = DialogResult.OK;
            Close();
        }
        else
        {
            _pass.Clear();
            _pass.Focus();
        }
    }
}
