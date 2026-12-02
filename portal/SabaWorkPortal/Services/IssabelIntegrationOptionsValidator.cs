using Microsoft.Extensions.Options;

namespace SabaWorkPortal.Services;

/// <summary>Fails closed when live Issabel integration is enabled with unsafe or incomplete settings.</summary>
public sealed class IssabelIntegrationOptionsValidator : IValidateOptions<IssabelIntegrationOptions>
{
    public ValidateOptionsResult Validate(string? name, IssabelIntegrationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        // A disabled integration must not require PBX details or attempt network access.
        if (!options.Enabled)
            return ValidateOptionsResult.Success;

        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(options.Host))
            errors.Add("Issabel:Host is required when live integration is enabled.");
        else if (options.Host.Length > 253 || options.Host.Any(char.IsWhiteSpace) ||
                 options.Host.Contains("://", StringComparison.Ordinal) ||
                 options.Host.Contains('/') || options.Host.Contains('\\'))
            errors.Add("Issabel:Host must be a hostname or IP address, not a URL or path.");

        if (options.Port is < 1 or > 65535)
            errors.Add("Issabel:Port must be between 1 and 65535.");
        if (string.IsNullOrWhiteSpace(options.Username))
            errors.Add("Issabel:Username is required when live integration is enabled.");
        else if (options.Username.Contains('\r') || options.Username.Contains('\n'))
            errors.Add("Issabel:Username cannot contain line breaks.");
        if (string.IsNullOrWhiteSpace(options.Secret))
            errors.Add("Issabel:Secret must be supplied through deployment secrets.");
        else if (options.Secret.Contains('\r') || options.Secret.Contains('\n'))
            errors.Add("Issabel:Secret cannot contain line breaks.");
        if (!options.RequireTls)
            errors.Add("Live Issabel connections must require TLS.");
        if (options.ConnectTimeoutSeconds is < 1 or > 60)
            errors.Add("Issabel:ConnectTimeoutSeconds must be between 1 and 60.");
        if (options.PollIntervalSeconds is < 5 or > 3600)
            errors.Add("Issabel:PollIntervalSeconds must be between 5 and 3600.");
        if (options.MaxEventsPerBatch is < 1 or > 5000)
            errors.Add("Issabel:MaxEventsPerBatch must be between 1 and 5000.");

        return errors.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(errors);
    }
}
