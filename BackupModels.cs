using System.Text.Json;

namespace SabaZarfAsiaBackup;

public sealed class AppSettings
{
    public List<BackupJob> Jobs { get; set; } = new();
    public EmailSettings Email { get; set; } = new();
    public string ThemeName { get; set; } = "Bright";
}
public sealed class BackupJob
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "پشتیبان جدید";
    public List<string> Sources { get; set; } = new();
    public string Destination { get; set; } = "";
    public bool Enabled { get; set; } = true;
    public bool ScheduleEnabled { get; set; }
    public string ScheduleTime { get; set; } = "22:00";
    public string ScheduleDays { get; set; } = "MON,TUE,WED,THU,FRI,SAT,SUN";
    public int RetentionDays { get; set; } = 30;
    public bool EncryptionEnabled { get; set; }
    public string EncryptedPassword { get; set; } = "";
}
public sealed class RunResult
{
    public string JobName { get; set; } = "";
    public bool Success { get; set; }
    public int FilesCopied { get; set; }
    public long BytesCopied { get; set; }
    public string TargetFolder { get; set; } = "";
    public string Message { get; set; } = "";
    public TimeSpan Duration { get; set; }
}
public sealed class EmailSettings
{
    public string SmtpHost { get; set; } = "";
    public int SmtpPort { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string Username { get; set; } = "";
    public string ProtectedPassword { get; set; } = "";
    public string FromAddress { get; set; } = "";
    public string FromName { get; set; } = "صبا ظرف آسیا | گزارش بکاپ";
    public string ToAddress { get; set; } = "";
    public bool NotifySuccess { get; set; }
    public bool NotifyFailure { get; set; } = true;
}
