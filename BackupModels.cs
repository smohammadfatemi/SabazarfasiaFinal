using System.Text.Json;

namespace SabaZarfAsiaBackup;

public sealed class AppSettings
{
    public List<BackupJob> Jobs { get; set; } = new();
    public EmailSettings Email { get; set; } = new();
    public string ThemeName { get; set; } = "Bright";
    public WorkCenterSettings WorkCenter { get; set; } = new();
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

public sealed class WorkCenterSettings {
 public bool NotesEnabled {get;set;}=true;
 public bool RemindersEnabled {get;set;}=true;
 public bool CalendarEnabled {get;set;}=true;
 public bool ContactsEnabled {get;set;}=false;
 public bool AdminEnabled {get;set;}=true;
 public string DefaultReminderSound {get;set;}="Asterisk";
 public List<WorkNote> Notes {get;set;}=new();
 public List<WorkContact> Contacts {get;set;}=new();
}
public sealed class WorkNote {
 public string Id {get;set;}=Guid.NewGuid().ToString("N");
 public string Title {get;set;}="";
 public string Body {get;set;}="";
 public DateTime ReminderAt {get;set;}=DateTime.Now.AddHours(1);
 public bool ReminderEnabled {get;set;}
 public bool RepeatDaily {get;set;}
 public string Sound {get;set;}="Asterisk";
 public bool Completed {get;set;}
 public DateTime? LastReminderDate {get;set;}
}
public sealed class WorkContact {
 public string Id {get;set;}=Guid.NewGuid().ToString("N");
 public string Name {get;set;}="";
 public string Department {get;set;}="";
 public string Phone {get;set;}="";
 public string Email {get;set;}="";
 public string Notes {get;set;}="";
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
