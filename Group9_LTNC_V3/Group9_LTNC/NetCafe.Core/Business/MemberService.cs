using System.Data;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using NetCafe.Core.DataAccess;
namespace NetCafe.Core.Business;

public record MemberRow(int Id, int CustomerId, string Username, string Name, string Phone, bool Enabled, bool CustomerEnabled, bool Playing);
public class MemberService(IDbContextFactory<CafeDbContext> factory)
{
    private static string Normalize(string username) => username.Trim().ToLowerInvariant();
    private static void ValidatePassword(string password)
    {
        if (password.Length < 8 || password.Length > 128) throw new ArgumentException("Mật khẩu phải từ 8 đến 128 ký tự.");
    }
    public async Task<List<MemberRow>> ListAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.MemberAccounts.AsNoTracking().OrderBy(x => x.Username).Select(x => new MemberRow(x.Id, x.CustomerId, x.Username, x.Customer.Name, x.Customer.Phone, x.Enabled, x.Customer.Enabled, db.Sessions.Any(s => s.CustomerId == x.CustomerId && s.ActiveComputerId != null))).ToListAsync();
    }
    public async Task<int> CreateAsync(int? existingCustomerId, string name, string phone, string username, string password)
    {
        username = Normalize(username); name = name.Trim(); phone = phone.Trim();
        if (!Regex.IsMatch(username, @"\A[a-z0-9_.-]{3,50}\z") || username == "admin") throw new ArgumentException("Tên đăng nhập 3–50 ký tự (a-z, 0-9, _, ., -), không dùng admin.");
        ValidatePassword(password);
        if (!existingCustomerId.HasValue && (name.Length == 0 || name.Length > 100 || phone.Length > 25)) throw new ArgumentException("Họ tên hoặc số điện thoại không hợp lệ.");
        string hash = AuthService.Hash(password);
        await using var db = await factory.CreateDbContextAsync();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await db.MemberAccounts.AnyAsync(x => x.Username == username)) throw new InvalidOperationException("Tên đăng nhập đã tồn tại.");
        Customer customer;
        if (existingCustomerId.HasValue)
        {
            customer = await db.Customers.FindAsync(existingCustomerId.Value) ?? throw new InvalidOperationException("Khách không tồn tại.");
            if (!customer.Enabled) throw new InvalidOperationException("Khách hàng đã bị khóa.");
            if (await db.MemberAccounts.AnyAsync(x => x.CustomerId == customer.Id)) throw new InvalidOperationException("Khách đã có tài khoản.");
        }
        else { customer = new Customer { Name = name, Phone = phone }; db.Customers.Add(customer); }
        var member = new MemberAccount { Customer = customer, Username = username, PasswordHash = hash };
        db.MemberAccounts.Add(member);
        await db.SaveChangesAsync(); await tx.CommitAsync(); return member.Id;
    }
    public async Task ResetPasswordAsync(int id, string password)
    {
        ValidatePassword(password);
        string hash = AuthService.Hash(password);
        await using var db = await factory.CreateDbContextAsync();
        var member = await db.MemberAccounts.FindAsync(id) ?? throw new InvalidOperationException("Tài khoản không tồn tại.");
        member.PasswordHash = hash; await db.SaveChangesAsync();
    }
    public async Task SetEnabledAsync(int id, bool enabled)
    {
        await using var db = await factory.CreateDbContextAsync();
        var member = await db.MemberAccounts.FindAsync(id) ?? throw new InvalidOperationException("Tài khoản không tồn tại.");
        member.Enabled = enabled; await db.SaveChangesAsync();
    }
    // Credentials and session creation are checked together; no staff password is exposed to the client.
    public async Task<int> LoginAndOpenAsync(string computerCode, string username, string password, int staffId)
    {
        if (username.Length > 50 || password.Length > 128) throw new InvalidOperationException("Sai thông tin đăng nhập hoặc tài khoản bị khóa.");
        username = Normalize(username);
        await using var db = await factory.CreateDbContextAsync();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var member = await db.MemberAccounts.Include(x => x.Customer).SingleOrDefaultAsync(x => x.Username == username);
        if (member == null || !member.Enabled || !member.Customer.Enabled || !AuthService.Verify(password, member.PasswordHash))
            throw new InvalidOperationException("Sai thông tin đăng nhập hoặc tài khoản bị khóa.");
        var pc = await db.Computers.SingleOrDefaultAsync(x => x.Code == computerCode) ?? throw new InvalidOperationException("Máy không tồn tại.");
        var id = await SessionService.OpenInTransactionAsync(db, pc.Id, member.CustomerId, staffId);
        await tx.CommitAsync(); return id;
    }
}
