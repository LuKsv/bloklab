// Biblioteki: kolekcje niezmienne i algebra.
using System.Collections.Immutable;
using BlokLab.Algebra;

// Przestrzeń nazw działu mechanicznego.
namespace BlokLab.Engine.Mechanical;

/// <summary>
/// A mechanical system (MEC-002, D34): parts between named points (the wall is „0”), the input and the outputs. Immutable: every
/// change returns a new system. <see cref="Validate"/> lists the mistakes in Polish.
/// </summary>
// Układ mechaniczny: elementy, wejście i wyjścia (obiekt niezmienny).
public sealed class MechanicalSystem
{
    /// <summary>The name of the wall (the fixed point).</summary>
    // Nazwa ściany.
    public const string Wall = "0";

    /// <summary>An empty system.</summary>
    // Pusty układ.
    public static MechanicalSystem Empty { get; } = new([], null, []);

    // Konstruktor prywatny: układy powstają przez operacje.
    private MechanicalSystem(ImmutableArray<MechanicalPart> parts, MechanicalInput? input, ImmutableArray<MechanicalOutput> outputs)
    {
        // Elementy.
        Parts = parts;
        // Wejście.
        Input = input;
        // Wyjścia.
        Outputs = outputs;
    }

    /// <summary>The parts in the order they were added.</summary>
    // Elementy w kolejności dodania.
    public ImmutableArray<MechanicalPart> Parts { get; }

    /// <summary>The input, or null when not chosen.</summary>
    // Wejście (null, gdy brak).
    public MechanicalInput? Input { get; }

    /// <summary>The outputs (usually one).</summary>
    // Wyjścia.
    public ImmutableArray<MechanicalOutput> Outputs { get; }

    /// <summary>The first output, or null.</summary>
    // Pierwsze wyjście.
    public MechanicalOutput? Output => Outputs.IsEmpty ? null : Outputs[0];

    /// <summary>All the points except the wall, in the order of their first use.</summary>
    // Punkty bez ściany w kolejności pierwszego użycia.
    public ImmutableArray<string> Points => [.. Parts.SelectMany(part => part.Points).Append(Input?.Point).OfType<string>().Where(point => point != Wall).Distinct(StringComparer.Ordinal)];

    /// <summary>The points whose motion is unknown (all but the wall and the point of a motion input).</summary>
    // Punkty o nieznanym ruchu.
    public ImmutableArray<string> MovingPoints => [.. Points.Where(point => !(Input is { SetsMotion: true } input && input.Point == point))];

    /// <summary>The masses in the order of the notation.</summary>
    // Masy.
    public ImmutableArray<MassPart> Masses => [.. Parts.OfType<MassPart>()];

    /// <summary>A system of the given parts, input and outputs.</summary>
    // Układ z elementów.
    public static MechanicalSystem Of(IEnumerable<MechanicalPart> parts, MechanicalInput? input = null, IEnumerable<MechanicalOutput>? outputs = null)
    {
        // Elementy muszą być podane.
        ArgumentNullException.ThrowIfNull(parts);
        // Układ.
        return new MechanicalSystem([.. parts], input, [.. outputs ?? []]);
    }

    /// <summary>The part with the name, or null.</summary>
    // Element po nazwie.
    public MechanicalPart? Find(string name) => Parts.FirstOrDefault(part => part.Name == name);

    /// <summary>The mass at the point, or null.</summary>
    // Masa w punkcie.
    public MassPart? MassAt(string point) => Masses.FirstOrDefault(mass => mass.At == point);

    /// <summary>The parts between two points touching the point.</summary>
    // Sprężyny i tłumiki dotykające punktu.
    public IEnumerable<TwoPointPart> LinksOf(string point) => Parts.OfType<TwoPointPart>().Where(part => part.Touches(point));

    /// <summary>A new system with the part added.</summary>
    // Dodaje element.
    public MechanicalSystem Add(MechanicalPart part)
    {
        // Element musi być podany.
        ArgumentNullException.ThrowIfNull(part);
        // Nowy układ.
        return new MechanicalSystem(Parts.Add(part), Input, Outputs);
    }

    /// <summary>A new system without the part.</summary>
    // Usuwa element.
    public MechanicalSystem Remove(string name) => new([.. Parts.Where(part => part.Name != name)], Input, Outputs);

    /// <summary>A new system with the part replaced.</summary>
    // Zastępuje element.
    public MechanicalSystem Replace(string name, MechanicalPart part)
    {
        // Element musi być podany.
        ArgumentNullException.ThrowIfNull(part);
        // Nowy układ.
        return new MechanicalSystem([.. Parts.Select(old => old.Name == name ? part : old)], Input, Outputs);
    }

    /// <summary>A new system with another input.</summary>
    // Inne wejście.
    public MechanicalSystem WithInput(MechanicalInput? input) => new(Parts, input, Outputs);

    /// <summary>A new system with other outputs.</summary>
    // Inne wyjścia.
    public MechanicalSystem WithOutputs(params IEnumerable<MechanicalOutput> outputs) => new(Parts, Input, [.. outputs]);

    /// <summary>The mistakes of the system in Polish (empty when the system is correct).</summary>
    // Błędy układu po polsku.
    public ImmutableArray<string> Validate()
    {
        // Pusty układ.
        if (Parts.IsEmpty)
        {
            // Jedyny błąd.
            return ["Układ jest pusty. Dodaj masę m, sprężynę k albo tłumik b, na przykład „k 0 h” i „m h”."];
        }

        // Lista błędów.
        List<string> errors = [];
        // Powtórzone nazwy, każda raz, alfabetycznie.
        foreach (string name in Parts.GroupBy(part => part.Name, StringComparer.Ordinal).Where(group => group.Count() > 1).Select(group => group.Key).Order(StringComparer.Ordinal))
        {
            // Komunikat.
            errors.Add($"Dwa elementy nazywają się „{name}”. Zmień nazwę jednego z nich, na przykład na „{name}1” i „{name}2”.");
        }

        // Element z oboma końcami w jednym punkcie.
        foreach (TwoPointPart part in Parts.OfType<TwoPointPart>().Where(part => part.Left == part.Right))
        {
            // Komunikat.
            errors.Add($"Element {part.Name} ({part.KindName}) ma oba końce w punkcie „{part.Left}”. Połącz go z innym punktem albo ze ścianą „0”.");
        }

        // Masa na ścianie.
        foreach (MassPart mass in Masses.Where(mass => mass.At == Wall))
        {
            // Komunikat.
            errors.Add($"Masa {mass.Name} stoi w punkcie „0”, czyli na ścianie, więc się nie porusza. Podaj punkt, w którym jest masa, na przykład „{mass.Name} h”.");
        }

        // Dwie masy w jednym punkcie.
        foreach (string point in Masses.GroupBy(mass => mass.At, StringComparer.Ordinal).Where(group => group.Count() > 1).Select(group => group.Key).Order(StringComparer.Ordinal))
        {
            // Komunikat.
            errors.Add($"W punkcie „{point}” są dwie masy. Zapisz jedną masę z sumą wartości.");
        }

        // Wejście.
        if (Input is not { } input)
        {
            // Komunikat.
            errors.Add("Brak wejścia. Dopisz na przykład „wejście: x” (przemieszczenie punktu x), „wejście: v(u)” (prędkość) albo „wejście: F(h)” (siła w punkcie h).");
        }
        // Wejście na ścianie.
        else if (input.Point == Wall)
        {
            // Komunikat.
            errors.Add("Wejście nie może być na ścianie „0”, bo ściana się nie porusza. Wybierz punkt układu.");
        }
        // Wejście w punkcie bez elementów.
        else if (!Parts.Any(part => part.Touches(input.Point)))
        {
            // Komunikat.
            errors.Add($"Punkt wejścia „{input.Point}” nie jest połączony z żadnym elementem. Połącz go sprężyną albo tłumikiem.");
        }
        // Ruch zadany w punkcie z masą.
        else if (input.SetsMotion && MassAt(input.Point) is { } mass)
        {
            // Komunikat.
            errors.Add($"Punkt „{input.Point}” ma zadany ruch, więc masa {mass.Name} w nim nie zmienia wyniku. Usuń masę albo wybierz siłę jako wejście.");
        }

        // Wyjścia.
        if (Outputs.IsEmpty)
        {
            // Komunikat.
            errors.Add("Brak wyjścia. Dopisz na przykład „wyjście: y” (przemieszczenie punktu y), „wyjście: v(h)”, „wyjście: φ(y, l)” albo „wyjście: F(k)”.");
        }

        // Każde wyjście.
        foreach (MechanicalOutput output in Outputs)
        {
            // Siła w elemencie.
            if (output.Kind == MechanicalOutputKind.Force)
            {
                // Tylko sprężyna albo tłumik.
                if (Find(output.Target) is not TwoPointPart)
                {
                    // Komunikat.
                    errors.Add($"Wyjście „F({output.Target})”: w układzie nie ma sprężyny ani tłumika o nazwie „{output.Target}”.");
                }
            }
            // Punkt wyjścia.
            else if (output.Target == Wall || !Points.Contains(output.Target, StringComparer.Ordinal))
            {
                // Komunikat.
                errors.Add($"Wyjście „{output.Notation}”: punkt „{output.Target}” nie jest połączony z żadnym elementem. Podaj punkt układu.");
            }
            // Ramię pręta.
            else if (output.Kind == MechanicalOutputKind.Angle && (output.Arm is null || output.Arm.IsZero))
            {
                // Komunikat.
                errors.Add("Kąt pręta liczymy jako φ = y/l, więc ramię l nie może być zerem. Zapisz na przykład „wyjście: φ(y, l)”.");
            }
        }

        // Błędy.
        return [.. errors];
    }
}
