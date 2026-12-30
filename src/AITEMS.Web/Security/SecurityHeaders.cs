namespace AITEMS.Web.Security;

/// <summary>Response headers that tell the browser to be strict with this site's pages.</summary>
public static class SecurityHeaders
{
    /// <summary>
    /// Everything the pages load comes from this site: no inline scripts, no outside scripts, styles or frames.
    /// Inline style attributes stay allowed because the charts and progress bars size themselves with them.
    /// </summary>
    private const string ContentSecurityPolicy =
        "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; " +
        "font-src 'self'; connect-src 'self'; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app, bool withContentSecurityPolicy) =>
        app.Use(async (context, next) =>
        {
            var headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";          // never guess a file's type, e.g. for uploaded photos
            headers.XFrameOptions = "DENY";                   // the site cannot be shown inside another site's frame
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            if (withContentSecurityPolicy) headers.ContentSecurityPolicy = ContentSecurityPolicy;
            await next();
        });
}
