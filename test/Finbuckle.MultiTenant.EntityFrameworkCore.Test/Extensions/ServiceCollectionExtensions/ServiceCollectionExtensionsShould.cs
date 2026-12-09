// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.EntityFrameworkCore.Extensions;
using Finbuckle.MultiTenant.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Finbuckle.MultiTenant.EntityFrameworkCore.Test.Extensions.ServiceCollectionExtensions;

public class ServiceCollectionExtensionsShould
{
    private static IServiceProvider BuildPooledServiceProvider(string dbName, TenantInfoHolder tenantHolder)
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo, string>();
        services.AddSingleton(tenantHolder);
        services.AddSingleton<ITenantContext<TenantInfo, string>>(sp =>
            new TestTenantContext<TenantInfo>(sp.GetRequiredService<TenantInfoHolder>()));
        services.AddSingleton<ITenantContext<string>>(sp => sp.GetRequiredService<ITenantContext<TenantInfo, string>>());
        services.AddPooledMultiTenantDbContext<PooledTestDbContext,string>(
            options => options.UseSqlite($"DataSource={dbName};Mode=Memory;Cache=Shared"),
            poolSize: 1);
        return services.BuildServiceProvider();
    }

    private static IServiceProvider BuildNonPooledServiceProvider(string dbName, TenantInfoHolder tenantHolder)
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo, string>();
        services.AddSingleton(tenantHolder);
        services.AddSingleton<ITenantContext<TenantInfo, string>>(sp =>
            new TestTenantContext<TenantInfo>(sp.GetRequiredService<TenantInfoHolder>()));
        services.AddSingleton<ITenantContext<string>>(sp => sp.GetRequiredService<ITenantContext<TenantInfo, string>>());
        services.AddMultiTenantDbContext<NonPooledTestDbContext,string>(
            options => options.UseSqlite($"DataSource={dbName};Mode=Memory;Cache=Shared"));
        return services.BuildServiceProvider();
    }

    // AddPooledMultiTenantDbContext tests

    [Fact]
    public void AddPooledMultiTenantDbContext_ReusesPooledContextInstance()
    {
        var tenantHolder = new TenantInfoHolder();
        var sp = BuildPooledServiceProvider("pool-reuse-test", tenantHolder);
        tenantHolder.Current = new TenantInfo { Id = "tenant-a", Identifier = "tenant-a" };

        PooledTestDbContext ctx1;
        using (var scope1 = sp.CreateScope())
        {
            ctx1 = scope1.ServiceProvider.GetRequiredService<PooledTestDbContext>();
        }
        // scope1 disposed – context returned to pool

        using var scope2 = sp.CreateScope();
        var ctx2 = scope2.ServiceProvider.GetRequiredService<PooledTestDbContext>();

        Assert.True(ReferenceEquals(ctx1, ctx2));
    }

    [Fact]
    public void AddPooledMultiTenantDbContext_ClearsChangeTrackerAndRebindsTenantOnReuse()
    {
        var tenantHolder = new TenantInfoHolder();
        var sp = BuildPooledServiceProvider("pool-clear-rebind-test", tenantHolder);
        var tenantA = new TenantInfo { Id = "tenant-a", Identifier = "tenant-a" };
        var tenantB = new TenantInfo { Id = "tenant-b", Identifier = "tenant-b" };

        // Scope 1: track an unsaved entity
        tenantHolder.Current = tenantA;
        using (var scope1 = sp.CreateScope())
        {
            var ctx1 = scope1.ServiceProvider.GetRequiredService<PooledTestDbContext>();
            ctx1.Add(new PooledBlog { Title = "unsaved" });
            Assert.Single(ctx1.ChangeTracker.Entries());
        }
        // ctx1 returned to pool with state intact; AddPooledMultiTenantDbContext clears it on next resolution

        // Scope 2: same pooled context instance, but cleared and rebound to tenantB
        tenantHolder.Current = tenantB;
        using var scope2 = sp.CreateScope();
        var ctx2 = scope2.ServiceProvider.GetRequiredService<PooledTestDbContext>();

        Assert.Empty(ctx2.ChangeTracker.Entries());
        Assert.Equal(tenantB.Id, ctx2.TenantInfo!.Id);
    }

    // AddMultiTenantDbContext tests

    [Fact]
    public void AddPooledMultiTenantDbContext_ResolvesWithoutTenantOutsideAmbientScope()
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo, string>();
        services.AddPooledMultiTenantDbContext<PooledTestDbContext, string>(
            options => options.UseSqlite("DataSource=pool-no-scope-test;Mode=Memory;Cache=Shared"),
            poolSize: 1);
        using var sp = services.BuildServiceProvider();
        using var scope = sp.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<PooledTestDbContext>();

        Assert.Null(context.TenantInfo);
        // Without a tenant, multi-tenant entities still can't be tracked, so nothing is written to an unknown tenant.
        Assert.Throws<MultiTenantException>(() => context.Add(new PooledBlog { Title = "blog" }));
    }

    [Fact]
    public void AddMultiTenantDbContext_ResolvesWithoutTenantOutsideAmbientScope()
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo, string>();
        services.AddMultiTenantDbContext<NonPooledTestDbContext, string>(
            options => options.UseSqlite("DataSource=no-scope-test;Mode=Memory;Cache=Shared"));
        using var sp = services.BuildServiceProvider();
        using var scope = sp.CreateScope();

        var context = scope.ServiceProvider.GetRequiredService<NonPooledTestDbContext>();

        Assert.Null(context.TenantInfo);
        // Without a tenant, multi-tenant entities still can't be tracked, so nothing is written to an unknown tenant.
        Assert.Throws<MultiTenantException>(() => context.Add(new NonPooledBlog { Title = "blog" }));
    }

    [Fact]
    public void AddMultiTenantDbContext_ServiceProviderOverloadBuildsOptionsPerTenant()
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo, string>();
        services.AddMultiTenantDbContext<NonPooledTestDbContext, string>((sp, options) =>
        {
            var tenantInfo = sp.GetRequiredService<ITenantContext<TenantInfo, string>>().TenantInfo;
            options.UseSqlite($"DataSource={tenantInfo?.Id}.db");
        });
        using var sp = services.BuildServiceProvider();

        string GetConnectionString(string tenantId)
        {
            using var scope = sp.CreateScope();
            scope.ServiceProvider.BeginTenantScope(new TenantInfo { Id = tenantId, Identifier = tenantId });
            return scope.ServiceProvider.GetRequiredService<NonPooledTestDbContext>().Database.GetConnectionString()!;
        }

        Assert.Equal("DataSource=tenant-a.db", GetConnectionString("tenant-a"));
        Assert.Equal("DataSource=tenant-b.db", GetConnectionString("tenant-b"));
    }

    [Fact]
    public void AddMultiTenantDbContext_RegistersDbContextAsScoped()
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo, string>();
        services.AddMultiTenantDbContext<NonPooledTestDbContext, string>(
            options => options.UseSqlite("DataSource=:memory:"));

        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(NonPooledTestDbContext));
        Assert.NotNull(descriptor);
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
    }

    [Fact]
    public void AddMultiTenantDbContext_CreatesNewInstancePerScope()
    {
        var tenantHolder = new TenantInfoHolder();
        var sp = BuildNonPooledServiceProvider("non-pooled-new-instance", tenantHolder);
        var tenant = new TenantInfo { Id = "tenant-a", Identifier = "tenant-a" };
        tenantHolder.Current = tenant;

        NonPooledTestDbContext ctx1;
        using (var scope1 = sp.CreateScope())
        {
            ctx1 = scope1.ServiceProvider.GetRequiredService<NonPooledTestDbContext>();
        }

        using var scope2 = sp.CreateScope();
        var ctx2 = scope2.ServiceProvider.GetRequiredService<NonPooledTestDbContext>();

        Assert.False(ReferenceEquals(ctx1, ctx2));
    }

    [Fact]
    public void AddMultiTenantDbContext_SetsTenantInfoOnContext()
    {
        var tenantHolder = new TenantInfoHolder();
        var sp = BuildNonPooledServiceProvider("non-pooled-tenant-info", tenantHolder);
        var tenant = new TenantInfo { Id = "tenant-x", Identifier = "tenant-x" };
        tenantHolder.Current = tenant;

        using var scope = sp.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<NonPooledTestDbContext>();

        Assert.Equal("tenant-x", ctx.TenantInfo!.Id);
    }

    [Fact]
    public void AddMultiTenantDbContext_EnforcesMultiTenantOnTracking()
    {
        var tenantHolder = new TenantInfoHolder();
        var sp = BuildNonPooledServiceProvider("non-pooled-tracking", tenantHolder);
        var tenant = new TenantInfo { Id = "tenant-t", Identifier = "tenant-t" };
        tenantHolder.Current = tenant;

        using var scope = sp.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<NonPooledTestDbContext>();
        ctx.Add(new NonPooledBlog { Title = "test" });

        var tenantId = ctx.ChangeTracker.Entries().Single().Property("TenantId").CurrentValue;
        Assert.Equal("tenant-t", tenantId);
    }

    [Fact]
    public void AddMultiTenantDbContext_ServiceProviderOverloadPassesServiceProviderToOptionsAction()
    {
        string? capturedValue = null;
        var services = new ServiceCollection();
        var tenantHolder = new TenantInfoHolder();
        services.AddMultiTenant<TenantInfo, string>();
        services.AddSingleton(tenantHolder);
        services.AddSingleton<ITenantContext<TenantInfo, string>>(sp =>
            new TestTenantContext<TenantInfo>(sp.GetRequiredService<TenantInfoHolder>()));
        services.AddSingleton<ITenantContext<string>>(sp => sp.GetRequiredService<ITenantContext<TenantInfo, string>>());
        services.AddSingleton("test-connection-string");
        services.AddMultiTenantDbContext<NonPooledTestDbContext,string>((sp, options) =>
        {
            capturedValue = sp.GetRequiredService<string>();
            options.UseSqlite("DataSource=:memory:");
        });

        var provider = services.BuildServiceProvider();
        tenantHolder.Current = new TenantInfo { Id = "t", Identifier = "t" };

        using var scope = provider.CreateScope();
        _ = scope.ServiceProvider.GetRequiredService<NonPooledTestDbContext>();

        Assert.Equal("test-connection-string", capturedValue);
    }

    [Fact]
    public void AddMultiTenantDbContext_ParameterlessOverloadRegistersDbContextAsScoped()
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo, string>();
        services.AddMultiTenantDbContext<NonPooledTestDbContext,string>();

        var descriptor = services.FirstOrDefault(d => d.ServiceType == typeof(NonPooledTestDbContext));
        Assert.NotNull(descriptor);
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
    }

    /// <summary>
    /// Regression test: AddMultiTenantDbContext must set TenantInfo from the ambient
    /// ITenantContext even when the DbContext does NOT inherit from
    /// MultiTenantDbContext (i.e. no constructor-injected accessor).
    /// Without the explicit assignment in the scoped factory lambda, TenantInfo would
    /// remain null for such custom contexts.
    /// </summary>
    [Fact]
    public void AddMultiTenantDbContext_SetsTenantInfoOnCustomContext_WithoutConstructorInjection()
    {
        var services = new ServiceCollection();
        var tenantHolder = new TenantInfoHolder();
        services.AddMultiTenant<TenantInfo, string>();
        services.AddSingleton(tenantHolder);
        services.AddSingleton<ITenantContext<TenantInfo, string>>(sp =>
            new TestTenantContext<TenantInfo>(sp.GetRequiredService<TenantInfoHolder>()));
        services.AddSingleton<ITenantContext<string>>(sp => sp.GetRequiredService<ITenantContext<TenantInfo, string>>());
        services.AddMultiTenantDbContext<CustomIMultiTenantDbContext, string>(
            options => options.UseSqlite("DataSource=:memory:"));

        var sp = services.BuildServiceProvider();
        var tenant = new TenantInfo { Id = "tenant-custom", Identifier = "tenant-custom" };
        tenantHolder.Current = tenant;

        using var scope = sp.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<CustomIMultiTenantDbContext>();

        Assert.Equal("tenant-custom", ctx.TenantInfo!.Id);
    }

    private sealed class TenantInfoHolder
    {
        public TenantInfo? Current { get; set; }
    }

    private sealed class TestTenantContext<TTenantInfo>(TenantInfoHolder holder) : ITenantContext<TTenantInfo,string>
        where TTenantInfo : ITenantInfo<string>
    {
        public TTenantInfo? TenantInfo
        {
            get => (TTenantInfo?)(object?)holder.Current;
            set => holder.Current = (TenantInfo?)(object?)value;
        }
        ITenantInfo<string>? ITenantContext<string>.TenantInfo
        {
            get => TenantInfo;
            set => TenantInfo = (TTenantInfo?)value;
        }

        public bool IsResolved => TenantInfo != null;
        public IDictionary<object, object> Items { get; } = new Dictionary<object, object>();
    }
}

public class NonPooledTestDbContext(DbContextOptions<NonPooledTestDbContext> options)
    : EntityFrameworkCore.MultiTenantDbContext<string>(options)
{
    public DbSet<NonPooledBlog>? Blogs { get; set; }
}

[MultiTenant]
public class NonPooledBlog
{
    public int Id { get; set; }
    public string? Title { get; set; }
}

public class PooledTestDbContext(DbContextOptions<PooledTestDbContext> options)
    : EntityFrameworkCore.MultiTenantDbContext<string>(options)
{
    public DbSet<PooledBlog>? Blogs { get; set; }
}

[MultiTenant]
public class PooledBlog
{
    public int Id { get; set; }
    public string? Title { get; set; }
}

/// <summary>
/// A DbContext that implements IMultiTenantDbContext directly, WITHOUT inheriting from
    /// MultiTenantDbContext and WITHOUT constructor-injecting ITenantContext.
/// TenantInfo must be wired up externally by the service registration.
/// </summary>
public class CustomIMultiTenantDbContext(DbContextOptions<CustomIMultiTenantDbContext> options)
    : DbContext(options), IMultiTenantDbContext<string>
{
    public ITenantInfo<string>? TenantInfo { get; set; }
    public TenantMismatchMode TenantMismatchMode { get; } = TenantMismatchMode.Throw;
    public TenantNotSetMode TenantNotSetMode { get; } = TenantNotSetMode.Throw;

    public DbSet<CustomBlog>? Blogs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ConfigureMultiTenant<string>();
}

[MultiTenant]
public class CustomBlog
{
    public int Id { get; set; }
    public string? Title { get; set; }
}
