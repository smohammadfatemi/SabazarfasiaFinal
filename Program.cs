using System.Windows.Forms;
namespace SabaZarfAsiaBackup;
internal static class Program
{
 [STAThread] static void Main(string[] args)
 {
  ApplicationConfiguration.Initialize();
  if(args.Length>=2 && args[0]=="--scheduled"){ScheduledRunner.Run(args[1]);return;}
  Application.Run(new MainForm());
 }
}