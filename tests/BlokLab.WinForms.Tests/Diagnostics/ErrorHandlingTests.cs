using BlokLab.WinForms.Diagnostics;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Diagnostics;

public class ErrorHandlingTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "bloklab-log-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private static Exception Thrown(Exception error)
    {
        try
        {
            throw error;
        }
        catch (Exception caught)
        {
            return caught;
        }
    }

    [Fact]
    public void Write_AppendsEntriesToTheFileOfTheDay()
    {
        var log = new ErrorLog(_folder);
        var day = new DateTime(2026, 12, 14, 10, 0, 0);

        string? first = log.Write(Thrown(new InvalidOperationException("pierwszy")), day);
        string? second = log.Write(Thrown(new InvalidOperationException("drugi")), day.AddHours(1));
        string text = File.ReadAllText(log.FileOf(day));

        Assert.Equal(log.FileOf(day), first);
        Assert.Equal(first, second);
        Assert.EndsWith("2026-12-14.txt", first);
        Assert.Contains("pierwszy", text);
        Assert.Contains("drugi", text);
        Assert.Contains("2026-12-14 10:00:00", text);
        Assert.Contains("2026-12-14 11:00:00", text);
        Assert.Contains(BlokLab.WinForms.Start.SplashForm.VersionText(), text);
        Assert.Contains(nameof(Thrown), text);
    }

    [Fact]
    public void Entry_HidesTheUserProfileFolderAndTheUserName()
    {
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        string entry = ErrorLog.Entry(Thrown(new IOException("brak pliku " + Path.Combine(profile, "Desktop", "x.blok"))), DateTime.Now);

        Assert.DoesNotContain(profile, entry, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("%USERPROFILE%", entry);
        Assert.DoesNotContain(Environment.UserName, entry, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Write_ReturnsNullWhenTheFolderCannotBeCreated()
    {
        Directory.CreateDirectory(_folder);
        string blocker = Path.Combine(_folder, "plik");
        File.WriteAllText(blocker, "x");
        var log = new ErrorLog(Path.Combine(blocker, "dziennik"));

        Assert.Null(log.Write(new InvalidOperationException("x")));
    }

    [Fact]
    public void ForCurrentUser_IsTheFolderDziennikInAppData()
    {
        Assert.EndsWith(Path.Combine("BlokLab", "dziennik"), ErrorLog.ForCurrentUser().Folder, StringComparison.OrdinalIgnoreCase);
    }

    public static TheoryData<Exception> Errors => new()
    {
        new InvalidOperationException("Object reference not set to an instance of an object"),
        new NullReferenceException(),
        new ArgumentNullException("x"),
        new IOException("disk"),
        new UnauthorizedAccessException(),
        new OutOfMemoryException(),
        new FormatException("parse error"),
    };

    [Theory]
    [MemberData(nameof(Errors))]
    public void Message_IsPolishAndHasNoTechnicalWords(Exception error)
    {
        string text = ErrorMessages.Describe(error);
        string lower = text.ToLowerInvariant();

        Assert.False(string.IsNullOrWhiteSpace(text));
        foreach (string banned in new[] { "exception", "null", "parse error", "stack", "object reference" })
        {
            Assert.DoesNotContain(banned, lower);
        }

        Assert.DoesNotContain(error.GetType().Name, text);
    }

    [Fact]
    public void Message_DependsOnTheKindOfError()
    {
        Assert.Equal(Ui.ErrorMemory, ErrorMessages.Describe(new OutOfMemoryException()));
        Assert.Equal(Ui.ErrorAccess, ErrorMessages.Describe(new UnauthorizedAccessException()));
        Assert.Equal(Ui.ErrorFile, ErrorMessages.Describe(new FileNotFoundException()));
        Assert.Equal(Ui.ErrorGeneral, ErrorMessages.Describe(new InvalidOperationException()));
    }

    [Fact]
    public void About_NamesTheFileOrSaysItFailed()
    {
        Assert.Contains(@"C:\x\2026-12-14.txt", ErrorMessages.About(@"C:\x\2026-12-14.txt"));
        Assert.Equal(Ui.ErrorLogFailed, ErrorMessages.About(null));
    }

    [Fact]
    public void Handle_WritesTheLogBeforeAskingTheUser_AndReturnsTheChoice()
    {
        var log = new ErrorLog(_folder);
        string? seenFile = null;
        bool logExistedWhenAsked = false;
        var handler = new ErrorHandler(log, (error, file) =>
        {
            seenFile = file;
            logExistedWhenAsked = file is not null && File.Exists(file);
            return ErrorChoice.Continue;
        });

        ErrorChoice choice = handler.Handle(Thrown(new InvalidOperationException("kaboom")));

        Assert.Equal(ErrorChoice.Continue, choice);
        Assert.NotNull(seenFile);
        Assert.True(logExistedWhenAsked);
        Assert.Contains("kaboom", File.ReadAllText(seenFile!));
    }

    [Fact]
    public void Handle_StillAsksWhenTheLogCannotBeWritten()
    {
        Directory.CreateDirectory(_folder);
        string blocker = Path.Combine(_folder, "plik");
        File.WriteAllText(blocker, "x");
        string? seen = "nie ustawiono";
        var handler = new ErrorHandler(new ErrorLog(Path.Combine(blocker, "d")), (_, file) =>
        {
            seen = file;
            return ErrorChoice.Exit;
        });

        ErrorChoice choice = handler.Handle(new InvalidOperationException("x"));

        Assert.Null(seen);
        Assert.Equal(ErrorChoice.Exit, choice);
    }

    [Fact]
    public void Handle_APresenterThatFails_DoesNotCauseAnotherError()
    {
        var handler = new ErrorHandler(new ErrorLog(_folder), (_, _) => throw new InvalidOperationException("okno nie działa"));

        Assert.Equal(ErrorChoice.Exit, handler.Handle(new InvalidOperationException("x")));
    }

    [Fact]
    public void Window_ShowsTheMessageTheLogFileAndTheChoices()
    {
        string file = Path.Combine(_folder, "2026-12-14.txt");
        Directory.CreateDirectory(_folder);
        using var window = new ErrorForm(new IOException("x"), file, Theme.Light);

        Assert.Equal(Ui.ErrorHeading, window.Text);
        Assert.Equal(Ui.ErrorFile, window.Message);
        Assert.Contains(file, window.LogText);
        Assert.True(window.OpenFolderButton.Enabled);
        Assert.Equal(DialogResult.Retry, window.AcceptButton!.GetType().GetProperty("DialogResult")!.GetValue(window.AcceptButton));
        Assert.Equal(DialogResult.Abort, window.CancelButton!.GetType().GetProperty("DialogResult")!.GetValue(window.CancelButton));
    }

    [Fact]
    public void Window_WithoutALogFile_SaysSoAndCannotOpenTheFolder()
    {
        using var window = new ErrorForm(new InvalidOperationException("x"), null, Theme.Light);

        Assert.Equal(Ui.ErrorLogFailed, window.LogText);
        Assert.False(window.OpenFolderButton.Enabled);
    }

    [Fact]
    public void Choice_ClosingTheWindowWithoutAButtonMeansExit()
    {
        using var window = new ErrorForm(new InvalidOperationException("x"), null, Theme.Light);

        Assert.Equal(ErrorChoice.Exit, window.Choice);
        window.DialogResult = DialogResult.Retry;
        Assert.Equal(ErrorChoice.Continue, window.Choice);
    }
}
