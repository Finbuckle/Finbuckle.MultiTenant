using Finbuckle.MultiTenant;
using Finbuckle.MultiTenant.Abstractions;

namespace TenantStrategySample;

/// <summary>
/// One strategy in the chain and what happened when the current request's tenant was resolved.
/// </summary>
public record TraceRow(string Strategy, string? Identifier, string Result, bool Won);

/// <summary>
/// Records what each strategy found during the current request, using the <c>OnStrategyResolveCompleted</c> and
/// <c>OnStoreResolveCompleted</c> events.
/// </summary>
public static class StrategyTrace
{
    private const string ItemsKey = "TenantStrategySample.StrategyTrace";

    private class Step(IMultiTenantStrategy strategy, string? identifier)
    {
        public IMultiTenantStrategy Strategy { get; } = strategy;
        public string? Identifier { get; } = identifier;
        public bool? TenantFound { get; set; }
    }

    public static void Configure(MultiTenantEvents<AppTenantInfo, string> events)
    {
        // Runs after each strategy, whether or not it found an identifier.
        events.OnStrategyResolveCompleted = context =>
        {
            if (context.Context is HttpContext httpContext)
                GetSteps(httpContext).Add(new Step(context.Strategy, context.Identifier));
            return Task.CompletedTask;
        };

        // Runs after the store is asked for a strategy's identifier. It isn't asked for an ignored identifier.
        events.OnStoreResolveCompleted = context =>
        {
            if (context.Context is HttpContext httpContext &&
                GetSteps(httpContext).LastOrDefault(s => s.Strategy == context.Strategy) is { } step)
                step.TenantFound = context.TenantFound;
            return Task.CompletedTask;
        };
    }

    /// <summary>
    /// Describes every strategy in the order the resolver runs them, including the ones that didn't run because an
    /// earlier strategy found the tenant.
    /// </summary>
    public static IReadOnlyList<TraceRow> Describe(HttpContext httpContext, ITenantResolver<AppTenantInfo, string> resolver)
    {
        var steps = GetSteps(httpContext);
        return resolver.Strategies.Select(strategy =>
        {
            var name = strategy.GetType().Name;
            var step = steps.FirstOrDefault(s => s.Strategy == strategy);
            return step switch
            {
                null => new TraceRow(name, null, "not run", false),
                { Identifier: null } => new TraceRow(name, null, "no identifier", false),
                { TenantFound: true } => new TraceRow(name, step.Identifier, "tenant found", true),
                { TenantFound: false } => new TraceRow(name, step.Identifier, "no such tenant", false),
                _ => new TraceRow(name, step.Identifier, "ignored identifier", false)
            };
        }).ToList();
    }

    private static List<Step> GetSteps(HttpContext httpContext)
    {
        if (httpContext.Items[ItemsKey] is not List<Step> steps)
            httpContext.Items[ItemsKey] = steps = [];
        return steps;
    }
}
