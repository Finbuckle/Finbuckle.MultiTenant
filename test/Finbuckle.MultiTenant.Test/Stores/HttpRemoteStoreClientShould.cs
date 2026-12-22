// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using System.Net;
using System.Text.Json;
using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.Stores;
using NSubstitute;
using Xunit;

namespace Finbuckle.MultiTenant.Test.Stores;

public class HttpRemoteStoreClientShould
{
    private sealed class TestHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _responseFactory;

        public TestHandler(Func<HttpRequestMessage, CancellationToken, HttpResponseMessage> responseFactory)
            : this((request, cancellationToken) => Task.FromResult(responseFactory(request, cancellationToken)))
        {
        }

        public TestHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responseFactory)
        {
            _responseFactory = responseFactory;
        }

        public Uri? RequestUri { get; private set; }
        public CancellationToken CancellationToken { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            CancellationToken = cancellationToken;
            return _responseFactory(request, cancellationToken);
        }
    }

    private static HttpRemoteStoreClient<TenantInfo,string> CreateClient(TestHandler handler,
        JsonSerializerOptions? serializerOptions = null)
    {
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(Arg.Any<string>()).Returns(new HttpClient(handler));
        return new HttpRemoteStoreClient<TenantInfo,string>(factory, serializerOptions);
    }

    [Fact]
    public void ThrowIfHttpClientFactoryIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new HttpRemoteStoreClient<TenantInfo,string>(null!));
    }

    [Fact]
    public async Task SubstituteIdentifierAndDeserializeTenant()
    {
        var handler = new TestHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"id":"initech-id","identifier":"initech"}""")
        });
        var client = CreateClient(handler);

        var tenant = await client.GetByIdentifierAsync("https://example.com/{__tenant__}", "initech");

        Assert.Equal("https://example.com/initech", handler.RequestUri?.ToString());
        Assert.Equal("initech-id", tenant?.Id);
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
        var handler = new TestHandler((_, _) => new HttpResponseMessage(HttpStatusCode.NotFound));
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
        var handler = new TestHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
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
        var handler = new TestHandler((_, _) => new HttpResponseMessage(HttpStatusCode.NotFound));
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(Arg.Any<string>())
            .Returns(new HttpClient(handler) { BaseAddress = new Uri("https://example.com/api/") });
        var client = new HttpRemoteStoreClient<TenantInfo, string>(factory);

        await client.GetByIdentifierAsync("tenants/{__tenant__}", "a b");

        Assert.Equal("https://example.com/api/tenants/a%20b", handler.RequestUri?.AbsoluteUri);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task ReturnNullForUnsuccessfulIdentifierResponse(HttpStatusCode statusCode)
    {
        var client = CreateClient(new TestHandler((_, _) => new HttpResponseMessage(statusCode)));

        Assert.Null(await client.GetByIdentifierAsync("https://example.com/{__tenant__}", "missing"));
    }

    [Fact]
    public async Task UseCustomSerializerOptions()
    {
        var handler = new TestHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"Id":"initech-id","Identifier":"initech"}""")
        });
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = false,
            PropertyNamingPolicy = null
        };
        var client = CreateClient(handler, options);

        var tenant = await client.GetByIdentifierAsync("https://example.com/{__tenant__}", "initech");

        Assert.Equal("initech-id", tenant?.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-json")]
    public async Task ThrowForMalformedTenantJson(string json)
    {
        var client = CreateClient(new TestHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json)
        }));

        await Assert.ThrowsAsync<JsonException>(() =>
            client.GetByIdentifierAsync("https://example.com/{__tenant__}", "initech"));
    }

    [Fact]
    public async Task RoundTripGuidTenantId()
    {
        var id = Guid.NewGuid();
        var handler = new TestHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent($$"""{"id":"{{id}}","identifier":"initech"}""")
        });
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(Arg.Any<string>()).Returns(new HttpClient(handler));
        var client = new HttpRemoteStoreClient<TenantInfo<Guid>, Guid>(factory);

        var tenant = await client.GetByIdentifierAsync("https://example.com/{__tenant__}", "initech");

        Assert.Equal(id, tenant?.Id);
        Assert.Equal("initech", tenant?.Identifier);
    }

    [Fact]
    public async Task RoundTripIntTenantId()
    {
        var handler = new TestHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""{"id":42,"identifier":"initech"}""")
        });
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(Arg.Any<string>()).Returns(new HttpClient(handler));
        var client = new HttpRemoteStoreClient<TenantInfo<int>, int>(factory);

        var tenant = await client.GetByIdentifierAsync("https://example.com/{__tenant__}", "initech");

        Assert.Equal(42, tenant?.Id);
        Assert.Equal("initech", tenant?.Identifier);
    }

    [Fact]
    public async Task GetAllTenantsFromCollectionEndpoint()
    {
        var handler = new TestHandler((_, _) => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("""[{"id":"initech-id","identifier":"initech"}]""")
        });
        var client = CreateClient(handler);

        var tenants = await client.GetAllAsync("https://example.com/{__tenant__}");

        Assert.Equal("https://example.com/", handler.RequestUri?.ToString());
        Assert.Equal("initech", Assert.Single(tenants).Identifier);
    }

    [Fact]
    public async Task ThrowNotImplementedForMissingCollectionEndpoint()
    {
        var client = CreateClient(new TestHandler((_, _) => new HttpResponseMessage(HttpStatusCode.NotFound)));

        await Assert.ThrowsAsync<NotImplementedException>(() =>
            client.GetAllAsync("https://example.com/{__tenant__}"));
    }

    [Fact]
    public async Task ReturnEmptyCollectionForOtherCollectionErrors()
    {
        var client = CreateClient(new TestHandler((_, _) =>
            new HttpResponseMessage(HttpStatusCode.InternalServerError)));

        Assert.Empty(await client.GetAllAsync("https://example.com/{__tenant__}"));
    }

    [Fact]
    public async Task ForwardCancellationTokenThroughStore()
    {
        var requestStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var handler = new TestHandler(async (_, cancellationToken) =>
        {
            requestStarted.SetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var store = new HttpRemoteStore<TenantInfo, string>(CreateClient(handler), "https://example.com/{__tenant__}");
        using var cancellationTokenSource = new CancellationTokenSource();

        var request = store.GetByIdentifierAsync("initech", cancellationTokenSource.Token);
        await requestStarted.Task;
        await cancellationTokenSource.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => request);
        Assert.True(handler.CancellationToken.IsCancellationRequested);
    }
}
