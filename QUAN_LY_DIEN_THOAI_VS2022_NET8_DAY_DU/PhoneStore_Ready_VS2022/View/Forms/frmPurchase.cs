using PhoneStore.Business;
using PhoneStore.Data;
using PhoneStore.View.Infrastructure;

namespace PhoneStore.View.Forms;

// Thành viên C: nhập hàng, cập nhật kho và lập chứng từ trong một transaction.
public sealed class frmPurchase : Form
{
    private readonly UiRunner _runner;
    private readonly ComboBox _supplier;
    private readonly ComboBox _phone;
    private readonly NumericUpDown _quantity;
    private readonly NumericUpDown _cost;
    private readonly Button _confirm;
    private readonly DataGridView _cartGrid;
    private readonly DataGridView _historyGrid;
    private readonly Label _total;
    private readonly List<CartLine> _cart = new();
    private List<Phone> _phones = new();

    public frmPurchase(UiRunner runner)
    {
        _runner = runner;
        Ui.ConfigureForm(this, "F7 — Nhập hàng từ nhà cung cấp", 1170, 760);
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4, ColumnCount = 1, Padding = new Padding(8) };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 160));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 43));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 57));
        var fields = Ui.Toolbar();
        _supplier = Ui.Combo(fields, "Nhà cung cấp", 235);
        _phone = Ui.Combo(fields, "Điện thoại nhập", 260);
        _quantity = Ui.Number(fields, "Số lượng", 1, 1000, 125);
        _cost = Ui.Number(fields, "Giá nhập một máy (VNĐ)", 1, 1000000000M, 200);
        Ui.Button(fields, "Thêm / sửa dòng", (_, _) => AddLine(), true);
        Ui.Button(fields, "Bỏ dòng", (_, _) => RemoveLine());
        Ui.Button(fields, "Làm trống giỏ", (_, _) => ResetCart());
        Ui.Button(fields, "Tải sản phẩm", async (_, _) => await LoadAsync());
        _cartGrid = Ui.Grid();
        _historyGrid = Ui.Grid();
        _total = new Label { Text = "Tổng tiền nhập: 0 đ", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 11, FontStyle.Bold), Padding = new Padding(12, 8, 0, 0) };
        _confirm = new Button { Text = "Xác nhận nhập hàng (Transaction)", Width = 300, Height = 32 };
        _confirm.Click += async (_, _) => await ConfirmAsync();
        var totalBar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        _total.Width = 360;
        totalBar.Controls.Add(_total);
        totalBar.Controls.Add(_confirm);
        var tabs = new TabControl { Dock = DockStyle.Fill };
        var page = new TabPage("Lịch sử phiếu nhập");
        page.Controls.Add(_historyGrid);
        tabs.TabPages.Add(page);
        root.Controls.Add(fields, 0, 0);
        root.Controls.Add(_cartGrid, 0, 1);
        root.Controls.Add(totalBar, 0, 2);
        root.Controls.Add(tabs, 0, 3);
        Controls.Add(root);
        Shown += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        await Ui.TryAsync(async () =>
        {
            var suppliers = await _runner.InvokeAsync(s => s.ListAsync<Supplier>());
            _phones = await _runner.InvokeAsync(s => s.ListAsync<Phone>());
            var history = await _runner.InvokeAsync(s => s.ListAsync<Purchase>());
            _supplier.DataSource = suppliers.Where(x => x.IsActive).OrderBy(x => x.Name).ToList();
            _supplier.DisplayMember = nameof(Supplier.Name);
            _supplier.ValueMember = nameof(Supplier.SupplierId);
            _phone.DataSource = _phones.Where(x => x.IsActive).OrderBy(x => x.Name).ToList();
            _phone.DisplayMember = nameof(Phone.Name);
            _phone.ValueMember = nameof(Phone.PhoneId);
            _historyGrid.DataSource = history.OrderByDescending(x => x.CreatedAt).ToList();
            Ui.ShowMoneyColumn(_historyGrid, nameof(Purchase.Total));
            RefreshCart();
        });
    }

    private void AddLine()
    {
        if (_phone.SelectedItem is not Phone phone)
        {
            MessageBox.Show("Chưa có điện thoại để nhập. Hãy tạo ở màn hình Điện thoại trước.");
            return;
        }
        int quantity = (int)_quantity.Value;
        decimal cost = _cost.Value;
        if (quantity <= 0 || cost <= 0)
        {
            MessageBox.Show("Nhập số lượng và giá nhập hợp lệ.");
            return;
        }
        _cart.RemoveAll(x => x.PhoneId == phone.PhoneId);
        _cart.Add(new CartLine(phone.PhoneId, phone.Name, quantity, cost));
        RefreshCart();
    }

    private void RemoveLine()
    {
        if (_cartGrid.CurrentRow?.DataBoundItem is not CartLine line) return;
        _cart.RemoveAll(x => x.PhoneId == line.PhoneId);
        RefreshCart();
    }

    private void ResetCart()
    {
        _cart.Clear();
        RefreshCart();
    }

    private void RefreshCart()
    {
        _cartGrid.DataSource = null;
        _cartGrid.DataSource = _cart.OrderBy(x => x.PhoneId).ToList();
        Ui.ShowMoneyColumn(_cartGrid, nameof(CartLine.UnitPrice));
        Ui.ShowMoneyColumn(_cartGrid, nameof(CartLine.Subtotal));
        _total.Text = "Tổng tiền nhập: " + Ui.Money(_cart.Sum(x => x.Subtotal));
    }

    private async Task ConfirmAsync()
    {
        if (_supplier.SelectedValue is not int supplierId)
        {
            MessageBox.Show("Hãy chọn nhà cung cấp hoạt động.");
            return;
        }
        if (_cart.Count == 0)
        {
            MessageBox.Show("Hãy thêm ít nhất một điện thoại vào giỏ nhập.");
            return;
        }
        if (!Ui.Confirm("Xác nhận lập phiếu nhập và tăng tồn kho?")) return;
        int purchaseId = 0;
        bool ok = await Ui.TryAsync(async () =>
        {
            purchaseId = await _runner.InvokeAsync(s => s.PurchaseAsync(supplierId, _cart.ToList()));
        }, _confirm);
        if (!ok) return; // Lỗi thì rollback trong Service, GIỮ nguyên giỏ.
        ResetCart();
        await LoadAsync();
        Ui.Done("Đã lập phiếu nhập #" + purchaseId + ". Tồn kho đã tăng.");
    }
}
