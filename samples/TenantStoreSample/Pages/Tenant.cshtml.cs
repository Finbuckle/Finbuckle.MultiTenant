using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.AspNetCore.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace TenantStoreSample.Pages;

public class TenantModel(TenantManager<AppTenantInfo, Guid> tenantManager) : PageModel
{
    public AppTenantInfo? Tenant { get; private set; }

    public string? RequestedIdentifier { get; private set; }

    public IReadOnlyList<TraceStep> Trace { get; private set; } = [];

    public void OnGet(string __tenant__)
    {
        // UseMultiTenant has already resolved the tenant from the {__tenant__} route value.
        Tenant = HttpContext.GetTenantInfo<AppTenantInfo, Guid>();
        RequestedIdentifier = __tenant__;
        Trace = ResolutionTrace.Get(HttpContext);

        if (Tenant is null)
            Response.StatusCode = StatusCodes.Status404NotFound;
    }

    /// <summary>
    /// Removes the current tenant from one store cache, so the next request shows that cache missing and being
    /// filled again from a later cache or the primary store.
    /// </summary>
    public async Task<IActionResult> OnPostClearCacheAsync(string cache)
    {
        var tenant = HttpContext.GetTenantInfo<AppTenantInfo, Guid>();
        // Matching by type name works here because each kind of cache is registered only once.
        var storeCache = tenantManager.Caches.FirstOrDefault(c => ResolutionTrace.SourceName(c) == cache);
        if (tenant is null || storeCache is null)
            return NotFound();

        // This is for demonstration only. App code should treat store caches as read-only: TenantManager fills them
        // on reads and clears them after writes. A cache holds each tenant twice, by Id and by identifier, so remove
        // both entries.
        await storeCache.RemoveAsync(tenant.Id, HttpContext.RequestAborted);
        await storeCache.RemoveByIdentifierAsync(tenant.Identifier, HttpContext.RequestAborted);

        TempData["Message"] = $"Cleared <code>{tenant.Identifier}</code> from <code>{cache}</code>. The trace " +
                              "below is from the reload.";

        // Reload with a GET so the trace shows a fresh resolution.
        return RedirectToPage();
    }
}
