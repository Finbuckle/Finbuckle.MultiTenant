// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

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
        var mock = Substitute.For<IOptionsMonitorCache<Object>>();
        mock.GetOrAdd(Arg.Any<string>(), Arg.Any<Func<Object>>()).Returns(new Object());

        var manager = new MultiTenantOptionsManager<Object>(null!, mock);

        manager.Get(optionName);

        mock.Received(1).GetOrAdd(Arg.Is<String>(p => p == optionName), Arg.Any<Func<Object>>());
    }

    [Fact]
    public void GetOptionByDefaultNameIfNameNull()
    {
        var mock = Substitute.For<IOptionsMonitorCache<Object>>();
        mock.GetOrAdd(Arg.Any<string>(), Arg.Any<Func<Object>>()).Returns(new Object());

        var manager = new MultiTenantOptionsManager<Object>(null!, mock);

        manager.Get(null!);

        mock.Received(1).GetOrAdd(Arg.Is<String>(p => p == Microsoft.Extensions.Options.Options.DefaultName),
                Arg.Any<Func<Object>>());
    }

    [Fact]
    public void GetOptionByDefaultNameIfGettingValueProp()
    {
        var mock = Substitute.For<IOptionsMonitorCache<Object>>();
        mock.GetOrAdd(Arg.Any<string>(), Arg.Any<Func<Object>>()).Returns(new Object());

        var manager = new MultiTenantOptionsManager<Object>(null!, mock);

        var dummy = manager.Value;

        mock.Received(1).GetOrAdd(Arg.Is<String>(p => p == Microsoft.Extensions.Options.Options.DefaultName),
                Arg.Any<Func<Object>>());
    }

    [Fact]
    public void ClearCacheOnReset()
    {
        var mock = Substitute.For<TestOptionsCache<Object>>();

        var manager = new MultiTenantOptionsManager<Object>(null!, mock);
        manager.Reset();

        mock.Received(1).Clear();
    }

    // ReSharper disable once ClassNeverInstantiated.Global
    public class TestOptionsCache<TOptions> : IOptionsMonitorCache<TOptions> where TOptions : class
    {
        public virtual void Clear()
        {
            throw new NotImplementedException();
        }

        public virtual TOptions GetOrAdd(string? name, Func<TOptions> createOptions)
        {
            throw new NotImplementedException();
        }

        public virtual bool TryAdd(string? name, TOptions options)
        {
            throw new NotImplementedException();
        }

        public virtual bool TryRemove(string? name)
        {
            throw new NotImplementedException();
        }
    }
}