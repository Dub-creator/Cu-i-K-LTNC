using PhoneStore.Business;
using PhoneStore.Data;
using PhoneStore.View.Infrastructure;

namespace PhoneStore.View.Forms;

// Thành viên C: giỏ hàng tạm, xác nhận tiền mặt, hóa đơn + chi tiết + giảm tồn kho.
public sealed class frmSale : Form
{
    private readonly UiRunner _runner;
    private readonly ComboBox _customer;
    private readonly ComboBox _phone;
    private readonly NumericUpDown _quantity;
    private readonly NumericUpDown _cash;
    private readonly Button _payButton;
    private readonly Button _reloadButton;
    private readonly DataGridView _cartGrid;
    private readonly DataGridView _historyGrid;
    private readonly Label _totalLabel;
    private readonly Label _changeLabel;
    private readonly List<CartLine> _cart = new();
    private List<Phone> _available = new();
    private decimal Total => _cart.Sum(x => x.Subtotal);

    public frmSale(UiRunner runner)
    {
        _runner = runner;
        Ui.ConfigureForm(this, "F9 — Bán điện thoại và thanh toán", 1220, 800);
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(8) };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 145));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 65));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        var controls = Ui.Toolbar();
        _customer = Ui.Combo(controls, "Khách hàng (có thể khách lẻ)", 230);
        _phone = Ui.Combo(controls, "Điện thoại", 285);
        _quantity = Ui.Number(controls, "Số lượng", 1, 1000, 128);
        _cash = Ui.Number(controls, "Tiền khách đưa (VNĐ)", 0, 1000000000000M, 225);
        Ui.Button(controls, "Thêm / sửa dòng", (_, _) => AddLine(), true);
        Ui.Button(controls, "Bỏ dòng", (_, _) => RemoveLine());
        Ui.Button(controls, "Làm trống giỏ", (_, _) => ResetCart());
        _reloadButton = Ui.Button(controls, "Tải lại giá/tồn", async (_, _) => await LoadAsync());
        _cartGrid = Ui.Grid();
        _historyGrid = Ui.Grid();
        _totalLabel = new Label { AutoSize = false, Width = 400, Height = 30, Font = new Font("Segoe UI", 11, FontStyle.Bold), Margin = new Padding(8, 6, 0, 0) };
        _changeLabel = new Label { AutoSize = false, Width = 260, Height = 30, Margin = new Padding(5, 8, 0, 0) };
        _payButton = new Button { Text = "Thanh toán (Transaction)", Width = 260, Height = 33, BackColor = Color.FromArgb(27, 105, 192), ForeColor = Color.White, Margin = new Padding(5, 3, 0, 0) };
        _payButton.Click += async (_, _) => await PayAsync();
        _cash.ValueChanged += (_, _) => UpdateTotals();
        var totals = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoScroll = true };
        totals.Controls.Add(_totalLabel);
        totals.Controls.Add(_changeLabel);
        totals.Controls.Add(_payButton);
        var historyTab = new TabControl { Dock = DockStyle.Fill };
        var historyPage = new TabPage("Các hóa đơn bán hàng");
        historyPage.Controls.Add(_historyGrid);
        historyTab.TabPages.Add(historyPage);
        root.Controls.Add(controls, 0, 0);
        root.Controls.Add(_cartGrid, 0, 1);
        root.Controls.Add(totals, 0, 2);
        root.Controls.Add(historyTab, 0, 3);
        Controls.Add(root);
        Shown += async (_, _) => await LoadAsync();
        UpdateTotals();
    }

    private async Task LoadAsync()
    {
        bool ok = await Ui.TryAsync(async () =>
        {
            var customers = await _runner.InvokeAsync(s => s.ListAsync<Customer>());
            var phones = await _runner.InvokeAsync(s => s.ListAsync<Phone>());
            var invoices = await _runner.InvokeAsync(s => s.ListAsync<Sale>());
            customers.Insert(0, new Customer { CustomerId = 0, FullName = "Khách lẻ (không lưu hồ sơ)" });
            _customer.DataSource = customers;
            _customer.DisplayMember = nameof(Customer.FullName);
            _customer.ValueMember = nameof(Customer.CustomerId);
            _available = phones.Where(x => x.IsActive).OrderBy(x => x.Name).ToList();
            _phone.DataSource = _available;
            _phone.DisplayMember = nameof(Phone.Name);
            _phone.ValueMember = nameof(Phone.PhoneId);
            _historyGrid.DataSource = invoices.OrderByDescending(x => x.PaidAt).ToList();
            Ui.ShowMoneyColumn(_historyGrid, nameof(Sale.Total));
        }, _reloadButton);
        if (!ok) return;
        UpdateTotals();
    }

    private void AddLine()
    {
        if (_phone.SelectedItem is not Phone phone)
        {
            MessageBox.Show("Chưa có điện thoại đang bán.");
            return;
        }
        int quantity = (int)_quantity.Value;
        if (quantity > phone.Stock)
        {
            MessageBox.Show($"Chỉ còn {phone.Stock} máy trong kho. Hãy giảm số lượng.");
            return;
        }
        _cart.RemoveAll(x => x.PhoneId == phone.PhoneId);
        _cart.Add(new CartLine(phone.PhoneId, phone.Name, quantity, phone.SalePrice));
        UpdateCartGrid();
    }

    private void RemoveLine()
    {
        if (_cartGrid.CurrentRow?.DataBoundItem is not CartLine chosen) return;
        _cart.RemoveAll(x => x.PhoneId == chosen.PhoneId);
        UpdateCartGrid();
    }

    private void ResetCart()
    {
        _cart.Clear();
        UpdateCartGrid();
        _cash.Value = 0;
    }

    private void UpdateCartGrid()
    {
        _cartGrid.DataSource = null;
        _cartGrid.DataSource = _cart.OrderBy(x => x.PhoneId).ToList();
        Ui.ShowMoneyColumn(_cartGrid, nameof(CartLine.UnitPrice));
        Ui.ShowMoneyColumn(_cartGrid, nameof(CartLine.Subtotal));
        UpdateTotals();
    }

    private void UpdateTotals()
    {
        _totalLabel.Text = "Tổng cộng: " + Ui.Money(Total);
        decimal change = _cash.Value - Total;
        _changeLabel.Text = "Tiền thừa: " + Ui.Money(Math.Max(0, change));
        _changeLabel.ForeColor = change < 0 ? Color.DarkRed : Color.DarkGreen;
    }

    private async Task PayAsync()
    {
        if (_cart.Count == 0)
        {
            MessageBox.Show("Giỏ hàng chưa có sản phẩm.");
            return;
        }
        if (_cash.Value < Total)
        {
            MessageBox.Show("Tiền khách đưa không đủ tổng thanh toán.");
            return;
        }
        if (!Ui.Confirm("Xác nhận khách đã trả tiền mặt và trừ tồn kho?")) return;
        int? customerId = _customer.SelectedValue is int id && id > 0 ? id : null;
        decimal cash = _cash.Value;
        decimal totalBefore = Total;
        int saleId = 0;
        bool success = await Ui.TryAsync(async () =>
        {
            // Service kiểm tra lại tồn và giá, sau đó ghi ba bảng cùng transaction.
            saleId = await _runner.InvokeAsync(s => s.SaleAsync(customerId, _cart.ToList(), cash));
        }, _payButton);
        if (!success) return; // Có lỗi: không xóa giỏ, giao tác đã rollback.
        ResetCart();
        await LoadAsync();
        Ui.Done("Thanh toán hóa đơn #" + saleId + " thành công. Tiền thừa: " + Ui.Money(cash - totalBefore));
    }
}
