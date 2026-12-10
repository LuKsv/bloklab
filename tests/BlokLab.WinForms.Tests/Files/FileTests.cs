using BlokLab.Engine.Diagrams;
using BlokLab.WinForms.Files;

namespace BlokLab.WinForms.Tests.Files;

/// <summary>Saving, opening, recent files, the question about unsaved changes and the autosave (WIN-016).</summary>
public class FileTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "bloklab-files-" + Guid.NewGuid().ToString("N"));

    public FileTests() => Directory.CreateDirectory(_directory);

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private string P(string name) => Path.Combine(_directory, name);

    private MainForm Form(bool recent = false, bool autosave = false)
    {
        var form = new MainForm(() => false, null, recent ? new RecentFilesStore(P("ostatnie.txt")) : null, autosave ? new AutosaveStore(P("autozapis.json")) : null);
        form.OpenExample("01-pojedyncza-petla.blok");
        return form;
    }

    [Fact]
    public void Json_KeepsEveryVersion_AndBlokKeepsTheActiveDiagram()
    {
        using MainForm form = Form();
        form.Editor.AddVersion();
        Document document = form.Editor.ToDocument();

        Assert.Null(DocumentFiles.Write(P("a.json"), document));
        Document? back = DocumentFiles.Read(P("a.json")).Document;
        Assert.Equal(document.Versions.Length, back!.Versions.Length);
        Assert.Equal(document.ActiveIndex, back.ActiveIndex);

        Assert.Null(DocumentFiles.Write(P("a.blok"), document));
        Document? script = DocumentFiles.Read(P("a.blok")).Document;
        Assert.Single(script!.Versions);
        Assert.Equal(document.Active.Diagram.Elements.Length, script.Active.Diagram.Elements.Length);
    }

    [Fact]
    public void BadFiles_GiveReadablePolishMessages_NotExceptions()
    {
        File.WriteAllText(P("zly.json"), "to nie jest json");
        File.WriteAllText(P("zly.blok"), "blok ??? !!!");

        foreach (string name in new[] { "zly.json", "zly.blok", "nie-ma.json" })
        {
            DocumentReadResult result = DocumentFiles.Read(P(name));
            Assert.Null(result.Document);
            Assert.False(string.IsNullOrWhiteSpace(result.Error), name);
            Assert.DoesNotContain("exception", result.Error!, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("null", result.Error!, StringComparison.Ordinal);
        }

        Assert.Equal(Ui.FileCannotRead, DocumentFiles.Read(P("nie-ma.json")).Error);
    }

    [Fact]
    public void Write_ToAnImpossiblePlace_SaysSo()
    {
        string blocked = P("plik.txt");
        File.WriteAllText(blocked, "x");

        Assert.Equal(Ui.FileCannotWrite, DocumentFiles.Write(Path.Combine(blocked, "a.json"), Document.Of(Diagram.Empty)));
    }

    [Fact]
    public void RecentFiles_AreNewestFirst_WithoutRepeats_LimitedAndRemembered()
    {
        var store = new RecentFilesStore(P("ostatnie.txt"));
        for (int i = 0; i < 12; i++)
        {
            store.Add(P($"{i}.json"));
        }

        store.Add(P("5.json"));

        Assert.Equal(RecentFilesStore.Capacity, store.Items.Count);
        Assert.Equal(Path.GetFullPath(P("5.json")), store.Items[0]);
        Assert.Equal(Path.GetFullPath(P("11.json")), store.Items[1]);
        Assert.Equal(store.Items, new RecentFilesStore(P("ostatnie.txt")).Items);

        store.Remove(P("5.json"));
        Assert.DoesNotContain(Path.GetFullPath(P("5.json")), store.Items);
    }

    [Fact]
    public void Autosave_SavesLoadsAndClears_AndADamagedCopyIsIgnored()
    {
        var store = new AutosaveStore(P("auto.json"));
        Assert.Null(store.Load());

        Assert.True(store.Save(Document.Of(Diagram.Empty)));
        Assert.NotNull(store.Load());
        store.Clear();
        Assert.Null(store.Load());

        File.WriteAllText(store.Path, "{ zepsute");
        Assert.Null(store.Load());
    }

    [Fact]
    public void Save_WritesTheFile_MarksItSaved_ShowsTheNameAndFillsTheRecentMenu()
    {
        using MainForm form = Form(recent: true);
        form.Editor.AddVersion();
        Assert.True(form.Editor.IsModified);

        Assert.Null(form.SaveFileAs(P("moj.json")));

        Assert.False(form.Editor.IsModified);
        Assert.Equal(Path.GetFullPath(P("moj.json")), form.CurrentPath);
        Assert.Contains("moj.json", form.Text);
        Assert.Equal("moj.json", Assert.Single(form.RecentMenuItems).Text);

        form.Editor.AddVersion();
        Assert.True(form.Editor.IsModified);
        Assert.True(form.SaveFile());
        Assert.False(form.Editor.IsModified);
        Assert.Equal(3, DocumentFiles.Read(P("moj.json")).Document!.Versions.Length);
    }

    [Fact]
    public void Open_LoadsTheDocument_AndAWrongFileKeepsTheCurrentOne()
    {
        using MainForm source = Form();
        source.Editor.AddVersion();
        Assert.Null(source.SaveFileAs(P("z.json")));

        using MainForm form = new(() => false);
        Assert.Null(form.OpenFile(P("z.json")));
        Assert.Equal(2, form.Editor.VersionNames.Length);
        Assert.False(form.Editor.IsModified);
        Assert.Equal(Path.GetFullPath(P("z.json")), form.CurrentPath);

        File.WriteAllText(P("zly.json"), "nic");
        Assert.NotNull(form.OpenFile(P("zly.json")));
        Assert.Equal(Path.GetFullPath(P("z.json")), form.CurrentPath);
        Assert.Equal(2, form.Editor.VersionNames.Length);
    }

    [Fact]
    public void UnsavedChanges_AreAskedAbout_BeforeNewOrClosing()
    {
        using MainForm form = Form();
        Assert.False(form.Editor.IsModified);
        form.Editor.AddVersion();
        Assert.True(form.Editor.IsModified);

        form.ConfirmUnsaved = () => DialogResult.Cancel;
        Assert.False(form.ConfirmDiscard());

        form.ConfirmUnsaved = () => DialogResult.No;
        Assert.True(form.ConfirmDiscard());

        // „Tak” saves first; with a file already chosen no dialog is needed.
        Assert.Null(form.SaveFileAs(P("p.json")));
        form.Editor.AddVersion();
        form.ConfirmUnsaved = () => DialogResult.Yes;
        Assert.True(form.ConfirmDiscard());
        Assert.False(form.Editor.IsModified);
        Assert.Equal(3, DocumentFiles.Read(P("p.json")).Document!.Versions.Length);

        form.ConfirmUnsaved = () => throw new InvalidOperationException("nothing changed, so nothing to ask");
        Assert.True(form.ConfirmDiscard());
    }

    [Fact]
    public void Autosave_WritesOnlyChangedWork_AndRestoreBringsItBackAsUnsaved()
    {
        using (MainForm form = Form(autosave: true))
        {
            Assert.False(form.AutosaveNow());
            form.Editor.AddVersion();
            Assert.True(form.AutosaveNow());
            Assert.True(File.Exists(P("autozapis.json")));
        }

        using MainForm next = new(() => false, null, null, new AutosaveStore(P("autozapis.json")));
        Assert.True(next.Editor.Diagram.Elements.IsEmpty);

        Assert.True(next.RestoreAutosave());

        Assert.False(next.Editor.Diagram.Elements.IsEmpty);
        Assert.True(next.Editor.IsModified);
        Assert.Null(next.CurrentPath);

        // A saved document leaves no copy behind.
        Assert.Null(next.SaveFileAs(P("gotowe.json")));
        Assert.False(File.Exists(P("autozapis.json")));
        Assert.False(next.AutosaveNow());
    }

    [Fact]
    public void FileMenu_HasOpenSaveAndTheRecentFiles()
    {
        using MainForm form = Form(recent: true);

        Assert.Equal(Ui.MenuRecentEmpty, Assert.Single(form.RecentMenuItems).Text);
        Assert.False(form.RecentMenuItems[0].Enabled);
    }

    [Fact]
    public void BlokScriptFile_WithoutPositions_IsOpenedWithAnAutomaticLayout_AndSavedBackAsBlok()
    {
        File.WriteAllText(P("bez-pozycji.blok"), """
            tytuł: Pętla
            wejścia: U
            wyjścia: Y

            U -> S1 -> G1 -> P1 -> Y
            P1 -> H1 -> -S1
            """);
        using var form = new MainForm(() => false);

        Assert.Null(form.OpenFile(P("bez-pozycji.blok")));

        Diagram diagram = form.Editor.Diagram;
        Assert.NotEmpty(diagram.Elements);
        Assert.Equal(diagram.Elements.Length, diagram.Elements.Select(e => e.Position).Distinct().Count());
        Assert.True(form.Solve());

        Assert.Null(form.SaveFileAs(P("zapis.blok")));
        Diagram back = DocumentFiles.Read(P("zapis.blok")).Document!.Active.Diagram;
        Assert.Equal(diagram.Elements.Length, back.Elements.Length);
        Assert.Equal(diagram.Wires.Length, back.Wires.Length);
    }
}
