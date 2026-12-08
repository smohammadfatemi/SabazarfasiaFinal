namespace SabaWorkPortal.Services;

public sealed class IPPanelSmsOptions
{
    public const string SectionName = "Sms:IPPanel";
    public string BaseUrl { get; set; } = "https://edge.ippanel.com/v1/";
    public string ApiKey { get; set; } = "";
    public string SenderNumber { get; set; } = "";
    public bool Enabled { get; set; }
}
