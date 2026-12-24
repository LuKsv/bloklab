// Biblioteka z kolekcjami niezmiennymi.
using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Checking;
using BlokLab.Engine.Diagrams.Reduction;

// Przestrzeń nazw edycji schematu.
namespace BlokLab.Editing;

/// <summary>
/// The student's own steps (docs/UX.md §4, F20, F21): a copy of the diagram in a new version tab ("Mój krok"), the check
/// of that version against the previous one with the diagnosis of a typical mistake, and the hint for the next step shown
/// level by level (rule, elements, the whole step). Any edit of the diagram makes the verdict and the hint out of date.
/// </summary>
// Stan sprawdzania kroku narysowanego przez studenta i podpowiedzi.
public sealed class StepCheckState
{
    /// <summary>The highest hint level: the rule, then the elements, then the whole step.</summary>
    // Najwyższy poziom podpowiedzi.
    public const int MaxHintLevel = 3;

    // Edytor.
    private readonly EditorState _editor;
    // Schemat, który sprawdzono.
    private Diagram? _checkedDiagram;
    // Schemat, dla którego dano podpowiedź.
    private Diagram? _hintDiagram;

    /// <summary>A state that checks the versions of <paramref name="editor"/>.</summary>
    // Konstruktor.
    public StepCheckState(EditorState editor)
    {
        // Edytor nie może być null.
        _editor = editor ?? throw new ArgumentNullException(nameof(editor));
        // Nasłuchujemy zmian edytora.
        _editor.Changed += OnEditorChanged;
    }

    /// <summary>Raised when the verdict or the hint changes.</summary>
    // Zdarzenie: stan się zmienił.
    public event EventHandler? Changed;

    /// <summary>The verdict on the version being edited, or null.</summary>
    // Werdykt sprawdzenia.
    public StepDiagnosis? Diagnosis { get; private set; }

    /// <summary>Why the version could not be checked (an invalid diagram), or null.</summary>
    // Komunikat błędu.
    public string? Error { get; private set; }

    /// <summary>How much of the hint is shown: 0 nothing, 1 the rule, 2 plus the elements, 3 the whole step.</summary>
    // Poziom podpowiedzi (0 = brak).
    public int HintLevel { get; private set; }

    /// <summary>The next step the program would make, or null (nothing left to do or no input and output).</summary>
    // Krok podpowiedzi.
    public ReductionStep? HintStep { get; private set; }

    /// <summary>Whether "Sprawdź" can be used: only a version after the first has an earlier one to compare with.</summary>
    // Sprawdzać można od drugiej wersji.
    public bool CanCheck => _editor.ActiveVersion > 0;

    /// <summary>Adds a version that copies the current diagram ("Mój krok") and makes it active.</summary>
    // Dodaje nową wersję schematu (następny krok).
    public void AddVersion()
    {
        // Dodajemy wersję.
        _editor.AddVersion();
        // Czyścimy stan.
        Clear();
    }

    /// <summary>Switches to the version with <paramref name="index"/>.</summary>
    /// <returns>False when there is no such version or it is already active.</returns>
    // Wybiera wersję.
    public bool SelectVersion(int index)
    {
        // Przełączamy.
        bool changed = _editor.SelectVersion(index);
        // Czyścimy stan.
        Clear();
        // Czy się zmieniło.
        return changed;
    }

    /// <summary>Compares the version being edited with the one before it; the first changed signal is highlighted.</summary>
    // Sprawdza krok między poprzednią a bieżącą wersją.
    public void Check()
    {
        // Nie da się sprawdzić…
        if (!CanCheck)
        {
            // …nic nie robimy.
            return;
        }

        // Poprzednia wersja.
        Diagram previous = _editor.ToDocument().Versions[_editor.ActiveVersion - 1].Diagram;
        // Zapamiętujemy sprawdzany schemat.
        _checkedDiagram = _editor.Diagram;
        // Próbujemy…
        try
        {
            // …diagnoza kroku…
            Diagnosis = StepDiagnoser.Diagnose(previous, _editor.Diagram);
            // …brak błędu…
            Error = null;
            // …element, którego dotyczy…
            string? id = Diagnosis.ElementId;
            // …wyróżniamy go na schemacie.
            _editor.SetHighlights(id is not null && _editor.Diagram.Elements.Any(element => element.Id == id)
                ? [new DiagramHighlight([id], [], HighlightStyle.Affected)]
                : []);
        }
        // Błąd schematu…
        catch (DiagramException exception)
        {
            // …brak werdyktu…
            Diagnosis = null;
            // …komunikat…
            Error = exception.Message;
            // …bez wyróżnień.
            _editor.SetHighlights([]);
        }

        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>The first press shows the rule of the next step, the next presses add the elements and the whole step.</summary>
    // Pokazuje podpowiedź (kolejne wywołania dają coraz dokładniejszą).
    public void ShowHint()
    {
        // Pierwsza podpowiedź albo schemat się zmienił…
        if (HintLevel == 0 || !ReferenceEquals(_hintDiagram, _editor.Diagram))
        {
            // …zapamiętujemy schemat…
            _hintDiagram = _editor.Diagram;
            // …poziom 1…
            HintLevel = 1;
            // …pierwsze wejście…
            string? input = _editor.Diagram.Elements.OfType<InputElement>().FirstOrDefault()?.Name;
            // …pierwsze wyjście…
            string? output = _editor.Diagram.Elements.OfType<OutputElement>().FirstOrDefault()?.Name;
            // …próbujemy…
            try
            {
                // …następny krok przekształceń.
                HintStep = input is null || output is null ? null : StepHint.Next(_editor.Diagram, input, output);
            }
            // Błąd schematu…
            catch (DiagramException)
            {
                // …brak podpowiedzi.
                HintStep = null;
            }
        }
        // Kolejne wywołanie…
        else
        {
            // …wyższy poziom.
            HintLevel = Math.Min(MaxHintLevel, HintLevel + 1);
        }

        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Drops the verdict, the hint and the highlight of the checked element.</summary>
    // Czyści werdykt i podpowiedź.
    public void Clear()
    {
        // Czy było co czyścić.
        bool had = Diagnosis is not null || Error is not null || HintLevel > 0;
        // Brak werdyktu.
        Diagnosis = null;
        // Brak błędu.
        Error = null;
        // Brak sprawdzanego schematu.
        _checkedDiagram = null;
        // Poziom 0.
        HintLevel = 0;
        // Brak kroku podpowiedzi.
        HintStep = null;
        // Brak schematu podpowiedzi.
        _hintDiagram = null;
        // Bez wyróżnień.
        _editor.SetHighlights([]);
        // Coś się zmieniło…
        if (had)
        {
            // …powiadamiamy.
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    // Reakcja na zmianę schematu.
    private void OnEditorChanged(object? sender, EventArgs e)
    {
        // Podpowiedź nieaktualna.
        bool staleHint = HintLevel > 0 && !ReferenceEquals(_hintDiagram, _editor.Diagram);
        // Werdykt nieaktualny.
        bool staleVerdict = _checkedDiagram is not null && !ReferenceEquals(_checkedDiagram, _editor.Diagram);
        // Wszystko aktualne…
        if (!staleHint && !staleVerdict)
        {
            // …nic nie robimy.
            return;
        }

        // Podpowiedź nieaktualna…
        if (staleHint)
        {
            // …poziom 0…
            HintLevel = 0;
            // …brak kroku…
            HintStep = null;
            // …brak schematu.
            _hintDiagram = null;
        }

        // Werdykt nieaktualny…
        if (staleVerdict)
        {
            // …brak werdyktu…
            Diagnosis = null;
            // …brak błędu…
            Error = null;
            // …brak schematu.
            _checkedDiagram = null;
        }

        // Powiadamiamy.
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
