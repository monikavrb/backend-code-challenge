using Microsoft.Extensions.Primitives;

namespace ShipManagement.Api.Caching;

/// <summary>
/// Marks every response <c>Cache-Control: no-store</c> unless an endpoint sets its own policy.
/// </summary>
/// <remarks>
/// Clients authenticate with the custom <c>X-Api-Key</c> header. Shared caches treat only the
/// standard <c>Authorization</c> header as making a response private, so without this a reverse
/// proxy or CDN could store a response by URL and serve it to a caller without a key.
/// No endpoint opts out: any entity may change at any time, so no response is safe to reuse
/// without asking the API. An endpoint that sets its own <c>Cache-Control</c> keeps it; that
/// should be <c>private</c>, never <c>public</c>, and come with a way to detect changes.
/// </remarks>
public static class NoStoreByDefault
{
    public const string HeaderValue = "no-store";

    public static IApplicationBuilder UseNoStoreByDefault(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            // Decided when the headers are sent, so endpoint policies and the exception
            // handler's own cache headers have already been applied by then.
            context.Response.OnStarting(() =>
            {
                if (StringValues.IsNullOrEmpty(context.Response.Headers.CacheControl))
                {
                    context.Response.Headers.CacheControl = HeaderValue;
                }

                return Task.CompletedTask;
            });

            return next(context);
        });
}
