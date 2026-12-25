using System.Drawing;
using NetCafe.Core.Business;
using NetCafe.Core.DataAccess;
namespace NetCafe.WinForms;

// Thành viên A: quản lý phòng, máy và trạng thái bảo trì.
public class MachineForm : CafeForm
{
    public UserInfo User { get; set; } = null!;
    internal StationPortal? Portal { get; set; }
    private readonly ContextMenuStrip stationMenu = new();
    private readonly CatalogService service;
    private readonly SessionService sessions;
    private List<SessionRow> activeSessions = new();
    private record StationRow(int Id, string Code, string Status, string Customer, string Started, string Elapsed, decimal Total, string Room, decimal Rate);
    private readonly DataGridView roomGrid = Grid();
    private readonly DataGridView pcGrid = Grid();
    private readonly TextBox roomName = Input(190);
    private readonly NumericUpDown rate = Number(value: 8000);
    private readonly CheckBox roomEnabled = Check("Hoạt động", true);
    private readonly TextBox code = Input(140);
    private readonly ComboBox roomCombo = Combo(200);
    private readonly CheckBox maintenance = Check("Bảo trì");
    private readonly TextBox search = Input(180);
    private readonly Label machineSummary = new() { AutoSize = true, ForeColor = Teal, Margin = new Padding(8, 10, 8, 4) };
    private readonly ComboBox statusFilter = Combo(145);
    private readonly System.Windows.Forms.Timer elapsedTimer = new() { Interval = 5000 };
    private bool binding;
    private int roomId;
    private int pcId;
    private List<ComputerRow> computers = new();
    private List<Room> rooms = new();
    public MachineForm(CatalogService service, SessionService sessions) : base("Quản lý máy tính và phòng")
    {
        this.service = service; this.sessions = sessions;
        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(16, 7) };
        var roomEditor = Bar(
            LabelFor("Tên phòng"), roomName,
            LabelFor("Giá/giờ"), rate, roomEnabled,
            ButtonFor("Thêm mới", NewRoomAsync),
            ButtonFor("Lưu phòng", SaveRoomAsync), ButtonFor("Xóa phòng", DeleteRoomAsync),
            ButtonFor("Làm mới", RefreshAsync));
        var pcEditor = Bar(
            LabelFor("Mã máy"), code,
            LabelFor("Phòng"), roomCombo, maintenance,
            ButtonFor("Thêm mới", NewPcAsync),
            ButtonFor("Lưu máy", SavePcAsync), ButtonFor("Xóa máy", DeletePcAsync));
        statusFilter.Items.AddRange(new object[] { "Tất cả", "Trống", "Đang chơi", "Bảo trì", "Phòng đóng" });
        statusFilter.SelectedIndex = 0;
        var filters = Bar(
            LabelFor("Tìm mã/phòng/trạng thái"), search,
            statusFilter, ButtonFor("Tìm", FilterAsync),
            ButtonFor("Bỏ lọc", ClearFilterAsync),
            ButtonFor("Làm mới", RefreshAsync), machineSummary);
        tabs.TabPages.Add(Tab("Máy tính", Page("Máy trạm / Điều hành", pcGrid, filters, pcEditor)));
        tabs.TabPages.Add(Tab("Phòng máy", Page("Danh sách phòng và giá giờ", roomGrid, roomEditor)));
        Controls.Add(tabs);
        roomGrid.SelectionChanged += (_, _) => { if (!binding && roomGrid.SelectedRows.Count > 0) SelectRoom(); };
        pcGrid.SelectionChanged += (_, _) => { if (!binding && pcGrid.SelectedRows.Count > 0) SelectPc(); };
        pcGrid.CellFormatting += (_, e) => {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || pcGrid.Rows[e.RowIndex].DataBoundItem is not StationRow row) return;
            string property = pcGrid.Columns[e.ColumnIndex].DataPropertyName;
            if (property == nameof(StationRow.Status)) {
                e.CellStyle!.BackColor = row.Status == "Đang chơi" ? Color.FromArgb(221,233,255) : row.Status == "Trống" ? Color.FromArgb(221,245,225) : Color.FromArgb(255,235,207);
                e.CellStyle.ForeColor = row.Status == "Đang chơi" ? Color.RoyalBlue : row.Status == "Trống" ? Color.SeaGreen : Color.SaddleBrown;
            } else if (row.Status == "Đang chơi") {
                var session = activeSessions.FirstOrDefault(x => x.Computer == row.Code);
                if (session == null) return;
                var minutes = SessionService.BillMinutes(session.Started, DateTime.Now);
                if (property == nameof(StationRow.Elapsed)) { e.Value = $"{minutes / 60}h {minutes % 60:00}p"; e.FormattingApplied = true; e.CellStyle!.ForeColor = Color.Firebrick; }
                if (property == nameof(StationRow.Total)) { e.Value = (SessionService.BillTime(minutes, session.Rate) + session.ServiceFee).ToString("N0"); e.FormattingApplied = true; }
            }
        };
        BuildStationMenu();
        elapsedTimer.Tick += async (_, _) => {
            pcGrid.Invalidate();
            if (!stationMenu.Visible && !IsBusy) await RunAsync(async () => {
                try { await PollStationsAsync(); }
                catch { machineSummary.Text = "Mất kết nối cập nhật tự động. Bấm Làm mới để kiểm tra."; }
            });
        };
        elapsedTimer.Start();
        Disposed += (_, _) => { elapsedTimer.Dispose(); stationMenu.Dispose(); };
        Load += async (_, _) => await RunAsync(RefreshAsync);
    }
    private void BuildStationMenu()
    {
        var title = new ToolStripMenuItem { Enabled = false };
        var guest = new ToolStripMenuItem("Mở máy cho khách vãng lai");
        var pay = new ToolStripMenuItem("Kết thúc phiên / thanh toán");
        var openLink = new ToolStripMenuItem("Mở trang đăng nhập khách (trình duyệt)");
        var copyLink = new ToolStripMenuItem("Sao chép link đăng nhập của máy");
        var refresh = new ToolStripMenuItem("Cập nhật trạng thái");
        stationMenu.Items.AddRange(new ToolStripItem[] { title, new ToolStripSeparator(), guest, pay, new ToolStripSeparator(), openLink, copyLink, refresh });
        pcGrid.CellMouseDown += (_, e) => {
            if (e.Button != MouseButtons.Right || e.RowIndex < 0 || e.ColumnIndex < 0 || IsBusy) return;
            pcGrid.ClearSelection(); pcGrid.CurrentCell = pcGrid.Rows[e.RowIndex].Cells[e.ColumnIndex]; pcGrid.Rows[e.RowIndex].Selected = true;
        };
        pcGrid.ContextMenuStrip = stationMenu;
        stationMenu.Opening += (_, e) => {
            var hit = pcGrid.HitTest(pcGrid.PointToClient(Cursor.Position).X, pcGrid.PointToClient(Cursor.Position).Y);
            if (IsBusy || hit.RowIndex < 0 || pcGrid.SelectedRows.Count == 0 || pcGrid.SelectedRows[0].DataBoundItem is not StationRow row) { e.Cancel = true; return; }
            title.Text = $"{row.Code} • {row.Status} • {row.Rate:N0} đ/giờ";
            guest.Enabled = row.Status == "Trống"; pay.Enabled = row.Status == "Đang chơi";
            openLink.Enabled = copyLink.Enabled = Portal != null;
        };
        guest.Click += async (_, _) => await RunAsync(async () => {
            var row = Selected<StationRow>(pcGrid);
            if (!Confirm($"Mở {row.Code} cho khách vãng lai? Giá {row.Rate:N0} đ/giờ.")) return;
            int id = await sessions.OpenAsync(row.Id, null, User.Id);
            await PollStationsAsync(); Ok($"Đã mở {row.Code} • phiên #{id}.");
        });
        pay.Click += async (_, _) => await RunAsync(async () => {
            var row = Selected<StationRow>(pcGrid);
            var session = (await sessions.ActiveAsync()).SingleOrDefault(x => x.Computer == row.Code) ?? throw new InvalidOperationException("Máy không còn phiên chơi.");
            if (!Confirm($"Thanh toán {row.Code}? Tạm tính {session.Total:N0} đ; tiền giờ tính lại khi xác nhận.")) return;
            var invoice = await sessions.CheckoutAsync(session.Id, User.Id);
            await PollStationsAsync(); Ok($"Hóa đơn #{invoice.Id} • {invoice.Total:N0} đ. Đã trả máy.");
        });
        openLink.Click += async (_, _) => await RunAsync(() => {
            var row = Selected<StationRow>(pcGrid); var url = Portal!.Link(row.Code);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
            return Task.CompletedTask;
        });
        copyLink.Click += async (_, _) => await RunAsync(() => {
            var row = Selected<StationRow>(pcGrid); Clipboard.SetText(Portal!.Link(row.Code));
            Ok("Đã sao chép link. Mở trên trình duyệt máy tương ứng. Link mặc định chỉ dùng trên máy quầy; xem README để thiết lập LAN HTTPS.");
            return Task.CompletedTask;
        });
        refresh.Click += async (_, _) => await RunAsync(PollStationsAsync);
    }
    private async Task PollStationsAsync()
    {
        var fresh = await service.ComputersAsync(); var active = await sessions.ActiveAsync();
        bool changed = !fresh.SequenceEqual(computers) || !active.Select(x => (x.Id, x.Computer, x.Customer, x.Started, x.ServiceFee)).SequenceEqual(activeSessions.Select(x => (x.Id, x.Computer, x.Customer, x.Started, x.ServiceFee)));
        computers = fresh; activeSessions = active;
        if (changed) RenderStations(false);
        else { pcGrid.Invalidate(); if (machineSummary.Text.StartsWith("Mất kết nối")) RenderStations(false); }
    }
    private void SelectRoom()
    {
        if (roomGrid.SelectedRows[0].DataBoundItem is not Room room) return;
        roomId = room.Id;
        roomName.Text = room.Name;
        rate.Value = room.HourlyRate;
        roomEnabled.Checked = room.Enabled;
    }
    private void SelectPc()
    {
        if (pcGrid.SelectedRows[0].DataBoundItem is not StationRow row) return;
        var pc = computers.Single(x => x.Id == row.Id);
        pcId = pc.Id;
        code.Text = pc.Code;
        roomCombo.SelectedValue = pc.RoomId;
        maintenance.Checked = pc.Maintenance;
    }
    private Task NewRoomAsync()
    {
        roomId = 0;
        roomName.Clear();
        rate.Value = 8000;
        roomEnabled.Checked = true;
        roomGrid.ClearSelection(); roomGrid.CurrentCell = null;
        roomName.Focus();
        return Task.CompletedTask;
    }
    private Task NewPcAsync()
    {
        pcId = 0;
        code.Clear();
        maintenance.Checked = false;
        pcGrid.ClearSelection(); pcGrid.CurrentCell = null;
        if (roomCombo.Items.Count > 0) roomCombo.SelectedIndex = 0;
        code.Focus();
        return Task.CompletedTask;
    }
    private async Task SaveRoomAsync()
    {
        await service.SaveRoomAsync(roomId, roomName.Text, rate.Value, roomEnabled.Checked);
        await RefreshAsync();
        Ok("Đã lưu phòng.");
    }
    private async Task SavePcAsync()
    {
        await service.SaveComputerAsync(pcId, code.Text, ChoiceId(roomCombo), maintenance.Checked);
        await RefreshAsync();
        Ok("Đã lưu máy.");
    }
    private async Task DeletePcAsync()
    {
        var row = Selected<StationRow>(pcGrid); if (!Confirm($"Xóa máy {row.Code}?")) return;
        await service.DeleteComputerAsync(row.Id); await RefreshAsync(); Ok("Đã xóa máy.");
    }
    private async Task DeleteRoomAsync()
    {
        var row = Selected<Room>(roomGrid); if (!Confirm($"Xóa phòng {row.Name}?")) return;
        await service.DeleteRoomAsync(row.Id); await RefreshAsync(); Ok("Đã xóa phòng.");
    }
    private async Task RefreshAsync()
    {
        rooms = await service.RoomsAsync();
        computers = await service.ComputersAsync();
        activeSessions = await sessions.ActiveAsync();
        binding = true;
        try {
        Bind(roomGrid, rooms,
            (nameof(Room.Id), "ID"),
            (nameof(Room.Name), "Tên phòng"),
            (nameof(Room.HourlyRate), "Giá/giờ (đ)"),
            (nameof(Room.Enabled), "Hoạt động"));
        Choices(roomCombo, rooms.Select(r => new Choice(r.Id, r.Name)));
        await NewRoomAsync();
        await NewPcAsync();
        await FilterAsync();
        } finally { binding = false; }
    }
    private Task ClearFilterAsync()
    {
        search.Clear();
        statusFilter.SelectedIndex = 0;
        return FilterAsync();
    }
    private Task FilterAsync() { RenderStations(true); return Task.CompletedTask; }
    private void RenderStations(bool resetEditor)
    {
        int? previous = pcGrid.SelectedRows.Count > 0 && pcGrid.SelectedRows[0].DataBoundItem is StationRow selected ? selected.Id : null;
        var key = search.Text.Trim();
        var rows = computers.Where(x => x.Code.Contains(key, StringComparison.OrdinalIgnoreCase)
            || x.Room.Contains(key, StringComparison.OrdinalIgnoreCase)
            || x.Status.Contains(key, StringComparison.OrdinalIgnoreCase))
            .Where(x => statusFilter.SelectedIndex <= 0 || x.Status == statusFilter.SelectedItem?.ToString()).ToList();
        machineSummary.Text = $"Hiện {rows.Count}/{computers.Count} máy | Trống: {computers.Count(x => x.Status == "Trống")} | Đang chơi: {computers.Count(x => x.Status == "Đang chơi")}";
        var stations = rows.Select(x => {
            var s = activeSessions.FirstOrDefault(a => a.Computer == x.Code);
            return new StationRow(x.Id, x.Code, x.Status, s?.Customer ?? "", s?.Started.ToString("HH:mm:ss") ?? "", s == null ? "" : $"{s.Minutes / 60}h {s.Minutes % 60:00}p", s?.Total ?? 0, x.Room, x.Rate);
        }).ToList();
        bool before = binding; binding = true;
        try {
        Bind(pcGrid, stations, (nameof(StationRow.Code), "Tên máy"), (nameof(StationRow.Status), "Tình trạng"), (nameof(StationRow.Customer), "Người sử dụng"), (nameof(StationRow.Started), "Bắt đầu"), (nameof(StationRow.Elapsed), "Đã sử dụng"), (nameof(StationRow.Total), "Tạm tính (đ)"), (nameof(StationRow.Room), "Nhóm máy"), (nameof(StationRow.Rate), "Giá/giờ"));
        if (resetEditor) _ = NewPcAsync();
        else if (previous.HasValue)
        {
            var match = pcGrid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => r.DataBoundItem is StationRow item && item.Id == previous.Value);
            if (match != null) { pcGrid.CurrentCell = match.Cells.Cast<DataGridViewCell>().First(c => c.Visible); match.Selected = true; }
        }
        } finally { binding = before; }
    }
}
