using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms;

internal static class Program
{
    // Argument that opens the test window with sample formulas instead of the main window.
    internal const string FormulaPreviewArgument = "--wzory";

    [STAThread]
    private static void Main(string[] args)
    {
        // DPI (PerMonitorV2), visual styles and the default font come from the project file.
        ApplicationConfiguration.Initialize();
        using Form form = args.Contains(FormulaPreviewArgument, StringComparer.OrdinalIgnoreCase)
            ? new Formulas.FormulaPreviewForm()
            : new MainForm(Theme.SystemPrefersDark, Settings.WindowSettingsStore.ForCurrentUser());
        Application.Run(form);
    }
}
