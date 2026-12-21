using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using NetCafe.Core.DataAccess;
namespace NetCafe.Core.Business;

public record UserInfo(int Id, string FullName);
public class AuthService(IDbContextFactory<CafeDbContext> factory)
{
    public async Task<UserInfo?> LoginAsync(string username, string password)
    {
        await using var db = await factory.CreateDbContextAsync();
        var staff = await db.Staff.AsNoTracking().SingleOrDefaultAsync(s => s.Username == username.Trim());
        return staff != null && Verify(password, staff.PasswordHash) ? new UserInfo(staff.Id, staff.FullName) : null;
    }
    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 120_000, HashAlgorithmName.SHA256, 32);
        return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(hash);
    }
    private static bool Verify(string password, string value)
    {
        var parts = value.Split(':');
        if (parts.Length != 2) return false;
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, Convert.FromBase64String(parts[0]), 120_000, HashAlgorithmName.SHA256, 32);
        return CryptographicOperations.FixedTimeEquals(hash, Convert.FromBase64String(parts[1]));
    }
    public async Task InitializeAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        await db.Database.EnsureCreatedAsync();
        await using var tx = await db.Database.BeginTransactionAsync();
        if (!await db.Staff.AnyAsync())
            db.Staff.Add(new Staff { Username = "admin", FullName = "Quản trị viên", PasswordHash = Hash("Admin123!") });
        if (!await db.Rooms.AnyAsync())
        {
            var normal = new Room { Name = "Phòng thường", HourlyRate = 8000 };
            var vip = new Room { Name = "Phòng VIP", HourlyRate = 12000 };
            db.Rooms.AddRange(normal, vip);
            for (int i = 1; i <= 8; i++) db.Computers.Add(new Computer { Code = $"PC-{i:00}", Room = i <= 5 ? normal : vip });
        }
        if (!await db.Customers.AnyAsync()) db.Customers.AddRange(new Customer { Name = "Nguyễn Văn An", Phone = "0900000001" }, new Customer { Name = "Trần Minh", Phone = "0900000002" });
        if (!await db.Products.AnyAsync()) db.Products.AddRange(new Product { Name = "Nước suối", Price = 10000, Stock = 30 }, new Product { Name = "Mì ly", Price = 20000, Stock = 20 }, new Product { Name = "Nước ngọt", Price = 15000, Stock = 25 });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}
