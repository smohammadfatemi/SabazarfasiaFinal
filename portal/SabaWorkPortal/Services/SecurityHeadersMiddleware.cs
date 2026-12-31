namespace SabaWorkPortal.Services;

public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers["X-Content-Type-Options"] = "nosniff";
            var isFormPreview = context.Request.Path.StartsWithSegments("/Forms", StringComparison.OrdinalIgnoreCase)
                && string.Equals(context.Request.Query["handler"], "Preview", StringComparison.OrdinalIgnoreCase);
            var isUmiMom = context.Request.Path.StartsWithSegments("/UMIMOM", StringComparison.OrdinalIgnoreCase);
            headers["X-Frame-Options"] = (isFormPreview || isUmiMom) ? "SAMEORIGIN" : "DENY";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
            headers.Remove("Server");
            return Task.CompletedTask;
        });

        await next(context);
    }
}
