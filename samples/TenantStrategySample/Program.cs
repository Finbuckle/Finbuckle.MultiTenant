using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.AspNetCore.Extensions;
using Finbuckle.MultiTenant.Extensions;
using TenantStrategySample;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();

builder.Services.AddMultiTenant<AppTenantInfo, string>(options =>
    {
        // These first path segments are the app's own routes, not tenants. Without this, the base path strategy
        // would read "api" from /api/whoami and ask the store for a tenant called "api".
        options.IgnoredIdentifiers.Add("api");
        options.IgnoredIdentifiers.Add("route");

        // StrategyTrace hooks into the strategy and store events to record what each strategy found.
        StrategyTrace.Configure(options.Events);
    })
    // Strategies run in the order they're registered. A strategy that finds no identifier is skipped. A strategy
    // that finds an identifier no tenant has is also skipped, and the next strategy runs. Resolution stops at the
    // first identifier that matches a tenant.

    // 1. A request header, for example one set by an API gateway. Browsers can't add it to a link, so the home page
    //    sends it with fetch.
    .WithHeaderStrategy("X-Tenant")
    // 2. The subdomain, for example acme.localhost. Browsers send *.localhost to this machine, so no hosts file
    //    changes are needed. In production the template would be something like "__tenant__.example.com".
    .WithHostStrategy("__tenant__.localhost")
    // 3. The {__tenant__} route value, for example /route/acme. Only endpoints whose route has {__tenant__} provide it.
    .WithRouteStrategy()
    // 4. The first path segment, for example /acme. Rebasing moves the segment into PathBase so the app's routes
    //    don't need it. This sample's page route already includes the segment, so rebasing is turned off.
    .WithBasePathStrategy(options => options.RebaseAspNetCorePathBase = false)
    // 5. A custom strategy class: the "tenant" query string value, for example /?tenant=acme.
    .WithStrategy<QueryStringStrategy>(ServiceLifetime.Singleton, "tenant")
    // 6. A delegate strategy: the "tenant" cookie. Handy for a little custom logic without writing a class.
    .WithDelegateStrategy(context => Task.FromResult((context as HttpContext)?.Request.Cookies["tenant"]))
    // 7. A fallback tenant when nothing else matches. StaticStrategy has a priority of -1000, so it always runs last
    //    wherever it's registered. Remove it and an unmatched request has no tenant (null) instead.
    .WithStaticStrategy("public")
    // An in-memory store keeps the focus on strategies. TenantStoreSample covers stores and caches.
    .WithInMemoryStore();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var tenantManager = scope.ServiceProvider.GetRequiredService<TenantManager<AppTenantInfo, string>>();
    await tenantManager.AddAsync(new AppTenantInfo("acme-id", "acme", "Acme Inc."));
    await tenantManager.AddAsync(new AppTenantInfo("globex-id", "globex", "Globex Corporation"));
    await tenantManager.AddAsync(new AppTenantInfo("initech-id", "initech", "Initech LLC"));
    await tenantManager.AddAsync(new AppTenantInfo("public-id", "public", "Public site"));
}

// The route strategy reads route values, so routing must run before the tenant is resolved.
app.UseRouting();
app.UseMultiTenant<string>();

app.MapStaticAssets();
app.MapRazorPages()
    .WithStaticAssets();

// The current tenant and the strategy trace as JSON. The home page calls this with the X-Tenant header.
app.MapGet("/api/whoami", (HttpContext http, ITenantResolver<AppTenantInfo, string> resolver) => new
{
    tenant = http.GetTenantInfo<AppTenantInfo, string>(),
    strategies = StrategyTrace.Describe(http, resolver)
});

app.Run();
