using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

[assembly: AssemblyTitle("Omer Cleaner")]
[assembly: AssemblyProduct("Omer Cleaner")]
[assembly: AssemblyDescription("PC cleaner, startup manager, disk analyzer and uninstaller")]
[assembly: AssemblyCompany("Omer Osman")]
[assembly: AssemblyCopyright("Omer Osman")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace OmerCleaner
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            try { Native.SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) Theme.InitScale(g.DpiX);
            Lang.Load();
            Application.ThreadException += delegate (object s, System.Threading.ThreadExceptionEventArgs e)
            {
                try { Dialog.Info(null, Lang.T("app.name"), e.Exception.Message, false); } catch { }
            };
            Application.Run(new MainForm());
        }
    }
}
