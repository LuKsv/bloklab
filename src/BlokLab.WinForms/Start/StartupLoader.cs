// Biblioteka pomiaru czasu; potem przestrzenie nazw projektu.
using System.Diagnostics;
using BlokLab.Algebra.Display;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Equations;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.WinForms.Examples;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Settings;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw ekranu startowego.
namespace BlokLab.WinForms.Start;

/// <summary>
/// The real work behind the splash screen (D21): warms up the algebra engine, solves an example (Mason, transformations, Cramer),
/// lays out a formula, loads the fonts and the settings. The progress is counted from the stages done, not from a clock.
/// A stage that fails does not stop the start (the program just does that work later, when it is needed); the warm-up
/// only calls pure functions, so it changes no result.
/// </summary>
// Wczytywanie przy starcie (rozgrzewka etapami).
public sealed class StartupLoader
{
    // Przykład do rozgrzewki.
    private const string WarmUpExample = "07-ogata-zazebione.blok";

    /// <summary>A loader that runs <paramref name="stages"/> in order.</summary>
    // Konstruktor.
    public StartupLoader(IReadOnlyList<StartupStage> stages)
    {
        // Etapy nie mogą być null.
        ArgumentNullException.ThrowIfNull(stages);
        // Etapy.
        Stages = stages;
    }

    /// <summary>The stages, in the order they run.</summary>
    // Etapy.
    public IReadOnlyList<StartupStage> Stages { get; }

    /// <summary>The loader of the program: algebra, an example, formulas, fonts and settings.</summary>
    // Domyślne etapy: algebra, przykład, wzory, czcionki, ustawienia.
    public static StartupLoader Default() => new(
    [
        new StartupStage(Ui.StartupAlgebra, WarmUpAlgebra),
        new StartupStage(Ui.StartupExample, WarmUpExample_),
        new StartupStage(Ui.StartupFormulas, WarmUpFormulas),
        new StartupStage(Ui.StartupFonts, WarmUpFonts),
        new StartupStage(Ui.StartupSettings, WarmUpSettings),
    ]);

    /// <summary>Runs every stage and reports <c>(fraction done, status line)</c> before each stage and at the end.</summary>
    /// <param name="report">Called on the thread that runs the stages.</param>
    /// <returns>The time and the outcome of every stage.</returns>
    // Wykonuje etapy, zgłaszając postęp; zwraca czasy.
    public IReadOnlyList<StartupStageResult> Run(Action<double, string> report)
    {
        // Zgłaszanie nie może być null.
        ArgumentNullException.ThrowIfNull(report);
        // Wyniki.
        List<StartupStageResult> results = [];
        // Dla każdego etapu…
        for (int index = 0; index < Stages.Count; index++)
        {
            // …etap…
            StartupStage stage = Stages[index];
            // …postęp…
            report(index / (double)Stages.Count, stage.Name);
            // …stoper…
            var watch = Stopwatch.StartNew();
            // …bez błędu…
            bool failed = false;
            // …próbujemy…
            try
            {
                // …wykonać…
                stage.Work();
            }
            // …błąd…
            catch (Exception)
            {
                // …zapamiętujemy (start idzie dalej)…
                failed = true;
            }

            // …wynik.
            results.Add(new StartupStageResult(stage.Name, watch.Elapsed, failed));
        }

        // Gotowe.
        report(1, Ui.SplashReady);
        // Wyniki.
        return results;
    }

    // Rozgrzewka algebry.
    private static void WarmUpAlgebra()
    {
        // Parsujemy wzór.
        _ = ExprParser.Parse("G1G2/(1+G1G2H1)");
        // I drugi.
        _ = ExprParser.Parse("ω_n^2/(s^2+2ζω_n s+ω_n^2)");
    }

    // Rozgrzewka przykładu.
    private static void WarmUpExample_()
    {
        // Plik.
        string file = ExampleFiles.FileNames.Contains(WarmUpExample) ? WarmUpExample : ExampleFiles.FileNames[0];
        // Schemat.
        Diagram diagram = ExampleFiles.Load(file);
        // Para.
        DiagramExpectation pair = diagram.Expectations[0];
        // Redukcja.
        _ = ReductionEngine.Solve(diagram, pair.InputName, pair.OutputName);
        // Cramer.
        _ = CramerExplainer.Explain(diagram, pair.InputName, pair.OutputName);
    }

    // Rozgrzewka wzorów.
    private static void WarmUpFormulas()
    {
        // Czcionka.
        using var font = new GdiMathFont();
        // Układ.
        var layout = new MathLayout(font);
        // Układamy wzór.
        _ = layout.Layout(DisplayBuilder.FromExpr(ExprParser.Parse("K/(Ts+1)").Value!), 12F, block: true);
    }

    // Rozgrzewka czcionek.
    private static void WarmUpFonts()
    {
        // Zwykła.
        using var ui = new Font(Theme.UiFontFamily, 9F);
        // Pogrubiona.
        using var bold = new Font(Theme.UiFontFamily, 9F, FontStyle.Bold);
        // Mierzymy zwykłą.
        _ = TextRenderer.MeasureText(Ui.StartupFontSample, ui);
        // Mierzymy pogrubioną.
        _ = TextRenderer.MeasureText(Ui.StartupFontSample, bold);
    }

    // Rozgrzewka ustawień.
    private static void WarmUpSettings() => _ = WindowSettingsStore.ForCurrentUser().Load();
}
