using BlokLab.WinForms.Theming;
using BlokLab.WinForms.Toasts;

namespace BlokLab.WinForms.Tests.Toasts;

/// <summary>The short messages in the corner of the window (UX-023).</summary>
public class ToastTests
{
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(1);

    [Fact]
    public void AMessage_AppearsAtOnce_AndDisappearsAfterItsTime()
    {
        var queue = new ToastQueue();
        queue.Add(new Toast("Zapisano", DurationMs: 2000));
        Assert.Equal("Zapisano", queue.Current?.Text);

        queue.Advance(Second);
        Assert.NotNull(queue.Current);
        queue.Advance(Second);
        Assert.Null(queue.Current);
    }

    [Fact]
    public void Messages_AreShownOneAfterAnotherInOrder()
    {
        var queue = new ToastQueue();
        queue.Add(new Toast("a", DurationMs: 1000));
        queue.Add(new Toast("b", DurationMs: 1000));
        queue.Add(new Toast("c", DurationMs: 1000));
        Assert.Equal(2, queue.Waiting);

        var seen = new List<string?> { queue.Current?.Text };
        for (int i = 0; i < 3; i++)
        {
            queue.Advance(Second);
            seen.Add(queue.Current?.Text);
        }

        Assert.Equal(["a", "b", "c", null], seen);
    }

    [Fact]
    public void ARepeatedMessage_OnlyRestartsTheTime()
    {
        var queue = new ToastQueue();
        queue.Add(new Toast("Zapisano", DurationMs: 2000));
        queue.Advance(Second);
        queue.Add(new Toast("Zapisano", DurationMs: 2000));
        Assert.Equal(0, queue.Waiting);
        queue.Advance(Second);
        Assert.NotNull(queue.Current);
    }

    [Fact]
    public void TheWaitingLine_IsLimited()
    {
        var queue = new ToastQueue();
        for (int i = 0; i < 20; i++)
        {
            queue.Add(new Toast($"m{i}"));
        }

        Assert.Equal(ToastQueue.MaxWaiting, queue.Waiting);
    }

    [Fact]
    public void TheAction_RunsOnceAndEndsTheMessage()
    {
        var queue = new ToastQueue();
        int runs = 0;
        Assert.False(queue.Invoke());
        queue.Add(new Toast("Usunięto", "Cofnij", () => runs++));
        Assert.True(queue.Invoke());
        Assert.Equal(1, runs);
        Assert.Null(queue.Current);
        Assert.False(queue.Invoke());
    }

    [Fact]
    public void AMessageWithoutAnAction_HasNothingToInvoke()
    {
        var queue = new ToastQueue();
        queue.Add(new Toast("Skopiowano"));
        Assert.False(queue.Invoke());
        Assert.NotNull(queue.Current);
    }

    [Fact]
    public void TheView_IsHiddenWithoutAMessage_AndGivesTheTextToScreenReaders()
    {
        using var view = new ToastView();
        Assert.False(view.Visible);
        Assert.Equal(AccessibleRole.Alert, view.AccessibleRole);

        view.Show("Zapisano: a.blok");
        Assert.True(view.Visible);
        Assert.Equal("Zapisano: a.blok", view.AccessibleName);
        Assert.Equal("Zapisano: a.blok", view.CurrentText);

        view.Queue.Dismiss();
        Assert.False(view.Visible);
    }

    [Fact]
    public void TheView_StaysInTheBottomRightCorner_AboveTheInset()
    {
        using var host = new Form { ClientSize = new Size(800, 600) };
        using var view = new ToastView();
        view.Attach(host, () => 22);
        view.Show("Skopiowano.");
        Assert.True(view.Right <= host.ClientSize.Width);
        Assert.True(view.Right > host.ClientSize.Width - 80);
        Assert.True(view.Bottom <= host.ClientSize.Height - 22);

        host.ClientSize = new Size(1000, 700);
        Assert.True(view.Right > 900);
        Assert.True(view.Bottom <= 700 - 22);
    }

    [Fact]
    public void TheView_PaintsInBothThemes()
    {
        foreach (ThemePalette palette in new[] { Theme.Light, Theme.Dark })
        {
            using var host = new Form { ClientSize = new Size(600, 300), BackColor = Color.Magenta };
            using var view = new ToastView();
            view.Attach(host, () => 0);
            view.ApplyTheme(palette);
            view.Show("Zapisano", "Cofnij", () => { });
            using var bitmap = new Bitmap(view.Width, view.Height);
            host.Show();
            view.DrawToBitmap(bitmap, new Rectangle(Point.Empty, view.Size));
            Color expected = palette.IsDark ? palette.Surface : palette.Text;
            Color pixel = bitmap.GetPixel(6, view.Height / 2);
            Assert.Equal(expected.ToArgb(), Color.FromArgb(255, pixel).ToArgb());
        }
    }

    [Fact]
    public void TheMainWindow_ShowsItsNoticesAsToasts()
    {
        using var form = new MainForm(() => false);
        string path = Path.Combine(Path.GetTempPath(), $"toast-{Guid.NewGuid():N}.blok");
        try
        {
            Assert.Null(form.SaveFileAs(path));
            Assert.Contains(Path.GetFileName(path), form.Toasts.CurrentText, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
