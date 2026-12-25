using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NetCafe.Core.Business;

namespace NetCafe.WinForms;

// Web login for the actual client station; only the counter process connects to MySQL.
// Default loopback demo. LAN requires a trusted HTTPS certificate and configured hostname.
internal sealed class StationPortal : IDisposable
{
    private readonly WebApplication app;
    private readonly byte[] key;
    private readonly string address;
    private StationPortal(WebApplication app, byte[] key, string address) { this.app = app; this.key = key; this.address = address; }
    private string Token(string code) => Convert.ToHexString(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(code.ToUpperInvariant())));
    internal string Link(string code) => address + "/station/" + Uri.EscapeDataString(code) + "?token=" + Token(code);
    private bool Valid(string code, string token)
    {
        if (code.Length == 0 || code.Length > 40 || token.Length != 64) return false;
        return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Token(code)), Encoding.ASCII.GetBytes(token));
    }
    internal static StationPortal Start(IServiceProvider provider, UserInfo user, bool test = false)
    {
        var members = provider.GetRequiredService<MemberService>();
        var catalog = provider.GetRequiredService<CatalogService>();
        var host = Environment.GetEnvironmentVariable("NETCAFE_CLIENT_HOST");
        var cert = Environment.GetEnvironmentVariable("NETCAFE_CLIENT_CERT");
        bool lan = !test && (!string.IsNullOrWhiteSpace(host) || !string.IsNullOrWhiteSpace(cert));
        int localPort = test ? 5081 : 5080;
        if (lan && (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(cert) || Uri.CheckHostName(host) == UriHostNameType.Unknown))
            throw new InvalidOperationException("Cấu hình HTTPS LAN cần NETCAFE_CLIENT_HOST và NETCAFE_CLIENT_CERT hợp lệ.");
        var address = lan ? new UriBuilder("https", host!, 5443).Uri.GetLeftPart(UriPartial.Authority) : $"http://127.0.0.1:{localPort}";
        // Persistent pairing key, never placed in the distributed ZIP or in the client.
        string path = Path.Combine(AppContext.BaseDirectory, "station-key.local");
        if (!test && !File.Exists(path)) File.WriteAllBytes(path, RandomNumberGenerator.GetBytes(32));
        byte[] key = test ? RandomNumberGenerator.GetBytes(32) : File.ReadAllBytes(path);
        if (key.Length != 32) throw new InvalidOperationException("Khóa ghép máy trạm không hợp lệ.");
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { Args = Array.Empty<string>() });
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(options => {
            options.Limits.MaxRequestBodySize = 8192;
            if (lan) options.ListenAnyIP(5443, listen => listen.UseHttps(cert!, Environment.GetEnvironmentVariable("NETCAFE_CLIENT_CERT_PASSWORD")));
            else options.Listen(IPAddress.Loopback, localPort);
        });
        builder.Services.AddRateLimiter(options => {
            options.RejectionStatusCode = 429;
            options.AddPolicy("station-login", context => RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions { PermitLimit = 12, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
        });
        var app = builder.Build();
        var portal = new StationPortal(app, key, address);
        app.Use(async (context, next) => {
            context.Response.Headers["Cache-Control"] = "no-store";
            context.Response.Headers["Referrer-Policy"] = "no-referrer";
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            context.Response.Headers["Content-Security-Policy"] = "default-src 'none'; style-src 'unsafe-inline'; form-action 'self'; base-uri 'none'; frame-ancestors 'none'";
            await next(context);
        });
        app.UseRateLimiter();
        app.MapGet("/station/{code}", async (string code, string? token) => {
            if (!portal.Valid(code, token ?? "")) return Results.Text("Link máy trạm không hợp lệ. Liên hệ quầy.", statusCode: 403);
            return await PageAsync(code, token!, null);
        });
        app.MapPost("/station/{code}", async (string code, HttpContext ctx) => {
            if (!ctx.Request.HasFormContentType) return Results.BadRequest();
            // Prevent cross-origin browser submissions, in addition to pairing token.
            var origin = ctx.Request.Headers["Origin"].ToString();
            if (!string.IsNullOrEmpty(origin) && !string.Equals(origin, address, StringComparison.OrdinalIgnoreCase)) return Results.StatusCode(403);
            var form = await ctx.Request.ReadFormAsync();
            string token = form["token"].ToString();
            if (!portal.Valid(code, token)) return Results.StatusCode(403);
            try {
                await members.LoginAndOpenAsync(code, form["username"].ToString(), form["password"].ToString(), user.Id);
                return Results.Redirect(portal.Link(code));
            } catch (InvalidOperationException ex) { return await PageAsync(code, token, ex.Message); }
            catch (Exception) { return await PageAsync(code, token, "Không mở được phiên. Có thể máy vừa được sử dụng; vui lòng thử lại hoặc liên hệ quầy."); }
        }).RequireRateLimiting("station-login");
        async Task<IResult> PageAsync(string code, string token, string? error)
        {
            try {
                var machine = (await catalog.ComputersAsync()).FirstOrDefault(x => string.Equals(x.Code, code, StringComparison.OrdinalIgnoreCase));
                if (machine == null) return Results.Text("Máy không tồn tại.", statusCode: 404);
                return Results.Content(Render(machine, token, error), "text/html; charset=utf-8");
            } catch (Exception) { return Results.Text("Không kết nối được dữ liệu. Liên hệ quầy.", statusCode: 503); }
        }
        try { app.StartAsync().GetAwaiter().GetResult(); return portal; }
        catch { app.DisposeAsync().AsTask().GetAwaiter().GetResult(); throw; }
    }
    private static string Render(ComputerRow pc, string token, string? error)
    {
        static string H(string s) => WebUtility.HtmlEncode(s);
        string message = error == null ? "" : $"<div class='error' role='alert'>{H(error)}</div>";
        string form = pc.Status == "Trống" ? $"""
            <form method="post">
              <input type="hidden" name="token" value="{H(token)}">
              <label for="username">Tên đăng nhập</label><input id="username" name="username" required maxlength="50" autocomplete="username" autofocus>
              <label for="password">Mật khẩu</label><input id="password" name="password" type="password" required maxlength="128" autocomplete="current-password">
              <button type="submit">ĐĂNG NHẬP &amp; BẮT ĐẦU CHƠI</button>
            </form>
            """ : $"<p class='state'>{H(pc.Status)}</p><p>{(pc.Status == "Đang chơi" ? "Phiên chơi đã mở. Nhân viên sẽ thanh toán và kết thúc phiên tại quầy." : "Máy chưa sẵn sàng. Vui lòng liên hệ quầy.")}</p><a href='?token={H(token)}'>Cập nhật trạng thái</a>";
        // Raw interpolated string with two $: single braces are ordinary CSS braces.
        return $$"""
            <!DOCTYPE html><html lang="vi"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>NET CAFE | Máy trạm</title>
            <style>*{box-sizing:border-box}body{margin:0;background:#101b2d;color:#f8fafc;font:16px 'Segoe UI',Arial,sans-serif;min-height:100vh;display:grid;place-items:center;padding:24px}.panel{width:min(100%,460px);background:#fff;color:#17283f;border-radius:18px;padding:32px;box-shadow:0 18px 55px #0005}h1{margin:0;font-size:25px}.small{color:#607087;font-size:14px}label{display:block;margin-top:18px;margin-bottom:6px;font-weight:600}input:not([type=hidden]){width:100%;padding:12px;border:1px solid #bbc7d6;border-radius:8px;font:inherit}button{width:100%;padding:14px;border:0;background:#2852d9;color:white;border-radius:8px;font-weight:bold;margin-top:22px;cursor:pointer}.state{color:#15803d;font-weight:bold;font-size:20px}.error{background:#fce4e4;color:#a11b1b;padding:12px;border-radius:8px;margin:12px 0}a{color:#2852d9}</style></head>
            <body><main class="panel"><p class="small">NET CAFE PORTAL / CLIENT</p><h1>{{H(pc.Code)}} · {{H(pc.Room)}}</h1><p>{{pc.Rate:N0}} đ/giờ</p>{{message}}{{form}}<p class="small">Thanh toán tại quầy. Trang này ghi nhận phiên chơi; không khóa hoặc bật máy tính vật lý.</p></main></body></html>
            """;
    }
    public void Dispose()
    {
        Task.Run(async () => {
            try { using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5)); await app.StopAsync(timeout.Token); }
            finally { await app.DisposeAsync(); }
        }).GetAwaiter().GetResult();
    }
}
