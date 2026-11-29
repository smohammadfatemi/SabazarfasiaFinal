using System.Diagnostics;
using System.Windows.Forms;
namespace SabaZarfAsiaBackup;
public static class TaskSchedule
{
 public static void Remove(BackupJob j){Run($"/Delete /TN \"SabaZarfAsia_{j.Id}\" /F",true);}
 public static void Apply(BackupJob j){
  Remove(j);if(!j.ScheduleEnabled||!j.Enabled)return;
  string exe=Environment.ProcessPath??Application.ExecutablePath;
  string tr=$"\"{exe}\" --scheduled {j.Id}";
  Run($"/Create /TN \"SabaZarfAsia_{j.Id}\" /TR \"{tr}\" /SC DAILY /ST {j.ScheduleTime} /F",false);
 }
 static void Run(string args,bool ignore){using var p=Process.Start(new ProcessStartInfo("schtasks.exe",args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true});p?.WaitForExit();if(!ignore&&p?.ExitCode!=0)throw new InvalidOperationException("خطای schtasks: "+p?.StandardError.ReadToEnd());}
}