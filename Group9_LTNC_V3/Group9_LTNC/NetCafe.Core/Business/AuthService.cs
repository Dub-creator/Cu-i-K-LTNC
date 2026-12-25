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
    internal static bool Verify(string password, string value)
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
        // EnsureCreated does not upgrade an existing V2 database. Add only the new table.
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS `MemberAccounts` (
                `Id` int NOT NULL AUTO_INCREMENT,
                `CustomerId` int NOT NULL,
                `Username` varchar(50) NOT NULL,
                `PasswordHash` varchar(200) NOT NULL,
                `Enabled` tinyint(1) NOT NULL,
                PRIMARY KEY (`Id`),
                UNIQUE KEY `IX_MemberAccounts_Username` (`Username`),
                UNIQUE KEY `IX_MemberAccounts_CustomerId` (`CustomerId`),
                CONSTRAINT `FK_MemberAccounts_Customers_CustomerId` FOREIGN KEY (`CustomerId`) REFERENCES `Customers` (`Id`) ON DELETE RESTRICT
            ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
            """);
        await using var tx = await db.Database.BeginTransactionAsync();
        if (!await db.Staff.AnyAsync(x => x.Username == "admin"))
            db.Staff.Add(new Staff { Username = "admin", FullName = "Quản trị viên", PasswordHash = Hash("Admin123!") });
        // Only seed once; deleting the final product/category must not recreate sample rows.
        if (!await db.SeedMarkers.AnyAsync(x => x.Id == 1))
        {
            var normal = new Room { Name = "Thường", HourlyRate = 8000 };
            var vip = new Room { Name = "VIP", HourlyRate = 12000 };
            var arena = new Room { Name = "Thi đấu", HourlyRate = 15000 };
            db.Rooms.AddRange(normal, vip, arena);
            for (int i = 1; i <= 20; i++) db.Computers.Add(new Computer { Code = $"MAY{i:00}", Room = i <= 12 ? normal : i <= 18 ? vip : arena, Maintenance = i == 20 });
            db.Customers.AddRange(new Customer { Name = "Nguyễn Văn An", Phone = "0900000001" }, new Customer { Name = "Trần Minh", Phone = "0900000002" });
            var food = new ProductCategory { Name = "Đồ ăn" };
            var drink = new ProductCategory { Name = "Nước uống" };
            var other = new ProductCategory { Name = "Khác" };
            db.Categories.AddRange(food, drink, other);
            db.Products.AddRange(new Product { Name = "Nước suối", Category = drink, Price = 10000, Stock = 30 }, new Product { Name = "Mì xào bò", Category = food, Price = 35000, Stock = 20 }, new Product { Name = "Sting dâu", Category = drink, Price = 15000, Stock = 25 }, new Product { Name = "Bánh mì trứng", Category = food, Price = 20000, Stock = 15 });
            db.SeedMarkers.Add(new SeedMarker { Id = 1 });
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}
