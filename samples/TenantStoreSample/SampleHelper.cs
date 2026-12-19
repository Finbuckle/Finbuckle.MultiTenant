using Finbuckle.MultiTenant;

namespace TenantStoreSample;

public static class SampleHelper
{
    /// <summary>
    /// Creates the tenant database and adds the sample tenants through <see cref="TenantManager{TTenantInfo,TId}"/>
    /// if the store is empty.
    /// </summary>
    public static async Task SeedTenantsAsync(WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<TenantStoreDbContext>();
        // EnsureCreated keeps the sample simple but never changes an existing database. Real apps use migrations.
        await db.Database.EnsureCreatedAsync();

        var tenantManager = scope.ServiceProvider.GetRequiredService<TenantManager<AppTenantInfo, Guid>>();
        if ((await tenantManager.GetAllAsync()).Any())
            return;

        await tenantManager.AddAsync(new AppTenantInfo(Guid.NewGuid(), "acme", "Acme Inc."));
        await tenantManager.AddAsync(new AppTenantInfo(Guid.NewGuid(), "initech", "Initech LLC"));
        await tenantManager.AddAsync(new AppTenantInfo(Guid.NewGuid(), "globex", "Globex Corporation"));
    }
}
