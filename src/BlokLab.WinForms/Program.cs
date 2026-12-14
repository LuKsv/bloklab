using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms;

internal static class Program
{
    // Argument that opens the test window with sample formulas instead of the main window.
    internal const string FormulaPreviewArgument = "--wzory";

    // Argument that skips the login and the choice of a section and opens the main window at once.
    internal const string SkipStartArgument = "--bez-logowania";

    [STAThread]
    private static void Main(string[] args)
    {
        // DPI (PerMonitorV2), visual styles and the default font come from the project file.
        ApplicationConfiguration.Initialize();
        if (args.Contains(FormulaPreviewArgument, StringComparer.OrdinalIgnoreCase))
        {
            using Form preview = new Formulas.FormulaPreviewForm();
            Application.Run(preview);
            return;
        }

        // The splash screen comes first, before anything else is built (UX-006).
        ThemePalette palette = Theme.SystemPrefersDark() ? Theme.Dark : Theme.Light;
        using Start.SplashForm splash = Start.SplashForm.Open(palette);
        Start.StartupRunner.Run(Start.StartupLoader.Default(), splash);
        string? user = null;
        if (!args.Contains(SkipStartArgument, StringComparer.OrdinalIgnoreCase))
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

            using (Start.StartForm start = new(palette))
            {
                Animation.WindowFade.In(start);
                if (start.ShowDialog() != DialogResult.OK || start.Chosen != Start.StartSection.Blocks)
                {
                    return;
                }
            }
        }

        using MainForm form = new(Theme.SystemPrefersDark, Settings.WindowSettingsStore.ForCurrentUser(), Files.RecentFilesStore.ForCurrentUser(), Files.AutosaveStore.ForCurrentUser()) { UserName = user };
        form.ConfirmUnsaved = form.AskAboutUnsavedChanges;
        Animation.WindowFade.In(form);
        splash.Finish();
        Application.Run(form);
    }
}
