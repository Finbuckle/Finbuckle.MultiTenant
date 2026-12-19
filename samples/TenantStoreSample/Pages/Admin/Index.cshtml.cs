using Finbuckle.MultiTenant;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace TenantStoreSample.Pages.Admin;

public class AdminIndexModel(TenantManager<AppTenantInfo, Guid> tenantManager) : PageModel
{
    public IReadOnlyList<AppTenantInfo> Tenants { get; private set; } = [];

    [BindProperty(SupportsGet = true)]
    public string? Inspect { get; set; }

    public IReadOnlyList<TraceStep>? Inspection { get; private set; }

    public async Task OnGetAsync()
    {
        var cancellationToken = HttpContext.RequestAborted;

        // GetAllAsync always queries the primary store and never reads or fills the store caches. There is also a
        // paged GetAllAsync(take, skip) for stores with many tenants.
        Tenants = (await tenantManager.GetAllAsync(cancellationToken)).OrderBy(t => t.Identifier).ToList();

        if (string.IsNullOrWhiteSpace(Inspect))
            return;

        // For demonstration only: look in each store cache directly, without going through TenantManager, so
        // nothing is filled. App code should leave the caches to TenantManager.
        var inspection = new List<TraceStep>();
        foreach (var cache in tenantManager.Caches)
        {
            var cached = await cache.GetByIdentifierAsync(Inspect, cancellationToken);
            inspection.Add(new TraceStep(ResolutionTrace.SourceName(cache), true, Inspect, cached is not null));
        }

        Inspection = inspection;
    }
}
