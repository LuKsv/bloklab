using BlokLab.WinForms.Diagnostics;

namespace BlokLab.WinForms.Tests.Diagnostics;

public class ProblemReportTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "bloklab-report-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private ErrorLog LogWithEntry(string message)
    {
        var log = new ErrorLog(_folder);
        _ = log.Write(new InvalidOperationException(message), new DateTime(2026, 12, 14, 10, 0, 0));
        return log;
    }

    [Fact]
    public void Build_HasDescriptionVersionAndLog()
    {
        string text = ProblemReport.Build("Program zamarł po kliknięciu", LogWithEntry("boom"), null);

        Assert.Contains("Program zamarł po kliknięciu", text, StringComparison.Ordinal);
        Assert.Contains("Wersja: ", text, StringComparison.Ordinal);
        Assert.Contains("boom", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Build_HidesUserNameAndProfileFolder()
    {
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string description = $"Plik {Path.Combine(profile, "schemat.blok")} nie działa, użytkownik {Environment.UserName}";

        string text = ProblemReport.Build(description, LogWithEntry($"w {profile}"), null);

        Assert.DoesNotContain(profile, text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(Environment.UserName, text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Build_AttachesTheDiagramOnlyWhenGiven()
    {
        Assert.DoesNotContain("BlokScript", ProblemReport.Build("x", null, null), StringComparison.Ordinal);
        Assert.Contains("wejscie X", ProblemReport.Build("x", null, "wejscie X"), StringComparison.Ordinal);
    }

    [Fact]
    public void Build_WithoutLogSaysItIsEmpty()
    {
        Assert.Contains("(pusty)", ProblemReport.Build("x", new ErrorLog(_folder), null), StringComparison.Ordinal);
    }

    [Fact]
    public void Save_WritesTheFileAndReportsFailure()
    {
        Directory.CreateDirectory(_folder);
        string path = Path.Combine(_folder, "zgloszenie.txt");

        Assert.True(ProblemReport.Save(path, "opis", null, null));
        Assert.Contains("opis", File.ReadAllText(path), StringComparison.Ordinal);
        Assert.False(ProblemReport.Save(Path.Combine(_folder, "brak", "x.txt"), "opis", null, null));
    }

    [Fact]
    public void Form_DoesNotAttachTheDiagramByDefault()
    {
        using var form = new ProblemReportForm();
        Assert.False(form.IncludeDiagram);
    }
}
