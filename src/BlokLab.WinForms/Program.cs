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
        bool skipStart = measureOnly || args.Contains(SkipStartArgument, StringComparer.OrdinalIgnoreCase);
        string? user = null;
        bool welcomeChecked = false;
        bool forceStart = false;
        while (true)
        {
            string? openPath = null;
            string? alwaysSection = null;
            bool sectionChosen = false;
            Start.StartSection chosen = Start.StartSection.Blocks;
            if (!skipStart)
            {
                // Login or a new account (once), then the choice of a section (D15); closing either window ends the program.
                if (user is null)
                {
                    splash.Finish();
                    using Accounts.LoginForm login = new(Accounts.AccountStore.ForCurrentUser(), palette);
                    Animation.WindowFade.In(login);
                    if (login.ShowDialog() != DialogResult.OK)
                    {
                        return;
                    }

                    user = login.LoggedInLogin;
                }

                // A remembered section skips the choice (UX-019); Plik → „Zmień dział…” brings the choice back.
                string? remembered = Settings.WindowSettingsStore.ForCurrentUser().Load()?.AlwaysSection;
                Start.SectionRegistry sections = Start.SectionRegistry.Default(static () => new MainForm(), () => new Laplace.LaplaceForm(palette, Settings.LaplaceWindowSettingsStore.ForCurrentUser()) { ThemeChoice = ThemeMode.System });
                if (!forceStart && remembered is not null && sections.Find(remembered) is { IsAvailable: true } rememberedSection)
                {
                    alwaysSection = remembered;
                    chosen = rememberedSection.Kind;
                }
                else
                {
                    using Start.StartForm start = new(palette, sections, user, Files.RecentFilesStore.ForCurrentUser().Items) { RememberChoice = remembered is not null };
                    Animation.WindowFade.In(start);
                    if (start.ShowDialog() != DialogResult.OK || start.Chosen is not (Start.StartSection.Blocks or Start.StartSection.Laplace))
                    {
                        return;
                    }

                    chosen = start.Chosen.Value;
                    openPath = start.OpenPath;
                    alwaysSection = start.RememberChoice ? sections.Find(start.Chosen.Value)?.Id : null;
                    sectionChosen = true;
                }
            }

            if (!welcomeChecked && !measureOnly)
            {
                welcomeChecked = true;
                Help.WelcomeStore welcome = Help.WelcomeStore.ForCurrentUser();
                if (welcome.ShouldShow)
                {
                    // The first start: three short slides, shown once.
                    splash.Finish();
                    using Help.WelcomeForm slides = new(palette);
                    Animation.WindowFade.In(slides);
                    _ = slides.ShowDialog();
                    _ = welcome.MarkShown();
                }
            }

            if (chosen == Start.StartSection.Laplace)
            {
                // The section of the Laplace transform has its own window (LDZ-002); the remembered choice is kept in the settings.
                if (sectionChosen)
                {
                    RememberSection(alwaysSection);
                }

                using Laplace.LaplaceForm laplace = new(palette) { ThemeChoice = ThemeMode.System, AlwaysSection = alwaysSection };
                Animation.WindowFade.In(laplace);
                splash.Finish();
                Application.Run(laplace);
                if (laplace.AlwaysSection != alwaysSection)
                {
                    // Changed in the settings of the window.
                    RememberSection(laplace.AlwaysSection);
                }

                if (!laplace.ChangeSectionRequested)
                {
                    return;
                }

                forceStart = true;
                continue;
            }

            var mainWindowTime = System.Diagnostics.Stopwatch.StartNew();
            using MainForm form = new(Theme.SystemPrefersDark, Settings.WindowSettingsStore.ForCurrentUser(), Files.RecentFilesStore.ForCurrentUser(), Files.AutosaveStore.ForCurrentUser()) { UserName = user };
            if (sectionChosen || alwaysSection is not null)
            {
                form.AlwaysSection = alwaysSection;
            }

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
            if (!form.ChangeSectionRequested)
            {
                return;
            }

            forceStart = true;
        }
    }

    // The start screen's „Zawsze otwieraj ten dział” for a section other than the block diagrams, whose window saves it itself.
    private static void RememberSection(string? section)
    {
        Settings.WindowSettingsStore store = Settings.WindowSettingsStore.ForCurrentUser();
        if (store.Load() is { } saved && saved.AlwaysSection != section)
        {
            _ = store.Save(saved with { AlwaysSection = section });
        }
    }
}
