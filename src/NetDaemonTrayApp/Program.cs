namespace NetDaemonTrayApp;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        // Configure WinForms and run a headless ApplicationContext for tray-only app
        ApplicationConfiguration.Initialize();
        Application.Run(new TrayAppContext());
    }
}

