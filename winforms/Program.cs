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
            // Same units as the browser: 1 design px = 1 CSS px. On a 150% display the 1280x800 frame
            // is drawn 1.5x larger (fills a 1920x1200 laptop), and GDI text is re-rendered sharp.
            Application.SetHighDpiMode(HighDpiMode.DpiUnawareGdiScaled);
#endif
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
