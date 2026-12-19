using Finbuckle.MultiTenant.AspNetCore.Extensions;

namespace TenantStoreSample;

/// <summary>
/// A JSON endpoint showing the current tenant and how it was resolved. See TenantStoreSample.http.
/// </summary>
public static class TenantStoreApi
{
    public static void MapTenantStoreApi(this IEndpointRouteBuilder app)
    {
        app.MapGet("/{__tenant__}/api/whoami", (HttpContext http) =>
        {
            var tenant = http.GetTenantInfo<AppTenantInfo, Guid>();
            var body = new { tenant, trace = ResolutionTrace.Get(http) };
            return tenant is null ? Results.NotFound(body) : Results.Ok(body);
        });
    }
}
