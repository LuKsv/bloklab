// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw sprawdzania rozwiązań.
namespace BlokLab.Engine.Diagrams.Checking;

/// <summary>
/// Checks a student's step and explains the typical mistakes (docs/MATH.md §10, points 1–3): a branch moved without the
/// compensating block, a compensating block that is the inverse of the right one, a wrong sign at a junction.
/// A repair is only suggested when applying it really restores the transfer functions of the earlier version.
/// </summary>
// Ocena kroku narysowanego przez studenta: co jest źle i jak poprawić; klasa statyczna.
public static class StepDiagnoser
{
    /// <summary>Compares the student's version with the previous one and diagnoses the difference.</summary>
    /// <param name="before">The previous version.</param>
    /// <param name="after">The version the student made.</param>
    /// <exception cref="DiagramException">One of the diagrams is invalid.</exception>
    // Ocenia krok (schemat przed i po).
    public static StepDiagnosis Diagnose(Diagram before, Diagram after)
    {
        // Przed nie może być null.
        ArgumentNullException.ThrowIfNull(before);
        // Po nie może być null.
        ArgumentNullException.ThrowIfNull(after);
        // Porównanie.
        EquivalenceResult comparison = EquivalenceChecker.Compare(before, after);
        // Równoważne…
        if (comparison.IsEquivalent)
        {
            // …dobrze.
            return new StepDiagnosis(MistakeKind.None, "Równoważne: transmitancja się nie zmieniła.", null, null, null, null);
        }

        // Pierwszy zmieniony sygnał.
        SignalChange? first = SignalTest.Run(before, after).First;
        // Nazwy bloków.
        string[] blocks = [.. before.Elements.OfType<BlockElement>().Select(block => block.Name).Order(StringComparer.Ordinal)];

        // Pomaga zmiana znaku…
        if (TryFlipSign(before, after) is { } sign)
        {
            // …zły znak.
            return new StepDiagnosis(MistakeKind.WrongSign, "Nie równoważne: zły znak przy sumatorze.", $"Zmień znak jednego wejścia sumatora {sign.Name}.", first, sign.Id, null);
        }

        // Pomaga odwrócenie bloku…
        if (TryReplaceCompensation(before, after, blocks) is { } wrong)
        {
            // …zły blok kompensujący.
            return new StepDiagnosis(
                MistakeKind.WrongCompensation,
                "Nie równoważne: blok kompensujący jest odwrotny.",
                $"W bloku {wrong.Block.Name} zamiast {wrong.Block.Value} powinno być {wrong.Value}.",
                first,
                wrong.Block.Id,
                wrong.Value);
        }

        // Pomaga dodanie bloku…
        if (TryInsertCompensation(before, after, blocks) is { } missing)
        {
            // …brak bloku kompensującego.
            return new StepDiagnosis(
                MistakeKind.MissingCompensation,
                "Nie równoważne: brakuje bloku kompensującego.",
                $"Dodaj w odgałęzieniu blok {missing.Value}.",
                first,
                missing.ElementId,
                missing.Value);
        }

        // Inaczej nieznany błąd.
        return new StepDiagnosis(MistakeKind.Unknown, "Nie równoważne: krok zmienił transmitancję.", first is null ? null : $"Pierwszy zmieniony sygnał jest za elementem {first.ElementName}.", first, first?.ElementId, null);
    }

    // Czy poprawka przywraca transmitancję.
    private static bool Restores(Diagram before, Diagram candidate)
    {
        // Próbujemy…
        try
        {
            // …porównać.
            return EquivalenceChecker.Compare(before, candidate).IsEquivalent;
        }
        // Błędny schemat…
        catch (DiagramException)
        {
            // …nie.
            return false;
        }
    }

    // Flipping the sign of a single junction input restores the system.
    private static SumElement? TryFlipSign(Diagram before, Diagram after)
    {
        // Dla każdego sumatora…
        foreach (SumElement sum in after.Elements.OfType<SumElement>())
        {
            // …dla każdego wejścia…
            for (int index = 0; index < sum.Inputs.Length; index++)
            {
                // …wejście…
                SumInput input = sum.Inputs[index];
                // …ze znakiem przeciwnym…
                SumInput flipped = input with { Sign = input.Sign == Sign.Plus ? Sign.Minus : Sign.Plus };
                // …przywraca…
                if (Restores(before, after.ReplaceElement(sum with { Inputs = sum.Inputs.SetItem(index, flipped) })))
                {
                    // …ten sumator.
                    return sum;
                }
            }
        }

        // Nic.
        return null;
    }

    // A block whose value is G or 1/G (for a block G) and whose inverse restores the system.
    private static (BlockElement Block, string Value)? TryReplaceCompensation(Diagram before, Diagram after, string[] blocks)
    {
        // Dla każdego bloku z wartością…
        foreach (BlockElement block in after.Elements.OfType<BlockElement>().Where(block => block.Value is not null))
        {
            // …dla każdej nazwy bloku…
            foreach (string name in blocks)
            {
                // …odwrotność, gdy wartość to G albo 1/G…
                string? inverse = block.Value!.Replace(" ", string.Empty, StringComparison.Ordinal) == name ? $"1/{name}"
                    : block.Value.Replace(" ", string.Empty, StringComparison.Ordinal) == $"1/{name}" ? name : null;
                // …przywraca…
                if (inverse is not null && Restores(before, after.ReplaceElement(block with { Value = inverse })))
                {
                    // …ten blok.
                    return (block, inverse);
                }
            }
        }

        // Nic.
        return null;
    }

    // Inserting a block with the value G or 1/G on a wire leaving a pickoff node or junction restores the system.
    private static (string ElementId, string Value)? TryInsertCompensation(Diagram before, Diagram after, string[] blocks)
    {
        // Przewody z rozgałęzień i sumatorów.
        Wire[] wires = [.. after.Wires.Where(wire => after.Elements.First(e => e.Id == wire.From.ElementId) is BranchElement or SumElement or InputElement)];
        // Dla każdego…
        foreach (Wire wire in wires)
        {
            // …dla każdej nazwy bloku…
            foreach (string name in blocks)
            {
                // …G albo 1/G…
                foreach (string value in new[] { $"1/{name}", name })
                {
                    // …odłączamy…
                    Diagram removed = after.Disconnect(wire.Id);
                    // …dodajemy blok…
                    Diagram added = removed.AddElement(new BlockElement(string.Empty, Naming.NextBlockName(removed), new GridPoint(0, 0), value, Orientation.Right));
                    // …id…
                    string id = added.Elements[^1].Id;
                    // …łączymy…
                    Diagram candidate = added.Connect(wire.From, PortRef.In(id)).Connect(PortRef.Out(id), wire.To);
                    // …przywraca…
                    if (Restores(before, candidate))
                    {
                        // …znaleziony.
                        return (wire.From.ElementId, value);
                    }
                }
            }
        }

        // Nic.
        return null;
    }
}
