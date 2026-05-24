using System;

namespace CatMergeRowPaw
{
    public static class Program
    {
        [STAThread]
        static void Main()
        {
            try
            {
                using var game = new Game1();
                game.Run();
            }
            catch (Exception ex)
            {
                StartupErrorReporter.Report(ex);
            }
        }
    }
}
