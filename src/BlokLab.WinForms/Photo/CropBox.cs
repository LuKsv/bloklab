// Biblioteki: atrybuty projektanta, jakość rysowania.
using System.ComponentModel;
using System.Drawing.Drawing2D;

// Przestrzeń nazw okna zdjęcia.
namespace BlokLab.WinForms.Photo;

/// <summary>
/// A picture shown to fit the control with a rectangle that can be drawn with the mouse, moved and resized by its handles.
/// The rectangle is kept in pixels of the picture; without one the whole picture counts.
/// </summary>
// Kontrolka przycinania zdjęcia (prostokąt z uchwytami); dziedziczy po Control, rysowana w OnPaint.
public sealed class CropBox : Control
{
    // Stałe: rozmiar uchwytu i najmniejszy bok.
    private const int HandleSize = 9;
    private const int MinSide = 16;

    // Zdjęcie.
    private Bitmap? _image;
    // Zaznaczenie (w pikselach zdjęcia).
    private Rectangle? _selection;
    // Rodzaj przeciągania.
    private Drag _drag = Drag.None;
    // Początek przeciągania.
    private Point _dragStart;
    // Zaznaczenie na początku przeciągania.
    private Rectangle _dragOrigin;

    // Wyliczenie: co przeciągamy (nowe, całość, krawędź, róg).
    private enum Drag { None, Create, Move, Left, Right, Top, Bottom, TopLeft, TopRight, BottomLeft, BottomRight }

    /// <summary>A box that paints on its own and takes the mouse.</summary>
    // Konstruktor.
    public CropBox()
    {
        // Bez migotania, odświeżanie przy zmianie rozmiaru.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        // Podwójny klik czyści zaznaczenie.
        DoubleClick += (_, _) => ClearSelection();
    }

    /// <summary>The hint drawn in a dashed frame while there is no picture.</summary>
    // Atrybuty projektanta: tłumaczony, domyślnie pusty (napis pustej kontrolki).
    [Localizable(true)]
    [DefaultValue("")]
    public string EmptyText
    {
        // Odczyt.
        get => _emptyText;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _emptyText = value ?? string.Empty;
            // …odświeżamy.
            Invalidate();
        }
    }

    // Pole napisu.
    private string _emptyText = string.Empty;

    /// <summary>Raised when the rectangle changes.</summary>
    // Zdarzenie: zmiana zaznaczenia.
    public event EventHandler? SelectionChanged;

    /// <summary>The picture; the owner disposes it.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (zdjęcie).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Bitmap? Image
    {
        // Odczyt.
        get => _image;
        // Zapis…
        set
        {
            // …zapamiętujemy…
            _image = value;
            // …bez zaznaczenia…
            ClearSelection();
            // …odświeżamy.
            Invalidate();
        }
    }

    /// <summary>The chosen rectangle in picture pixels, or null when the whole picture is meant.</summary>
    // Atrybuty: projektant nie pokazuje i nie zapisuje (zaznaczenie).
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Rectangle? Selection
    {
        // Odczyt.
        get => _selection;
        // Zapis…
        set
        {
            // …w granicach zdjęcia…
            _selection = value is { } rect && _image is not null ? Clamp(rect) : null;
            // …odświeżamy…
            Invalidate();
            // …zdarzenie.
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Removes the rectangle.</summary>
    // Czyści zaznaczenie.
    public void ClearSelection() => Selection = null;

    /// <summary>The place of the picture inside the control (the picture fitted, centred).</summary>
    // Obszar zdjęcia w kontrolce.
    public RectangleF ImageBounds
    {
        // Odczyt…
        get
        {
            // …brak zdjęcia…
            if (_image is null)
            {
                // …pusty.
                return RectangleF.Empty;
            }

            // Skala dopasowania.
            float scale = Math.Min((float)ClientSize.Width / _image.Width, (float)ClientSize.Height / _image.Height);
            // Szerokość.
            float width = _image.Width * scale;
            // Wysokość.
            float height = _image.Height * scale;
            // Na środku.
            return new RectangleF((ClientSize.Width - width) / 2, (ClientSize.Height - height) / 2, width, height);
        }
    }

    /// <summary>Picture pixels of a point of the control (not clamped).</summary>
    // Punkt kontrolki → punkt zdjęcia.
    public PointF ToImage(Point point)
    {
        // Obszar.
        RectangleF bounds = ImageBounds;
        // Skala.
        float scale = bounds.Width / (_image?.Width ?? 1);
        // Punkt.
        return scale <= 0 ? PointF.Empty : new PointF((point.X - bounds.X) / scale, (point.Y - bounds.Y) / scale);
    }

    /// <summary>The rectangle in control coordinates.</summary>
    // Prostokąt zdjęcia → prostokąt kontrolki.
    public RectangleF ToControl(Rectangle rect)
    {
        // Obszar.
        RectangleF bounds = ImageBounds;
        // Skala.
        float scale = bounds.Width / (_image?.Width ?? 1);
        // Prostokąt.
        return new RectangleF(bounds.X + (rect.X * scale), bounds.Y + (rect.Y * scale), rect.Width * scale, rect.Height * scale);
    }

    /// <summary>Keeps a rectangle inside the picture and at least a few pixels wide.</summary>
    // Prostokąt w granicach zdjęcia i nie mniejszy niż najmniejszy bok.
    public Rectangle Clamp(Rectangle rect)
    {
        // Szerokość zdjęcia.
        int width = _image?.Width ?? 0;
        // Wysokość zdjęcia.
        int height = _image?.Height ?? 0;
        // Lewa.
        int left = Math.Clamp(rect.Left, 0, Math.Max(0, width - MinSide));
        // Góra.
        int top = Math.Clamp(rect.Top, 0, Math.Max(0, height - MinSide));
        // Prawa.
        int right = Math.Clamp(rect.Right, left + Math.Min(MinSide, width), width);
        // Dół.
        int bottom = Math.Clamp(rect.Bottom, top + Math.Min(MinSide, height), height);
        // Prostokąt.
        return Rectangle.FromLTRB(left, top, right, bottom);
    }

    // Wciśnięcie myszy.
    protected override void OnMouseDown(MouseEventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseDown(e);
        // Brak zdjęcia albo nie lewy…
        if (_image is null || e.Button != MouseButtons.Left)
        {
            // …koniec.
            return;
        }

        // Co trafiono.
        _drag = _selection is { } rect ? HitTest(e.Location, rect) : Drag.None;
        // Nic…
        if (_drag == Drag.None)
        {
            // …nowe zaznaczenie.
            _drag = Drag.Create;
        }

        // Początek.
        _dragStart = Point.Round(ToImage(e.Location));
        // Zaznaczenie na początku.
        _dragOrigin = _selection ?? new Rectangle(_dragStart, Size.Empty);
        // Przechwytujemy mysz.
        Capture = true;
    }

    // Ruch myszy.
    protected override void OnMouseMove(MouseEventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseMove(e);
        // Brak zdjęcia…
        if (_image is null)
        {
            // …koniec.
            return;
        }

        // Bez przeciągania…
        if (_drag == Drag.None)
        {
            // …kursor według miejsca…
            Cursor = _selection is { } rect ? CursorFor(HitTest(e.Location, rect)) : Cursors.Cross;
            // …koniec.
            return;
        }

        // Punkt zdjęcia.
        Point now = Point.Round(ToImage(e.Location));
        // W granicach.
        now = new Point(Math.Clamp(now.X, 0, _image.Width), Math.Clamp(now.Y, 0, _image.Height));
        // Początkowe zaznaczenie.
        Rectangle o = _dragOrigin;
        // Przesunięcie x.
        int dx = now.X - _dragStart.X;
        // Przesunięcie y.
        int dy = now.Y - _dragStart.Y;
        // Nowe zaznaczenie według rodzaju.
        Rectangle result = _drag switch
        {
            // Nowe: od początku do kursora.
            Drag.Create => Rectangle.FromLTRB(Math.Min(_dragStart.X, now.X), Math.Min(_dragStart.Y, now.Y), Math.Max(_dragStart.X, now.X), Math.Max(_dragStart.Y, now.Y)),
            // Całość: przesunięta w granicach.
            Drag.Move => new Rectangle(Math.Clamp(o.X + dx, 0, _image.Width - o.Width), Math.Clamp(o.Y + dy, 0, _image.Height - o.Height), o.Width, o.Height),
            // Lewa krawędź.
            Drag.Left => Rectangle.FromLTRB(Math.Min(now.X, o.Right - MinSide), o.Top, o.Right, o.Bottom),
            // Prawa krawędź.
            Drag.Right => Rectangle.FromLTRB(o.Left, o.Top, Math.Max(now.X, o.Left + MinSide), o.Bottom),
            // Górna krawędź.
            Drag.Top => Rectangle.FromLTRB(o.Left, Math.Min(now.Y, o.Bottom - MinSide), o.Right, o.Bottom),
            // Dolna krawędź.
            Drag.Bottom => Rectangle.FromLTRB(o.Left, o.Top, o.Right, Math.Max(now.Y, o.Top + MinSide)),
            // Lewy górny róg.
            Drag.TopLeft => Rectangle.FromLTRB(Math.Min(now.X, o.Right - MinSide), Math.Min(now.Y, o.Bottom - MinSide), o.Right, o.Bottom),
            // Prawy górny róg.
            Drag.TopRight => Rectangle.FromLTRB(o.Left, Math.Min(now.Y, o.Bottom - MinSide), Math.Max(now.X, o.Left + MinSide), o.Bottom),
            // Lewy dolny róg.
            Drag.BottomLeft => Rectangle.FromLTRB(Math.Min(now.X, o.Right - MinSide), o.Top, o.Right, Math.Max(now.Y, o.Top + MinSide)),
            // Prawy dolny róg.
            _ => Rectangle.FromLTRB(o.Left, o.Top, Math.Max(now.X, o.Left + MinSide), Math.Max(now.Y, o.Top + MinSide)),
        };
        // Niepuste i (dla nowego) nie za małe…
        if (result.Width >= 1 && result.Height >= 1 && (_drag != Drag.Create || (result.Width >= MinSide && result.Height >= MinSide)))
        {
            // …ustawiamy.
            Selection = result;
        }
    }

    // Puszczenie myszy.
    protected override void OnMouseUp(MouseEventArgs e)
    {
        // Metoda bazowa.
        base.OnMouseUp(e);
        // Za małe nowe…
        if (_drag == Drag.Create && _selection is { } rect && (rect.Width < MinSide || rect.Height < MinSide))
        {
            // …czyścimy.
            ClearSelection();
        }

        // Koniec przeciągania.
        _drag = Drag.None;
        // Puszczamy mysz.
        Capture = false;
    }

    // Co jest pod punktem.
    private Drag HitTest(Point point, Rectangle selection)
    {
        // Zaznaczenie w kontrolce.
        RectangleF r = ToControl(selection);
        // Blisko lewej.
        bool nearLeft = Math.Abs(point.X - r.Left) <= HandleSize;
        // Blisko prawej.
        bool nearRight = Math.Abs(point.X - r.Right) <= HandleSize;
        // Blisko góry.
        bool nearTop = Math.Abs(point.Y - r.Top) <= HandleSize;
        // Blisko dołu.
        bool nearBottom = Math.Abs(point.Y - r.Bottom) <= HandleSize;
        // W poziomie.
        bool insideX = point.X >= r.Left - HandleSize && point.X <= r.Right + HandleSize;
        // W pionie.
        bool insideY = point.Y >= r.Top - HandleSize && point.Y <= r.Bottom + HandleSize;
        // Lewy górny.
        if (nearLeft && nearTop) { return Drag.TopLeft; }
        // Prawy górny.
        if (nearRight && nearTop) { return Drag.TopRight; }
        // Lewy dolny.
        if (nearLeft && nearBottom) { return Drag.BottomLeft; }
        // Prawy dolny.
        if (nearRight && nearBottom) { return Drag.BottomRight; }
        // Lewa.
        if (nearLeft && insideY) { return Drag.Left; }
        // Prawa.
        if (nearRight && insideY) { return Drag.Right; }
        // Góra.
        if (nearTop && insideX) { return Drag.Top; }
        // Dół.
        if (nearBottom && insideX) { return Drag.Bottom; }
        // Wnętrze: przesuwanie.
        return r.Contains(point) ? Drag.Move : Drag.None;
    }

    // Kursor dla rodzaju.
    private static Cursor CursorFor(Drag drag) => drag switch
    {
        // Całość.
        Drag.Move => Cursors.SizeAll,
        // Poziomo.
        Drag.Left or Drag.Right => Cursors.SizeWE,
        // Pionowo.
        Drag.Top or Drag.Bottom => Cursors.SizeNS,
        // Ukośnie \.
        Drag.TopLeft or Drag.BottomRight => Cursors.SizeNWSE,
        // Ukośnie /.
        Drag.TopRight or Drag.BottomLeft => Cursors.SizeNESW,
        // Krzyżyk.
        _ => Cursors.Cross,
    };

    // Rysuje pustą kontrolkę.
    private void PaintEmpty(Graphics g)
    {
        // Brak napisu…
        if (_emptyText.Length == 0)
        {
            // …koniec.
            return;
        }

        // Wcięcie.
        int inset = LogicalToDeviceUnits(12);
        // Ramka.
        Rectangle frame = Rectangle.Inflate(ClientRectangle, -inset, -inset);
        // Za mała…
        if (frame.Width <= 0 || frame.Height <= 0)
        {
            // …koniec.
            return;
        }

        // Kreskowane pióro.
        using var pen = new Pen(Color.FromArgb(140, ForeColor), LogicalToDeviceUnits(2)) { DashStyle = DashStyle.Dash };
        // Ramka.
        g.DrawRectangle(pen, frame);
        // Napis na środku.
        TextRenderer.DrawText(g, _emptyText, Font, frame, ForeColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
    }

    // Rysowanie kontrolki.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Argument nie może być null.
        ArgumentNullException.ThrowIfNull(e);
        // Grafika.
        Graphics g = e.Graphics;
        // Tło.
        g.Clear(BackColor);
        // Brak zdjęcia…
        if (_image is null)
        {
            // …pusta…
            PaintEmpty(g);
            // …koniec.
            return;
        }

        // Wysoka jakość.
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        // Obszar.
        RectangleF bounds = ImageBounds;
        // Zdjęcie.
        g.DrawImage(_image, bounds);
        // Brak zaznaczenia…
        if (_selection is not { } selection)
        {
            // …koniec.
            return;
        }

        // Zaznaczenie.
        RectangleF r = ToControl(selection);
        // Cień.
        using var shade = new SolidBrush(Color.FromArgb(110, 0, 0, 0));
        // Nad.
        g.FillRectangle(shade, bounds.Left, bounds.Top, bounds.Width, r.Top - bounds.Top);
        // Pod.
        g.FillRectangle(shade, bounds.Left, r.Bottom, bounds.Width, bounds.Bottom - r.Bottom);
        // Z lewej.
        g.FillRectangle(shade, bounds.Left, r.Top, r.Left - bounds.Left, r.Height);
        // Z prawej.
        g.FillRectangle(shade, r.Right, r.Top, bounds.Right - r.Right, r.Height);
        // Siatka.
        using var grid = new Pen(Color.FromArgb(150, 255, 255, 255));
        // Dwie linie…
        for (int i = 1; i < 3; i++)
        {
            // …pionowa…
            g.DrawLine(grid, r.Left + (r.Width * i / 3), r.Top, r.Left + (r.Width * i / 3), r.Bottom);
            // …pozioma.
            g.DrawLine(grid, r.Left, r.Top + (r.Height * i / 3), r.Right, r.Top + (r.Height * i / 3));
        }

        // Ramka.
        using var frame = new Pen(Color.FromArgb(255, 33, 150, 243), 2);
        // Rysujemy.
        g.DrawRectangle(frame, r.X, r.Y, r.Width, r.Height);
        // Wypełnienie uchwytów.
        using var fill = new SolidBrush(Color.White);
        // Dla każdego uchwytu…
        foreach (PointF p in new[] { new PointF(r.Left, r.Top), new PointF(r.Right, r.Top), new PointF(r.Left, r.Bottom), new PointF(r.Right, r.Bottom), new PointF(r.Left + (r.Width / 2), r.Top), new PointF(r.Left + (r.Width / 2), r.Bottom), new PointF(r.Left, r.Top + (r.Height / 2)), new PointF(r.Right, r.Top + (r.Height / 2)) })
        {
            // …kwadrat…
            var box = new RectangleF(p.X - (HandleSize / 2f), p.Y - (HandleSize / 2f), HandleSize, HandleSize);
            // …wypełnienie…
            g.FillRectangle(fill, box);
            // …ramka.
            g.DrawRectangle(frame, box.X, box.Y, box.Width, box.Height);
        }
    }
}
