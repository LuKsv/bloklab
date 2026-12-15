using System.ComponentModel;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Theming;

namespace BlokLab.WinForms.Toasts;

/// <summary>
/// The place of the messages (UX-023): a small rounded card in the bottom right corner of a window that shows the message of a
/// <see cref="ToastQueue"/>, an optional action button and a close mark. It is invisible when there is nothing to show, never
/// takes the focus by itself, and tells screen readers the text (alert role). Errors are not toasts: they stay in a window.
/// </summary>
public class ToastView : Control, IThemed
{
    private const int TickMs = 100;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = TickMs };
    private ThemePalette _palette = Theme.Light;
    private Rectangle _actionBounds;
    private Rectangle _closeBounds;

    /// <summary>A view with an empty queue.</summary>
    public ToastView()
        : this(new ToastQueue())
    {
    }

    /// <summary>A view of <paramref name="queue"/>.</summary>
    public ToastView(ToastQueue queue)
    {
        ArgumentNullException.ThrowIfNull(queue);
        Queue = queue;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false);
        SetStyle(ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        TabStop = false;
        Visible = false;
        AccessibleRole = AccessibleRole.Alert;
        AccessibleName = Ui.ToastsLabel;
        queue.Changed += (_, _) => UpdateState();
        _timer.Tick += (_, _) => Queue.Advance(TimeSpan.FromMilliseconds(TickMs));
    }

    /// <summary>The messages shown.</summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ToastQueue Queue { get; }

    /// <summary>Shows a message (or queues it behind the one shown).</summary>
    public void Show(string text, string? actionText = null, Action? action = null, int durationMs = ToastQueue.DefaultDurationMs) =>
        Queue.Add(new Toast(text, actionText, action, durationMs));

    /// <summary>The text of the message shown now, or null.</summary>
    [Browsable(false)]
    public string? CurrentText => Queue.Current?.Text;

    /// <summary>Puts the view in the bottom right corner of <paramref name="host"/>, above <paramref name="bottomInset"/> pixels, and keeps it there.</summary>
    public void Attach(Control host, Func<int> bottomInset)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(bottomInset);
        host.Controls.Add(this);
        BringToFront();
        void Place()
        {
            Size = Preferred();
            Location = new Point(host.ClientSize.Width - Width - Px(16), host.ClientSize.Height - Height - bottomInset() - Px(16));
        }

        host.Resize += (_, _) => Place();
        Queue.Changed += (_, _) => Place();
        Place();
    }

    /// <inheritdoc/>
    public void ApplyTheme(ThemePalette palette)
    {
        _palette = palette;
        Invalidate();
    }

    private int Px(int pixels) => AccentButton.Scale(pixels, DeviceDpi);

    private Size Preferred()
    {
        Toast? toast = Queue.Current;
        if (toast is null)
        {
            return new Size(Px(160), Px(40));
        }

        using var font = new Font(Theme.UiFontFamily, 9.5F);
        int text = TextRenderer.MeasureText(toast.Text, font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width;
        int action = toast.ActionText is null ? 0 : TextRenderer.MeasureText(toast.ActionText, font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width + Px(24);
        return new Size(Math.Min(Px(360), text + action + Px(72)), Px(40));
    }

    private void UpdateState()
    {
        Toast? toast = Queue.Current;
        Visible = toast is not null;
        AccessibleName = toast?.Text ?? Ui.ToastsLabel;
        if (toast is null)
        {
            _timer.Stop();
        }
        else
        {
            _timer.Start();
            Size = Preferred();
            AccessibilityNotifyClients(AccessibleEvents.NameChange, -1);
        }

        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (_actionBounds.Contains(e.Location))
        {
            Queue.Invoke();
        }
        else
        {
            Queue.Dismiss();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Queue.Current is not { } toast)
        {
            return;
        }

        Graphics g = e.Graphics;
        Rectangle shape = Rectangle.Inflate(ClientRectangle, -2, -2);
        RoundedRectangle.Paint(g, shape, Px(8), _palette.IsDark ? _palette.Surface : _palette.Text, _palette.Border, 1);
        Color ink = _palette.IsDark ? _palette.Text : _palette.Bg;
        using var bold = new Font(Theme.UiFontFamily, 9.5F, FontStyle.Bold);
        using var font = new Font(Theme.UiFontFamily, 9.5F);
        int pad = Px(12);
        int right = shape.Right - pad;
        _closeBounds = new Rectangle(right - Px(16), shape.Y, Px(16), shape.Height);
        TextRenderer.DrawText(g, "×", font, _closeBounds, ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        right = _closeBounds.X;
        _actionBounds = Rectangle.Empty;
        if (toast.ActionText is not null)
        {
            int width = TextRenderer.MeasureText(toast.ActionText, font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width + pad;
            _actionBounds = new Rectangle(right - width, shape.Y, width, shape.Height);
            TextRenderer.DrawText(g, toast.ActionText, bold, _actionBounds, ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            right = _actionBounds.X;
        }

        TextRenderer.DrawText(g, toast.Text, font, new Rectangle(shape.X + pad, shape.Y, right - shape.X - pad, shape.Height), ink, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
        }

        base.Dispose(disposing);
    }
}
