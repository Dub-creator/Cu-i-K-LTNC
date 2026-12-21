using NetCafe.Core.Business;
using System.Drawing;
namespace NetCafe.WinForms;
public class ReportForm : CafeForm
{
    private readonly SessionService service;
    private readonly DataGridView grid = Grid();
    private readonly DateTimePicker from = new() { Format = DateTimePickerFormat.Short, Width = 130, Value = DateTime.Today };
    private readonly DateTimePicker to = new() { Format = DateTimePickerFormat.Short, Width = 130, Value = DateTime.Today };
    private readonly Label total = new() { AutoSize = true, ForeColor = Teal, Font = new Font("Segoe UI", 13, FontStyle.Bold), Margin = new Padding(8, 10, 8, 4) };
    public ReportForm(SessionService service) : base("Hóa đơn và doanh thu")
    {
        this.service = service;
        Controls.Add(Page("Hóa đơn đã thanh toán", grid, Bar(LabelFor("Từ ngày"), from, LabelFor("Đến ngày"), to, ButtonFor("Thống kê", RefreshAsync), total)));
        Shown += async (_, _) => await RunAsync(RefreshAsync);
    }
    private async Task RefreshAsync()
    {
        if (from.Value.Date > to.Value.Date) throw new ArgumentException("Khoảng ngày không hợp lệ.");
        var data = await service.InvoicesAsync(from.Value, to.Value);
        Bind(grid, data, (nameof(InvoiceRow.Id), "Hóa đơn"), (nameof(InvoiceRow.SessionId), "Phiên"), (nameof(InvoiceRow.Computer), "Máy"), (nameof(InvoiceRow.Customer), "Khách"), (nameof(InvoiceRow.PaidAt), "Thanh toán"), (nameof(InvoiceRow.Minutes), "Phút"), (nameof(InvoiceRow.TimeFee), "Tiền giờ"), (nameof(InvoiceRow.ServiceFee), "Dịch vụ"), (nameof(InvoiceRow.Total), "Tổng (đ)"));
        total.Text = $"{data.Count} hóa đơn | Giờ: {data.Sum(x => x.TimeFee):N0} đ | Dịch vụ: {data.Sum(x => x.ServiceFee):N0} đ | Tổng: {data.Sum(x => x.Total):N0} đ";
    }
}
