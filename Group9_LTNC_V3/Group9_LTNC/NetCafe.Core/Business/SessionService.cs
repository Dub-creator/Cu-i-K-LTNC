using System.Data;
using Microsoft.EntityFrameworkCore;
using NetCafe.Core.DataAccess;
namespace NetCafe.Core.Business;

public record SessionRow(int Id, string Computer, string Customer, DateTime Started, decimal Rate, int Minutes, decimal TimeFee, decimal ServiceFee, decimal Total);
public record LineRow(string Product, int Quantity, decimal UnitPrice, decimal Total, bool Delivered);
public record OrderRow(int Id, string Computer, string Product, int Quantity, decimal Total);
public record InvoiceRow(int Id, int SessionId, string Computer, string Customer, DateTime PaidAt, int Minutes, decimal TimeFee, decimal ServiceFee, decimal Total);
public class SessionService(IDbContextFactory<CafeDbContext> factory)
{
    public static int BillMinutes(DateTime start, DateTime end) => Math.Max(1, (int)Math.Ceiling(Math.Max(0, (end - start).TotalMinutes)));
    public static decimal BillTime(int minutes, decimal rate) => Math.Round(minutes * rate / 60m, 0, MidpointRounding.AwayFromZero);
    public async Task<int> OpenAsync(int computerId, int? customerId, int staffId)
    {
        await using var db = await factory.CreateDbContextAsync();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var id = await OpenInTransactionAsync(db, computerId, customerId, staffId);
        await tx.CommitAsync();
        return id;
    }
    internal static async Task<int> OpenInTransactionAsync(CafeDbContext db, int computerId, int? customerId, int staffId)
    {
        var pc = await db.Computers.Include(x => x.Room).SingleOrDefaultAsync(x => x.Id == computerId) ?? throw new InvalidOperationException("Máy không tồn tại.");
        if (pc.Maintenance || !pc.Room.Enabled) throw new InvalidOperationException("Máy chưa sẵn sàng.");
        if (await db.Sessions.AnyAsync(x => x.ActiveComputerId == computerId)) throw new InvalidOperationException("Máy đang được sử dụng.");
        if (customerId.HasValue)
        {
            if (!await db.Customers.AnyAsync(x => x.Id == customerId && x.Enabled)) throw new InvalidOperationException("Khách hàng không hoạt động.");
            if (await db.Sessions.AnyAsync(x => x.CustomerId == customerId && x.ActiveComputerId != null)) throw new InvalidOperationException("Tài khoản này đang có phiên chơi tại máy khác.");
        }
        var s = new PlaySession { ComputerId = computerId, ActiveComputerId = computerId, CustomerId = customerId, StaffId = staffId, StartedAt = DateTime.Now, HourlyRate = pc.Room.HourlyRate };
        db.Sessions.Add(s);
        await db.SaveChangesAsync();
        return s.Id;
    }
    public async Task AddServiceAsync(int sessionId, int productId, int quantity)
    {
        if (quantity <= 0 || quantity > 1000) throw new ArgumentException("Số lượng phải từ 1 đến 1000.");
        await using var db = await factory.CreateDbContextAsync();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var s = await db.Sessions.FindAsync(sessionId);
        if (s == null || s.EndedAt != null) throw new InvalidOperationException("Phiên đã kết thúc hoặc không tồn tại.");
        var p = await db.Products.FindAsync(productId);
        if (p == null || !p.Enabled || p.Stock < quantity) throw new InvalidOperationException("Dịch vụ không khả dụng hoặc không đủ tồn kho.");
        p.Stock -= quantity;
        db.ServiceLines.Add(new ServiceLine { PlaySessionId = sessionId, ProductId = productId, ProductName = p.Name, UnitPrice = p.Price, Quantity = quantity });
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task<Invoice> CheckoutAsync(int sessionId, int staffId)
    {
        await using var db = await factory.CreateDbContextAsync();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var s = await db.Sessions.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == sessionId);
        if (s == null || s.EndedAt != null) throw new InvalidOperationException("Phiên đã thanh toán hoặc không tồn tại.");
        if (s.Lines.Any(x => !x.Delivered)) throw new InvalidOperationException("Còn món chờ giao. Vào Kho & dịch vụ → Order chờ để xác nhận trước khi thanh toán.");
        var now = DateTime.Now;
        var minutes = BillMinutes(s.StartedAt, now);
        var time = BillTime(minutes, s.HourlyRate);
        var service = s.Lines.Sum(x => x.UnitPrice * x.Quantity);
        var invoice = new Invoice { PlaySessionId = s.Id, StaffId = staffId, PaidAt = now, Minutes = minutes, TimeFee = time, ServiceFee = service, Total = time + service };
        s.EndedAt = now; s.ActiveComputerId = null;
        db.Invoices.Add(invoice);
        await db.SaveChangesAsync(); await tx.CommitAsync();
        return invoice;
    }
    public async Task<List<SessionRow>> ActiveAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        var sessions = await db.Sessions.AsNoTracking().Include(x => x.Computer).Include(x => x.Customer).Include(x => x.Lines).Where(x => x.EndedAt == null).OrderBy(x => x.StartedAt).ToListAsync();
        var now = DateTime.Now;
        return sessions.Select(x => {
            var minutes = BillMinutes(x.StartedAt, now); var fee = BillTime(minutes, x.HourlyRate); var service = x.Lines.Sum(l => l.UnitPrice * l.Quantity);
            return new SessionRow(x.Id, x.Computer.Code, x.Customer?.Name ?? "Khách vãng lai", x.StartedAt, x.HourlyRate, minutes, fee, service, fee + service);
        }).ToList();
    }
    public async Task<List<LineRow>> LinesAsync(int sessionId)
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.ServiceLines.AsNoTracking().Where(x => x.PlaySessionId == sessionId).Select(x => new LineRow(x.ProductName, x.Quantity, x.UnitPrice, x.UnitPrice * x.Quantity, x.Delivered)).ToListAsync();
    }
    public async Task<List<OrderRow>> PendingOrdersAsync()
    {
        await using var db = await factory.CreateDbContextAsync();
        return await db.ServiceLines.AsNoTracking().Where(x => !x.Delivered && x.PlaySession.EndedAt == null).OrderBy(x => x.Id)
            .Select(x => new OrderRow(x.Id, x.PlaySession.Computer.Code, x.ProductName, x.Quantity, x.UnitPrice * x.Quantity)).ToListAsync();
    }
    public async Task DeliverAsync(int lineId)
    {
        await using var db = await factory.CreateDbContextAsync();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var line = await db.ServiceLines.Include(x => x.PlaySession).SingleOrDefaultAsync(x => x.Id == lineId) ?? throw new InvalidOperationException("Không tìm thấy món.");
        if (line.PlaySession.EndedAt != null) throw new InvalidOperationException("Phiên đã kết thúc.");
        line.Delivered = true; await db.SaveChangesAsync(); await tx.CommitAsync();
    }
    public async Task<List<InvoiceRow>> InvoicesAsync(DateTime from, DateTime to)
    {
        await using var db = await factory.CreateDbContextAsync();
        var end = to.Date.AddDays(1);
        return await db.Invoices.AsNoTracking().Where(x => x.PaidAt >= from.Date && x.PaidAt < end).OrderByDescending(x => x.PaidAt).Select(x => new InvoiceRow(x.Id, x.PlaySessionId, x.PlaySession.Computer.Code, x.PlaySession.Customer == null ? "Khách vãng lai" : x.PlaySession.Customer.Name, x.PaidAt, x.Minutes, x.TimeFee, x.ServiceFee, x.Total)).ToListAsync();
    }
}
