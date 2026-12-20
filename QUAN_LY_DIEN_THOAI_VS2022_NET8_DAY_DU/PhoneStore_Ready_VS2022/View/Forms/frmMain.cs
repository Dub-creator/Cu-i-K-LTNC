using Microsoft.Extensions.DependencyInjection;
using PhoneStore.Business;
using PhoneStore.View.Infrastructure;

namespace PhoneStore.View.Forms;

public sealed class frmMain : Form
{
    private readonly IServiceProvider _provider;
    private readonly SessionState _session;
    private readonly UiRunner _runner;
    private readonly MenuStrip _menu = new();
    private readonly StatusStrip _status = new();
    private readonly ToolStripStatusLabel _statusText = new("Chưa đăng nhập");

    public frmMain(IServiceProvider provider, SessionState session, UiRunner runner)
    {
        _provider = provider;
        _session = session;
        _runner = runner;
        Ui.ConfigureForm(this, "Quản lý cửa hàng điện thoại", 1250, 800);
        IsMdiContainer = true;
        WindowState = FormWindowState.Maximized;
        _menu.Dock = DockStyle.Top;
        _status.Items.Add(_statusText);
        Controls.Add(_status);
        Controls.Add(_menu);
        MainMenuStrip = _menu;
        BuildMenus();
        Shown += async (_, _) => await StartAsync();
    }

    private async Task StartAsync()
    {
        bool initialized = await Ui.TryAsync(() => _runner.InvokeAsync(s => s.InitializeAsync()));
        if (!initialized)
        {
            MessageBox.Show("Không khởi tạo được MySQL. Kiểm tra tài khoản và database. Xem README để đặt lại kết nối.");
            Close();
            return;
        }
        ShowLogin();
    }
    private void ShowLogin()
    {
        using var login = _provider.GetRequiredService<frmLogin>();
        if (login.ShowDialog(this) != DialogResult.OK)
        {
            Close();
            return;
        }
        BuildMenus();
    }
    private void Logout()
    {
        foreach (Form child in MdiChildren.ToArray()) child.Close();
        _session.Clear();
        BuildMenus();
        ShowLogin();
    }
    private void BuildMenus()
    {
        _menu.Items.Clear();
        _statusText.Text = _session.LoggedIn ? $"Đã đăng nhập: {_session.FullName} ({_session.Role})" : "Chưa đăng nhập";
        var system = new ToolStripMenuItem("Hệ thống");
        if (_session.LoggedIn) system.DropDownItems.Add("Đăng xuất", null, (_, _) => Logout());
        system.DropDownItems.Add("Thoát", null, (_, _) => Close());
        _menu.Items.Add(system);
        if (!_session.LoggedIn) return;
        var catalog = new ToolStripMenuItem("Danh mục");
        catalog.DropDownItems.Add("Thương hiệu", null, (_, _) => Open<frmBrand>());
        catalog.DropDownItems.Add("Điện thoại", null, (_, _) => Open<frmPhone>());
        catalog.DropDownItems.Add("Nhà cung cấp", null, (_, _) => Open<frmSupplier>());
        catalog.DropDownItems.Add("Khách hàng", null, (_, _) => Open<frmCustomer>());
        _menu.Items.Add(catalog);
        var trade = new ToolStripMenuItem("Nghiệp vụ");
        if (_session.IsManager) trade.DropDownItems.Add("Nhập hàng", null, (_, _) => Open<frmPurchase>());
        trade.DropDownItems.Add("Bán hàng", null, (_, _) => Open<frmSale>());
        _menu.Items.Add(trade);
        if (_session.IsManager)
        {
            var manager = new ToolStripMenuItem("Quản lý");
            manager.DropDownItems.Add("Nhân viên", null, (_, _) => Open<frmStaff>());
            manager.DropDownItems.Add("Thống kê", null, (_, _) => Open<frmReport>());
            _menu.Items.Add(manager);
        }
        var window = new ToolStripMenuItem("Cửa sổ");
        window.DropDownItems.Add("Xếp ngang", null, (_, _) => LayoutMdi(MdiLayout.TileHorizontal));
        window.DropDownItems.Add("Xếp dọc", null, (_, _) => LayoutMdi(MdiLayout.TileVertical));
        window.DropDownItems.Add("Xếp chồng", null, (_, _) => LayoutMdi(MdiLayout.Cascade));
        _menu.Items.Add(window);
    }
    private void Open<T>() where T : Form
    {
        var opened = MdiChildren.OfType<T>().FirstOrDefault();
        if (opened != null)
        {
            opened.Activate();
            return;
        }
        var child = _provider.GetRequiredService<T>();
        child.MdiParent = this;
        child.Show();
    }
}
