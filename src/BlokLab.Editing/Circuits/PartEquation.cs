// Biblioteki: wzory jako tekst i model obwodu.
using BlokLab.Algebra.Display;
using BlokLab.Engine.Electrical;

// Przestrzeń nazw szkicu obwodu.
namespace BlokLab.Editing.Circuits;

/// <summary>The equation of a part and its impedance, shown when the mouse rests on it (ELE-012).</summary>
// Równanie elementu i impedancja do podpowiedzi.
public static class PartEquation
{
    /// <summary>The equation (u_R = R·i_R, u_L = L·di_L/dt, i_C = C·du_C/dt, e(t)) and the impedance at zero conditions.</summary>
    // Równanie elementu i impedancja.
    public static string Of(CircuitPart part)
    {
        // Element musi być podany.
        ArgumentNullException.ThrowIfNull(part);
        // Nazwa.
        string name = part.Name;
        // Równanie z wartością elementu.
        return part switch
        {
            // Rezystor.
            ResistorPart resistor => $"u_{name} = {Value(resistor)}·i_{name};  Z = {Impedance(resistor)}",
            // Cewka.
            InductorPart inductor => $"u_{name} = {Value(inductor)}·di_{name}/dt;  Z = {Impedance(inductor)}",
            // Kondensator.
            CapacitorPart capacitor => $"i_{name} = {Value(capacitor)}·du_{name}/dt;  Z = {Impedance(capacitor)}",
            // Źródło napięcia.
            VoltageSourcePart => $"u = {name}(t)",
            // Źródło prądu.
            _ => $"i = {name}(t)",
        };
    }

    // Wartość elementu jako tekst (w nawiasie, gdy złożona).
    private static string Value(PassivePart part)
    {
        // Tekst wartości.
        string text = UnicodeFormatter.Format(CircuitTransfer.Display(part.Value));
        // Nawias przy działaniach.
        return text.Any(letter => letter is '+' or '-' or '/' or ' ') ? $"({text})" : text;
    }

    // Impedancja operatorowa jako tekst.
    private static string Impedance(PassivePart part) => UnicodeFormatter.Format(CircuitTransfer.Display(part.Impedance));
}
