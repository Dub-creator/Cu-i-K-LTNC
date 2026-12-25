using System.Drawing;
using MySqlConnector;
namespace NetCafe.WinForms;
public class DatabaseSetupForm : Form
{
    public string ConnectionString { get; private set; } = "";
    public DatabaseSetupForm(string original)
    {
        var config = new MySqlConnectionStringBuilder(original);
        Text = "NET CAFE | Kết nối MySQL"; StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(510, 480); MinimumSize = new Size(510, 480); Font = new Font("Segoe UI", 10);
        var server = new TextBox { Text = config.Server, Dock = DockStyle.Fill };
        var port = new NumericUpDown { Minimum = 1, Maximum = 65535, Value = config.Port, Dock = DockStyle.Fill };
        var user = new TextBox { Text = config.UserID, Dock = DockStyle.Fill };
        var pass = new TextBox { Text = config.Password == "CHANGE_ME" ? "" : config.Password, UseSystemPasswordChar = true, Dock = DockStyle.Fill };
        var db = new TextBox { Text = string.IsNullOrWhiteSpace(config.Database) || config.Database == "quanlyquannet" ? "quanlyquannet_v2" : config.Database, Dock = DockStyle.Fill };
        var table = new TableLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(22), ColumnCount = 2, RowCount = 8 };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140)); table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 8; i++) table.RowStyles.Add(new RowStyle(i == 0 ? SizeType.Absolute : SizeType.Percent, i == 0 ? 65 : 100f / 7));
        var title = new Label { Text = "Cấu hình MySQL (khác mật khẩu admin)", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 14, FontStyle.Bold) };
        table.Controls.Add(title, 0, 0); table.SetColumnSpan(title, 2);
        void Row(string label, Control input, int row) { table.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, row); table.Controls.Add(input, 1, row); }
        Row("Máy chủ", server, 1); Row("Port", port, 2); Row("Tài khoản", user, 3); Row("Mật khẩu MySQL", pass, 4); Row("Database mới", db, 5);
        var status = new Label { Dock = DockStyle.Fill, Text = "Ứng dụng sẽ tự tạo bảng khi kết nối thành công.", ForeColor = Color.DimGray }; table.Controls.Add(status, 0, 6); table.SetColumnSpan(status, 2);
        var save = new Button { Text = "Kiểm tra & lưu", Dock = DockStyle.Fill, BackColor = Color.RoyalBlue, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        table.Controls.Add(save, 1, 7); Controls.Add(table); AcceptButton = save;
        save.Click += async (_, _) => {
            save.Enabled = false;
            try {
                if (string.IsNullOrWhiteSpace(db.Text) || db.Text.Trim().Equals("quanlyquannet", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Chọn database V2 mới, không dùng database cũ.");
                var builder = new MySqlConnectionStringBuilder(original) { Server = server.Text.Trim(), Port = (uint)port.Value, UserID = user.Text.Trim(), Password = pass.Text, Database = "", ConnectionTimeout = 8 };
                using var connection = new MySqlConnection(builder.ConnectionString); await connection.OpenAsync();
                builder.Database = db.Text.Trim(); ConnectionString = builder.ConnectionString;
                DialogResult = DialogResult.OK; Close();
            } catch (Exception ex) { status.Text = "Kết nối thất bại."; MessageBox.Show(this, ex.GetBaseException().Message, "MySQL", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            finally { if (!IsDisposed) save.Enabled = true; }
        };
    }
}
