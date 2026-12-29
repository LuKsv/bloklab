// Biblioteki: atrybuty projektanta, zapis zadań i przykłady.
using System.ComponentModel;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.WinForms.Examples;

// Przestrzeń nazw działu Laplace’a.
namespace BlokLab.WinForms.Laplace;

// Przykłady z plików wzorcowych (LDZ-016): „Zestaw 1 (z zajęć)”, grupy zadań w menu i odnośnik w pustym oknie.
public partial class LaplaceForm
{
    // Pozycje grup: pozycja menu i zadanie.
    private readonly List<(ToolStripMenuItem Item, FileTask Task)> _groupExamples = [];

    /// <summary>The item „Zestaw 1 (z zajęć)” of the menu „Przykłady”.</summary>
    // Atrybut: projektant tego nie pokazuje (pozycja menu).
    [Browsable(false)]
    public ToolStripMenuItem ExampleSetItem => exampleSetMenuItem;

    /// <summary>The link „Wczytaj przykład” shown while the window has no solution yet.</summary>
    // Atrybut: projektant tego nie pokazuje (odnośnik).
    [Browsable(false)]
    public LinkLabel ExampleSetLink => solutionExampleLink;

    /// <summary>The tasks of the groups of the menu „Przykłady” (from <c>examples/laplace</c>): the item and the task it loads.</summary>
    // Atrybut: projektant tego nie pokazuje (przykłady grup).
    [Browsable(false)]
    public IReadOnlyList<(ToolStripMenuItem Item, FileTask Task)> GroupExamples => _groupExamples;

    /// <summary>The submenu of one group of examples.</summary>
    // Podmenu grupy.
    public ToolStripMenuItem GroupMenu(LaplaceExampleKind kind) => kind switch
    {
        // Oryginały.
        LaplaceExampleKind.Originals => exampleOriginalsMenuItem,
        // Rząd 1.
        LaplaceExampleKind.FirstOrder => exampleFirstOrderMenuItem,
        // Rząd 2 i wyższe.
        LaplaceExampleKind.SecondOrder => exampleSecondOrderMenuItem,
        // Układy.
        LaplaceExampleKind.Systems => exampleSystemsMenuItem,
        // Opóźnienia.
        _ => exampleDelaysMenuItem,
    };

    /// <summary>Przykłady → Zestaw 1 (z zajęć): the six tasks of the sheet as a set with their results; false when cancelled.</summary>
    // Wczytuje zestaw z zajęć.
    public bool OpenExampleSet()
    {
        // Anulowano…
        if (!ConfirmDiscard())
        {
            // …zostajemy.
            return false;
        }

        // Zadania zestawu.
        IReadOnlyList<FileTask> tasks = LaplaceExamples.ClassSet;
        // Bez oznaczeń niepewnych zadań ze zdjęcia.
        _uncertainTasks = [];
        // Zadania do okna, z oczekiwanymi wynikami.
        ShowTasks([.. tasks.Select(task => task.Task)], [.. tasks.Select(task => task.Expected)]);
        // Bez pliku i zmian (przykład zapisuje się dopiero „Zapisz jako”).
        _document.Reset(null);
        // Tytuł.
        UpdateTitle();
        // Pasek stanu.
        statusLabel.Text = Ui.LaplaceStatusExampleSet;
        // Gotowe.
        return true;
    }

    /// <summary>Puts one task of a group into the window and solves it (as the other examples); true when solved.</summary>
    // Wczytuje zadanie z grupy.
    public bool OpenExample(FileTask task)
    {
        // Zadanie nie może być null.
        ArgumentNullException.ThrowIfNull(task);
        // Jak pozostałe przykłady.
        return ShowExample(task.Task.Text);
    }

    // Wypełnia podmenu grup zadaniami z plików wzorcowych.
    private void FillExampleGroups()
    {
        // Każda grupa…
        foreach (LaplaceExampleGroup group in LaplaceExamples.Groups())
        {
            // …jej podmenu…
            ToolStripMenuItem menu = GroupMenu(group.Kind);
            // …każde zadanie…
            foreach (FileTask task in group.Tasks)
            {
                // …pozycja z tekstem zadania…
                var item = new ToolStripMenuItem(task.Task.Text) { AccessibleName = group.Name + ": " + task.Task.Text };
                // …kliknięcie wczytuje zadanie…
                item.Click += (_, _) => OpenExample(task);
                // …do podmenu…
                menu.DropDownItems.Add(item);
                // …i na listę.
                _groupExamples.Add((item, task));
            }
        }

        // Podmenu bez zadań nie ma sensu.
        foreach (LaplaceExampleKind kind in Enum.GetValues<LaplaceExampleKind>())
        {
            // Puste: schowane.
            GroupMenu(kind).Visible = GroupMenu(kind).HasDropDownItems;
        }
    }

    // Menu „Zestaw 1 (z zajęć)”.
    private void exampleSetMenuItem_Click(object? sender, EventArgs e) => OpenExampleSet();

    // Odnośnik w pustym oknie.
    private void solutionExampleLink_LinkClicked(object? sender, LinkLabelLinkClickedEventArgs e) => OpenExampleSet();
}
