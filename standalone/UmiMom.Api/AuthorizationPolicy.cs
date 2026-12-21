public static class UmiMomAuthorizationPolicy
{
    private static bool IsUnder(string path, string root) => path.Equals(root, StringComparison.OrdinalIgnoreCase) || path.StartsWith(root + "/", StringComparison.OrdinalIgnoreCase);

    public static bool CanAccess(string method, string path, System.Security.Claims.ClaimsPrincipal user)
    {
        if (user.Identity?.IsAuthenticated != true) return false;
        if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method))
        {
            if (IsUnder(path, "/api/umi-mom/connectors"))
                return user.IsInRole("Admin") || user.IsInRole("DataAdmin");
            return true;
        }
        if (!IsUnder(path, "/api/umi-mom")) return false;
        if (user.IsInRole("Admin")) return true;
        if (path.Contains("/loan-schedule/apply", StringComparison.OrdinalIgnoreCase))
            return user.IsInRole("Planner");
        var roles = IsUnder(path, "/api/umi-mom/connectors") ? new[] { "DataAdmin" }
            : IsUnder(path, "/api/umi-mom/planning") ? new[] { "Planner" }
            : IsUnder(path, "/api/umi-mom/engineering") ? new[] { "Planner", "Analyst" }
            : IsUnder(path, "/api/umi-mom/market") ? new[] { "Analyst", "DataAdmin" }
            : IsUnder(path, "/api/umi-mom/orders") || IsUnder(path, "/api/umi-mom/projects") || IsUnder(path, "/api/umi-mom/scenarios") || IsUnder(path, "/api/umi-mom/periods") ? new[] { "Analyst", "Planner" }
            : Array.Empty<string>();
        return roles.Any(user.IsInRole);
    }
}
