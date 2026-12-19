using System.ComponentModel.DataAnnotations;

namespace TenantStoreSample.Pages.Admin;

/// <summary>
/// Form fields for creating or editing a tenant.
/// </summary>
public class TenantInput
{
    // Lowercase keeps tenant URLs simple. A real app would also reject identifiers that clash with its own routes,
    // such as "admin".
    [Required]
    [RegularExpression("^[a-z0-9-]+$", ErrorMessage = "Use lowercase letters, digits and hyphens.")]
    public string Identifier { get; set; } = "";

    [Required]
    public string Name { get; set; } = "";
}
