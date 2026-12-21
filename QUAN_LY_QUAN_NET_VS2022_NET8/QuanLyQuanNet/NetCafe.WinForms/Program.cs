using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NetCafe.Core.Business;
using NetCafe.Core.DataAccess;
namespace NetCafe.WinForms;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "appsettings.local.json");
            if (!File.Exists(path)) path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            using var json = JsonDocument.Parse(File.ReadAllText(path));
            var cs = json.RootElement.GetProperty("ConnectionString").GetString()!;
            var services = new ServiceCollection();
            services.AddDbContextFactory<CafeDbContext>(options => options.UseMySql(cs, new MySqlServerVersion(new Version(8, 0, 0))));
            services.AddSingleton<AuthService>();
            services.AddSingleton<CatalogService>();
            services.AddSingleton<SessionService>();
            services.AddTransient<LoginForm>();
            services.AddTransient<MachineForm>();
            services.AddTransient<CatalogForm>();
            services.AddTransient<SessionForm>();
            services.AddTransient<ReportForm>();
            using var provider = services.BuildServiceProvider();
            using var login = provider.GetRequiredService<LoginForm>();
            if (login.ShowDialog() == DialogResult.OK && login.User != null)
                Application.Run(new MainForm(provider, login.User));
        }
        catch (Exception ex)
        {
            MessageBox.Show("Không thể khởi động. Kiểm tra appsettings.json và MySQL.\n" + ex.GetBaseException().Message, "Quản lý quán net", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
