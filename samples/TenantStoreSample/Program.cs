using Finbuckle.MultiTenant.AspNetCore.Extensions;
using Finbuckle.MultiTenant.EntityFrameworkCore.Extensions;
using Finbuckle.MultiTenant.Extensions;
using Microsoft.EntityFrameworkCore;
using TenantStoreSample;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();

// The primary store's database. WithEFCoreStore below uses this registration because it is added first.
var connectionString = builder.Configuration.GetConnectionString("TenantStore") ??
                       throw new InvalidOperationException("Connection string 'TenantStore' not found.");
builder.Services.AddDbContext<TenantStoreDbContext>(options => options.UseSqlite(connectionString));

// The distributed cache behind the second store cache. Replace with Redis, SQL Server, etc. in production.
builder.Services.AddDistributedMemoryCache();

// ResolutionTrace hooks into the store cache and store events to record how each request's tenant was found.
builder.Services.AddMultiTenant<AppTenantInfo, Guid>(options => ResolutionTrace.Configure(options.Events))
    // The tenant comes from the {__tenant__} route value, e.g. /acme.
    .WithRouteStrategy()
    // Store caches are checked in the order they are registered, then the primary store.
    // After a write, TenantManager clears the memory cache only on the server that made the change, so with several
    // servers the others can serve the old tenant until their entry expires. Keep its expiration short and absolute:
    // a sliding expiration would keep a busy tenant's stale entry alive indefinitely. The distributed cache is
    // shared, so its entries are cleared for every server and can live longer.
    .WithMemoryCacheStoreCache(options => options.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5))
    .WithDistributedCacheStoreCache(options => options.SlidingExpiration = TimeSpan.FromMinutes(30))
    // The single primary store. All writes go here.
    .WithEFCoreStore<TenantStoreDbContext, AppTenantInfo, Guid>();

var app = builder.Build();

await SampleHelper.SeedTenantsAsync(app);

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Error");

app.UseRouting();
// Resolves the tenant for each request. This is when the store caches and the store are asked, and their events fire.
app.UseMultiTenant<Guid>();

app.MapStaticAssets();
app.MapRazorPages()
    .WithStaticAssets();
app.MapTenantStoreApi();

app.Run();
