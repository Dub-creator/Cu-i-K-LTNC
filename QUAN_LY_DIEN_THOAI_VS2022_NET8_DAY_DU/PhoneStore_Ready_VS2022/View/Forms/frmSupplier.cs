using PhoneStore.Business;
using PhoneStore.Data;
using PhoneStore.View.Infrastructure;

namespace PhoneStore.View.Forms;

public sealed class frmSupplier : Form
{
    private readonly UiRunner _runner;
    private readonly SessionState _session;
    private readonly DataGridView _grid;
    private readonly TextBox _name;
    private readonly TextBox _phone;
    private readonly TextBox _address;
    private readonly TextBox _search;
    private readonly CheckBox _active;
    private readonly Button _save;
    private int _id;
    private List<Supplier> _all = new();

    public frmSupplier(UiRunner runner, SessionState session)
    {
        _runner = runner;
        _session = session;
        Ui.ConfigureForm(this, "F6 — Quản lý nhà cung cấp");
        var fields = Ui.Toolbar();
        _name = Ui.Text(fields, "Tên nhà cung cấp", 230);
        _phone = Ui.Text(fields, "Số điện thoại", 165);
        _address = Ui.Text(fields, "Địa chỉ", 220);
        _active = Ui.Check(fields, "Đang hợp tác");
        _search = Ui.Text(fields, "Tìm theo tên / SĐT", 215);
        _save = Ui.Button(fields, "Lưu", async (_, _) => await SaveAsync(), true);
        Ui.Button(fields, "Mới", (_, _) => Clear());
        Ui.Button(fields, "Xóa", async (_, _) => await DeleteAsync());
        _grid = Ui.Grid();
        Ui.EditorGrid(this, fields, _grid, 170);
        _grid.CellClick += (_, e) => SelectRow(e.RowIndex);
        _search.TextChanged += (_, _) => ApplyFilter();
        _save.Enabled = _session.IsManager;
        Shown += async (_, _) => await LoadAsync();
    }
    private void ApplyFilter()
    {
        var term = _search.Text.Trim();
        _grid.DataSource = _all.Where(x => x.Name.Contains(term, StringComparison.OrdinalIgnoreCase) || x.PhoneNumber.Contains(term)).ToList();
    }
    private async Task LoadAsync()
    {
        await Ui.TryAsync(async () =>
        {
            _all = await _runner.InvokeAsync(s => s.ListAsync<Supplier>());
            ApplyFilter();
        });
    }
    private void SelectRow(int index)
    {
        if (index < 0 || _grid.Rows[index].DataBoundItem is not Supplier row) return;
        _id = row.SupplierId;
        _name.Text = row.Name;
        _phone.Text = row.PhoneNumber;
        _address.Text = row.Address;
        _active.Checked = row.IsActive;
    }
    private void Clear()
    {
        _id = 0;
        _name.Clear();
        _phone.Clear();
        _address.Clear();
        _active.Checked = true;
        _grid.ClearSelection();
        _name.Focus();
    }
    private async Task SaveAsync()
    {
        var supplier = new Supplier
        {
            Name = _name.Text, PhoneNumber = _phone.Text.Trim(),
            Address = _address.Text, IsActive = _active.Checked
        };
        bool ok = await Ui.TryAsync(() => _runner.InvokeAsync(s => s.SaveAsync(supplier, _id)), _save);
        if (!ok) return;
        Clear();
        await LoadAsync();
        Ui.Done("Đã lưu nhà cung cấp.");
    }
    private async Task DeleteAsync()
    {
        if (!_session.IsManager || _id <= 0) { MessageBox.Show("Chọn nhà cung cấp và kiểm tra quyền."); return; }
        if (!Ui.Confirm("Xóa nhà cung cấp này?")) return;
        if (!await Ui.TryAsync(() => _runner.InvokeAsync(s => s.DeleteAsync<Supplier>(_id)))) return;
        Clear();
        await LoadAsync();
    }
}
