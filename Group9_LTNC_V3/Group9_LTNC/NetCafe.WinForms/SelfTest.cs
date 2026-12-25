using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using NetCafe.Core.Business;
using NetCafe.Core.DataAccess;
namespace NetCafe.WinForms;

// Integration test: calls the same business services used by the WinForms screens.
// Always uses a fresh, randomly named test database; never deletes production data.
internal static class SelfTest
{
    public static async Task<int> Run(string connectionString)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "self-test-result.txt");
        var log = new List<string>(); int passed = 0; int failed = 0;
        void Check(bool condition, string title)
        {
            if (!condition) throw new InvalidOperationException(title);
            passed++; log.Add("PASS | " + title); File.WriteAllLines(path, log);
        }
        async Task Reject(Func<Task> action, string title)
        {
            bool rejected = false;
            try { await action(); } catch (ArgumentException) { rejected = true; } catch (InvalidOperationException) { rejected = true; }
            Check(rejected, title);
        }
        var builder = new MySqlConnectionStringBuilder(connectionString) { Database = "netcafe_test_" + Guid.NewGuid().ToString("N") };
        log.Add("Database kiểm thử riêng: " + builder.Database); File.WriteAllLines(path, log);
        using var provider = Program.CreateProvider(builder.ConnectionString);
        var factory = provider.GetRequiredService<IDbContextFactory<CafeDbContext>>();
        var auth = provider.GetRequiredService<AuthService>(); var catalog = provider.GetRequiredService<CatalogService>(); var sessions = provider.GetRequiredService<SessionService>();
        try
        {
            await auth.InitializeAsync(); var user = await auth.LoginAsync("admin", "Admin123!");
            Check(user != null, "Đăng nhập admin đúng mật khẩu");
            Check(await auth.LoginAsync("admin", "wrong") == null, "Từ chối mật khẩu sai");
            Check((await catalog.ComputersAsync()).Count == 20, "Dữ liệu mẫu 20 máy");
            await catalog.SaveCategoryAsync(0, "TEST loại"); var cat = (await catalog.CategoriesAsync()).Single(x => x.Name == "TEST loại");
            Check(cat.Id > 0, "Thêm loại sản phẩm");
            await catalog.SaveCategoryAsync(cat.Id, "TEST loại sửa");
            Check((await catalog.CategoriesAsync()).Single(x => x.Id == cat.Id).Name == "TEST loại sửa", "Sửa loại sản phẩm");
            await Reject(() => catalog.SaveCategoryAsync(0, "TEST loại sửa"), "Không cho trùng tên loại");
            await catalog.SaveProductAsync(0, "TEST món", 10000, 10, true, cat.Id);
            var product = (await catalog.ProductsAsync()).Single(x => x.Name == "TEST món");
            Check(product.Stock == 10 && product.CategoryId == cat.Id, "Thêm sản phẩm và tồn kho");
            await catalog.SaveProductAsync(product.Id, "TEST món sửa", 12000, 0, true, cat.Id);
            product = (await catalog.ProductsAsync()).Single(x => x.Id == product.Id);
            Check(product.Name == "TEST món sửa" && product.Price == 12000 && product.Stock == 10, "Sửa sản phẩm, không ghi đè tồn kho");
            await Reject(() => catalog.SaveProductAsync(0, "TEST món sửa", 10000, 1, true, cat.Id), "Không cho trùng tên sản phẩm");
            await Reject(() => catalog.SaveProductAsync(0, "", 10000, 1, true, cat.Id), "Không cho tên rỗng");
            await Reject(() => catalog.SaveProductAsync(0, "TEST âm", -1, 1, true, cat.Id), "Không cho giá âm");
            await Reject(() => catalog.SaveProductAsync(0, "TEST sai loại", 100, 1, true, -1), "Không cho loại không tồn tại");
            await Reject(() => catalog.DeleteCategoryAsync(cat.Id), "Không xóa loại còn sản phẩm");
            await catalog.RestockAsync(product.Id, 5);
            Check((await catalog.ProductsAsync()).Single(x => x.Id == product.Id).Stock == 15, "Nhập thêm tồn kho");
            await Reject(() => catalog.RestockAsync(product.Id, 0), "Không nhập kho số lượng 0");
            Check(await catalog.DeleteProductAsync(product.Id), "Xóa hẳn sản phẩm chưa bán");
            Check(!(await catalog.ProductsAsync()).Any(x => x.Id == product.Id), "Sản phẩm đã xóa không còn trong DB");
            await catalog.DeleteCategoryAsync(cat.Id);
            Check(!(await catalog.CategoriesAsync()).Any(x => x.Id == cat.Id), "Xóa loại trống");
            await auth.InitializeAsync(); Check(!(await catalog.CategoriesAsync()).Any(x => x.Id == cat.Id), "Khởi động lại không phục hồi bản ghi đã xóa");
            await catalog.SaveRoomAsync(0, "TEST phòng", 9000, true);
            var room = (await catalog.RoomsAsync()).Single(x => x.Name == "TEST phòng");
            await catalog.SaveRoomAsync(room.Id, "TEST phòng sửa", 10000, true);
            Check((await catalog.RoomsAsync()).Single(x => x.Id == room.Id).HourlyRate == 10000, "Thêm/sửa phòng");
            await catalog.SaveComputerAsync(0, "TEST-MAY", room.Id, false);
            var pc = (await catalog.ComputersAsync()).Single(x => x.Code == "TEST-MAY");
            await catalog.SaveComputerAsync(pc.Id, "TEST-MAY2", room.Id, true);
            Check((await catalog.ComputersAsync()).Single(x => x.Id == pc.Id).Maintenance, "Thêm/sửa máy và bảo trì");
            await Reject(async () => { await sessions.OpenAsync(pc.Id, null, user!.Id); }, "Không mở máy bảo trì");
            await Reject(() => catalog.DeleteRoomAsync(room.Id), "Không xóa phòng còn máy");
            await catalog.DeleteComputerAsync(pc.Id); await catalog.DeleteRoomAsync(room.Id);
            Check(!(await catalog.ComputersAsync()).Any(x => x.Id == pc.Id) && !(await catalog.RoomsAsync()).Any(x => x.Id == room.Id), "Xóa máy và phòng trống");
            await catalog.SaveCustomerAsync(0, "TEST khách", "0900111222", true);
            var customer = (await catalog.CustomersAsync()).Single(x => x.Name == "TEST khách");
            await catalog.SaveCustomerAsync(customer.Id, "TEST khách sửa", "0900333444", true);
            Check((await catalog.CustomersAsync()).Single(x => x.Id == customer.Id).Phone == "0900333444", "Thêm/sửa khách hàng");
            Check(await catalog.DeleteCustomerAsync(customer.Id), "Xóa khách chưa có phiên");
            var ready = (await catalog.ComputersAsync()).First(x => x.Status == "Trống");
            var session = await sessions.OpenAsync(ready.Id, null, user!.Id);
            Check((await catalog.ComputersAsync()).Single(x => x.Id == ready.Id).Status == "Đang chơi", "Mở phiên và đổi trạng thái máy");
            await Reject(async () => { await sessions.OpenAsync(ready.Id, null, user.Id); }, "Không mở trùng phiên");
            var sample = (await catalog.ProductsAsync()).First(x => x.Stock >= 3 && x.Enabled);
            await Reject(() => sessions.AddServiceAsync(session, sample.Id, sample.Stock + 1), "Từ chối order vượt tồn kho");
            Check((await catalog.ProductsAsync()).Single(x => x.Id == sample.Id).Stock == sample.Stock && (await sessions.LinesAsync(session)).Count == 0, "Order lỗi không làm thay đổi DB");
            await sessions.AddServiceAsync(session, sample.Id, 2);
            Check((await catalog.ProductsAsync()).Single(x => x.Id == sample.Id).Stock == sample.Stock - 2 && (await sessions.LinesAsync(session)).Count == 1, "Transaction order + trừ kho");
            var order = (await sessions.PendingOrdersAsync()).Single();
            await Reject(async () => { await sessions.CheckoutAsync(session, user.Id); }, "Không thanh toán khi còn món chờ giao");
            await sessions.DeliverAsync(order.Id);
            Check((await sessions.PendingOrdersAsync()).Count == 0 && (await sessions.LinesAsync(session)).Single().Delivered, "Xác nhận giao món");
            await catalog.SaveProductAsync(sample.Id, sample.Name, sample.Price + 1000, 0, true, sample.CategoryId);
            Check(!await catalog.DeleteProductAsync(sample.Id) && !(await catalog.ProductsAsync()).Single(x => x.Id == sample.Id).Enabled, "Ngừng bán sản phẩm có lịch sử");
            var invoice = await sessions.CheckoutAsync(session, user.Id);
            Check(invoice.ServiceFee == sample.Price * 2 && invoice.Total == invoice.TimeFee + invoice.ServiceFee, "Hóa đơn giữ giá lịch sử và tổng đúng");
            Check((await catalog.ComputersAsync()).Single(x => x.Id == ready.Id).Status == "Trống", "Thanh toán trả máy");
            await Reject(async () => { await sessions.CheckoutAsync(session, user.Id); }, "Chặn thanh toán hai lần");
            Check((await sessions.InvoicesAsync(DateTime.Today, DateTime.Today)).Any(x => x.Id == invoice.Id), "Hóa đơn xuất hiện trong báo cáo");
            Check(SessionService.BillTime(90, 8000m) == 12000m, "Tính tiền 90 phút = 12.000đ");
            // V3: account lifecycle and true HTTP form requests, using only the isolated test DB.
            var members = provider.GetRequiredService<MemberService>();
            await using (var upgrade = await factory.CreateDbContextAsync())
                await upgrade.Database.ExecuteSqlRawAsync("DROP TABLE `MemberAccounts`");
            await auth.InitializeAsync();
            Check((await members.ListAsync()).Count == 0 && (await catalog.ComputersAsync()).Count == 20, "Nâng cấp V2: thêm bảng tài khoản, giữ máy cũ");
            int memberId = await members.CreateAsync(null, "TEST Hội viên", "0900123456", "test_member", "Member123!");
            var member = (await members.ListAsync()).Single(x => x.Id == memberId);
            Check(member.Username == "test_member" && member.Enabled, "Tạo tài khoản khách và hồ sơ khách");
            await using (var checkDb = await factory.CreateDbContextAsync())
                Check((await checkDb.MemberAccounts.FindAsync(memberId))!.PasswordHash != "Member123!", "Mật khẩu lưu dạng băm");
            await Reject(async () => { await members.CreateAsync(null, "TEST Trùng", "", "TEST_MEMBER", "Member123!"); }, "Chặn username trùng không phân biệt hoa thường");
            await Reject(async () => { await members.CreateAsync(member.CustomerId, "", "", "test_other", "Member123!"); }, "Một khách chỉ có một tài khoản");
            await Reject(async () => { await members.CreateAsync(null, "TEST Mật khẩu", "", "test_short", "123"); }, "Chặn mật khẩu ngắn");
            var stations = (await catalog.ComputersAsync()).Where(x => x.Status == "Trống").Take(2).ToArray();
            await Reject(async () => { await members.LoginAndOpenAsync(stations[0].Code, "test_member", "wrong", user.Id); }, "Từ chối sai mật khẩu khách");
            await members.SetEnabledAsync(memberId, false);
            await Reject(async () => { await members.LoginAndOpenAsync(stations[0].Code, "test_member", "Member123!", user.Id); }, "Từ chối tài khoản bị khóa");
            await members.SetEnabledAsync(memberId, true);
            await members.ResetPasswordAsync(memberId, "NewMember123!");
            await Reject(async () => { await members.LoginAndOpenAsync(stations[0].Code, "test_member", "Member123!", user.Id); }, "Mật khẩu cũ không còn hiệu lực");
            using (var portal = StationPortal.Start(provider, user, test: true))
            using (var http = new System.Net.Http.HttpClient(new System.Net.Http.HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(15) })
            {
                string link = portal.Link(stations[0].Code);
                string token = new Uri(link).Query.Split('=')[1];
                var page = await http.GetAsync(link);
                Check(page.IsSuccessStatusCode && (await page.Content.ReadAsStringAsync()).Contains("name=\"password\""), "HTTP: trang máy khách có form đăng nhập");
                Check((int)(await http.GetAsync(link.Split('?')[0] + "?token=invalid")).StatusCode == 403, "HTTP: chặn link máy không hợp lệ");
                async Task<System.Net.Http.HttpResponseMessage> Login(string pwd) => await http.PostAsync(link, new System.Net.Http.FormUrlEncodedContent(new Dictionary<string,string> { ["token"] = token, ["username"] = "test_member", ["password"] = pwd }));
                using var wrong = await Login("wrong");
                Check((await wrong.Content.ReadAsStringAsync()).Contains("Sai thông tin đăng nhập"), "HTTP: sai mật khẩu hiển thị lỗi");
                using var good = await Login("NewMember123!");
                Check((int)good.StatusCode == 302, "HTTP: đúng mật khẩu tự mở phiên và chuyển trang");
                var memberSession = (await sessions.ActiveAsync()).Single(x => x.Computer == stations[0].Code);
                Check(memberSession.Customer == member.Name && (await catalog.ComputersAsync()).Single(x => x.Id == stations[0].Id).Status == "Đang chơi", "Đăng nhập khách cập nhật máy trạm và người chơi");
                await Reject(async () => { await members.LoginAndOpenAsync(stations[1].Code, "test_member", "NewMember123!", user.Id); }, "Không mở hai máy cho một hội viên");
                await Reject(async () => { await sessions.OpenAsync(stations[0].Id, null, user.Id); }, "Không mở vãng lai vào máy hội viên đang chơi");
                await sessions.CheckoutAsync(memberSession.Id, user.Id);
                Check((await catalog.ComputersAsync()).Single(x => x.Id == stations[0].Id).Status == "Trống", "Thanh toán phiên hội viên trả máy");
            }

        }
        catch (Exception ex) { failed++; log.Add("FAIL | " + ex); }
        finally
        {
            try { await using var db = await factory.CreateDbContextAsync(); await db.Database.EnsureDeletedAsync(); log.Add("Đã dọn database kiểm thử riêng."); }
            catch (Exception ex) { failed++; log.Add("FAIL | Dọn DB kiểm thử: " + ex.GetBaseException().Message); }
            log.Add($"TOTAL | PASS={passed} FAIL={failed}"); File.WriteAllLines(path, log);
        }
        return failed == 0 ? 0 : 1;
    }
}
