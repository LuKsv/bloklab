// Przestrzenie nazw: wzory, obwody, rozwiązania, kontrolki, płótno obwodu, rysowanie wzorów, motywy.
using BlokLab.Algebra.Display;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Electrical;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw panelu rozwiązania.
namespace BlokLab.WinForms.Solving;

/// <summary>
/// Fills a column with a <see cref="Solution"/> the way the website's <c>SolutionView.razor</c> shows it: title, method,
/// the agreeing methods, the numbered steps with their formulas, the result and the warnings. Used by the solution panel
/// and by the „Tekst” window.
/// </summary>
// Buduje treść rozwiązania z kontrolek (klasa statyczna).
internal static class SolutionContent
{
    /// <summary>The title of the solution: the title of the type scale, the largest text.</summary>
    // Rozmiar tytułu.
    public static readonly float TitlePoints = ThemeLook.TypeScale[4];

    /// <summary>The heading of a step („1. Dane”): the heading of the type scale, larger than the text of the step.</summary>
    // Rozmiar nagłówków.
    public static readonly float HeadingPoints = ThemeLook.TypeScale[3];

    // A step heading with some air above it, so the steps read as sections.
    private static WrapLabel Heading(string text) =>
        new(text) { Tag = "strong", Font = new Font(Theme.UiFontFamily, HeadingPoints, FontStyle.Bold), Margin = new Padding(0, 10, 0, 2) };

    /// <summary>
    /// Adds the controls of <paramref name="solution"/> to <paramref name="content"/>; <paramref name="hover"/> hears the
    /// references of the step texts. Without <paramref name="resultAtTheEnd"/> the result is not repeated after the steps
    /// (when a step already shows it framed and the window pins it above). With <paramref name="fitWidth"/> a formula wider than
    /// the column is drawn smaller to fit it (<see cref="MathView.FitWidth"/>).
    /// </summary>
    // Dodaje rozwiązanie do panelu.
    public static void Add(StackPanel content, Solution solution, Func<string, bool> copy, EventHandler<ReferenceHoverEventArgs>? hover, bool resultAtTheEnd = true, bool fitWidth = false)
    {
        // Panel nie może być null.
        ArgumentNullException.ThrowIfNull(content);
        // Rozwiązanie nie może być null.
        ArgumentNullException.ThrowIfNull(solution);
        // Funkcja kopiowania nie może być null.
        ArgumentNullException.ThrowIfNull(copy);
        // Tytuł.
        content.Controls.Add(new WrapLabel(solution.Title) { Tag = "strong", Font = new Font(Theme.UiFontFamily, TitlePoints, FontStyle.Bold) });
        // Metoda.
        content.Controls.Add(new WrapLabel(solution.Method) { Tag = "muted" });
        // Sprawdzono inną metodą…
        if (!solution.VerifiedBy.IsEmpty)
        {
            // …linia „Sprawdzono”.
            content.Controls.Add(new WrapLabel(VerifiedText.Line(solution.VerifiedBy)) { Tag = "muted" });
        }

        // Dla każdego kroku…
        foreach (SolutionStep step in solution.Steps)
        {
            // …nagłówek…
            content.Controls.Add(Heading($"{step.Number}. {step.Title}"));
            // …treść…
            var body = new RichTextView { Content = step.Body, AccessibleName = string.Concat(step.Body.Segments.Select(SpokenText)) };
            // …najechanie na odwołania…
            if (hover is not null)
            {
                // …podpinamy…
                body.ReferenceHover += hover;
            }

            // …dodajemy treść…
            content.Controls.Add(body);
            // …rysunek obwodu kroku (zwykły albo operatorowy, z podświetleniem)…
            if (step.Snapshot is CircuitSnapshot circuit)
            {
                // …miniatura zmniejszana do szerokości panelu…
                content.Controls.Add(new CircuitCanvas { Snapshot = circuit, FitToWidth = true, TabStop = false, AccessibleName = Ui.ElectricalStepPicture });
            }

            // …dla każdego wzoru…
            foreach (MathNode formula in step.Formulas)
            {
                // …wzór.
                content.Controls.Add(Formula(formula, copy, fitWidth));
            }
        }

        // Wynik na końcu…
        if (resultAtTheEnd)
        {
            // …nagłówek…
            content.Controls.Add(Heading(Ui.SolutionResultTitle));
            // …wzór.
            content.Controls.Add(Formula(solution.Result, copy, fitWidth));
        }

        // Są ostrzeżenia…
        if (!solution.Warnings.IsEmpty)
        {
            // …nagłówek…
            content.Controls.Add(Heading(Ui.SolutionWarningsTitle));
            // …dla każdego…
            foreach (string warning in solution.Warnings)
            {
                // …tekst.
                content.Controls.Add(new WrapLabel(warning));
            }
        }
    }

    /// <summary>
    /// Like <see cref="Add"/> for a Laplace solution (LDZ-007): the title, the method, the line „Sprawdzono” and one
    /// <see cref="LaplaceStepCard"/> per step (helper steps collapsed); the result is pinned by the window, not repeated.
    /// </summary>
    // Dodaje rozwiązanie Laplace’a jako karty kroków.
    public static void AddCards(StackPanel content, Solution solution, Func<string, bool> copy, Action<string>? openReference = null, Action<string>? openTheory = null)
    {
        // Panel nie może być null.
        ArgumentNullException.ThrowIfNull(content);
        // Rozwiązanie nie może być null.
        ArgumentNullException.ThrowIfNull(solution);
        // Tytuł.
        content.Controls.Add(new WrapLabel(solution.Title) { Tag = "strong", Font = new Font(Theme.UiFontFamily, TitlePoints, FontStyle.Bold) });
        // Metoda.
        content.Controls.Add(new WrapLabel(solution.Method) { Tag = "muted" });
        // Sprawdzono inną metodą…
        if (!solution.VerifiedBy.IsEmpty)
        {
            // …linia „Sprawdzono”.
            content.Controls.Add(new WrapLabel(VerifiedText.Line(solution.VerifiedBy)) { Tag = "muted" });
        }

        // Dla każdego kroku…
        foreach (SolutionStep step in solution.Steps)
        {
            // …karta…
            var card = new LaplaceStepCard(step, copy);
            // …klik znaczka otwiera tablicę…
            if (openReference is not null)
            {
                // …podpinamy.
                card.ReferenceClicked += (_, label) => openReference(label);
            }

            // …klik „dlaczego?” otwiera rozdział teorii…
            if (openTheory is not null)
            {
                // …podpinamy.
                card.TheoryClicked += (_, section) => openTheory(section);
            }

            // …dodajemy.
            content.Controls.Add(card);
        }
    }

    /// <summary>The plain text of a segment of rich text.</summary>
    // Tekst kawałka (dla czytników ekranu).
    public static string SegmentText(RichText.Segment segment) => segment switch
    {
        // Zwykły.
        RichText.TextSegment text => text.Text,
        // Pogrubiony.
        RichText.StrongSegment strong => strong.Text,
        // Odwołanie.
        RichText.ReferenceSegment reference => reference.Label,
        // Wzór jako tekst.
        RichText.MathSegment math => TextFormatter.Format(math.Node),
        // Inne: pusty.
        _ => "",
    };

    /// <summary>A part of a description for screen readers: text as it is, a formula in spoken words (LDZ-027).</summary>
    // Kawałek opisu dla czytnika ekranu.
    public static string SpokenText(RichText.Segment segment) => segment is RichText.MathSegment math ? Algebra.Display.SpokenFormatter.Format(math.Node) : SegmentText(segment);

    // Kontrolka wzoru.
    private static MathView Formula(MathNode node, Func<string, bool> copy, bool fitWidth) =>
        new(copy) { Node = node, Block = true, FitWidth = fitWidth, AccessibleRole = AccessibleRole.Graphic };
}
