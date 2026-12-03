using System.Collections.Immutable;

namespace BlokLab.Engine.Diagrams;

/// <summary>A fluent helper for constructing diagrams in tests and examples.</summary>
public sealed class DiagramBuilder
{
    private Diagram _diagram = Diagram.Empty;
    private string? _lastElementId;

    /// <summary>Adds an input and connects it to the preceding element when both have compatible ports.</summary>
    public DiagramBuilder Input(string name) => AddSequential(new InputElement("", name, default));

    /// <summary>Adds an output and connects it to the preceding element when possible.</summary>
    public DiagramBuilder Output(string name) => AddSequential(new OutputElement("", name, default));

    /// <summary>Adds a block and connects it to the preceding element when possible.</summary>
    public DiagramBuilder Block(string name, string? value = null, Orientation orientation = Orientation.Right) =>
        AddSequential(new BlockElement("", name, default, value, orientation));

    /// <summary>Adds a summing junction. With no inputs, it starts with one positive input on the left.</summary>
    public DiagramBuilder Sum(string name, params SumInput[] inputs) =>
        AddSequential(new SumElement("", name, default,
            inputs.Length == 0 ? [new SumInput(Sign.Plus, Side.Left)] : [.. inputs], Orientation.Right));

    /// <summary>Adds a pickoff and connects it to the preceding element when possible.</summary>
    public DiagramBuilder Branch(string name) => AddSequential(new BranchElement("", name, default));

    /// <summary>Adds an element without connecting it to the preceding element.</summary>
    public DiagramBuilder Add(Element element)
    {
        _diagram = _diagram.AddElement(element);
        _lastElementId = _diagram.Elements[^1].Id;
        return this;
    }

    /// <summary>Connects named elements, adding an input with the given sign when the target is a summing junction.</summary>
    /// <exception cref="DiagramException">A name is missing or the requested connection is invalid.</exception>
    public DiagramBuilder Connect(string sourceName, string targetName, Sign sign = Sign.Plus)
    {
        Element source = _diagram.FindByName(sourceName)
            ?? throw new DiagramException($"Nie znaleziono elementu o nazwie „{sourceName}”.");
        Element target = _diagram.FindByName(targetName)
            ?? throw new DiagramException($"Nie znaleziono elementu o nazwie „{targetName}”.");

        PortRef input;
        if (target is SumElement sum)
        {
            int freeIndex = -1;
            for (int index = 0; index < sum.Inputs.Length; index++)
            {
                if (_diagram.IncomingWire(PortRef.In(sum.Id, index)) is null)
                {
                    freeIndex = index;
                    break;
                }
            }

            if (freeIndex >= 0)
            {
                SumElement updated = sum with
                {
                    Inputs = sum.Inputs.SetItem(freeIndex, sum.Inputs[freeIndex] with { Sign = sign }),
                };
                _diagram = _diagram.ReplaceElement(updated);
                input = PortRef.In(target.Id, freeIndex);
            }
            else
            {
                Side side = NextSumInputSide(sum);
                SumElement expanded = sum with { Inputs = sum.Inputs.Add(new SumInput(sign, side)) };
                _diagram = _diagram.ReplaceElement(expanded);
                input = PortRef.In(target.Id, expanded.Inputs.Length - 1);
            }
        }
        else
        {
            input = PortRef.In(target.Id);
        }

        EnsureBranchForFanOut(source);
        source = _diagram.FindByName(sourceName)!;
        source = OutputSource(source);
        _diagram = _diagram.Connect(PortRef.Out(source.Id), input);
        return this;
    }

    /// <summary>Returns the immutable diagram built so far.</summary>
    public Diagram Build() => _diagram;

    private DiagramBuilder AddSequential(Element element)
    {
        Element? previous = _lastElementId is null ? null : _diagram.Elements.First(item => item.Id == _lastElementId);
        _diagram = _diagram.AddElement(element);
        Element added = _diagram.Elements[^1];
        _lastElementId = added.Id;

        if (previous is null)
        {
            return this;
        }

        ElementPort? output = FindPort(previous, PortDirection.Output);
        ElementPort? input = FindFreeInput(added);
        if (output is ElementPort sourcePort && input is ElementPort targetPort)
        {
            EnsureBranchForFanOut(previous);
            Element currentSource = OutputSource(_diagram.FindByName(previous.Name)!);
            _diagram = _diagram.Connect(currentSource.Ports().Single(port => port.Reference.Direction == PortDirection.Output).Reference, targetPort.Reference);
        }

        return this;
    }

    private ElementPort? FindFreeInput(Element element)
    {
        foreach (ElementPort port in element.Ports())
        {
            if (port.Reference.Direction == PortDirection.Input && _diagram.IncomingWire(port.Reference) is null)
            {
                return port;
            }
        }

        return null;
    }

    private static ElementPort? FindPort(Element element, PortDirection direction)
    {
        foreach (ElementPort port in element.Ports())
        {
            if (port.Reference.Direction == direction)
            {
                return port;
            }
        }

        return null;
    }

    private void EnsureBranchForFanOut(Element source)
    {
        if (source is BranchElement)
        {
            return;
        }

        ImmutableArray<Wire> existing = _diagram.OutgoingWires(PortRef.Out(source.Id));
        if (existing.IsEmpty)
        {
            return;
        }

        if (existing.Length == 1 && _diagram.Elements.First(element => element.Id == existing[0].To.ElementId) is BranchElement)
        {
            return;
        }

        BranchElement branch = new("", NextBranchName(), source.Position);
        _diagram = _diagram.AddElementAfter(branch, source.Id);
        branch = (BranchElement)_diagram.FindByName(branch.Name)!;
        foreach (Wire wire in existing)
        {
            _diagram = _diagram.Disconnect(wire.Id);
        }

        _diagram = _diagram.Connect(PortRef.Out(source.Id), PortRef.In(branch.Id));
        foreach (Wire wire in existing)
        {
            _diagram = _diagram.Connect(PortRef.Out(branch.Id), wire.To);
        }
    }

    private Element OutputSource(Element source)
    {
        Wire? wire = _diagram.OutgoingWires(PortRef.Out(source.Id)).FirstOrDefault();
        return wire is not null && _diagram.Elements.First(element => element.Id == wire.To.ElementId) is BranchElement branch
            ? branch
            : source;
    }

    private string NextBranchName()
    {
        int max = 0;
        foreach (Element element in _diagram.Elements)
        {
            string name = element.Name;
            if (name.Length > 1 && name[0] == 'P' && int.TryParse(name.AsSpan(1), out int number))
            {
                max = Math.Max(max, number);
            }
        }

        return $"P{checked(max + 1)}";
    }

    private static Side NextSumInputSide(SumElement sum)
    {
        Side[] preference = [Side.Bottom, Side.Top, Side.Right, Side.Left];
        foreach (Side side in preference)
        {
            if (!sum.Inputs.Any(input => input.Side == side))
            {
                return side;
            }
        }

        throw new DiagramException($"Sumator „{sum.Name}” ma już cztery strony wejścia.");
    }
}
