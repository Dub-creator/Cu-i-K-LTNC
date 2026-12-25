using System.Drawing;
namespace NetCafe.WinForms;

public record Choice(int Id, string Text);
public class CafeForm : Form
{
    private bool busy;
    public bool IsBusy => busy;
    protected static readonly Color Navy = Color.FromArgb(22, 38, 60);
    protected static readonly Color Teal = Color.FromArgb(42, 83, 218);
    protected CafeForm(string title)
    {
        Text = title;
        Font = new Font("Segoe UI", 10);
        BackColor = Color.FromArgb(244, 246, 250);
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(950, 620);
        AutoScaleMode = AutoScaleMode.Dpi;
        WindowState = FormWindowState.Maximized;
    }
    protected async Task RunAsync(Func<Task> action)
    {
        if (busy || IsDisposed) return;
        busy = true;
        UseWaitCursor = true;
        try { await action(); }
        catch (Exception ex) { MessageBox.Show(this, ex.GetBaseException().Message, "Không thể thực hiện", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        finally { if (!IsDisposed) UseWaitCursor = false; busy = false; }
    }
    protected static bool Confirm(string text) => MessageBox.Show(text, "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    protected static Label LabelFor(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(4, 9, 4, 3) };
    protected static TextBox Input(int width = 155) => new() { Width = width, Margin = new Padding(4, 5, 8, 5) };
    protected static NumericUpDown Number(decimal max = 100000000, decimal value = 0) => new() { Width = 115, Maximum = max, Value = value, ThousandsSeparator = true, Margin = new Padding(4, 5, 8, 5) };
    protected static ComboBox Combo(int width = 170) => new() { Width = width, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(4, 5, 8, 5) };
    protected static CheckBox Check(string text, bool value = false) => new() { Text = text, Checked = value, AutoSize = true, Margin = new Padding(4, 9, 8, 5) };
    protected Button ButtonFor(string text, Func<Task> action)
    {
        var button = new Button { Text = text, AutoSize = true, MinimumSize = new Size(100, 35), FlatStyle = FlatStyle.Flat, BackColor = Teal, ForeColor = Color.White, Margin = new Padding(5) };
        button.FlatAppearance.BorderSize = 0;
        button.Click += async (_, _) => await RunAsync(action);
        return button;
    }
    protected static DataGridView Grid() => new()
    {
        Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false, RowHeadersVisible = false, BackgroundColor = Color.White, BorderStyle = BorderStyle.None,
        AutoGenerateColumns = true, EnableHeadersVisualStyles = false, RowTemplate = { Height = 34 }, ColumnHeadersHeight = 38,
        ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(225, 231, 242), ForeColor = Navy, Font = new Font("Segoe UI", 10, FontStyle.Bold) },
        DefaultCellStyle = new DataGridViewCellStyle { SelectionBackColor = Color.FromArgb(210, 226, 255), SelectionForeColor = Navy },
        AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(246, 248, 252) }
    };
    protected static void Bind<T>(DataGridView grid, List<T> data, params (string Field, string Title)[] columns)
    {
        grid.DataSource = null; grid.DataSource = data;
        foreach (DataGridViewColumn c in grid.Columns)
        {
            var match = columns.FirstOrDefault(x => x.Field == c.DataPropertyName);
            c.Visible = match.Field != null;
            if (match.Field != null) c.HeaderText = match.Title;
            if (c.ValueType == typeof(decimal)) c.DefaultCellStyle.Format = "N0";
            if (c.ValueType == typeof(DateTime)) c.DefaultCellStyle.Format = "dd/MM HH:mm:ss";
        }
        grid.CurrentCell = null; grid.ClearSelection();
    }
    protected static T Selected<T>(DataGridView grid) where T : class => grid.SelectedRows.Count > 0 && grid.SelectedRows[0].DataBoundItem is T item ? item : throw new InvalidOperationException("Hãy chọn một dòng trong bảng.");
    protected static int ChoiceId(ComboBox combo) => combo.SelectedItem is Choice c ? c.Id : throw new InvalidOperationException("Hãy chọn một mục.");
    protected static void Choices(ComboBox combo, IEnumerable<Choice> items, int? id = null)
    {
        combo.DataSource = items.ToList(); combo.DisplayMember = nameof(Choice.Text); combo.ValueMember = nameof(Choice.Id);
        if (id.HasValue) combo.SelectedValue = id.Value;
    }
    protected static FlowLayoutPanel Bar(params Control[] controls)
    {
        var p = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(8), WrapContents = true, BackColor = Color.White };
        p.Controls.AddRange(controls); return p;
    }
    protected static Control Page(string heading, Control grid, params Control[] bars)
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(14), ColumnCount = 1, RowCount = bars.Length + 2 };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 49));
        var title = new Label { Text = heading, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 17, FontStyle.Bold), ForeColor = Navy, TextAlign = ContentAlignment.MiddleLeft };
        layout.Controls.Add(title, 0, 0);
        for (int i = 0; i < bars.Length; i++) { layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 94)); layout.Controls.Add(bars[i], 0, i + 1); }
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); layout.Controls.Add(grid, 0, bars.Length + 1);
        return layout;
    }
    protected static TabPage Tab(string name, Control content) { var p = new TabPage(name); p.Controls.Add(content); return p; }
    public void EmbedIn(Panel panel) { TopLevel = false; FormBorderStyle = FormBorderStyle.None; MinimumSize = System.Drawing.Size.Empty; WindowState = FormWindowState.Normal; Dock = DockStyle.Fill; panel.Controls.Add(this); Show(); }
    protected static void Ok(string message) => MessageBox.Show(message, "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
}
