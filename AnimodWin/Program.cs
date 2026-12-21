namespace AnimodWin;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // نسخة واحدة فقط من التطبيق
        using var mutex = new Mutex(true, "animod-single-instance", out bool first);
        if (!first) return;

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApp());
    }
}
