# Per-Tenant Authentication

> Per-tenant authentication requires `Finbuckle.MultiTenant.AspNetCore`. See
> [ASP.NET Core Integration](AspNetCore) for an overview of setup and middleware configuration.

MultiTenant provides built-in support for isolating tenant
authentication. This means that the login session for a given request will only
be valid for the current tenant. Subsequent requests from the same client, but
for a different tenant (e.g. a different path when using the route strategy),
will not leak the previous login session into the tenant. This feature also
avoids the need to create separate authentication schemes for each tenant.

> Tip: If you explicitly need a unique cookie per tenant (for example so that switching tenants keeps both sessions
> signed in), see the [other authentication options](#other-authentication-options) section for a per-tenant cookie name
> example.

Common authentication options are supported per-tenant as discussed below, but
additional authentication options can be configured per-tenant using
[per-tenant options](Options) as needed.

The sections below assume MultiTenant is installed and configured. See
[Getting Started](GettingStarted) for details.

## Using WithPerTenantAuthentication()

The `WithPerTenantAuthentication<TTenantInfo, TId>()` method can be called after
`AddMultiTenant<TTenantInfo, TId>()` and uses conventions to configure common authentication
options based on public properties of the `TenantInfo` type parameter.

The following happens when `WithPerTenantAuthentication()` is called:

- Cookie sign-in events are modified to add a tenant claim during sign-in. Existing
  sign-in events are preserved.
- Cookie validation events are modified to validate that a tenant claim exists
  which matches the current request's tenant. Existing validation events are
  preserved.

The following also happens if the `TenantInfo` derived class has the appropriate property:

- The default challenge scheme is set to the `ChallengeScheme` property
  of the `TenantInfo` derived class.
- `LoginPath` for cookie authentication is set to the `CookieLoginPath` property
  of the `TenantInfo` derived class.
- `LogoutPath` for cookie authentication is set to the `CookieLogoutPath`
  property of the `TenantInfo` derived class.
- `AccessDeniedPath` for cookie authentication is set to the
  `CookieAccessDeniedPath` property of the `TenantInfo` derived class.
- Several internal services are registered to support remote authentication such
  as OAuth 2.0 and OpenID Connect.
- `Authority` for OpenID Connect authentication is set to the
  `OpenIdConnectAuthority` property of the `TenantInfo` derived class.
- `ClientId` for OpenID Connect authentication is set to the
  `OpenIdConnectClientId` property of the `TenantInfo` derived class.
- `ClientSecret` for OpenID Connect authentication is set to the
  `OpenIdConnectClientSecret` property of the `TenantInfo` derived class.

If the `TenantInfo` derived class lacks one of these properties there is no
impact on the respective authentication property.

The cookie sign-in and validation events ensure that a tenant sign-in does not
leak over to a request for another tenant within the same browser or agent. By
default, if a new sign-in occurs under a new tenant then tenant claim is replaced
and the prior tenant session is effectively signed off. Any request to the prior
tenant will lack the correct tenant claim value and validation will reject the
authentication. This behavior means only a single tenant sign-in can be active.
See [other authentication options](#other-authentication-options) below if a
separate sign-in cookie for each tenant is required.

By changing the default challenge per tenant, users can be redirected to a
different scheme as needed. Combined with a per-tenant OpenID Connect authority,
this can route to shared or tenant-specific authentication infrastructure.

The `CookieLoginPath`, `CookieLogoutPath`, `CookieAccessDeniedPath`, `OpenIdConnectAuthority`, `OpenIdConnectClientId`
, `OpenIdConnectClientSecret` properties can use a template format where `__tenant__`
will be replaced with the identifier for each specific tenant. For example, a
`CookieLoginPath` of "/\_\_tenant\_\_/Identity/Account/Login" will result in
"/initech/Identity/Account/Login" for the Initech tenant.

The code setup is straightforward:

```csharp
using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.AspNetCore.Extensions;
using Finbuckle.MultiTenant.Extensions;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

public class AppTenantInfo : TenantInfo<string>
{
    public string? ChallengeScheme { get; set; }
    public string? CookieLoginPath { get; set; }
    public string? CookieLogoutPath { get; set; }
    public string? CookieAccessDeniedPath { get; set; }
    public string? OpenIdConnectAuthority { get; set; }
    public string? OpenIdConnectClientId { get; set; }
    public string? OpenIdConnectClientSecret { get; set; }
    public string? JwtAuthority { get; set; }
}

var builder = WebApplication.CreateBuilder(args);

 // ...add app services

// add authentication services
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
       .AddCookie()
       .AddOpenIdConnect();
builder.Services.AddAuthorization();

// add MultiTenant services
builder.Services.AddMultiTenant<AppTenantInfo, string>()
       .WithRouteStrategy()
       .WithConfigurationStore()
       .WithPerTenantAuthentication();

var app = builder.Build();

// add the MultiTenant middleware before authentication
app.UseMultiTenant<string>();

// call these explicitly so that they run after the tenant is resolved
app.UseAuthentication();
app.UseAuthorization();

// ...add other middleware

app.Run();

public class AppTenantInfo : TenantInfo<string>
{
    public string? Name { get; init; }
    public string? ChallengeScheme { get; init; }
    public string? CookieLoginPath { get; init; }
    public string? CookieLogoutPath { get; init; }
    public string? CookieAccessDeniedPath { get; init; }
    public string? OpenIdConnectAuthority { get; init; }
    public string? OpenIdConnectClientId { get; init; }
    public string? OpenIdConnectClientSecret { get; init; }
    public string? JwtAuthority { get; init; }
}
```

The code above paired with the `appsettings.json` tenant configuration below
produces the behavior described. Any tenant store configured similarly will also
work.

```json
{
  "Finbuckle:MultiTenant:Stores:ConfigurationStore": {
    "Defaults": {
      "CookieLoginPath": "/__tenant__/home/login",
      "CookieLogoutPath": "/__tenant__/home/logout"
    },
    "Tenants": [
      {
        "Id": "93f330717e5d4f039cd05da312d559cc",
        "Identifier": "megacorp",
        "Name": "MegaCorp",
        "ChallengeScheme": "Cookies"
      },
      {
        "Id": "505c5c97f4e2442394610c673ac91f61",
        "Identifier": "acme",
        "Name": "ACME",
        "ChallengeScheme": "OpenIdConnect",
        "OpenIdConnectAuthority": "https://finbuckle-acme.us.auth0.com",
        "OpenIdConnectClientId": "<acme-client-id>",
        "OpenIdConnectClientSecret": "<acme-client-secret>"
      },
      {
        "Id": "4ee609d6da0342e682012232566cff0e",
        "Identifier": "initech",
        "Name": "Initech",
        "ChallengeScheme": "OpenIdConnect",
        "OpenIdConnectAuthority": "https://finbuckle-initech.us.auth0.com",
        "OpenIdConnectClientId": "<initech-client-id>",
        "OpenIdConnectClientSecret": "<initech-client-secret>"
      }
    ]
  }
}
```

## Other Authentication Options

Internally `WithPerTenantAuthenticationTTenantInfo, TId()` makes use of
[per-tenant options](Options). For authentication options not covered by
`WithPerTenantAuthenticationTTenantInfo, TId()`, per-tenant options can provide similar behavior.

For example, if you want to configure JWT tokens so that each tenant has a
different recognized authority for token validation we can add a field to the
`TenantInfo` derived class and configure the option per-tenant. Any options configured will overwrite earlier
configurations:

```csharp 
builder.Services.AddMultiTenant<AppTenantInfo, string>()
        .WithConfigurationStore()
        .WithRouteStrategy()
        .WithPerTenantAuthentication();

// WithPerTenantAuthentication, as shown above, is needed for this to work as intended.
// Note the default JwtBearer authentication scheme is used for the options name per ASP.NET Core defaults,
// but you can use a custom authentication scheme name to scope the options or use ConfigureAllPerTenant
// to impact all authentication schemes.
builder.Services.ConfigurePerTenant<JwtBearerOptions, AppTenantInfo>(JwtBearerDefaults.AuthenticationScheme, (options,
tenantInfo) =>
    {
        // assume tenants are configured with an authority string to use here.
        options.Authority = tenantInfo.JwtAuthority;
    });
```

The same approach can be used for cookie, OpenID Connect, or any other
authentication options type.

Another common use case is the need to have separate cookies per tenant in
addition to the functionality provided by `WithPerTenantAuthentication` which by
default only uses a single cookie for all tenants. By using per-tenant options
we can give each tenant's cookie a different name. This effectively maintains
existing tenant sign-ins when switching between requests on the same browser or
agent because new sign-ins are not replacing the existing cookie:

```csharp
builder.Services.AddMultiTenant<AppTenantInfo, string>()
        .WithConfigurationStore()
        .WithRouteStrategy()
        .WithPerTenantAuthentication();

// WithPerTenantAuthentication, as shown above, is needed for this to work as intended.
// Note the default cookie authentication scheme is used for the options name per ASP.NET Core defaults,
// but you can use a custom authentication scheme name to scope the options or use ConfigureAllPerTenant
// to impact all authentication schemes.
builder.Services.ConfigurePerTenant<CookieAuthenticationOptions, AppTenantInfo>(CookieAuthenticationDefaults.AuthenticationScheme, (options, tenantInfo) =>
  {
    options.Cookie.Name = $"SignInCookie-{tenantInfo.Identifier}";
  });
```

## Important Considerations

- `WithPerTenantAuthenticationTTenantInfo, TId()` requires `Finbuckle.MultiTenant.AspNetCore` and only works in ASP.NET Core apps.
- A tenant claim is added to the user during sign-in and validated on subsequent requests. If the current
  request's tenant changes, existing sign-in sessions are rejected for the new tenant.
- By default only one tenant can be signed in per browser. Use [per-tenant cookie names](#other-authentication-options)
  if you need concurrent tenant sessions.
- The [Claim Strategy](Strategies#claim-strategy) does not work well with per-tenant cookie names since the
  cookie name must be known before the tenant is resolved.
- MultiTenant is designed for `UseMultiTenant<TId>()` to run before authentication. Call `UseAuthentication()` and
  `UseAuthorization()` explicitly after it. If they are not called, `WebApplication` adds them before
  `UseMultiTenant<TId>()` and per-tenant authentication will not work correctly. See
  [Authentication and Authorization](AspNetCore#authentication-and-authorization).

## See Also

- [ASP.NET Core Integration](AspNetCore) — middleware setup and `HttpContext` helpers
- [Per-Tenant Options](Options) — customizing any authentication options per tenant
- [MultiTenant Strategies](Strategies) — all built-in strategies
