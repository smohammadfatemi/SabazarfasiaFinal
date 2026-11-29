using System.Diagnostics;
using System.IO;

namespace SabaZarfAsiaBackup;

public static class BackupEngine
{
    public static RunResult Run(BackupJob job, Action<string>? log = null)
    {
        var sw = Stopwatch.StartNew();
        var result = new RunResult { JobName = job.Name };
        try
        {
            if (job.Sources.Count == 0) throw new InvalidOperationException("هیچ مسیر مبدأ تنظیم نشده است.");
            if (string.IsNullOrWhiteSpace(job.Destination)) throw new InvalidOperationException("مسیر مقصد تعیین نشده است.");
            var stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            var target = Path.Combine(job.Destination, SafeName(job.Name), stamp);
            Directory.CreateDirectory(target);
            int count = 0; long bytes = 0;
            foreach (var source in job.Sources)
            {
                if (!Directory.Exists(source)) { log?.Invoke($"مسیر مبدأ در دسترس نیست: {source}"); continue; }
                var sourceName = SafeName(new DirectoryInfo(source).Name);
                var destRoot = Path.Combine(target, sourceName);
                foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
                {
                    var relative = Path.GetRelativePath(source, file);
                    var dest = Path.Combine(destRoot, relative);
                    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                    using var input = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read);
                    using var output = new FileStream(dest, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                    input.CopyTo(output);
                    output.Flush(true);
                    var sourceInfo = new FileInfo(file); var copiedInfo = new FileInfo(dest);
                    if (sourceInfo.Length != copiedInfo.Length) throw new IOException("بررسی اندازه فایل ناموفق: " + relative);
                    count++; bytes += copiedInfo.Length;
                }
            }
            if (count == 0) throw new IOException("هیچ فایلی برای پشتیبان‌گیری پیدا نشد.");
            result.Success = true; result.FilesCopied = count; result.BytesCopied = bytes; result.TargetFolder = target;
            result.Message = $"پشتیبان موفق: {count:N0} فایل، {bytes:N0} بایت";
            log?.Invoke(result.Message);
        }
        catch (Exception ex)
        {
            result.Success = false; result.Message = ex.Message;
            log?.Invoke("خطا: " + ex.Message);
        }
        sw.Stop(); result.Duration = sw.Elapsed;
        return result;
    }
    private static string SafeName(string value)
    {
        foreach (var c in Path.GetInvalidFileNameChars()) value = value.Replace(c, '_');
        return string.IsNullOrWhiteSpace(value) ? "Backup" : value.Trim();
    }
}