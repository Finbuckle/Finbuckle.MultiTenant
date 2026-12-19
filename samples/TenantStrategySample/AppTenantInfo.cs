using Finbuckle.MultiTenant.Abstractions;

namespace TenantStrategySample;

/// <summary>
/// An immutable tenant. See TenantStoreSample for more about tenants and stores.
/// </summary>
public record AppTenantInfo(string Id, string Identifier, string Name) : ITenantInfo<string>;
