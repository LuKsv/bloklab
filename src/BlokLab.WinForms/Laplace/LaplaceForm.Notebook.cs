// Biblioteki: atrybuty projektanta, rozwiązania, kontrolki i panel rozwiązania.
using System.ComponentModel;
using BlokLab.Engine.Solutions;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Solving;

// Przestrzeń nazw działu Laplace’a.
namespace BlokLab.WinForms.Laplace;

// Widok → „Zeszyt” / „Karty kroków” (LDZ-037): rozwiązanie jak w zeszycie albo jako karty kroków.
public partial class LaplaceForm
{
    // Widok zeszytu włączony.
    private bool _notebook;

    /// <summary>
    /// True when the solution is shown „jak w zeszycie” (Widok → „Zeszyt”), false for the step cards; a change shows the
    /// solved task again and is remembered with the window settings.
    /// </summary>
    // Atrybut: projektant tego nie zapisuje (widok rozwiązania).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Notebook
    {
        // Bieżący widok.
        get => _notebook;
        // Nowy widok…
        set
        {
            // …zapamiętany…
            _notebook = value;
            // …zaznaczenie w menu…
            (notebookMenuItem.Checked, cardsMenuItem.Checked) = (value, !value);
            // …rozwiązane zadanie pokazujemy jeszcze raz.
            ShowSolvedAgain();
        }
    }

    // Pokazuje rozwiązane zadanie jeszcze raz (po zmianie widoku albo wstępu).
    private void ShowSolvedAgain()
    {
        // Rozwiązane metodą operatorową…
        if (LastClassical is null && (LastSolution is not null || LastOriginal is not null || LastSystem is not null))
        {
            // …ponownie.
            Solve();
        }
    }

    /// <summary>The items Widok → „Zeszyt” and „Karty kroków”.</summary>
    // Atrybut: projektant tego nie zapisuje (pozycje menu).
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public (ToolStripMenuItem Notebook, ToolStripMenuItem Cards) ViewItems => (notebookMenuItem, cardsMenuItem);

    // Numer zadania otwartego z zestawu (albo null).
    private int? OpenTaskNumber => _openSetIndex >= 0 && _openSetIndex < _set.Count ? _set[_openSetIndex].Number : null;

    // Dodaje rozwiązanie w wybranym widoku: zeszyt, ciągłe kroki równania albo karty.
    private void AddSolution(StackPanel content, Solution solution, bool equation)
    {
        // Wstęp teoretyczny nad rozwiązaniem (gdy włączony).
        AddTheoryIntro(content, solution);
        // Zeszyt…
        if (_notebook)
        {
            // …bloki jeden pod drugim.
            NotebookContent.Add(content, solution, OpenTaskNumber, WindowsClipboard.SetText);
        }
        // Równanie w widoku kroków…
        else if (equation)
        {
            // …kroki z ramką wyniku w kroku (wynik przypięty nad krokami).
            SolutionContent.Add(content, solution, WindowsClipboard.SetText, null, resultAtTheEnd: false);
        }
        // Inne zadania…
        else
        {
            // …karty kroków.
            SolutionContent.AddCards(content, solution, WindowsClipboard.SetText, label => ShowTable(label), section => ShowTheory(section));
        }
    }

    // Menu „Zeszyt” albo „Karty kroków”.
    private void notebookMenuItem_Click(object? sender, EventArgs e) => Notebook = sender == notebookMenuItem;
}
