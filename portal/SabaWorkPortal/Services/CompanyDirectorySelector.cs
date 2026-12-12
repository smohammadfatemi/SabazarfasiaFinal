using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public static class CompanyDirectorySelector
{
    public static CompanyIntegrationConnection? SelectForUser(
        IReadOnlyCollection<CompanyIntegrationConnection> candidates,
        string username)
    {
        if (candidates.Count == 0 || string.IsNullOrWhiteSpace(username))
            return null;

        var enabledDirectories = candidates
            .Where(x => x.Kind == CompanyIntegrationKind.ActiveDirectory && x.IsEnabled && x.UseTls)
            .ToList();

        if (username.Contains('@'))
        {
            var separator = username.IndexOf('@');
            var suffix = username[(separator + 1)..].Trim();
            var matches = enabledDirectories.Where(x =>
                !string.IsNullOrWhiteSpace(x.UserPrincipalSuffix)
                && string.Equals(x.UserPrincipalSuffix.TrimStart('@'), suffix, StringComparison.OrdinalIgnoreCase))
                .ToList();

            return matches.Count == 1 ? matches[0] : null;
        }

        return enabledDirectories.Count == 1 ? enabledDirectories[0] : null;
    }
}