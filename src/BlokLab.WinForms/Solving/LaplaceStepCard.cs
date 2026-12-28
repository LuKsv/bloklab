// Przestrzenie nazw: wyrażenia regularne, wzory, rozwiązania, kontrolki, wzory w oknie i motywy.
using System.Text.RegularExpressions;
using BlokLab.Algebra.Display;
// Kompendium teorii (rozdziały do odnośników).
using BlokLab.Engine.Laplace.Theory;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw panelu rozwiązania.
namespace BlokLab.WinForms.Solving;

/// <summary>
/// One step of a Laplace solution (LDZ-007): the number and the rule, a badge with the table position or property it uses
/// („T7”, „W3”), the description and the rows „Wzór ogólny / Podstawiamy / Wynik”. A helper step (a second method, notes)
/// starts collapsed behind the button „Pokaż rachunek”, so the main way stays short.
/// </summary>
// Karta kroku Laplace’a; dziedziczy wygląd po BorderedCard.
public sealed partial class LaplaceStepCard : BorderedCard
{
    // Podpisy wierszy wzorów.
    private readonly List<WrapLabel> _captions = [];
    // Kontrolki rachunku (opis i wiersze), które zwija krok pomocniczy.
    private readonly List<Control> _work = [];
    // Czy rachunek jest zwinięty.
    private bool _collapsed;

    /// <summary>A card for <paramref name="step"/>; <paramref name="copy"/> puts a formula on the clipboard.</summary>
    // Konstruktor.
    public LaplaceStepCard(SolutionStep step, Func<string, bool> copy)
    {
        // Krok (nie może być null).
        Step = step ?? throw new ArgumentNullException(nameof(step));
        // Funkcja kopiowania nie może być null.
        ArgumentNullException.ThrowIfNull(copy);
        // Nazwa dla czytników ekranu.
        AccessibleName = string.Format(Ui.SolutionStepCardTitle, step.Number, step.Title);
        // Rola: pozycja listy.
        AccessibleRole = AccessibleRole.ListItem;
        // Nagłówek z numerem i regułą.
        Header = new StepHeader(step.Number, step.Title);
        // Dodajemy.
        Controls.Add(Header);
        // Odwołanie do tablicy albo własności…
        Reference = ReferenceOf(step);
        // …jest…
        if (Reference is not null)
        {
            // …znaczek (klik otwiera tablicę na tym wierszu).
            ReferenceBadge = new WrapLabel(Reference) { Tag = "strong", Cursor = Cursors.Hand, AccessibleName = string.Format(Ui.LaplaceReferenceBadge, Reference) };
            // Klik.
            ReferenceBadge.Click += (_, _) => OpenReference();
            // Dodajemy.
            Controls.Add(ReferenceBadge);
        }

        // Pomocniczy krok startuje zwinięty.
        // Rozdział teorii, który wyjaśnia ten rodzaj kroku…
        if (TheoryIndex.TryFindSection(step, out string section))
        {
            // …zapamiętujemy…
            TheorySection = section;
            // …odnośnik „dlaczego?”…
            WhyLink = new LinkLabel { Text = Ui.TheoryWhy, AutoSize = true, AccessibleName = string.Format(Ui.TheoryWhyFormat, LaplaceTheory.Section(section).Title) };
            // …klik otwiera rozdział…
            WhyLink.LinkClicked += (_, _) => OpenTheory();
            // …w karcie.
            Controls.Add(WhyLink);
        }

        // Czy krok jest pomocniczy (zwinięty na start).
        IsHelper = SolutionDetail.IsHelper(step);
        // Pomocniczy…
        if (IsHelper)
        {
            // …przycisk „Pokaż rachunek”…
            ShowWorkButton = new Button { Text = Ui.LaplaceShowWork, AutoSize = true, AccessibleName = Ui.LaplaceShowWork };
            // …klik: rozwija albo zwija…
            ShowWorkButton.Click += (_, _) => IsCollapsed = !IsCollapsed;
            // …dodajemy.
            Controls.Add(ShowWorkButton);
        }

        // Opis kroku.
        var body = new RichTextView { Content = step.Body, AccessibleName = AccessibleName };
        // Część rachunku.
        _work.Add(body);
        // Wiersze wzorów z podpisami.
        for (int i = 0; i < step.Formulas.Length; i++)
        {
            // Podpis wiersza.
            var caption = new WrapLabel(CaptionOf(i, step.Formulas.Length)) { Tag = "muted", AccessibleRole = AccessibleRole.StaticText };
            // Zapamiętujemy.
            _captions.Add(caption);
            // Część rachunku: podpis…
            _work.Add(caption);
            // …i wzór.
            _work.Add(new MathView(copy) { Node = step.Formulas[i], Block = true, FitWidth = true, AccessibleRole = AccessibleRole.Graphic, AccessibleName = TextFormatter.Format(step.Formulas[i]) });
        }

        // Dodajemy rachunek.
        Controls.AddRange([.. _work]);
        // Pomocniczy zwinięty na start.
        IsCollapsed = IsHelper;
    }

    /// <summary>The step shown.</summary>
    // Krok.
    public SolutionStep Step { get; }

    /// <summary>The head: the number in a circle and the rule.</summary>
    // Nagłówek.
    public StepHeader Header { get; }

    /// <summary>The table position or property the step uses („T7”, „W3”), or null.</summary>
    // Odwołanie.
    public string? Reference { get; }

    /// <summary>The badge with <see cref="Reference"/>, or null.</summary>
    // Znaczek odwołania.
    public WrapLabel? ReferenceBadge { get; }

    /// <summary>The badge was clicked: the table should open at <see cref="Reference"/>.</summary>
    // Zdarzenie: klik w odwołanie.
    public event EventHandler<string>? ReferenceClicked;

    /// <summary>Asks for the table at <see cref="Reference"/> (as a click on the badge does).</summary>
    // Otwiera odwołanie.
    public void OpenReference()
    {
        // Jest odwołanie…
        if (Reference is not null)
        {
            // …zdarzenie.
            ReferenceClicked?.Invoke(this, Reference);
        }
    }

    /// <summary>The captions of the formula rows, in their order („Wzór ogólny”, „Podstawiamy”, „Wynik”).</summary>
    // Podpisy wierszy.
    public IReadOnlyList<WrapLabel> RowCaptions => _captions;

    /// <summary>The key of the chapter of the theory that explains this step („derivative”), or null.</summary>
    // Rozdział teorii.
    public string? TheorySection { get; }

    /// <summary>The link „dlaczego?” to that chapter, or null.</summary>
    // Odnośnik „dlaczego?”.
    public LinkLabel? WhyLink { get; }

    /// <summary>Raised by the link „dlaczego?” with the key of the chapter.</summary>
    // Zdarzenie: klik „dlaczego?”.
    public event EventHandler<string>? TheoryClicked;

    /// <summary>Asks for the chapter of the theory, as a click on „dlaczego?” does.</summary>
    // Otwiera rozdział teorii.
    public void OpenTheory()
    {
        // Jest rozdział…
        if (TheorySection is not null)
        {
            // …zgłaszamy.
            TheoryClicked?.Invoke(this, TheorySection);
        }
    }

    /// <summary>True for a helper step (a second method, notes), which can be collapsed.</summary>
    // Czy krok pomocniczy.
    public bool IsHelper { get; }

    /// <summary>„Pokaż rachunek” of a helper step, or null for a step of the main way.</summary>
    // Przycisk rachunku.
    public Button? ShowWorkButton { get; }

    /// <summary>Whether the description and the rows are hidden (only a helper step can be collapsed).</summary>
    // Atrybut: projektant tego nie zapisuje.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool IsCollapsed
    {
        // Odczyt.
        get => _collapsed;
        // Zapis…
        set
        {
            // …krok główny zawsze rozwinięty…
            bool collapsed = _collapsed = value && IsHelper;
            // …każda kontrolka rachunku…
            foreach (Control control in _work)
            {
                // …widoczna albo nie.
                control.Visible = !collapsed;
            }

            // …przycisk…
            if (ShowWorkButton is not null)
            {
                // …z napisem do stanu.
                ShowWorkButton.Text = collapsed ? Ui.LaplaceShowWork : Ui.LaplaceHideWork;
            }
        }
    }

    // Podpis wiersza: jeden wzór to wynik; dwa to wzór ogólny i wynik; więcej: ogólny, podstawienia, wynik.
    internal static string CaptionOf(int row, int count) =>
        row == count - 1 ? Ui.LaplaceStepResult : row == 0 ? Ui.LaplaceStepGeneral : Ui.LaplaceStepSubstitute;

    // Pierwsze odwołanie „T7” albo „W3” w tytule lub opisie kroku.
    private static string? ReferenceOf(SolutionStep step)
    {
        // Tekst do przeszukania.
        string text = step.Title + " " + step.Body.ToPlainText();
        // Pierwsze trafienie.
        Match match = ReferencePattern().Match(text);
        // Wynik.
        return match.Success ? match.Value : null;
    }

    // T albo W z numerem jako osobne słowo.
    [GeneratedRegex(@"(?<![\p{L}\d])[TW]\d{1,2}(?![\p{L}\d])")]
    private static partial Regex ReferencePattern();
}
