using PhoneStore.Business;
using PhoneStore.Data;
using PhoneStore.View.Infrastructure;

namespace PhoneStore.View.Forms;

public sealed class frmBrand : Form
{
    private readonly UiRunner _runner;
    private readonly SessionState _session;
    private readonly TextBox _name;
    private readonly TextBox _search;
    private readonly DataGridView _grid;
    private readonly Button _save;
    private int _currentId;
    private List<Brand> _all = new();

    public frmBrand(UiRunner runner, SessionState session)
    {
        _runner = runner;
        _session = session;
        Ui.ConfigureForm(this, "F4 — Quản lý thương hiệu");
        var fields = Ui.Toolbar();
        _name = Ui.Text(fields, "Tên thương hiệu", 250);
        _search = Ui.Text(fields, "Tìm kiếm", 240);
        _save = Ui.Button(fields, "Lưu", async (_, _) => await SaveAsync(), true);
        Ui.Button(fields, "Làm mới", (_, _) => Clear());
        Ui.Button(fields, "Xóa", async (_, _) => await DeleteAsync());
        _grid = Ui.Grid();
        Ui.EditorGrid(this, fields, _grid, 135);
        _grid.CellClick += (_, e) => SelectRow(e.RowIndex);
        _search.TextChanged += (_, _) => ApplyFilter();
        if (!_session.IsManager) _save.Enabled = false;
        Shown += async (_, _) => await LoadAsync();
    }
    private void ApplyFilter()
    {
        string term = _search.Text.Trim();
        _grid.DataSource = _all.Where(x => x.Name.Contains(term, StringComparison.OrdinalIgnoreCase)).OrderBy(x => x.BrandId).ToList();
    }
    private async Task LoadAsync()
    {
        await Ui.TryAsync(async () =>
        {
            _all = await _runner.InvokeAsync(s => s.ListAsync<Brand>());
            ApplyFilter();
        });
    }
    private void SelectRow(int row)
    {
        if (row < 0 || _grid.Rows[row].DataBoundItem is not Brand x) return;
        _currentId = x.BrandId;
        _name.Text = x.Name;
    }
    private void Clear()
    {
        _currentId = 0;
        _name.Clear();
        _grid.ClearSelection();
        _name.Focus();
    }
    private async Task SaveAsync()
    {
        bool ok = await Ui.TryAsync(() => _runner.InvokeAsync(s => s.SaveAsync(new Brand { Name = _name.Text }, _currentId)), _save);
        if (!ok) return;
        Clear();
        await LoadAsync();
        Ui.Done("Đã lưu thương hiệu.");
    }
    private async Task DeleteAsync()
    {
        if (!_session.IsManager) return;
        if (_currentId == 0) { MessageBox.Show("Chọn thương hiệu trước."); return; }
        if (!Ui.Confirm("Xóa thương hiệu này?")) return;
        bool ok = await Ui.TryAsync(() => _runner.InvokeAsync(s => s.DeleteAsync<Brand>(_currentId)));
        if (!ok) return;
        Clear();
        await LoadAsync();
    }
}
