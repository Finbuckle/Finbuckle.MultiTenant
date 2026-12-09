// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using Finbuckle.MultiTenant.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Finbuckle.MultiTenant.EntityFrameworkCore.Extensions;

/// <summary>
/// <see cref="IServiceCollection"/> extension methods for Finbuckle.MultiTenant.EntityFrameworkCore.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers a pooled factory for a MultiTenant db context.
    /// </summary>
    /// <param name="services">The service collection to add registrations to.</param>
    /// <param name="optionsAction">An action to configure the <see cref="DbContextOptionsBuilder"/> for the pooled factory.</param>
    /// <param name="poolSize">The maximum number of <typeparamref name="T"/> instances retained by the pool. Defaults to 1024.</param>
    /// <typeparam name="T">
    /// The <see cref="DbContext"/> type to resolve from the pool. Must implement
    /// <see cref="IMultiTenantDbContext{TId}"/> so tenant context can be applied.
    /// </typeparam>
    /// <typeparam name="TId">The ID implementation type.</typeparam>
    /// <returns>The same <see cref="IServiceCollection"/> instance for chaining.</returns>
    public static IServiceCollection AddPooledMultiTenantDbContext<T, TId>(this IServiceCollection services,
        Action<DbContextOptionsBuilder> optionsAction,
        int poolSize = 1024)
        where T : DbContext, IMultiTenantDbContext<TId> where TId : IEquatable<TId>
    {
        services.AddPooledDbContextFactory<T>(optionsAction, poolSize);
        services.AddScoped<T>(sp =>
        {
            var pooledFactory = sp.GetRequiredService<IDbContextFactory<T>>();
            var context = pooledFactory.CreateDbContext();
            context.ChangeTracker.Clear();

            var tenantInfo = GetTenantInfoOrDefault(sp.GetRequiredService<ITenantContext<TId>>());
            context.TenantInfo = tenantInfo;
            context.EnforceMultiTenantOnTracking<T, TId>();

            return context;
        });

        return services;
    }

    /// <summary>
    /// Registers a MultiTenant db context as a scoped service.
    /// </summary>
    /// <typeparam name="T">
    /// The <see cref="DbContext"/> type to register. Must implement
    /// <see cref="IMultiTenantDbContext{TId}"/> so tenant context can be applied.
    /// </typeparam>
    /// <typeparam name="TId">The ID implementation type.</typeparam>
    /// <param name="services">The service collection to add registrations to.</param>
    /// <returns>The same <see cref="IServiceCollection"/> instance for chaining.</returns>
    public static IServiceCollection AddMultiTenantDbContext<T, TId>(this IServiceCollection services)
        where T : DbContext, IMultiTenantDbContext<TId> where TId : IEquatable<TId> => services.AddMultiTenantDbContext<T, TId>((_, _) => { });

    /// <summary>
    /// Registers a MultiTenant db context as a scoped service.
    /// </summary>
    /// <param name="services">The service collection to add registrations to.</param>
    /// <param name="optionsAction">An action to configure the <see cref="DbContextOptionsBuilder"/>.</param>
    /// <typeparam name="T">
    /// The <see cref="DbContext"/> type to register. Must implement
    /// <see cref="IMultiTenantDbContext{TId}"/> so tenant context can be applied.
    /// </typeparam>
    /// <typeparam name="TId">The ID implementation type.</typeparam>
    /// <returns>The same <see cref="IServiceCollection"/> instance for chaining.</returns>
    public static IServiceCollection AddMultiTenantDbContext<T, TId>(this IServiceCollection services,
        Action<DbContextOptionsBuilder> optionsAction)
        where T : DbContext, IMultiTenantDbContext<TId> where TId : IEquatable<TId> => services.AddMultiTenantDbContext<T, TId>((_, b) => optionsAction(b));

    /// <summary>
    /// Registers a MultiTenant db context as a scoped service.
    /// </summary>
    /// <param name="services">The service collection to add registrations to.</param>
    /// <param name="optionsAction">
    /// An action to configure the <see cref="DbContextOptionsBuilder"/> with access to the scoped
    /// <see cref="IServiceProvider"/>. It runs once per scope, so it can configure per-tenant settings such as the
    /// connection string from the current tenant.
    /// </param>
    /// <typeparam name="T">
    /// The <see cref="DbContext"/> type to register. Must implement
    /// <see cref="IMultiTenantDbContext{TId}"/> so tenant context can be applied.
    /// </typeparam>
    /// <typeparam name="TId">The ID implementation type.</typeparam>
    /// <returns>The same <see cref="IServiceCollection"/> instance for chaining.</returns>
    public static IServiceCollection AddMultiTenantDbContext<T, TId>(this IServiceCollection services,
        Action<IServiceProvider, DbContextOptionsBuilder> optionsAction)
        where T : DbContext, IMultiTenantDbContext<TId> where TId : IEquatable<TId>
    {
        // Scoped, so the options are built in each scope for its tenant rather than once and shared by every tenant.
        services.AddDbContextFactory<T>(optionsAction, ServiceLifetime.Scoped);
        services.AddScoped<T>(sp =>
        {
            var factory = sp.GetRequiredService<IDbContextFactory<T>>();
            var context = factory.CreateDbContext();
            var tenantInfo = GetTenantInfoOrDefault(sp.GetRequiredService<ITenantContext<TId>>());
            context.TenantInfo = tenantInfo;
            context.EnforceMultiTenantOnTracking<T,TId>();

            return context;
        });

        return services;
    }

    /// <summary>
    /// Gets the current tenant, or <c>null</c> if no tenant is resolved or no ambient tenant scope is active.
    /// </summary>
    /// <remarks>
    /// A context can be resolved outside an ambient tenant scope, for example at startup to run migrations, in a hosted
    /// service, or by design-time tools. That binds no tenant rather than throwing.
    /// </remarks>
    private static ITenantInfo<TId>? GetTenantInfoOrDefault<TId>(ITenantContext<TId> tenantContext)
        where TId : IEquatable<TId> =>
        tenantContext is ITenantScopeProvider { HasScope: false } ? null : tenantContext.TenantInfo;
}
