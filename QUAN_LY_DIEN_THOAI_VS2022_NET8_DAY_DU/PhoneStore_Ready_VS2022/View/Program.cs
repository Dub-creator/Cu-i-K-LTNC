using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PhoneStore.Business;
using PhoneStore.Data;
using PhoneStore.View.Forms;
using PhoneStore.View.Infrastructure;

namespace PhoneStore.View;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var settings = ConnectionSetup.GetOrPrompt();
        if (settings is null) return;
        var services = new ServiceCollection();
        var connectionString = settings.BuildConnectionString();
        services.AddDbContext<StoreDb>(options =>
            options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 36))));
        services.AddScoped<IStoreRepository, StoreRepository>();
        services.AddScoped<IStoreService, StoreService>();
        services.AddSingleton<SessionState>();
        services.AddSingleton<UiRunner>();
        services.AddTransient<frmMain>();
        services.AddTransient<frmLogin>();
        services.AddTransient<frmBrand>();
        services.AddTransient<frmPhone>();
        services.AddTransient<frmSupplier>();
        services.AddTransient<frmCustomer>();
        services.AddTransient<frmStaff>();
        services.AddTransient<frmPurchase>();
        services.AddTransient<frmSale>();
        services.AddTransient<frmReport>();
        using var provider = services.BuildServiceProvider();
        Application.Run(provider.GetRequiredService<frmMain>());
    }
}
