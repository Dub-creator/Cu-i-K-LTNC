using PhoneStore.Data;

namespace PhoneStore.Business;

public interface IStoreService
{
    Task InitializeAsync();
    Task LoginAsync(string username, string password);
    Task<List<T>> ListAsync<T>() where T : class;
    Task SaveAsync<T>(T item, int id) where T : class;
    Task DeleteAsync<T>(int id) where T : class;
    Task<List<StaffView>> ListStaffAsync();
    Task SaveStaffAsync(StaffDraft draft);
    Task<int> PurchaseAsync(int supplierId, List<CartLine> cart);
    Task<int> SaleAsync(int? customerId, List<CartLine> cart, decimal cash);
    Task<SalesReport> ReportAsync(DateTime from, DateTime to);
}
