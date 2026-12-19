using Finbuckle.MultiTenant;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace TenantStoreSample.Pages.Admin;

public class CreateModel(TenantManager<AppTenantInfo, Guid> tenantManager) : PageModel
{
    [BindProperty]
    public TenantInput Input { get; set; } = new();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        // Writes go only to the primary store. TenantManager then removes any cache entries for the new tenant.
        var tenant = new AppTenantInfo(Guid.NewGuid(), Input.Identifier, Input.Name);
        if (!await tenantManager.AddAsync(tenant, HttpContext.RequestAborted))
        {
            ModelState.AddModelError("", "A tenant with this identifier already exists.");
            return Page();
        }

        TempData["Message"] = $"Added <a href=\"/{tenant.Identifier}\">/{tenant.Identifier}</a>.";
        return Redirect("/admin");
    }
}
