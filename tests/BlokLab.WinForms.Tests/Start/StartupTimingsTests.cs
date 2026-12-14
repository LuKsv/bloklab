using BlokLab.WinForms.Start;

namespace BlokLab.WinForms.Tests.Start;

public class StartupTimingsTests
{
    private static readonly DateTime When = new(2026, 12, 14, 9, 30, 5);

    private static List<StartupStageResult> Stages(params (string Name, int Ms, bool Failed)[] items) =>
        [.. items.Select(item => new StartupStageResult(item.Name, TimeSpan.FromMilliseconds(item.Ms), item.Failed))];

    [Fact]
    public void Format_HasAStageLineEachWithItsMilliseconds_TheMainWindowAndTheTotal()
    {
        string report = StartupTimings.Format(Stages(("Etap A", 120, false), ("Etap B", 80, false)), TimeSpan.FromMilliseconds(300), When);
        string[] lines = report.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(Ui.StartupReportTitle, lines[0]);
        Assert.Equal($"{Ui.StartupReportDate}\t2026-12-14 09:30:05", lines[1]);
        Assert.Equal("Etap A\t120 ms", lines[2]);
        Assert.Equal("Etap B\t80 ms", lines[3]);
        Assert.Equal($"{Ui.StartupReportMainWindow}\t300 ms", lines[4]);
        Assert.Equal($"{Ui.StartupReportTotal}\t500 ms", lines[5]);
    }

    [Fact]
    public void Format_ComparesTheTotalWithTheGoalOfTwoSeconds()
    {
        string fast = StartupTimings.Format(Stages(("A", 1000, false)), TimeSpan.FromMilliseconds(500), When);
        string slow = StartupTimings.Format(Stages(("A", 1500, false)), TimeSpan.FromMilliseconds(600), When);

        Assert.Contains($"{Ui.StartupReportGoal}\t{Ui.StartupReportMet}", fast);
        Assert.Contains($"{Ui.StartupReportGoal}\t{Ui.StartupReportMissed}", slow);
        Assert.Equal(TimeSpan.FromSeconds(2), StartupTimings.Goal);
    }

    [Fact]
    public void Format_MarksAFailedStage()
    {
        string report = StartupTimings.Format(Stages(("Zły", 10, true)), TimeSpan.Zero, When);

        Assert.Contains("Zły" + Ui.StartupReportFailed + "\t10 ms", report);
    }

    [Fact]
    public void Format_UsesTheSameNumbersInEveryCulture()
    {
        CultureInfoScope.Run("pl-PL", () =>
        {
            string report = StartupTimings.Format(Stages(("A", 1234, false)), TimeSpan.Zero, When);

            Assert.Contains("A\t1234 ms", report);
            Assert.Contains("2026-12-14 09:30:05", report);
        });
    }

    [Fact]
    public void SaveAndLoad_KeepTheReportInTheFile()
    {
        string dir = Path.Combine(Path.GetTempPath(), "bloklab-timings-" + Guid.NewGuid().ToString("N"));
        try
        {
            var timings = new StartupTimings(Path.Combine(dir, "sub", "czas-startu.txt"));
            Assert.Null(timings.Load());

            Assert.True(timings.Save("raport\r\nżółć"));

            Assert.Equal("raport\r\nżółć", timings.Load());
        }
        finally
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, recursive: true);
            }
        }
    }

    [Fact]
    public void Save_ReturnsFalseWhenTheFileCannotBeWritten()
    {
        string dir = Path.Combine(Path.GetTempPath(), "bloklab-timings-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            // The path of the file is a folder.
            var timings = new StartupTimings(dir);

            Assert.False(timings.Save("x"));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void ForCurrentUser_IsAFileInTheLocalAppDataFolderOfTheProgram()
    {
        string path = StartupTimings.ForCurrentUser().Path;

        Assert.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), path, StringComparison.OrdinalIgnoreCase);
        Assert.EndsWith(Path.Combine("BlokLab", "czas-startu.txt"), path, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Program_KnowsTheMeasuringArgument()
    {
        System.Reflection.FieldInfo? field = typeof(BlokLab.WinForms.Start.StartupTimings).Assembly.GetType("BlokLab.WinForms.Program")!
            .GetField("StartupTimeArgument", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

        Assert.Equal("--czas-startu", field!.GetRawConstantValue());
    }
}

internal static class CultureInfoScope
{
    public static void Run(string culture, Action action)
    {
        System.Globalization.CultureInfo before = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo(culture);
            action();
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = before;
        }
    }
}
