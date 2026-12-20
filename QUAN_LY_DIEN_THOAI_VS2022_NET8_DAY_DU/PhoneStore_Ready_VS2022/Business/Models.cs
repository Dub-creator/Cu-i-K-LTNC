namespace PhoneStore.Business;

public sealed class SessionState
{
    public int StaffId { get; private set; }
    public string FullName { get; private set; } = "";
    public string Role { get; private set; } = "";
    public bool LoggedIn => StaffId != 0;
    public bool IsManager => LoggedIn && Role == "Manager";
    public void Set(int id, string name, string role) { StaffId = id; FullName = name; Role = role; }
    public void Clear() { StaffId = 0; FullName = Role = ""; }
}

public sealed record StaffView(int StaffId, string Username, string FullName, string Role, bool IsActive);
public sealed record StaffDraft(int StaffId, string Username, string FullName, string Role, bool IsActive, string NewPassword);
public sealed record CartLine(int PhoneId, string PhoneName, int Quantity, decimal UnitPrice)
{
    public decimal Subtotal => Quantity * UnitPrice;
}
public sealed record SaleRow(int SaleId, DateTime PaidAt, string StaffName, string CustomerName, decimal Total);
public sealed record TopProduct(int PhoneId, string PhoneName, int Quantity, decimal Revenue);
public sealed record SalesReport(List<SaleRow> Sales, List<TopProduct> TopProducts, decimal Revenue);
