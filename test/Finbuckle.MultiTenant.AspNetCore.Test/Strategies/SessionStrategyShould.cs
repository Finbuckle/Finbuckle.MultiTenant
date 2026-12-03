// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using System.Text;
using Finbuckle.MultiTenant.AspNetCore.Strategies;
using Microsoft.AspNetCore.Http;
using NSubstitute;
using Xunit;

namespace Finbuckle.MultiTenant.AspNetCore.Test.Strategies;

public class SessionStrategyShould
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void ThrowIfInvalidSessionKey(string? key)
    {
        Assert.Throws<ArgumentException>(() => new SessionStrategy(key!));
    }

    [Fact]
    public async Task ReturnNullIfContextIsNotHttpContext()
    {
        var context = new object();
        var strategy = new SessionStrategy("__tenant__");

        Assert.Null(await strategy.GetIdentifierAsync(context));
    }

    [Fact]
    public async Task ReturnNullIfNoSessionValue()
    {
        var sessionData = new Dictionary<string, string>();
        var session = Substitute.For<ISession>();
        session.TryGetValue(Arg.Any<string>(), out _)
            .Returns(call =>
            {
                if (sessionData.TryGetValue(call.ArgAt<string>(0), out var str))
                {
                    call[1] = Encoding.UTF8.GetBytes(str);
                    return true;
                }

                return false;
            });

        var httpContext = new DefaultHttpContext();
        httpContext.Session = session;

        var strategy = new SessionStrategy("__tenant__");

        Assert.Null(await strategy.GetIdentifierAsync(httpContext));
    }

    [Theory]
    [InlineData("__tenant__", "tenant", null)]
    [InlineData("__tenant__", "__tenant__", "initech")]
    public async Task ReturnIdentifierIfSessionValue(string tenantSessionKey, string sessionKey, string? expected)
    {
        var sessionData = new Dictionary<string, string>();
        if (expected != null)
            sessionData[sessionKey] = expected;

        var session = Substitute.For<ISession>();
        session.TryGetValue(Arg.Any<string>(), out _)
            .Returns(call =>
            {
                if (sessionData.TryGetValue(call.ArgAt<string>(0), out var str))
                {
                    call[1] = Encoding.UTF8.GetBytes(str);
                    return true;
                }

                return false;
            });

        var httpContext = new DefaultHttpContext();
        httpContext.Session = session;

        var strategy = new SessionStrategy(tenantSessionKey);

        Assert.Equal(expected, await strategy.GetIdentifierAsync(httpContext));
    }
}