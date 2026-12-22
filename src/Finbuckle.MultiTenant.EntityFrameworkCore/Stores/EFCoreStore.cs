// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using Finbuckle.MultiTenant.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Finbuckle.MultiTenant.EntityFrameworkCore.Stores;

/// <summary>
/// A multi-tenant store that uses Entity Framework Core for tenant storage.
/// </summary>
/// <typeparam name="TEFCoreStoreDbContext">The <see cref="EFCoreStoreDbContext{TTenantInfo, TId}"/> implementation type.</typeparam>
/// <typeparam name="TTenantInfo">The <see cref="ITenantInfo{TId}"/> implementation type.</typeparam>
/// <typeparam name="TId">The ID implementation type.</typeparam>
public class EFCoreStore<TEFCoreStoreDbContext, TTenantInfo, TId> : IMultiTenantStore<TTenantInfo, TId>
    where TEFCoreStoreDbContext : EFCoreStoreDbContext<TTenantInfo, TId>
    where TTenantInfo : class, ITenantInfo<TId>
    where TId : IEquatable<TId>
{
    // internal for testing
    internal readonly TEFCoreStoreDbContext dbContext;

    /// <summary>
    /// Initializes a new instance of EFCoreStore.
    /// </summary>
    /// <param name="dbContext">The <see cref="EFCoreStoreDbContext{TTenantInfo, TId}"/> instance.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="dbContext"/> is null.</exception>
    public EFCoreStore(TEFCoreStoreDbContext dbContext)
    {
        this.dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    /// <inheritdoc />
    public virtual async Task<TTenantInfo?> GetAsync(TId id, CancellationToken cancellationToken = default)
    {
        if (EqualityComparer<TId>.Default.Equals(id, default!))
            throw new ArgumentException("Tenant id cannot be the default value.", nameof(id));

        return await dbContext.TenantInfo.AsNoTracking()
            .Where(ti => ti.Id.Equals(id))
            .SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public virtual async Task<IEnumerable<TTenantInfo>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await dbContext.TenantInfo.AsNoTracking().ToListAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public virtual async Task<IEnumerable<TTenantInfo>> GetAllAsync(int take, int skip,
        CancellationToken cancellationToken = default)
    {
        // Order by the unique identifier so pages are stable and don't overlap.
        return await dbContext.TenantInfo.OrderBy(ti => ti.Identifier).Skip(skip).Take(take).AsNoTracking()
            .ToListAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public virtual async Task<TTenantInfo?> GetByIdentifierAsync(string identifier,
        CancellationToken cancellationToken = default)
    {
        return await dbContext.TenantInfo.AsNoTracking()
            .Where(ti => ti.Identifier == identifier)
            .SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public virtual async Task<bool> AddAsync(TTenantInfo tenantInfo, CancellationToken cancellationToken = default)
    {
        tenantInfo.EnsureValid();
        await dbContext.TenantInfo.AddAsync(tenantInfo, cancellationToken).ConfigureAwait(false);
        var result = await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false) > 0;
        dbContext.Entry(tenantInfo).State = EntityState.Detached;

        return result;
    }

    /// <inheritdoc />
    public virtual async Task<bool> RemoveAsync(TId id, CancellationToken cancellationToken = default)
    {
        if (EqualityComparer<TId>.Default.Equals(id, default!))
            throw new ArgumentException("Tenant id cannot be the default value.", nameof(id));

        var existing = await dbContext.TenantInfo
            .Where(ti => ti.Id.Equals(id))
            .SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false);

        if (existing is null)
        {
            return false;
        }

        dbContext.TenantInfo.Remove(existing);
        return await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false) > 0;
    }

    /// <inheritdoc />
    public virtual async Task<bool> RemoveByIdentifierAsync(string identifier, CancellationToken cancellationToken = default)
    {
        var existing = await dbContext.TenantInfo
            .Where(ti => ti.Identifier == identifier)
            .SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false);

        if (existing is null)
        {
            return false;
        }

        dbContext.TenantInfo.Remove(existing);
        return await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false) > 0;
    }

    /// <inheritdoc />
    public virtual async Task<bool> UpdateAsync(TTenantInfo tenantInfo, CancellationToken cancellationToken = default)
    {
        tenantInfo.EnsureValid();
        dbContext.TenantInfo.Update(tenantInfo);
        var result = await dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false) > 0;
        dbContext.Entry(tenantInfo).State = EntityState.Detached;
        return result;
    }
}
