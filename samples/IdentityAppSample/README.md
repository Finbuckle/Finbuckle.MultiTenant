# Identity App Sample

This sample demonstrates a multi-tenant ASP.NET Core MVC application with ASP.NET Core Identity integration using Finbuckle.MultiTenant.

## Overview

The sample extends the default ASP.NET Core MVC template with Identity to support multi-tenancy. Each tenant has its own isolated set of users in a single shared database, demonstrating how to implement per-tenant authentication and user management.

## Features

- **Route Strategy**: Tenants are identified by the `__tenant__` route parameter (e.g., `/acme/Home/Index`)
- **Configuration Store**: Tenant configuration is loaded from `appsettings.json`
- **Per-Tenant Authentication**: `WithPerTenantAuthentication` keeps sign-ins separate per tenant, so a user signed in to one tenant is not signed in to another
- **Custom Tenant Info**: `AppTenantInfo` implements `ITenantInfo<string>` and adds a `Tier` property
- **Multi-Tenant Identity DbContext**: `MultiTenantIdentityDbContext` adds a `TenantId` column and query filters to the Identity entities so tenants share one database
- **Razor Pages Multi-Tenancy**: Identity UI pages automatically include tenant routing via `MultiTenantPageRouteModelConvention`
- **Database Seeding**: Sample users are automatically created for each tenant on startup

## Configuration

Two example tenants are defined in `appsettings.json`:

- **acme**: "Acme Inc." with VIP Customer status
  - Users: `harry@acme.com`, `larry@acme.com`, `moe@acme.com`
- **initech**: "Initech LLC" with Standard Customer status
  - Users: `alice@initech.com`, `bob@initech.com`

All seeded users have the password: `P@ssword1`

## Database

The application uses SQLite with a shared database file (`app_identity.db`). All tenants' Identity data lives in the same tables. `AppIdentityDbContext` derives from `MultiTenantIdentityDbContext`, which adds a `TenantId` column to the Identity entities, applies a query filter so each tenant sees only its own rows, and sets `TenantId` automatically when saving.

## Usage

Run the application and navigate to:

- `https://localhost:<port>/`

You'll see a selector in the upper right corner to choose a tenant (Acme Inc. or Initech LLC). After selecting a 
tenant, you can register or log in with the seeded users for that tenant. Notice that after logging in to a tenant, 
if you switch to another tenant you will not be logged in, demonstrating the per-tenant user authentication.
