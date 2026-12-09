using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams.Checking;

/// <summary>
/// Checks a student's step and explains the typical mistakes (docs/MATH.md §10, points 1–3): a branch moved without the
/// compensating block, a compensating block that is the inverse of the right one, a wrong sign at a junction.
/// A repair is only suggested when applying it really restores the transfer functions of the earlier version.
/// </summary>
public static class StepDiagnoser
{
    /// <summary>Compares the student's version with the previous one and diagnoses the difference.</summary>
    /// <param name="before">The previous version.</param>
    /// <param name="after">The version the student made.</param>
    /// <exception cref="DiagramException">One of the diagrams is invalid.</exception>
    public static StepDiagnosis Diagnose(Diagram before, Diagram after)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        EquivalenceResult comparison = EquivalenceChecker.Compare(before, after);
        if (comparison.IsEquivalent)
        {
            return new StepDiagnosis(MistakeKind.None, "Równoważne: transmitancja się nie zmieniła.", null, null, null, null);
        }

        SignalChange? first = SignalTest.Run(before, after).First;
        string[] blocks = [.. before.Elements.OfType<BlockElement>().Select(block => block.Name).Order(StringComparer.Ordinal)];

        if (TryFlipSign(before, after) is { } sign)
        {
            return new StepDiagnosis(MistakeKind.WrongSign, "Nie równoważne: zły znak przy sumatorze.", $"Zmień znak jednego wejścia sumatora {sign.Name}.", first, sign.Id, null);
        }

        if (TryReplaceCompensation(before, after, blocks) is { } wrong)
        {
            return new StepDiagnosis(
                MistakeKind.WrongCompensation,
                "Nie równoważne: blok kompensujący jest odwrotny.",
                $"W bloku {wrong.Block.Name} zamiast {wrong.Block.Value} powinno być {wrong.Value}.",
                first,
                wrong.Block.Id,
                wrong.Value);
        }

        if (TryInsertCompensation(before, after, blocks) is { } missing)
        {
            return new StepDiagnosis(
                MistakeKind.MissingCompensation,
                "Nie równoważne: brakuje bloku kompensującego.",
                $"Dodaj w odgałęzieniu blok {missing.Value}.",
                first,
                missing.ElementId,
                missing.Value);
        }

        return new StepDiagnosis(MistakeKind.Unknown, "Nie równoważne: krok zmienił transmitancję.", first is null ? null : $"Pierwszy zmieniony sygnał jest za elementem {first.ElementName}.", first, first?.ElementId, null);
    }

    private static bool Restores(Diagram before, Diagram candidate)
    {
        try
        {
            return EquivalenceChecker.Compare(before, candidate).IsEquivalent;
        }
        catch (DiagramException)
        {
            return false;
        }
    }

    // Flipping the sign of a single junction input restores the system.
    private static SumElement? TryFlipSign(Diagram before, Diagram after)
    {
        foreach (SumElement sum in after.Elements.OfType<SumElement>())
        {
            for (int index = 0; index < sum.Inputs.Length; index++)
            {
                SumInput input = sum.Inputs[index];
                SumInput flipped = input with { Sign = input.Sign == Sign.Plus ? Sign.Minus : Sign.Plus };
                if (Restores(before, after.ReplaceElement(sum with { Inputs = sum.Inputs.SetItem(index, flipped) })))
                {
                    return sum;
                }
            }
        }

        return null;
    }

    // A block whose value is G or 1/G (for a block G) and whose inverse restores the system.
    private static (BlockElement Block, string Value)? TryReplaceCompensation(Diagram before, Diagram after, string[] blocks)
    {
        foreach (BlockElement block in after.Elements.OfType<BlockElement>().Where(block => block.Value is not null))
        {
            foreach (string name in blocks)
            {
                string? inverse = block.Value!.Replace(" ", string.Empty, StringComparison.Ordinal) == name ? $"1/{name}"
                    : block.Value.Replace(" ", string.Empty, StringComparison.Ordinal) == $"1/{name}" ? name : null;
                if (inverse is not null && Restores(before, after.ReplaceElement(block with { Value = inverse })))
                {
                    return (block, inverse);
                }
            }
        }

        return null;
    }

    // Inserting a block with the value G or 1/G on a wire leaving a pickoff node or junction restores the system.
    private static (string ElementId, string Value)? TryInsertCompensation(Diagram before, Diagram after, string[] blocks)
    {
        Wire[] wires = [.. after.Wires.Where(wire => after.Elements.First(e => e.Id == wire.From.ElementId) is BranchElement or SumElement or InputElement)];
        foreach (Wire wire in wires)
        {
            foreach (string name in blocks)
            {
                foreach (string value in new[] { $"1/{name}", name })
                {
                    Diagram removed = after.Disconnect(wire.Id);
                    Diagram added = removed.AddElement(new BlockElement(string.Empty, Naming.NextBlockName(removed), new GridPoint(0, 0), value, Orientation.Right));
                    string id = added.Elements[^1].Id;
                    Diagram candidate = added.Connect(wire.From, PortRef.In(id)).Connect(PortRef.Out(id), wire.To);
                    if (Restores(before, candidate))
                    {
                        return (wire.From.ElementId, value);
                    }
                }
            }
        }

        return null;
    }
}
