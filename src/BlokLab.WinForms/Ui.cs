namespace BlokLab.WinForms;

/// <summary>
/// All user-facing texts of the Windows Forms app (Polish). Forms and controls never contain literal UI strings.
/// Texts that also exist on the website have the same names and values as in <c>BlokLab.Web.Ui</c> (docs/UX.md §9.2).
/// </summary>
public static class Ui
{
    // Application
    public const string AppName = "BlokLab";

    // Menu (Windows: the letter after & is the Alt shortcut)
    public const string MenuView = "&Widok";

    // Theme (on the website: the switch in the top bar)
    public const string ThemeLabel = "Motyw";
    public const string ThemeSystem = "systemowy";
    public const string ThemeLight = "jasny";
    public const string ThemeDark = "ciemny";

    // Test window with sample formulas (dotnet run -- --wzory)
    public const string FormulaPreviewTitle = "BlokLab: podgląd wzorów";
}
