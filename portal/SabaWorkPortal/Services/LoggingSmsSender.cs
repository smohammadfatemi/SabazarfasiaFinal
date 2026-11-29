using Microsoft.Extensions.Logging;
namespace SabaWorkPortal.Services;
// Development fallback only. Production must use the company's SMS gateway.
public sealed class LoggingSmsSender(ILogger<LoggingSmsSender> logger) : ISmsSender {
 public Task SendAsync(string mobile, string message, CancellationToken cancellationToken = default) { logger.LogWarning("SMS gateway is not configured. Intended SMS to {Mobile}: {Message}", mobile, message); return Task.CompletedTask; }
}