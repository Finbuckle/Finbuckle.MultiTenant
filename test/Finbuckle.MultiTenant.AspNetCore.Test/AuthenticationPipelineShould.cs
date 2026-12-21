// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using System.Security.Claims;
using System.Text.Encodings.Web;
using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.AspNetCore.Extensions;
using Finbuckle.MultiTenant.AspNetCore.Strategies;
using Finbuckle.MultiTenant.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;
using RemoteAuthenticationCallbackStrategyShould =
    Finbuckle.MultiTenant.AspNetCore.Test.Strategies.RemoteAuthenticationCallbackStrategyShould;

namespace Finbuckle.MultiTenant.AspNetCore.Test;

public class AuthenticationPipelineShould
{
    public sealed class CaptureChallengeHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync() =>
            Task.FromResult(AuthenticateResult.NoResult());

        protected override Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            properties.Items.TryGetValue(Constants.TenantToken, out var identifier);
            return Response.WriteAsync(identifier ?? "missing");
        }
    }

    [Fact]
    public async Task AddTenantIdentifierToChallengeProperties()
    {
        using var host = await new HostBuilder()
            .ConfigureWebHost(webBuilder => webBuilder
                .UseTestServer()
                .ConfigureServices(services =>
                {
                    services.AddRouting();
                    services.AddAuthentication("capture")
                        .AddScheme<AuthenticationSchemeOptions, CaptureChallengeHandler>("capture", _ => { });
                    services.AddMultiTenant<TenantInfo, string>()
                        .WithStaticStrategy("initech")
                        .WithInMemoryStore()
                        .WithPerTenantAuthenticationCore();
                })
                .Configure(app =>
                {
                    app.UseRouting();
                    app.UseMultiTenant<string>();
                    app.UseAuthentication();
                    app.UseEndpoints(endpoints =>
                        endpoints.Map("/challenge", context => context.ChallengeAsync("capture")));
                }))
            .StartAsync();
        using (var scope = host.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<TenantManager<TenantInfo, string>>()
                .AddAsync(new TenantInfo { Id = "initech-id", Identifier = "initech" });
        }

        var response = await host.GetTestClient().GetStringAsync("/challenge");

        Assert.Equal("initech", response);
    }

    [Fact]
    public async Task StartWithPerTenantAuthenticationOptions()
    {
        using var host = await new HostBuilder()
            .ConfigureWebHost(webBuilder => webBuilder
                .UseTestServer()
                .ConfigureServices(services =>
                {
                    services.AddRouting();
                    services.AddAuthentication("capture")
                        .AddScheme<AuthenticationSchemeOptions, CaptureChallengeHandler>("capture", _ => { });
                    services.AddMultiTenant<TenantInfo, string>()
                        .WithStaticStrategy("initech")
                        .WithInMemoryStore()
                        .WithPerTenantAuthentication();
                })
                .Configure(app =>
                {
                    app.UseRouting();
                    app.UseMultiTenant<string>();
                    app.UseAuthentication();
                    app.UseEndpoints(endpoints =>
                        endpoints.Map("/challenge", context => context.ChallengeAsync("capture")));
                }))
            .StartAsync();
        using (var scope = host.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<TenantManager<TenantInfo, string>>()
                .AddAsync(new TenantInfo { Id = "initech-id", Identifier = "initech" });
        }

        var response = await host.GetTestClient().GetStringAsync("/challenge");

        Assert.Equal("initech", response);
    }

    [Fact]
    public async Task ResolveTenantFromRemoteCallbackState()
    {
        var stateDataFormat = Substitute.For<ISecureDataFormat<AuthenticationProperties>>();
        var properties = new AuthenticationProperties();
        properties.Items[Constants.TenantToken] = "initech";
        stateDataFormat.Unprotect("protected-state").Returns(properties);

        var options = new RemoteAuthenticationCallbackStrategyShould.FakeRemoteOptions
        {
            CallbackPath = "/signin-remote",
            SignedOutCallbackPath = "/signout-remote",
            StateDataFormat = stateDataFormat
        };
        var optionsMonitor = Substitute.For<IOptionsMonitor<RemoteAuthenticationCallbackStrategyShould.FakeRemoteOptions>>();
        optionsMonitor.Get("remote").Returns(options);
        var schemeProvider = Substitute.For<IAuthenticationSchemeProvider>();
        schemeProvider.GetRequestHandlerSchemesAsync().Returns([
            new AuthenticationScheme("remote", null,
                typeof(RemoteAuthenticationCallbackStrategyShould.FakeRemoteHandler))
        ]);

        using var host = await new HostBuilder()
            .ConfigureWebHost(webBuilder => webBuilder
                .UseTestServer()
                .ConfigureServices(services =>
                {
                    services.AddLogging();
                    services.AddSingleton<IAuthenticationSchemeProvider>(schemeProvider);
                    services.AddSingleton<IOptionsMonitor<RemoteAuthenticationCallbackStrategyShould.FakeRemoteOptions>>(
                        optionsMonitor);
                    services.AddMultiTenant<TenantInfo, string>()
                        .WithRemoteAuthenticationCallbackStrategy()
                        .WithInMemoryStore();
                })
                .Configure(app =>
                {
                    app.UseMultiTenant<string>();
                    app.Run(context => context.Response.WriteAsync(
                        context.GetTenantInfo<TenantInfo, string>()?.Identifier ?? "unresolved"));
                }))
            .StartAsync();
        using (var scope = host.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<TenantManager<TenantInfo, string>>()
                .AddAsync(new TenantInfo { Id = "initech-id", Identifier = "initech" });
        }

        var response = await host.GetTestClient().GetStringAsync("/signin-remote?state=protected-state");

        Assert.Equal("initech", response);
    }

    [Fact]
    public async Task ResolveTenantFromClaimBeforeAuthentication()
    {
        using var host = await StartClaimStrategyHostAsync(builder => builder.WithPerTenantAuthentication(), app =>
        {
            app.UseMultiTenant<string>();
            app.UseAuthentication();
        });

        var response = await SignInAndGetUserAsync(host.GetTestClient());

        // The strategy reads the claim from the cookie, then authentication validates the cookie for that tenant.
        Assert.Equal("tenant: initech, user tenant claim: initech", response);
    }

    [Fact]
    public async Task ResolveTenantFromClaimAfterAuthentication()
    {
        using var host = await StartClaimStrategyHostAsync(_ => { }, app =>
        {
            app.UseAuthentication();
            // Remove the cookie so that the strategy can only use the user that is already authenticated.
            app.Use((context, next) =>
            {
                context.Request.Headers.Remove("Cookie");
                return next(context);
            });
            app.UseMultiTenant<string>();
        });

        var response = await SignInAndGetUserAsync(host.GetTestClient());

        Assert.Equal("tenant: initech, user tenant claim: initech", response);
    }

    private static async Task<IHost> StartClaimStrategyHostAsync(
        Action<MultiTenantBuilder<TenantInfo, string>> configureMultiTenant, Action<IApplicationBuilder> configureOrder)
    {
        var host = await new HostBuilder()
            .ConfigureWebHost(webBuilder => webBuilder
                .UseTestServer()
                .ConfigureServices(services =>
                {
                    services.AddRouting();
                    services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                        .AddCookie();

                    // The header selects the tenant for the sign-in request, which does not have a cookie yet.
                    var builder = services.AddMultiTenant<TenantInfo, string>()
                        .WithClaimStrategy()
                        .WithHeaderStrategy()
                        .WithInMemoryStore();
                    configureMultiTenant(builder);
                })
                .Configure(app =>
                {
                    app.UseRouting();
                    configureOrder(app);
                    app.UseEndpoints(endpoints =>
                    {
                        endpoints.Map("/sign-in", context => context.SignInAsync(new ClaimsPrincipal(
                            new ClaimsIdentity([new Claim(Constants.TenantToken, "initech")], "test"))));
                        endpoints.Map("/user", context =>
                        {
                            var tenant = context.GetTenantInfo<TenantInfo, string>()?.Identifier ?? "unresolved";
                            var claim = context.User.FindFirst(Constants.TenantToken)?.Value ?? "missing";
                            return context.Response.WriteAsync($"tenant: {tenant}, user tenant claim: {claim}");
                        });
                    });
                }))
            .StartAsync();

        using var scope = host.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<TenantManager<TenantInfo, string>>()
            .AddAsync(new TenantInfo { Id = "initech-id", Identifier = "initech" });

        return host;
    }

    private static async Task<string> SignInAndGetUserAsync(HttpClient client)
    {
        using var signInRequest = new HttpRequestMessage(HttpMethod.Get, "/sign-in");
        signInRequest.Headers.Add(Constants.TenantToken, "initech");
        using var signInResponse = await client.SendAsync(signInRequest);
        var cookie = Assert.Single(signInResponse.Headers.GetValues("Set-Cookie")).Split(';')[0];

        // Send only the cookie so that the tenant can only come from the claim.
        using var userRequest = new HttpRequestMessage(HttpMethod.Get, "/user");
        userRequest.Headers.Add("Cookie", cookie);
        using var userResponse = await client.SendAsync(userRequest);
        return await userResponse.Content.ReadAsStringAsync();
    }
}
