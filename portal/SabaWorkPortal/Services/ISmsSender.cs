namespace SabaWorkPortal.Services;
public interface ISmsSender { Task SendAsync(string mobile, string message, CancellationToken cancellationToken = default); }