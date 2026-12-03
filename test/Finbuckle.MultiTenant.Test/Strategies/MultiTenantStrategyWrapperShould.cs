// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.Strategies;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Xunit;

namespace Finbuckle.MultiTenant.Test.Strategies;

public class MultiTenantStrategyWrapperShould
{
    [Fact]
    public void ThrowIfStrategyIsNull()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new MultiTenantStrategyWrapper(null!, Substitute.For<ILogger>()));
    }

    [Fact]
    public void ThrowIfLoggerIsNull()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new MultiTenantStrategyWrapper(Substitute.For<IMultiTenantStrategy>(), null!));
    }

    [Theory]
    [InlineData("initech")]
    [InlineData(null)]
    public async Task ReturnWrappedStrategyResult(string? identifier)
    {
        var strategy = Substitute.For<IMultiTenantStrategy>();
        strategy.GetIdentifierAsync(Arg.Any<object>()).Returns(identifier);
        var wrapper = new MultiTenantStrategyWrapper(strategy, Substitute.For<ILogger>());

        Assert.Equal(identifier, await wrapper.GetIdentifierAsync(new object()));
    }

    [Fact]
    public async Task WrapStrategyExceptions()
    {
        var innerException = new InvalidOperationException("failed");
        var strategy = Substitute.For<IMultiTenantStrategy>();
        strategy.GetIdentifierAsync(Arg.Any<object>()).ThrowsAsync(innerException);
        var wrapper = new MultiTenantStrategyWrapper(strategy, Substitute.For<ILogger>());

        var exception = await Assert.ThrowsAsync<MultiTenantException>(() =>
            wrapper.GetIdentifierAsync(new object()));

        Assert.Same(innerException, exception.InnerException);
        Assert.Contains(strategy.GetType().ToString(), exception.Message);
    }
}
