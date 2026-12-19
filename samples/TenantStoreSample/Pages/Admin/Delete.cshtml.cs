using Finbuckle.MultiTenant;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace TenantStoreSample.Pages.Admin;

public class DeleteModel(TenantManager<AppTenantInfo, Guid> tenantManager) : PageModel
{
    public AppTenantInfo Tenant { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        // GetAsync reads through the store caches, so opening this page caches the tenant. Removing it clears them.
        if (await tenantManager.GetAsync(id, HttpContext.RequestAborted) is not { } tenant)
            return NotFound();

        Tenant = tenant;
        return Page();
    }

    // Removes the tenant from the primary store by Id, then removes its entries from every store cache.
    public async Task<IActionResult> OnPostByIdAsync(Guid id)
    {
        var removed = await tenantManager.RemoveAsync(id, HttpContext.RequestAborted);
        return Done(removed, $"RemoveAsync({id})");
    }

    // The same result by identifier. The page only posts the Id, so look up the identifier first: this handler
    // exists to show RemoveByIdentifierAsync, which is handy when an app only has the identifier, such as from a URL.
    public async Task<IActionResult> OnPostByIdentifierAsync(Guid id)
    {
        if (await tenantManager.GetAsync(id, HttpContext.RequestAborted) is not { } tenant)
            return NotFound();

        var removed = await tenantManager.RemoveByIdentifierAsync(tenant.Identifier, HttpContext.RequestAborted);
        return Done(removed, $"RemoveByIdentifierAsync(\"{tenant.Identifier}\")");
    }

    private IActionResult Done(bool removed, string call)
    {
        TempData["Message"] = removed ? $"Removed the tenant with <code>{call}</code>." : $"<code>{call}</code> found no tenant.";
        return Redirect("/admin");
    }
}
