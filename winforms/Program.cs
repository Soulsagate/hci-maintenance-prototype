using System;
using System.Windows.Forms;

namespace TrustMaint
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
#if !MONOCHECK
            // Fixed 1280x800 design in real pixels (no automatic scaling)
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
#endif
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
