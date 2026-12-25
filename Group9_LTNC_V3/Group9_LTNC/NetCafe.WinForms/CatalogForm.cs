using NetCafe.Core.Business;
using NetCafe.Core.DataAccess;
using System.Drawing;
namespace NetCafe.WinForms;

// Thành viên B: CRUD khách hàng, loại sản phẩm, sản phẩm và nhập kho.
public class CatalogForm : CafeForm
{
    private readonly CatalogService service;
    private readonly SessionService sessions;
    private readonly DataGridView orders = Grid();
    private readonly Label orderSummary = new() { AutoSize = true, ForeColor = Teal, Margin = new Padding(8,12,8,4) };
    private readonly DataGridView customers = Grid(), products = Grid(), categories = Grid();
    private readonly TextBox name = Input(180), phone = Input(145), productName = Input(180), categoryName = Input(190);
    private readonly TextBox customerSearch = Input(180), productSearch = Input(180);
    private readonly ComboBox category = Combo(145), categoryFilter = Combo(145);
    private readonly CheckBox active = Check("Hoạt động", true), sell = Check("Đang bán", true);
    private readonly NumericUpDown price = Number(value: 10000), stock = Number(1000000), restock = Number(1000000, 1);
    private readonly Label productSummary = new() { AutoSize = true, ForeColor = Teal, Margin = new Padding(8, 12, 8, 4) };
    private int customerId, productId, categoryId;
    private bool loading;
    private List<Customer> allCustomers = new();
    private List<Product> allProducts = new();
    private List<ProductCategory> allCategories = new();
    private record ProductRow(int Id, string Name, string Category, decimal Price, int Stock, string Status);
    public CatalogForm(CatalogService service, SessionService sessions) : base("Kho & dịch vụ")
    {
        this.service = service; this.sessions = sessions;
        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(16, 7) };
        tabs.TabPages.Add(Tab("Order chờ", Page("Kho & dịch vụ / Order chờ", orders, Bar(ButtonFor("✓ Đã giao món", DeliverAsync), ButtonFor("Làm mới", RefreshAsync), orderSummary))));
        tabs.TabPages.Add(Tab("Tổng quan kho", Page("Kho & dịch vụ / Sản phẩm", products,
            Bar(LabelFor("Tên sản phẩm"), productName, LabelFor("Loại"), category, LabelFor("Giá (đ)"), price, LabelFor("Tồn đầu"), stock, sell),
            Bar(ButtonFor("+ Thêm mới", NewProductAsync), ButtonFor("Lưu sản phẩm", SaveProductAsync), ButtonFor("Xóa sản phẩm", DeleteProductAsync), LabelFor("Nhập SL"), restock, ButtonFor("Nhập kho", RestockAsync)),
            Bar(LabelFor("Tìm hàng"), productSearch, categoryFilter, ButtonFor("Làm mới", RefreshAsync), productSummary))));
        tabs.TabPages.Add(Tab("Loại sản phẩm", Page("Kho & dịch vụ / Danh mục loại", categories,
            Bar(LabelFor("Tên loại"), categoryName, ButtonFor("+ Thêm mới", NewCategoryAsync), ButtonFor("Lưu loại", SaveCategoryAsync), ButtonFor("Xóa loại", DeleteCategoryAsync), ButtonFor("Làm mới", RefreshAsync)))));
        tabs.TabPages.Add(Tab("Khách hàng", Page("Danh sách khách hàng", customers,
            Bar(LabelFor("Họ tên"), name, LabelFor("Điện thoại"), phone, active),
            Bar(ButtonFor("+ Thêm mới", NewCustomerAsync), ButtonFor("Lưu khách", SaveCustomerAsync), ButtonFor("Xóa khách", DeleteCustomerAsync), LabelFor("Tìm khách"), customerSearch, ButtonFor("Làm mới", RefreshAsync)))));
        Controls.Add(tabs);
        products.SelectionChanged += (_, _) => { if (!loading && products.SelectedRows.Count > 0) SelectProduct(); };
        categories.SelectionChanged += (_, _) => { if (!loading && categories.SelectedRows.Count > 0) SelectCategory(); };
        customers.SelectionChanged += (_, _) => { if (!loading && customers.SelectedRows.Count > 0) SelectCustomer(); };
        productSearch.TextChanged += (_, _) => { if (!loading) FilterProducts(); };
        categoryFilter.SelectedIndexChanged += (_, _) => { if (!loading) FilterProducts(); };
        customerSearch.TextChanged += (_, _) => { if (!loading) FilterCustomers(); };
        products.CellFormatting += (_, e) => {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || products.Rows[e.RowIndex].DataBoundItem is not ProductRow row) return;
            if (products.Columns[e.ColumnIndex].DataPropertyName == nameof(ProductRow.Stock) && row.Stock <= 5) { e.CellStyle!.ForeColor = Color.Firebrick; e.CellStyle.BackColor = Color.MistyRose; }
            if (products.Columns[e.ColumnIndex].DataPropertyName == nameof(ProductRow.Status)) e.CellStyle!.ForeColor = row.Status == "Đang bán" ? Color.SeaGreen : Color.DimGray;
        };
        Load += async (_, _) => await RunAsync(RefreshAsync);
    }
    private void SelectCustomer()
    {
        if (customers.SelectedRows[0].DataBoundItem is not Customer item) return;
        customerId = item.Id; name.Text = item.Name; phone.Text = item.Phone; active.Checked = item.Enabled;
    }
    private void SelectProduct()
    {
        if (products.SelectedRows[0].DataBoundItem is not ProductRow row) return;
        var item = allProducts.Single(x => x.Id == row.Id);
        productId = item.Id; productName.Text = item.Name; category.SelectedValue = item.CategoryId;
        price.Value = item.Price; stock.Value = item.Stock; stock.Enabled = false; sell.Checked = item.Enabled;
    }
    private void SelectCategory()
    {
        if (categories.SelectedRows[0].DataBoundItem is not ProductCategory item) return;
        categoryId = item.Id; categoryName.Text = item.Name;
    }
    private Task NewCustomerAsync()
    {
        customerId = 0; name.Clear(); phone.Clear(); active.Checked = true; customers.ClearSelection(); customers.CurrentCell = null;
        return Task.CompletedTask;
    }
    private Task NewProductAsync()
    {
        productId = 0; productName.Clear(); price.Value = 10000; stock.Value = 0; stock.Enabled = true; sell.Checked = true;
        category.SelectedIndex = category.Items.Count > 0 ? 0 : -1; products.ClearSelection(); products.CurrentCell = null;
        return Task.CompletedTask;
    }
    private Task NewCategoryAsync()
    {
        categoryId = 0; categoryName.Clear(); categories.ClearSelection(); categories.CurrentCell = null;
        return Task.CompletedTask;
    }
    private async Task SaveCustomerAsync()
    {
        await service.SaveCustomerAsync(customerId, name.Text, phone.Text, active.Checked); await RefreshAsync(); Ok("Đã lưu khách hàng.");
    }
    private async Task SaveProductAsync()
    {
        await service.SaveProductAsync(productId, productName.Text, price.Value, (int)stock.Value, sell.Checked, ChoiceId(category));
        await RefreshAsync(); Ok("Đã lưu sản phẩm.");
    }
    private async Task SaveCategoryAsync()
    {
        await service.SaveCategoryAsync(categoryId, categoryName.Text); await RefreshAsync(); Ok("Đã lưu loại sản phẩm.");
    }
    private async Task DeleteCustomerAsync()
    {
        var row = Selected<Customer>(customers);
        if (!Confirm($"Xóa {row.Name}? Khách có tài khoản hoặc lịch sử sẽ được chuyển sang ngừng hoạt động.")) return;
        bool deleted = await service.DeleteCustomerAsync(row.Id); await RefreshAsync(); Ok(deleted ? "Đã xóa khách." : "Đã ngừng hoạt động, giữ tài khoản và lịch sử.");
    }
    private async Task DeleteProductAsync()
    {
        var row = Selected<ProductRow>(products);
        if (!Confirm($"Xóa {row.Name}? Sản phẩm từng bán sẽ được ngừng bán để bảo toàn hóa đơn.")) return;
        bool deleted = await service.DeleteProductAsync(row.Id); await RefreshAsync(); Ok(deleted ? "Đã xóa sản phẩm khỏi kho." : "Đã ngừng bán, giữ lịch sử hóa đơn.");
    }
    private async Task DeleteCategoryAsync()
    {
        var row = Selected<ProductCategory>(categories);
        if (!Confirm($"Xóa loại {row.Name}?")) return;
        await service.DeleteCategoryAsync(row.Id); await RefreshAsync(); Ok("Đã xóa loại sản phẩm.");
    }
    private async Task RestockAsync()
    {
        var row = Selected<ProductRow>(products);
        await service.RestockAsync(row.Id, (int)restock.Value); await RefreshAsync(); Ok("Đã nhập kho.");
    }
    private async Task DeliverAsync()
    {
        var row = Selected<OrderRow>(orders);
        await sessions.DeliverAsync(row.Id); await RefreshAsync(); Ok("Đã xác nhận giao món.");
    }
    private async Task RefreshAsync()
    {
        var filterId = categoryFilter.SelectedItem is Choice choice ? choice.Id : 0;
        loading = true;
        try {
            var pending = await sessions.PendingOrdersAsync();
            Bind(orders, pending, (nameof(OrderRow.Id), "Order"), (nameof(OrderRow.Computer), "Máy"), (nameof(OrderRow.Product), "Món"), (nameof(OrderRow.Quantity), "SL"), (nameof(OrderRow.Total), "Thành tiền"));
            orderSummary.Text = $"{pending.Count} món chờ giao";
            allCustomers = await service.CustomersAsync(); allCategories = await service.CategoriesAsync(); allProducts = await service.ProductsAsync();
            Choices(category, allCategories.Select(x => new Choice(x.Id, x.Name)));
            Choices(categoryFilter, new[] { new Choice(0, "Tất cả loại") }.Concat(allCategories.Select(x => new Choice(x.Id, x.Name))), allCategories.Any(x => x.Id == filterId) ? filterId : 0);
            Bind(categories, allCategories, (nameof(ProductCategory.Id), "Mã loại"), (nameof(ProductCategory.Name), "Tên loại"));
            FilterCustomers(); FilterProducts(); await NewCategoryAsync();
        } finally { loading = false; }
    }
    private void FilterCustomers()
    {
        var previous = loading; loading = true;
        try { var q = customerSearch.Text.Trim();
            Bind(customers, allCustomers.Where(x => x.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || x.Phone.Contains(q)).ToList(), (nameof(Customer.Id), "ID"), (nameof(Customer.Name), "Họ tên"), (nameof(Customer.Phone), "Điện thoại"), (nameof(Customer.Enabled), "Hoạt động"));
            _ = NewCustomerAsync();
        } finally { loading = previous; }
    }
    private void FilterProducts()
    {
        var previous = loading; loading = true;
        try { var q = productSearch.Text.Trim(); var filterId = categoryFilter.SelectedItem is Choice c ? c.Id : 0;
            var rows = allProducts.Where(x => x.Name.Contains(q, StringComparison.OrdinalIgnoreCase) && (filterId == 0 || x.CategoryId == filterId)).Select(x => new ProductRow(x.Id, x.Name, x.Category.Name, x.Price, x.Stock, x.Enabled ? "Đang bán" : "Ngừng bán")).ToList();
            Bind(products, rows, (nameof(ProductRow.Id), "ID"), (nameof(ProductRow.Name), "Tên sản phẩm"), (nameof(ProductRow.Category), "Loại"), (nameof(ProductRow.Price), "Đơn giá (đ)"), (nameof(ProductRow.Stock), "Tồn kho"), (nameof(ProductRow.Status), "Trạng thái"));
            productSummary.Text = $"{rows.Count}/{allProducts.Count} sản phẩm  •  Sắp hết: {allProducts.Count(x => x.Enabled && x.Stock <= 5)}";
            _ = NewProductAsync();
        } finally { loading = previous; }
    }
}
