// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.Options;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace Finbuckle.MultiTenant.Test.Options;

public class MultiTenantOptionsManagerShould
{
    [Theory]
    [InlineData("OptionName1")]
    [InlineData("OptionName2")]
    public void GetOptionByName(string optionName)
    {
        var factory = Substitute.For<IOptionsFactory<object>>();
        factory.Create(optionName).Returns(new object());
        var context = BuildTenantContext("tenant-1");
        var cache = new MultiTenantOptionsCache<object,string>(context);
        var manager = new MultiTenantOptionsManager<object>(factory, cache);

        manager.Get(optionName);
        manager.Get(optionName);

        factory.Received(1).Create(Arg.Is<string>(p => p == optionName));
    }

    [Fact]
    public void GetOptionByDefaultNameIfNameNull()
    {
        var factory = Substitute.For<IOptionsFactory<object>>();
        factory.Create(Microsoft.Extensions.Options.Options.DefaultName).Returns(new object());
        var context = BuildTenantContext("tenant-1");
        var manager = new MultiTenantOptionsManager<object>(factory,
            new MultiTenantOptionsCache<object,string>(context));

        manager.Get(null!);

        factory.Received(1).Create(Arg.Is<string>(p => p == Microsoft.Extensions.Options.Options.DefaultName));
    }

    [Fact]
    public void GetOptionByDefaultNameIfGettingValueProp()
    {
        var factory = Substitute.For<IOptionsFactory<object>>();
        factory.Create(Microsoft.Extensions.Options.Options.DefaultName).Returns(new object());
        var context = BuildTenantContext("tenant-1");
        var manager = new MultiTenantOptionsManager<object>(factory,
            new MultiTenantOptionsCache<object,string>(context));

        _ = manager.Value;

        factory.Received(1).Create(Arg.Is<string>(p => p == Microsoft.Extensions.Options.Options.DefaultName));
    }

    [Fact]
    public void ClearCacheOnReset()
    {
        var factory = Substitute.For<IOptionsFactory<object>>();
        factory.Create(Microsoft.Extensions.Options.Options.DefaultName).Returns(_ => new object());
        var context = BuildTenantContext("tenant-1");
        var manager = new MultiTenantOptionsManager<object>(factory,
            new MultiTenantOptionsCache<object,string>(context));

        var first = manager.Value;
        manager.Reset();
        var second = manager.Value;

        Assert.NotSame(first, second);
        factory.Received(2).Create(Arg.Is<string>(p => p == Microsoft.Extensions.Options.Options.DefaultName));
    }

    [Fact]
    public void UseTenantIdFromTenantContextForCachePartitioning()
    {
        var factory = Substitute.For<IOptionsFactory<object>>();
        factory.Create(Microsoft.Extensions.Options.Options.DefaultName).Returns(_ => new object());
        var context = new AmbientTenantContext<TenantInfo, string>();
        var manager = new MultiTenantOptionsManager<object>(factory,
            new MultiTenantOptionsCache<object,string>(context));

        context.BeginScope();
        context.TenantInfo = new TenantInfo { Id = "tenant-1", Identifier = "tenant-1" };
        var tenant1First = manager.Value;
        var tenant1Second = manager.Value;

        context.BeginScope();
        context.TenantInfo = new TenantInfo { Id = "tenant-2", Identifier = "tenant-2" };
        var tenant2First = manager.Value;
        var tenant2Second = manager.Value;

        Assert.Same(tenant1First, tenant1Second);
        Assert.Same(tenant2First, tenant2Second);
        Assert.NotSame(tenant1First, tenant2First);
        factory.Received(2).Create(Arg.Any<string>());
    }

    private static AmbientTenantContext<TenantInfo, string> BuildTenantContext(string tenantId)
    {
        var context = new AmbientTenantContext<TenantInfo, string>();
        context.BeginScope();
        context.TenantInfo = new TenantInfo { Id = tenantId, Identifier = tenantId };
        return context;
    }
}
