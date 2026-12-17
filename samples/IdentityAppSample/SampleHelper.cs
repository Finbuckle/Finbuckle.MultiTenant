using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.EntityFrameworkCore;
using Finbuckle.MultiTenant.EntityFrameworkCore.Extensions;
using IdentitySampleApp.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace IdentitySampleApp;

public abstract class SampleHelper
{
    private static readonly Dictionary<string, List<IdentityUser>> _tenantUsers = new()
    {
        ["initech"] =
        [
            new IdentityUser { UserName = "alice@initech.com", Email = "alice@initech.com" },
            new IdentityUser { UserName = "bob@initech.com", Email = "bob@initech.com" }
        ],
        ["acme"] =
        [
            new IdentityUser { UserName = "harry@acme.com", Email = "harry@acme.com" },
            new IdentityUser { UserName = "larry@acme.com", Email = "larry@acme.com" },
            new IdentityUser { UserName = "moe@acme.com", Email = "moe@acme.com" }
        ]
    };

    /// <summary>
    /// Set up the default tenant users for the sample.
    /// </summary>
    public static async Task SeedIdentityAsync(WebApplication app)
    {
        // TenantManager is a scoped service, so resolve it from a scope rather than the root provider.
        await using var managerScope = app.Services.CreateAsyncScope();
        var tenantManager = managerScope.ServiceProvider.GetRequiredService<TenantManager<AppTenantInfo, string>>();

        foreach (var tenant in await tenantManager.GetAllAsync())
        {
            await using var scope = app.Services.CreateAsyncScope();
            await using var db = MultiTenantDbContextExtensions.Create<AppIdentityDbContext, AppTenantInfo, string>(tenant, scope.ServiceProvider);
            await db.Database.EnsureCreatedAsync();
            var userStore = new UserStore<IdentityUser>(db);
            
            using var userManager = ActivatorUtilities.CreateInstance<UserManager<IdentityUser>>(scope.ServiceProvider, userStore);
            
            foreach(var user in _tenantUsers[tenant.Identifier])
            {
                var existingUser = await userManager.FindByEmailAsync(user.Email!);
                if (existingUser == null)
                {
                    user.EmailConfirmed = true;
                    var result = await userManager.CreateAsync(user, "P@ssword1");
                    if (!result.Succeeded)
                    {
                        throw new Exception($"Failed to create user {user.Email} for tenant {tenant.Identifier}: {string.Join(", ", result.Errors.Select(e => e.Description))}");
                    }
                }
            }
        }
    }
}
