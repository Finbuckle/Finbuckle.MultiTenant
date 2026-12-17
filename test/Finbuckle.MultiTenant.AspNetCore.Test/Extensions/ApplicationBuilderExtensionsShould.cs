// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.AspNetCore.Extensions;
using Finbuckle.MultiTenant.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Finbuckle.MultiTenant.AspNetCore.Test.Extensions;

public class ApplicationBuilderExtensionsShould
{
    private static Task<IHost> StartHostAsync<TId>(Action<IServiceCollection> configureServices)
        where TId : IEquatable<TId>
        => new HostBuilder()
            .ConfigureWebHost(webBuilder => webBuilder
                .UseTestServer()
                .ConfigureServices(configureServices)
                .Configure(app => app.UseMultiTenant<TId>()))
            .StartAsync();

    [Fact]
    public async Task ThrowAtStartupWhenMultiTenantIsNotAdded()
    {
        var ex = await Assert.ThrowsAsync<MultiTenantException>(() =>
            StartHostAsync<string>(_ => { }));

        Assert.Contains("No MultiTenant services are registered for tenant ID type 'String'", ex.Message);
        Assert.Contains("AddMultiTenant<TTenantInfo, String>()", ex.Message);
    }

    [Fact]
    public async Task ThrowAtStartupWhenTenantIdTypeDoesNotMatch()
    {
        var ex = await Assert.ThrowsAsync<MultiTenantException>(() =>
            StartHostAsync<Guid>(services =>
                services.AddMultiTenant<TenantInfo, string>().WithHeaderStrategy().WithInMemoryStore()));

        Assert.Contains("No MultiTenant services are registered for tenant ID type 'Guid'", ex.Message);
        Assert.Contains("UseMultiTenant<TId>()", ex.Message);
    }

    [Fact]
    public async Task ThrowAtStartupWhenNoStoreIsRegistered()
    {
        var ex = await Assert.ThrowsAsync<MultiTenantException>(() =>
            StartHostAsync<string>(services =>
                services.AddMultiTenant<TenantInfo, string>().WithHeaderStrategy()));

        Assert.Contains("No tenant store is registered for 'TenantInfo' with tenant ID type 'String'", ex.Message);
    }

    [Fact]
    public async Task StartWhenServicesAndStoreAreRegistered()
    {
        using var host = await StartHostAsync<string>(services =>
            services.AddMultiTenant<TenantInfo, string>().WithHeaderStrategy().WithInMemoryStore());

        Assert.NotNull(host.Services.GetService<IMultiTenantStore<TenantInfo, string>>());
    }
}
