# Tenant Store Sample

This sample shows how tenant storage works in Finbuckle.MultiTenant v11: one primary store, store caches in front of
it, and `TenantManager` as the API for reading and changing tenants. It's an ASP.NET Core Razor Pages app with a
matching set of JSON endpoints.

## What it shows

- **One primary store and ordered store caches.** Tenants are stored in SQLite through `EFCoreStore`. A memory cache
  (`WithMemoryCacheStoreCache`) and a distributed cache (`WithDistributedCacheStoreCache`) sit in front of it.
- **Read-through.** To resolve a tenant, the caches are checked in the order they were registered, then the primary
  store. Caches that missed are filled with the tenant that was found.
- **Writes clear the caches.** `AddAsync`, `UpdateAsync`, `RemoveAsync` and `RemoveByIdentifierAsync` change only the
  primary store, then remove the affected entries from every cache. `UpdateAsync` removes entries for both the old and
  the new identifier, so a renamed tenant isn't served under its old identifier.
- **`GetAllAsync` uses only the primary store** and never reads or fills the caches.
- **The `OnStoreCacheResolveCompleted` and `OnStoreResolveCompleted` events.** The sample uses them to record a
  resolution trace showing which cache or store answered each request.
- **Immutable tenants.** `AppTenantInfo` is a record. Updates pass a new instance to `UpdateAsync`.

## Run it

```bash
dotnet run --project samples/TenantStoreSample
```

The app creates `tenant_store.db` and adds three tenants (`acme`, `initech` and `globex`) the first time it runs.
Delete the file to start over.

The store caches are in memory, so restarting the app empties them.

## Things to try

1. Open `/` and follow a tenant link, for example `/acme`. The resolution trace shows both caches missing and
   `EFCoreStore` finding the tenant.
2. Reload the page. The memory cache now finds the tenant and nothing else is asked.
3. Select **clear from cache** next to the memory cache hit. On the reload the memory cache misses, the distributed
   cache finds the tenant, and the memory cache is filled again.
4. Open `/unknown`. Every cache and the store miss. Misses aren't cached.
5. In **Admin**, use **Inspect caches** on a tenant you've opened: both caches hold it. Edit the tenant and inspect
   again: both entries are gone until the tenant is next resolved.
6. Change a tenant's identifier. The old URL returns 404 right away, even if it was cached.
7. Delete a tenant with either `RemoveAsync(id)` or `RemoveByIdentifierAsync(identifier)`.

`TenantStoreSample.http` shows a cold read, a warm read and an unknown tenant with the JSON `whoami` endpoint.

## Upgrading from v10

| v10 | v11 |
| --- | --- |
| Several stores registered, checked in order (`ITenantResolver.Stores`) | One primary store (`ITenantResolver.Store`) and store caches (`ITenantResolver.StoreCaches`) |
| `WithDistributedCacheStore()` | `WithDistributedCacheStoreCache()` or `WithMemoryCacheStoreCache()` |
| Inject `IMultiTenantStore<TTenantInfo>` to read and change tenants | Inject `TenantManager<TTenantInfo, TId>` |
| `WithInMemoryStore(options => ...)` with initial tenants | `WithInMemoryStore()`, then add tenants with `TenantManager.AddAsync` |
| `RemoveAsync(identifier)` | `RemoveAsync(id)` or `RemoveByIdentifierAsync(identifier)` |

## How it's put together

- `Program.cs` registers the store caches and `EFCoreStore`, and seeds the tenants through `TenantManager` in
  `SampleHelper.cs`.
- `TenantStoreDbContext.cs` derives from `EFCoreStoreDbContext`, which maps the tenant and adds a unique index on
  `Identifier`.
- `ResolutionTrace.cs` handles the store cache and store events.
- `Pages/Tenant.cshtml` is the tenant page at `/{__tenant__}`, resolved by the route strategy.
- `Pages/Admin/` contains the admin pages at `/admin`. They have no `{__tenant__}` value, so no tenant is resolved.
  The cache inspector and the tenant page's **clear from cache** are the only code that uses a cache directly, to
  make the caches visible. App code should otherwise leave caches to `TenantManager`.
- `TenantStoreApi.cs` contains the JSON `whoami` endpoint.

To use Redis or another distributed cache, replace `AddDistributedMemoryCache()` in `Program.cs` with that cache's
registration.
