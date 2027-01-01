using System;
using System.Windows.Forms;

namespace AdbDebloater
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            // Optional headless self-test: AdbDebloater.exe --selftest <outfile>
            if (args.Length >= 1 && string.Equals(args[0], "--selftest", StringComparison.OrdinalIgnoreCase))
            {
                string outFile = args.Length >= 2 ? args[1] : "selftest.txt";
                string report = SelfTest.Run();
                System.IO.File.WriteAllText(outFile, report);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
