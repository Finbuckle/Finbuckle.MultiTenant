# Samples

This folder contains simple examples of Finbuckle.MultiTenant and related packages in action.

## Available Samples

### [Web API Sample](WebApiSample/)

A minimal multi-tenant Web API demonstrating the base path strategy and in-memory tenant store. The weather forecast endpoint returns localized summaries based on each tenant's preferred language.

**Key Features:**
- Base path strategy for tenant identification
- In-memory tenant store
- Custom tenant properties
- Localized content per tenant

### [Identity Sample App](IdentityAppSample/)

An ASP.NET Core MVC application with ASP.NET Core Identity integration showing per-tenant authentication and user management. Each tenant's users are isolated within a single shared database.

**Key Features:**
- Route strategy with tenant parameter
- Configuration store from appsettings.json
- Per-tenant authentication and Identity DbContext
- Multi-tenant Razor Pages
- Automatic database seeding

### [Tenant Store Sample](TenantStoreSample/)

A Razor Pages app showing how tenant storage works in v11: an EF Core primary store with a memory cache and a distributed cache in front of it, managed through `TenantManager`. Each tenant page shows which cache or store found the tenant.

**Key Features:**
- Route strategy with tenant parameter
- EF Core primary store (SQLite)
- Memory and distributed store caches with read-through and invalidation after writes
- Tenant admin pages using `TenantManager`
- Store cache and store resolution events

### [Tenant Strategy Sample](TenantStrategySample/)

A Razor Pages app showing how the tenant is determined for each request: seven strategies in a chain, with a trace on every page showing what each strategy found and which one won.

**Key Features:**
- Header, host, route and base path strategies
- A custom `IMultiTenantStrategy` and a delegate strategy
- Static strategy as a fallback tenant
- Strategy order, priority, fall-through and ignored identifiers
- Strategy resolution events
