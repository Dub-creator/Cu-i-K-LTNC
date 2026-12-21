using NetCafe.Core.Business;
using NetCafe.Core.DataAccess;
namespace NetCafe.WinForms;

// Thành viên A: quản lý phòng, máy và trạng thái bảo trì.
public class MachineForm : CafeForm
{
    private readonly CatalogService service;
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
    private int roomId;
    private int pcId;
    private List<ComputerRow> computers = new();
    private List<Room> rooms = new();
    public MachineForm(CatalogService service) : base("Quản lý máy tính và phòng")
    {
        this.service = service;
        var tabs = new TabControl { Dock = DockStyle.Fill };
        var roomEditor = Bar(
            LabelFor("Tên phòng"), roomName,
            LabelFor("Giá/giờ"), rate, roomEnabled,
            ButtonFor("Thêm mới", NewRoomAsync),
            ButtonFor("Lưu phòng", SaveRoomAsync),
            ButtonFor("Làm mới", RefreshAsync));
        var pcEditor = Bar(
            LabelFor("Mã máy"), code,
            LabelFor("Phòng"), roomCombo, maintenance,
            ButtonFor("Thêm mới", NewPcAsync),
            ButtonFor("Lưu máy", SavePcAsync));
        statusFilter.Items.AddRange(new object[] { "Tất cả", "Trống", "Đang chơi", "Bảo trì", "Phòng đóng" });
        statusFilter.SelectedIndex = 0;
        var filters = Bar(
            LabelFor("Tìm mã/phòng/trạng thái"), search,
            statusFilter, ButtonFor("Tìm", FilterAsync),
            ButtonFor("Bỏ lọc", ClearFilterAsync),
            ButtonFor("Làm mới", RefreshAsync), machineSummary);
        tabs.TabPages.Add(Tab("Máy tính", Page("Danh sách máy tính", pcGrid, pcEditor, filters)));
        tabs.TabPages.Add(Tab("Phòng máy", Page("Danh sách phòng và giá giờ", roomGrid, roomEditor)));
        Controls.Add(tabs);
        roomGrid.CellClick += (_, e) => { if (e.RowIndex >= 0) SelectRoom(); };
        pcGrid.CellClick += (_, e) => { if (e.RowIndex >= 0) SelectPc(); };
        Shown += async (_, _) => await RunAsync(RefreshAsync);
    }
    private void SelectRoom()
    {
        if (roomGrid.CurrentRow?.DataBoundItem is not Room room) return;
        roomId = room.Id;
        roomName.Text = room.Name;
        rate.Value = room.HourlyRate;
        roomEnabled.Checked = room.Enabled;
    }
    private void SelectPc()
    {
        if (pcGrid.CurrentRow?.DataBoundItem is not ComputerRow pc) return;
        pcId = pc.Id;
        code.Text = pc.Code;
        roomCombo.SelectedValue = pc.RoomId;
        maintenance.Checked = pc.Status == "Bảo trì";
    }
    private Task NewRoomAsync()
    {
        roomId = 0;
        roomName.Clear();
        rate.Value = 8000;
        roomEnabled.Checked = true;
        roomGrid.ClearSelection();
        roomName.Focus();
        return Task.CompletedTask;
    }
    private Task NewPcAsync()
    {
        pcId = 0;
        code.Clear();
        maintenance.Checked = false;
        pcGrid.ClearSelection();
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
    private async Task RefreshAsync()
    {
        rooms = await service.RoomsAsync();
        computers = await service.ComputersAsync();
        Bind(roomGrid, rooms,
            (nameof(Room.Id), "ID"),
            (nameof(Room.Name), "Tên phòng"),
            (nameof(Room.HourlyRate), "Giá/giờ (đ)"),
            (nameof(Room.Enabled), "Hoạt động"));
        Choices(roomCombo, rooms.Select(r => new Choice(r.Id, r.Name)));
        await NewRoomAsync();
        await NewPcAsync();
        await FilterAsync();
    }
    private Task ClearFilterAsync()
    {
        search.Clear();
        statusFilter.SelectedIndex = 0;
        return FilterAsync();
    }
    private Task FilterAsync()
    {
        var key = search.Text.Trim();
        var rows = computers.Where(x => x.Code.Contains(key, StringComparison.OrdinalIgnoreCase)
            || x.Room.Contains(key, StringComparison.OrdinalIgnoreCase)
            || x.Status.Contains(key, StringComparison.OrdinalIgnoreCase))
            .Where(x => statusFilter.SelectedIndex <= 0 || x.Status == statusFilter.SelectedItem?.ToString()).ToList();
        machineSummary.Text = $"Hiện {rows.Count}/{computers.Count} máy | Trống: {computers.Count(x => x.Status == "Trống")} | Đang chơi: {computers.Count(x => x.Status == "Đang chơi")}";
        Bind(pcGrid, rows,
            (nameof(ComputerRow.Code), "Mã máy"),
            (nameof(ComputerRow.Room), "Phòng"),
            (nameof(ComputerRow.Rate), "Giá/giờ (đ)"),
            (nameof(ComputerRow.Status), "Trạng thái"));
        return Task.CompletedTask;
    }
}
