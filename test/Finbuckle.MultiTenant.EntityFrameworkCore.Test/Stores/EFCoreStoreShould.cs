// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.EntityFrameworkCore.Stores;
using Finbuckle.MultiTenant.Test.Stores;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace Finbuckle.MultiTenant.EntityFrameworkCore.Test.Stores;

public class EfCoreStoreShould
    : MultiTenantStoreTestBase, IDisposable
{
    public class TestEfCoreStoreDbContext : EFCoreStoreDbContext<TenantInfo,string>
    {
        public TestEfCoreStoreDbContext(DbContextOptions options) : base(options)
        {
        }
    }

    private readonly SqliteConnection _connection = new SqliteConnection("DataSource=:memory:");

    public void Dispose()
    {
        _connection.Dispose();
    }

    private IProperty? GetModelProperty(string propName)
    {
        _connection.Open();
        var options = new DbContextOptionsBuilder().UseSqlite(_connection).Options;
        var dbContext = new TestEfCoreStoreDbContext(options);

        var model = dbContext.Model.FindEntityType(typeof(TenantInfo));
        var prop = model?.GetProperties().SingleOrDefault(p => p.Name == propName);
        return prop;
    }

    protected override async Task<IMultiTenantStore<TenantInfo,string>> CreateTestStore()
    {
        _connection.Open();
        var options = new DbContextOptionsBuilder().UseSqlite(_connection).Options;
        var dbContext = new TestEfCoreStoreDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        var store = new EFCoreStore<TestEfCoreStoreDbContext, TenantInfo,string>(dbContext);
        return await PopulateTestStore(store);
    }

    protected override Task<IMultiTenantStore<TenantInfo, string>> PopulateTestStore(IMultiTenantStore<TenantInfo, string> store)
    {
        return base.PopulateTestStore(store);
    }

    [Fact]
    public void AddTenantIdAsKey()
    {
        var prop = GetModelProperty("Id");
        Assert.True(prop!.IsPrimaryKey());
    }

    [Fact]
    public void AddIdentifierUniqueConstraint()
    {
        var prop = GetModelProperty("Identifier");
        Assert.True(prop!.IsIndex());
    }

    [Fact]
    public async Task NotTrackContextOnGet()
    {
        var store = (EFCoreStore<TestEfCoreStoreDbContext, TenantInfo, string>)await CreateTestStore();
        var tenant = await store.GetAsync("initech-id");

        var entity = store.dbContext.Entry(tenant!);
        Assert.Equal(EntityState.Detached, entity.State);
    }

    [Fact]
    public async Task NotTrackContextOnGetByIdentifier()
    {
        var store = (EFCoreStore<TestEfCoreStoreDbContext, TenantInfo, string>)await CreateTestStore();
        var tenant = await store.GetByIdentifierAsync("initech");

        var entity = store.dbContext.Entry(tenant!);
        Assert.Equal(EntityState.Detached, entity.State);
    }

    [Fact]
    public async Task NotTrackContextOnGetAll()
    {
        var store = (EFCoreStore<TestEfCoreStoreDbContext, TenantInfo, string>)await CreateTestStore();
        var tenant = (await store.GetAllAsync()).First();

        var entity = store.dbContext.Entry(tenant);
        Assert.Equal(EntityState.Detached, entity.State);
    }

    [Fact]
    public async Task OrderPagedGetAllByIdentifier()
    {
        _connection.Open();
        var options = new DbContextOptionsBuilder().UseSqlite(_connection).Options;
        var dbContext = new TestEfCoreStoreDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();
        var store = new EFCoreStore<TestEfCoreStoreDbContext, TenantInfo, string>(dbContext);

        // Added out of identifier order, with Ids in a different order again.
        await store.AddAsync(new TenantInfo { Id = "1", Identifier = "charlie" });
        await store.AddAsync(new TenantInfo { Id = "2", Identifier = "alpha" });
        await store.AddAsync(new TenantInfo { Id = "3", Identifier = "delta" });
        await store.AddAsync(new TenantInfo { Id = "4", Identifier = "bravo" });

        var firstPage = await store.GetAllAsync(2, 0);
        var secondPage = await store.GetAllAsync(2, 2);

        Assert.Equal(["alpha", "bravo"], firstPage.Select(t => t.Identifier));
        Assert.Equal(["charlie", "delta"], secondPage.Select(t => t.Identifier));
    }

    [Fact]
    public async Task NotTrackContextOnAdd()
    {
        var store = (EFCoreStore<TestEfCoreStoreDbContext, TenantInfo, string>)await CreateTestStore();
        var tenant = new TenantInfo { Id = "test-id", Identifier = "test-identifier" };
        await store.AddAsync(tenant);

        var entity = store.dbContext.Entry(tenant);
        Assert.Equal(EntityState.Detached, entity.State);
    }

    [Fact]
    public async Task NotTrackContextOnUpdate()
    {
        var store = (EFCoreStore<TestEfCoreStoreDbContext, TenantInfo, string>)await CreateTestStore();
        var tenant = await store.GetByIdentifierAsync("initech");
        tenant = new TenantInfo { Id = tenant!.Id, Identifier = tenant.Identifier };
        await store.UpdateAsync(tenant);

        var entity = store.dbContext.Entry(tenant);
        Assert.Equal(EntityState.Detached, entity.State);
    }

    [Fact]
    public async Task NotTrackContextOnRemove()
    {
        var store = (EFCoreStore<TestEfCoreStoreDbContext, TenantInfo, string>)await CreateTestStore();
        var tenant = await store.GetByIdentifierAsync("initech");
        tenant = new TenantInfo { Id = tenant!.Id, Identifier = tenant.Identifier };
        await store.RemoveAsync(tenant.Id);

        var entity = store.dbContext.Entry(tenant);
        Assert.Equal(EntityState.Detached, entity.State);
    }

    // Basic store functionality tested in MultiTenantStoresShould.cs

    [Fact]
    public override async Task GetTenantInfoFromStoreById()
    {
        await base.GetTenantInfoFromStoreById();
    }

    [Fact]
    public override async Task ReturnNullWhenGettingByIdIfTenantInfoNotFound()
    {
        await base.ReturnNullWhenGettingByIdIfTenantInfoNotFound();
    }

    [Fact]
    public override async Task GetTenantInfoFromStoreByIdentifier()
    {
        await base.GetTenantInfoFromStoreByIdentifier();
    }

    [Fact]
    public override async Task ReturnNullWhenGettingByIdentifierIfTenantInfoNotFound()
    {
        await base.ReturnNullWhenGettingByIdentifierIfTenantInfoNotFound();
    }

    [Fact]
    public override async Task AddTenantInfoToStore()
    {
        await base.AddTenantInfoToStore();
    }

    [Fact]
    public override async Task RemoveTenantInfoFromStore()
    {
        await base.RemoveTenantInfoFromStore();
    }

    [Fact]
    public override async Task UpdateTenantInfoInStore()
    {
        await base.UpdateTenantInfoInStore();
    }

    [Fact]
    public override async Task GetAllTenantsFromStoreAsync()
    {
        await base.GetAllTenantsFromStoreAsync();
    }
    
    [Fact]
    public override async Task GetAllTenantsFromStoreAsyncSkip1Take1()
    {
        await base.GetAllTenantsFromStoreAsyncSkip1Take1();
    }

    [Fact]
    public async Task ReturnFalseWhenRemovingNonExistentTenant()
    {
        var store = await CreateTestStore();
        var result = await store.RemoveAsync("identifier-that-does-not-exist");
        Assert.False(result);
    }

    [Fact]
    public async Task ThrowWhenAddingTenantWithDuplicateId()
    {
        var store = await CreateTestStore();
        var duplicate = new TenantInfo { Id = "initech-id", Identifier = "unique-new-identifier" };
        await Assert.ThrowsAnyAsync<Exception>(() => store.AddAsync(duplicate));
    }

    [Fact]
    public async Task ThrowWhenUpdatingNonExistentTenant()
    {
        var store = await CreateTestStore();
        var nonExistent = new TenantInfo { Id = "does-not-exist", Identifier = "does-not-exist" };
        await Assert.ThrowsAnyAsync<Exception>(() => store.UpdateAsync(nonExistent));
    }
}
