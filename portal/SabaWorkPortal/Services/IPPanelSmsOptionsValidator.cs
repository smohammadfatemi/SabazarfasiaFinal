using Microsoft.Extensions.Options;

namespace SabaWorkPortal.Services;

public sealed class IPPanelSmsOptionsValidator : IValidateOptions<IPPanelSmsOptions>
{
    public ValidateOptionsResult Validate(string? name, IPPanelSmsOptions options)
    {
        if (!options.Enabled) return ValidateOptionsResult.Success;
        if (!Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps
            || !string.Equals(uri.Host, "edge.ippanel.com", StringComparison.OrdinalIgnoreCase))
            return ValidateOptionsResult.Fail("Sms:IPPanel:BaseUrl must be the official HTTPS IPPanel Edge endpoint.");
        if (string.IsNullOrWhiteSpace(options.ApiKey))
            return ValidateOptionsResult.Fail("Sms:IPPanel:ApiKey is required when the SMS gateway is enabled.");
        if (string.IsNullOrWhiteSpace(options.SenderNumber))
            return ValidateOptionsResult.Fail("Sms:IPPanel:SenderNumber is required when the SMS gateway is enabled.");
        return ValidateOptionsResult.Success;
    }
}
