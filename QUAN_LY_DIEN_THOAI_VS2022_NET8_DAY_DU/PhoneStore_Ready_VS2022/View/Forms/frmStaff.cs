using PhoneStore.Business;
using PhoneStore.View.Infrastructure;

namespace PhoneStore.View.Forms;

// Thành viên A: quản lý tài khoản, phân quyền, băm mật khẩu tại Business.
public sealed class frmStaff : Form
{
    private readonly UiRunner _runner;
    private readonly TextBox _username;
    private readonly TextBox _fullName;
    private readonly TextBox _newPassword;
    private readonly TextBox _search;
    private readonly ComboBox _role;
    private readonly CheckBox _active;
    private readonly DataGridView _grid;
    private readonly Button _save;
    private readonly ComboBox _roleFilter;
    private readonly CheckBox _activeFilter;
    private readonly Label _summary;
    private readonly Button _toggle;
    private int _selectedId;
    private List<StaffView> _all = new();

    public frmStaff(UiRunner runner)
    {
        _runner = runner;
        Ui.ConfigureForm(this, "F2 — Quản lý nhân viên", 1080, 700);
        var fields = Ui.Toolbar();
        _username = Ui.Text(fields, "Tên tài khoản", 180);
        _fullName = Ui.Text(fields, "Họ và tên", 235);
        _newPassword = Ui.Text(fields, "Mật khẩu mới", 190, password: true);
        _role = Ui.Combo(fields, "Phân quyền", 155);
        _role.DataSource = new List<string> { "Employee", "Manager" };
        _active = Ui.Check(fields, "Đang hoạt động");
        _search = Ui.Text(fields, "Tìm tài khoản / họ tên", 220);
        _roleFilter = Ui.Combo(fields, "Lọc theo vai trò", 170);
        _roleFilter.DataSource = new List<string> { "Tất cả", "Manager", "Employee" };
        _activeFilter = Ui.Check(fields, "Chỉ hiện đang làm việc", false);
        _summary = new Label { Width = 245, Height = 34, Text = "Số tài khoản: 0", Margin = new Padding(8, 24, 2, 0), ForeColor = Color.DarkBlue };
        fields.Controls.Add(_summary);
        _save = Ui.Button(fields, "Lưu", async (_, _) => await SaveAsync(), primary: true);
        Ui.Button(fields, "Nhập mới", (_, _) => Clear());
        Ui.Button(fields, "Tải lại", async (_, _) => await LoadAsync());
        _toggle = Ui.Button(fields, "Khóa / mở tài khoản", async (_, _) => await ToggleStatusAsync());
        _grid = Ui.Grid();
        Ui.EditorGrid(this, fields, _grid, 220);
        _grid.CellClick += (_, e) => SelectRow(e.RowIndex);
        _search.TextChanged += (_, _) => ApplyFilter();
        _roleFilter.SelectedIndexChanged += (_, _) => ApplyFilter();
        _activeFilter.CheckedChanged += (_, _) => ApplyFilter();
        Shown += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        await Ui.TryAsync(async () =>
        {
            _all = await _runner.InvokeAsync(s => s.ListStaffAsync());
            ApplyFilter();
        });
    }

    private void ApplyFilter()
    {
        string term = _search.Text.Trim();
        string roleFilter = _roleFilter.SelectedItem?.ToString() ?? "Tất cả";
        var filtered = _all.Where(x =>
            (x.Username.Contains(term, StringComparison.OrdinalIgnoreCase) ||
             x.FullName.Contains(term, StringComparison.OrdinalIgnoreCase)) &&
            (roleFilter == "Tất cả" || x.Role == roleFilter) &&
            (!_activeFilter.Checked || x.IsActive))
            .OrderBy(x => x.StaffId).ToList();
        _grid.DataSource = filtered;
        _summary.Text = $"Hiển thị: {filtered.Count} / {_all.Count} nhân viên";
        // StaffView không có cột PasswordHash để tránh lộ bí mật.
        if (_grid.Columns.Contains(nameof(StaffView.Role)))
            _grid.Columns[nameof(StaffView.Role)]!.HeaderText = "Quyền";
        if (_grid.Columns.Contains(nameof(StaffView.IsActive)))
            _grid.Columns[nameof(StaffView.IsActive)]!.HeaderText = "Đang hoạt động";
    }

    private void SelectRow(int index)
    {
        if (index < 0 || _grid.Rows[index].DataBoundItem is not StaffView row) return;
        _selectedId = row.StaffId;
        _username.Text = row.Username;
        _fullName.Text = row.FullName;
        _role.SelectedItem = row.Role;
        _active.Checked = row.IsActive;
        // Khi sửa, để trống mật khẩu nghĩa là giữ nguyên.
        _newPassword.Clear();
        _newPassword.PlaceholderText = "Để trống nếu không đổi";
    }

    private void Clear()
    {
        _selectedId = 0;
        _username.Clear();
        _fullName.Clear();
        _newPassword.Clear();
        _role.SelectedItem = "Employee";
        _active.Checked = true;
        _newPassword.PlaceholderText = "Tối thiểu 8 ký tự";
        _grid.ClearSelection();
        _username.Focus();
    }

    private async Task ToggleStatusAsync()
    {
        if (_selectedId <= 0)
        {
            MessageBox.Show("Chọn tài khoản để khóa hoặc mở hoạt động.");
            return;
        }
        var selected = _all.SingleOrDefault(x => x.StaffId == _selectedId);
        if (selected == null)
        {
            MessageBox.Show("Tài khoản được chọn không còn trong danh sách.");
            return;
        }
        string action = selected.IsActive ? "khóa" : "mở khóa";
        if (!Ui.Confirm($"Xác nhận {action} tài khoản {selected.Username}?")) return;
        var draft = new StaffDraft(
            selected.StaffId,
            selected.Username,
            selected.FullName,
            selected.Role,
            !selected.IsActive,
            "");
        bool changed = await Ui.TryAsync(
            () => _runner.InvokeAsync(s => s.SaveStaffAsync(draft)), _toggle);
        if (!changed) return;
        Clear();
        await LoadAsync();
        Ui.Done("Đã cập nhật trạng thái nhân viên.");
    }

    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(_username.Text) || string.IsNullOrWhiteSpace(_fullName.Text))
        {
            MessageBox.Show("Hãy nhập tài khoản và họ tên.");
            return;
        }
        if (_selectedId == 0 && _newPassword.Text.Length < 8)
        {
            MessageBox.Show("Mật khẩu cho nhân viên mới cần ít nhất 8 ký tự.");
            return;
        }
        string role = _role.SelectedItem?.ToString() ?? "Employee";
        var draft = new StaffDraft(
            _selectedId,
            _username.Text.Trim(),
            _fullName.Text.Trim(),
            role,
            _active.Checked,
            _newPassword.Text);
        bool ok = await Ui.TryAsync(() => _runner.InvokeAsync(s => s.SaveStaffAsync(draft)), _save);
        if (!ok) return;
        Clear();
        await LoadAsync();
        Ui.Done("Đã lưu thông tin nhân viên. Mật khẩu được băm trước khi lưu.");
    }
}
