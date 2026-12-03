// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using Finbuckle.MultiTenant.AspNetCore.Strategies;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Finbuckle.MultiTenant.AspNetCore.Test.Strategies;

public class HeaderStrategyShould
{
    private static HttpContext CreateHttpContext(string headerKey, string? headerValue)
    {
        var httpContext = new DefaultHttpContext();
        if (headerValue is not null)
            httpContext.Request.Headers[headerKey] = headerValue;

        return httpContext;
    }

    [Fact]
    public async Task ReturnExpectedIdentifier()
    {
        var httpContext = CreateHttpContext("X-Tenant", "initech");
        var strategy = new HeaderStrategy("X-Tenant");

        var identifier = await strategy.GetIdentifierAsync(httpContext);

        Assert.Equal("initech", identifier);
    }

    [Fact]
    public async Task ReturnNullIfHeaderNotPresent()
    {
        var httpContext = CreateHttpContext("X-Tenant", null);
        var strategy = new HeaderStrategy("X-Tenant");

        var identifier = await strategy.GetIdentifierAsync(httpContext);

        Assert.Null(identifier);
    }

    [Fact]
    public async Task ReturnFirstValueIfHeaderHasMultipleValues()
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers["X-Tenant"] = new[] { "initech", "other" };
        var strategy = new HeaderStrategy("X-Tenant");

        var identifier = await strategy.GetIdentifierAsync(httpContext);

        Assert.Equal("initech", identifier);
    }

    [Fact]
    public async Task ReturnNullIfContextIsNotHttpContext()
    {
        var context = new object();
        var strategy = new HeaderStrategy("X-Tenant");

        Assert.Null(await strategy.GetIdentifierAsync(context));
    }
}
