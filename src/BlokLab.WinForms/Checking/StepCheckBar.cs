// Przestrzenie nazw projektu.
using BlokLab.Algebra.Display;
using BlokLab.Editing;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Checking;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Formulas;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw sprawdzania kroków.
namespace BlokLab.WinForms.Checking;

/// <summary>
/// The strip above the canvas (the twin of the website's <c>.version-bar</c>, docs/UX.md §4): tabs of the versions of the
/// document, "Mój krok" (a copy to transform by hand), "Podpowiedź" (the next step level by level) and "Sprawdź" (is my
/// step equivalent to the previous version), with the hint and the diagnosis of the mistake under it. It only shows and
/// forwards to <see cref="StepCheckState"/>.
/// </summary>
// Pasek sprawdzania własnych kroków (wersje, podpowiedź, werdykt); dziedziczy po Panel, realizuje IThemed.
public sealed class StepCheckBar : Panel, IThemed
{
    // Znaczniki stylu etykiet (pole Tag).
    private const string Muted = "muted";
    private const string Good = "good";
    private const string Bad = "bad";

    // Stan edytora.
    private readonly EditorState _editor;
    // Stan sprawdzania.
    private readonly StepCheckState _check;
    // Wiersz przycisków.
    private readonly FlowLayoutPanel _row;
    // Zakładki wersji.
    private readonly FlowLayoutPanel _tabs;
    // Przycisk „Mój krok”.
    private readonly Button _myStep;
    // Przycisk „Podpowiedź”.
    private readonly Button _hint;
    // Przycisk „Sprawdź”.
    private readonly Button _verify;
    // Podpowiedzi.
    private readonly ToolTip _tips = new();
    // Komunikaty.
    private StackPanel _feedback;
    // Paleta.
    private ThemePalette _palette = Theme.Light;
    // Pokazane zakładki.
    private (int Active, string Names) _shownTabs = (-1, "");
    // Czy trwa układanie.
    private bool _arranging;

    /// <summary>A strip for the versions of <paramref name="editor"/>, driven by <paramref name="check"/>.</summary>
    // Konstruktor.
    public StepCheckBar(EditorState editor, StepCheckState check)
    {
        // Edytor nie może być null.
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        // Stan nie może być null.
        _check = check ?? throw new ArgumentNullException(nameof(check));
        // Nazwa dla czytników ekranu.
        AccessibleName = Ui.VersionBarLabel;
        // Rola: panel.
        AccessibleRole = AccessibleRole.Pane;
        // Zakładki.
        _tabs = new FlowLayoutPanel { AutoSize = true, WrapContents = true, AccessibleName = Ui.VersionTabsLabel, AccessibleRole = AccessibleRole.PageTabList, Margin = Padding.Empty };
        // Przycisk „Mój krok”.
        _myStep = new Button { Text = Ui.VersionMyStep, AccessibleName = Ui.VersionMyStep, AutoSize = true };
        // Przycisk „Podpowiedź”.
        _hint = new Button { Text = Ui.HintButton, AccessibleName = Ui.HintButton, AutoSize = true };
        // Przycisk „Sprawdź”.
        _verify = new Button { Text = Ui.VersionCheck, AccessibleName = Ui.VersionCheck, AutoSize = true };
        // Wiersz.
        _row = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Margin = Padding.Empty, AccessibleName = Ui.VersionBarLabel };
        // Przyciski w wierszu.
        _row.Controls.AddRange([_tabs, _myStep, _hint, _verify]);
        // Without a hint or a verdict the column is hidden: an empty one would lie over the buttons (its default 200 × 100).
        _feedback = new StackPanel { AccessibleName = Ui.VersionBarLabel, Visible = false };
        // Dodajemy wiersz.
        Controls.Add(_row);
        // Dodajemy komunikaty.
        Controls.Add(_feedback);
        // Podpowiedź „Mój krok”.
        _tips.SetToolTip(_myStep, Ui.VersionMyStepHint);
        // Podpowiedź „Podpowiedź”.
        _tips.SetToolTip(_hint, Ui.HintButtonHint);
        // Podpowiedź „Sprawdź”.
        _tips.SetToolTip(_verify, Ui.VersionCheckHint);

        // Klik: nowa wersja.
        _myStep.Click += (_, _) => _check.AddVersion();
        // Klik: podpowiedź.
        _hint.Click += (_, _) => _check.ShowHint();
        // Klik: sprawdzenie.
        _verify.Click += (_, _) => _check.Check();
        // Zmiana stanu: przebudowa.
        _check.Changed += (_, _) => Rebuild();
        // Zmiana schematu: zakładki.
        _editor.Changed += (_, _) => RefreshTabs();
        // Zakładki.
        RefreshTabs();
        // Komunikaty.
        Rebuild();
    }

    /// <summary>The buttons of the versions, in tab order.</summary>
    // Przyciski zakładek.
    public IReadOnlyList<Button> TabButtons => [.. _tabs.Controls.OfType<Button>()];

    /// <summary>The "Mój krok" button.</summary>
    // Przycisk „Mój krok”.
    public Button MyStepButton => _myStep;

    /// <summary>The "Podpowiedź" button.</summary>
    // Przycisk „Podpowiedź”.
    public Button HintButton => _hint;

    /// <summary>The "Sprawdź" button.</summary>
    // Przycisk „Sprawdź”.
    public Button CheckButton => _verify;

    /// <summary>The column with the hint and the verdict.</summary>
    // Komunikaty.
    public StackPanel Feedback => _feedback;

    /// <summary>Every line of the hint and of the verdict, in order (for tests and screen readers).</summary>
    // Teksty komunikatów (do testów).
    public IEnumerable<string> Texts => _feedback.Controls.Cast<Control>().Select(control => control switch
    {
        MathView { Node: { } node } => TextFormatter.Format(node),
        RichTextView { Content: { } text } => string.Concat(text.Segments.Select(SegmentText)),
        _ => control.Text,
    }).Where(text => !string.IsNullOrEmpty(text));

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Paleta nie może być null.
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        // Tło.
        BackColor = palette.Surface;
        // Tekst.
        ForeColor = palette.Text;
        // Dla każdego dziecka…
        foreach (Control child in Controls)
        {
            // …motyw.
            Theme.Apply(child, palette);
        }

        // Zakładki.
        StyleTabs();
        // Komunikaty.
        StyleFeedback();
    }

    // Odświeża zakładki.
    private void RefreshTabs()
    {
        // Highlights also change the editor; the tabs are rebuilt only when the versions or the active one change.
        (int Active, string Names) shown = (_editor.ActiveVersion, string.Join('\u001f', _editor.VersionNames));
        // Przycisk „Sprawdź”.
        _verify.Enabled = _check.CanCheck;
        // Bez zmiany…
        if (shown == _shownTabs)
        {
            // …koniec.
            return;
        }

        // Zapamiętujemy.
        _shownTabs = shown;
        // Dla każdej starej…
        foreach (Control old in _tabs.Controls.Cast<Control>().ToArray())
        {
            // …usuwamy…
            _tabs.Controls.Remove(old);
            // …zwalniamy.
            old.Dispose();
        }

        // Dla każdej wersji…
        for (int i = 0; i < _editor.VersionNames.Length; i++)
        {
            // …indeks…
            int index = i;
            // …nazwa…
            string name = _editor.VersionNames[i];
            // …przycisk…
            var tab = new Button { Text = name, AccessibleName = name, AccessibleRole = AccessibleRole.PageTab, AutoSize = true, Tag = index };
            // …klik wybiera…
            tab.Click += (_, _) => _check.SelectVersion(index);
            // …dodajemy.
            _tabs.Controls.Add(tab);
        }

        // Styl.
        StyleTabs();
        // Układ.
        ArrangeContent();
    }

    // Buduje komunikaty.
    private void Rebuild()
    {
        // Nowe komunikaty.
        var feedback = new StackPanel { AccessibleName = Ui.VersionBarLabel, Gap = 4, Padding = new Padding(LogicalToDeviceUnits(Theme.Space(2))) };
        // Jest podpowiedź…
        if (_check.HintLevel > 0)
        {
            // …dodajemy.
            AddHint(feedback);
        }

        // Błąd…
        if (_check.Error is string error)
        {
            // …komunikat.
            feedback.Controls.Add(new WrapLabel(error) { Tag = Bad, AccessibleRole = AccessibleRole.Alert, Padding = new Padding(LogicalToDeviceUnits(4)) });
        }
        // Werdykt…
        else if (_check.Diagnosis is StepDiagnosis diagnosis)
        {
            // …dobrze albo źle…
            feedback.Controls.Add(new WrapLabel(string.Format(diagnosis.IsCorrect ? Ui.StepCheckOk : Ui.StepCheckBad, diagnosis.Message))
            {
                Tag = diagnosis.IsCorrect ? Good : Bad,
                AccessibleRole = AccessibleRole.StaticText,
                Padding = new Padding(LogicalToDeviceUnits(4)),
            });
            // …jest wskazówka…
            if (diagnosis.Hint is string hint)
            {
                // …dodajemy.
                feedback.Controls.Add(new WrapLabel(hint) { Tag = Muted });
            }
        }

        // Stare.
        StackPanel old = _feedback;
        // Nowe.
        _feedback = feedback;
        // Widoczne, gdy niepuste.
        feedback.Visible = feedback.Controls.Count > 0;
        // Dodajemy.
        Controls.Add(feedback);
        // Usuwamy stare.
        Controls.Remove(old);
        // Zwalniamy.
        old.Dispose();
        // Styl.
        StyleFeedback();
        // Układ.
        ArrangeContent();
    }

    // Level 1 the rule, level 2 also the elements, level 3 the explanation and the formulas of the whole step.
    private void AddHint(StackPanel feedback)
    {
        // Brak kroku…
        if (_check.HintStep is not Engine.Diagrams.Reduction.ReductionStep step)
        {
            // …komunikat…
            feedback.Controls.Add(new WrapLabel(Ui.HintNothingToDo) { Tag = Muted });
            // …koniec.
            return;
        }

        // Poziom 1: reguła.
        feedback.Controls.Add(new WrapLabel(string.Format(Ui.HintRule, step.Title)) { Tag = Good, Padding = new Padding(LogicalToDeviceUnits(4)) });
        // Poziom 2…
        if (_check.HintLevel >= 2)
        {
            // …nazwy elementów…
            string names = string.Join(", ", step.ElementIds.Select(id => step.Before.Diagram.Elements.FirstOrDefault(element => element.Id == id)?.Name ?? id));
            // …dodajemy.
            feedback.Controls.Add(new WrapLabel(string.Format(Ui.HintElements, names)));
        }

        // Poziom 3…
        if (_check.HintLevel >= 3)
        {
            // …opis…
            feedback.Controls.Add(new RichTextView { Content = step.Description, AccessibleName = string.Concat(step.Description.Segments.Select(SegmentText)) });
            // …dla każdego wzoru…
            foreach (MathNode formula in step.Formulas)
            {
                // …wzór.
                feedback.Controls.Add(new MathView(WindowsClipboard.SetText) { Node = formula, Block = true, AccessibleRole = AccessibleRole.Graphic, AccessibleName = TextFormatter.Format(formula) });
            }
        }
    }

    // Styl zakładek.
    private void StyleTabs()
    {
        // Dla każdej zakładki…
        foreach (Button tab in _tabs.Controls.OfType<Button>())
        {
            // …aktywna…
            bool active = tab.Tag is int index && index == _editor.ActiveVersion;
            // …tło…
            tab.BackColor = active ? _palette.Accent : _palette.Surface;
            // …tekst…
            tab.ForeColor = active ? _palette.AccentText : _palette.Text;
            // …ramka…
            tab.FlatAppearance.BorderColor = active ? _palette.Accent : _palette.Border;
            // …najechanie.
            tab.FlatAppearance.MouseOverBackColor = active ? _palette.Accent : _palette.Surface;
        }

        // Tło wiersza.
        _row.BackColor = _palette.Surface;
        // Tło zakładek.
        _tabs.BackColor = _palette.Surface;
    }

    // Styl komunikatów.
    private void StyleFeedback()
    {
        // Tło.
        _feedback.BackColor = _palette.Surface;
        // Dla każdego…
        foreach (Control control in _feedback.Controls)
        {
            // …tekst…
            control.ForeColor = _palette.Text;
            // …według znacznika…
            switch (control.Tag as string)
            {
                // …dobrze…
                case Good:
                    // …zielone tło…
                    control.BackColor = _palette.HlNew;
                    // …koniec…
                    break;
                // …źle…
                case Bad:
                    // …tekst błędu…
                    control.ForeColor = _palette.ErrorText;
                    // …tło błędu…
                    control.BackColor = _palette.ErrorBg;
                    // …koniec…
                    break;
                // …przygaszony…
                case Muted:
                    // …kolor…
                    control.ForeColor = _palette.TextMuted;
                    // …koniec.
                    break;
            }
        }
    }

    // Układa zawartość.
    private void ArrangeContent()
    {
        // Już trwa albo brak miejsca…
        if (_arranging || !IsHandleCreated && ClientSize.Width <= 0)
        {
            // …koniec.
            return;
        }

        // Początek.
        _arranging = true;
        // Próbujemy…
        try
        {
            // …szerokość…
            int width = Math.Max(1, ClientSize.Width);
            // …najszerszy wiersz…
            _row.MaximumSize = new Size(width, 0);
            // …rozmiar wiersza…
            Size rowSize = _row.GetPreferredSize(new Size(width, 0));
            // …położenie wiersza…
            _row.SetBounds(0, 0, width, rowSize.Height);
            // …pod nim…
            int y = rowSize.Height;
            // …komunikaty widoczne, gdy są…
            _feedback.Visible = _feedback.Controls.Count > 0;
            // …widoczne…
            if (_feedback.Visible)
            {
                // …wysokość…
                int height = _feedback.Arrange(width);
                // …położenie…
                _feedback.SetBounds(0, y, width, height);
                // …pod nimi…
                y += height;
            }

            // …inna wysokość…
            if (Height != y)
            {
                // …ustawiamy.
                Height = y;
            }
        }
        // Zawsze…
        finally
        {
            // …koniec.
            _arranging = false;
        }
    }

    // Zmiana rozmiaru.
    protected override void OnSizeChanged(EventArgs e)
    {
        // Metoda bazowa.
        base.OnSizeChanged(e);
        // Układ.
        ArrangeContent();
    }

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne…
        if (disposing)
        {
            // …podpowiedzi.
            _tips.Dispose();
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }

    // Tekst kawałka.
    private static string SegmentText(RichText.Segment segment) => segment switch
    {
        // Tekst.
        RichText.TextSegment text => text.Text,
        // Pogrubiony.
        RichText.StrongSegment strong => strong.Text,
        // Odnośnik.
        RichText.ReferenceSegment reference => reference.Label,
        // Wzór.
        RichText.MathSegment math => TextFormatter.Format(math.Node),
        // Brak.
        _ => "",
    };
}
