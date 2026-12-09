// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using Finbuckle.MultiTenant.Abstractions;

namespace Finbuckle.MultiTenant.Extensions;

/// <summary>
/// Scope-aware reads of the current tenant for library code that can run outside an ambient tenant scope.
/// </summary>
/// <remarks>
/// Reading <see cref="ITenantContext{TId}.TenantInfo"/> directly throws when the context is an
/// <see cref="ITenantScopeProvider"/> with no active scope. Options and other services can be created outside a scope,
/// for example by a singleton built at startup, and treat that as no tenant rather than an error.
/// </remarks>
internal static class TenantContextExtensions
{
    /// <summary>
    /// Gets the current tenant, or <c>null</c> if no tenant is resolved or no ambient tenant scope is active.
    /// </summary>
    internal static ITenantInfo<TId>? GetTenantInfoOrDefault<TId>(this ITenantContext<TId> tenantContext)
        where TId : IEquatable<TId> =>
        tenantContext is ITenantScopeProvider { HasScope: false } ? null : tenantContext.TenantInfo;

    /// <summary>
    /// Gets the current tenant, or <c>null</c> if no tenant is resolved or no ambient tenant scope is active.
    /// </summary>
    internal static TTenantInfo? GetTenantInfoOrDefault<TTenantInfo, TId>(
        this ITenantContext<TTenantInfo, TId> tenantContext)
        where TTenantInfo : ITenantInfo<TId>
        where TId : IEquatable<TId> =>
        tenantContext is ITenantScopeProvider { HasScope: false } ? default : tenantContext.TenantInfo;
}
