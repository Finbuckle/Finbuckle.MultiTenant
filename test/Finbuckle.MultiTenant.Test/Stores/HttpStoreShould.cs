// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using System.Net;
using System.Text.Json;
using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.Extensions;
using Finbuckle.MultiTenant.Stores;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using Xunit;

namespace Finbuckle.MultiTenant.Test.Stores;

public class HttpStoreShould
{
    private const string TenantJson = """{"id":"initech-id","identifier":"initech"}""";

    private sealed class TestHandler(HttpStatusCode statusCode, string content = "") : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            RequestUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(statusCode) { Content = new StringContent(content) });
        }
    }

    private static IMultiTenantStore<TTenantInfo, TId> CreateStore<TTenantInfo, TId>(HttpMessageHandler handler,
        string endpointTemplate, JsonSerializerOptions? serializerOptions = null)
        where TTenantInfo : ITenantInfo<TId> where TId : IEquatable<TId>
    {
        var services = new ServiceCollection();
        new MultiTenantBuilder<TTenantInfo, TId>(services).WithHttpStore(endpointTemplate,
            clientBuilder => clientBuilder.ConfigurePrimaryHttpMessageHandler(() => handler), serializerOptions);

        return services.BuildServiceProvider().GetRequiredService<IMultiTenantStore<TTenantInfo, TId>>();
    }

    private static IMultiTenantStore<TenantInfo, string> CreateStore(HttpMessageHandler handler,
        string endpointTemplate = "https://example.com/{__tenant__}", JsonSerializerOptions? serializerOptions = null)
        => CreateStore<TenantInfo, string>(handler, endpointTemplate, serializerOptions);

    [Fact]
    public void ThrowIfConstructorArgumentIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new HttpStore<TenantInfo, string>(null!, "https://example.com"));
        Assert.Throws<ArgumentNullException>(() =>
            new HttpStore<TenantInfo, string>(Substitute.For<IHttpClientFactory>(), null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalidUri")]
    [InlineData("/relative/{__tenant__}")]
    [InlineData("file://nothttp")]
    [InlineData("http//example.com")]
    [InlineData("httpx://example.com")]
    [InlineData("https://exa mple.com/{__tenant__}")]
    public void ThrowIfEndpointTemplateIsNotValid(string endpointTemplate)
    {
        Assert.Throws<ArgumentException>(() =>
            new HttpStore<TenantInfo, string>(Substitute.For<IHttpClientFactory>(), endpointTemplate));
    }

    [Theory]
    [InlineData("https://example.com", "https://example.com/initech")]
    [InlineData("https://example.com/", "https://example.com/initech")]
    [InlineData("HTTP://example.com/api/{__tenant__}/info", "http://example.com/api/initech/info")]
    [InlineData("https://{__tenant__}.example.com/api", "https://initech.example.com/api")]
    [InlineData("https://example.com/api?tenant={__tenant__}", "https://example.com/api?tenant=initech")]
    public async Task GetTenantByIdentifier(string endpointTemplate, string expectedUri)
    {
        var handler = new TestHandler(HttpStatusCode.OK, TenantJson);

        var tenant = await CreateStore(handler, endpointTemplate).GetByIdentifierAsync("initech");

        Assert.Equal(expectedUri, handler.RequestUri?.AbsoluteUri);
        Assert.Equal("initech-id", tenant?.Id);
        Assert.Equal("initech", tenant?.Identifier);
    }

    [Theory]
    [InlineData("https://example.com/api/{__tenant__}", "a b", "https://example.com/api/a%20b")]
    [InlineData("https://example.com/api/{__tenant__}", "../admin", "https://example.com/api/..%2Fadmin")]
    [InlineData("https://example.com/api/{__tenant__}", "a?x=1#y", "https://example.com/api/a%3Fx%3D1%23y")]
    [InlineData("https://example.com/api/{__tenant__}", "%2e%2e", "https://example.com/api/%252e%252e")]
    [InlineData("https://example.com/api?tenant={__tenant__}", "a&x=1", "https://example.com/api?tenant=a%26x%3D1")]
    public async Task EscapeIdentifier(string endpointTemplate, string identifier, string expectedUri)
    {
        var handler = new TestHandler(HttpStatusCode.NotFound);

        await CreateStore(handler, endpointTemplate).GetByIdentifierAsync(identifier);

        Assert.Equal(expectedUri, handler.RequestUri?.AbsoluteUri);
    }

    [Theory]
    [InlineData("https://example.com/api/{__tenant__}", ".")]
    [InlineData("https://example.com/api/{__tenant__}/info", "..")]
    [InlineData("https://{__tenant__}.example.com/api", "example.org/api#")]
    [InlineData("https://{__tenant__}.example.com/api", "a b")]
    public async Task ReturnNullWithoutRequestIfIdentifierIsNotValidInEndpoint(string endpointTemplate,
        string identifier)
    {
        var handler = new TestHandler(HttpStatusCode.OK, TenantJson);

        Assert.Null(await CreateStore(handler, endpointTemplate).GetByIdentifierAsync(identifier));
        Assert.Null(handler.RequestUri);
    }

    [Fact]
    public async Task ReturnNullIfTenantNotFound()
    {
        Assert.Null(await CreateStore(new TestHandler(HttpStatusCode.NotFound)).GetByIdentifierAsync("missing"));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task ThrowForOtherUnsuccessfulStatusCodes(HttpStatusCode statusCode)
    {
        var store = CreateStore(new TestHandler(statusCode));

        var exception = await Assert.ThrowsAsync<HttpRequestException>(() => store.GetByIdentifierAsync("initech"));
        Assert.Equal(statusCode, exception.StatusCode);

        exception = await Assert.ThrowsAsync<HttpRequestException>(() => store.GetAllAsync());
        Assert.Equal(statusCode, exception.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-json")]
    public async Task ThrowForMalformedJson(string json)
    {
        var store = CreateStore(new TestHandler(HttpStatusCode.OK, json));

        await Assert.ThrowsAsync<JsonException>(() => store.GetByIdentifierAsync("initech"));
    }

    [Fact]
    public async Task ThrowIfTenantIsNotValid()
    {
        var store = CreateStore(new TestHandler(HttpStatusCode.OK, """{"id":"","identifier":"initech"}"""));

        await Assert.ThrowsAsync<MultiTenantException>(() => store.GetByIdentifierAsync("initech"));
    }

    [Fact]
    public async Task UseSerializerOptions()
    {
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseUpper };
        var handler = new TestHandler(HttpStatusCode.OK, """{"ID":"initech-id","IDENTIFIER":"initech"}""");

        var tenant = await CreateStore(handler, serializerOptions: options).GetByIdentifierAsync("initech");

        Assert.Equal("initech-id", tenant?.Id);
    }

    [Fact]
    public async Task GetTenantWithIntId()
    {
        var handler = new TestHandler(HttpStatusCode.OK, """{"id":42,"identifier":"initech"}""");
        var store = CreateStore<TenantInfo<int>, int>(handler, "https://example.com");

        Assert.Equal(42, (await store.GetByIdentifierAsync("initech"))?.Id);
    }

    [Fact]
    public async Task GetImmutableTenant()
    {
        var store = CreateStore<ImmutableTenantInfo, string>(new TestHandler(HttpStatusCode.OK, TenantJson),
            "https://example.com");

        Assert.Equal("initech-id", (await store.GetByIdentifierAsync("initech"))?.Id);
    }

    [Theory]
    [InlineData("https://example.com", "https://example.com/")]
    [InlineData("https://example.com/api/{__tenant__}", "https://example.com/api/")]
    public async Task GetAllTenants(string endpointTemplate, string expectedUri)
    {
        var handler = new TestHandler(HttpStatusCode.OK, $"[{TenantJson}]");

        var tenants = await CreateStore(handler, endpointTemplate).GetAllAsync();

        Assert.Equal(expectedUri, handler.RequestUri?.AbsoluteUri);
        Assert.Equal("initech", Assert.Single(tenants).Identifier);
    }

    [Theory]
    [InlineData("https://example.com/{__tenant__}/info")]
    [InlineData("https://example.com/api?tenant={__tenant__}")]
    [InlineData("https://example.com/api?path=/{__tenant__}")]
    [InlineData("https://{__tenant__}.example.com/{__tenant__}")]
    [InlineData("https://{__tenant__}")]
    public async Task ThrowNotImplementedForGetAllIfIdentifierIsNotLastPathSegment(string endpointTemplate)
    {
        var handler = new TestHandler(HttpStatusCode.OK, "[]");
        var store = CreateStore(handler, endpointTemplate);

        await Assert.ThrowsAsync<NotImplementedException>(() => store.GetAllAsync());
        Assert.Null(handler.RequestUri);
    }

    [Fact]
    public async Task ThrowNotImplementedForGetAllIfEndpointNotFound()
    {
        var store = CreateStore(new TestHandler(HttpStatusCode.NotFound));

        await Assert.ThrowsAsync<NotImplementedException>(() => store.GetAllAsync());
    }

    [Fact]
    public async Task ForwardCancellationToken()
    {
        var store = CreateStore(new TestHandler(HttpStatusCode.OK, TenantJson));
        var cancellationToken = new CancellationToken(canceled: true);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            store.GetByIdentifierAsync("initech", cancellationToken));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.GetAllAsync(cancellationToken));
    }

    [Fact]
    public void NotIncludeAssemblyVersionsInHttpClientName()
    {
        Assert.DoesNotContain("Version=", HttpStore<TenantInfo<Guid>, Guid>.HttpClientName);
        Assert.NotEqual(HttpStore<TenantInfo<Guid>, Guid>.HttpClientName,
            HttpStore<TenantInfo<int>, int>.HttpClientName);
    }
}
