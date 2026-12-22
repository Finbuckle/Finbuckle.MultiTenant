// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using System.Text.Json;
using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.StoreCaches;
using Finbuckle.MultiTenant.Stores;
using Finbuckle.MultiTenant.Strategies;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Finbuckle.MultiTenant.Extensions;

/// <summary>
/// Provides builder methods for Finbuckle.MultiTenant services and configuration.
/// </summary>
public static class MultiTenantBuilderExtensions
{
    /// <summary>
    /// Adds a <see cref="DistributedCacheStoreCache{TTenantInfo, TId}"/> to the application.
    /// </summary>
    /// <typeparam name="TTenantInfo">The <see cref="ITenantInfo{TId}"/> implementation type.</typeparam>
    /// <typeparam name="TId">The ID implementation type.</typeparam>
    /// <param name="builder">The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> instance.</param>
    /// <returns>The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> so that additional calls can be chained.</returns>
    public static MultiTenantBuilder<TTenantInfo, TId> WithDistributedCacheStoreCache<TTenantInfo, TId>(
        this MultiTenantBuilder<TTenantInfo, TId> builder)
        where TTenantInfo : ITenantInfo<TId> where TId : IEquatable<TId> => builder.WithDistributedCacheStoreCache(_ => { });

    /// <summary>
    /// Adds a <see cref="DistributedCacheStoreCache{TTenantInfo, TId}"/> to the application.
    /// </summary>
    /// <typeparam name="TTenantInfo">The <see cref="ITenantInfo{TId}"/> implementation type.</typeparam>
    /// <typeparam name="TId">The ID implementation type.</typeparam>
    /// <param name="builder">The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> instance.</param>
    /// <param name="configureOptions">An action for configuring cache entry options.</param>
    /// <returns>The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> so that additional calls can be chained.</returns>
    public static MultiTenantBuilder<TTenantInfo, TId> WithDistributedCacheStoreCache<TTenantInfo, TId>(
        this MultiTenantBuilder<TTenantInfo, TId> builder,
        Action<DistributedCacheEntryOptions> configureOptions)
        where TTenantInfo : ITenantInfo<TId> where TId : IEquatable<TId>
    {
        ArgumentNullException.ThrowIfNull(configureOptions);

        var options = new DistributedCacheEntryOptions();
        configureOptions(options);

        return builder.WithStoreCache<DistributedCacheStoreCache<TTenantInfo, TId>>(ServiceLifetime.Transient,
            Constants.TenantToken, options);
    }

    /// <summary>
    /// Adds a <see cref="MemoryCacheStoreCache{TTenantInfo, TId}"/> to the application.
    /// </summary>
    /// <typeparam name="TTenantInfo">The <see cref="ITenantInfo{TId}"/> implementation type.</typeparam>
    /// <typeparam name="TId">The ID implementation type.</typeparam>
    /// <param name="builder">The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> instance.</param>
    /// <returns>The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> so that additional calls can be chained.</returns>
    public static MultiTenantBuilder<TTenantInfo, TId> WithMemoryCacheStoreCache<TTenantInfo, TId>(
        this MultiTenantBuilder<TTenantInfo, TId> builder)
        where TTenantInfo : ITenantInfo<TId> where TId : IEquatable<TId> => builder.WithMemoryCacheStoreCache(_ => { });

    /// <summary>
    /// Adds a <see cref="MemoryCacheStoreCache{TTenantInfo, TId}"/> to the application.
    /// </summary>
    /// <typeparam name="TTenantInfo">The <see cref="ITenantInfo{TId}"/> implementation type.</typeparam>
    /// <typeparam name="TId">The ID implementation type.</typeparam>
    /// <param name="builder">The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> instance.</param>
    /// <param name="configureOptions">An action for configuring cache entry options.</param>
    /// <returns>The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> so that additional calls can be chained.</returns>
    public static MultiTenantBuilder<TTenantInfo, TId> WithMemoryCacheStoreCache<TTenantInfo, TId>(
        this MultiTenantBuilder<TTenantInfo, TId> builder,
        Action<MemoryCacheEntryOptions> configureOptions)
        where TTenantInfo : ITenantInfo<TId>where TId : IEquatable<TId>
    {
        ArgumentNullException.ThrowIfNull(configureOptions);

        var options = new MemoryCacheEntryOptions();
        configureOptions(options);

        builder.Services.AddMemoryCache();

        return builder.WithStoreCache<MemoryCacheStoreCache<TTenantInfo, TId>>(ServiceLifetime.Singleton,
            Constants.TenantToken, options);
    }

    /// <summary>
    /// Adds a <see cref="HttpRemoteStore{TTenantInfo, TId}"/> to the application.
    /// </summary>
    /// <typeparam name="TTenantInfo">The <see cref="ITenantInfo{TId}"/> implementation type.</typeparam>
    /// <typeparam name="TId">The ID implementation type.</typeparam>
    /// <param name="builder">The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> instance.</param>
    /// <param name="endpointTemplate">The endpoint URI template.</param>
    /// <returns>The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> so that additional calls can be chained.</returns>
    public static MultiTenantBuilder<TTenantInfo, TId> WithHttpRemoteStore<TTenantInfo, TId>(
        this MultiTenantBuilder<TTenantInfo, TId> builder, string endpointTemplate)
        where TTenantInfo : ITenantInfo<TId>where TId : IEquatable<TId>
        => builder.WithHttpRemoteStore(endpointTemplate, null);

    /// <summary>
    /// Adds a <see cref="HttpRemoteStore{TTenantInfo, TId}"/> to the application.
    /// </summary>
    /// <typeparam name="TTenantInfo">The <see cref="ITenantInfo{TId}"/> implementation type.</typeparam>
    /// <typeparam name="TId">The ID implementation type.</typeparam>
    /// <param name="builder">The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> instance.</param>
    /// <param name="endpointTemplate">The endpoint URI template.</param>
    /// <param name="clientConfig">An action to configure the underlying <see cref="HttpClient"/>.</param>
    /// <returns>The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> so that additional calls can be chained.</returns>
    public static MultiTenantBuilder<TTenantInfo, TId> WithHttpRemoteStore<TTenantInfo, TId>(
        this MultiTenantBuilder<TTenantInfo, TId> builder,
        string endpointTemplate,
        Action<IHttpClientBuilder>? clientConfig) where TTenantInfo : ITenantInfo<TId>where TId : IEquatable<TId>
    {
        var httpClientBuilder = builder.Services.AddHttpClient(typeof(HttpRemoteStoreClient<TTenantInfo, TId>).FullName!);
        clientConfig?.Invoke(httpClientBuilder);

        builder.Services.TryAddSingleton<HttpRemoteStoreClient<TTenantInfo, TId>>();

        return builder.WithStore<HttpRemoteStore<TTenantInfo, TId>>(ServiceLifetime.Singleton, endpointTemplate);
    }

    /// <summary>
    /// Adds a <see cref="HttpStore{TTenantInfo, TId}"/> to the application.
    /// </summary>
    /// <typeparam name="TTenantInfo">The <see cref="ITenantInfo{TId}"/> implementation type.</typeparam>
    /// <typeparam name="TId">The ID implementation type.</typeparam>
    /// <param name="builder">The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> instance.</param>
    /// <param name="endpointTemplate">The endpoint URI template.</param>
    /// <param name="clientConfig">An action to configure the underlying <see cref="HttpClient"/>.</param>
    /// <param name="serializerOptions">The JSON serializer options, or null to use the
    /// <see cref="JsonSerializerDefaults.Web"/> defaults.</param>
    /// <returns>The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> so that additional calls can be chained.</returns>
    public static MultiTenantBuilder<TTenantInfo, TId> WithHttpStore<TTenantInfo, TId>(
        this MultiTenantBuilder<TTenantInfo, TId> builder,
        string endpointTemplate,
        Action<IHttpClientBuilder>? clientConfig = null,
        JsonSerializerOptions? serializerOptions = null)
        where TTenantInfo : ITenantInfo<TId> where TId : IEquatable<TId>
    {
        var httpClientBuilder = builder.Services.AddHttpClient(HttpStore<TTenantInfo, TId>.HttpClientName);
        clientConfig?.Invoke(httpClientBuilder);

        return builder.WithStore(ServiceLifetime.Singleton, sp => new HttpStore<TTenantInfo, TId>(
            sp.GetRequiredService<IHttpClientFactory>(), endpointTemplate, serializerOptions));
    }

    /// <summary>
    /// Adds a <see cref="ConfigurationStore{TTenantInfo, TId}"/> to the application. Uses the default <see cref="IConfiguration"/> and section "Finbuckle:MultiTenant:Stores:ConfigurationStore".
    /// </summary>
    /// <typeparam name="TTenantInfo">The <see cref="ITenantInfo{TId}"/> implementation type.</typeparam>
    /// <typeparam name="TId">The ID implementation type.</typeparam>
    /// <param name="builder">The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> instance.</param>
    /// <returns>The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> so that additional calls can be chained.</returns>
    public static MultiTenantBuilder<TTenantInfo, TId> WithConfigurationStore<TTenantInfo, TId>(
        this MultiTenantBuilder<TTenantInfo, TId> builder)
        where TTenantInfo : ITenantInfo<TId>where TId : IEquatable<TId>
        => builder.WithStore<ConfigurationStore<TTenantInfo, TId>>(ServiceLifetime.Singleton);

    /// <summary>
    /// Adds a <see cref="ConfigurationStore{TTenantInfo, TId}"/> to the application.
    /// </summary>
    /// <typeparam name="TTenantInfo">The <see cref="ITenantInfo{TId}"/> implementation type.</typeparam>
    /// <typeparam name="TId">The ID implementation type.</typeparam>
    /// <param name="builder">The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> instance.</param>
    /// <param name="configuration">The <see cref="IConfiguration"/> to load the section from.</param>
    /// <param name="sectionName">The configuration section to load.</param>
    /// <returns>The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> so that additional calls can be chained.</returns>
    public static MultiTenantBuilder<TTenantInfo, TId> WithConfigurationStore<TTenantInfo, TId>(
        this MultiTenantBuilder<TTenantInfo, TId> builder,
        IConfiguration configuration,
        string sectionName)
        where TTenantInfo : ITenantInfo<TId> where TId : IEquatable<TId>
        => builder.WithStore<ConfigurationStore<TTenantInfo, TId>>(ServiceLifetime.Singleton, configuration, sectionName);

    /// <summary>
    /// Adds a <see cref="ConfigurationStore{TTenantInfo, TId}"/> with a custom tenant info factory to the application.
    /// </summary>
    /// <typeparam name="TTenantInfo">The <see cref="ITenantInfo{TId}"/> implementation type.</typeparam>
    /// <typeparam name="TId">The ID implementation type.</typeparam>
    /// <param name="builder">The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> instance.</param>
    /// <param name="configuration">The <see cref="IConfiguration"/> to load the section from.</param>
    /// <param name="sectionName">The configuration section to load.</param>
    /// <param name="tenantInfoFactory">
    /// Creates a <typeparamref name="TTenantInfo"/> from a single tenant's configuration (its own keys overlaid on the
    /// <c>Defaults</c> section). Use when the standard configuration binder cannot construct <typeparamref name="TTenantInfo"/>.
    /// The singleton store retains this delegate and invokes it for each tenant during initialization and configuration
    /// reloads. The factory must support concurrent calls and should not capture scoped services or unsynchronized
    /// mutable state. Read values during the call and return a fully constructed tenant with stable identity values.
    /// The supplied configuration is disposed after the factory returns and must not be retained for ongoing use.
    /// </param>
    /// <returns>The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> so that additional calls can be chained.</returns>
    public static MultiTenantBuilder<TTenantInfo, TId> WithConfigurationStore<TTenantInfo, TId>(
        this MultiTenantBuilder<TTenantInfo, TId> builder,
        IConfiguration configuration,
        string sectionName,
        Func<IConfiguration, TTenantInfo> tenantInfoFactory)
        where TTenantInfo : ITenantInfo<TId> where TId : IEquatable<TId>
        => builder.WithStore<ConfigurationStore<TTenantInfo, TId>>(ServiceLifetime.Singleton, configuration, sectionName, tenantInfoFactory);

    /// <summary>
    /// Adds an empty <see cref="InMemoryStore{TTenantInfo, TId}"/> to the application.
    /// </summary>
    /// <typeparam name="TTenantInfo">The <see cref="ITenantInfo{TId}"/> implementation type.</typeparam>
    /// <typeparam name="TId">The ID implementation type.</typeparam>
    /// <param name="builder">The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> instance.</param>
    /// <returns>The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> so that additional calls can be chained.</returns>
    public static MultiTenantBuilder<TTenantInfo, TId> WithInMemoryStore<TTenantInfo, TId>(
        this MultiTenantBuilder<TTenantInfo, TId> builder)
        where TTenantInfo : ITenantInfo<TId>where TId : IEquatable<TId>
        => builder.WithStore<InMemoryStore<TTenantInfo, TId>>(ServiceLifetime.Singleton);

    /// <summary>
    /// Adds an <see cref="EchoStore{TTenantInfo, TId}"/> to the application.
    /// </summary>
    /// <typeparam name="TTenantInfo">The <see cref="ITenantInfo{TId}"/> implementation type.</typeparam>
    /// <typeparam name="TId">The ID implementation type.</typeparam>
    /// <param name="builder">The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> instance.</param>
    /// <param name="idFromIdentifier">Converts a tenant identifier to a tenant id. For a string id this is <c>identifier => identifier</c>.</param>
    /// <returns>The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> so that additional calls can be chained.</returns>
    public static MultiTenantBuilder<TTenantInfo, TId> WithEchoStore<TTenantInfo, TId>(
        this MultiTenantBuilder<TTenantInfo, TId> builder,
        Func<string, TId> idFromIdentifier)
        where TTenantInfo : ITenantInfo<TId>where TId : IEquatable<TId>
        => builder.WithStore<EchoStore<TTenantInfo, TId>>(ServiceLifetime.Singleton, idFromIdentifier);

    /// <summary>
    /// Adds an <see cref="EchoStore{TTenantInfo, TId}"/> with a custom tenant info factory to the application.
    /// </summary>
    /// <typeparam name="TTenantInfo">The <see cref="ITenantInfo{TId}"/> implementation type.</typeparam>
    /// <typeparam name="TId">The ID implementation type.</typeparam>
    /// <param name="builder">The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> instance.</param>
    /// <param name="idFromIdentifier">Converts a tenant identifier to a tenant id. For a string id this is <c>identifier => identifier</c>.</param>
    /// <param name="tenantInfoFactory">
    /// Creates the <typeparamref name="TTenantInfo"/> instance from a tenant id and identifier. Use when
    /// <typeparamref name="TTenantInfo"/> has no settable <c>Id</c>/<c>Identifier</c> properties.
    /// The singleton store retains this delegate and invokes it for each lookup. The factory must support concurrent
    /// calls. Avoid capturing scoped services, such as a <c>DbContext</c>, or unsynchronized mutable state. Return a fully
    /// constructed tenant whose <c>Id</c> and <c>Identifier</c> match the supplied values and remain stable.
    /// </param>
    /// <returns>The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> so that additional calls can be chained.</returns>
    public static MultiTenantBuilder<TTenantInfo, TId> WithEchoStore<TTenantInfo, TId>(
        this MultiTenantBuilder<TTenantInfo, TId> builder,
        Func<string, TId> idFromIdentifier,
        Func<TId, string, TTenantInfo> tenantInfoFactory)
        where TTenantInfo : ITenantInfo<TId> where TId : IEquatable<TId>
        => builder.WithStore<EchoStore<TTenantInfo, TId>>(ServiceLifetime.Singleton, idFromIdentifier, tenantInfoFactory);

    /// <summary>
    /// Adds and configures a <see cref="StaticStrategy"/> to the application.
    /// </summary>
    /// <typeparam name="TTenantInfo">The <see cref="ITenantInfo{TId}"/> implementation type.</typeparam>
    /// <typeparam name="TId">The ID implementation type.</typeparam>
    /// <param name="builder">The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> instance.</param>
    /// <param name="identifier">The tenant identifier to use for all tenant resolution.</param>
    /// <returns>The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> so that additional calls can be chained.</returns>
    public static MultiTenantBuilder<TTenantInfo, TId> WithStaticStrategy<TTenantInfo, TId>(
        this MultiTenantBuilder<TTenantInfo, TId> builder,
        string identifier)
        where TTenantInfo : ITenantInfo<TId>where TId : IEquatable<TId>
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            throw new ArgumentNullException(nameof(identifier), "Invalid value for \"identifier\"");
        }

        return builder.WithStrategy<StaticStrategy>(ServiceLifetime.Singleton, identifier);
    }

    /// <summary>
    /// Adds and configures a <see cref="DelegateStrategy"/> to the application.
    /// </summary>
    /// <typeparam name="TTenantInfo">The <see cref="ITenantInfo{TId}"/> implementation type.</typeparam>
    /// <typeparam name="TId">The ID implementation type.</typeparam>
    /// <param name="builder">The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> instance.</param>
    /// <param name="doStrategy">The delegate implementing the strategy.</param>
    /// <returns>The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> so that additional calls can be chained.</returns>
    public static MultiTenantBuilder<TTenantInfo, TId> WithDelegateStrategy<TTenantInfo, TId>(
        this MultiTenantBuilder<TTenantInfo, TId> builder,
        Func<object, Task<string?>> doStrategy)
        where TTenantInfo : ITenantInfo<TId>where TId : IEquatable<TId>
    {
        ArgumentNullException.ThrowIfNull(doStrategy);

        return builder.WithStrategy<DelegateStrategy>(ServiceLifetime.Singleton, doStrategy);
    }

    /// <summary>
    /// Adds and configures a typed <see cref="DelegateStrategy"/> to the application.
    /// </summary>
    /// <typeparam name="TContext">The strategy context type.</typeparam>
    /// <typeparam name="TTenantInfo">The <see cref="ITenantInfo{TId}"/> implementation type.</typeparam>
    /// <typeparam name="TId">The ID implementation type.</typeparam>
    /// <param name="builder">The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> instance.</param>
    /// <param name="doStrategy">The delegate implementing the strategy.</param>
    /// <remarks>
    /// The delegate will be invoked when the runtime <c>context</c> instance is assignable to <typeparamref name="TContext"/>,
    /// i.e., when it is of type <typeparamref name="TContext"/> or a derived type. If the runtime type is not assignable to
    /// <typeparamref name="TContext"/>, this strategy returns <c>null</c> and resolution falls through to the next strategy.
    /// </remarks>
    /// <returns>The <see cref="MultiTenantBuilder{TTenantInfo, TId}"/> so that additional calls can be chained.</returns>
    public static MultiTenantBuilder<TTenantInfo, TId> WithDelegateStrategy<TContext, TTenantInfo, TId>(
        this MultiTenantBuilder<TTenantInfo, TId> builder,
        Func<TContext, Task<string?>> doStrategy)
        where TTenantInfo : ITenantInfo<TId>where TId : IEquatable<TId>
    {
        ArgumentNullException.ThrowIfNull(doStrategy);

        Task<string?> WrapStrategy(object context)
        {
            if (context is TContext typed)
            {
                return doStrategy(typed);
            }

            return Task.FromResult<string?>(null);
        }

        return builder.WithDelegateStrategy(WrapStrategy);
    }
}
