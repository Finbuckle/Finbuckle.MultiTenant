using Finbuckle.MultiTenant.Abstractions;

namespace TenantStoreSample;

/// <summary>
/// An immutable tenant. To change a tenant, create a new instance (for example with <c>with</c>) and pass it to
/// <c>TenantManager.UpdateAsync</c>. The library never mutates a tenant instance.
/// </summary>
public record AppTenantInfo(Guid Id, string Identifier, string Name) : ITenantInfo<Guid>;
