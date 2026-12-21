// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using System.Security.Claims;
using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.AspNetCore.Extensions;
using Finbuckle.MultiTenant.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Finbuckle.MultiTenant.AspNetCore.Test;

public class AuthenticationPipelineShould
{
    [Fact]
    public async Task ResolveTenantFromClaimBeforeAuthentication()
    {
        using var host = await StartClaimStrategyHostAsync(builder => builder.WithPerTenantAuthentication(), app =>
        {
            app.UseMultiTenant();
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
            app.UseMultiTenant();
        });

        var response = await SignInAndGetUserAsync(host.GetTestClient());

        Assert.Equal("tenant: initech, user tenant claim: initech", response);
    }

    private static async Task<IHost> StartClaimStrategyHostAsync(
        Action<MultiTenantBuilder<TenantInfo>> configureMultiTenant, Action<IApplicationBuilder> configureOrder)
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
                    var builder = services.AddMultiTenant<TenantInfo>()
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
                            var tenant = context.GetTenantInfo<TenantInfo>()?.Identifier ?? "unresolved";
                            var claim = context.User.FindFirst(Constants.TenantToken)?.Value ?? "missing";
                            return context.Response.WriteAsync($"tenant: {tenant}, user tenant claim: {claim}");
                        });
                    });
                }))
            .StartAsync();

        using var scope = host.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IMultiTenantStore<TenantInfo>>()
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
