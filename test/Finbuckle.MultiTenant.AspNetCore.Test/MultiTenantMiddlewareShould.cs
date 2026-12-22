// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.AspNetCore.Extensions;
using Finbuckle.MultiTenant.AspNetCore.Options;
using Finbuckle.MultiTenant.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace Finbuckle.MultiTenant.AspNetCore.Test;

public class MultiTenantMiddlewareShould
{
    private static MultiTenantMiddleware<string> CreateMiddleware(RequestDelegate next,
        BypassWhenOptions? bypassOptions = null,
        ShortCircuitWhenOptions<string>? shortCircuitOptions = null)
        => new(next,
            MsOptions.Create(bypassOptions ?? new BypassWhenOptions()),
            MsOptions.Create(shortCircuitOptions ?? new ShortCircuitWhenOptions<string>()));

    // In a host, TenantScopeStartupFilter begins the ambient scope at the start of the request pipeline.
    // These tests invoke the middleware directly, so begin the scope here instead.
    private static Task InvokeMiddleware(MultiTenantMiddleware<string> mw, HttpContext context, IServiceProvider sp)
    {
        sp.BeginTenantScope();
        return mw.Invoke(context,
            sp.GetRequiredService<ITenantContext<string>>(),
            sp.GetRequiredService<ITenantResolver<string>>(),
            sp.GetRequiredService<ITenantScopeProvider>());
    }

    [Fact]
    public async Task ResolveGuidTenantAndExposeViaGetTenantInfo()
    {
        var tenantId = Guid.NewGuid();
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo<Guid>, Guid>().WithStaticStrategy("initech").WithInMemoryStore();
        var sp = services.BuildServiceProvider();
        await sp.GetRequiredService<IMultiTenantStore<TenantInfo<Guid>, Guid>>()
            .AddAsync(new TenantInfo<Guid> { Id = tenantId, Identifier = "initech" });

        var context = new DefaultHttpContext { RequestServices = sp };

        // The ambient scope established by the middleware flows into the pipeline (the next delegate),
        // so read the tenant there via the HttpContext extension.
        TenantInfo<Guid>? observed = null;
        var mw = new MultiTenantMiddleware<Guid>(ctx =>
            {
                observed = ctx.GetTenantInfo<TenantInfo<Guid>, Guid>();
                return Task.CompletedTask;
            },
            MsOptions.Create(new BypassWhenOptions()),
            MsOptions.Create(new ShortCircuitWhenOptions<Guid>()));

        sp.BeginTenantScope();
        await mw.Invoke(context,
            sp.GetRequiredService<ITenantContext<Guid>>(),
            sp.GetRequiredService<ITenantResolver<Guid>>(),
            sp.GetRequiredService<ITenantScopeProvider>());

        Assert.NotNull(observed);
        Assert.Equal(tenantId, observed.Id);
        Assert.Equal("initech", observed.Identifier);
    }

    [Fact]
    public async Task ResolveTenantContextIfTenantFound()
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo, string>().WithStaticStrategy("initech").WithInMemoryStore();
        var sp = services.BuildServiceProvider();
        var store = sp.GetRequiredService<IMultiTenantStore<TenantInfo,string>>();
        await store.AddAsync(new TenantInfo { Id = "initech", Identifier = "initech" });

        var context = new DefaultHttpContext();
        context.RequestServices = sp;

        var itemsDict = new Dictionary<object, object?>();
        context.Items = itemsDict;

        ITenantInfo<string>? observedTenant = null;
        var mw = CreateMiddleware(_ =>
        {
            observedTenant = sp.GetRequiredService<ITenantContext<TenantInfo,string>>().TenantInfo;
            return Task.CompletedTask;
        });

        await InvokeMiddleware(mw, context, sp);

        Assert.NotNull(observedTenant);
        Assert.Equal("initech", observedTenant.Id);
    }

    [Fact]
    public async Task NotShortCircuitIfTenantFound()
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo,string>().WithStaticStrategy("initech").WithInMemoryStore();
        var sp = services.BuildServiceProvider();
        var store = sp.GetRequiredService<IMultiTenantStore<TenantInfo,string>>();
        await store.AddAsync(new TenantInfo { Id = "initech", Identifier = "initech" });

        var context = new DefaultHttpContext();
        context.RequestServices = sp;

        var itemsDict = new Dictionary<object, object?>();
        context.Items = itemsDict;

        var calledNext = false;
        var resolvedInPredicate = false;
        ITenantInfo<string>? observedTenant = null;
        var mw = CreateMiddleware(
            _ =>
            {
                calledNext = true;
                observedTenant = sp.GetRequiredService<ITenantContext<TenantInfo,string>>().TenantInfo;
                return Task.CompletedTask;
            },
            shortCircuitOptions: new ShortCircuitWhenOptions<string>
            {
                Predicate = mtc =>
                {
                    resolvedInPredicate = mtc.IsResolved;
                    return !mtc.IsResolved;
                }
            });

        await InvokeMiddleware(mw, context, sp);

        Assert.True(resolvedInPredicate);
        Assert.NotNull(observedTenant);
        Assert.Equal("initech", observedTenant.Id);
        Assert.True(calledNext);
        Assert.False(context.Response.Headers.ContainsKey("Location"));
    }

    [Fact]
    public async Task SetTenantContext()
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo,string>().WithStaticStrategy("initech").WithInMemoryStore();
        var sp = services.BuildServiceProvider();
        var store = sp.GetRequiredService<IMultiTenantStore<TenantInfo,string>>();
        await store.AddAsync(new TenantInfo { Id = "initech", Identifier = "initech" });

        var context = new DefaultHttpContext();
        context.RequestServices = sp;

        var itemsDict = new Dictionary<object, object?>();
        context.Items = itemsDict;

        var resolved = false;
        TenantInfo? observedTenant = null;
        var mw = CreateMiddleware(_ =>
        {
            var tenantContext = sp.GetRequiredService<ITenantContext<TenantInfo,string>>();
            resolved = tenantContext.IsResolved;
            observedTenant = tenantContext.TenantInfo;
            return Task.CompletedTask;
        });

        await InvokeMiddleware(mw, context, sp);

        Assert.True(resolved);
        Assert.NotNull(observedTenant);
    }

    [Fact]
    public async Task NotResolveTenantIfNoTenantFound()
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo,string>().WithStaticStrategy("not_initech").WithInMemoryStore();
        var sp = services.BuildServiceProvider();
        var store = sp.GetRequiredService<IMultiTenantStore<TenantInfo,string>>();
        await store.AddAsync(new TenantInfo { Id = "initech", Identifier = "initech" });

        var context = new DefaultHttpContext();
        context.RequestServices = sp;

        var itemsDict = new Dictionary<object, object?>();
        context.Items = itemsDict;

        var resolved = true;
        TenantInfo? observedTenant = null;
        var mw = CreateMiddleware(_ =>
        {
            var tenantContext = sp.GetRequiredService<ITenantContext<TenantInfo,string>>();
            resolved = tenantContext.IsResolved;
            observedTenant = tenantContext.TenantInfo;
            return Task.CompletedTask;
        });

        await InvokeMiddleware(mw, context, sp);

        Assert.False(resolved);
        Assert.Null(observedTenant);
    }

    [Fact]
    public async Task ShortCircuitIfNoTenant()
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo,string>().WithStaticStrategy("not_initech").WithInMemoryStore();
        var sp = services.BuildServiceProvider();
        var store = sp.GetRequiredService<IMultiTenantStore<TenantInfo,string>>();
        await store.AddAsync(new TenantInfo { Id = "initech", Identifier = "initech" });

        var context = new DefaultHttpContext();
        context.RequestServices = sp;

        var itemsDict = new Dictionary<object, object?>();
        context.Items = itemsDict;

        var calledNext = false;
        bool? resolvedInPredicate = null;
        ITenantInfo<string>? observedTenant = null;
        var mw = CreateMiddleware(
            _ =>
            {
                calledNext = true;
                return Task.CompletedTask;
            },
            shortCircuitOptions: new ShortCircuitWhenOptions<string>
            {
                Predicate = mtc =>
                {
                    resolvedInPredicate = mtc.IsResolved;
                    observedTenant = mtc.TenantInfo;
                    return !mtc.IsResolved;
                }
            });

        await InvokeMiddleware(mw, context, sp);

        Assert.False(resolvedInPredicate);
        Assert.Null(observedTenant);
        Assert.False(calledNext);
        Assert.False(context.Response.Headers.ContainsKey("Location"));
    }

    [Fact]
    public async Task ShortCircuitAndRedirectIfNoTenant()
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo,string>().WithStaticStrategy("not_initech").WithInMemoryStore();
        var sp = services.BuildServiceProvider();
        var store = sp.GetRequiredService<IMultiTenantStore<TenantInfo,string>>();
        await store.AddAsync(new TenantInfo { Id = "initech", Identifier = "initech" });

        var context = new DefaultHttpContext();
        context.RequestServices = sp;

        var itemsDict = new Dictionary<object, object?>();
        context.Items = itemsDict;

        var calledNext = false;
        bool? resolvedInPredicate = null;
        ITenantInfo<string>? observedTenant = null;
        var mw = CreateMiddleware(
            _ =>
            {
                calledNext = true;
                return Task.CompletedTask;
            },
            shortCircuitOptions: new ShortCircuitWhenOptions<string>
            {
                Predicate = mtc =>
                {
                    resolvedInPredicate = mtc.IsResolved;
                    observedTenant = mtc.TenantInfo;
                    return !mtc.IsResolved;
                },
                RedirectTo = new Uri("/tenant/notfound", UriKind.Relative)
            });

        await InvokeMiddleware(mw, context, sp);

        Assert.False(resolvedInPredicate);
        Assert.Null(observedTenant);
        Assert.False(calledNext);
        Assert.Equal(StatusCodes.Status302Found, context.Response.StatusCode);
        Assert.Equal("/tenant/notfound", context.Response.Headers.Location.ToString());
    }

    private static async Task<(bool CalledNext, HttpContext Context)> InvokeWithUnresolvedTenantAndRedirect(
        Uri redirectTo, string host, string pathBase, string path)
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo, string>().WithStaticStrategy("not_initech").WithInMemoryStore();
        var sp = services.BuildServiceProvider();

        var context = new DefaultHttpContext { RequestServices = sp };
        context.Request.Host = new HostString(host);
        context.Request.PathBase = pathBase;
        context.Request.Path = path;

        var calledNext = false;
        var mw = CreateMiddleware(
            _ =>
            {
                calledNext = true;
                return Task.CompletedTask;
            },
            shortCircuitOptions: new ShortCircuitWhenOptions<string>
            {
                Predicate = mtc => !mtc.IsResolved,
                RedirectTo = redirectTo
            });

        await InvokeMiddleware(mw, context, sp);
        return (calledNext, context);
    }

    [Theory]
    [InlineData("/notenant", "", "/notenant")]
    [InlineData("/notenant", "", "/NoTenant")]
    [InlineData("/notenant?reason=missing", "", "/notenant")]
    [InlineData("/app/notenant", "/app", "/notenant")]
    public async Task NotShortCircuitRequestForRelativeRedirectTarget(string redirectTo, string pathBase, string path)
    {
        var (calledNext, context) = await InvokeWithUnresolvedTenantAndRedirect(
            new Uri(redirectTo, UriKind.Relative), "example.com", pathBase, path);

        Assert.True(calledNext);
        Assert.False(context.Response.Headers.ContainsKey("Location"));
    }

    [Fact]
    public async Task NotShortCircuitRequestForAbsoluteRedirectTarget()
    {
        var (calledNext, context) = await InvokeWithUnresolvedTenantAndRedirect(
            new Uri("https://example.com/notenant"), "example.com", "", "/notenant");

        Assert.True(calledNext);
        Assert.False(context.Response.Headers.ContainsKey("Location"));
    }

    [Theory]
    [InlineData("/notenant", "example.com", "", "/")]
    [InlineData("/notenant", "example.com", "", "/notenant/other")]
    [InlineData("/notenant", "example.com", "/app", "/notenant")]
    [InlineData("notenant", "example.com", "", "/notenant")]
    [InlineData("https://other.example.com/notenant", "example.com", "", "/notenant")]
    public async Task ShortCircuitAndRedirectRequestNotForRedirectTarget(string redirectTo, string host,
        string pathBase, string path)
    {
        var (calledNext, context) = await InvokeWithUnresolvedTenantAndRedirect(
            new Uri(redirectTo, UriKind.RelativeOrAbsolute), host, pathBase, path);

        Assert.False(calledNext);
        Assert.Equal(StatusCodes.Status302Found, context.Response.StatusCode);
        Assert.Equal(redirectTo, context.Response.Headers.Location.ToString());
    }

    [Fact]
    public async Task BypassResolutionWhenNoEndpointAndOptionEnabled()
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo,string>().WithStaticStrategy("initech").WithInMemoryStore();
        var sp = services.BuildServiceProvider();
        var store = sp.GetRequiredService<IMultiTenantStore<TenantInfo,string>>();
        await store.AddAsync(new TenantInfo { Id = "initech", Identifier = "initech" });

        var context = new DefaultHttpContext();
        context.RequestServices = sp;

        var itemsDict = new Dictionary<object, object?>();
        context.Items = itemsDict;

        var calledNext = false;
        var mw = CreateMiddleware(
            _ =>
            {
                calledNext = true;
                return Task.CompletedTask;
            },
            bypassOptions: new BypassWhenOptions { Predicate = ctx => ctx.GetEndpoint() is null });

        await InvokeMiddleware(mw, context, sp);

        // next should have been called, but resolution should have been bypassed
        Assert.True(calledNext);
    }

    [Fact]
    public async Task DoesNotBypassResolutionWhenEndpointExistsAndOptionEnabled()
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo,string>().WithStaticStrategy("initech").WithInMemoryStore();
        var sp = services.BuildServiceProvider();
        var store = sp.GetRequiredService<IMultiTenantStore<TenantInfo,string>>();
        await store.AddAsync(new TenantInfo { Id = "initech", Identifier = "initech" });

        var context = new DefaultHttpContext();
        context.RequestServices = sp;
        // Set an endpoint so GetEndpoint() returns non-null.
        context.SetEndpoint(new Endpoint(null, EndpointMetadataCollection.Empty, "test"));

        var itemsDict = new Dictionary<object, object?>();
        context.Items = itemsDict;

        var calledNext = false;
        var mw = CreateMiddleware(
            _ =>
            {
                calledNext = true;
                return Task.CompletedTask;
            },
            bypassOptions: new BypassWhenOptions { Predicate = ctx => ctx.GetEndpoint() is null });

        await InvokeMiddleware(mw, context, sp);

        // Endpoint exists, so resolution should proceed normally.
        Assert.True(calledNext);
    }

    [Fact]
    public async Task DoesNotBypassResolutionWhenNoEndpointAndOptionDisabled()
    {
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo,string>().WithStaticStrategy("initech").WithInMemoryStore();
        var sp = services.BuildServiceProvider();
        var store = sp.GetRequiredService<IMultiTenantStore<TenantInfo,string>>();
        await store.AddAsync(new TenantInfo { Id = "initech", Identifier = "initech" });

        var context = new DefaultHttpContext();
        context.RequestServices = sp;

        var itemsDict = new Dictionary<object, object?>();
        context.Items = itemsDict;

        var calledNext = false;
        TenantInfo? observedTenant = null;
        var mw = CreateMiddleware(
            _ =>
            {
                calledNext = true;
                observedTenant = sp.GetRequiredService<ITenantContext<TenantInfo,string>>().TenantInfo;
                return Task.CompletedTask;
            });
        // No bypassOptions = null predicate = no bypass applied

        await InvokeMiddleware(mw, context, sp);

        // No predicate set, so resolution should proceed as normal even with no endpoint.
        Assert.True(calledNext);
        Assert.NotNull(observedTenant);
        Assert.Equal("initech", observedTenant.Id);
    }

    [Fact]
    public async Task BeginsFreshScopeForEachInvocation()
    {
        var currentIdentifier = "tenant-1";
        var services = new ServiceCollection();
        services.AddMultiTenant<TenantInfo,string>()
            .WithDelegateStrategy(_ => Task.FromResult<string?>(currentIdentifier))
            .WithInMemoryStore();
        var sp = services.BuildServiceProvider();
        var tenantManager = sp.GetRequiredService<TenantManager<TenantInfo,string>>();
        await tenantManager.AddAsync(new TenantInfo { Id = "tenant-1", Identifier = "tenant-1" });
        await tenantManager.AddAsync(new TenantInfo { Id = "tenant-2", Identifier = "tenant-2" });
        var context = new DefaultHttpContext();
        context.RequestServices = sp;

        var observations = new List<string?>();
        var mw = CreateMiddleware(_ =>
        {
            observations.Add(sp.GetRequiredService<ITenantContext<TenantInfo,string>>().TenantInfo?.Identifier);
            return Task.CompletedTask;
        });

        currentIdentifier = "tenant-2";
    }
}
