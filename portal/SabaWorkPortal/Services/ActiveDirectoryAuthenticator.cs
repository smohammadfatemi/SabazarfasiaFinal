using System.DirectoryServices.Protocols;
using System.Net;
using System.Net.Sockets;
using System.Security.Authentication;
using Microsoft.Extensions.Options;

namespace SabaWorkPortal.Services;

public sealed class ActiveDirectoryOptions
{
    public bool Enabled { get; set; }
    public string Server { get; set; } = "";
    public int Port { get; set; } = 636;
    public bool UseSsl { get; set; } = true;
    public string BaseDn { get; set; } = "";
    public string UserPrincipalSuffix { get; set; } = "";
}

public sealed record ActiveDirectoryProfile(string Username, string? Email, string DisplayName, string? Department);

public interface IActiveDirectoryAuthenticator
{
    bool Enabled { get; }
    Task<ActiveDirectoryProfile?> AuthenticateAsync(string username, string password, CancellationToken cancellationToken = default);
}

public sealed class ActiveDirectoryAuthenticator(
    IOptions<ActiveDirectoryOptions> options,
    ILogger<ActiveDirectoryAuthenticator> logger) : IActiveDirectoryAuthenticator
{
    private readonly ActiveDirectoryOptions settings = options.Value;

    public bool Enabled =>
        settings.Enabled
        && settings.UseSsl
        && settings.Port is > 0 and <= 65535
        && !string.IsNullOrWhiteSpace(settings.Server)
        && !string.IsNullOrWhiteSpace(settings.BaseDn);

    public Task<ActiveDirectoryProfile?> AuthenticateAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (!Enabled || string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            return Task.FromResult<ActiveDirectoryProfile?>(null);

        return Task.Run(() => Authenticate(username.Trim(), password, cancellationToken), cancellationToken);
    }

    private ActiveDirectoryProfile? Authenticate(string username, string password, CancellationToken cancellationToken)
    {
        var samAccountName = username.Contains('\\')
            ? username[(username.LastIndexOf('\\') + 1)..]
            : username.Contains('@')
                ? username[..username.IndexOf('@')]
                : username;

        var principal = username.Contains('@')
            ? username
            : !string.IsNullOrWhiteSpace(settings.UserPrincipalSuffix)
                ? samAccountName + "@" + settings.UserPrincipalSuffix.TrimStart('@')
                : username;

        using var connection = new LdapConnection(
            new LdapDirectoryIdentifier(settings.Server.Trim(), settings.Port))
        {
            AuthType = AuthType.Basic,
            Timeout = TimeSpan.FromSeconds(8)
        };

        connection.SessionOptions.ProtocolVersion = 3;
        connection.SessionOptions.SecureSocketLayer = true;
        connection.SessionOptions.ReferralChasing = ReferralChasingOptions.None;
        connection.Credential = new NetworkCredential(principal, password);

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            connection.Bind();

            var filter = $"(&(objectCategory=person)(objectClass=user)(sAMAccountName={EscapeFilter(samAccountName)}))";
            var request = new SearchRequest(
                settings.BaseDn,
                filter,
                SearchScope.Subtree,
                "sAMAccountName",
                "mail",
                "displayName",
                "department");

            var response = (SearchResponse)connection.SendRequest(request);
            if (response.Entries.Count != 1) return null;

            var entry = response.Entries[0];
            string? Get(string attribute) =>
                entry.Attributes[attribute]?.Count > 0
                    ? entry.Attributes[attribute][0]?.ToString()
                    : null;

            var sam = Get("sAMAccountName") ?? samAccountName;
            return new ActiveDirectoryProfile(sam, Get("mail"), Get("displayName") ?? sam, Get("department"));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is LdapException
            or DirectoryOperationException
            or SocketException
            or AuthenticationException
            or TimeoutException)
        {
            logger.LogWarning(ex, "Secure Active Directory authentication failed for {Username} against {Server}:{Port}.",
                samAccountName, settings.Server, settings.Port);
            return null;
        }
    }

    private static string EscapeFilter(string value) =>
        value.Replace("\\", "\\5c")
            .Replace("*", "\\2a")
            .Replace("(", "\\28")
            .Replace(")", "\\29")
            .Replace("\0", "\\00");
}