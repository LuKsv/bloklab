// Biblioteka z atrybutami dla projektanta; potem przestrzenie nazw projektu.
using System.ComponentModel;
using BlokLab.WinForms.Controls;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw powiadomień.
namespace BlokLab.WinForms.Toasts;

/// <summary>
/// The place of the messages (UX-023): a small rounded card in the bottom right corner of a window that shows the message of a
/// <see cref="ToastQueue"/>, an optional action button and a close mark. It is invisible when there is nothing to show, never
/// takes the focus by itself, and tells screen readers the text (alert role). Errors are not toasts: they stay in a window.
/// </summary>
// Kontrolka powiadomienia (w rogu okna); dziedziczy po Control, realizuje IThemed.
public class ToastView : Control, IThemed
{
    // Krok zegara.
    private const int TickMs = 100;
    // Zegar.
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = TickMs };
    // Paleta.
    private ThemePalette _palette = Theme.Light;
    // Obszar akcji.
    private Rectangle _actionBounds;
    // Obszar zamknięcia.
    private Rectangle _closeBounds;

    /// <summary>A view with an empty queue.</summary>
    // Konstruktor bez parametrów (dla projektanta).
    public ToastView()
        : this(new ToastQueue())
    {
    }

    /// <summary>A view of <paramref name="queue"/>.</summary>
    // Konstruktor z kolejką.
    public ToastView(ToastQueue queue)
    {
        // Kolejka nie może być null.
        ArgumentNullException.ThrowIfNull(queue);
        // Kolejka.
        Queue = queue;
        // Bez migotania, rysowanie własne.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        // Nie dostaje fokusu.
        SetStyle(ControlStyles.Selectable, false);
        // Przezroczyste tło możliwe.
        SetStyle(ControlStyles.SupportsTransparentBackColor, true);
        // Przezroczyste tło.
        BackColor = Color.Transparent;
        // Bez tabulatora.
        TabStop = false;
        // Ukryta na starcie.
        Visible = false;
        // Rola: alert.
        AccessibleRole = AccessibleRole.Alert;
        // Nazwa dla czytników ekranu.
        AccessibleName = Ui.ToastsLabel;
        // Zmiana kolejki: stan.
        queue.Changed += (_, _) => UpdateState();
        // Zegar odlicza czas.
        _timer.Tick += (_, _) => Queue.Advance(TimeSpan.FromMilliseconds(TickMs));
    }

    /// <summary>The messages shown.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (kolejka).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ToastQueue Queue { get; }

    /// <summary>Shows a message (or queues it behind the one shown).</summary>
    // Pokazuje powiadomienie.
    public void Show(string text, string? actionText = null, Action? action = null, int durationMs = ToastQueue.DefaultDurationMs) =>
        Queue.Add(new Toast(text, actionText, action, durationMs));

    /// <summary>The text of the message shown now, or null.</summary>
    // Atrybut: projektant tego nie pokazuje (bieżący tekst).
    [Browsable(false)]
    public string? CurrentText => Queue.Current?.Text;

    /// <summary>Puts the view in the bottom right corner of <paramref name="host"/>, above <paramref name="bottomInset"/> pixels, and keeps it there.</summary>
    // Dołącza do okna w prawym dolnym rogu.
    public void Attach(Control host, Func<int> bottomInset)
    {
        // Okno nie może być null.
        ArgumentNullException.ThrowIfNull(host);
        // Odstęp nie może być null.
        ArgumentNullException.ThrowIfNull(bottomInset);
        // Dodajemy.
        host.Controls.Add(this);
        // Na wierzch.
        BringToFront();
        // Ustawia położenie.
        void Place()
        {
            // Rozmiar.
            Size = Preferred();
            // W rogu.
            Location = new Point(host.ClientSize.Width - Width - Px(16), host.ClientSize.Height - Height - bottomInset() - Px(16));
        }

        // Zmiana rozmiaru okna.
        host.Resize += (_, _) => Place();
        // Zmiana kolejki.
        Queue.Changed += (_, _) => Place();
        // Ustawiamy.
        Place();
    }

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Paleta.
        _palette = palette;
        // Odświeżamy.
        Invalidate();
    }

    // Piksele w skali ekranu.
    private int Px(int pixels) => AccentButton.Scale(pixels, DeviceDpi);

    // Preferowany rozmiar.
    private Size Preferred()
    {
        // Bieżące.
        Toast? toast = Queue.Current;
        // Brak…
        if (toast is null)
        {
            // …domyślny.
            return new Size(Px(160), Px(40));
        }

        // Czcionka.
        using var font = new Font(Theme.UiFontFamily, 9.5F);
        // Szerokość tekstu.
        int text = TextRenderer.MeasureText(toast.Text, font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width;
        // Szerokość akcji.
        int action = toast.ActionText is null ? 0 : TextRenderer.MeasureText(toast.ActionText, font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width + Px(24);
        // Rozmiar.
        return new Size(Math.Min(Px(360), text + action + Px(72)), Px(40));
    }

    // Aktualizuje stan.
    private void UpdateState()
    {
        // Bieżące.
        Toast? toast = Queue.Current;
        // Widoczna, gdy jest.
        Visible = toast is not null;
        // Nazwa dla czytników ekranu.
        AccessibleName = toast?.Text ?? Ui.ToastsLabel;
        // Brak…
        if (toast is null)
        {
            // …stop.
            _timer.Stop();
        }
        // Jest…
        else
        {
            // …start…
            _timer.Start();
            // …rozmiar…
            Size = Preferred();
            // …czytniki ekranu.
            AccessibilityNotifyClients(AccessibleEvents.NameChange, -1);
        }

        // Odświeżamy.
        Invalidate();
    }

    // Klik.
    protected override void OnMouseClick(MouseEventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseClick(e);
        // Akcja…
        if (_actionBounds.Contains(e.Location))
        {
            // …wykonujemy.
            Queue.Invoke();
        }
        // Inaczej…
        else
        {
            // …zamykamy.
            Queue.Dismiss();
        }
    }

    // Rysowanie.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Metoda bazowa.
        base.OnPaint(e);
        // Brak…
        if (Queue.Current is not { } toast)
        {
            // …koniec.
            return;
        }

        // Grafika.
        Graphics g = e.Graphics;
        // Kształt.
        Rectangle shape = Rectangle.Inflate(ClientRectangle, -2, -2);
        // Zaokrąglone tło.
        RoundedRectangle.Paint(g, shape, Px(8), _palette.IsDark ? _palette.Surface : _palette.Text, _palette.Border, 1);
        // Kolor tekstu.
        Color ink = _palette.IsDark ? _palette.Text : _palette.Bg;
        // Pogrubiona.
        using var bold = new Font(Theme.UiFontFamily, 9.5F, FontStyle.Bold);
        // Zwykła.
        using var font = new Font(Theme.UiFontFamily, 9.5F);
        // Margines.
        int pad = Px(12);
        // Prawa krawędź.
        int right = shape.Right - pad;
        // Obszar zamknięcia.
        _closeBounds = new Rectangle(right - Px(16), shape.Y, Px(16), shape.Height);
        // Krzyżyk.
        TextRenderer.DrawText(g, "×", font, _closeBounds, ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        // Prawa krawędź.
        right = _closeBounds.X;
        // Bez akcji.
        _actionBounds = Rectangle.Empty;
        // Jest akcja…
        if (toast.ActionText is not null)
        {
            // …szerokość…
            int width = TextRenderer.MeasureText(toast.ActionText, font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding).Width + pad;
            // …obszar…
            _actionBounds = new Rectangle(right - width, shape.Y, width, shape.Height);
            // …napis…
            TextRenderer.DrawText(g, toast.ActionText, bold, _actionBounds, ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            // …prawa krawędź.
            right = _actionBounds.X;
        }

        // Tekst.
        TextRenderer.DrawText(g, toast.Text, font, new Rectangle(shape.X + pad, shape.Y, right - shape.X - pad, shape.Height), ink, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
    }

    // Zwalnianie zasobów.
    protected override void Dispose(bool disposing)
    {
        // Zwalnianie jawne…
        if (disposing)
        {
            // …zegar.
            _timer.Dispose();
        }

        // Metoda bazowa.
        base.Dispose(disposing);
    }
}
