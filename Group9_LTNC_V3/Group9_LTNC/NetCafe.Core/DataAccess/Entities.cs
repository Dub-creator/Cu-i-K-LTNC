namespace NetCafe.Core.DataAccess;

public class Room
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal HourlyRate { get; set; }
    public bool Enabled { get; set; } = true;
}
public class Computer
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;
    public bool Maintenance { get; set; }
}
public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Phone { get; set; } = "";
    public bool Enabled { get; set; } = true;
}
public class ProductCategory
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}
public class SeedMarker
{
    public int Id { get; set; }
}
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int CategoryId { get; set; }
    public ProductCategory Category { get; set; } = null!;
    public decimal Price { get; set; }
    public int Stock { get; set; }
    public bool Enabled { get; set; } = true;
}
public class Staff
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string FullName { get; set; } = "";
}
public class PlaySession
{
    public int Id { get; set; }
    public int ComputerId { get; set; }
    public Computer Computer { get; set; } = null!;
    public int? ActiveComputerId { get; set; } // UNIQUE; null after checkout
    public int? CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public int StaffId { get; set; }
    public Staff Staff { get; set; } = null!;
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public decimal HourlyRate { get; set; }
    public List<ServiceLine> Lines { get; set; } = new();
}
public class ServiceLine
{
    public int Id { get; set; }
    public int PlaySessionId { get; set; }
    public PlaySession PlaySession { get; set; } = null!;
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public string ProductName { get; set; } = "";
    public bool Delivered { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
public class Invoice
{
    public int Id { get; set; }
    public int PlaySessionId { get; set; }
    public PlaySession PlaySession { get; set; } = null!;
    public int StaffId { get; set; }
    public Staff Staff { get; set; } = null!;
    public DateTime PaidAt { get; set; }
    public int Minutes { get; set; }
    public decimal TimeFee { get; set; }
    public decimal ServiceFee { get; set; }
    public decimal Total { get; set; }
}

// Separate account table: existing customers and invoices retain their IDs.
public class MemberAccount
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public bool Enabled { get; set; } = true;
}
