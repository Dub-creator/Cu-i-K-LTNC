using Microsoft.Extensions.DependencyInjection;
using PhoneStore.Business;

namespace PhoneStore.View.Infrastructure;

// Mỗi lần thao tác Database dùng DI scope riêng; DbContext được dispose sau await.
public sealed class UiRunner
{
    private readonly IServiceScopeFactory _factory;
    public UiRunner(IServiceScopeFactory factory) => _factory = factory;

    public async Task InvokeAsync(Func<IStoreService, Task> operation)
    {
        using var scope = _factory.CreateScope();
        await operation(scope.ServiceProvider.GetRequiredService<IStoreService>());
    }
    public async Task<T> InvokeAsync<T>(Func<IStoreService, Task<T>> operation)
    {
        using var scope = _factory.CreateScope();
        return await operation(scope.ServiceProvider.GetRequiredService<IStoreService>());
    }
}
