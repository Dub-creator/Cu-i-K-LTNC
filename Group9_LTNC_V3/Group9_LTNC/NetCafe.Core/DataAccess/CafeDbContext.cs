using Microsoft.EntityFrameworkCore;
namespace NetCafe.Core.DataAccess;

public class CafeDbContext : DbContext
{
    public CafeDbContext(DbContextOptions<CafeDbContext> options) : base(options) { }
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Computer> Computers => Set<Computer>();
    public DbSet<MemberAccount> MemberAccounts => Set<MemberAccount>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<ProductCategory> Categories => Set<ProductCategory>();
    public DbSet<SeedMarker> SeedMarkers => Set<SeedMarker>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Staff> Staff => Set<Staff>();
    public DbSet<PlaySession> Sessions => Set<PlaySession>();
    public DbSet<ServiceLine> ServiceLines => Set<ServiceLine>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Room>().Property(x => x.Name).HasMaxLength(80).IsRequired();
        b.Entity<Room>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Room>().Property(x => x.HourlyRate).HasPrecision(18, 2);
        b.Entity<Computer>().Property(x => x.Code).HasMaxLength(40).IsRequired();
        b.Entity<Computer>().HasIndex(x => x.Code).IsUnique();
        b.Entity<Customer>().Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Entity<Customer>().Property(x => x.Phone).HasMaxLength(25);
        b.Entity<MemberAccount>().Property(x => x.Username).HasMaxLength(50).IsRequired();
        b.Entity<MemberAccount>().Property(x => x.PasswordHash).HasMaxLength(200).IsRequired();
        b.Entity<MemberAccount>().HasIndex(x => x.Username).IsUnique();
        b.Entity<MemberAccount>().HasIndex(x => x.CustomerId).IsUnique();
        b.Entity<SeedMarker>().Property(x => x.Id).ValueGeneratedNever();
        b.Entity<ProductCategory>().Property(x => x.Name).HasMaxLength(80).IsRequired();
        b.Entity<ProductCategory>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Product>().Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Entity<Product>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Product>().Property(x => x.Price).HasPrecision(18, 2);
        b.Entity<Staff>().Property(x => x.Username).HasMaxLength(50).IsRequired();
        b.Entity<Staff>().HasIndex(x => x.Username).IsUnique();
        b.Entity<Staff>().Property(x => x.PasswordHash).HasMaxLength(200);
        b.Entity<Staff>().Property(x => x.FullName).HasMaxLength(100);
        b.Entity<PlaySession>().HasIndex(x => x.ActiveComputerId).IsUnique();
        b.Entity<PlaySession>().Property(x => x.HourlyRate).HasPrecision(18, 2);
        b.Entity<ServiceLine>().Property(x => x.ProductName).HasMaxLength(100);
        b.Entity<ServiceLine>().Property(x => x.UnitPrice).HasPrecision(18, 2);
        b.Entity<Invoice>().HasIndex(x => x.PlaySessionId).IsUnique();
        b.Entity<Invoice>().Property(x => x.TimeFee).HasPrecision(18, 2);
        b.Entity<Invoice>().Property(x => x.ServiceFee).HasPrecision(18, 2);
        b.Entity<Invoice>().Property(x => x.Total).HasPrecision(18, 2);
        foreach (var fk in b.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            fk.DeleteBehavior = DeleteBehavior.Restrict;
    }
}
