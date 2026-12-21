// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using System.Security.Claims;
using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.AspNetCore.Authentication;
using Finbuckle.MultiTenant.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace Finbuckle.MultiTenant.AspNetCore.Test;

public class MultiTenantAuthenticationServiceShould
{
    private static (MultiTenantAuthenticationService<TenantInfo,string> Service, IAuthenticationService Inner,
        DefaultHttpContext Context) CreateService(bool resolved = true, bool skipUnresolvedChallenge = false)
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo,string>();
        var serviceProvider = services.BuildServiceProvider();
        if (resolved)
        {
            serviceProvider.BeginTenantScope(
                new TenantInfo { Id = "initech-id", Identifier = "initech" });
        }
        else
            serviceProvider.BeginTenantScope();

        var options = Substitute.For<IOptionsMonitor<MultiTenantAuthenticationOptions>>();
        options.CurrentValue.Returns(new MultiTenantAuthenticationOptions
        {
            SkipChallengeIfTenantNotResolved = skipUnresolvedChallenge
        });
        var inner = Substitute.For<IAuthenticationService>();
        var context = new DefaultHttpContext { RequestServices = serviceProvider };
        return (new MultiTenantAuthenticationService<TenantInfo,string>(inner, options), inner, context);
    }

    [Fact]
    public void ThrowIfInnerServiceIsNull()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new MultiTenantAuthenticationService<TenantInfo,string>(null!,
                Substitute.For<IOptionsMonitor<MultiTenantAuthenticationOptions>>()));
    }

    [Fact]
    public async Task DelegateAuthenticateUnchanged()
    {
        var (service, inner, context) = CreateService();
        var expected = AuthenticateResult.NoResult();
        inner.AuthenticateAsync(context, "scheme").Returns(expected);

        var result = await service.AuthenticateAsync(context, "scheme");

        Assert.Same(expected, result);
        await inner.Received(1).AuthenticateAsync(context, "scheme");
    }

    [Theory]
    [InlineData("challenge")]
    [InlineData("forbid")]
    [InlineData("sign-in")]
    [InlineData("sign-out")]
    public async Task AddTenantIdentifierToAuthenticationOperations(string operation)
    {
        var (service, inner, context) = CreateService();
        AuthenticationProperties? captured = null;
        var principal = new ClaimsPrincipal(new ClaimsIdentity());

        switch (operation)
        {
            case "challenge":
                inner.When(i => i.ChallengeAsync(context, "scheme", Arg.Any<AuthenticationProperties>()))
                    .Do(call => captured = call.Arg<AuthenticationProperties?>());
                await service.ChallengeAsync(context, "scheme", null);
                break;
            case "forbid":
                inner.When(i => i.ForbidAsync(context, "scheme", Arg.Any<AuthenticationProperties>()))
                    .Do(call => captured = call.Arg<AuthenticationProperties?>());
                await service.ForbidAsync(context, "scheme", null);
                break;
            case "sign-in":
                inner.When(i => i.SignInAsync(context, "scheme", principal, Arg.Any<AuthenticationProperties>()))
                    .Do(call => captured = call.Arg<AuthenticationProperties?>());
                await service.SignInAsync(context, "scheme", principal, null);
                break;
            case "sign-out":
                inner.When(i => i.SignOutAsync(context, "scheme", Arg.Any<AuthenticationProperties>()))
                    .Do(call => captured = call.Arg<AuthenticationProperties?>());
                await service.SignOutAsync(context, "scheme", null);
                break;
        }

        Assert.NotNull(captured);
        Assert.Equal("initech", captured.Items[Constants.TenantToken]);
    }

    [Fact]
    public async Task PreserveExistingTenantIdentifier()
    {
        var (service, inner, context) = CreateService();
        var properties = new AuthenticationProperties();
        properties.Items[Constants.TenantToken] = "existing";
        AuthenticationProperties? captured = null;
        inner.When(i => i.ChallengeAsync(context, null, properties))
            .Do(call => captured = call.Arg<AuthenticationProperties?>());

        await service.ChallengeAsync(context, null, properties);

        Assert.Same(properties, captured);
        Assert.Equal("existing", properties.Items[Constants.TenantToken]);
    }

    [Theory]
    [InlineData("initech")]
    [InlineData("INITECH")]
    public async Task SignInIfPropertiesTenantMatchesCurrentTenant(string identifier)
    {
        var (service, inner, context) = CreateService();
        var principal = new ClaimsPrincipal(new ClaimsIdentity());
        var properties = new AuthenticationProperties();
        properties.Items[Constants.TenantToken] = identifier;

        await service.SignInAsync(context, "scheme", principal, properties);

        await inner.Received(1).SignInAsync(context, "scheme", principal, properties);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ThrowOnSignInIfPropertiesTenantIsNotCurrentTenant(bool resolved)
    {
        var (service, inner, context) = CreateService(resolved);
        var principal = new ClaimsPrincipal(new ClaimsIdentity());
        var properties = new AuthenticationProperties();
        properties.Items[Constants.TenantToken] = "other";

        await Assert.ThrowsAsync<MultiTenantException>(() =>
            service.SignInAsync(context, "scheme", principal, properties));

        await inner.DidNotReceive().SignInAsync(Arg.Any<HttpContext>(), Arg.Any<string?>(),
            Arg.Any<ClaimsPrincipal>(), Arg.Any<AuthenticationProperties?>());
    }

    [Fact]
    public async Task DelegateWithoutPropertiesIfTenantIsUnresolved()
    {
        var (service, inner, context) = CreateService(resolved: false);

        await service.SignOutAsync(context, "scheme", null);

        await inner.Received(1).SignOutAsync(context, "scheme", null);
    }

    [Fact]
    public async Task SkipChallengeIfConfiguredAndTenantIsUnresolved()
    {
        var (service, inner, context) = CreateService(resolved: false, skipUnresolvedChallenge: true);

        await service.ChallengeAsync(context, "scheme", null);

        await inner.DidNotReceive().ChallengeAsync(Arg.Any<HttpContext>(), Arg.Any<string?>(),
            Arg.Any<AuthenticationProperties?>());
    }
}
