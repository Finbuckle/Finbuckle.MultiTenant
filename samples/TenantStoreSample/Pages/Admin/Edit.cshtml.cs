using Finbuckle.MultiTenant;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace TenantStoreSample.Pages.Admin;

public class EditModel(TenantManager<AppTenantInfo, Guid> tenantManager) : PageModel
{
    [BindProperty]
    public TenantInput Input { get; set; } = new();

    [BindProperty]
    public string OriginalIdentifier { get; set; } = "";

    public async Task<IActionResult> OnGetAsync(Guid id)
    {
        // GetAsync reads through the store caches like tenant resolution does, so opening this page caches the
        // tenant. The cache inspector will show it as cached even if its tenant page was never opened.
        if (await tenantManager.GetAsync(id, HttpContext.RequestAborted) is not { } tenant)
            return NotFound();

        OriginalIdentifier = tenant.Identifier;
        Input = new TenantInput { Identifier = tenant.Identifier, Name = tenant.Name };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(Guid id)
    {
        if (!ModelState.IsValid)
            return Page();

        if (await tenantManager.GetAsync(id, HttpContext.RequestAborted) is not { } existing)
            return NotFound();

        // Tenants are immutable: create a new instance with the same Id rather than changing the existing one.
        // UpdateAsync finds the tenant by Id, writes to the primary store, then removes the cache entries for both
        // the old and the new identifier.
        var updated = existing with { Identifier = Input.Identifier, Name = Input.Name };

        // The store's unique index on Identifier rejects an identifier that another tenant already uses, and
        // UpdateAsync returns false. The exception is logged by EF Core and by Finbuckle.
        if (!await tenantManager.UpdateAsync(updated, HttpContext.RequestAborted))
        {
            ModelState.AddModelError("", "The tenant could not be updated. Is the identifier already in use?");
            return Page();
        }

        TempData["Message"] = existing.Identifier == updated.Identifier
            ? $"Saved <a href=\"/{updated.Identifier}\">/{updated.Identifier}</a>."
            : $"Renamed. <a href=\"/{updated.Identifier}\">/{updated.Identifier}</a> now finds the tenant and " +
              $"<a href=\"/{existing.Identifier}\">/{existing.Identifier}</a> doesn't, even if it was cached.";
        return Redirect("/admin");
    }
}
