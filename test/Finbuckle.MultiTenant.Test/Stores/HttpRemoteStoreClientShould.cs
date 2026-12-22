// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using System.Net;
using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.Stores;
using NSubstitute;
using Xunit;

namespace Finbuckle.MultiTenant.Test.Stores;

public class HttpRemoteStoreClientShould
{
    private sealed class TestHandler(Func<HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            return Task.FromResult(responseFactory());
        }
    }

    private static HttpRemoteStoreClient<TenantInfo> CreateClient(TestHandler handler)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(Arg.Any<string>()).Returns(new HttpClient(handler));
        return new HttpRemoteStoreClient<TenantInfo>(factory);
    }

    [Fact]
    public void ThrowIfHttpClientFactoryIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new HttpRemoteStoreClient<TenantInfo>(null!));
    }

    [Theory]
    [InlineData("https://example.com/api/{__tenant__}", "a b", "https://example.com/api/a%20b")]
    [InlineData("https://example.com/api/{__tenant__}", "../admin", "https://example.com/api/..%2Fadmin")]
    [InlineData("https://example.com/api/{__tenant__}", "a?x=1#y", "https://example.com/api/a%3Fx%3D1%23y")]
    [InlineData("https://example.com/api/{__tenant__}", "%2e%2e", "https://example.com/api/%252e%252e")]
    [InlineData("https://example.com/api/{__tenant__}/info", "example.org", "https://example.com/api/example.org/info")]
    [InlineData("https://example.com/api?tenant={__tenant__}", "a&x=1", "https://example.com/api?tenant=a%26x%3D1")]
    [InlineData("https://{__tenant__}.example.com/api", "initech", "https://initech.example.com/api")]
    public async Task EscapeIdentifierInEndpoint(string endpointTemplate, string identifier, string expected)
    {
        var handler = new TestHandler(() => new HttpResponseMessage(HttpStatusCode.NotFound));
        var client = CreateClient(handler);

        await client.GetByIdentifierAsync(endpointTemplate, identifier);

        Assert.Equal(expected, handler.RequestUri?.AbsoluteUri);
    }

    [Theory]
    [InlineData("https://example.com/api/{__tenant__}", ".")]
    [InlineData("https://example.com/api/{__tenant__}/info", "..")]
    [InlineData("https://{__tenant__}.example.com/api", "example.org/api#")]
    [InlineData("https://{__tenant__}.example.com/api", "a b")]
    public async Task ReturnNullWithoutRequestIfIdentifierIsNotValidInEndpoint(string endpointTemplate,
        string identifier)
    {
        var handler = new TestHandler(() => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"id":"initech-id","identifier":"initech"}""")
        });
        var client = CreateClient(handler);

        Assert.Null(await client.GetByIdentifierAsync(endpointTemplate, identifier));
        Assert.Null(handler.RequestUri);
    }

    [Fact]
    public async Task UseHttpClientBaseAddressIfEndpointTemplateIsRelative()
    {
        var handler = new TestHandler(() => new HttpResponseMessage(HttpStatusCode.NotFound));
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(Arg.Any<string>())
            .Returns(new HttpClient(handler) { BaseAddress = new Uri("https://example.com/api/") });
        var client = new HttpRemoteStoreClient<TenantInfo>(factory);

        await client.GetByIdentifierAsync("tenants/{__tenant__}", "a b");

        Assert.Equal("https://example.com/api/tenants/a%20b", handler.RequestUri?.AbsoluteUri);
    }
}