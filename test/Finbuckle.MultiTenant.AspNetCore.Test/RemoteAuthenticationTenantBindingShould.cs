// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using System.Net;
using System.Security.Claims;
using System.Text;
using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.AspNetCore.Extensions;
using Finbuckle.MultiTenant.Extensions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace Finbuckle.MultiTenant.AspNetCore.Test;

/// <summary>
/// Runs the OpenID Connect handler end to end with a different identity provider for each tenant.
/// </summary>
public class RemoteAuthenticationTenantBindingShould
{
    private const string TenantA = "tenant-a";
    private const string TenantB = "tenant-b";

    // The name of the login cookie issued by the default cookie scheme.
    private const string LoginCookieName = ".AspNetCore.Cookies";

    [Theory]
    [InlineData("host")]
    [InlineData("base-path")]
    [InlineData("route")]
    [InlineData("claim")]
    public async Task SignInIfStateTenantMatchesCurrentTenant(string strategy)
    {
        using var host = await StartHostAsync(strategy);
        var client = host.GetTestClient();

        var login = await StartLoginAsync(client, strategy, TenantA);
        var cookie = await CompleteLoginAsync(client, strategy, login, callbackTenant: TenantA, tokenTenant: TenantA);

        Assert.Equal(HttpStatusCode.OK, await GetUserStatusAsync(client, strategy, TenantA, cookie));
    }

    [Theory]
    [InlineData("host")]
    [InlineData("base-path")]
    public async Task RejectSignInIfStateIsFromAnotherTenant(string strategy)
    {
        using var host = await StartHostAsync(strategy);
        var client = host.GetTestClient();

        // Start a login for tenant A, then complete it at tenant B with a token from tenant B's identity provider.
        var login = await StartLoginAsync(client, strategy, TenantA);

        await Assert.ThrowsAsync<MultiTenantException>(() =>
            CompleteLoginAsync(client, strategy, login, callbackTenant: TenantB, tokenTenant: TenantB));
    }

    [Fact]
    public async Task RejectSignInIfClaimResolvesAnotherTenantThanState()
    {
        using var host = await StartHostAsync("claim");
        var client = host.GetTestClient();
        var loginB = await StartLoginAsync(client, "claim", TenantB);
        var cookieB = await CompleteLoginAsync(client, "claim", loginB, callbackTenant: TenantB, tokenTenant: TenantB);

        // The existing tenant B session makes the claim strategy resolve tenant B at the shared callback path.
        var loginA = await StartLoginAsync(client, "claim", TenantA);
        loginA = loginA with { Cookies = $"{loginA.Cookies}; {cookieB}" };

        await Assert.ThrowsAsync<MultiTenantException>(() =>
            CompleteLoginAsync(client, "claim", loginA, callbackTenant: TenantB, tokenTenant: TenantB));
    }

    [Fact]
    public async Task RejectSessionIfTenantClaimDoesNotMatchSignInTenant()
    {
        using var host = await StartHostAsync("claim");
        var client = host.GetTestClient();
        var login = await StartLoginAsync(client, "claim", TenantA);

        // Tenant A's identity provider issues a claim for tenant B, so the claim strategy resolves tenant B.
        var cookie = await CompleteLoginAsync(client, "claim", login, callbackTenant: TenantA, tokenTenant: TenantA,
            tenantClaim: TenantB);

        // The claim strategy skips tenant validation to read the cookie, but the authentication middleware must not.
        Assert.Equal(HttpStatusCode.Unauthorized, await GetUserStatusAsync(client, "claim", TenantB, cookie));
    }

    [Fact]
    public async Task ValidateTokenForStateTenantIfCallbackStrategyResolvesTenant()
    {
        using var host = await StartHostAsync("route");
        var client = host.GetTestClient();
        var login = await StartLoginAsync(client, "route", TenantA);

        // The callback path has no tenant, so state selects tenant A and tenant B's token is not valid.
        var exception = await Assert.ThrowsAsync<AuthenticationFailureException>(() =>
            CompleteLoginAsync(client, "route", login, callbackTenant: TenantB, tokenTenant: TenantB));

        Assert.IsAssignableFrom<SecurityTokenException>(exception.InnerException);
    }

    private sealed record Login(string State, string Nonce, string Cookies);

    private static async Task<IHost> StartHostAsync(string strategy)
    {
        var host = await new HostBuilder()
            .ConfigureWebHost(webBuilder => webBuilder
                .UseTestServer()
                .ConfigureServices(services =>
                {
                    services.AddRouting();
                    services.AddAuthentication(options =>
                        {
                            options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                            options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
                        })
                        .AddCookie()
                        .AddOpenIdConnect(options =>
                        {
                            // Replaced per tenant below, but required when no tenant is resolved yet.
                            options.ClientId = "default";
                            options.Configuration = new OpenIdConnectConfiguration();
                        });

                    var builder = services.AddMultiTenant<TenantInfo, string>().WithInMemoryStore();
                    _ = strategy switch
                    {
                        "host" => builder.WithHostStrategy(),
                        "base-path" => builder.WithBasePathStrategy(),
                        "route" => builder.WithRouteStrategy(),
                        "claim" => builder.WithClaimStrategy().WithHeaderStrategy(),
                        _ => throw new ArgumentOutOfRangeException(nameof(strategy))
                    };
                    builder.WithPerTenantAuthentication();

                    services.ConfigureAllPerTenant<OpenIdConnectOptions, TenantInfo, string>((options, tenantInfo) =>
                    {
                        options.ClientId = tenantInfo.Identifier;
                        options.Configuration = new OpenIdConnectConfiguration
                        {
                            Issuer = GetIssuer(tenantInfo.Identifier),
                            AuthorizationEndpoint = $"{GetIssuer(tenantInfo.Identifier)}/authorize"
                        };
                        options.Configuration.SigningKeys.Add(GetSigningKey(tenantInfo.Identifier));
                    });
                })
                .Configure(app =>
                {
                    // The base path strategy changes the path, so it must run before routing.
                    if (strategy != "base-path")
                        app.UseRouting();
                    app.UseMultiTenant<string>();
                    if (strategy == "base-path")
                        app.UseRouting();
                    app.UseAuthentication();
                    app.UseEndpoints(endpoints =>
                    {
                        var prefix = strategy == "route" ? "/{__tenant__}" : "";
                        endpoints.Map($"{prefix}/login", context => context.ChallengeAsync());
                        endpoints.Map($"{prefix}/user", context =>
                        {
                            if (context.User.Identity is not { IsAuthenticated: true })
                                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                            return Task.CompletedTask;
                        });
                    });
                }))
            .StartAsync();

        using var scope = host.Services.CreateScope();
        var tenantManager = scope.ServiceProvider.GetRequiredService<TenantManager<TenantInfo, string>>();
        await tenantManager.AddAsync(new TenantInfo { Id = "a", Identifier = TenantA });
        await tenantManager.AddAsync(new TenantInfo { Id = "b", Identifier = TenantB });

        return host;
    }

    private static async Task<Login> StartLoginAsync(HttpClient client, string strategy, string tenant)
    {
        using var request = CreateRequest(HttpMethod.Get, strategy, tenant, "/login");
        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var query = QueryHelpers.ParseQuery(response.Headers.Location!.Query);
        var cookies = response.Headers.GetValues("Set-Cookie").Select(GetCookiePair);
        return new Login(query["state"].ToString(), query["nonce"].ToString(), string.Join("; ", cookies));
    }

    private static async Task<string> CompleteLoginAsync(HttpClient client, string strategy, Login login,
        string callbackTenant, string tokenTenant, string? tenantClaim = null)
    {
        using var request = CreateRequest(HttpMethod.Post, strategy, callbackTenant, "/signin-oidc");
        request.Headers.Add("Cookie", login.Cookies);
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["state"] = login.State,
            ["id_token"] = CreateIdToken(tokenTenant, login.Nonce, tenantClaim ?? tokenTenant)
        });
        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return response.Headers.GetValues("Set-Cookie").Select(GetCookiePair)
            .Single(cookie => cookie.StartsWith($"{LoginCookieName}=", StringComparison.Ordinal));
    }

    private static async Task<HttpStatusCode> GetUserStatusAsync(HttpClient client, string strategy, string tenant,
        string cookie)
    {
        using var request = CreateRequest(HttpMethod.Get, strategy, tenant, "/user");
        request.Headers.Add("Cookie", cookie);
        using var response = await client.SendAsync(request);
        return response.StatusCode;
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, string strategy, string tenant, string path)
    {
        var isCallback = path == "/signin-oidc";
        var request = new HttpRequestMessage(method, strategy switch
        {
            "host" => $"https://{tenant}.example.com{path}",
            "base-path" => $"https://example.com/{tenant}{path}",
            "route" when !isCallback => $"https://example.com/{tenant}{path}",
            _ => $"https://example.com{path}"
        });

        // The header only selects the tenant when there is no session. Identity providers would not send it.
        if (strategy == "claim" && !isCallback)
            request.Headers.Add(Constants.TenantToken, tenant);

        return request;
    }

    private static string CreateIdToken(string tenant, string nonce, string tenantClaim) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = GetIssuer(tenant),
            Audience = tenant,
            Expires = DateTime.UtcNow.AddMinutes(5),
            Subject = new ClaimsIdentity([
                new Claim("sub", "user"),
                new Claim("nonce", nonce),
                new Claim(Constants.TenantToken, tenantClaim)
            ]),
            SigningCredentials = new SigningCredentials(GetSigningKey(tenant), SecurityAlgorithms.HmacSha256)
        });

    private static string GetIssuer(string tenant) => $"https://idp.{tenant}.example.com";

    private static SymmetricSecurityKey GetSigningKey(string tenant) =>
        new(Encoding.UTF8.GetBytes(tenant.PadRight(32, '-')));

    private static string GetCookiePair(string setCookie) => setCookie.Split(';')[0];
}
