using System.ComponentModel.DataAnnotations;

namespace PhoneStore.Data;

public sealed class Brand
{
    public int BrandId { get; set; }
    [Required, MaxLength(100)] public string Name { get; set; } = "";
}
public sealed class Phone
{
    public int PhoneId { get; set; }
    [Required, MaxLength(30)] public string SKU { get; set; } = "";
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    public int BrandId { get; set; }
    [MaxLength(30)] public string Color { get; set; } = "";
    public int StorageGB { get; set; }
    public decimal SalePrice { get; set; }
    public int Stock { get; set; }
    public bool IsActive { get; set; } = true;
}
public sealed class Supplier
{
    public int SupplierId { get; set; }
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    [MaxLength(10)] public string PhoneNumber { get; set; } = "";
    [MaxLength(200)] public string Address { get; set; } = "";
    public bool IsActive { get; set; } = true;
}
public sealed class Customer
{
    public int CustomerId { get; set; }
    [Required, MaxLength(100)] public string FullName { get; set; } = "";
    [MaxLength(10)] public string PhoneNumber { get; set; } = "";
}
public sealed class Staff
{
    public int StaffId { get; set; }
    [Required, MaxLength(50)] public string Username { get; set; } = "";
    [Required, MaxLength(100)] public string FullName { get; set; } = "";
    [Required, MaxLength(255)] public string PasswordHash { get; set; } = "";
    [Required, MaxLength(20)] public string Role { get; set; } = "Employee";
    public bool IsActive { get; set; } = true;
}
public sealed class Purchase
{
    public int PurchaseId { get; set; }
    public int SupplierId { get; set; }
    public int StaffId { get; set; }
    public DateTime CreatedAt { get; set; }
    public decimal Total { get; set; }
}
public sealed class PurchaseDetail
{
    public int PurchaseId { get; set; }
    public int PhoneId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitCost { get; set; }
}
public sealed class Sale
{
    public int SaleId { get; set; }
    public int? CustomerId { get; set; }
    public int StaffId { get; set; }
    public DateTime PaidAt { get; set; }
    public decimal Total { get; set; }
}
public sealed class SaleDetail
{
    public int SaleId { get; set; }
    public int PhoneId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
