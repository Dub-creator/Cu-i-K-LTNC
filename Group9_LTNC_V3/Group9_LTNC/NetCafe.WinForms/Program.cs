using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using NetCafe.Core.Business;
using NetCafe.Core.DataAccess;
namespace NetCafe.WinForms;

internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        bool test = args.Contains("--self-test");
        ApplicationConfiguration.Initialize();
        try
        {
            var local = Path.Combine(AppContext.BaseDirectory, "appsettings.local.json");
            var path = File.Exists(local) ? local : Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            using var json = JsonDocument.Parse(File.ReadAllText(path));
            var cs = json.RootElement.GetProperty("ConnectionString").GetString()!;
            if (!test && (cs.Contains("CHANGE_ME") || args.Contains("--configure-db")))
            {
                using var dialog = new DatabaseSetupForm(cs);
                if (dialog.ShowDialog() != DialogResult.OK) return 1;
                cs = dialog.ConnectionString;
                File.WriteAllText(local, JsonSerializer.Serialize(new { ConnectionString = cs }, new JsonSerializerOptions { WriteIndented = true }));
            }
            if (cs.Contains("CHANGE_ME")) throw new InvalidOperationException("Chưa cấu hình MySQL. Hãy mở ứng dụng và nhập mật khẩu MySQL trước.");
            var builder = new MySqlConnectionStringBuilder(cs);
            if (test) return SelfTest.Run(builder.ConnectionString).GetAwaiter().GetResult();
            if (builder.Database.Equals("quanlyquannet", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Bản V2 cần database mới quanlyquannet_v2. Không sử dụng database cũ.");
            using var provider = CreateProvider(cs);
            using var login = provider.GetRequiredService<LoginForm>();
            if (login.ShowDialog() == DialogResult.OK && login.User != null)
            {
                StationPortal? portal = null;
                try { portal = Task.Run(() => StationPortal.Start(provider, login.User!)).GetAwaiter().GetResult(); }
                catch (Exception ex) { MessageBox.Show("Không khởi động được trang máy trạm. Quản lý tại quầy vẫn hoạt động.\n" + ex.GetBaseException().Message, "NET CAFE", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                using (portal) Application.Run(new MainForm(provider, login.User, portal));
            }
            return 0;
        }
        catch (Exception ex)
        {
            if (test) File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "self-test-result.txt"), "FAIL: " + ex);
            else MessageBox.Show("Không thể khởi động. Kiểm tra appsettings.json và MySQL.\n" + ex.GetBaseException().Message, "Quản lý quán net", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
    internal static ServiceProvider CreateProvider(string cs)
    {
        var services = new ServiceCollection();
        services.AddDbContextFactory<CafeDbContext>(options => options.UseMySql(cs, new MySqlServerVersion(new Version(8, 0, 0))));
        services.AddSingleton<MemberService>(); services.AddSingleton<AuthService>(); services.AddSingleton<CatalogService>(); services.AddSingleton<SessionService>();
        services.AddTransient<MemberForm>(); services.AddTransient<LoginForm>(); services.AddTransient<MachineForm>(); services.AddTransient<CatalogForm>(); services.AddTransient<SessionForm>(); services.AddTransient<ReportForm>();
        return services.BuildServiceProvider();
    }
}
