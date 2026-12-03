// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.AspNetCore.Extensions;
using Finbuckle.MultiTenant.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Finbuckle.MultiTenant.AspNetCore.Test.Extensions;

public class HttpContextExtensionShould
{
    [Fact]
    public void GetExistingTenantContext()
    {
        var ti = new TenantInfo { Id = "test", Identifier = "test" };

        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo, string>();
        var sp = services.BuildServiceProvider();
        sp.BeginTenantScope(ti);

        var httpContext = new DefaultHttpContext();
        httpContext.RequestServices = sp;

        var returnedMtc = httpContext.GetTenantContext<TenantInfo, string>();

        Assert.Same(sp.GetRequiredService<ITenantContext<TenantInfo, string>>(), returnedMtc);
    }

    [Fact]
    public void GetExistingNonGenericTenantContext()
    {
        var ti = new TenantInfo { Id = "test", Identifier = "test" };

        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo, string>();
        var sp = services.BuildServiceProvider();
        sp.BeginTenantScope(ti);

        var httpContext = new DefaultHttpContext();
        httpContext.RequestServices = sp;

        var returnedMtc = httpContext.TenantContext<string>();

        Assert.Same(sp.GetRequiredService<ITenantContext<TenantInfo, string>>(), returnedMtc);
    }

    [Fact]
    public void GetEmptyTenantContextIfNoneSet()
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo, string>();
        var sp = services.BuildServiceProvider();
        sp.BeginTenantScope();

        var httpContext = new DefaultHttpContext();
        httpContext.RequestServices = sp;

        var returnedMtc = httpContext.GetTenantContext<TenantInfo, string>();

        Assert.False(returnedMtc.IsResolved);
        Assert.Null(returnedMtc.TenantInfo);
    }

    [Fact]
    public void ReturnTenantInfo()
    {
        var ti = new TenantInfo { Id = "test", Identifier = "test" };

        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo, string>();
        var sp = services.BuildServiceProvider();
        sp.BeginTenantScope(ti);

        var httpContext = new DefaultHttpContext();
        httpContext.RequestServices = sp;

        var returnedTi = httpContext.GetTenantInfo<TenantInfo, string>();

        Assert.Equal(ti, returnedTi);
    }

    [Fact]
    public void ReturnNullTenantInfoIfNoTenantInfo()
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo, string>();
        var sp = services.BuildServiceProvider();
        sp.BeginTenantScope();

        var httpContext = new DefaultHttpContext();
        httpContext.RequestServices = sp;

        var returnedTi = httpContext.GetTenantInfo<TenantInfo, string>();

        Assert.Null(returnedTi);
    }

 

    [Fact]
    public void SetTenantInfo()
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo, string>();
        var sp = services.BuildServiceProvider();

        var httpContext = new DefaultHttpContext();
        httpContext.RequestServices = sp;
        var itemsDict = new Dictionary<object, object?>();
        httpContext.Items = itemsDict;
        var context = httpContext;
        sp.BeginTenantScope();

        var ti2 = new TenantInfo { Id = "tenant2", Identifier = "tenant2" };
        context.SetTenantInfo<TenantInfo, string>(ti2);
        var ti = context.GetTenantInfo<TenantInfo, string>();

        Assert.Equal(ti2, ti);
    }

    [Fact]
    public void TrySetTenantInfoDoesNotReplaceExistingTenant()
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo, string>();
        var sp = services.BuildServiceProvider();
        sp.BeginTenantScope();

        var httpContext = new DefaultHttpContext();
        httpContext.RequestServices = sp;
        var first = new TenantInfo { Id = "first", Identifier = "first" };
        var second = new TenantInfo { Id = "second", Identifier = "second" };

        httpContext.TrySetTenantInfo<TenantInfo, string>(first);
        httpContext.TrySetTenantInfo<TenantInfo, string>(second);

        Assert.Same(first, httpContext.GetTenantInfo<TenantInfo, string>());
    }
}
