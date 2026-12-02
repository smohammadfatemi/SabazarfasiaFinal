namespace SabaWorkPortal.Services;

/// <summary>
/// Disabled-by-default settings for a future outbound, TLS-protected Issabel AMI connection.
/// Credentials must be supplied by the deployment secret store or environment variables,
/// never committed to appsettings or source control.
/// </summary>
public sealed class IssabelIntegrationOptions
{
    public const string SectionName = "Issabel";

    public bool Enabled { get; set; }
    public string Host { get; set; } = "";
    public int Port { get; set; }
    public string Username { get; set; } = "";
    public string Secret { get; set; } = "";
    public bool RequireTls { get; set; } = true;
    public int ConnectTimeoutSeconds { get; set; } = 10;
    public int PollIntervalSeconds { get; set; } = 30;
    public int MaxEventsPerBatch { get; set; } = 500;
}
