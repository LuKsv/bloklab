using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms;

internal static class Program
{
    // Argument that opens the test window with sample formulas instead of the main window.
    internal const string FormulaPreviewArgument = "--wzory";

    // Argument that skips the login and the choice of a section and opens the main window at once.
    internal const string SkipStartArgument = "--bez-logowania";

    // Argument that measures the start, saves the report and shows it instead of opening the main window.
    internal const string StartupTimeArgument = "--czas-startu";

    [STAThread]
    private static void Main(string[] args)
    {
        // DPI (PerMonitorV2), visual styles and the default font come from the project file.
        ApplicationConfiguration.Initialize();
        // Errors nobody handles go to the log and to the „Coś poszło nie tak” window; the program never vanishes without a word (UX-010).
        var errors = new Diagnostics.ErrorHandler(Diagnostics.ErrorLog.ForCurrentUser());
        errors.Install();
        try
        {
            Run(args);
        }
        catch (Exception error)
        {
            _ = errors.Handle(error);
        }
    }

    private static void Run(string[] args)
    {
        if (args.Contains(FormulaPreviewArgument, StringComparer.OrdinalIgnoreCase))
        {
            using Form preview = new Formulas.FormulaPreviewForm();
            Application.Run(preview);
            return;
        }

        // The splash screen comes first, before anything else is built (UX-006).
        ThemePalette palette = Theme.SystemPrefersDark() ? Theme.Dark : Theme.Light;
        using Start.SplashForm splash = Start.SplashForm.Open(palette);
        IReadOnlyList<Start.StartupStageResult> stages = Start.StartupRunner.Run(Start.StartupLoader.Default(), splash);
        bool measureOnly = args.Contains(StartupTimeArgument, StringComparer.OrdinalIgnoreCase);
        string? user = null;
        string? openPath = null;
        if (!measureOnly && !args.Contains(SkipStartArgument, StringComparer.OrdinalIgnoreCase))
        {
            // Login or a new account, then the choice of a section (D15); closing either window ends the program.
            splash.Finish();
            using (Accounts.LoginForm login = new(Accounts.AccountStore.ForCurrentUser(), palette))
            {
                Animation.WindowFade.In(login);
                if (login.ShowDialog() != DialogResult.OK)
                {
                    return;
                }

                user = login.LoggedInLogin;
            }

            using (Start.StartForm start = new(palette, Start.SectionRegistry.Default(static () => new MainForm()), user, Files.RecentFilesStore.ForCurrentUser().Items))
            {
                Animation.WindowFade.In(start);
                if (start.ShowDialog() != DialogResult.OK || start.Chosen != Start.StartSection.Blocks)
                {
                    return;
                }

                openPath = start.OpenPath;
            }
        }

        Help.WelcomeStore welcome = Help.WelcomeStore.ForCurrentUser();
        if (!measureOnly && welcome.ShouldShow)
        {
            // The first start: three short slides, shown once.
            splash.Finish();
            using Help.WelcomeForm slides = new(palette);
            Animation.WindowFade.In(slides);
            _ = slides.ShowDialog();
            _ = welcome.MarkShown();
        }

        var mainWindowTime = System.Diagnostics.Stopwatch.StartNew();
        using MainForm form = new(Theme.SystemPrefersDark, Settings.WindowSettingsStore.ForCurrentUser(), Files.RecentFilesStore.ForCurrentUser(), Files.AutosaveStore.ForCurrentUser()) { UserName = user };
        if (openPath is not null)
        {
            _ = form.OpenFile(openPath);
        }

        mainWindowTime.Stop();
        Start.StartupTimings timings = Start.StartupTimings.ForCurrentUser();
        string report = Start.StartupTimings.Format(stages, mainWindowTime.Elapsed, DateTime.Now);
        _ = timings.Save(report);
        if (measureOnly)
        {
            splash.Finish();
            MessageBox.Show(report, Ui.StartupReportTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        form.ConfirmUnsaved = form.AskAboutUnsavedChanges;
        Animation.WindowFade.In(form);
        splash.Finish();
        Application.Run(form);
    }
}
