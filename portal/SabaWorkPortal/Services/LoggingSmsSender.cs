using Microsoft.Extensions.Logging;
namespace SabaWorkPortal.Services;
// Development fallback only. Production must use a configured SMS gateway.
// Never log OTPs, password-reset tokens, message bodies, or recipient phone numbers.
public sealed class LoggingSmsSender(ILogger<LoggingSmsSender> logger) : ISmsSender {
 public Task SendAsync(string mobile, string message, CancellationToken cancellationToken = default) {
  logger.LogWarning("SMS delivery skipped: no SMS gateway is configured.");
  return Task.CompletedTask;
 }
}
