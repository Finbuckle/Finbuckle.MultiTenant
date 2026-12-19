using Finbuckle.MultiTenant;

namespace TenantStoreSample;

/// <summary>
/// One lookup made while resolving the tenant: a store cache or the primary store, and whether it found the tenant.
/// </summary>
public record TraceStep(string Source, bool IsCache, string Identifier, bool Found);

/// <summary>
/// Records which store caches and which store were asked for the tenant during the current request, using the
/// <c>OnStoreCacheResolveCompleted</c> and <c>OnStoreResolveCompleted</c> events.
/// </summary>
public static class ResolutionTrace
{
    private const string ItemsKey = "TenantStoreSample.ResolutionTrace";

    public static void Configure(MultiTenantEvents<AppTenantInfo, Guid> events)
    {
        // Runs once for each store cache, in registration order, until one finds the tenant.
        events.OnStoreCacheResolveCompleted = context =>
        {
            Add(context.Context, new TraceStep(SourceName(context.Cache), true, context.Identifier,
                context.TenantFound));
            return Task.CompletedTask;
        };

        // Runs only if every store cache missed.
        events.OnStoreResolveCompleted = context =>
        {
            Add(context.Context, new TraceStep(SourceName(context.Store), false, context.Identifier,
                context.TenantFound));
            return Task.CompletedTask;
        };
    }

    public static IReadOnlyList<TraceStep> Get(HttpContext httpContext) =>
        httpContext.Items[ItemsKey] as List<TraceStep> ?? [];

    /// <summary>
    /// Returns a type's name without its generic arity, e.g. <c>MemoryCacheStoreCache</c>.
    /// </summary>
    public static string SourceName(object source)
    {
        var name = source.GetType().Name;
        var tick = name.IndexOf('`');
        return tick < 0 ? name : name[..tick];
    }

    private static void Add(object context, TraceStep step)
    {
        // For ASP.NET Core the resolution context is the request's HttpContext.
        if (context is not HttpContext httpContext)
            return;

        if (httpContext.Items[ItemsKey] is not List<TraceStep> steps)
            httpContext.Items[ItemsKey] = steps = [];

        steps.Add(step);
    }
}
