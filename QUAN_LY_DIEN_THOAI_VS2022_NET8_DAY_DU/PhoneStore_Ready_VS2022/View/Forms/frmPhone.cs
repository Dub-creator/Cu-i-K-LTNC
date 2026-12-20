using PhoneStore.Business;
using PhoneStore.Data;
using PhoneStore.View.Infrastructure;

namespace PhoneStore.View.Forms;

// Thành viên B: màn hình quản lý chính, CRUD, tìm kiếm, lọc thương hiệu, ràng buộc tồn kho.
public sealed class frmPhone : Form
{
    private readonly UiRunner _runner;
    private readonly SessionState _session;
    private readonly TextBox _sku;
    private readonly TextBox _name;
    private readonly TextBox _color;
    private readonly TextBox _search;
    private readonly NumericUpDown _storage;
    private readonly NumericUpDown _price;
    private readonly ComboBox _brands;
    private readonly ComboBox _brandFilter;
    private readonly CheckBox _active;
    private readonly Button _saveButton;
    private readonly Button _deleteButton;
    private readonly DataGridView _grid;
    private readonly Label _stockLabel;
    private List<Phone> _all = new();
    private List<Brand> _brandList = new();
    private int _id;

    public frmPhone(UiRunner runner, SessionState session)
    {
        _runner = runner;
        _session = session;
        Ui.ConfigureForm(this, "F5 — Quản lý điện thoại", 1170, 760);
        var fields = Ui.Toolbar();
        _sku = Ui.Text(fields, "Mã SKU", 165);
        _name = Ui.Text(fields, "Tên điện thoại", 230);
        _brands = Ui.Combo(fields, "Thương hiệu", 170);
        _color = Ui.Text(fields, "Màu sắc", 130);
        _storage = Ui.Number(fields, "Dung lượng (GB)", 1, 2048, 150);
        _price = Ui.Number(fields, "Giá bán (VNĐ)", 1000, 1000000000, 175);
        _active = Ui.Check(fields, "Đang bán");
        _search = Ui.Text(fields, "Tìm SKU / tên", 200);
        _brandFilter = Ui.Combo(fields, "Lọc thương hiệu", 180);
        _stockLabel = new Label { Text = "Tồn kho: (chọn điện thoại)", Width = 190, Height = 33, Margin = new Padding(8, 23, 5, 2), ForeColor = Color.DarkBlue };
        fields.Controls.Add(_stockLabel);
        _saveButton = Ui.Button(fields, "Lưu", async (_, _) => await SaveAsync(), primary: true);
        _deleteButton = Ui.Button(fields, "Xóa", async (_, _) => await DeleteAsync());
        Ui.Button(fields, "Tạo mới", (_, _) => Clear());
        Ui.Button(fields, "Tải lại", async (_, _) => await LoadAsync());
        _grid = Ui.Grid();
        Ui.EditorGrid(this, fields, _grid, 220);
        _grid.CellClick += (_, e) => SelectRow(e.RowIndex);
        _search.TextChanged += (_, _) => ApplyFilter();
        _brandFilter.SelectedIndexChanged += (_, _) => ApplyFilter();
        _saveButton.Enabled = _session.IsManager;
        _deleteButton.Enabled = _session.IsManager;
        Shown += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        await Ui.TryAsync(async () =>
        {
            _brandList = await _runner.InvokeAsync(s => s.ListAsync<Brand>());
            _all = await _runner.InvokeAsync(s => s.ListAsync<Phone>());
            // Không gán chính đối tượng đang bind sang nhiều ComboBox.
            _brands.DataSource = _brandList.OrderBy(x => x.Name).ToList();
            _brands.DisplayMember = nameof(Brand.Name);
            _brands.ValueMember = nameof(Brand.BrandId);
            var filters = new List<Brand> { new Brand { BrandId = 0, Name = "Tất cả" } };
            filters.AddRange(_brandList.OrderBy(x => x.Name));
            _brandFilter.DataSource = filters;
            _brandFilter.DisplayMember = nameof(Brand.Name);
            _brandFilter.ValueMember = nameof(Brand.BrandId);
            ApplyFilter();
        });
    }

    private void ApplyFilter()
    {
        if (_grid.IsDisposed) return;
        string term = _search.Text.Trim();
        int filter = _brandFilter.SelectedValue is int selected ? selected : 0;
        _grid.DataSource = _all.Where(x =>
            (filter == 0 || x.BrandId == filter) &&
            (x.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
             x.SKU.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(x => x.PhoneId).ToList();
        Ui.ShowMoneyColumn(_grid, nameof(Phone.SalePrice));
        if (_grid.Columns.Contains(nameof(Phone.Stock)))
            _grid.Columns[nameof(Phone.Stock)]!.HeaderText = "Tồn kho (chỉ thay đổi qua nhập/bán)";
    }

    private void SelectRow(int index)
    {
        if (index < 0 || _grid.Rows[index].DataBoundItem is not Phone phone) return;
        _id = phone.PhoneId;
        _sku.Text = phone.SKU;
        _name.Text = phone.Name;
        _color.Text = phone.Color;
        _brands.SelectedValue = phone.BrandId;
        _storage.Value = Math.Clamp(phone.StorageGB, (int)_storage.Minimum, (int)_storage.Maximum);
        _price.Value = Math.Clamp(phone.SalePrice, _price.Minimum, _price.Maximum);
        _active.Checked = phone.IsActive;
        _stockLabel.Text = "Tồn kho hiện tại: " + phone.Stock;
    }

    private void Clear()
    {
        _id = 0;
        _sku.Clear();
        _name.Clear();
        _color.Clear();
        if (_brands.Items.Count > 0) _brands.SelectedIndex = 0;
        _storage.Value = 128;
        _price.Value = 15000000;
        _active.Checked = true;
        _stockLabel.Text = "Tồn kho sản phẩm mới: 0";
        _grid.ClearSelection();
        _sku.Focus();
    }

    private async Task SaveAsync()
    {
        if (_brands.SelectedValue is not int brandId)
        {
            MessageBox.Show("Cần có thương hiệu trước khi tạo điện thoại.");
            return;
        }
        var phone = new Phone
        {
            SKU = _sku.Text.Trim(), Name = _name.Text.Trim(),
            BrandId = brandId, Color = _color.Text.Trim(),
            StorageGB = (int)_storage.Value, SalePrice = _price.Value,
            IsActive = _active.Checked
        };
        bool success = await Ui.TryAsync(
            () => _runner.InvokeAsync(s => s.SaveAsync(phone, _id)), _saveButton);
        if (!success) return;
        Clear();
        await LoadAsync();
        Ui.Done("Điện thoại đã được lưu. Tồn kho chỉ thay đổi khi nhập/bán.");
    }

    private async Task DeleteAsync()
    {
        if (!_session.IsManager) return;
        if (_id == 0)
        {
            MessageBox.Show("Em hãy chọn một điện thoại trong bảng trước.");
            return;
        }
        if (!Ui.Confirm("Xóa điện thoại này? Không thể xóa nếu đã nhập/bán hoặc còn tồn.")) return;
        bool success = await Ui.TryAsync(
            () => _runner.InvokeAsync(s => s.DeleteAsync<Phone>(_id)), _deleteButton);
        if (!success) return;
        Clear();
        await LoadAsync();
    }
}
