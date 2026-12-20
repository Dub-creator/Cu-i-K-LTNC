using PhoneStore.Business;
using PhoneStore.View.Infrastructure;

namespace PhoneStore.View.Forms;

public sealed class frmReport : Form
{
    private readonly UiRunner _runner;
    private readonly DateTimePicker _from;
    private readonly DateTimePicker _to;
    private readonly Button _load;
    private readonly DataGridView _sales = Ui.Grid();
    private readonly DataGridView _top = Ui.Grid();
    private readonly Label _revenue;

    public frmReport(UiRunner runner)
    {
        _runner = runner;
        Ui.ConfigureForm(this, "F3 — Thống kê doanh thu", 1150, 750);
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1 };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        var fields = Ui.Toolbar();
        _from = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 130, Value = DateTime.Today.AddDays(-30), Margin = new Padding(10, 20, 5, 0) };
        _to = new DateTimePicker { Format = DateTimePickerFormat.Short, Width = 130, Value = DateTime.Today, Margin = new Padding(10, 20, 5, 0) };
        fields.Controls.Add(new Label { Text = "Từ ngày", AutoSize = true, Margin = new Padding(12, 26, 3, 2) });
        fields.Controls.Add(_from);
        fields.Controls.Add(new Label { Text = "Đến ngày", AutoSize = true, Margin = new Padding(12, 26, 3, 2) });
        fields.Controls.Add(_to);
        _load = Ui.Button(fields, "Xem thống kê", async (_, _) => await LoadAsync(), primary: true);
        var tabs = new TabControl { Dock = DockStyle.Fill };
        var t1 = new TabPage("Hóa đơn đã thanh toán");
        var t2 = new TabPage("Điện thoại bán chạy");
        t1.Controls.Add(_sales);
        t2.Controls.Add(_top);
        tabs.TabPages.Add(t1);
        tabs.TabPages.Add(t2);
        _revenue = new Label { Text = "Tổng doanh thu: 0 đ", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 13, FontStyle.Bold), Padding = new Padding(10, 0, 0, 0) };
        root.Controls.Add(fields, 0, 0);
        root.Controls.Add(tabs, 0, 1);
        root.Controls.Add(_revenue, 0, 2);
        Controls.Add(root);
        Shown += async (_, _) => await LoadAsync();
    }
    private async Task LoadAsync()
    {
        SalesReport? report = null;
        bool ok = await Ui.TryAsync(async () => report = await _runner.InvokeAsync(s => s.ReportAsync(_from.Value.Date, _to.Value.Date)), _load);
        if (!ok || report == null) return;
        _sales.DataSource = report.Sales;
        _top.DataSource = report.TopProducts;
        Ui.ShowMoneyColumn(_sales, nameof(SaleRow.Total));
        Ui.ShowMoneyColumn(_top, nameof(TopProduct.Revenue));
        _revenue.Text = "Tổng doanh thu: " + Ui.Money(report.Revenue);
    }
}
