// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using Finbuckle.MultiTenant.Abstractions;

namespace Finbuckle.MultiTenant.Stores;

/// <summary>
/// Basic store that can only retrieve tenant via HTTP calls. Note that add, update, and remove functionality is not
/// implemented. Any changes to the tenant store must occur on the server.
/// </summary>
/// <typeparam name="TTenantInfo">The <see cref="ITenantInfo{TId}"/> implementation type.</typeparam>
/// <typeparam name="TId">The ID implementation type.</typeparam>
public class HttpRemoteStore<TTenantInfo, TId> : IMultiTenantStore<TTenantInfo, TId>
    where TTenantInfo : ITenantInfo<TId> where TId : IEquatable<TId>
{
    // internal for testing, static for use in the client
    internal static readonly string DefaultEndpointTemplateIdentifierToken = $"{{{Constants.TenantToken}}}";
    private readonly HttpRemoteStoreClient<TTenantInfo, TId> _client;
    private readonly string endpointTemplate;

    /// <summary>
    /// Constructor for HttpRemoteStore.
    /// </summary>
    /// <param name="client">HttpRemoteStoreClient instance used to retrieve tenant information.</param>
    /// <param name="endpointTemplate">Template string for the remote endpoint.</param>
    /// <exception cref="ArgumentNullException"></exception>
    /// <exception cref="ArgumentException"></exception>
    public HttpRemoteStore(HttpRemoteStoreClient<TTenantInfo, TId> client, string endpointTemplate)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        if (!endpointTemplate.Contains(DefaultEndpointTemplateIdentifierToken))
        {
            if (endpointTemplate.EndsWith('/'))
                endpointTemplate += DefaultEndpointTemplateIdentifierToken;
            else
                endpointTemplate += $"/{DefaultEndpointTemplateIdentifierToken}";
        }

        // The template itself may not be a valid uri, so check it with a sample identifier that is valid in any position.
        if (!Uri.TryCreate(endpointTemplate.Replace(DefaultEndpointTemplateIdentifierToken, "1"), UriKind.Absolute,
                out var sampleUri))
            throw new ArgumentException("Parameter 'endpointTemplate' is not a well formed uri.",
                nameof(endpointTemplate));

        if (sampleUri.Scheme != Uri.UriSchemeHttp && sampleUri.Scheme != Uri.UriSchemeHttps)
            throw new ArgumentException("Parameter 'endpointTemplate' is not a an http or https uri.",
                nameof(endpointTemplate));

        this.endpointTemplate = endpointTemplate;
    }

    /// <summary>
    /// Not implemented in this implementation.
    /// </summary>
    /// <exception cref="NotImplementedException"></exception>
    public Task<bool> AddAsync(TTenantInfo tenantInfo, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// Not implemented in this implementation.
    /// </summary>
    /// <exception cref="NotImplementedException"></exception>
    public Task<TTenantInfo?> GetAsync(TId id, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    /// <inheritdoc />
    /// <exception cref="NotImplementedException">When a not-found (404) status code is encountered</exception>
    public async Task<IEnumerable<TTenantInfo>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _client.GetAllAsync(endpointTemplate, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Not implemented in this implementation.
    /// </summary>
    /// <exception cref="NotImplementedException"></exception>
    public Task<IEnumerable<TTenantInfo>> GetAllAsync(int take, int skip, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    /// <inheritdoc />
    public async Task<TTenantInfo?> GetByIdentifierAsync(string identifier, CancellationToken cancellationToken = default)
    {
        var result = await _client.GetByIdentifierAsync(endpointTemplate, identifier, cancellationToken)
            .ConfigureAwait(false);
        result?.EnsureValid();
        return result;
    }

    /// <summary>
    /// Not implemented in this implementation.
    /// </summary>
    /// <exception cref="NotImplementedException"></exception>
    public Task<bool> RemoveAsync(TId id, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// Not implemented in this implementation.
    /// </summary>
    /// <exception cref="NotImplementedException"></exception>
    public Task<bool> RemoveByIdentifierAsync(string identifier, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// Not implemented in this implementation.
    /// </summary>
    /// <exception cref="NotImplementedException"></exception>
    public Task<bool> UpdateAsync(TTenantInfo tenantInfo, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
