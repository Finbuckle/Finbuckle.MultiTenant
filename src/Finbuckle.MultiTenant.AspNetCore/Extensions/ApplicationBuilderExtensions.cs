// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using Finbuckle.MultiTenant.Abstractions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Finbuckle.MultiTenant.AspNetCore.Extensions;

/// <summary>
/// Extension methods for using Finbuckle.MultiTenant.AspNetCore.
/// </summary>
public static class FinbuckleMultiTenantApplicationBuilderExtensions
{
    /// <summary>
    /// Use Finbuckle.MultiTenant middleware in processing the request.
    /// </summary>
    /// <param name="builder">The <see cref="IApplicationBuilder"/> instance the extension method applies to.</param>
    /// <returns>The same <see cref="IApplicationBuilder"/> passed into the method.</returns>
    /// <exception cref="MultiTenantException">
    /// Thrown when no MultiTenant services are registered for <typeparamref name="TId"/>, when no tenant store is
    /// registered, when no per-request ambient tenant scope is configured with <c>AddHttpAmbientTenantScope</c>, or
    /// when <see cref="ITenantScopeProvider"/> is not registered as a singleton.
    /// </exception>
    public static IApplicationBuilder UseMultiTenant<TId>(this IApplicationBuilder builder) where TId : IEquatable<TId>
    {
        ArgumentNullException.ThrowIfNull(builder);

        EnsureMultiTenantServices<TId>(builder.ApplicationServices);

        if (builder.ApplicationServices.GetService<HttpAmbientTenantScopeMarker>() is null)
            throw new MultiTenantException(HttpAmbientTenantScopeMarker.NotConfiguredMessage);

        EnsureSingletonTenantScopeProvider(builder.ApplicationServices);

        return builder.UseMiddleware<MultiTenantMiddleware<TId>>();
    }

    // Without these checks a missing registration surfaces on the first request as a generic dependency injection
    // error, such as "Unable to resolve service for type ITenantContext`1", that does not say what to fix.
    private static void EnsureMultiTenantServices<TId>(IServiceProvider services) where TId : IEquatable<TId>
    {
        if (services.GetService<IServiceProviderIsService>() is not { } isService)
            return;

        if (!isService.IsService(typeof(ITenantContext<TId>)))
            throw new MultiTenantException(
                $"No MultiTenant services are registered for tenant ID type '{typeof(TId).Name}'. Call " +
                $"AddMultiTenant<TTenantInfo, {typeof(TId).Name}>() when registering services, and make sure the " +
                "TId in UseMultiTenant<TId>() matches the one passed to AddMultiTenant<TTenantInfo, TId>().");

        // The registered tenant context is typed by TTenantInfo, which UseMultiTenant<TId> does not know.
        var tenantInfoType = services.GetService<ITenantContext<TId>>()?.GetType().GetInterfaces()
            .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ITenantContext<,>))
            ?.GetGenericArguments()[0];

        if (tenantInfoType is not null &&
            !isService.IsService(typeof(IMultiTenantStore<,>).MakeGenericType(tenantInfoType, typeof(TId))))
            throw new MultiTenantException(
                $"No tenant store is registered for '{tenantInfoType.Name}' with tenant ID type " +
                $"'{typeof(TId).Name}'. Add a store after AddMultiTenant<{tenantInfoType.Name}, " +
                $"{typeof(TId).Name}>(), such as WithConfigurationStore(), WithInMemoryStore(), or WithEFCoreStore().");
    }

    // TenantScopeStartupFilter is a singleton, so it gets ITenantScopeProvider from the root provider, while the
    // middleware gets it from the request's services. Both must be the same instance. Resolve it from two scopes, and
    // twice from one, to catch scoped and transient registrations without resolving from the root, which would fail
    // scope validation for a scoped registration before this clearer error could be thrown.
    private static void EnsureSingletonTenantScopeProvider(IServiceProvider services)
    {
        using var firstScope = services.CreateScope();
        using var secondScope = services.CreateScope();
        var first = firstScope.ServiceProvider.GetRequiredService<ITenantScopeProvider>();

        if (!ReferenceEquals(first, firstScope.ServiceProvider.GetRequiredService<ITenantScopeProvider>()) ||
            !ReferenceEquals(first, secondScope.ServiceProvider.GetRequiredService<ITenantScopeProvider>()))
            throw new MultiTenantException(HttpAmbientTenantScopeMarker.NotSingletonMessage);
    }
}
