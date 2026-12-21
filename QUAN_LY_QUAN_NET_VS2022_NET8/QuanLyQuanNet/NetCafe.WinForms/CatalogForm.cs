using NetCafe.Core.Business;
using NetCafe.Core.DataAccess;
namespace NetCafe.WinForms;

// Thành viên B: khách hàng, hàng hóa/dịch vụ, nhập tồn kho.
public class CatalogForm : CafeForm
{
    private readonly CatalogService service;
    private readonly DataGridView customers = Grid();
    private readonly DataGridView products = Grid();
    private readonly TextBox name = Input(190);
    private readonly TextBox phone = Input(150);
    private readonly CheckBox active = Check("Hoạt động", true);
    private readonly TextBox productName = Input(190);
    private readonly NumericUpDown price = Number(value: 10000);
    private readonly NumericUpDown stock = Number(1000000, 0);
    private readonly NumericUpDown restock = Number(1000000, 1);
    private readonly CheckBox sell = Check("Đang bán", true);
    private readonly TextBox customerSearch = Input(180);
    private readonly TextBox productSearch = Input(180);
    private int customerId;
    private int productId;
    private List<Customer> allCustomers = new();
    private List<Product> allProducts = new();
    public CatalogForm(CatalogService service) : base("Quản lý khách hàng và dịch vụ")
    {
        this.service = service;
        var tabs = new TabControl { Dock = DockStyle.Fill };
        var customerBar = Bar(LabelFor("Họ tên"), name,
            LabelFor("Điện thoại"), phone, active,
            ButtonFor("Thêm mới", NewCustomerAsync),
            ButtonFor("Lưu khách", SaveCustomerAsync));
        var customerFilter = Bar(LabelFor("Tìm khách"), customerSearch,
            ButtonFor("Tìm", FilterCustomersAsync),
            ButtonFor("Làm mới", RefreshAsync));
        var productBar = Bar(LabelFor("Tên dịch vụ"), productName,
            LabelFor("Giá"), price, LabelFor("Tồn ban đầu"), stock, sell,
            ButtonFor("Thêm mới", NewProductAsync),
            ButtonFor("Lưu dịch vụ", SaveProductAsync));
        var stockBar = Bar(LabelFor("Số lượng nhập thêm"), restock,
            ButtonFor("Nhập kho", RestockAsync),
            LabelFor("Tìm hàng"), productSearch,
            ButtonFor("Tìm", FilterProductsAsync),
            ButtonFor("Làm mới", RefreshAsync));
        tabs.TabPages.Add(Tab("Khách hàng", Page("Danh sách khách hàng", customers, customerBar, customerFilter)));
        tabs.TabPages.Add(Tab("Dịch vụ", Page("Đồ ăn, nước uống và tồn kho", products, productBar, stockBar)));
        Controls.Add(tabs);
        customers.CellClick += (_, e) => { if (e.RowIndex >= 0) SelectCustomer(); };
        products.CellClick += (_, e) => { if (e.RowIndex >= 0) SelectProduct(); };
        Shown += async (_, _) => await RunAsync(RefreshAsync);
    }
    private void SelectCustomer()
    {
        if (customers.CurrentRow?.DataBoundItem is not Customer item) return;
        customerId = item.Id;
        name.Text = item.Name;
        phone.Text = item.Phone;
        active.Checked = item.Enabled;
    }
    private void SelectProduct()
    {
        if (products.CurrentRow?.DataBoundItem is not Product item) return;
        productId = item.Id;
        productName.Text = item.Name;
        price.Value = item.Price;
        stock.Value = item.Stock;
        stock.Enabled = false;
        sell.Checked = item.Enabled;
    }
    private Task NewCustomerAsync()
    {
        customerId = 0;
        name.Clear();
        phone.Clear();
        active.Checked = true;
        customers.ClearSelection();
        return Task.CompletedTask;
    }
    private Task NewProductAsync()
    {
        productId = 0;
        productName.Clear();
        price.Value = 10000;
        stock.Value = 0;
        stock.Enabled = true;
        sell.Checked = true;
        products.ClearSelection();
        return Task.CompletedTask;
    }
    private async Task SaveCustomerAsync()
    {
        await service.SaveCustomerAsync(customerId, name.Text, phone.Text, active.Checked);
        await RefreshAsync();
        Ok("Đã lưu khách hàng.");
    }
    private async Task SaveProductAsync()
    {
        await service.SaveProductAsync(productId, productName.Text, price.Value, (int)stock.Value, sell.Checked);
        await RefreshAsync();
        Ok("Đã lưu dịch vụ.");
    }
    private async Task RestockAsync()
    {
        if (productId == 0) throw new InvalidOperationException("Chọn dịch vụ cần nhập kho.");
        await service.RestockAsync(productId, (int)restock.Value);
        await RefreshAsync();
        Ok("Đã cập nhật tồn kho.");
    }
    private async Task RefreshAsync()
    {
        allCustomers = await service.CustomersAsync();
        allProducts = await service.ProductsAsync();
        await NewCustomerAsync();
        await NewProductAsync();
        await FilterCustomersAsync();
        await FilterProductsAsync();
    }
    private Task FilterCustomersAsync()
    {
        var q = customerSearch.Text.Trim();
        var result = allCustomers.Where(x => x.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || x.Phone.Contains(q)).ToList();
        Bind(customers, result, (nameof(Customer.Id), "ID"), (nameof(Customer.Name), "Họ tên"),
            (nameof(Customer.Phone), "Điện thoại"), (nameof(Customer.Enabled), "Hoạt động"));
        return Task.CompletedTask;
    }
    private Task FilterProductsAsync()
    {
        var q = productSearch.Text.Trim();
        var result = allProducts.Where(x => x.Name.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
        Bind(products, result, (nameof(Product.Id), "ID"), (nameof(Product.Name), "Tên dịch vụ"),
            (nameof(Product.Price), "Giá (đ)"), (nameof(Product.Stock), "Tồn kho"), (nameof(Product.Enabled), "Đang bán"));
        return Task.CompletedTask;
    }
}
