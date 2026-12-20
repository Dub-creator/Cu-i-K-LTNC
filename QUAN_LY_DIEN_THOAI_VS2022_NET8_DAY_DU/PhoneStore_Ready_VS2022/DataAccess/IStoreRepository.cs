using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace PhoneStore.Data;

// Mọi DAO dùng chung StoreDb trong một DI scope. Business gọi interface này.
public interface IStoreRepository
{
    StoreDb Db { get; }
    Task<List<T>> ListAsync<T>() where T : class;
    Task<T?> GetAsync<T>(int id) where T : class;
    Task SaveChangesAsync();
    Task<IDbContextTransaction> BeginTransactionAsync();
}
public sealed class StoreRepository : IStoreRepository
{
    public StoreRepository(StoreDb db) => Db = db;
    public StoreDb Db { get; }
    public Task<List<T>> ListAsync<T>() where T : class => Db.Set<T>().AsNoTracking().ToListAsync();
    public async Task<T?> GetAsync<T>(int id) where T : class => await Db.Set<T>().FindAsync(id);
    public Task SaveChangesAsync() => Db.SaveChangesAsync();
    public Task<IDbContextTransaction> BeginTransactionAsync() => Db.Database.BeginTransactionAsync();
}
