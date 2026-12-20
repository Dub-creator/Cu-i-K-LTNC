using System.Globalization;

namespace PhoneStore.View.Infrastructure;

public static class Ui
{
    public static readonly CultureInfo Vn = new("vi-VN");
    public static string Money(decimal value) => value.ToString("N0", Vn) + " đ";

    public static FlowLayoutPanel Toolbar()
    {
        return new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoScroll = true, WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(8), BackColor = Color.FromArgb(245, 248, 252)
        };
    }
    public static TableLayoutPanel EditorGrid(Form f, FlowLayoutPanel fields, DataGridView grid, int fieldHeight = 165)
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Padding = new Padding(8) };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, fieldHeight));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.Controls.Add(fields, 0, 0);
        layout.Controls.Add(grid, 0, 1);
        f.Controls.Add(layout);
        return layout;
    }
    private static Panel Group(FlowLayoutPanel parent, string title, Control field, int width = 185)
    {
        var p = new Panel { Width = width, Height = 58, Margin = new Padding(5) };
        p.Controls.Add(new Label { Text = title, Top = 2, Left = 3, Width = width - 5, Font = new Font("Segoe UI", 9, FontStyle.Regular) });
        field.Top = 23;
        field.Left = 3;
        field.Width = width - 10;
        p.Controls.Add(field);
        parent.Controls.Add(p);
        return p;
    }
    public static TextBox Text(FlowLayoutPanel p, string title, int width = 185, bool password = false)
    {
        var input = new TextBox { UseSystemPasswordChar = password };
        Group(p, title, input, width);
        return input;
    }
    public static ComboBox Combo(FlowLayoutPanel p, string title, int width = 200)
    {
        var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        Group(p, title, combo, width);
        return combo;
    }
    public static NumericUpDown Number(FlowLayoutPanel p, string title, decimal min = 0, decimal max = 1000000000, int width = 135)
    {
        var number = new NumericUpDown { Minimum = min, Maximum = max, ThousandsSeparator = true, DecimalPlaces = 0 };
        Group(p, title, number, width);
        return number;
    }
    public static CheckBox Check(FlowLayoutPanel p, string title, bool selected = true)
    {
        var c = new CheckBox { Text = title, Checked = selected, AutoSize = true, Margin = new Padding(15, 24, 6, 6) };
        p.Controls.Add(c);
        return c;
    }
    public static System.Windows.Forms.Button Button(FlowLayoutPanel p, string title, EventHandler click, bool primary = false)
    {
        var b = new System.Windows.Forms.Button { Text = title, AutoSize = true, MinimumSize = new Size(86, 32), Height = 32, Margin = new Padding(5, 18, 5, 5), BackColor = primary ? Color.FromArgb(27, 105, 192) : SystemColors.Control, ForeColor = primary ? Color.White : Color.Black, FlatStyle = FlatStyle.Flat };
        b.Click += click;
        p.Controls.Add(b);
        return b;
    }
    public static DataGridView Grid()
    {
        return new DataGridView
        {
            Dock = DockStyle.Fill, BackgroundColor = Color.White, BorderStyle = BorderStyle.FixedSingle,
            ReadOnly = true, MultiSelect = false, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowHeadersVisible = false, AutoGenerateColumns = true
        };
    }
    public static void ConfigureForm(Form form, string title, int width = 1040, int height = 690)
    {
        form.Text = title;
        form.Width = width;
        form.Height = height;
        form.MinimumSize = new Size(730, 480);
        form.StartPosition = FormStartPosition.CenterParent;
        form.Font = new Font("Segoe UI", 9.5f);
    }
    public static async Task<bool> TryAsync(Func<Task> action, Control? busy = null)
    {
        if (busy != null) busy.Enabled = false;
        try { await action(); return true; }
        catch (Exception ex)
        {
            MessageBox.Show(ex.GetBaseException().Message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }
        finally { if (busy != null && !busy.IsDisposed) busy.Enabled = true; }
    }
    public static bool Confirm(string message) =>
        MessageBox.Show(message, "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    public static void Done(string message) => MessageBox.Show(message, "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
    public static string SelectedId(ComboBox combo) => combo.SelectedValue?.ToString() ?? "";
    public static void ShowMoneyColumn(DataGridView grid, string column)
    {
        if (grid.Columns.Contains(column)) grid.Columns[column]!.DefaultCellStyle.Format = "N0";
    }
}
