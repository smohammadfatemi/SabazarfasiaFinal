using System.DirectoryServices.Protocols;
using System.Net;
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

public sealed class ActiveDirectoryAuthenticator(IOptions<ActiveDirectoryOptions> options) : IActiveDirectoryAuthenticator
{
    private readonly ActiveDirectoryOptions settings = options.Value;
    public bool Enabled => settings.Enabled && settings.UseSsl && settings.Port is > 0 and <= 65535 && !string.IsNullOrWhiteSpace(settings.Server) && !string.IsNullOrWhiteSpace(settings.BaseDn);

    public Task<ActiveDirectoryProfile?> AuthenticateAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        if (!Enabled || !settings.UseSsl || string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            return Task.FromResult<ActiveDirectoryProfile?>(null);
        return Task.Run(() => Authenticate(username.Trim(), password, cancellationToken), cancellationToken);
    }

    private ActiveDirectoryProfile? Authenticate(string username, string password, CancellationToken cancellationToken)
    {
        var principal = username.Contains('@') || string.IsNullOrWhiteSpace(settings.UserPrincipalSuffix)
            ? username
            : username + "@" + settings.UserPrincipalSuffix.TrimStart('@');
        var safeUser = username.Contains('@') ? username[..username.IndexOf('@')] : username;
        var identifier = new LdapDirectoryIdentifier(settings.Server, settings.Port);
        using var connection = new LdapConnection(identifier) { AuthType = AuthType.Basic, Timeout = TimeSpan.FromSeconds(8) };
        connection.SessionOptions.ProtocolVersion = 3;
        if (settings.UseSsl) connection.SessionOptions.SecureSocketLayer = true;
        connection.Credential = new NetworkCredential(principal, password);
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            connection.Bind();
            var filter = $"(&(objectCategory=person)(objectClass=user)(sAMAccountName={EscapeFilter(safeUser)}))";
            var request = new SearchRequest(settings.BaseDn, filter, SearchScope.Subtree, "sAMAccountName", "mail", "displayName", "department");
            var response = (SearchResponse)connection.SendRequest(request);
            if (response.Entries.Count != 1) return null;
            var entry = response.Entries[0];
            string? Get(string attribute) => entry.Attributes[attribute]?.Count > 0 ? entry.Attributes[attribute][0]?.ToString() : null;
            var sam = Get("sAMAccountName") ?? safeUser;
            return new ActiveDirectoryProfile(sam, Get("mail"), Get("displayName") ?? sam, Get("department"));
        }
        catch (LdapException)
        {
            return null;
        }
    }

    private static string EscapeFilter(string value) => value.Replace("\\", "\\5c").Replace("*", "\\2a").Replace("(", "\\28").Replace(")", "\\29").Replace("\0", "\\00");
}
