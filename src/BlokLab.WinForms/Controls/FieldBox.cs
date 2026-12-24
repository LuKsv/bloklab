// Biblioteka z atrybutami dla projektanta; potem motywy.
using System.ComponentModel;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw własnych kontrolek.
namespace BlokLab.WinForms.Controls;

/// <summary>
/// A text field as on the website: rounded, with padding, a focus ring, a red border when the content is wrong
/// (<c>aria-invalid</c>) and a wavy mark under the character an error refers to.
/// </summary>
// Pole tekstowe z zaokrągloną ramką i falką pod błędem; dziedziczy po Control i realizuje IThemed.
public sealed class FieldBox : Control, IThemed
{
    // Bieżąca paleta.
    private ThemePalette _palette = Theme.Light;
    // Czy tekst jest błędny.
    private bool _invalid;
    // Miejsce błędu.
    private int? _markPosition;

    /// <summary>An empty field.</summary>
    // Konstruktor.
    public FieldBox()
    {
        // Rysowanie własne z podwójnym buforem.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        SetStyle(ControlStyles.Selectable, false); // Tab goes straight to the text box inside
        // Pole tekstowe w środku (bez ramki).
        Input = new TextBox { BorderStyle = BorderStyle.None };
        // Fokus odświeża ramkę.
        Input.GotFocus += (_, _) => Invalidate();
        // Utrata fokusu też.
        Input.LostFocus += (_, _) => Invalidate();
        // Zmiana tekstu też.
        Input.TextChanged += (_, _) => Invalidate();
        // Dodajemy pole.
        Controls.Add(Input);
    }

    /// <summary>The text box inside.</summary>
    // Pole tekstowe w środku.
    public TextBox Input { get; }

    /// <summary>Whether the content is wrong (red border).</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Invalid
    {
        // Odczyt.
        get => _invalid;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _invalid = value;
            // …odświeżamy.
            Invalidate();
        }
    }

    /// <summary>The character to mark with a wavy line (may equal the text length: the place after the end), or null.</summary>
    // Atrybut: projektant tego nie zapisuje.
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int? MarkPosition
    {
        // Odczyt.
        get => _markPosition;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _markPosition = value;
            // …odświeżamy.
            Invalidate();
        }
    }

    // Margines poziomy.
    private int PaddingX => LogicalToDeviceUnits(Theme.Space(3));

    // Margines pionowy.
    private int PaddingY => LogicalToDeviceUnits(Theme.Space(2)) + 2;

    /// <summary>The height that fits the text box and the padding.</summary>
    // Preferowana wysokość.
    public int PreferredHeight => Input.PreferredHeight + (2 * PaddingY);

    /// <inheritdoc/>
    // Stosuje motyw.
    public void ApplyTheme(ThemePalette palette)
    {
        // Zapamiętujemy paletę.
        _palette = palette;
        // Tło.
        BackColor = palette.Bg;
        // Tło pola.
        Input.BackColor = palette.Surface;
        // Tekst pola.
        Input.ForeColor = palette.Text;
        // Odświeżamy.
        Invalidate();
    }

    // Układ.
    protected override void OnLayout(LayoutEventArgs levent)
    {
        // Metoda bazowa.
        base.OnLayout(levent);
        // Pole wewnątrz marginesów.
        Input.SetBounds(PaddingX, PaddingY, Math.Max(0, Width - (2 * PaddingX)), Input.PreferredHeight);
    }

    // Fokus…
    protected override void OnGotFocus(EventArgs e)
    {
        // …metoda bazowa…
        base.OnGotFocus(e);
        // …przechodzi do pola.
        Input.Focus();
    }

    // Klik myszy…
    protected override void OnMouseDown(MouseEventArgs e)
    {
        // …metoda bazowa…
        base.OnMouseDown(e);
        // …fokus w polu.
        Input.Focus();
    }

    // Rysowanie.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Metoda bazowa.
        base.OnPaint(e);
        // Grafika.
        Graphics g = e.Graphics;
        // Ramka: czerwona przy błędzie, akcent przy fokusie, zwykła poza tym.
        (Color border, float width) = _invalid ? (_palette.HlReplaced, 2F)
            : Input.Focused ? (_palette.Focus, 2F)
            : (_palette.Border, 1F);
        // Zaokrąglona ramka.
        RoundedRectangle.Paint(g, ClientRectangle, LogicalToDeviceUnits(Theme.Radius), _palette.Surface, border, LogicalToDeviceUnits(1) * width);

        // Jest miejsce błędu…
        if (_markPosition is int position && Input.IsHandleCreated)
        {
            // …położenie znaku…
            (float left, float right) = CharacterSpan(position);
            // …pod polem…
            float y = Input.Bottom + 1;
            // …falka.
            RoundedRectangle.Wave(g, _palette.HlReplaced, Input.Left + left, Input.Left + right, y, LogicalToDeviceUnits(2), LogicalToDeviceUnits(1) * 1.5F);
        }
    }

    // The horizontal span of the character at position (after the end: a space-wide place), relative to the text box.
    private (float Left, float Right) CharacterSpan(int position)
    {
        // Tekst.
        string text = Input.Text;
        // Szerokość spacji.
        float space = TextRenderer.MeasureText("m", Input.Font, Size.Empty, TextFormatFlags.NoPadding).Width;
        // Pusty tekst…
        if (text.Length == 0)
        {
            // …miejsce na początku.
            return (0, space);
        }

        // Znak w tekście…
        if (position < text.Length)
        {
            // …lewa krawędź…
            float left = Input.GetPositionFromCharIndex(position).X;
            // …prawa: następny znak albo szerokość znaku…
            float right = position + 1 < text.Length
                ? Input.GetPositionFromCharIndex(position + 1).X
                : left + TextRenderer.MeasureText(text[position].ToString(), Input.Font, Size.Empty, TextFormatFlags.NoPadding).Width;
            // …przynajmniej 2 piksele.
            return (left, Math.Max(right, left + 2));
        }

        // Za końcem: ostatni znak.
        float last = Input.GetPositionFromCharIndex(text.Length - 1).X;
        // Koniec tekstu.
        float end = last + TextRenderer.MeasureText(text[^1].ToString(), Input.Font, Size.Empty, TextFormatFlags.NoPadding).Width;
        // Miejsce za końcem.
        return (end + 1, end + 1 + space);
    }
}
