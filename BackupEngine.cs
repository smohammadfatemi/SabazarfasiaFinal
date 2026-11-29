using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
namespace SabaZarfAsiaBackup;
public static class BackupEngine
{
 public static RunResult Run(BackupJob job,Action<string>? log=null,Action<string>? progress=null){
  var watch=Stopwatch.StartNew();var result=new RunResult{JobName=job.Name};string stage="";
  try{
   if(job.Sources.Count==0)throw new InvalidOperationException("هیچ مبدأیی تنظیم نشده است.");
   if(string.IsNullOrWhiteSpace(job.Destination))throw new InvalidOperationException("مقصد تعیین نشده است.");
   string baseDir=Path.Combine(job.Destination,SafeName(job.Name));
   foreach(string sourcePath in job.Sources.Where(Directory.Exists)) {
    if(IsDirectoryInside(baseDir,sourcePath))throw new InvalidOperationException("محل ذخیره بکاپ نباید داخل یکی از پوشه‌های مبدأ باشد؛ برای جلوگیری از بکاپ گرفتن از بکاپ، مقصد را بیرون از مبدأ انتخاب کنید.");
   }
   Directory.CreateDirectory(baseDir);
   string stamp=DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
   string final=Path.Combine(baseDir,stamp);stage=final+".inprogress";Directory.CreateDirectory(stage);
   int count=0;long bytes=0;int skipped=0;int sourceIndex=0;
   foreach(string source in job.Sources){
    sourceIndex++;
    if(!Directory.Exists(source)){skipped++;log?.Invoke("مبدأ در دسترس نیست: "+source);continue;}
    string sourceLabel=$"{sourceIndex:00}_{SafeName(new DirectoryInfo(source).Name)}";string destRoot=Path.Combine(stage,sourceLabel);
    foreach(string file in Directory.EnumerateFiles(source,"*",SearchOption.AllDirectories)){
     progress?.Invoke("در حال انتقال: "+Path.GetFileName(file));
     if(IsInside(file,job.Destination))continue;
     string relative=Path.GetRelativePath(source,file);string dest=Path.Combine(destRoot,relative);Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
     using(var input=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read))
     using(var output=new FileStream(dest,FileMode.CreateNew,FileAccess.Write,FileShare.None)){input.CopyTo(output);output.Flush(true);}
     var si=new FileInfo(file);var di=new FileInfo(dest);if(si.Length!=di.Length)throw new IOException("عدم تطابق اندازه فایل: "+relative);
     if(!HashEqual(file,dest))throw new IOException("تطبیق SHA-256 ناموفق: "+relative);
     count++;bytes+=di.Length;
     if(count%25==0)progress?.Invoke($"انتقال {count:N0} فایل | {FormatBytes(bytes)}");
    }
   }
   if(count==0)throw new IOException("فایل قابل کپی پیدا نشد.");
   Directory.Move(stage,final);stage="";
   result.Success=skipped==0;result.FilesCopied=count;result.BytesCopied=bytes;result.TargetFolder=final;
   result.Message=skipped==0?$"موفق: {count:N0} فایل با SHA-256 بررسی شد":$"هشدار: {count:N0} فایل؛ {skipped} مبدأ ناموفق";
   log?.Invoke(result.Message);
   progress?.Invoke($"تأیید صحت {count:N0} فایل با SHA-256 تکمیل شد.");
  }catch(Exception ex){result.Success=false;result.Message=ex.Message;log?.Invoke("خطا: "+ex.Message);try{if(stage.Length>0&&Directory.Exists(stage))Directory.Delete(stage,true);}catch{}}
  watch.Stop();result.Duration=watch.Elapsed;return result;
 }
 static bool HashEqual(string a,string b){using var sha=SHA256.Create();using var fa=File.OpenRead(a);using var fb=File.OpenRead(b);return sha.ComputeHash(fa).SequenceEqual(sha.ComputeHash(fb));}
 static bool IsDirectoryInside(string candidate,string parent){try{string p=Path.GetFullPath(parent).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar)+Path.DirectorySeparatorChar;string c=Path.GetFullPath(candidate).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar)+Path.DirectorySeparatorChar;return c.StartsWith(p,StringComparison.OrdinalIgnoreCase);}catch{return false;}}
 static bool IsInside(string file,string path){try{var root=Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;return Path.GetFullPath(file).StartsWith(root,StringComparison.OrdinalIgnoreCase);}catch{return false;}}
 static string FormatBytes(long b){string[] u={"B","KB","MB","GB","TB"};double v=b;int i=0;while(v>=1024&&i<u.Length-1){v/=1024;i++;}return $"{v:N1} {u[i]}";}
 static string SafeName(string name){foreach(char c in Path.GetInvalidFileNameChars())name=name.Replace(c,'_');return string.IsNullOrWhiteSpace(name)?"Backup":name.Trim();}
}