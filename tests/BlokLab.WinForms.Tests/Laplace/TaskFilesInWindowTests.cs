using System.Collections.Immutable;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.WinForms.Files;
using BlokLab.WinForms.Laplace;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Laplace;

/// <summary>
/// File → New / Open / Save / Save as of the window „Transformata Laplace’a” (LDZ-017): a set survives a save and an open
/// (expected results included), the title shows the file and an asterisk, unsaved changes are asked about, and the copy
/// written every 30 s comes back after a crash. Every file is in a temporary folder.
/// </summary>
public sealed class TaskFilesInWindowTests : IDisposable
{
    private const string Set = """
        1. F(s) = 2/(s^2(3s+1))
        2. v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4
        3. y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0
        """;

    private readonly string _folder = Directory.CreateTempSubdirectory("bloklab-zad-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string File(string name) => Path.Combine(_folder, name);

    private LaplaceForm Form()
    {
        var form = new LaplaceForm(Theme.Light);
        form.UseFiles(new RecentFilesStore(File("ostatnie.txt")), new TaskAutosave(_folder));
        return form;
    }

    [Fact]
    public void ASet_SurvivesSaveAndOpen()
    {
        string path = File("zestaw.zad");
        using (LaplaceForm form = Form())
        {
            Assert.True(form.LoadSet(Set));
            Assert.True(form.SaveTo(path));
        }

        using LaplaceForm opened = Form();
        Assert.Null(opened.OpenFile(path));

        Assert.Equal(["F(s) = 2/(s^2(3s+1))", "v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4", "y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0"], opened.SetTasks.Select(task => task.Text));
        Assert.Equal(3, opened.SetList.Items.Count);
        Assert.False(opened.Document.IsModified);
        Assert.Equal(Path.GetFullPath(path), opened.Document.Path);
    }

    [Fact]
    public void TheExpectedLines_OfAFile_AreKeptByASave()
    {
        string path = File("z-wynikami.zad");
        System.IO.File.WriteAllText(path, "# BlokLab zadania 1\r\n\r\n1. x' + 2x = 0, x(0+) = 1\r\noczekiwane: x(t) = e^(-2*t)\r\n\r\n2. F(s) = 1/(s+1)\r\noczekiwane: f(t) = e^(-t)\r\n");
        using LaplaceForm form = Form();
        Assert.Null(form.OpenFile(path));

        Assert.True(form.SaveTo(path));

        Assert.True(TaskDocument.TryRead(System.IO.File.ReadAllText(path), out ImmutableArray<FileTask>? tasks, out _));
        Assert.Equal(["x(t) = e^(-2*t)"], tasks.Value[0].Expected);
        Assert.Equal(["f(t) = e^(-t)"], tasks.Value[1].Expected);
    }

    [Fact]
    public void OneTask_IsSavedWithTheValuesOfTheFields_AndOpensIntoTheEquationField()
    {
        string path = File("jedno.zad");
        using (LaplaceForm form = Form())
        {
            form.EquationText = "x'' + 3x' + 2x = 0, x(0+) = 1, x'(0+) = -1";
            Assert.True(form.SaveTo(path));
        }

        using LaplaceForm opened = Form();
        Assert.Null(opened.OpenFile(path));

        Assert.Empty(opened.SetTasks);
        Assert.Equal(["1", "-1"], opened.ConditionBoxes.Select(box => box.Text));
        Assert.True(opened.Solve());
        Assert.Equal("x(t) = e^(-t)", BlokLab.Algebra.Display.TextFormatter.Format(opened.LastSolution!.Solution.Result));
    }

    [Fact]
    public void AnEditedTaskOfTheSet_IsSavedAsEdited()
    {
        string path = File("zmiana.zad");
        using LaplaceForm form = Form();
        Assert.True(form.LoadSet(Set));
        form.SetList.SelectedIndex = 1;

        form.ConditionBoxes[0].Text = "3";
        Assert.True(form.SaveTo(path));

        using LaplaceForm opened = Form();
        Assert.Null(opened.OpenFile(path));
        Assert.Equal("v'' + 4v' + 4v = 0, v(0+) = 3, v'(0+) = 4", opened.SetTasks[1].Text);
        Assert.Equal("F(s) = 2/(s^2(3s+1))", opened.SetTasks[0].Text);
    }

    [Fact]
    public void TheTitle_ShowsTheFileAndAnAsteriskForChanges()
    {
        string path = File("tytul.zad");
        using LaplaceForm form = Form();
        Assert.Equal(Ui.LaplaceWindowTitle, form.Text);

        form.EquationBox.Text = "x' + x = 0";
        Assert.Equal($"{Ui.LaplaceUntitled}* · {Ui.LaplaceWindowTitle}", form.Text);

        Assert.True(form.SaveTo(path));
        Assert.Equal($"tytul.zad · {Ui.LaplaceWindowTitle}", form.Text);

        form.EquationBox.Text = "x' + 2x = 0";
        Assert.Equal($"tytul.zad* · {Ui.LaplaceWindowTitle}", form.Text);
    }

    [Fact]
    public void TheCopy_IsWrittenOnlyWithChanges_AndComesBackAfterACrash()
    {
        using (LaplaceForm crashed = Form())
        {
            Assert.False(crashed.AutosaveNow());
            Assert.True(crashed.LoadSet(Set));
            Assert.True(crashed.AutosaveNow());
            // A crash: the window is never closed, so the copy stays.
        }

        Assert.True(System.IO.File.Exists(Path.Combine(_folder, TaskAutosave.FileName)));
        using LaplaceForm next = Form();
        Assert.True(next.RecoverAutosave());

        Assert.Equal(3, next.SetTasks.Count);
        Assert.True(next.Document.IsModified);
        Assert.Null(next.Document.Path);
        Assert.Equal(Ui.LaplaceStatusRecovered, next.StatusText);
    }

    [Fact]
    public void ARefusedCopy_IsThrownAway_AndASaveRemovesTheCopy()
    {
        using (LaplaceForm crashed = Form())
        {
            crashed.EquationBox.Text = "x' + x = 0";
            Assert.True(crashed.AutosaveNow());
        }

        using (LaplaceForm refused = Form())
        {
            refused.ConfirmRecover = () => false;
            Assert.False(refused.RecoverAutosave());
            Assert.Equal("", refused.EquationText);
        }

        Assert.False(System.IO.File.Exists(Path.Combine(_folder, TaskAutosave.FileName)));
        using LaplaceForm saved = Form();
        saved.EquationBox.Text = "x' + x = 0";
        Assert.True(saved.AutosaveNow());
        Assert.True(saved.SaveTo(File("zapis.zad")));
        Assert.False(System.IO.File.Exists(Path.Combine(_folder, TaskAutosave.FileName)));
    }

    [Theory]
    [InlineData(DialogResult.Cancel, false, true)]
    [InlineData(DialogResult.No, true, true)]
    [InlineData(DialogResult.Yes, true, false)]
    public void UnsavedChanges_AreAskedAbout(DialogResult answer, bool cleared, bool stillModifiedFile)
    {
        string path = File("pytanie.zad");
        using LaplaceForm form = Form();
        Assert.True(form.SaveTo(path));
        form.EquationBox.Text = "x' + 3x = 0";
        int asked = 0;
        form.ConfirmUnsaved = () => { asked++; return answer; };

        bool done = form.NewTasks();

        Assert.Equal(1, asked);
        Assert.Equal(cleared, done);
        Assert.Equal(cleared ? "" : "x' + 3x = 0", form.EquationText);
        Assert.Equal(stillModifiedFile, !System.IO.File.ReadAllText(path).Contains("x' + 3x = 0", StringComparison.Ordinal));
    }

    [Fact]
    public void OpenedFiles_GoToRecent_AndAMissingFileLeavesIt()
    {
        string path = File("ostatni.zad");
        using LaplaceForm form = Form();
        Assert.True(form.LoadSet(Set));
        Assert.True(form.SaveTo(path));

        Assert.Equal([Path.GetFullPath(path)], form.RecentTasks!.Items);
        Assert.Equal("&1 ostatni.zad", form.RecentMenu.DropDownItems[0].Text);

        System.IO.File.Delete(path);
        string? error = form.OpenFile(path);

        Assert.NotNull(error);
        Assert.Contains(Ui.LaplaceFileMissing, error, StringComparison.Ordinal);
        Assert.Empty(form.RecentTasks.Items);
        Assert.Equal(Ui.MenuRecentEmpty, form.RecentMenu.DropDownItems[0].Text);
    }

    [Fact]
    public void ABrokenFile_GivesAPolishMessage_AndKeepsTheTasks()
    {
        string path = File("zly.zad");
        System.IO.File.WriteAllText(path, "# BlokLab zadania 99\r\n1. x' + x = 0\r\n");
        using LaplaceForm form = Form();
        form.EquationBox.Text = "x' + 5x = 0";

        string? error = form.OpenFile(path);

        Assert.NotNull(error);
        Assert.StartsWith("Nie udało się otworzyć pliku", error, StringComparison.Ordinal);
        Assert.Equal("x' + 5x = 0", form.EquationText);
    }
}
