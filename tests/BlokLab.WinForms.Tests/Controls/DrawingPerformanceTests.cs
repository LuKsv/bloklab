using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using BlokLab.WinForms.Accounts;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Start;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Tests.Controls;

/// <summary>Drawing speed, double buffering and no leaked handles in the new windows (UX-046).</summary>
public class DrawingPerformanceTests
{
    [DllImport("user32.dll")]
    private static extern uint GetGuiResources(IntPtr process, uint flags);

    private static bool Buffered(Control control)
    {
        MethodInfo getStyle = typeof(Control).GetMethod("GetStyle", BindingFlags.Instance | BindingFlags.NonPublic)!;
        return (bool)getStyle.Invoke(control, [ControlStyles.OptimizedDoubleBuffer])!
            || (bool)typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(control)!;
    }

    [Fact]
    public void TheCardsAndTheStartWindows_AreDoubleBuffered()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        Control[] controls =
        [
            new SectionCard(), new CardPanel(), new EmptyStatePanel(), new AccentButton(), new BlokLab.WinForms.Toasts.ToastView(),
            new SplashForm(Theme.Light, () => false), new StartForm(Theme.Light), new LoginForm(new AccountStore(path), Theme.Light),
        ];
        foreach (Control control in controls)
        {
            using (control)
            {
                Assert.True(Buffered(control), $"{control.GetType().Name} is not double buffered");
            }
        }
    }

    [Fact]
    public void ACard_IsDrawnInUnderFiveMilliseconds()
    {
        using var form = new Form { ShowInTaskbar = false, Location = new Point(-32000, -32000), ClientSize = new Size(400, 400) };
        var card = new SectionCard { Section = SectionRegistry.Default(static () => new Form()).All[0], Number = 1, Location = new Point(20, 20) };
        form.Controls.Add(card);
        form.Show();
        using var bitmap = new Bitmap(card.Width, card.Height);
        using Graphics g = Graphics.FromImage(bitmap);
        var area = new Rectangle(Point.Empty, card.Size);
        MethodInfo onPaint = typeof(Control).GetMethod("OnPaint", BindingFlags.Instance | BindingFlags.NonPublic)!;
        void Paint() => onPaint.Invoke(card, [new PaintEventArgs(g, area)]);
        Paint(); // the first drawing loads fonts and makes the shadow

        var watch = Stopwatch.StartNew();
        const int Rounds = 50;
        for (int i = 0; i < Rounds; i++)
        {
            Paint();
        }

        double each = watch.Elapsed.TotalMilliseconds / Rounds;
        Assert.True(each < 5, $"a card takes {each:0.0} ms to draw");
    }

    [Fact]
    public void OpeningAndClosingTheWindows_LeavesNoGdiObjectsBehind()
    {
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        void Cycle()
        {
            using var splash = new SplashForm(Theme.Light, () => false);
            splash.Show();
            using var start = new StartForm(Theme.Dark);
            start.Show();
            using var login = new LoginForm(new AccountStore(path), Theme.Light);
            login.Show();
            Application.DoEvents();
        }

        Cycle(); // warm up: shared fonts and caches
        GC.Collect();
        GC.WaitForPendingFinalizers();
        uint before = GetGuiResources(Process.GetCurrentProcess().Handle, 0);
        for (int i = 0; i < 15; i++)
        {
            Cycle();
        }

        GC.Collect();
        GC.WaitForPendingFinalizers();
        uint after = GetGuiResources(Process.GetCurrentProcess().Handle, 0);
        Assert.True(after - before <= 30, $"GDI objects grew from {before} to {after} after 15 rounds");
    }
}
