// Copyright Finbuckle LLC, Andrew White, and Contributors.
// Refer to the solution LICENSE file for more information.

using Finbuckle.MultiTenant.Abstractions;
using Finbuckle.MultiTenant.AspNetCore.Options;
using Finbuckle.MultiTenant.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Finbuckle.MultiTenant.AspNetCore;

/// <summary>
/// Middleware for resolving the <see cref="ITenantContext{TId}"/> for the request.
/// </summary>
public class MultiTenantMiddleware<TId> where TId : IEquatable<TId>
{
    private readonly RequestDelegate next;
    private readonly BypassWhenOptions bypassOptions;
    private readonly ShortCircuitWhenOptions<TId> shortCircuitWhenOptions;
    private readonly PathString? redirectToPath;
    private readonly string? redirectToAuthority;

    /// <summary>
    /// Initializes a new instance of MultiTenantMiddleware.
    /// </summary>
    /// <param name="next">The next middleware in the pipeline.</param>
    /// <param name="bypassOptions">Options for bypassing tenant resolution before it runs.</param>
    /// <param name="shortCircuitWhenOptions">Options for short-circuiting the middleware pipeline after resolution.</param>
    public MultiTenantMiddleware(RequestDelegate next,
        IOptions<BypassWhenOptions> bypassOptions,
        IOptions<ShortCircuitWhenOptions<TId>> shortCircuitWhenOptions)
    {
        this.next = next;
        this.bypassOptions = bypassOptions.Value;
        this.shortCircuitWhenOptions = shortCircuitWhenOptions.Value;
        (redirectToPath, redirectToAuthority) = GetRedirectTarget(this.shortCircuitWhenOptions.RedirectTo);
    }

    /// <summary>
    /// Invokes the middleware to resolve the tenant and continue the request pipeline.
    /// </summary>
    /// <param name="context">The HTTP context.</param>
    /// <param name="tenantContext">The tenant context.</param>
    /// <param name="tenantResolver">The tenant resolver.</param>
    /// <param name="tenantScopeProvider">The provider used to verify that an ambient tenant scope is active.</param>
    /// <exception cref="MultiTenantException">Thrown when no ambient tenant scope is active for the request.</exception>
    /// <remarks>
    /// The ambient tenant scope is begun at the start of the request pipeline, which is configured by
    /// <c>AddHttpAmbientTenantScope</c>. If a tenant was already set earlier in the pipeline, tenant resolution is
    /// skipped and that tenant is kept.
    /// <para>
    /// A request for the configured <see cref="ShortCircuitWhenOptions{TId}.RedirectTo"/> target is never short
    /// circuited, so that redirecting to a page that does not itself resolve a tenant cannot cause a redirect loop.
    /// </para>
    /// </remarks>
    public async Task Invoke(HttpContext context, ITenantContext<TId> tenantContext, ITenantResolver<TId> tenantResolver, ITenantScopeProvider tenantScopeProvider)
    {
        if (!tenantScopeProvider.HasScope)
            throw new MultiTenantException(HttpAmbientTenantScopeMarker.NoScopeMessage);

        if (bypassOptions.Predicate?.Invoke(context) == true)
        {
            await next(context);
            return;
        }

        if (context.GetEndpoint()?.Metadata.GetMetadata<IExcludeFromMultiTenantResolutionMetadata>() is
            { ExcludeFromResolution: true })
        {
            await next(context);
            return;
        }

        if (!tenantContext.IsResolved)
        {
            var resolvedTenantInfo = await tenantResolver.ResolveAsync(context).ConfigureAwait(false);
            tenantContext.TenantInfo = resolvedTenantInfo;
        }

        if (shortCircuitWhenOptions.Predicate is null || !shortCircuitWhenOptions.Predicate(tenantContext) ||
            IsRedirectTarget(context.Request))
            await next(context);
        else if (shortCircuitWhenOptions.RedirectTo is not null)
            context.Response.Redirect(shortCircuitWhenOptions.RedirectTo.ToString());
    }

    private bool IsRedirectTarget(HttpRequest request)
    {
        if (redirectToPath is not { } targetPath)
            return false;

        if (redirectToAuthority is not null &&
            !string.Equals(redirectToAuthority, request.Host.Value, StringComparison.OrdinalIgnoreCase))
            return false;

        // A root-relative redirect is resolved by the client against the host, not the app's path base.
        return request.PathBase.Add(request.Path).Equals(targetPath, StringComparison.OrdinalIgnoreCase);
    }

    private static (PathString? Path, string? Authority) GetRedirectTarget(Uri? redirectTo)
    {
        if (redirectTo is null)
            return (null, null);

        if (redirectTo.IsAbsoluteUri)
            return (PathString.FromUriComponent(redirectTo), redirectTo.Authority);

        // Only a root-relative target can be matched; a path-relative one depends on the current request path.
        var target = redirectTo.OriginalString;
        var end = target.IndexOfAny(['?', '#']);
        if (end >= 0)
            target = target[..end];

        return target.StartsWith('/') ? (PathString.FromUriComponent(target), null) : (null, null);
    }
}
