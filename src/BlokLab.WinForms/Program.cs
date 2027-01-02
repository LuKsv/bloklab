// Przestrzeń nazw motywów.
using BlokLab.WinForms.Theming;

// Przestrzeń nazw aplikacji Windows Forms.
namespace BlokLab.WinForms;

// Punkt startu programu.
internal static class Program
{
    // Argument that opens the test window with sample formulas instead of the main window.
    internal const string FormulaPreviewArgument = "--wzory";

    // Argument that skips the login and the choice of a section and opens the main window at once.
    internal const string SkipStartArgument = "--bez-logowania";

    // Argument that measures the start, saves the report and shows it instead of opening the main window.
    internal const string StartupTimeArgument = "--czas-startu";

    // Atrybut: wątek STA (wymagany przez okna Windows).
    [STAThread]
    private static void Main(string[] args)
    {
        // DPI (PerMonitorV2), visual styles and the default font come from the project file.
        ApplicationConfiguration.Initialize();
        // Errors nobody handles go to the log and to the „Coś poszło nie tak” window; the program never vanishes without a word (UX-010).
        var errors = new Diagnostics.ErrorHandler(Diagnostics.ErrorLog.ForCurrentUser());
        // Łapanie nieobsłużonych błędów.
        errors.Install();
        // Próbujemy…
        try
        {
            // …uruchomić program.
            Run(args);
        }
        // Nieobsłużony błąd…
        catch (Exception error)
        {
            // …okno „Coś poszło nie tak”.
            _ = errors.Handle(error);
        }
    }

    // Właściwe uruchomienie.
    private static void Run(string[] args)
    {
        // Argument podglądu wzorów…
        if (args.Contains(FormulaPreviewArgument, StringComparer.OrdinalIgnoreCase))
        {
            // …okno podglądu…
            using Form preview = new Formulas.FormulaPreviewForm();
            // …uruchamiamy…
            Application.Run(preview);
            // …koniec.
            return;
        }

        // The splash screen comes first, before anything else is built (UX-006).
        ThemePalette palette = Theme.SystemPrefersDark() ? Theme.Dark : Theme.Light;
        // Ekran startowy.
        using Start.SplashForm splash = Start.SplashForm.Open(palette);
        // Etapy startu (z czasami).
        IReadOnlyList<Start.StartupStageResult> stages = Start.StartupRunner.Run(Start.StartupLoader.Default(), splash);
        // Tylko pomiar czasu startu.
        bool measureOnly = args.Contains(StartupTimeArgument, StringComparer.OrdinalIgnoreCase);
        // Pominięcie ekranu wyboru działu.
        bool skipStart = measureOnly || args.Contains(SkipStartArgument, StringComparer.OrdinalIgnoreCase);
        // Zalogowany użytkownik.
        string? user = null;
        // Czy sprawdzono powitanie.
        bool welcomeChecked = false;
        // Wymuszenie ekranu wyboru.
        bool forceStart = false;
        // Pętla: po zmianie działu wracamy na start.
        while (true)
        {
            // Plik do otwarcia.
            string? openPath = null;
            // Dział zapamiętany na start.
            string? alwaysSection = null;
            // Czy wybrano dział.
            bool sectionChosen = false;
            // Wybrany dział.
            Start.StartSection chosen = Start.StartSection.Blocks;
            // Bez pomijania…
            if (!skipStart)
            {
                // Login or a new account (once), then the choice of a section (D15); closing either window ends the program.
                if (user is null)
                {
                    // …ekran startowy znika…
                    splash.Finish();
                    // …okno logowania…
                    using Accounts.LoginForm login = new(Accounts.AccountStore.ForCurrentUser(), palette);
                    // …płynne pojawienie…
                    Animation.WindowFade.In(login);
                    // …anulowano…
                    if (login.ShowDialog() != DialogResult.OK)
                    {
                        // …koniec.
                        return;
                    }

                    // Nazwa użytkownika.
                    user = login.LoggedInLogin;
                }

                // A remembered section skips the choice (UX-019); Plik → „Zmień dział…” brings the choice back.
                string? remembered = Settings.WindowSettingsStore.ForCurrentUser().Load()?.AlwaysSection;
                // Rejestr działów.
                Start.SectionRegistry sections = Start.SectionRegistry.Default(static () => new MainForm(), () => new Laplace.LaplaceForm(palette, Settings.LaplaceWindowSettingsStore.ForCurrentUser()) { ThemeChoice = ThemeMode.System }.UseUserFiles(), () => new Electrical.ElectricalForm(palette), () => new Mechanical.MechanicalForm(palette));
                // Zapamiętany dział jest dostępny…
                if (!forceStart && remembered is not null && sections.Find(remembered) is { IsAvailable: true } rememberedSection)
                {
                    // …zapamiętujemy…
                    alwaysSection = remembered;
                    // …wybieramy go.
                    chosen = rememberedSection.Kind;
                }
                // Inaczej…
                else
                {
                    // …okno wyboru działu…
                    using Start.StartForm start = new(palette, sections, user, Files.RecentFilesStore.ForCurrentUser().Items) { RememberChoice = remembered is not null };
                    // …płynne pojawienie…
                    Animation.WindowFade.In(start);
                    // …anulowano albo zły dział…
                    if (start.ShowDialog() != DialogResult.OK || start.Chosen is not (Start.StartSection.Blocks or Start.StartSection.Laplace or Start.StartSection.Electrical or Start.StartSection.Mechanical))
                    {
                        // …koniec.
                        return;
                    }

                    // Wybrany dział.
                    chosen = start.Chosen.Value;
                    // Plik do otwarcia.
                    openPath = start.OpenPath;
                    // Zapamiętany dział, gdy zaznaczono „zawsze”.
                    alwaysSection = start.RememberChoice ? sections.Find(start.Chosen.Value)?.Id : null;
                    // Wybrano.
                    sectionChosen = true;
                }
            }

            // Powitanie jeszcze nie sprawdzone…
            if (!welcomeChecked && !measureOnly)
            {
                // …sprawdzone…
                welcomeChecked = true;
                // …stan powitania…
                Help.WelcomeStore welcome = Help.WelcomeStore.ForCurrentUser();
                // …trzeba pokazać…
                if (welcome.ShouldShow)
                {
                    // The first start: three short slides, shown once.
                    splash.Finish();
                    // …okno powitania…
                    using Help.WelcomeForm slides = new(palette);
                    // …płynne pojawienie…
                    Animation.WindowFade.In(slides);
                    // …modalnie…
                    _ = slides.ShowDialog();
                    // …zapamiętujemy.
                    _ = welcome.MarkShown();
                }
            }

            // Dział „Układy mechaniczne”…
            if (chosen == Start.StartSection.Mechanical)
            {
                // …zapamiętany wybór…
                if (sectionChosen)
                {
                    // …zapisujemy.
                    RememberSection(alwaysSection);
                }

                // …okno działu…
                using Mechanical.MechanicalForm mechanical = new(palette);
                // …pojawia się płynnie…
                Animation.WindowFade.In(mechanical);
                // …ekran startowy znika…
                splash.Finish();
                // …okno działa…
                Application.Run(mechanical);
                // …bez zmiany działu koniec…
                if (!mechanical.ChangeSectionRequested)
                {
                    // Koniec.
                    return;
                }

                // …inaczej ekran startowy od początku pętli.
                forceStart = true;
                // Od początku.
                continue;
            }

            // Dział „Układy elektryczne”…
            if (chosen == Start.StartSection.Electrical)
            {
                // …zapamiętany wybór…
                if (sectionChosen)
                {
                    // …zapisujemy.
                    RememberSection(alwaysSection);
                }

                // …okno działu…
                using Electrical.ElectricalForm electrical = new(palette);
                // …pojawia się płynnie…
                Animation.WindowFade.In(electrical);
                // …ekran startowy znika…
                splash.Finish();
                // …okno działa…
                Application.Run(electrical);
                // …bez zmiany działu koniec…
                if (!electrical.ChangeSectionRequested)
                {
                    // Koniec.
                    return;
                }

                // …inaczej ekran startowy od początku pętli.
                forceStart = true;
                // Od początku.
                continue;
            }

            // Dział Laplace’a…
            if (chosen == Start.StartSection.Laplace)
            {
                // The section of the Laplace transform has its own window (LDZ-002); the remembered choice is kept in the settings.
                if (sectionChosen)
                {
                    // …zapamiętujemy dział…
                    RememberSection(alwaysSection);
                }

                // …okno działu…
                using Laplace.LaplaceForm laplace = new(palette) { ThemeChoice = ThemeMode.System, AlwaysSection = alwaysSection };
                // …płynne pojawienie…
                Animation.WindowFade.In(laplace);
                // …ekran startowy znika…
                splash.Finish();
                // …uruchamiamy…
                Application.Run(laplace);
                // …zmieniono zapamiętany dział…
                if (laplace.AlwaysSection != alwaysSection)
                {
                    // Changed in the settings of the window.
                    RememberSection(laplace.AlwaysSection);
                }

                // …nie zmieniono działu…
                if (!laplace.ChangeSectionRequested)
                {
                    // …koniec…
                    return;
                }

                // …inaczej wracamy na start…
                forceStart = true;
                // …od początku pętli.
                continue;
            }

            // Pomiar czasu okna głównego.
            var mainWindowTime = System.Diagnostics.Stopwatch.StartNew();
            // Okno główne.
            using MainForm form = new(Theme.SystemPrefersDark, Settings.WindowSettingsStore.ForCurrentUser(), Files.RecentFilesStore.ForCurrentUser(), Files.AutosaveStore.ForCurrentUser()) { UserName = user };
            // Wybrano dział…
            if (sectionChosen || alwaysSection is not null)
            {
                // …zapamiętany dział.
                form.AlwaysSection = alwaysSection;
            }

            // Plik do otwarcia…
            if (openPath is not null)
            {
                // …otwieramy.
                _ = form.OpenFile(openPath);
            }

            // Koniec pomiaru.
            mainWindowTime.Stop();
            // Magazyn czasów.
            Start.StartupTimings timings = Start.StartupTimings.ForCurrentUser();
            // Raport czasu startu.
            string report = Start.StartupTimings.Format(stages, mainWindowTime.Elapsed, DateTime.Now);
            // Zapisujemy.
            _ = timings.Save(report);
            // Tylko pomiar…
            if (measureOnly)
            {
                // …ekran startowy znika…
                splash.Finish();
                // …raport…
                MessageBox.Show(report, Ui.StartupReportTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
                // …koniec.
                return;
            }

            // Pytanie o niezapisane zmiany.
            form.ConfirmUnsaved = form.AskAboutUnsavedChanges;
            // Płynne pojawienie.
            Animation.WindowFade.In(form);
            // Ekran startowy znika.
            splash.Finish();
            // Uruchamiamy okno.
            Application.Run(form);
            // Nie zmieniono działu…
            if (!form.ChangeSectionRequested)
            {
                // …koniec.
                return;
            }

            // Wracamy na start.
            forceStart = true;
        }
    }

    // The start screen's „Zawsze otwieraj ten dział” for a section other than the block diagrams, whose window saves it itself.
    private static void RememberSection(string? section)
    {
        // Magazyn ustawień.
        Settings.WindowSettingsStore store = Settings.WindowSettingsStore.ForCurrentUser();
        // Inny zapamiętany dział…
        if (store.Load() is { } saved && saved.AlwaysSection != section)
        {
            // …zapisujemy.
            _ = store.Save(saved with { AlwaysSection = section });
        }
    }
}
