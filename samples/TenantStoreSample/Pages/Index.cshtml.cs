using Finbuckle.MultiTenant;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace TenantStoreSample.Pages;

public class IndexModel(TenantManager<AppTenantInfo, Guid> tenantManager) : PageModel
{
    public IEnumerable<AppTenantInfo> Tenants { get; private set; } = [];

    public async Task OnGetAsync()
    {
        // GetAllAsync always queries the primary store and never fills the store caches.
        Tenants = (await tenantManager.GetAllAsync(HttpContext.RequestAborted)).OrderBy(t => t.Name);
    }
}
