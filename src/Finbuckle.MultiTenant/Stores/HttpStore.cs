// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Finbuckle.MultiTenant.Abstractions;

namespace Finbuckle.MultiTenant.Stores;

/// <summary>
/// Read-only store that retrieves tenants from an http or https endpoint. Any changes to the tenants must occur on the
/// server.
/// </summary>
/// <typeparam name="TTenantInfo">The <see cref="ITenantInfo{TId}"/> implementation type.</typeparam>
/// <typeparam name="TId">The ID implementation type.</typeparam>
public class HttpStore<TTenantInfo, TId> : IMultiTenantStore<TTenantInfo, TId>
    where TTenantInfo : ITenantInfo<TId> where TId : IEquatable<TId>
{
    private static readonly string IdentifierToken = $"{{{Constants.TenantToken}}}";

    // Type.ToString() is used because Type.FullName includes assembly versions for generic types.
    internal static readonly string HttpClientName = typeof(HttpStore<TTenantInfo, TId>).ToString();

    private readonly IHttpClientFactory _clientFactory;
    private readonly string _endpointTemplate;
    private readonly Uri? _getAllUri;
    private readonly JsonSerializerOptions _serializerOptions;

    /// <summary>
    /// Initializes a new instance of HttpStore.
    /// </summary>
    /// <param name="clientFactory">The factory used to create an <see cref="HttpClient"/> for each request.</param>
    /// <param name="endpointTemplate">The endpoint URI template. The tenant identifier replaces <c>{__tenant__}</c>, or is
    /// appended as the last path segment if the template does not contain it.</param>
    /// <param name="serializerOptions">The JSON serializer options, or null to use the
    /// <see cref="JsonSerializerDefaults.Web"/> defaults.</param>
    /// <exception cref="ArgumentNullException">Thrown when clientFactory or endpointTemplate is null.</exception>
    /// <exception cref="ArgumentException">Thrown when endpointTemplate is not a valid http or https URI.</exception>
    public HttpStore(IHttpClientFactory clientFactory, string endpointTemplate,
        JsonSerializerOptions? serializerOptions = null)
    {
        ArgumentNullException.ThrowIfNull(clientFactory);
        ArgumentNullException.ThrowIfNull(endpointTemplate);

        if (!endpointTemplate.Contains(IdentifierToken))
            endpointTemplate += endpointTemplate.EndsWith('/') ? IdentifierToken : $"/{IdentifierToken}";

        // The template itself may not be a valid uri, so check it with a sample identifier that is valid in any position.
        if (!Uri.TryCreate(endpointTemplate.Replace(IdentifierToken, "1"), UriKind.Absolute, out var sampleUri)
            || (sampleUri.Scheme != Uri.UriSchemeHttp && sampleUri.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException("The endpoint template is not a valid http or https uri.",
                nameof(endpointTemplate));

        _clientFactory = clientFactory;
        _endpointTemplate = endpointTemplate;
        _getAllUri = CreateGetAllUri(endpointTemplate);
        _serializerOptions = serializerOptions ?? JsonSerializerOptions.Web;
    }

    /// <inheritdoc />
    /// <exception cref="HttpRequestException">Thrown when the request fails or the endpoint returns an unsuccessful
    /// status code other than 404.</exception>
    public async Task<TTenantInfo?> GetByIdentifierAsync(string identifier,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(identifier);

        // Dot segments are not changed by escaping and would alter the endpoint path.
        if (identifier is "." or "..")
            return default;

        // The identifier may not be valid for its position in the template, such as in the host name.
        if (!Uri.TryCreate(_endpointTemplate.Replace(IdentifierToken, Uri.EscapeDataString(identifier)),
                UriKind.Absolute, out var uri))
            return default;

        var client = _clientFactory.CreateClient(HttpClientName);
        using var response = await client.GetAsync(uri, cancellationToken).ConfigureAwait(false);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return default;

        response.EnsureSuccessStatusCode();

        var tenantInfo = await response.Content.ReadFromJsonAsync<TTenantInfo>(_serializerOptions, cancellationToken)
            .ConfigureAwait(false);
        tenantInfo?.EnsureValid();

        return tenantInfo;
    }

    /// <inheritdoc />
    /// <exception cref="NotImplementedException">Thrown when the tenant identifier is not the last path segment of the
    /// endpoint template or the endpoint returns a 404 status code.</exception>
    /// <exception cref="HttpRequestException">Thrown when the request fails or the endpoint returns an unsuccessful
    /// status code other than 404.</exception>
    public async Task<IEnumerable<TTenantInfo>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        if (_getAllUri is null)
            throw new NotImplementedException(
                "The tenant identifier must be the last path segment of the endpoint template to get all tenants.");

        var client = _clientFactory.CreateClient(HttpClientName);
        using var response = await client.GetAsync(_getAllUri, cancellationToken).ConfigureAwait(false);

        if (response.StatusCode == HttpStatusCode.NotFound)
            throw new NotImplementedException("The remote server does not provide an endpoint to get all tenants.");

        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<List<TTenantInfo>>(_serializerOptions, cancellationToken)
            .ConfigureAwait(false) ?? [];
    }

    /// <summary>
    /// Not implemented in this implementation.
    /// </summary>
    /// <exception cref="NotImplementedException"></exception>
    public Task<IEnumerable<TTenantInfo>> GetAllAsync(int take, int skip, CancellationToken cancellationToken = default)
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
    public Task<bool> UpdateAsync(TTenantInfo tenantInfo, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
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

    // Returns null unless the identifier is used only as the last path segment.
    private static Uri? CreateGetAllUri(string endpointTemplate)
    {
        if (!endpointTemplate.EndsWith($"/{IdentifierToken}", StringComparison.Ordinal))
            return null;

        var endpoint = endpointTemplate[..^IdentifierToken.Length];
        if (endpoint.Contains(IdentifierToken) || endpoint.AsSpan().ContainsAny('?', '#'))
            return null;

        return Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ? uri : null;
    }
}
