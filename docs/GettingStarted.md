# Getting Started

MultiTenant is designed to be easy to use and follows standard .NET conventions as much as possible. This
introduction assumes a typical ASP.NET Core use case, but any application using .NET dependency injection can work with
the library.

## Installation

MultiTenant is split into focused NuGet packages so you only reference what you need. For a typical ASP.NET
Core app install `Finbuckle.MultiTenant.AspNetCore`:

```bash
dotnet add package Finbuckle.MultiTenant.AspNetCore
```

## Basic Configuration

MultiTenant is quick to set up. The following sample app uses the subdomain as the tenant
identifier and the app's [configuration](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration/) (
most likely from an `appsettings.json` file) as the source of tenant details.

```csharp
using Finbuckle.MultiTenant;

var builder = WebApplication.CreateBuilder(args);

// add app services...

// add MultiTenant services
builder.Services.AddMultiTenant<TenantInfo>()
    .WithHostStrategy()
    .WithConfigurationStore();

var app = builder.Build();

// add the MultiTenant middleware
app.UseMultiTenant();

// add other middleware...

app.Run();
```

That is all that is needed to get started. Here is what each part does:

`builder.Services.AddMultiTenant<TenantInfo>()`

This line registers the base services and designates `TenantInfo` as the class that will hold tenant information at
runtime.

The type parameter for `AddMultiTenant<TTenantInfo>` must implement `ITenantInfo`. It holds
basic tenant information such as an ID and identifier. `TenantInfo` is the provided basic
implementation, but you can use any `ITenantInfo` implementation when you need additional properties.

See [Core Concepts](CoreConcepts) for more information on `TenantInfo`.

`.WithHostStrategy()`

This tells the app to use the request host as its tenant-resolution strategy, which
defaults to extracting the subdomain as a tenant identifier.

See [Strategies](Strategies) for more information.

`.WithConfigurationStore()`

This line tells the app that information for all tenants is in the `appsettings.json` file used for app configuration.
If a tenant in the store has the identifier found by the strategy, the tenant will be successfully resolved for the
current request.

A minimal configuration entry looks like this:

```json
{
  "Finbuckle:MultiTenant:Stores:ConfigurationStore": {
    "Tenants": [
      {
        "Id": "93f330717e5d4f039cd05da312d559cc",
        "Identifier": "initech",
        "Name": "Initech"
      }
    ]
  }
}
```

See [Stores](Stores) for more information.

MultiTenant comes with a collection of strategies and store types that can be mixed and matched in various
ways.

`app.UseMultiTenant()`

This line configures the middleware which resolves the tenant using the registered strategies, stores, and other
settings. Be sure to call it before other middleware which will use per-tenant functionality, such as
`UseAuthentication()` or `UseAuthorization()` so those components see the resolved tenant. If the app uses
authentication, call these explicitly after `UseMultiTenant()`, otherwise `WebApplication` adds them before it. See
[Authentication and Authorization](AspNetCore#authentication-and-authorization).

## Basic Usage

With the services and middleware configured, use the `GetMultiTenantContext<TTenantInfo>` extension method to access the
current tenant's `TenantInfo`:

```csharp
var tenantInfo = HttpContext.GetMultiTenantContext<TenantInfo>().TenantInfo;

if (tenantInfo != null)
{
    var tenantId = tenantInfo.Id;
    var identifier = tenantInfo.Identifier;
    var name = tenantInfo.Name;
}
```

The type of the `TenantInfo` property depends on the type passed when calling `AddMultiTenant<TTenantInfo>` during
configuration. If the current tenant could not be determined then `TenantInfo` will be null.

The multi-tenant context and its typed `TenantInfo` are also available through the
`IMultiTenantContextAccessor<TTenantInfo>` interface via dependency injection.

See [Configuration and Usage](ConfigurationAndUsage) for more information.

## Advanced Usage

The library builds on this basic functionality to provide a variety of higher level features. See the documentation for
more details:

* [ASP.NET Core Integration](AspNetCore) — middleware options, bypassing, short-circuiting, `HttpContext` helpers
* [Per-tenant Options](Options)
* [Per-tenant Authentication](Authentication)
* [Entity Framework Core Data Isolation](EFCore)
* [ASP.NET Core Identity Data Isolation](Identity)

## Samples

A variety of sample projects are available in
the [samples](https://github.com/Finbuckle/Finbuckle.MultiTenant/tree/main/samples) directory.
