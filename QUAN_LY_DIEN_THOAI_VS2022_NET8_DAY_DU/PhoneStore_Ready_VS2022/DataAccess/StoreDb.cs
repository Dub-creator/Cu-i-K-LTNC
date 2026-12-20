using Microsoft.EntityFrameworkCore;

namespace PhoneStore.Data;

public sealed class StoreDb : DbContext
{
    public StoreDb(DbContextOptions<StoreDb> options) : base(options) { }
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Phone> Phones => Set<Phone>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Staff> Staffs => Set<Staff>();
    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<PurchaseDetail> PurchaseDetails => Set<PurchaseDetail>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<SaleDetail> SaleDetails => Set<SaleDetail>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Brand>().HasIndex(x => x.Name).IsUnique();
        b.Entity<Phone>().HasIndex(x => x.SKU).IsUnique();
        b.Entity<Staff>().HasIndex(x => x.Username).IsUnique();
        b.Entity<Customer>().HasIndex(x => x.PhoneNumber).IsUnique();
        b.Entity<PurchaseDetail>().HasKey(x => new { x.PurchaseId, x.PhoneId });
        b.Entity<SaleDetail>().HasKey(x => new { x.SaleId, x.PhoneId });
        b.Entity<Phone>().HasOne<Brand>().WithMany().HasForeignKey(x => x.BrandId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Purchase>().HasOne<Supplier>().WithMany().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Purchase>().HasOne<Staff>().WithMany().HasForeignKey(x => x.StaffId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Sale>().HasOne<Staff>().WithMany().HasForeignKey(x => x.StaffId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Sale>().HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<PurchaseDetail>().HasOne<Purchase>().WithMany().HasForeignKey(x => x.PurchaseId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<PurchaseDetail>().HasOne<Phone>().WithMany().HasForeignKey(x => x.PhoneId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<SaleDetail>().HasOne<Sale>().WithMany().HasForeignKey(x => x.SaleId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<SaleDetail>().HasOne<Phone>().WithMany().HasForeignKey(x => x.PhoneId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Phone>().Property(x => x.SalePrice).HasPrecision(18, 2);
        b.Entity<Purchase>().Property(x => x.Total).HasPrecision(18, 2);
        b.Entity<Sale>().Property(x => x.Total).HasPrecision(18, 2);
        b.Entity<PurchaseDetail>().Property(x => x.UnitCost).HasPrecision(18, 2);
        b.Entity<SaleDetail>().Property(x => x.UnitPrice).HasPrecision(18, 2);
        b.Entity<Phone>().Property(x => x.Stock).HasDefaultValue(0);
        b.Entity<Phone>().Property(x => x.IsActive).HasDefaultValue(true);
        b.Entity<Supplier>().Property(x => x.IsActive).HasDefaultValue(true);
        b.Entity<Staff>().Property(x => x.IsActive).HasDefaultValue(true);
    }
}
