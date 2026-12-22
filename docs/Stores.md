# MultiTenant Stores

A MultiTenant store is responsible for retrieving tenant information after a
[MultiTenant strategy](Strategies) determines a tenant identifier. The retrieved `ITenantInfo` object becomes the
current tenant information for the app.

Tenant storage has three parts:

- A single primary store registered as `IMultiTenantStore<TTenantInfo, TId>`.
- Zero or more store caches registered as `IMultiTenantStoreCache<TTenantInfo, TId>`.
- `TenantManager<TTenantInfo, TId>`, which is the runtime API that coordinates reads, writes, cache read-through, and cache
  invalidation.

During tenant resolution, each strategy can produce an identifier. For that identifier, `TenantManager<TTenantInfo, TId>`
checks store caches in registration order before querying the primary store. If a later cache or the primary store
returns a tenant, earlier caches that missed are populated. This means faster caches can sit in front of durable stores
without each app needing to implement its own cache coordination.

See the [tenant store sample project](https://github.com/Finbuckle/Finbuckle.MultiTenant/tree/main/samples/TenantStoreSample)
for an app that puts a memory cache and a distributed cache in front of an EF Core store, manages tenants through
`TenantManager<TTenantInfo, TId>`, and shows which cache or store found the tenant for each request.

Writes are deliberately simpler: they go only to the primary store. After a successful add, update, or remove,
`TenantManager<TTenantInfo, TId>` invalidates the affected entries in every configured cache and does not immediately refill
them. The next read repopulates caches through the normal read-through path. `GetAllAsync` is also primary-store only,
so listing tenants does not populate or depend on caches.

MultiTenant includes several built-in stores and store caches. Custom primary stores implement
`IMultiTenantStore<TTenantInfo, TId>`, while custom store caches implement `IMultiTenantStoreCache<TTenantInfo, TId>`.

> MultiTenant stores support custom `ITenantInfo` implementations, but complex implementations may require special
> handling. For best results ensure the type works well with the underlying store approach—for example, that it can be
> serialized from JSON for the configuration store if using JSON file configuration sources. The examples in this
> documentation use the `TenantInfo` basic implementation.

The `HttpStore`, `HttpRemoteStore`, and `DistributedCacheStoreCache` create tenant instances with `System.Text.Json`. A
constructor-only tenant info type works with them when it has exactly one public constructor whose parameter names
match its property names (for example a primary constructor, as in the
[tenant info contract](CoreConcepts#tenant-info-contract) example). If the type has more than one public constructor,
mark the one to use with `[JsonConstructor]`; otherwise deserialization throws a `NotSupportedException`.

## TenantManager

`TenantManager<TTenantInfo, TId>` is the main API for reading and writing tenant information at runtime. App code should
inject `TenantManager<TTenantInfo, TId>` rather than injecting `IMultiTenantStore<TTenantInfo, TId>` directly. Direct store access
bypasses cache read-through, cache invalidation, and the basic validation, logging, and error handling that
`TenantManager<TTenantInfo, TId>` provides.

```csharp
// Checks store caches first, then the primary store.
var tenant = await tenantManager.GetByIdentifierAsync("initech");

// GetAsync uses the tenant id.
tenant = await tenantManager.GetAsync("initech-id");

// Writes go to the primary store and invalidate affected cache entries.
await tenantManager.AddAsync(new TenantInfo { Id = "lol-id", Identifier = "lol" });
// Tenants are updated by passing a new instance; the library never mutates a tenant instance.
await tenantManager.UpdateAsync(new TenantInfo { Id = tenant.Id, Identifier = "initech-new" });

// RemoveAsync uses the tenant id. Use RemoveByIdentifierAsync for identifiers.
await tenantManager.RemoveAsync("lol-id");
await tenantManager.RemoveByIdentifierAsync("initech-new");

// Always queries the primary store and does not populate caches.
var tenants = await tenantManager.GetAllAsync();
```

## Store and Cache Interfaces

If the provided MultiTenant stores are not suitable then a custom primary store can be created by
implementing `IMultiTenantStore<TTenantInfo, TId>`. The library will set the type parameter `TTenantInfo` to match the type
parameter passed to `AddMultiTenant<TTenantInfo, TId>` at compile time. The interface defines `AddAsync`, `UpdateAsync`,
`RemoveAsync`, `RemoveByIdentifierAsync`, `GetByIdentifierAsync`, `GetAsync`, and `GetAllAsync` methods.
`RemoveAsync` and `GetAsync` use the tenant id. `RemoveByIdentifierAsync` and `GetByIdentifierAsync` use the tenant
identifier. `GetByIdentifierAsync` and `GetAsync` should return null if there is no suitable tenant match.

A custom implementation of `IMultiTenantStore<TTenantInfo, TId>` can be registered by calling `WithStore<TStore>`
after `AddMultiTenant<TTenantInfo, TId>` in the `ConfigureServices` method of the `Startup` class. `WithStore<TStore>` uses
dependency injection along with any passed parameters to construct the implementation instance. Alternative overloads
accept a service lifetime, a factory method, and/or other parameters for more customization. Only one primary store can
be configured.

> Custom store and cache implementations can keep basic validation, logging, and exception handling minimal.
> `TenantManager<TTenantInfo, TId>` handles those concerns consistently at runtime, along with cache read-through and
> invalidation.

```csharp
// register a custom store with the templated method
builder.Services.AddMultiTenant<TenantInfo, string>()
    .WithStore<MyStore>(ServiceLifetime.Singleton, myParam1, myParam2)...

// or register a custom store with the non-templated method which accepts a factory method
builder.Services.AddMultiTenant<TenantInfo, string>()
    .WithStore(ServiceLifetime.Singleton, sp => new MyStore())...
```

Custom store caches implement `IMultiTenantStoreCache<TTenantInfo, TId>` and are registered with `WithStoreCache<TCache>`.
Caches are checked in registration order before the primary store. Caches are maintained by `TenantManager` through
read-through population and invalidation after successful primary-store writes. Cache implementations should be treated
as read-only by app code; `TenantManager<TTenantInfo, TId>` is responsible for calling `SetAsync`, `RemoveAsync`, and
`RemoveByIdentifierAsync`.

## Using Store Caches

Multiple store caches can be used, and for each strategy returning a non-null identifier the caches are checked in the
order registered before the primary store. Keep in mind that if multiple strategies are used it is possible for a cache
or primary store to be checked multiple times during tenant resolution.

When a later cache or the primary store returns a tenant, any earlier caches that missed are populated with the tenant.
Each cache uses its own configured cache entry options when storing the tenant. `GetAllAsync` always queries the primary
store and does not populate caches.

Writes are performed against the primary store only. After a successful `AddAsync`, `UpdateAsync`, `RemoveAsync`, or
`RemoveByIdentifierAsync`, `TenantManager<TTenantInfo, TId>` invalidates affected entries from every configured cache and
does not immediately refill them. `UpdateAsync` invalidates both the previous tenant keys and the new tenant keys, so an
identifier change does not leave stale cache entries behind.

## Getting All Tenants from Store

If implemented, `GetAllAsync` will return an `IEnumerable<TTenantInfo, TId>` listing of all tenants in the store.
Currently `InMemoryStore`, `ConfigurationStore`, and `EFCoreStore` implement `GetAllAsync`.

### Pagination of GetAllAsync

An overload to `GetAllAsync(int take, int skip)` exists to optionally allow take and skip parameters for pagination
support if needed when iterating through a large number of tenants or retrieving from a remote source.

## In-Memory Store

> NuGet package: Finbuckle.MultiTenant

Uses a lock-protected `Dictionary<string, TenantInfo>` as the underlying store. See the
[web api sample project](https://github.com/Finbuckle/Finbuckle.MultiTenant/tree/main/samples) for an example of 
using the in-memory store.

Configure an empty store by calling `WithInMemoryStore` after `AddMultiTenant<TTenantInfo, TId>`. Tenant identifier
matching is always case-insensitive. Add initial tenants through `TenantManager<TTenantInfo, TId>` after the service
provider is built and before the application begins handling requests:

```csharp
builder.Services.AddMultiTenant<TenantInfo, string>()
    .WithInMemoryStore();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var tenantManager = scope.ServiceProvider.GetRequiredService<TenantManager<TenantInfo>>();
    await tenantManager.AddAsync(new TenantInfo { Id = "initech-id", Identifier = "initech" });
    await tenantManager.AddAsync(new TenantInfo { Id = "lol-id", Identifier = "lol" });
}
```

## Configuration Store

> NuGet package: Finbuckle.MultiTenant

Uses an
app's [configuration](https://docs.microsoft.com/en-us/aspnet/core/fundamentals/configuration/) as
the underlying store. See
the [multi-tenant Identity sample project](https://github.com/Finbuckle/Finbuckle.MultiTenant/tree/main/samples) for
an example of using this store with `appsettings.json`.

This store is case-insensitive when retrieving tenant information by tenant identifier.

This store is read-only and calls to `AddAsync`, `UpdateAsync`, `RemoveAsync`, and `RemoveByIdentifierAsync` will throw
a `NotImplementedException`. However, if the app is configured to reload its configuration if the source changes,
e.g. `appsettings.json` is updated, then the MultiTenant store will reflect the change.

Configure by calling `WithConfigurationStore` after `AddMultiTenant<TTenantInfo, TId>`. By default, it will use the root
configuration object and search for a section named "Finbuckle:MultiTenant:Stores:ConfigurationStore". An overload
of `WithConfigurationStore` allows for a different base
configuration object or section name if needed.

```csharp
// register to use the default root configuration and section name.
builder.Services.AddMultiTenant<TenantInfo, string>()
    .WithConfigurationStore()...
    
// or use a different configuration object and section name
builder.Services.AddMultiTenant<TenantInfo, string>()
    .WithConfigurationStore(builder.Configuration, "MyApp:Tenants")...
```

The configuration section should use this JSON format shown below. Any fields in the `Defaults` section will be
automatically copied into each tenant unless the tenant specifies its own value (collections are the exception; see
[how defaults and tenant values combine](#how-defaults-and-tenant-values-combine)). For a custom implementation
of `TenantInfo` properties are mapped from the JSON automatically.

Each tenant is created with the standard configuration binder from the tenant's own keys overlaid on the `Defaults`
section, so the tenant info type may have settable properties (`set` or `init`, public or non-public) **or** a single
public constructor whose parameter names match the configuration keys (constructor-only immutable types work without
any extra code). If the binder cannot construct the type (for example it has several parameterized constructors), a
`MultiTenantException` is thrown at startup explaining the problem. In that case pass a factory that receives the merged
configuration for a single tenant:

```csharp
builder.Services.AddMultiTenant<AppTenantInfo, string>()
    .WithConfigurationStore(builder.Configuration, "Finbuckle:MultiTenant:Stores:ConfigurationStore",
        config => new AppTenantInfo(config["Id"]!, config["Identifier"]!, config["ConnectionString"]));
```

The singleton store retains the factory and invokes it for each tenant during initialization and configuration
reloads. The factory must support concurrent calls. Avoid capturing scoped services or unsynchronized mutable state.
Read the supplied configuration during the call and return a fully constructed tenant with stable identity values;
the configuration is disposed after the factory returns and must not be retained for ongoing use.

```json
{
  "Finbuckle:MultiTenant:Stores:ConfigurationStore": {
    "Defaults": {
      "ConnectionString": "default_connection_string"
    },
    "Tenants": [
      {
        "Id": "unique-id-0ff4daf",
        "Identifier": "tenant-1",
        "Name": "Tenant 1 Company Name",
        "ACustomProperty": "VIP Customer"
      },
      {
        "Id": "unique-id-ao41n44",
        "Identifier": "tenant-2",
        "Name": "Name of Tenant 2",
        "ConnectionString": "tenant_specific_connection_string"
      }
    ]
  }
}
```

### How defaults and tenant values combine

Each tenant's own section is layered over the `Defaults` section, the same way later .NET configuration sources
override earlier ones, and the tenant info instance is then created from the result. This applies both to the standard
binder and to a factory:

* Scalar values in the tenant section replace the value from `Defaults`.
* Dictionary entries are merged by key, with tenant keys replacing matching default keys.
* Collection (list or array) entries are **overlaid by index**, not appended. `"Tags": ["a", "b"]` in `Defaults` and
  `"Tags": ["c"]` in a tenant gives that tenant `["c", "b"]`; a tenant with three tags replaces both defaults and adds
  one. To give a tenant its own collection rather than one combined with the defaults, leave the property out of
  `Defaults`.

Because the standard binder creates the instance through its constructor, property initializers run first:

* A scalar property initializer acts as a fallback: `public string Plan { get; set; } = "free";` stays `"free"` unless
  `Defaults` or the tenant sets it.
* A list property initializer is **added to**, not replaced: with `public List<string> Tags { get; set; } = ["seed"];`
  the configured tags are appended after `"seed"`. Put fallback collection values in `Defaults` instead of an
  initializer.

## EFCore Store

> NuGet package: Finbuckle.MultiTenant.EntityFrameworkCore

Uses an Entity Framework Core database context as the backing store.

Case sensitivity is determined by the underlying EF Core database provider.

The paged `GetAllAsync(take, skip)` returns tenants ordered by identifier, so consecutive pages don't overlap.

EF Core does not map getter-only properties by convention. `Id` and `Identifier` are mapped by `EFCoreStoreDbContext`,
but any additional properties of a constructor-only tenant info type must be mapped explicitly, for example with
`modelBuilder.Entity<AppTenantInfo>().Property(t => t.Name)` in `OnModelCreating`.

The database context must derive from `EFCoreStoreDbContext`. The `EFCoreStore` carefully avoids tracking issues by 
using no-tracking queries and detaching entities after store operations. If your app uses the
`EFCoreStoreDbContext` directly it should be aware of these issues.

This database context is not itself multi-tenant, but rather contains the details of all tenants.
It will often be a standalone database separate from any tenant database(s) and will have its own connection string.

Configure by calling `WithEFCoreStore<TEFCoreStoreDbContext,TenantInfo>` after `AddMultiTenant<TTenantInfo, TId>` and
provide types for the store's database context generic parameter:

```csharp
// configure dbcontext `MultiTenantStoreDbContext`, which derives from `EFCoreStoreDbContext`
builder.Services.AddMultiTenant<TenantInfo, string>()
    .WithEFCoreStore<MultiTenantStoreDbContext,TenantInfo>()...
```

## Http Store

> NuGet package: Finbuckle.MultiTenant

Sends the tenant identifier, provided by the multi-tenant strategy, to an http or https endpoint and creates the tenant
from the JSON response. Whether the identifier is case-sensitive depends on the remote server.

Configure by calling `WithHttpStore` after `AddMultiTenant<TTenantInfo, TId>` with an endpoint template. The tenant
identifier replaces `{__tenant__}` in the template, or is appended as the last path segment if the template does not
contain it. An `ArgumentException` is thrown when the store is created if the template is not a valid http or https uri.

```csharp
// append the identifier to the provided url
builder.Services.AddMultiTenant<TenantInfo, string>()
    .WithHttpStore("https://remoteserver.com/")...

// or template the identifier into a custom location
builder.Services.AddMultiTenant<TenantInfo, string>()
    .WithHttpStore("https://remoteserver.com/{__tenant__}/getinfo")...

// or configure the underlying `HttpClient`
builder.Services.AddMultiTenant<TenantInfo, string>()
    .WithHttpStore("https://remoteserver.com/", httpClientBuilder =>
    {
        httpClientBuilder.AddHttpMessageHandler<MyCustomHeaderHandler>();
        httpClientBuilder.ConfigureHttpClient(client => client.Timeout = TimeSpan.FromSeconds(10));
    })...

// or use custom JSON serializer options
builder.Services.AddMultiTenant<TenantInfo, string>()
    .WithHttpStore("https://remoteserver.com/", serializerOptions: myJsonSerializerOptions)...
```

The identifier is escaped, so characters such as `/`, `?`, and `#` are sent as part of the identifier. If the identifier
cannot be used in the uri, such as `.` or `..`, no request is sent and the tenant is not found.

The endpoint should respond with:

- A successful status code and a JSON body with `Id` and `Identifier` properties if the tenant is found. Other properties
  of the type passed to `AddMultiTenant<TTenantInfo, TId>` are also mapped. The
  [System.Text.Json web defaults](https://learn.microsoft.com/dotnet/standard/serialization/system-text-json/configure-options#web-defaults-for-jsonserializeroptions)
  are used unless other options are provided.
- A 404 status code if the tenant is not found.

Any other status code throws an `HttpRequestException`. `TenantManager<TTenantInfo, TId>` logs the exception as an error
and treats the tenant as not found.

`GetAllAsync` requests the endpoint without the identifier, for example `https://remoteserver.com/`, and expects a JSON
array. It throws a `NotImplementedException` if the endpoint returns a 404 status code or if the identifier is not the
last path segment of the template. The `GetAllAsync` overload with paging and `GetAsync` are not implemented.

This store is read-only and calls to `AddAsync`, `UpdateAsync`, `RemoveAsync`, and `RemoveByIdentifierAsync` will throw
a `NotImplementedException`.

### Migrating from Http Remote Store

Replace `WithHttpRemoteStore` with `WithHttpStore`. The endpoint template and the `HttpClient` configuration action are the
same. Also check the following:

- Status codes other than 404 throw instead of returning no tenant. This matters only if your code calls the store
  directly, because `TenantManager<TTenantInfo, TId>` handles the exception.
- An identifier that contains `/` is sent as one escaped path segment.
- `JsonSerializerOptions` must be passed to `WithHttpStore`. They are not read from dependency injection, and
  `HttpRemoteStoreClient` is not used.
- `GetAllAsync` requires the identifier to be the last path segment of the template.

## Http Remote Store

> NuGet package: Finbuckle.MultiTenant

> For new apps use the [Http Store](#http-store), which has a simpler design and reports remote server errors.

Sends the tenant identifier, provided by the multi-tenant strategy, to an http(s) endpoint to get a `TenantInfo` object
in return.

This store is usually case-insensitive when retrieving tenant information by tenant identifier, but the remote server
might be more restrictive.

Make sure the tenant info type will support basic JSON serialization and deserialization via `System.Text.Json`.
This store will attempt to deserialize the tenant using
the [System.Text.Json web defaults](https://docs.microsoft.com/en-us/dotnet/standard/serialization/system-text-json-configure-options?pivots=dotnet-6-0#web-defaults-for-jsonserializeroptions).

For a successful request, the store expects a 200 response code and a json body with properties `Id` and `Identifier`.
Any additional properties supported by the type passed to `AddMultiTenant<TTenantInfo, TId>` will also be mapped.

Any non-200 response code results in a null `TenantInfo`.

This store is read-only and calls to `AddAsync`, `UpdateAsync`, `RemoveAsync`, and `RemoveByIdentifierAsync` will throw
a `NotImplementedException`.

Configure by calling `WithHttpRemoteStore` after `AddMultiTenant<TTenantInfo, TId>` uri template string must be passed to the
method. At runtime the tenant identifier will replace the substring `{__tenant__}` in the uri template. If the template
provided does not contain `{__tenant__}`, the identifier is appended to the template. An overload
of `WithHttpRemoteStore` allows for a lambda function to further configure the internal `HttpClient`:

```csharp
// append the identifier to the provided url
builder.Services.AddMultiTenant<TenantInfo, string>()
    .WithHttpRemoteStore("https://remoteserver.com/")...

// or template the identifier into a custom location
builder.Services.AddMultiTenant<TenantInfo, string>()
    .WithHttpRemoteStore("https://remoteserver.com/{__tenant__}/getinfo")...

// or modify the underlying `HttpClient` with a custom message handler and settings
builder.Services.AddMultiTenant<TenantInfo, string>()
    .WithHttpRemoteStore("https://remoteserver.com/", httpClientBuilder =>
    {
        httpClientBuilder.AddHttpMessageHandler<MyCustomHeaderHandler>();
        
        httpClientBuilder.ConfigureHttpClient( client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
        });
    });
 
// or add Polly support
// via https://www.hanselman.com/blog/AddingResilienceAndTransientFaultHandlingToYourNETCoreHttpClientWithPolly.aspx
builder.Services.AddMultiTenant<TenantInfo, string>()
    .WithHttpRemoteStore("https://remoteserver.com/", httpClientBuilder =>
    {
        httpClientBuilder.AddTransientHttpErrorPolicy(policyBuilder => policyBuilder.RetryAsync(2));
    });
```

## Distributed Cache Store Cache

> NuGet package: Finbuckle.MultiTenant

Uses the [distributed cache](https://docs.microsoft.com/en-us/aspnet/core/performance/caching/distributed)
mechanism. The distributed cache can use Redis, SQL Server, NCache, or an in-memory (for testing purposes)
implementation. Configure expiration with `DistributedCacheEntryOptions`.
Make sure the tenant info type will support basic JSON serialization and deserialization via `System.Text.Json`.
This cache serializes and deserializes the tenant with the default `System.Text.Json` options.

The tenant identifier is part of the cache key, so case sensitivity is determined by how the cache implementation
compares keys. The in-memory and Redis caches compare keys exactly: a lookup whose casing differs from the stored
`Identifier` misses the cache and is answered by the next cache or the primary store.

Each tenant info instance is actually cached twice, once using the Tenant ID as the key and another using the Tenant
Identifier as the key. `TenantManager` keeps these dual cache entries synced through read-through population and
invalidation.

Configure by calling `WithDistributedCacheStoreCache` after `AddMultiTenant<TTenantInfo, TId>`.

```csharp
// use the default cache entry configuration.
services.AddMultiTenant<TenantInfo, string>()
        .WithDistributedCacheStoreCache()
        .WithConfigurationStore()...

// or set a 5 minute sliding expiration.
services.AddMultiTenant<TenantInfo, string>()
        .WithDistributedCacheStoreCache(options => options.SlidingExpiration = TimeSpan.FromMinutes(5))
        .WithConfigurationStore();
```

## Memory Cache Store Cache

> NuGet package: Finbuckle.MultiTenant

Uses the standard .NET `IMemoryCache` as a tenant store cache. Configure expiration with
`MemoryCacheEntryOptions`.

Cache keys include the tenant identifier and are compared exactly, so lookups are case-sensitive: a lookup whose casing
differs from the stored `Identifier` misses the cache and is answered by the next cache or the primary store.

```csharp
services.AddMultiTenant<TenantInfo, string>()
    .WithMemoryCacheStoreCache(options => options.SlidingExpiration = TimeSpan.FromMinutes(5))
    .WithConfigurationStore();
```

## Echo Store

> NuGet package: Finbuckle.MultiTenant

The Echo Store serves as a simple, read-only store that directly returns a new tenant instance based on the given
identifier
without any additional settings. It's particularly suited for applications that require a simple, immediate method for
tenant identification without the need for persistence, such as during testing phases or in environments where tenant
information is static and predefined elsewhere.

This store is read-only and calls to `AddAsync`, `UpdateAsync`, `RemoveAsync`, and `RemoveByIdentifierAsync` will throw
a `NotImplementedException`. Because no stores are saved, a call to `GetAllAsync` will also throw an Exception.

Configure by calling `WithEchoStore` after `AddMultiTenant<TTenantInfo, TId>`. Because the store turns a resolved
string identifier into a tenant `Id` of type `TId`, you must supply a conversion delegate (there is no universal way to
convert a string to an arbitrary `TId`). For a `string` id this is simply `identifier => identifier`:

```csharp
services.AddMultiTenant<TenantInfo, string>()
    .WithEchoStore(identifier => identifier);
```

For a non-`string` id type, pass a parser, for example `.WithEchoStore(Guid.Parse)`. The reverse direction (turning an
`Id` back into an identifier for `GetAsync`) uses `Id.ToString()` automatically.

The store has to construct tenant instances itself. By default it does so by reflection, which requires `Id` and
`Identifier` to have a setter (`set` or `init`, public or non-public). For a constructor-only immutable tenant info type
the store throws a `MultiTenantException` explaining the problem; pass a factory instead:

```csharp
services.AddMultiTenant<AppTenantInfo, string>()
    .WithEchoStore(identifier => identifier, (id, identifier) => new AppTenantInfo(id, identifier));
```

The singleton store retains the factory and invokes it for each lookup. The factory must support concurrent calls.
Avoid capturing scoped services, such as a `DbContext`, or unsynchronized mutable state. Return a fully constructed
tenant whose `Id` and `Identifier` match the supplied values and remain stable.

## Important Considerations

- Store caches are queried in registration order for each strategy before the primary store. The first source to return
  a match wins.
- `ConfigurationStore`, `HttpStore`, `HttpRemoteStore`, and `EchoStore` are read-only. `AddAsync`, `UpdateAsync`,
  `RemoveAsync`, and `RemoveByIdentifierAsync` throw `NotImplementedException`.
- Store caches store each tenant twice (by `Id` and by `Identifier`). `TenantManager<TTenantInfo, TId>` keeps both entries
  in sync automatically when resolving tenants or invalidating caches after writes.
- `RemoveAsync` removes by tenant id. `RemoveByIdentifierAsync` removes by tenant identifier.
- Tenant ids must be non-default. `default(TId)` — `0`, `Guid.Empty`, or a null/whitespace `string` — is treated as
  *no tenant*: adding, updating, or caching such a tenant throws a `MultiTenantException`, and looking one up by a
  default id throws an `ArgumentException`.
- `GetAllAsync` is not implemented by all stores. Check individual store documentation before relying on it.
- Custom stores implementing `IMultiTenantStore<TTenantInfo, TId>` should avoid extensive logging or validation —
  `TenantManager<TTenantInfo, TId>` handles these consistently at runtime.
- Stores never mutate a tenant info instance, and the built-in stores key their lookups by the `Id`/`Identifier` values
  captured on add/update rather than by re-reading stored instances. `Id` never changes; `Identifier` may change only by
  passing a new instance to `UpdateAsync`, never in place on an instance a store already holds. See the
  [tenant info contract](CoreConcepts#tenant-info-contract).

## See Also

- [Configuration and Usage](ConfigurationAndUsage) — store registration
- [MultiTenant Strategies](Strategies) — identifiers to query stores with
- [Getting Started](GettingStarted) — quick start configuration
- [.NET Generic Host Integration](GenericHost) — using stores in non-web apps
