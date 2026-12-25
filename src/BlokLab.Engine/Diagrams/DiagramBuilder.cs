// Kolekcje niezmienne.
using System.Collections.Immutable;

// Przestrzeń nazw modelu schematu.
namespace BlokLab.Engine.Diagrams;

/// <summary>A fluent helper for constructing diagrams in tests and examples.</summary>
// Budowniczy schematu (wzorzec Builder): elementy dodawane po kolei łączą się same.
public sealed class DiagramBuilder
{
    // Budowany schemat.
    private Diagram _diagram = Diagram.Empty;
    // Id ostatnio dodanego elementu.
    private string? _lastElementId;

    /// <summary>Adds an input and connects it to the preceding element when both have compatible ports.</summary>
    // Dodaje wejście.
    public DiagramBuilder Input(string name) => AddSequential(new InputElement("", name, default));

    /// <summary>Adds an output and connects it to the preceding element when possible.</summary>
    // Dodaje wyjście.
    public DiagramBuilder Output(string name) => AddSequential(new OutputElement("", name, default));

    /// <summary>Adds a block and connects it to the preceding element when possible.</summary>
    // Dodaje blok.
    public DiagramBuilder Block(string name, string? value = null, Orientation orientation = Orientation.Right) =>
        AddSequential(new BlockElement("", name, default, value, orientation));

    /// <summary>Adds a summing junction. With no inputs, it starts with one positive input on the left.</summary>
    // Dodaje sumator (domyślnie jedno wejście „+” z lewej).
    public DiagramBuilder Sum(string name, params SumInput[] inputs) =>
        AddSequential(new SumElement("", name, default,
            inputs.Length == 0 ? [new SumInput(Sign.Plus, Side.Left)] : [.. inputs], Orientation.Right));

    /// <summary>Adds a pickoff and connects it to the preceding element when possible.</summary>
    // Dodaje rozgałęzienie.
    public DiagramBuilder Branch(string name) => AddSequential(new BranchElement("", name, default));

    /// <summary>Adds an element without connecting it to the preceding element.</summary>
    // Dodaje element bez łączenia.
    public DiagramBuilder Add(Element element)
    {
        // Dodajemy.
        _diagram = _diagram.AddElement(element);
        // Zapamiętujemy id.
        _lastElementId = _diagram.Elements[^1].Id;
        // Ten sam budowniczy (łańcuch wywołań).
        return this;
    }

    /// <summary>Connects named elements, adding an input with the given sign when the target is a summing junction.</summary>
    /// <exception cref="DiagramException">A name is missing or the requested connection is invalid.</exception>
    // Łączy dwa elementy po nazwach (z znakiem dla sumatora).
    public DiagramBuilder Connect(string sourceName, string targetName, Sign sign = Sign.Plus)
    {
        // Źródło albo błąd.
        Element source = _diagram.FindByName(sourceName)
            ?? throw new DiagramException($"Nie znaleziono elementu o nazwie „{sourceName}”.");
        // Cel albo błąd.
        Element target = _diagram.FindByName(targetName)
            ?? throw new DiagramException($"Nie znaleziono elementu o nazwie „{targetName}”.");

        // Port wejściowy celu.
        PortRef input;
        // Cel to sumator…
        if (target is SumElement sum)
        {
            // …szukamy wolnego wejścia…
            int freeIndex = -1;
            // …dla każdego wejścia…
            for (int index = 0; index < sum.Inputs.Length; index++)
            {
                // …bez przewodu…
                if (_diagram.IncomingWire(PortRef.In(sum.Id, index)) is null)
                {
                    // …zapamiętujemy…
                    freeIndex = index;
                    // …koniec szukania.
                    break;
                }
            }

            // Jest wolne…
            if (freeIndex >= 0)
            {
                // …ustawiamy znak…
                SumElement updated = sum with
                {
                    // Wejście z nowym znakiem.
                    Inputs = sum.Inputs.SetItem(freeIndex, sum.Inputs[freeIndex] with { Sign = sign }),
                };
                // …podmieniamy sumator…
                _diagram = _diagram.ReplaceElement(updated);
                // …port.
                input = PortRef.In(target.Id, freeIndex);
            }
            // Brak wolnego…
            else
            {
                // …nowa strona…
                Side side = NextSumInputSide(sum);
                // …nowe wejście…
                SumElement expanded = sum with { Inputs = sum.Inputs.Add(new SumInput(sign, side)) };
                // …podmieniamy sumator…
                _diagram = _diagram.ReplaceElement(expanded);
                // …port.
                input = PortRef.In(target.Id, expanded.Inputs.Length - 1);
            }
        }
        // Inny element…
        else
        {
            // …jego jedyne wejście.
            input = PortRef.In(target.Id);
        }

        // Drugi przewód z tego samego wyjścia: rozgałęzienie.
        EnsureBranchForFanOut(source);
        // Źródło po zmianach.
        source = _diagram.FindByName(sourceName)!;
        // Wyjście (może z rozgałęzienia).
        source = OutputSource(source);
        // Łączymy.
        _diagram = _diagram.Connect(PortRef.Out(source.Id), input);
        // Łańcuch wywołań.
        return this;
    }

    /// <summary>Returns the immutable diagram built so far.</summary>
    // Gotowy schemat.
    public Diagram Build() => _diagram;

    // Dodaje element i łączy go z poprzednim.
    private DiagramBuilder AddSequential(Element element)
    {
        // Poprzedni element.
        Element? previous = _lastElementId is null ? null : _diagram.Elements.First(item => item.Id == _lastElementId);
        // Dodajemy.
        _diagram = _diagram.AddElement(element);
        // Dodany (z nadanym id).
        Element added = _diagram.Elements[^1];
        // Zapamiętujemy.
        _lastElementId = added.Id;

        // Pierwszy element…
        if (previous is null)
        {
            // …bez łączenia.
            return this;
        }

        // Wyjście poprzedniego.
        ElementPort? output = FindPort(previous, PortDirection.Output);
        // Wolne wejście nowego.
        ElementPort? input = FindFreeInput(added);
        // Oba są…
        if (output is ElementPort sourcePort && input is ElementPort targetPort)
        {
            // …rozgałęzienie, gdy trzeba…
            EnsureBranchForFanOut(previous);
            // …źródło…
            Element currentSource = OutputSource(_diagram.FindByName(previous.Name)!);
            // …łączymy.
            _diagram = _diagram.Connect(currentSource.Ports().Single(port => port.Reference.Direction == PortDirection.Output).Reference, targetPort.Reference);
        }

        // Łańcuch wywołań.
        return this;
    }

    // Pierwsze wolne wejście elementu.
    private ElementPort? FindFreeInput(Element element)
    {
        // Dla każdego portu…
        foreach (ElementPort port in element.Ports())
        {
            // …wejście bez przewodu…
            if (port.Reference.Direction == PortDirection.Input && _diagram.IncomingWire(port.Reference) is null)
            {
                // …zwracamy.
                return port;
            }
        }

        // Brak.
        return null;
    }

    // Pierwszy port o danym kierunku.
    private static ElementPort? FindPort(Element element, PortDirection direction)
    {
        // Dla każdego portu…
        foreach (ElementPort port in element.Ports())
        {
            // …kierunek się zgadza…
            if (port.Reference.Direction == direction)
            {
                // …zwracamy.
                return port;
            }
        }

        // Brak.
        return null;
    }

    // Wstawia rozgałęzienie, gdy wyjście ma już przewód.
    private void EnsureBranchForFanOut(Element source)
    {
        // Rozgałęzienie…
        if (source is BranchElement)
        {
            // …nic.
            return;
        }

        // Przewody z wyjścia.
        ImmutableArray<Wire> existing = _diagram.OutgoingWires(PortRef.Out(source.Id));
        // Brak…
        if (existing.IsEmpty)
        {
            // …nic.
            return;
        }

        // Już idzie do rozgałęzienia…
        if (existing.Length == 1 && _diagram.Elements.First(element => element.Id == existing[0].To.ElementId) is BranchElement)
        {
            // …nic.
            return;
        }

        // Nowe rozgałęzienie.
        BranchElement branch = new("", Naming.NextBranchName(_diagram), source.Position);
        // Wstawiamy za źródłem.
        _diagram = _diagram.AddElementAfter(branch, source.Id);
        // Z nadanym id.
        branch = (BranchElement)_diagram.FindByName(branch.Name)!;
        // Dla każdego starego przewodu…
        foreach (Wire wire in existing)
        {
            // …odłączamy.
            _diagram = _diagram.Disconnect(wire.Id);
        }

        // Źródło do rozgałęzienia.
        _diagram = _diagram.Connect(PortRef.Out(source.Id), PortRef.In(branch.Id));
        // Dla każdego starego celu…
        foreach (Wire wire in existing)
        {
            // …z rozgałęzienia.
            _diagram = _diagram.Connect(PortRef.Out(branch.Id), wire.To);
        }
    }

    // Źródło sygnału: rozgałęzienie za elementem, jeśli jest.
    private Element OutputSource(Element source)
    {
        // Pierwszy przewód z wyjścia.
        Wire? wire = _diagram.OutgoingWires(PortRef.Out(source.Id)).FirstOrDefault();
        // Idzie do rozgałęzienia: ono, inaczej element.
        return wire is not null && _diagram.Elements.First(element => element.Id == wire.To.ElementId) is BranchElement branch
            ? branch
            : source;
    }

    // Następna wolna strona wejścia sumatora.
    private static Side NextSumInputSide(SumElement sum)
    {
        // Kolejność: dół, góra, prawo, lewo.
        Side[] preference = [Side.Bottom, Side.Top, Side.Right, Side.Left];
        // Dla każdej strony…
        foreach (Side side in preference)
        {
            // …wolna…
            if (!sum.Inputs.Any(input => input.Side == side))
            {
                // …zwracamy.
                return side;
            }
        }

        // Wszystkie zajęte: błąd.
        throw new DiagramException($"Sumator „{sum.Name}” ma już cztery strony wejścia.");
    }
}
