using System.Text.Json;
namespace SabaZarfAsiaBackup;
public static class ScheduledRunner
{
 static string ConfigPath=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"SabaZarfAsiaBackup","settings.json");
 public static void Run(string id)
 {
  try{
   if(!File.Exists(ConfigPath))return;
   var cfg=JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(ConfigPath));
   var job=cfg?.Jobs.FirstOrDefault(x=>x.Id==id&&x.Enabled);
   if(job==null)return;
   var result=BackupEngine.Run(job,Log);
   Log($"اجرای زمان‌بندی {job.Name}: {(result.Success?"موفق":"ناموفق")} - {result.Message}");
   var email=cfg?.Email ?? new EmailSettings();
   if((result.Success&&email.NotifySuccess)||(!result.Success&&email.NotifyFailure)){
    try{
     var body=$"وظیفه: {job.Name}\nوضعیت: {(result.Success?"موفق":"ناموفق")}\nتعداد فایل: {result.FilesCopied:N0}\nمدت: {result.Duration}\nپیام: {result.Message}\nمسیر: {result.TargetFolder}\nزمان: {DateTime.Now}";
     EmailNotifier.Send(email,$"بکاپ {(result.Success?"موفق":"ناموفق")} - {job.Name}",body);
     Log("اعلان ایمیلی ارسال شد.");
    }catch(Exception mailEx){Log("ارسال ایمیل ناموفق: "+mailEx.Message);}
   }
  }catch(Exception ex){Log("Scheduled error: "+ex);}
 }
 static void Log(string s){try{var d=Path.GetDirectoryName(ConfigPath)!;Directory.CreateDirectory(d);File.AppendAllText(Path.Combine(d,"backup-log.txt"),"["+DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+"] "+s+Environment.NewLine);}catch{}}
}