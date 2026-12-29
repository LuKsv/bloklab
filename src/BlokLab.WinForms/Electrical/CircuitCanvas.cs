// Biblioteki: atrybuty projektanta, grafika, rysunek obwodu, dział elektryczny i motywy.
using System.Collections.Immutable;
using System.ComponentModel;
using System.Drawing.Drawing2D;
using BlokLab.Editing.Circuits;
using BlokLab.Engine.Electrical;
using BlokLab.WinForms.Theming;

// Przestrzeń nazw okna działu „Układy elektryczne”.
namespace BlokLab.WinForms.Electrical;

/// <summary>
/// The drawing of a circuit (ELE-010), painted in <see cref="OnPaint"/> from a <see cref="CircuitLayout"/>: the symbols of the
/// classes (a resistor as a rectangle, an inductor as arcs, a capacitor as two plates, a voltage source as a circle with an
/// arrow, a current source as a circle with an arrow inside, the ground), the captions, the dots of the nodes, the wires at
/// right angles and the arrow of the output with its name. Light and dark theme.
/// </summary>
// Płótno obwodu rysowane w OnPaint (kontrolka własna).
public sealed partial class CircuitCanvas : Control, IThemed
{
    // Motyw.
    private ThemePalette _palette = Theme.Light;

    // Rysowany obwód.
    private Circuit? _circuit;

    // Rysunek kroku.
    private CircuitSnapshot? _snapshot;

    /// <summary>A canvas without a circuit.</summary>
    // Konstruktor.
    public CircuitCanvas()
    {
        // Bez migotania.
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        // Płótno przyjmuje klawisze.
        TabStop = true;
        // Nazwa dostępności.
        AccessibleName = Ui.ElectricalCanvas;
        // Rola.
        AccessibleRole = AccessibleRole.Graphic;
    }

    /// <summary>The circuit to draw, or null for an empty canvas.</summary>
    // Obwód do narysowania.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Circuit? Circuit
    {
        // Odczyt.
        get => _circuit;
        // Zapis: nowy rysunek.
        set
        {
            // Obwód.
            _circuit = value;
            // Rysunek.
            Drawing = value is null || value.Parts.IsEmpty ? null : CircuitLayout.Of(value);
            // Przerysowanie.
            Invalidate();
        }
    }

    /// <summary>The layout being drawn, or null.</summary>
    // Rysunek.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public CircuitLayout? Drawing { get; private set; }

    /// <summary>The picture of a step (ELE-018): the circuit, plain or operator, with the parts the step speaks about marked.</summary>
    // Rysunek kroku rozwiązania.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public CircuitSnapshot? Snapshot
    {
        // Odczyt.
        get => _snapshot;
        // Zapis: nowy rysunek i podświetlenie.
        set
        {
            // Rysunek kroku.
            _snapshot = value;
            // Obwód kroku.
            _circuit = value?.Circuit;
            // Rysunek zwykły albo operatorowy.
            Drawing = value is null || value.Circuit.Parts.IsEmpty ? null : CircuitLayout.Of(value.Circuit, value.Operator);
            // Elementy podświetlone.
            Marked = value is null ? [] : [.. value.MarkedParts];
            // Przerysowanie.
            Invalidate();
        }
    }

    /// <summary>The names of the parts drawn in the accent colour.</summary>
    // Podświetlone elementy.
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ImmutableSortedSet<string> Marked { get; set; } = [];

    /// <summary>True when a too wide drawing is scaled down to the width of the control (a step card).</summary>
    // Czy zmniejszać rysunek do szerokości kontrolki.
    [DefaultValue(false)]
    public bool FitToWidth { get; set; }

    /// <summary>The scale of the drawing on the control (1 unless <see cref="FitToWidth"/> shrinks it).</summary>
    // Skala rysunku na kontrolce.
    [Browsable(false)]
    public float DrawingScale => FitToWidth && Drawing is { } layout && Width > 0 && layout.Width > Width ? Width / (float)layout.Width : 1F;

    /// <inheritdoc/>
    // Wysokość z rysunku (zmniejszonego do szerokości).
    public override Size GetPreferredSize(Size proposedSize)
    {
        // Bez rysunku: bieżący rozmiar.
        if (Drawing is not { } layout)
        {
            // Rozmiar.
            return Size;
        }

        // Dostępna szerokość.
        int width = proposedSize.Width > 0 ? proposedSize.Width : layout.Width;
        // Skala.
        float scale = FitToWidth && layout.Width > width ? width / (float)layout.Width : 1F;
        // Rozmiar rysunku w skali.
        return new Size(width, (int)Math.Ceiling(layout.DrawingHeight * scale));
    }

    /// <inheritdoc/>
    // Zmiana motywu.
    public void ApplyTheme(ThemePalette palette)
    {
        // Motyw musi być podany.
        ArgumentNullException.ThrowIfNull(palette);
        // Zapisujemy.
        _palette = palette;
        // Tło.
        BackColor = palette.Surface;
        // Przerysowanie.
        Invalidate();
    }

    /// <summary>The drawing as a picture (for the tests and the PDF).</summary>
    // Rysunek jako obraz.
    public Bitmap Render()
    {
        // Rozmiar rysunku.
        Size size = Drawing is { } layout ? new Size(layout.Width, layout.DrawingHeight) : new Size(Math.Max(1, Width), Math.Max(1, Height));
        // Obraz.
        Bitmap bitmap = new(size.Width, size.Height);
        // Grafika.
        using Graphics graphics = Graphics.FromImage(bitmap);
        // Tło.
        graphics.Clear(_palette.Surface);
        // Rysujemy.
        Draw(graphics);
        // Obraz.
        return bitmap;
    }

    /// <inheritdoc/>
    // Rysowanie.
    protected override void OnPaint(PaintEventArgs e)
    {
        // Zdarzenie musi być podane.
        ArgumentNullException.ThrowIfNull(e);
        // Baza.
        base.OnPaint(e);
        // Skala miniatury.
        e.Graphics.ScaleTransform(DrawingScale, DrawingScale);
        // Rysujemy.
        Draw(e.Graphics);
    }

    // Rysuje cały obwód.
    private void Draw(Graphics graphics)
    {
        // Brak rysunku.
        if (Drawing is not { } layout)
        {
            // Napis zachęty.
            TextRenderer.DrawText(graphics, _editor is null ? Ui.ElectricalCanvasEmpty : Ui.ElectricalCanvasHelp, Font, new Rectangle(12, 12, Math.Max(1, Width - 24), Math.Max(1, Height - 24)), _palette.TextMuted, TextFormatFlags.WordBreak);
            // Podgląd zaznaczania na pustym płótnie.
            DrawEditing(graphics);
            // Koniec.
            return;
        }

        // Gładkie linie.
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        // Pióro przewodów.
        using Pen wire = new(_palette.Text, 2);
        // Pędzel tekstu.
        using SolidBrush ink = new(_palette.Text);
        // Czcionka podpisów.
        using Font caption = new(Theme.UiFontFamily, 10F);
        // Przewody.
        foreach (CircuitWire item in layout.Wires)
        {
            // Odcinek.
            graphics.DrawLine(wire, item.From.X, item.From.Y, item.To.X, item.To.Y);
        }

        // Kropki węzłów.
        foreach (LayoutPoint point in layout.Junctions)
        {
            // Kropka.
            graphics.FillEllipse(ink, point.X - 4, point.Y - 4, 8, 8);
        }

        // Każda masa.
        foreach (LayoutPoint ground in layout.Grounds)
        {
            // Symbol masy.
            Ground(graphics, wire, ground);
        }

        // Elementy.
        foreach (PlacedPart part in layout.Parts)
        {
            // Podświetlony element w kolorze akcentu.
            bool marked = Marked.Contains(part.Part.Name);
            // Pióro akcentu.
            using Pen accentWire = new(_palette.Accent, 3);
            // Pędzel akcentu.
            using SolidBrush accentInk = new(_palette.Accent);
            // Symbol.
            Symbol(graphics, marked ? accentWire : wire, part);
            // Podpis.
            graphics.DrawString(part.Label, caption, marked ? accentInk : ink, part.LabelAt.X, part.LabelAt.Y);
        }

        // Wyjście.
        if (layout.Output is { } output)
        {
            // Pióro akcentu.
            using Pen accent = new(_palette.Accent, 2) { CustomEndCap = new AdjustableArrowCap(5, 6) };
            // Pędzel akcentu.
            using SolidBrush accentInk = new(_palette.Accent);
            // Strzałka.
            if (output.From != output.To)
            {
                // Linia z grotem.
                graphics.DrawLine(accent, output.From.X, output.From.Y, output.To.X, output.To.Y);
            }

            // Nazwa.
            graphics.DrawString(output.Label, caption, accentInk, output.LabelAt.X, output.LabelAt.Y);
        }

        // Zaznaczenie i podgląd edycji.
        DrawEditing(graphics);
    }

    // Symbol elementu w jego prostokącie.
    private void Symbol(Graphics graphics, Pen pen, PlacedPart part)
    {
        // Prostokąt.
        (int left, int top, int width, int height) = part.Body;
        // Poziomy.
        bool horizontal = part.Orientation == PartOrientation.Horizontal;
        // Tło pod symbolem.
        using SolidBrush back = new(_palette.Surface);
        // Według rodzaju.
        switch (part.Part)
        {
            // Rezystor: prostokąt.
            case ResistorPart:
                // Prostokąt węższy niż symbol.
                Rectangle body = horizontal ? new(left + 10, top + 4, width - 20, height - 8) : new(left + 4, top + 10, width - 8, height - 20);
                // Tło.
                graphics.FillRectangle(back, body);
                // Obrys.
                graphics.DrawRectangle(pen, body);
                // Przewody do prostokąta.
                Leads(graphics, pen, part, 10);
                // Koniec.
                break;
            // Cewka: cztery łuki.
            case InductorPart:
                // Długość łuku.
                int arc = (horizontal ? width : height) / 4;
                // Każdy łuk.
                for (int k = 0; k < 4; k++)
                {
                    // Łuk nad (poziomo) albo z prawej (pionowo).
                    if (horizontal)
                    {
                        // Półokrąg w górę.
                        graphics.DrawArc(pen, left + (k * arc), part.Center.Y - (arc / 2), arc, arc, 180, 180);
                    }
                    // Pionowo.
                    else
                    {
                        // Półokrąg w prawo.
                        graphics.DrawArc(pen, part.Center.X - (arc / 2), top + (k * arc), arc, arc, 270, 180);
                    }
                }

                // Koniec.
                break;
            // Kondensator: dwie okładki.
            case CapacitorPart:
                // Odstęp okładek.
                const int Plates = 8;
                // Długość okładki.
                int plate = (horizontal ? height : width) + 8;
                // Poziomo: okładki pionowe.
                if (horizontal)
                {
                    // Lewa.
                    graphics.DrawLine(pen, part.Center.X - (Plates / 2), part.Center.Y - (plate / 2), part.Center.X - (Plates / 2), part.Center.Y + (plate / 2));
                    // Prawa.
                    graphics.DrawLine(pen, part.Center.X + (Plates / 2), part.Center.Y - (plate / 2), part.Center.X + (Plates / 2), part.Center.Y + (plate / 2));
                }
                // Pionowo: okładki poziome.
                else
                {
                    // Górna.
                    graphics.DrawLine(pen, part.Center.X - (plate / 2), part.Center.Y - (Plates / 2), part.Center.X + (plate / 2), part.Center.Y - (Plates / 2));
                    // Dolna.
                    graphics.DrawLine(pen, part.Center.X - (plate / 2), part.Center.Y + (Plates / 2), part.Center.X + (plate / 2), part.Center.Y + (Plates / 2));
                }

                // Przewody do okładek.
                Leads(graphics, pen, part, (CircuitLayout.PartLength / 2) - (Plates / 2));
                // Koniec.
                break;
            // Źródła: koło.
            default:
                // Średnica.
                int size = CircuitLayout.PartThickness + 12;
                // Koło.
                Rectangle circle = new(part.Center.X - (size / 2), part.Center.Y - (size / 2), size, size);
                // Tło.
                graphics.FillEllipse(back, circle);
                // Obrys.
                graphics.DrawEllipse(pen, circle);
                // Przewody do koła.
                Leads(graphics, pen, part, (CircuitLayout.PartLength - size) / 2);
                // Grot w stronę plusa.
                using (Pen arrow = new(pen.Color, 2) { CustomEndCap = new AdjustableArrowCap(4, 5) })
                {
                    // Kierunek: do pierwszego zacisku, gdy tam jest plus.
                    int sign = part.PlusFirst ? -1 : 1;
                    // Źródło napięcia: strzałka w środku koła (jak w materiałach z zajęć).
                    if (part.Part is VoltageSourcePart)
                    {
                        // Wzdłuż osi.
                        if (horizontal)
                        {
                            // Poziomo.
                            graphics.DrawLine(arrow, part.Center.X - (sign * 10), part.Center.Y, part.Center.X + (sign * 10), part.Center.Y);
                        }
                        // Pionowo.
                        else
                        {
                            // Pionowo.
                            graphics.DrawLine(arrow, part.Center.X, part.Center.Y - (sign * 10), part.Center.X, part.Center.Y + (sign * 10));
                        }
                    }
                    // Źródło prądu: kreska w poprzek koła i strzałka obok.
                    else if (horizontal)
                    {
                        // Kreska w poprzek osi.
                        graphics.DrawLine(pen, part.Center.X, part.Center.Y - (size / 2), part.Center.X, part.Center.Y + (size / 2));
                        // Strzałka pod kołem.
                        graphics.DrawLine(arrow, part.Center.X - (sign * 16), part.Center.Y + (size / 2) + 8, part.Center.X + (sign * 16), part.Center.Y + (size / 2) + 8);
                    }
                    // Pionowo.
                    else
                    {
                        // Kreska w poprzek osi.
                        graphics.DrawLine(pen, part.Center.X - (size / 2), part.Center.Y, part.Center.X + (size / 2), part.Center.Y);
                        // Strzałka z lewej koła.
                        graphics.DrawLine(arrow, part.Center.X - (size / 2) - 8, part.Center.Y - (sign * 16), part.Center.X - (size / 2) - 8, part.Center.Y + (sign * 16));
                    }
                }

                // Koniec.
                break;
        }
    }

    // Krótkie przewody od zacisków do symbolu.
    private static void Leads(Graphics graphics, Pen pen, PlacedPart part, int length)
    {
        // Poziomo.
        if (part.Orientation == PartOrientation.Horizontal)
        {
            // Lewy.
            graphics.DrawLine(pen, part.First.X, part.First.Y, part.First.X + length, part.First.Y);
            // Prawy.
            graphics.DrawLine(pen, part.Second.X - length, part.Second.Y, part.Second.X, part.Second.Y);
        }
        // Pionowo.
        else
        {
            // Górny.
            graphics.DrawLine(pen, part.First.X, part.First.Y, part.First.X, part.First.Y + length);
            // Dolny.
            graphics.DrawLine(pen, part.Second.X, part.Second.Y - length, part.Second.X, part.Second.Y);
        }
    }

    // Symbol masy: trzy kreski pod szyną.
    private static void Ground(Graphics graphics, Pen pen, LayoutPoint point)
    {
        // Krótki przewód w dół.
        graphics.DrawLine(pen, point.X, point.Y, point.X, point.Y + 12);
        // Trzy kreski malejące.
        for (int k = 0; k < 3; k++)
        {
            // Połowa długości.
            int half = 12 - (k * 4);
            // Kreska.
            graphics.DrawLine(pen, point.X - half, point.Y + 12 + (k * 5), point.X + half, point.Y + 12 + (k * 5));
        }
    }
}
