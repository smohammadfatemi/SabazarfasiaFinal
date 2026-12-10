using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Runtime.Versioning;
using System.Text;
namespace SabaWorkPortal.Services;
public sealed class SmtpEmailSender(IConfiguration configuration) : IEmailSender
{
    public async Task SendAsync(string recipient, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        var section = configuration.GetSection("Email");
        var host = section["SmtpHost"];
        var username = section["Username"];
        var password = section["Password"];
        if (string.IsNullOrWhiteSpace(password))
        {
            var secretPath = section["ProtectedPasswordFile"] ?? @"C:\ProgramData\SabaWorkPortal\Secrets\smtp-password.dpapi";
            if (File.Exists(secretPath) && OperatingSystem.IsWindows())
                password = ReadProtectedPassword(secretPath);
        }
        var from = section["FromAddress"];
        var port = section.GetValue<int?>("Port") ?? 587;
        var enableSsl = section.GetValue<bool?>("EnableSsl") ?? true;
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(username)
            || string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(from))
            throw new InvalidOperationException("Secure SMTP settings are not configured.");
        using var message = new MailMessage
        {
            From = new MailAddress(from, section["FromName"] ?? "صبا ظرف آسیا", Encoding.UTF8),
            Subject = subject, Body = htmlBody, IsBodyHtml = true,
            BodyEncoding = Encoding.UTF8, SubjectEncoding = Encoding.UTF8
        };
        message.To.Add(new MailAddress(recipient));
        using var client = new SmtpClient(host, port)
        {
            EnableSsl = enableSsl, UseDefaultCredentials = false,
            Credentials = new NetworkCredential(username, password),
            DeliveryMethod = SmtpDeliveryMethod.Network, Timeout = 15000
        };
        cancellationToken.ThrowIfCancellationRequested();
        await client.SendMailAsync(message, cancellationToken);
    }

    [SupportedOSPlatform("windows")]
    private static string ReadProtectedPassword(string path)
    {
        var protectedBytes = File.ReadAllBytes(path);
        return Encoding.UTF8.GetString(ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.LocalMachine));
    }
}