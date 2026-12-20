using System.Data.Common;
using System.Text.Json;

namespace PhoneStore.View.Infrastructure;

public sealed class ConnectionSettings
{
    public string Server { get; set; } = "localhost";
    public int Port { get; set; } = 3306;
    public string Database { get; set; } = "phone_store_ltnc";
    public string User { get; set; } = "root";
    public string Password { get; set; } = "";
    public string BuildConnectionString()
    {
        var b = new DbConnectionStringBuilder
        {
            ["Server"] = Server, ["Port"] = Port, ["Database"] = Database,
            ["User ID"] = User, ["Password"] = Password,
            ["CharSet"] = "utf8mb4"
        };
        return b.ConnectionString;
    }
}

public static class ConnectionSetup
{
    public static string Location => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PhoneStoreCourse", "mysql.local.json");

    public static ConnectionSettings? GetOrPrompt()
    {
        if (File.Exists(Location))
        {
            try
            {
                var saved = JsonSerializer.Deserialize<ConnectionSettings>(File.ReadAllText(Location));
                if (saved != null) return saved;
            }
            catch (Exception) { /* Hỏng cấu hình thì hỏi lại. */ }
        }
        using var dialog = new Form { Text = "Kết nối MySQL lần đầu", Width = 500, Height = 550, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterScreen };
        var p = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(15) };
        var host = Ui.Text(p, "Máy chủ (Server)", 415); host.Text = "localhost";
        var port = Ui.Text(p, "Cổng MySQL", 415); port.Text = "3306";
        var database = Ui.Text(p, "Tên Database (mới)", 415); database.Text = "phone_store_ltnc";
        var user = Ui.Text(p, "Tài khoản MySQL", 415); user.Text = "root";
        var pass = Ui.Text(p, "Mật khẩu MySQL", 415, password: true);
        var note = new Label { Text = "Mật khẩu sẽ lưu trên máy em ở LocalAppData, không đưa vào GitHub.", AutoSize = true, Margin = new Padding(5) };
        p.Controls.Add(note);
        var save = new Button { Text = "Lưu kết nối và mở chương trình", Width = 285, Height = 36, Margin = new Padding(5) };
        p.Controls.Add(save);
        dialog.Controls.Add(p);
        ConnectionSettings? result = null;
        save.Click += (_, _) =>
        {
            if (!int.TryParse(port.Text, out int portNumber) || portNumber is < 1 or > 65535 || string.IsNullOrWhiteSpace(database.Text) || string.IsNullOrWhiteSpace(host.Text) || string.IsNullOrWhiteSpace(user.Text))
            {
                MessageBox.Show("Kiểm tra Server, Port, Database và User.");
                return;
            }
            result = new ConnectionSettings { Server = host.Text.Trim(), Port = portNumber, Database = database.Text.Trim(), User = user.Text.Trim(), Password = pass.Text };
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Location)!);
                File.WriteAllText(Location, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
                dialog.DialogResult = DialogResult.OK;
                dialog.Close();
            }
            catch (Exception ex) { MessageBox.Show("Không lưu được cấu hình: " + ex.Message); }
        };
        return dialog.ShowDialog() == DialogResult.OK ? result : null;
    }
}
