using NetCafe.Core.Business;
using System.Drawing;
namespace NetCafe.WinForms;

// Thành viên C: mở phiên chơi, gọi dịch vụ, tính tiền và trả máy.
public class SessionForm : CafeForm
{
    private readonly CatalogService catalog;
    private readonly SessionService service;
    private readonly DataGridView sessions = Grid();
    private readonly DataGridView lines = Grid();
    private readonly ComboBox pc = Combo(200);
    private readonly ComboBox customer = Combo(200);
    private readonly ComboBox product = Combo(235);
    private readonly NumericUpDown quantity = Number(1000, 1);
    private readonly Label summary = new() { Text = "Chọn phiên để xem chi tiết", AutoSize = true, ForeColor = Teal, Margin = new Padding(8, 12, 8, 4) };
    public UserInfo User { get; set; } = null!;
    public SessionForm(CatalogService catalog, SessionService service) : base("Quản lý phiên chơi và thanh toán")
    {
        this.catalog = catalog;
        this.service = service;
        var openBar = Bar(LabelFor("Máy trống"), pc,
            LabelFor("Khách hàng"), customer,
            ButtonFor("Mở phiên chơi", OpenAsync),
            ButtonFor("Làm mới / cập nhật giờ", RefreshAsync),
            ButtonFor("Cập nhật phiên đã chọn", RefreshSelectedAsync));
        var actionBar = Bar(LabelFor("Dịch vụ"), product,
            LabelFor("SL"), quantity,
            ButtonFor("Gọi dịch vụ", AddServiceAsync),
            ButtonFor("Thanh toán", CheckoutAsync), summary);
        var grids = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4, ColumnCount = 1 };
        grids.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grids.RowStyles.Add(new RowStyle(SizeType.Percent, 65));
        grids.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grids.RowStyles.Add(new RowStyle(SizeType.Percent, 35));
        grids.Controls.Add(new Label { Text = "Phiên chơi đang hoạt động (chọn một dòng)", AutoSize = true, Margin = new Padding(4, 8, 4, 6) }, 0, 0);
        grids.Controls.Add(sessions, 0, 1);
        grids.Controls.Add(new Label { Text = "Chi tiết dịch vụ của phiên đã chọn", AutoSize = true, Margin = new Padding(4, 8, 4, 6) }, 0, 2);
        grids.Controls.Add(lines, 0, 3);
        Controls.Add(Page("Mở máy, gọi dịch vụ và thanh toán", grids, openBar, actionBar));
        sessions.CellClick += async (_, e) => { if (e.RowIndex >= 0) await RunAsync(ShowLinesAsync); };
        Load += async (_, _) => await RunAsync(RefreshAsync);
    }
    private async Task OpenAsync()
    {
        int pcId = ChoiceId(pc);
        int customerId = ChoiceId(customer);
        int? id = customerId == 0 ? null : customerId;
        int sessionId = await service.OpenAsync(pcId, id, User.Id);
        await RefreshAsync();
        Ok($"Đã mở phiên #{sessionId}. Máy chuyển sang Đang chơi.");
    }
    private async Task AddServiceAsync()
    {
        var row = Selected<SessionRow>(sessions);
        var productId = ChoiceId(product);
        await service.AddServiceAsync(row.Id, productId, (int)quantity.Value);
        await LoadAsync(row.Id);
        Ok("Đã tạo order và trừ tồn kho. Vào Kho & dịch vụ để xác nhận giao món.");
    }
    private async Task CheckoutAsync()
    {
        var row = Selected<SessionRow>(sessions);
        var confirm = MessageBox.Show(this,
            $"Kết thúc phiên {row.Computer}?\nTạm tính: {row.Total:N0} đ.\nTiền giờ sẽ tính lại tại lúc xác nhận.",
            "Xác nhận thanh toán", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (confirm != DialogResult.Yes) return;
        var invoice = await service.CheckoutAsync(row.Id, User.Id);
        await RefreshAsync();
        Ok($"Hóa đơn #{invoice.Id}\nThời gian: {invoice.Minutes} phút\nTiền giờ: {invoice.TimeFee:N0} đ\nDịch vụ: {invoice.ServiceFee:N0} đ\nTổng: {invoice.Total:N0} đ\nMáy đã được trả.");
    }
    private Task RefreshSelectedAsync()
    {
        var row = Selected<SessionRow>(sessions);
        return LoadAsync(row.Id);
    }
    private Task RefreshAsync()
    {
        return LoadAsync(null);
    }
    private async Task LoadAsync(int? keepSession)
    {
        var pcs = await catalog.ComputersAsync();
        var customers = await catalog.CustomersAsync();
        var products = await catalog.ProductsAsync();
        Choices(pc, pcs.Where(x => x.Status == "Trống").Select(x => new Choice(x.Id, $"{x.Code} | {x.Rate:N0} đ/h")));
        Choices(customer, new[] { new Choice(0, "Khách vãng lai") }.Concat(customers.Where(x => x.Enabled).Select(x => new Choice(x.Id, x.Name))));
        Choices(product, products.Where(x => x.Enabled && x.Stock > 0).Select(x => new Choice(x.Id, $"{x.Name} | {x.Price:N0} đ | tồn {x.Stock}")));
        var data = await service.ActiveAsync();
        Bind(sessions, data,
            (nameof(SessionRow.Id), "Phiên"),
            (nameof(SessionRow.Computer), "Máy"),
            (nameof(SessionRow.Customer), "Khách"),
            (nameof(SessionRow.Started), "Bắt đầu"),
            (nameof(SessionRow.Rate), "Giá/giờ"),
            (nameof(SessionRow.Minutes), "Phút"),
            (nameof(SessionRow.TimeFee), "Tiền giờ"),
            (nameof(SessionRow.ServiceFee), "Dịch vụ"),
            (nameof(SessionRow.Total), "Tạm tính"));
        BindLines(new List<LineRow>());
        summary.Text = $"{data.Count} máy đang chơi";
        if (keepSession.HasValue)
        {
            foreach (DataGridViewRow r in sessions.Rows)
            {
                if (r.DataBoundItem is SessionRow item && item.Id == keepSession.Value)
                {
                    sessions.CurrentCell = r.Cells.Cast<DataGridViewCell>().First(c => c.Visible);
                    r.Selected = true;
                    await ShowLinesAsync();
                    break;
                }
            }
        }
    }
    private async Task ShowLinesAsync()
    {
        var row = Selected<SessionRow>(sessions);
        var data = await service.LinesAsync(row.Id);
        BindLines(data);
        summary.Text = $"{row.Computer} | Tạm tính {row.Total:N0} đ";
    }
    private void BindLines(List<LineRow> data)
    {
        Bind(lines, data, (nameof(LineRow.Product), "Dịch vụ"),
            (nameof(LineRow.Quantity), "Số lượng"),
            (nameof(LineRow.UnitPrice), "Đơn giá"),
            (nameof(LineRow.Total), "Thành tiền"), (nameof(LineRow.Delivered), "Đã giao"));
    }
}
