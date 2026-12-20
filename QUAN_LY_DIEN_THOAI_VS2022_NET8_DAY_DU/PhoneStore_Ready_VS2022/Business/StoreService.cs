using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using PhoneStore.Data;

namespace PhoneStore.Business;

public sealed class StoreService : IStoreService
{
    private readonly IStoreRepository _repo;
    private readonly SessionState _session;
    private StoreDb Db => _repo.Db;

    public StoreService(IStoreRepository repo, SessionState session)
    {
        _repo = repo;
        _session = session;
    }

    private static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }
    private void Auth(bool manager = false)
    {
        Require(_session.LoggedIn, "Em cần đăng nhập trước.");
        Require(!manager || _session.IsManager, "Tài khoản này không có quyền thực hiện chức năng.");
    }
    private static bool PhoneNumber(string p) => Regex.IsMatch(p, @"^0\d{9}$");
    private static string HashPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 150000, HashAlgorithmName.SHA256, 32);
        return Convert.ToBase64String(salt) + ":" + Convert.ToBase64String(hash);
    }
    private static bool VerifyPassword(string password, string stored)
    {
        try
        {
            var parts = stored.Split(':');
            if (parts.Length != 2) return false;
            byte[] salt = Convert.FromBase64String(parts[0]);
            byte[] known = Convert.FromBase64String(parts[1]);
            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 150000, HashAlgorithmName.SHA256, known.Length);
            return CryptographicOperations.FixedTimeEquals(known, actual);
        }
        catch (FormatException) { return false; }
    }

    public async Task InitializeAsync()
    {
        // Code First tự tạo schema cho database mới. Chưa dùng EF migrations ở bản V1.
        await Db.Database.EnsureCreatedAsync();
        if (!await Db.Staffs.AnyAsync())
        {
            Db.Staffs.Add(new Staff { Username = "admin", FullName = "Quản lý", Role = "Manager", PasswordHash = HashPassword("Admin123!"), IsActive = true });
            await Db.SaveChangesAsync();
        }
        if (!await Db.Brands.AnyAsync())
        {
            Db.Brands.AddRange(new Brand { Name = "Apple" }, new Brand { Name = "Samsung" }, new Brand { Name = "Xiaomi" });
            await Db.SaveChangesAsync();
        }
        if (!await Db.Phones.AnyAsync())
        {
            var apple = await Db.Brands.Where(x => x.Name == "Apple").Select(x => x.BrandId).FirstAsync();
            var samsung = await Db.Brands.Where(x => x.Name == "Samsung").Select(x => x.BrandId).FirstAsync();
            Db.Phones.AddRange(
                new Phone { SKU = "IP15-128-BLK", Name = "iPhone 15 128GB", BrandId = apple, Color = "Đen", StorageGB = 128, SalePrice = 15000000, Stock = 0, IsActive = true },
                new Phone { SKU = "SS-A55-128", Name = "Galaxy A55 128GB", BrandId = samsung, Color = "Xanh", StorageGB = 128, SalePrice = 8000000, Stock = 0, IsActive = true });
            await Db.SaveChangesAsync();
        }
        if (!await Db.Suppliers.AnyAsync())
        {
            Db.Suppliers.Add(new Supplier { Name = "Nhà cung cấp mẫu", PhoneNumber = "0901234567", Address = "Hà Nội", IsActive = true });
            await Db.SaveChangesAsync();
        }
    }

    public async Task LoginAsync(string username, string password)
    {
        Require(!string.IsNullOrWhiteSpace(username) && !string.IsNullOrWhiteSpace(password), "Nhập tên tài khoản và mật khẩu.");
        var user = await Db.Staffs.AsNoTracking().SingleOrDefaultAsync(x => x.Username == username.Trim() && x.IsActive);
        Require(user != null && VerifyPassword(password, user.PasswordHash), "Tài khoản hoặc mật khẩu không chính xác.");
        _session.Set(user!.StaffId, user.FullName, user.Role);
    }

    public Task<List<T>> ListAsync<T>() where T : class
    {
        Auth(typeof(T) == typeof(Purchase) || typeof(T) == typeof(PurchaseDetail) ||
             typeof(T) == typeof(Sale) || typeof(T) == typeof(SaleDetail));
        Require(typeof(T) != typeof(Staff), "Hãy dùng chức năng danh sách nhân viên, không trả PasswordHash lên giao diện.");
        return _repo.ListAsync<T>();
    }

    public async Task<List<StaffView>> ListStaffAsync()
    {
        Auth(true);
        return await Db.Staffs.AsNoTracking().OrderBy(x => x.StaffId)
            .Select(x => new StaffView(x.StaffId, x.Username, x.FullName, x.Role, x.IsActive))
            .ToListAsync();
    }

    public async Task SaveStaffAsync(StaffDraft draft)
    {
        Auth(true);
        string name = draft.FullName.Trim();
        string username = draft.Username.Trim();
        Require(!string.IsNullOrWhiteSpace(name) && name.Length <= 100, "Họ tên nhân viên không hợp lệ.");
        Require(!string.IsNullOrWhiteSpace(username) && username.Length <= 50, "Tên đăng nhập không hợp lệ.");
        Require(draft.Role is "Manager" or "Employee", "Vai trò phải là Manager hoặc Employee.");
        Require(!await Db.Staffs.AnyAsync(x => x.Username == username && x.StaffId != draft.StaffId), "Tài khoản đã tồn tại.");
        if (draft.StaffId == _session.StaffId)
            Require(draft.IsActive && draft.Role == "Manager", "Không thể tự khóa hoặc tự hạ quyền quản lý.");
        Staff staff;
        if (draft.StaffId == 0)
        {
            Require(draft.NewPassword.Length >= 8, "Mật khẩu mới phải có ít nhất 8 ký tự.");
            staff = new Staff { PasswordHash = HashPassword(draft.NewPassword) };
            Db.Staffs.Add(staff);
        }
        else
        {
            staff = await Db.Staffs.FindAsync(draft.StaffId) ?? throw new InvalidOperationException("Không tìm thấy nhân viên.");
            if (draft.NewPassword.Length > 0)
            {
                Require(draft.NewPassword.Length >= 8, "Mật khẩu mới phải có ít nhất 8 ký tự.");
                staff.PasswordHash = HashPassword(draft.NewPassword);
            }
        }
        staff.Username = username;
        staff.FullName = name;
        staff.Role = draft.Role;
        staff.IsActive = draft.IsActive;
        await _repo.SaveChangesAsync();
    }

    public async Task SaveAsync<T>(T item, int id) where T : class
    {
        Auth(typeof(T) != typeof(Customer));
        if (typeof(T) == typeof(Brand) && item is Brand brand)
        {
            brand.Name = brand.Name.Trim();
            Require(brand.Name.Length is > 0 and <= 100, "Tên thương hiệu từ 1–100 ký tự.");
            Require(!await Db.Brands.AnyAsync(x => x.Name == brand.Name && x.BrandId != id), "Tên thương hiệu đã tồn tại.");
            if (id == 0) Db.Brands.Add(brand);
            else (await Db.Brands.FindAsync(id) ?? throw new InvalidOperationException("Không tìm thấy thương hiệu.")).Name = brand.Name;
        }
        else if (typeof(T) == typeof(Phone) && item is Phone phone)
        {
            phone.Name = phone.Name.Trim();
            phone.SKU = phone.SKU.Trim();
            Require(phone.Name.Length is > 0 and <= 100 && phone.SKU.Length is > 0 and <= 30, "Tên điện thoại hoặc mã SKU không hợp lệ.");
            Require(phone.StorageGB > 0 && phone.SalePrice > 0 && phone.SalePrice <= 1000000000M, "Dung lượng và đơn giá phải hợp lệ.");
            Require(await Db.Brands.AnyAsync(x => x.BrandId == phone.BrandId), "Chọn thương hiệu hợp lệ.");
            Require(!await Db.Phones.AnyAsync(x => x.SKU == phone.SKU && x.PhoneId != id), "SKU đã tồn tại.");
            if (id == 0)
            {
                phone.Stock = 0;
                Db.Phones.Add(phone);
            }
            else
            {
                var current = await Db.Phones.FindAsync(id) ?? throw new InvalidOperationException("Không tìm thấy điện thoại.");
                current.SKU = phone.SKU;
                current.Name = phone.Name;
                current.BrandId = phone.BrandId;
                current.Color = phone.Color;
                current.StorageGB = phone.StorageGB;
                current.SalePrice = phone.SalePrice;
                current.IsActive = phone.IsActive;
                // Không gán Stock: chỉ các nghiệp vụ nhập/bán được thay đổi tồn kho.
            }
        }
        else if (typeof(T) == typeof(Supplier) && item is Supplier supplier)
        {
            supplier.Name = supplier.Name.Trim();
            Require(supplier.Name.Length is > 0 and <= 100 && PhoneNumber(supplier.PhoneNumber) && supplier.Address.Length <= 200,
                "Nhà cung cấp cần tên, số điện thoại 10 chữ số và địa chỉ hợp lệ.");
            if (id == 0) Db.Suppliers.Add(supplier);
            else
            {
                var x = await Db.Suppliers.FindAsync(id) ?? throw new InvalidOperationException("Không tìm thấy nhà cung cấp.");
                x.Name = supplier.Name;
                x.PhoneNumber = supplier.PhoneNumber;
                x.Address = supplier.Address;
                x.IsActive = supplier.IsActive;
            }
        }
        else if (typeof(T) == typeof(Customer) && item is Customer customer)
        {
            customer.FullName = customer.FullName.Trim();
            Require(customer.FullName.Length is > 0 and <= 100 && PhoneNumber(customer.PhoneNumber), "Khách hàng cần họ tên và số điện thoại 10 chữ số.");
            Require(!await Db.Customers.AnyAsync(x => x.PhoneNumber == customer.PhoneNumber && x.CustomerId != id), "Số điện thoại khách đã tồn tại.");
            if (id == 0) Db.Customers.Add(customer);
            else
            {
                var x = await Db.Customers.FindAsync(id) ?? throw new InvalidOperationException("Không tìm thấy khách hàng.");
                x.FullName = customer.FullName;
                x.PhoneNumber = customer.PhoneNumber;
            }
        }
        else throw new InvalidOperationException("Loại dữ liệu không được chỉnh sửa.");
        await _repo.SaveChangesAsync();
    }

    public async Task DeleteAsync<T>(int id) where T : class
    {
        Auth(typeof(T) != typeof(Customer));
        Require(id > 0, "Hãy chọn dữ liệu cần xóa.");
        if (typeof(T) == typeof(Brand))
            Require(!await Db.Phones.AnyAsync(x => x.BrandId == id), "Thương hiệu đã có điện thoại, không thể xóa.");
        else if (typeof(T) == typeof(Phone))
        {
            Require(!await Db.Phones.AnyAsync(x => x.PhoneId == id && x.Stock != 0), "Còn tồn kho, không thể xóa điện thoại.");
            Require(!await Db.PurchaseDetails.AnyAsync(x => x.PhoneId == id) && !await Db.SaleDetails.AnyAsync(x => x.PhoneId == id), "Sản phẩm có lịch sử nhập/bán: hãy ngừng kinh doanh thay vì xóa.");
        }
        else if (typeof(T) == typeof(Supplier))
            Require(!await Db.Purchases.AnyAsync(x => x.SupplierId == id), "Nhà cung cấp đã có lịch sử nhập hàng.");
        else if (typeof(T) == typeof(Customer))
            Require(!await Db.Sales.AnyAsync(x => x.CustomerId == id), "Khách đã có hóa đơn, không thể xóa.");
        else throw new InvalidOperationException("Không cho phép xóa dữ liệu này.");
        var entity = await Db.Set<T>().FindAsync(id) ?? throw new InvalidOperationException("Không tìm thấy bản ghi.");
        Db.Remove(entity);
        await _repo.SaveChangesAsync();
    }

    private static void ValidateCart(List<CartLine> cart)
    {
        Require(cart.Count > 0, "Giỏ hàng đang trống.");
        Require(cart.Select(x => x.PhoneId).Distinct().Count() == cart.Count, "Giỏ có mã điện thoại bị trùng.");
        Require(cart.All(x => x.PhoneId > 0 && x.Quantity is >= 1 and <= 1000 && x.UnitPrice > 0), "Giỏ có số lượng hoặc đơn giá không hợp lệ.");
    }

    public async Task<int> PurchaseAsync(int supplierId, List<CartLine> cart)
    {
        Auth(true);
        ValidateCart(cart);
        // Transaction bao trùm Purchase + PurchaseDetail + Stock.
        await using var transaction = await _repo.BeginTransactionAsync();
        try
        {
            Require(await Db.Suppliers.AnyAsync(x => x.SupplierId == supplierId && x.IsActive), "Nhà cung cấp không hoạt động.");
            decimal total = 0;
            foreach (var row in cart.OrderBy(x => x.PhoneId))
            {
                int affected = await Db.Phones.Where(x => x.PhoneId == row.PhoneId && x.IsActive && x.Stock <= int.MaxValue - row.Quantity)
                    .ExecuteUpdateAsync(set => set.SetProperty(x => x.Stock, x => x.Stock + row.Quantity));
                Require(affected == 1, "Điện thoại không hoạt động hoặc nhập vượt giới hạn tồn kho.");
                total = checked(total + row.Subtotal);
            }
            var purchase = new Purchase { SupplierId = supplierId, StaffId = _session.StaffId, CreatedAt = DateTime.Now, Total = total };
            Db.Purchases.Add(purchase);
            await _repo.SaveChangesAsync();
            Db.PurchaseDetails.AddRange(cart.Select(x => new PurchaseDetail
                { PurchaseId = purchase.PurchaseId, PhoneId = x.PhoneId, Quantity = x.Quantity, UnitCost = x.UnitPrice }));
            await _repo.SaveChangesAsync();
            await transaction.CommitAsync();
            return purchase.PurchaseId;
        }
        catch { await transaction.RollbackAsync(); throw; }
    }

    public async Task<int> SaleAsync(int? customerId, List<CartLine> cart, decimal cash)
    {
        Auth();
        ValidateCart(cart);
        decimal cartTotal = cart.Sum(x => x.Subtotal);
        Require(cash >= cartTotal, "Tiền khách đưa không đủ.");
        await using var transaction = await _repo.BeginTransactionAsync();
        try
        {
            if (customerId.HasValue)
                Require(await Db.Customers.AnyAsync(x => x.CustomerId == customerId.Value), "Không tìm thấy khách hàng.");
            decimal total = 0;
            foreach (var row in cart.OrderBy(x => x.PhoneId))
            {
                // Cập nhật có điều kiện: chặn tồn kho âm và phát hiện đơn giá thay đổi giữa lúc lập giỏ.
                int affected = await Db.Phones.Where(x => x.PhoneId == row.PhoneId && x.IsActive && x.Stock >= row.Quantity && x.SalePrice == row.UnitPrice)
                    .ExecuteUpdateAsync(set => set.SetProperty(x => x.Stock, x => x.Stock - row.Quantity));
                Require(affected == 1, "Điện thoại đã hết hàng, ngừng bán hoặc giá thay đổi. Hãy tải lại giỏ.");
                total = checked(total + row.Subtotal);
            }
            Require(cash >= total, "Tiền khách đưa không đủ.");
            var sale = new Sale { CustomerId = customerId, StaffId = _session.StaffId, PaidAt = DateTime.Now, Total = total };
            Db.Sales.Add(sale);
            await _repo.SaveChangesAsync();
            Db.SaleDetails.AddRange(cart.Select(x => new SaleDetail
                { SaleId = sale.SaleId, PhoneId = x.PhoneId, Quantity = x.Quantity, UnitPrice = x.UnitPrice }));
            await _repo.SaveChangesAsync();
            await transaction.CommitAsync();
            return sale.SaleId;
        }
        catch { await transaction.RollbackAsync(); throw; }
    }

    public async Task<SalesReport> ReportAsync(DateTime from, DateTime to)
    {
        Auth(true);
        Require(from.Date <= to.Date, "Từ ngày phải trước hoặc bằng đến ngày.");
        var endExclusive = to.Date.AddDays(1);
        var sales = await Db.Sales.AsNoTracking().Where(x => x.PaidAt >= from.Date && x.PaidAt < endExclusive).OrderByDescending(x => x.PaidAt).ToListAsync();
        var customers = await Db.Customers.AsNoTracking().ToDictionaryAsync(x => x.CustomerId, x => x.FullName);
        var staffs = await Db.Staffs.AsNoTracking().ToDictionaryAsync(x => x.StaffId, x => x.FullName);
        var details = await Db.SaleDetails.AsNoTracking().Where(d =>
            Db.Sales.Any(s => s.SaleId == d.SaleId && s.PaidAt >= from.Date && s.PaidAt < endExclusive)).ToListAsync();
        var phones = await Db.Phones.AsNoTracking().ToDictionaryAsync(x => x.PhoneId, x => x.Name);
        var rows = sales.Select(x => new SaleRow(x.SaleId, x.PaidAt,
            staffs.GetValueOrDefault(x.StaffId, "(Không rõ)"),
            x.CustomerId is int cid ? customers.GetValueOrDefault(cid, "(Không rõ)") : "Khách lẻ", x.Total)).ToList();
        var top = details.GroupBy(x => x.PhoneId).Select(g => new TopProduct(g.Key,
            phones.GetValueOrDefault(g.Key, "(Không rõ)"), g.Sum(x => x.Quantity), g.Sum(x => x.Quantity * x.UnitPrice)))
            .OrderByDescending(x => x.Quantity).ToList();
        return new SalesReport(rows, top, sales.Sum(x => x.Total));
    }
}
