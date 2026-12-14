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

namespace BlokLab.WinForms.Start;

/// <summary>
/// The real work behind the splash screen (D21): warms up the algebra engine, solves an example (Mason, transformations, Cramer),
/// lays out a formula, loads the fonts and the settings. The progress is counted from the stages done, not from a clock.
/// A stage that fails does not stop the start (the program just does that work later, when it is needed); the warm-up
/// only calls pure functions, so it changes no result.
/// </summary>
public sealed class StartupLoader
{
    private const string WarmUpExample = "07-ogata-zazebione.blok";

    /// <summary>A loader that runs <paramref name="stages"/> in order.</summary>
    public StartupLoader(IReadOnlyList<StartupStage> stages)
    {
        ArgumentNullException.ThrowIfNull(stages);
        Stages = stages;
    }

    /// <summary>The stages, in the order they run.</summary>
    public IReadOnlyList<StartupStage> Stages { get; }

    /// <summary>The loader of the program: algebra, an example, formulas, fonts and settings.</summary>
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
    public IReadOnlyList<StartupStageResult> Run(Action<double, string> report)
    {
        ArgumentNullException.ThrowIfNull(report);
        List<StartupStageResult> results = [];
        for (int index = 0; index < Stages.Count; index++)
        {
            StartupStage stage = Stages[index];
            report(index / (double)Stages.Count, stage.Name);
            var watch = Stopwatch.StartNew();
            bool failed = false;
            try
            {
                stage.Work();
            }
            catch (Exception)
            {
                failed = true;
            }

            results.Add(new StartupStageResult(stage.Name, watch.Elapsed, failed));
        }

        report(1, Ui.SplashReady);
        return results;
    }

    private static void WarmUpAlgebra()
    {
        _ = ExprParser.Parse("G1G2/(1+G1G2H1)");
        _ = ExprParser.Parse("ω_n^2/(s^2+2ζω_n s+ω_n^2)");
    }

    private static void WarmUpExample_()
    {
        string file = ExampleFiles.FileNames.Contains(WarmUpExample) ? WarmUpExample : ExampleFiles.FileNames[0];
        Diagram diagram = ExampleFiles.Load(file);
        DiagramExpectation pair = diagram.Expectations[0];
        _ = ReductionEngine.Solve(diagram, pair.InputName, pair.OutputName);
        _ = CramerExplainer.Explain(diagram, pair.InputName, pair.OutputName);
    }

    private static void WarmUpFormulas()
    {
        using var font = new GdiMathFont();
        var layout = new MathLayout(font);
        _ = layout.Layout(DisplayBuilder.FromExpr(ExprParser.Parse("K/(Ts+1)").Value!), 12F, block: true);
    }

    private static void WarmUpFonts()
    {
        using var ui = new Font(Theme.UiFontFamily, 9F);
        using var bold = new Font(Theme.UiFontFamily, 9F, FontStyle.Bold);
        _ = TextRenderer.MeasureText(Ui.StartupFontSample, ui);
        _ = TextRenderer.MeasureText(Ui.StartupFontSample, bold);
    }

    private static void WarmUpSettings() => _ = WindowSettingsStore.ForCurrentUser().Load();
}
