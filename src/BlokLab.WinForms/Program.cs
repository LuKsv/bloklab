namespace BlokLab.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // DPI (PerMonitorV2), visual styles and the default font come from the project file.
        ApplicationConfiguration.Initialize();
        using var form = new MainForm();
        Application.Run(form);
    }
}
