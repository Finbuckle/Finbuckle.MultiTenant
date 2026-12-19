# Tenant Strategy Sample

This sample shows how Finbuckle.MultiTenant works out which tenant a request is for. It's an ASP.NET Core Razor
Pages app that registers seven strategies in a chain, and every page shows what each strategy found.

## What it shows

- **The built-in ASP.NET Core strategies:** header, host, route and base path.
- **A custom strategy class** (`QueryStringStrategy`) that implements `IMultiTenantStrategy`.
- **A delegate strategy** that reads a cookie, for a little custom logic without a class.
- **A static strategy** as a fallback tenant.
- **How the chain runs.** Strategies run in the order they're registered. A strategy that finds no identifier is
  skipped. A strategy that finds an identifier no tenant has is also skipped, and the next strategy runs. Resolution
  stops at the first identifier that matches a tenant.
- **`Priority`.** Strategies run in descending priority order, and equal priorities run in registration order. The
  static strategy has a priority of -1000, so it always runs last.
- **`IgnoredIdentifiers`.** The app's own path segments, `api` and `route`, are ignored so the base path strategy
  doesn't look them up as tenants.
- **The `OnStrategyResolveCompleted` event.** The sample uses it, with `OnStoreResolveCompleted`, to build the strategy
  trace shown on every page.

## Run it

```bash
dotnet run --project samples/TenantStrategySample
```

Open `http://localhost:5184`. The sample has four tenants: `acme`, `globex`, `initech`, and `public`, the fallback.

The host strategy uses subdomains of `localhost`, such as `http://initech.localhost:5184`. Browsers and curl send
`*.localhost` to your own machine, so no hosts file changes are needed. The sample uses HTTP only, because the
development HTTPS certificate doesn't cover subdomains.

## Things to try

1. Open `/`. Only the static strategy finds an identifier, so the fallback tenant `public` is used.
2. Try the link for each strategy on the home page and compare the traces. Strategies after the winner show as
   "not run".
3. Select **Send X-Tenant: globex**. Links can't set headers, so the page sends it with `fetch` and shows the JSON
   response.
4. Open `initech.localhost:5184/globex`. Both the host and the base path find an identifier, and the host strategy
   wins because it runs first.
5. Open `/missing`. The base path strategy finds `missing`, no tenant has it, and the chain carries on to the fallback.
6. Open `/route/missing?tenant=acme`. The route value matches no tenant, the base path segment `route` is ignored, and
   the query string finds `acme`.
7. Set the cookie, then open `/globex`. The base path strategy runs before the cookie, so `globex` wins.

`TenantStrategySample.http` covers the header, host, query string, cookie, fall-through and fallback cases with the
JSON endpoint.

## How it's put together

- `Program.cs` registers the strategies in order, with a comment on each one, and seeds an in-memory store.
- `QueryStringStrategy.cs` is the custom strategy.
- `StrategyTrace.cs` handles the events and describes each strategy's result for the current request.
- `Pages/Shared/_StrategyTrace.cshtml` shows the current tenant and the trace on every page.
- `Pages/Index.cshtml` is the home page. Its route, `/{segment?}`, also lets base path URLs such as `/acme` reach it.
- `Pages/Route.cshtml` has `{__tenant__}` in its route, which is what the route strategy reads.

The claim, session and remote authentication callback strategies need authentication or session setup, so they're
not included. See the [strategies documentation](https://www.finbuckle.com/Docs/Strategies) for them, and
[TenantStoreSample](../TenantStoreSample/) for stores and caches.
