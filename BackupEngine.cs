using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
namespace SabaZarfAsiaBackup;
public static class BackupEngine
{
 public static RunResult Run(BackupJob job,Action<string>? log=null){
  var watch=Stopwatch.StartNew();var result=new RunResult{JobName=job.Name};
  string target="";
  try{
   if(job.Sources.Count==0)throw new InvalidOperationException("هیچ مبدأیی تنظیم نشده است.");
   if(string.IsNullOrWhiteSpace(job.Destination))throw new InvalidOperationException("مقصد تعیین نشده است.");
   target=Path.Combine(job.Destination,SafeName(job.Name),DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));Directory.CreateDirectory(target);
   int count=0;long bytes=0;int skipped=0;
   foreach(string source in job.Sources){
    if(!Directory.Exists(source)){skipped++;log?.Invoke("مبدأ در دسترس نیست: "+source);continue;}
    string sourceLabel=SafeName(new DirectoryInfo(source).Name);
    string destRoot=Path.Combine(target,sourceLabel);Directory.CreateDirectory(destRoot);
    foreach(string file in Directory.EnumerateFiles(source,"*",SearchOption.AllDirectories)){
     if(IsInside(file,job.Destination)){continue;}
     string relative=Path.GetRelativePath(source,file);string dest=Path.Combine(destRoot,relative);Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
     using(var input=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read))
     using(var output=new FileStream(dest,FileMode.CreateNew,FileAccess.Write,FileShare.None)){input.CopyTo(output);output.Flush(true);}
     var sourceInfo=new FileInfo(file);var copyInfo=new FileInfo(dest);
     if(sourceInfo.Length!=copyInfo.Length)throw new IOException("عدم تطابق اندازه فایل: "+relative);
     if(!HashEqual(file,dest))throw new IOException("تطبیق SHA-256 ناموفق: "+relative);
     count++;bytes+=copyInfo.Length;
    }
   }
   if(count==0)throw new IOException("فایل قابل کپی پیدا نشد.");
   result.Success=skipped==0;result.FilesCopied=count;result.BytesCopied=bytes;result.TargetFolder=target;
   result.Message=skipped==0?$"موفق: {count:N0} فایل بررسی SHA-256 شد":$"با هشدار: {count:N0} فایل؛ {skipped} مبدأ در دسترس نبود";
   log?.Invoke(result.Message);
  }catch(Exception ex){result.Success=false;result.Message=ex.Message;log?.Invoke("خطا: "+ex.Message);}
  watch.Stop();result.Duration=watch.Elapsed;return result;
 }
 static bool HashEqual(string a,string b){using var sha=SHA256.Create();using var fa=File.OpenRead(a);using var fb=File.OpenRead(b);return sha.ComputeHash(fa).SequenceEqual(sha.ComputeHash(fb));}
 static bool IsInside(string file,string path){try{var fullPath=Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;return Path.GetFullPath(file).StartsWith(fullPath,StringComparison.OrdinalIgnoreCase);}catch{return false;}}
 static string SafeName(string name){foreach(char c in Path.GetInvalidFileNameChars())name=name.Replace(c,'_');return string.IsNullOrWhiteSpace(name)?"Backup":name.Trim();}
}