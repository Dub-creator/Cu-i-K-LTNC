using PhoneStore.Business;
using PhoneStore.Data;
using PhoneStore.View.Infrastructure;

namespace PhoneStore.View.Forms;

public sealed class frmCustomer : Form
{
    private readonly UiRunner _runner;
    private readonly DataGridView _grid;
    private readonly TextBox _name;
    private readonly TextBox _phone;
    private readonly TextBox _search;
    private readonly Button _save;
    private List<Customer> _all = new();
    private int _id;

    public frmCustomer(UiRunner runner)
    {
        _runner = runner;
        Ui.ConfigureForm(this, "F8 — Quản lý khách hàng");
        var fields = Ui.Toolbar();
        _name = Ui.Text(fields, "Họ tên khách", 270);
        _phone = Ui.Text(fields, "Số điện thoại", 190);
        _search = Ui.Text(fields, "Tìm tên / số", 230);
        _save = Ui.Button(fields, "Lưu", async (_, _) => await SaveAsync(), true);
        Ui.Button(fields, "Mới", (_, _) => Clear());
        Ui.Button(fields, "Xóa", async (_, _) => await DeleteAsync());
        _grid = Ui.Grid();
        Ui.EditorGrid(this, fields, _grid, 135);
        _grid.CellClick += (_, e) => SelectRow(e.RowIndex);
        _search.TextChanged += (_, _) => ApplyFilter();
        Shown += async (_, _) => await LoadAsync();
    }
    private void ApplyFilter()
    {
        string term = _search.Text.Trim();
        _grid.DataSource = _all.Where(x => x.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) || x.PhoneNumber.Contains(term)).ToList();
    }
    private async Task LoadAsync()
    {
        await Ui.TryAsync(async () =>
        {
            _all = await _runner.InvokeAsync(s => s.ListAsync<Customer>());
            ApplyFilter();
        });
    }
    private void SelectRow(int i)
    {
        if (i < 0 || _grid.Rows[i].DataBoundItem is not Customer row) return;
        _id = row.CustomerId;
        _name.Text = row.FullName;
        _phone.Text = row.PhoneNumber;
    }
    private void Clear()
    {
        _id = 0;
        _name.Clear();
        _phone.Clear();
        _grid.ClearSelection();
        _name.Focus();
    }
    private async Task SaveAsync()
    {
        var customer = new Customer { FullName = _name.Text, PhoneNumber = _phone.Text.Trim() };
        bool ok = await Ui.TryAsync(() => _runner.InvokeAsync(s => s.SaveAsync(customer, _id)), _save);
        if (!ok) return;
        Clear();
        await LoadAsync();
        Ui.Done("Đã lưu khách hàng.");
    }
    private async Task DeleteAsync()
    {
        if (_id == 0) { MessageBox.Show("Chọn khách hàng cần xóa."); return; }
        if (!Ui.Confirm("Xóa khách hàng này?")) return;
        if (!await Ui.TryAsync(() => _runner.InvokeAsync(s => s.DeleteAsync<Customer>(_id)))) return;
        Clear();
        await LoadAsync();
    }
}
