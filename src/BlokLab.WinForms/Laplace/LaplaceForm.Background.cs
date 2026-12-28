// Biblioteki: liczby i zadania zestawu.
using System.Globalization;
using BlokLab.Engine.Laplace.Notation;

// Przestrzeń nazw działu Laplace’a.
namespace BlokLab.WinForms.Laplace;

// „Rozwiąż wszystkie” w tle (LDZ-029): okno nie zamarza, przycisk zmienia się w „Anuluj”, pasek stanu liczy zadania.
public partial class LaplaceForm
{
    // Bieżące liczenie zestawu (albo null).
    private CancellationTokenSource? _solveAllRun;

    /// <summary>Raised on the window's thread after each task of the set is solved in the background, with its index.</summary>
    // Zdarzenie: kolejne zadanie zestawu rozwiązane.
    public event EventHandler<int>? SetTaskSolved;

    /// <summary>The button „Rozwiąż wszystkie” (it says „Anuluj” while the set is solved).</summary>
    // Atrybut: projektant tego nie zapisuje (przycisk).
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Button SolveAllButton => solveAllButton;

    /// <summary>True while „Rozwiąż wszystkie” solves the set in the background.</summary>
    // Czy zestaw jest właśnie liczony.
    public bool IsSolvingAll => _solveAllRun is not null;

    /// <summary>
    /// Solves every task of the set on a background thread, one after another, so the window keeps answering; the button
    /// says „Anuluj” meanwhile and <see cref="CancelSolveAll"/> (or <paramref name="cancellation"/>) stops after the task
    /// being solved. At the end the first task is shown; returns how many tasks were solved.
    /// </summary>
    // Rozwiązuje cały zestaw w tle.
    public async Task<int> SolveAllAsync(CancellationToken cancellation = default)
    {
        // Już liczy…
        if (_solveAllRun is not null)
        {
            // …nic nowego.
            return 0;
        }

        // Zmiany otwartego zadania do zestawu.
        StoreOpenTask();
        // Liczenie do anulowania (także z zewnątrz).
        using var run = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        // Zapamiętujemy.
        _solveAllRun = run;
        // Zadania w chwili startu (lista może się potem zmienić).
        List<SetTask> set = _set;
        // Kopia zadań do liczenia w tle.
        SetTask[] tasks = [.. set];
        // Poziom szczegółowości.
        Engine.Solutions.DetailLevel level = Detail;
        // Przycisk „Anuluj” i pasek stanu.
        ShowSolvingAll(0, tasks.Length);
        // Każde zadanie, dopóki nie anulowano…
        for (int i = 0; i < tasks.Length && !run.IsCancellationRequested; i++)
        {
            // …numer dla wątku w tle…
            int index = i;
            // …rozwiązanie w tle (wątek okna jest wolny)…
            SolvedSetTask result = await Task.Run(() => SetTaskSolver.Solve(tasks[index], level), CancellationToken.None).ConfigureAwait(false);
            // …stan w liście, na wątku okna.
            OnWindowThread(() => ShowSolvedInSet(set, index, result, tasks.Length));
        }

        // Anulowano?
        bool cancelled = run.IsCancellationRequested;
        // Koniec liczenia i wynik, na wątku okna.
        return OnWindowThread(() => FinishSolvingAll(set, cancelled));
    }

    /// <summary>Stops „Rozwiąż wszystkie” after the task being solved; the solved tasks keep their state.</summary>
    // Anuluje liczenie zestawu.
    public void CancelSolveAll() => _solveAllRun?.Cancel();

    // Wykonuje akcję na wątku okna (gdy okno ma uchwyt z innego wątku), inaczej od razu.
    private T OnWindowThread<T>(Func<T> action) => IsHandleCreated && InvokeRequired ? (T)Invoke(action) : action();

    // Wersja bez wyniku.
    private void OnWindowThread(Action action) => OnWindowThread(() =>
    {
        // Akcja.
        action();
        // Bez wyniku.
        return 0;
    });

    // Przycisk „Anuluj” i postęp w pasku stanu.
    private void ShowSolvingAll(int done, int count)
    {
        // Napis przycisku.
        solveAllButton.Text = Ui.LaplaceSolveAllCancel;
        // Postęp.
        statusLabel.Text = string.Format(CultureInfo.CurrentCulture, Ui.LaplaceSolveAllProgressFormat, done, count);
    }

    // Stan rozwiązanego zadania w liście.
    private void ShowSolvedInSet(List<SetTask> set, int index, SolvedSetTask result, int count)
    {
        // Zestaw w międzyczasie zmieniony…
        if (!ReferenceEquals(set, _set) || index >= _setStates.Count)
        {
            // …nic.
            return;
        }

        // Stan: rozwiązane albo błąd.
        _setStates[index] = result.Solution is not null;
        // Odświeżenie pozycji bez otwierania.
        _refreshingSet = true;
        // Nowy napis.
        setList.Items[index] = ItemText(index);
        // Koniec odświeżania.
        _refreshingSet = false;
        // Postęp.
        ShowSolvingAll(index + 1, count);
        // Zdarzenie.
        SetTaskSolved?.Invoke(this, index);
    }

    // Koniec liczenia: przycisk, pasek stanu, pierwsze zadanie; zwraca liczbę rozwiązanych.
    private int FinishSolvingAll(List<SetTask> set, bool cancelled)
    {
        // Już nie liczy.
        _solveAllRun = null;
        // Napis przycisku.
        solveAllButton.Text = Ui.LaplaceSolveAll;
        // Rozwiązane.
        int solved = _setStates.Count(state => state == true);
        // Zestaw w międzyczasie zmieniony…
        if (!ReferenceEquals(set, _set))
        {
            // …tylko wynik.
            return solved;
        }

        // Ukończone: pierwsze zadanie w oknie (jak „Rozwiąż wszystkie” dotąd).
        if (!cancelled && _set.Count > 0)
        {
            // Pierwsze zadanie już wybrane…
            if (setList.SelectedIndex == 0)
            {
                // …pokazujemy je jeszcze raz.
                OpenSetTask(0);
            }
            // Inne…
            else
            {
                // …wybór pierwszego (otwiera je).
                setList.SelectedIndex = 0;
            }
        }

        // Pasek stanu: wynik albo anulowanie.
        statusLabel.Text = string.Format(CultureInfo.CurrentCulture, cancelled ? Ui.LaplaceSolveAllCancelledFormat : Ui.LaplaceSetSolvedFormat, solved, _set.Count);
        // Wynik.
        return solved;
    }

    // „Rozwiąż wszystkie” albo „Anuluj”.
    private async void solveAllButton_Click(object? sender, EventArgs e)
    {
        // Liczy…
        if (IsSolvingAll)
        {
            // …anulujemy.
            CancelSolveAll();
            // Koniec.
            return;
        }

        // Liczymy w tle.
        await SolveAllAsync();
    }
}
