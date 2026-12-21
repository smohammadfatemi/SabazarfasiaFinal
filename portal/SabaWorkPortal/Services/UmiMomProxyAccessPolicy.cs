using Microsoft.AspNetCore.Http;

namespace SabaWorkPortal.Services;

public static class UmiMomProxyAccessPolicy
{
    public static bool IsIndependentMode(HttpRequest request) =>
        string.Equals(request.Headers["X-UMI-Data-Mode"].FirstOrDefault(),
            "independent", StringComparison.OrdinalIgnoreCase);
}
