// Biblioteki: atrybuty projektanta, rysowanie tekstu; potem przestrzenie nazw projektu.
using System.ComponentModel;
using System.Drawing.Text;
using BlokLab.Editing;
using BlokLab.WinForms.Icons;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw własnych kontrolek.
namespace BlokLab.WinForms.Controls;

/// <summary>
/// One tool of the palette, like on the website: the icon, the name and the shortcut letter in a key cap; flat, with
/// the accent outline when the tool is chosen and a visible focus outline.
/// </summary>
// Przycisk narzędzia palety (ikona, nazwa, skrót); dziedziczy po Control i realizuje IThemed.
public sealed class PaletteTool : Control, IThemed
{
    // Ikona.
    private readonly SvgIcon _icon;
    // Bieżąca paleta.
    private ThemePalette _palette = Theme.Light;
    // Czy wybrany.
    private bool _checked;
    // Czy mysz nad nim.
    private bool _hover;
    // Punkt wciśnięcia (do przeciągania).
    private Point? _pressedAt;

    /// <summary>A palette button for <paramref name="tool"/>.</summary>
    // Konstruktor.
    public PaletteTool(EditorTool tool, string iconName, string label, string shortcut, string hint)
    {
        // Narzędzie.
        Tool = tool;
        // Ikona z zasobów.
        _icon = SvgIcon.Load(iconName);
        // Nazwa.
        Label = label;
        // Skrót.
        Shortcut = shortcut;
        // Podpowiedź.
        Hint = hint;
        // Tekst.
        Text = label;
        // Nazwa dla czytników ekranu.
        AccessibleName = label;
        // Opis.
        AccessibleDescription = hint;
        // Rola: przycisk.
        AccessibleRole = AccessibleRole.PushButton;
        // Fokus klawiszem Tab.
        TabStop = true;
        // Rysowanie własne z podwójnym buforem.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        // Kursor: dłoń.
        Cursor = Cursors.Hand;
    }

    /// <summary>The editor tool this button chooses.</summary>
    // Narzędzie.
    public EditorTool Tool { get; }

    /// <summary>The name shown under the icon.</summary>
    // Nazwa.
    public string Label { get; }

    /// <summary>The shortcut letter.</summary>
    // Skrót.
    public string Shortcut { get; }

    /// <summary>The tooltip (what the tool does and its shortcut).</summary>
    // Podpowiedź.
    public string Hint { get; }

    /// <summary>The name of the icon file.</summary>
    // Nazwa ikony.
    public string IconName => _icon.Name;

    /// <summary>Whether this tool is the chosen one.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Checked
    {
        // Odczyt.
        get => _checked;
        // Zapis…
        set
        {
            // …zmiana…
            if (_checked != value)
            {
                // …zapamiętujemy…
                _checked = value;
                // …powiadamiamy czytniki ekranu…
                AccessibilityNotifyClients(AccessibleEvents.StateChange, -1);
                // …odświeżamy.
                Invalidate();
            }
        }
    }

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Paleta nie może być null.
        _palette = palette ?? throw new ArgumentNullException(nameof(palette));
        // Tło.
        BackColor = palette.Surface;
        // Tekst.
        ForeColor = palette.Text;
        // Odświeżamy.
        Invalidate();
    }

    // Preferowany rozmiar.
    public override Size GetPreferredSize(Size proposedSize)
    {
        // Rozmiar nazwy.
        Size text = TextRenderer.MeasureText(Label, Font);
        // Ikona i nazwa.
        return new Size(Math.Max(LogicalToDeviceUnits(72), text.Width + LogicalToDeviceUnits(16)), LogicalToDeviceUnits(30) + text.Height + LogicalToDeviceUnits(10));
    }

    /// <summary>Raised when the user starts dragging the tool out of the palette (before the drag begins).</summary>
    // Zdarzenie: zaczyna się przeciąganie.
    public event EventHandler? DragStarting;

    /// <summary>The data a drag of this tool carries (the canvas accepts it, see <see cref="Canvas.DiagramCanvas.ToolDataFormat"/>).</summary>
    // Dane przeciągania (nazwa narzędzia).
    public DataObject DragData()
    {
        // Nowe dane.
        var data = new DataObject();
        // Narzędzie jako tekst.
        data.SetData(Canvas.DiagramCanvas.ToolDataFormat, Tool.ToString());
        // Dane.
        return data;
    }

    // Wciśnięcie myszy.
    protected override void OnMouseDown(MouseEventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseDown(e);
        // Lewy przycisk…
        if (e.Button == MouseButtons.Left)
        {
            // …zapamiętujemy punkt.
            _pressedAt = e.Location;
        }
    }

    // Ruch myszy.
    protected override void OnMouseMove(MouseEventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseMove(e);
        // Wciśnięty lewy…
        if (_pressedAt is Point start && e.Button == MouseButtons.Left)
        {
            // …próg przeciągania…
            Size drag = SystemInformation.DragSize;
            // …przekroczony…
            if (Math.Abs(e.X - start.X) > drag.Width / 2 || Math.Abs(e.Y - start.Y) > drag.Height / 2)
            {
                // …zapominamy punkt…
                _pressedAt = null;
                // …zdarzenie…
                DragStarting?.Invoke(this, EventArgs.Empty);
                // …przeciągamy.
                DoDragDrop(DragData(), DragDropEffects.Copy);
            }
        }
    }

    // Zwolnienie myszy.
    protected override void OnMouseUp(MouseEventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseUp(e);
        // Zapominamy punkt.
        _pressedAt = null;
    }

    /// <summary>Clicks the button from code (as a mouse click or Space/Enter would).</summary>
    // Klik z kodu.
    public void PerformClick() => OnClick(EventArgs.Empty);

    // Klawisz.
    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Metoda bazowa.
        base.OnKeyDown(e);
        // Spacja albo Enter…
        if (e.KeyCode is Keys.Space or Keys.Enter)
        {
            // …klik…
            PerformClick();
            // …obsłużono.
            e.Handled = true;
        }
    }

    // Mysz weszła.
    protected override void OnMouseEnter(EventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseEnter(e);
        // Najechany.
        _hover = true;
        // Odświeżamy.
        Invalidate();
    }

    // Mysz wyszła.
    protected override void OnMouseLeave(EventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseLeave(e);
        // Nie najechany.
        _hover = false;
        // Odświeżamy.
        Invalidate();
    }

    // Fokus.
    protected override void OnGotFocus(EventArgs e)
    {
        // Metoda bazowa.
        base.OnGotFocus(e);
        // Odświeżamy.
        Invalidate();
    }

    // Utrata fokusu.
    protected override void OnLostFocus(EventArgs e)
    {
        // Metoda bazowa.
        base.OnLostFocus(e);
        // Odświeżamy.
        Invalidate();
    }

    // Rysowanie.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Grafika.
        Graphics g = e.Graphics;
        // Wygładzony tekst.
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        // Tło.
        g.Clear(_palette.Surface);
        // Karta.
        Rectangle card = new(1, 1, Width - 3, Height - 3);
        // Wypełnienie: inne przy wyborze albo najechaniu.
        Color fill = _checked || _hover ? _palette.Bg : _palette.Surface;
        // Ramka: fokus, wybór albo zwykła.
        Color border = Focused ? _palette.Focus : _checked ? _palette.Accent : _palette.Border;
        // Karta z ramką.
        RoundedRectangle.Paint(g, card, LogicalToDeviceUnits(Theme.Radius), fill, border, Focused || _checked ? LogicalToDeviceUnits(2) : 1);

        // Rozmiar ikony.
        int iconSize = LogicalToDeviceUnits(22);
        // Ikona (w akcencie, gdy wybrany).
        _icon.Draw(g, new RectangleF((Width - iconSize) / 2F, LogicalToDeviceUnits(6), iconSize, iconSize), _checked ? _palette.Accent : _palette.Text);

        // Obszar nazwy.
        Rectangle labelArea = new(0, LogicalToDeviceUnits(30), Width, Height - LogicalToDeviceUnits(34));
        // Nazwa.
        TextRenderer.DrawText(g, Label, Font, labelArea, _palette.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.EndEllipsis);

        // The shortcut letter in a small key cap in the top-right corner.
        using var small = new Font(Font.FontFamily, Font.Size * 0.8F);
        // Rozmiar skrótu.
        Size key = TextRenderer.MeasureText(Shortcut, small);
        // Klawisz w rogu.
        Rectangle cap = new(Width - key.Width - LogicalToDeviceUnits(6), LogicalToDeviceUnits(4), key.Width + LogicalToDeviceUnits(2), key.Height);
        // Tło klawisza.
        RoundedRectangle.Paint(g, cap, LogicalToDeviceUnits(3), _palette.Bg, _palette.Border, 1);
        // Litera skrótu.
        TextRenderer.DrawText(g, Shortcut, small, cap, _palette.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    // Własny obiekt dostępności.
    protected override AccessibleObject CreateAccessibilityInstance() => new PaletteToolAccessibleObject(this);

    // The chosen tool reads as pressed to screen readers (aria-pressed on the website).
    private sealed class PaletteToolAccessibleObject(PaletteTool owner) : ControlAccessibleObject(owner)
    {
        // Stan: wciśnięty, gdy wybrany.
        public override AccessibleStates State => base.State | (owner.Checked ? AccessibleStates.Pressed : AccessibleStates.None);

        // Domyślna akcja: nazwa.
        public override string DefaultAction => owner.Label;

        // Wykonanie: klik.
        public override void DoDefaultAction() => owner.PerformClick();
    }
}
