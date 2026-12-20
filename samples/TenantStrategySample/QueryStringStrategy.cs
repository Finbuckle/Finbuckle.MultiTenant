using Finbuckle.MultiTenant.Abstractions;

namespace TenantStrategySample;

/// <summary>
/// A custom strategy that reads the tenant identifier from a query string value, for example <c>/?tenant=acme</c>.
/// </summary>
/// <remarks>
/// A strategy only finds an identifier. Looking up the tenant is the store's job. Return <c>null</c> when there is no
/// identifier, so that the next strategy runs.
/// </remarks>
public class QueryStringStrategy(string parameterName) : IMultiTenantStrategy
{
    public Task<string?> GetIdentifierAsync(object context)
    {
        // Strategies receive the resolution context as an object. In ASP.NET Core it's the request's HttpContext.
        if (context is not HttpContext httpContext)
            return Task.FromResult<string?>(null);

        string? identifier = httpContext.Request.Query[parameterName];
        return Task.FromResult(string.IsNullOrWhiteSpace(identifier) ? null : identifier);
    }

    // Strategies run in descending Priority order, and strategies with the same priority run in the order they were
    // registered. The default is 0. This property is shown only to point it out.
    public int Priority => 0;
}
