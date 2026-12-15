using BlokLab.WinForms.Accounts;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Diagnostics;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Help;
using BlokLab.WinForms.Pages;
using BlokLab.WinForms.Photo;
using BlokLab.WinForms.Settings;
using BlokLab.WinForms.Solving;
using BlokLab.WinForms.Start;
using BlokLab.WinForms.Theming;
using BlokLab.WinForms.Toasts;

namespace BlokLab.WinForms.Tests.Theming;

/// <summary>Every window in both themes: no light backgrounds in the dark one, readable text in both (UX-028).</summary>
public class AllWindowsThemeTests
{
    private static readonly string[] Names =
    [
        "Main", "Start", "Login", "Welcome", "Splash", "Tasks", "Practice", "Circuits", "Text", "Expression",
        "Photo", "Settings", "Shortcuts", "Error", "FormulaPreview",
    ];

    public static TheoryData<string, bool> Windows
    {
        get
        {
            var data = new TheoryData<string, bool>();
            foreach (string name in Names)
            {
                data.Add(name, true);
                data.Add(name, false);
            }

            return data;
        }
    }

    private static Form Create(string name, ThemePalette palette, MainForm main) => name switch
    {
        "Main" => main,
        "Start" => new StartForm(palette),
        "Login" => new LoginForm(new AccountStore(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json")), palette),
        "Welcome" => new WelcomeForm(palette),
        "Splash" => new SplashForm(palette),
        "Tasks" => new TasksForm(palette),
        "Practice" => new PracticeForm(palette),
        "Circuits" => new CircuitsForm(palette),
        "Text" => new TextForm(palette),
        "Expression" => new ExpressionForm(palette),
        "Photo" => new PhotoForm(palette, null, null),
        "Settings" => new SettingsForm(main),
        "Shortcuts" => new ShortcutHelpForm(main.Shortcuts, palette),
        "Error" => new ErrorForm(new IOException("x"), null, palette),
        _ => new FormulaPreviewForm(),
    };

    private static IEnumerable<Control> Descendants(Control root) =>
        root.Controls.Cast<Control>().SelectMany(child => Descendants(child).Prepend(child));

    // The colour a control really sits on: the first opaque back colour going up.
    private static Color Behind(Control control)
    {
        for (Control? current = control; current is not null; current = current.Parent)
        {
            if (current.BackColor.A == 255)
            {
                return current.BackColor;
            }
        }

        return SystemColors.Control;
    }

    // Controls that paint themselves with their own colours are checked by their own tests.
    private static bool PaintsItself(Control control) =>
        control is SectionCard or CardPanel or AccentButton or ToastView or PaletteTool or TileButton or ChipButton or ThinProgressBar
            or BlokLab.WinForms.Canvas.DiagramCanvas or MathView or RichTextView or StepHeader or Panel { Tag: "own" };

    [Theory]
    [MemberData(nameof(Windows))]
    public void EveryWindow_HasReadableTextAndNoLightBackgroundsInTheDarkTheme(string name, bool dark)
    {
        ThemePalette palette = dark ? Theme.Dark : Theme.Light;
        using var main = new MainForm(() => false) { ThemeMode = dark ? ThemeMode.Dark : ThemeMode.Light };
        using Form form = Create(name, palette, main);
        Theme.Apply(form, palette);

        var problems = new List<string>();
        foreach (Control control in Descendants(form).Prepend(form))
        {
            if (PaintsItself(control) || control.Parent is { } parent && IsInsideSelfPainted(parent))
            {
                continue;
            }

            Color back = Behind(control);
            bool container = control is Form or Panel or TabPage or GroupBox or TextBoxBase or ListBox or ComboBox or TabControl or SplitContainer or ToolStrip;
            if (dark && container && control.BackColor.A == 255 && Lightness(back) > 0.5)
            {
                problems.Add($"{control.GetType().Name} '{control.Name}' has a light background {back} in the dark theme");
            }

            bool hasText = control is Label or ButtonBase or GroupBox or TextBoxBase or ComboBox or ListBox && !string.IsNullOrWhiteSpace(control.Text);
            if (hasText && control.Visible && CssTokens.Contrast(control.ForeColor, back) < 3.0)
            {
                problems.Add($"{control.GetType().Name} '{control.Name}' text {control.ForeColor} on {back} has contrast {CssTokens.Contrast(control.ForeColor, back):0.0}");
            }
        }

        Assert.True(problems.Count == 0, $"{name} ({(dark ? "dark" : "light")}):\n" + string.Join("\n", problems));
    }

    private static bool IsInsideSelfPainted(Control control)
    {
        for (Control? current = control; current is not null; current = current.Parent)
        {
            if (PaintsItself(current))
            {
                return true;
            }
        }

        return false;
    }

    private static double Lightness(Color color) => ((0.2126 * color.R) + (0.7152 * color.G) + (0.0722 * color.B)) / 255.0;
}
