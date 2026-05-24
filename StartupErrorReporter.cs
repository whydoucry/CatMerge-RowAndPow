using System;
using System.IO;
using System.Runtime.InteropServices;

namespace CatMergeRowPaw
{
    internal static class StartupErrorReporter
    {
        public static void Report(Exception ex)
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "CatMergeRowPaw");
            Directory.CreateDirectory(dir);
            var logPath = Path.Combine(dir, "startup-error.log");
            File.WriteAllText(logPath, ex.ToString());

            if (OperatingSystem.IsWindows())
            {
                MessageBox(
                    IntPtr.Zero,
                    $"Не удалось запустить игру.\n\n{ex.Message}\n\nПодробности: {logPath}",
                    "Cat Merge Row Paw",
                    0x10);
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int MessageBox(IntPtr hWnd, string text, string caption, uint type);
    }
}
