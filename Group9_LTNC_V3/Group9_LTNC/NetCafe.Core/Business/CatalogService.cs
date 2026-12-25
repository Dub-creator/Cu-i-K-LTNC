using System.Data;
using Microsoft.EntityFrameworkCore;
using NetCafe.Core.DataAccess;
namespace NetCafe.Core.Business;

public record ComputerRow(int Id, string Code, int RoomId, string Room, decimal Rate, string Status, bool Maintenance);
public class CatalogService(IDbContextFactory<CafeDbContext> factory)
{
    private static string Required(string value, int max)
    {
        value = value.Trim();
        if (value.Length == 0 || value.Length > max) throw new ArgumentException($"Tên/mã phải có từ 1 đến {max} ký tự.");
        return value;
    }
    private static void Money(decimal amount) { if (amount < 0 || amount > 100000000) throw new ArgumentException("Đơn giá không hợp lệ."); }
    public async Task<List<Room>> RoomsAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Rooms.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
    }
    public async Task<List<ComputerRow>> ComputersAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        var rows = await db.Computers.AsNoTracking().OrderBy(x => x.Code).Select(x => new {
            x.Id, x.Code, x.RoomId, Room = x.Room.Name, Rate = x.Room.HourlyRate, x.Maintenance, x.Room.Enabled,
            Busy = db.Sessions.Any(s => s.ActiveComputerId == x.Id)
        }).ToListAsync();
        return rows.Select(x => new ComputerRow(x.Id, x.Code, x.RoomId, x.Room, x.Rate,
            x.Busy ? "Đang chơi" : x.Maintenance ? "Bảo trì" : !x.Enabled ? "Phòng đóng" : "Trống", x.Maintenance)).ToList();
    }
    public async Task SaveRoomAsync(int id, string name, decimal rate, bool enabled)
    {
        name = Required(name, 80); Money(rate); if (rate == 0) throw new ArgumentException("Giá giờ phải lớn hơn 0.");
        await using var db = await factory.CreateDbContextAsync();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await db.Rooms.AnyAsync(x => x.Name == name && x.Id != id)) throw new InvalidOperationException("Tên phòng đã tồn tại.");
        if (!enabled && await db.Sessions.AnyAsync(s => s.ActiveComputerId != null && s.Computer.RoomId == id)) throw new InvalidOperationException("Phòng còn máy đang chơi.");
        var item = id == 0 ? new Room() : await db.Rooms.FindAsync(id) ?? throw new InvalidOperationException("Không tìm thấy phòng.");
        item.Name = name; item.HourlyRate = rate; item.Enabled = enabled;
        if (id == 0) db.Rooms.Add(item);
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task SaveComputerAsync(int id, string code, int roomId, bool maintenance)
    {
        code = Required(code, 40);
        await using var db = await factory.CreateDbContextAsync();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (!await db.Rooms.AnyAsync(x => x.Id == roomId)) throw new InvalidOperationException("Chọn phòng hợp lệ.");
        if (await db.Computers.AnyAsync(x => x.Code == code && x.Id != id)) throw new InvalidOperationException("Mã máy đã tồn tại.");
        if (await db.Sessions.AnyAsync(x => x.ActiveComputerId == id)) throw new InvalidOperationException("Không sửa máy đang có phiên chơi.");
        var item = id == 0 ? new Computer() : await db.Computers.FindAsync(id) ?? throw new InvalidOperationException("Không tìm thấy máy.");
        item.Code = code; item.RoomId = roomId; item.Maintenance = maintenance;
        if (id == 0) db.Computers.Add(item);
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task<List<Customer>> CustomersAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Customers.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
    }
    public async Task SaveCustomerAsync(int id, string name, string phone, bool enabled)
    {
        name = Required(name, 100); phone = phone.Trim();
        if (phone.Length > 25) throw new ArgumentException("Số điện thoại quá dài.");
        await using var db = await factory.CreateDbContextAsync();
        var item = id == 0 ? new Customer() : await db.Customers.FindAsync(id) ?? throw new InvalidOperationException("Không tìm thấy khách.");
        item.Name = name; item.Phone = phone; item.Enabled = enabled;
        if (id == 0) db.Customers.Add(item);
        await db.SaveChangesAsync();
    }
    public async Task<List<Product>> ProductsAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Products.AsNoTracking().Include(x => x.Category).OrderBy(x => x.Name).ToListAsync();
    }
    public async Task SaveProductAsync(int id, string name, decimal price, int initialStock, bool enabled, int categoryId)
    {
        name = Required(name, 100); Money(price);
        if (initialStock < 0 || initialStock > 1000000) throw new ArgumentException("Tồn kho không hợp lệ.");
        await using var db = await factory.CreateDbContextAsync();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (!await db.Categories.AnyAsync(x => x.Id == categoryId)) throw new InvalidOperationException("Chọn loại sản phẩm hợp lệ.");
        if (await db.Products.AnyAsync(x => x.Name == name && x.Id != id)) throw new InvalidOperationException("Tên dịch vụ đã tồn tại.");
        var item = id == 0 ? new Product { Stock = initialStock } : await db.Products.FindAsync(id) ?? throw new InvalidOperationException("Không tìm thấy dịch vụ.");
        item.Name = name; item.Price = price; item.Enabled = enabled; item.CategoryId = categoryId;
        if (id == 0) db.Products.Add(item);
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task RestockAsync(int id, int quantity)
    {
        if (quantity <= 0) throw new ArgumentException("Số lượng nhập phải dương.");
        await using var db = await factory.CreateDbContextAsync();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var p = await db.Products.FindAsync(id) ?? throw new InvalidOperationException("Không tìm thấy dịch vụ.");
        if ((long)p.Stock + quantity > 1000000) throw new InvalidOperationException("Tồn kho vượt giới hạn.");
        p.Stock += quantity;
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }

    public async Task<List<ProductCategory>> CategoriesAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.Categories.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
    }
    public async Task SaveCategoryAsync(int id, string name)
    {
        name = Required(name, 80);
        await using var db = await factory.CreateDbContextAsync();
        if (await db.Categories.AnyAsync(x => x.Name == name && x.Id != id)) throw new InvalidOperationException("Loại sản phẩm đã tồn tại.");
        var item = id == 0 ? new ProductCategory() : await db.Categories.FindAsync(id) ?? throw new InvalidOperationException("Loại không tồn tại.");
        item.Name = name;
        if (id == 0) db.Categories.Add(item);
        await db.SaveChangesAsync();
    }
    public async Task DeleteCategoryAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var item = await db.Categories.FindAsync(id) ?? throw new InvalidOperationException("Loại không tồn tại.");
        if (await db.Products.AnyAsync(x => x.CategoryId == id)) throw new InvalidOperationException("Loại còn sản phẩm. Hãy chuyển sản phẩm sang loại khác hoặc xóa sản phẩm trước.");
        db.Categories.Remove(item);
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    // true = deleted; false = archived to retain historical invoice lines.
    public async Task<bool> DeleteProductAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var item = await db.Products.FindAsync(id) ?? throw new InvalidOperationException("Sản phẩm không tồn tại.");
        bool used = await db.ServiceLines.AnyAsync(x => x.ProductId == id);
        if (used) item.Enabled = false; else db.Products.Remove(item);
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return !used;
    }
    public async Task<bool> DeleteCustomerAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var item = await db.Customers.FindAsync(id) ?? throw new InvalidOperationException("Khách không tồn tại.");
        bool used = await db.Sessions.AnyAsync(x => x.CustomerId == id) || await db.MemberAccounts.AnyAsync(x => x.CustomerId == id);
        if (used) item.Enabled = false; else db.Customers.Remove(item);
        await db.SaveChangesAsync(); await tx.CommitAsync(); return !used;
    }
    public async Task DeleteComputerAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var item = await db.Computers.FindAsync(id) ?? throw new InvalidOperationException("Máy không tồn tại.");
        if (await db.Sessions.AnyAsync(x => x.ComputerId == id)) throw new InvalidOperationException("Máy có lịch sử phiên chơi; hãy dùng chế độ bảo trì thay cho xóa.");
        db.Computers.Remove(item); await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task DeleteRoomAsync(int id)
    {
        await using var db = await factory.CreateDbContextAsync();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var item = await db.Rooms.FindAsync(id) ?? throw new InvalidOperationException("Phòng không tồn tại.");
        if (await db.Computers.AnyAsync(x => x.RoomId == id)) throw new InvalidOperationException("Phòng còn máy tính.");
        db.Rooms.Remove(item); await db.SaveChangesAsync(); await tx.CommitAsync();
    }
}
