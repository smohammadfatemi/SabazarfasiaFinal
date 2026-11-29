using System;
using System.Windows.Forms;

namespace SabaZarfAsiaBackup;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
