using System.DirectoryServices.Protocols;
using System.Net;
using Microsoft.Extensions.Options;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed class ActiveDirectoryOptions
{
    public bool Enabled { get; set; }
    public string Server { get; set; } = "";
    public int Port { get; set; } = 636;
    public bool UseSsl { get; set; } = true;
    public bool UseNegotiateOnLdap { get; set; }
    public string BaseDn { get; set; } = "";
    public string UserPrincipalSuffix { get; set; } = "";
}

public sealed record ActiveDirectoryProfile(string Username, string? Email, string DisplayName, string? Department);

public interface IActiveDirectoryAuthenticator
{
    bool Enabled { get; }
    Task<ActiveDirectoryProfile?> AuthenticateAsync(string username, string password, CancellationToken cancellationToken = default);
    Task<ActiveDirectoryProfile?> AuthenticateAsync(
        CompanyIntegrationConnection connection,
        string username,
        string password,
        CancellationToken cancellationToken = default);
}

public sealed class ActiveDirectoryAuthenticator(IOptions<ActiveDirectoryOptions> options) : IActiveDirectoryAuthenticator
{
    private readonly ActiveDirectoryOptions settings = options.Value;

    public bool Enabled => settings.Enabled
        && (settings.UseSsl || (settings.UseNegotiateOnLdap && settings.Port == 389))
        && settings.Port is > 0 and <= 65535
        && !string.IsNullOrWhiteSpace(settings.Server)
        && !string.IsNullOrWhiteSpace(settings.BaseDn);

    public Task<ActiveDirectoryProfile?> AuthenticateAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (!Enabled)
            return Task.FromResult<ActiveDirectoryProfile?>(null);

        return AuthenticateCoreAsync(settings.Server, settings.Port, settings.UseSsl,
            settings.UseNegotiateOnLdap && settings.Port == 389, settings.BaseDn,
            settings.UserPrincipalSuffix, username, password, cancellationToken);
    }

    public Task<ActiveDirectoryProfile?> AuthenticateAsync(
        CompanyIntegrationConnection connection,
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (connection.Kind != CompanyIntegrationKind.ActiveDirectory
            || !connection.IsEnabled || !connection.UseTls
            || connection.Port is not (389 or 636)
            || string.IsNullOrWhiteSpace(connection.Host)
            || string.IsNullOrWhiteSpace(connection.BaseDistinguishedName))
            return Task.FromResult<ActiveDirectoryProfile?>(null);

        return AuthenticateCoreAsync(connection.Host, connection.Port,
            connection.Port == 636, connection.Port == 389, connection.BaseDistinguishedName,
            connection.UserPrincipalSuffix ?? "", username, password, cancellationToken);
    }

    private static Task<ActiveDirectoryProfile?> AuthenticateCoreAsync(
        string server, int port, bool useSsl, bool useSaslSigning, string baseDn,
        string userPrincipalSuffix, string username, string password,
        CancellationToken cancellationToken)
    {
        if ((!useSsl && !useSaslSigning) || string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
            return Task.FromResult<ActiveDirectoryProfile?>(null);

        return Task.Run(() => Authenticate(server, port, useSsl, useSaslSigning, baseDn,
            userPrincipalSuffix, username.Trim(), password, cancellationToken), cancellationToken);
    }

    private static ActiveDirectoryProfile? Authenticate(
        string server, int port, bool useSsl, bool useSaslSigning, string baseDn,
        string userPrincipalSuffix, string username, string password,
        CancellationToken cancellationToken)
    {
        var principal = username.Contains('@') || string.IsNullOrWhiteSpace(userPrincipalSuffix)
            ? username : username + "@" + userPrincipalSuffix.TrimStart('@');
        var safeUser = username.Contains('@') ? username[..username.IndexOf('@')] : username;
        var identifier = new LdapDirectoryIdentifier(server, port);
        using var connection = new LdapConnection(identifier)
        {
            AuthType = useSaslSigning ? AuthType.Negotiate : AuthType.Basic,
            Timeout = TimeSpan.FromSeconds(8)
        };
        connection.SessionOptions.ProtocolVersion = 3;

        if (useSsl)
            connection.SessionOptions.SecureSocketLayer = true;
        else if (useSaslSigning)
        {
            // AD SASL Negotiate protects LDAP traffic with signing and sealing on TCP/389.
            // This is not clear-text LDAP and does not require an LDAPS server certificate.
            connection.SessionOptions.Signing = true;
            connection.SessionOptions.Sealing = true;
        }
        else
            return null;

        connection.Credential = new NetworkCredential(principal, password);
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            connection.Bind();
            var filter = $"(&(objectCategory=person)(objectClass=user)(sAMAccountName={EscapeFilter(safeUser)}))";
            var request = new SearchRequest(baseDn, filter, SearchScope.Subtree,
                "sAMAccountName", "mail", "displayName", "department");
            var response = (SearchResponse)connection.SendRequest(request);
            if (response.Entries.Count != 1)
                return null;

            var entry = response.Entries[0];
            string? Get(string attribute) => entry.Attributes[attribute]?.Count > 0
                ? entry.Attributes[attribute][0]?.ToString() : null;
            var sam = Get("sAMAccountName") ?? safeUser;
            return new ActiveDirectoryProfile(sam, Get("mail"), Get("displayName") ?? sam, Get("department"));
        }
        catch (LdapException)
        {
            return null;
        }
    }

    private static string EscapeFilter(string value) =>
        value.Replace("\\", "\\5c").Replace("*", "\\2a").Replace("(", "\\28")
            .Replace(")", "\\29").Replace("\0", "\\00");
}