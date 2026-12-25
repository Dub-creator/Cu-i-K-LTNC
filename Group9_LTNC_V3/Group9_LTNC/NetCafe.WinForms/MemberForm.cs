using NetCafe.Core.Business;
namespace NetCafe.WinForms;

public sealed class MemberForm : CafeForm
{
    private readonly MemberService members;
    private readonly CatalogService catalog;
    private readonly DataGridView grid = Grid();
    private readonly TextBox name = Input(175), phone = Input(130), username = Input(150), password = Input(150), repeat = Input(150);
    private readonly ComboBox existing = Combo(235);
    private readonly Label hint = new() { AutoSize = true, ForeColor = Teal, Text = "Tạo tài khoản mới hoặc liên kết khách có sẵn. Mật khẩu tối thiểu 8 ký tự." };
    public MemberForm(MemberService members, CatalogService catalog) : base("Tài khoản khách hàng")
    {
        this.members = members; this.catalog = catalog;
        password.UseSystemPasswordChar = repeat.UseSystemPasswordChar = true;
        var input = Bar(LabelFor("Khách hàng"), existing, LabelFor("Họ tên"), name, LabelFor("Điện thoại"), phone);
        var credentials = Bar(LabelFor("Tên đăng nhập"), username, LabelFor("Mật khẩu"), password, LabelFor("Nhập lại"), repeat, ButtonFor("Tạo tài khoản", CreateAsync));
        var actions = Bar(ButtonFor("Đặt lại mật khẩu", ResetAsync), ButtonFor("Khóa tài khoản", () => ToggleAsync(false)), ButtonFor("Mở khóa", () => ToggleAsync(true)), ButtonFor("Làm mới", RefreshAsync), hint);
        existing.SelectedIndexChanged += (_, _) => { bool fresh = existing.SelectedItem is Choice c && c.Id == 0; name.Enabled = phone.Enabled = fresh; };
        Controls.Add(Page("Tài khoản hội viên / khách hàng", grid, input, credentials, actions));
        Load += async (_, _) => await RunAsync(RefreshAsync);
    }
    private string ReadPassword()
    {
        if (password.Text != repeat.Text) throw new ArgumentException("Hai mật khẩu không khớp.");
        return password.Text;
    }
    private async Task CreateAsync()
    {
        int id = ChoiceId(existing);
        await members.CreateAsync(id == 0 ? null : id, name.Text, phone.Text, username.Text, ReadPassword());
        await RefreshAsync(); Ok("Đã tạo tài khoản. Khách có thể đăng nhập từ trang máy trạm.");
    }
    private async Task ResetAsync()
    {
        var row = Selected<MemberRow>(grid); string pass = ReadPassword();
        if (!Confirm($"Đặt lại mật khẩu cho {row.Username}?")) return;
        await members.ResetPasswordAsync(row.Id, pass); await RefreshAsync(); Ok("Đã đổi mật khẩu.");
    }
    private async Task ToggleAsync(bool enabled)
    {
        var row = Selected<MemberRow>(grid);
        if (!Confirm($"{(enabled ? "Mở khóa" : "Khóa")} {row.Username}? Phiên đang chơi không tự kết thúc.")) return;
        await members.SetEnabledAsync(row.Id, enabled); await RefreshAsync();
    }
    private async Task RefreshAsync()
    {
        var rows = await members.ListAsync(); var customers = await catalog.CustomersAsync();
        var choices = new List<Choice> { new(0, "Tạo khách hàng mới") };
        choices.AddRange(customers.Where(c => c.Enabled && !rows.Any(r => r.CustomerId == c.Id)).Select(c => new Choice(c.Id, c.Name + " | " + c.Phone)));
        Choices(existing, choices, 0);
        Bind(grid, rows, (nameof(MemberRow.Username), "Tên đăng nhập"), (nameof(MemberRow.Name), "Họ tên"), (nameof(MemberRow.Phone), "Điện thoại"), (nameof(MemberRow.Enabled), "Tài khoản mở"), (nameof(MemberRow.CustomerEnabled), "Khách hoạt động"), (nameof(MemberRow.Playing), "Đang chơi"));
        name.Clear(); phone.Clear(); username.Clear(); password.Clear(); repeat.Clear();
    }
}
