using Finbuckle.MultiTenant.EntityFrameworkCore.Stores;
using Microsoft.EntityFrameworkCore;

namespace TenantStoreSample;

/// <summary>
/// The primary tenant store's database. It holds the details of every tenant and is not itself multi-tenant.
/// The base class maps <c>Id</c> as the key and adds a unique index on <c>Identifier</c>. Override
/// <c>OnModelCreating</c> here to map any extra tenant properties that EF Core doesn't map by convention.
/// </summary>
public class TenantStoreDbContext(DbContextOptions<TenantStoreDbContext> options)
    : EFCoreStoreDbContext<AppTenantInfo, Guid>(options);
