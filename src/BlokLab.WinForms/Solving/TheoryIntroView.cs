// Biblioteki: rozwiązania, kontrolki, wzory i motywy.
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw panelu rozwiązania.
namespace BlokLab.WinForms.Solving;

/// <summary>
/// The introduction „Wstęp teoretyczny” above a solution (LDZ-033): a button „▾ Wstęp teoretyczny” that folds and unfolds
/// it, then its text and its formulas one under another. A column (<see cref="StackPanel"/>) with a nested column.
/// </summary>
// Zwijany wstęp teoretyczny; dziedziczy po StackPanel.
public sealed class TheoryIntroView : StackPanel
{
    // Przycisk zwijania.
    private readonly Button _toggle;
    // Treść wstępu.
    private readonly StackPanel _body;
    // Rozwinięty.
    private bool _expanded = true;

    /// <summary>The introduction <paramref name="intro"/>, unfolded; <paramref name="copy"/> copies a formula as text.</summary>
    // Konstruktor.
    public TheoryIntroView(SolutionStep intro, Func<string, bool> copy)
    {
        // Wstęp nie może być null.
        ArgumentNullException.ThrowIfNull(intro);
        // Funkcja kopiowania nie może być null.
        ArgumentNullException.ThrowIfNull(copy);
        // Mniejsze odstępy.
        Gap = 4;
        // Nazwa dla czytnika ekranu.
        AccessibleName = Ui.LaplaceTheoryTitle;
        // Rola: grupa.
        AccessibleRole = AccessibleRole.Grouping;
        // Przycisk zwijania: płaski, napis z lewej, pogrubiony.
        _toggle = new Button { Text = Ui.LaplaceTheoryExpanded, FlatStyle = FlatStyle.Flat, TextAlign = ContentAlignment.MiddleLeft, Font = new Font(Theme.UiFontFamily, SolutionContent.HeadingPoints, FontStyle.Bold), AccessibleName = Ui.LaplaceTheoryTitle };
        // Kliknięcie zwija albo rozwija.
        _toggle.Click += (_, _) => Expanded = !Expanded;
        // Treść z wcięciem.
        _body = new StackPanel { Gap = 4, Margin = new Padding(16, 0, 0, 0) };
        // Opis wstępu.
        _body.Controls.Add(new RichTextView { Content = intro.Body, AccessibleName = string.Concat(intro.Body.Segments.Select(SolutionContent.SpokenText)) });
        // Każdy wzór…
        foreach (Algebra.Display.MathNode formula in intro.Formulas)
        {
            // …w osobnej linii.
            _body.Controls.Add(new MathView(copy) { Node = formula, Block = true, FitWidth = true, AccessibleRole = AccessibleRole.Graphic });
        }

        // Przycisk.
        Controls.Add(_toggle);
        // Treść.
        Controls.Add(_body);
    }

    /// <summary>Raised after the introduction was folded or unfolded (the window lays the solution out again).</summary>
    // Zdarzenie: zwinięto albo rozwinięto.
    public event EventHandler? Toggled;

    /// <summary>True when the text and the formulas are shown, false when only the button is.</summary>
    // Atrybut: projektant tego nie zapisuje (stan zwinięcia).
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Expanded
    {
        // Bieżący stan.
        get => _expanded;
        // Nowy stan…
        set
        {
            // …bez zmiany nic nie robimy.
            if (_expanded == value)
            {
                // Koniec.
                return;
            }

            // Zapamiętany.
            _expanded = value;
            // Treść pokazana albo ukryta.
            _body.Visible = value;
            // Napis przycisku.
            _toggle.Text = value ? Ui.LaplaceTheoryExpanded : Ui.LaplaceTheoryCollapsed;
            // Okno układa rozwiązanie od nowa.
            Toggled?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>The button that folds and unfolds the introduction.</summary>
    // Atrybut: projektant tego nie zapisuje (przycisk).
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Button ToggleButton => _toggle;

    /// <summary>The formulas of the introduction.</summary>
    // Atrybut: projektant tego nie zapisuje (wzory).
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public IEnumerable<Algebra.Display.MathNode> Formulas => _body.Controls.OfType<MathView>().Select(view => view.Node).OfType<Algebra.Display.MathNode>();
}
