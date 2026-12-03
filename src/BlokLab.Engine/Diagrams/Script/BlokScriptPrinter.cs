using BlokLab.Engine.Diagrams;

namespace BlokLab.Engine.Diagrams.Script;

/// <summary>Writes diagrams as deterministic canonical BlokScript.</summary>
public static class BlokScriptPrinter
{
    /// <summary>Prints declarations, each connection, values and expected transfers in stable order.</summary>
    public static string Print(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        List<string> lines = [];
        if (!string.IsNullOrWhiteSpace(diagram.Title))
        {
            lines.Add($"tytuł: {diagram.Title.Trim()}");
        }

        AddDeclaration("wejścia", diagram.Elements.OfType<InputElement>().Select(element => element.Name));
        AddDeclaration("wyjścia", diagram.Elements.OfType<OutputElement>().Select(element => element.Name));
        AddDeclaration("sumatory", diagram.Elements.OfType<SumElement>().Select(element => element.Name));
        AddDeclaration("węzły", diagram.Elements.OfType<BranchElement>().Select(element => element.Name));
        AddDeclaration("bloki", diagram.Elements.OfType<BlockElement>().Select(element => element.Name));

        foreach (Wire wire in diagram.Wires)
        {
            Element source = diagram.Elements.First(element => element.Id == wire.From.ElementId);
            Element target = diagram.Elements.First(element => element.Id == wire.To.ElementId);
            string sign = target is SumElement sum && sum.Inputs[wire.To.Index].Sign == Sign.Minus ? "-" : "";
            lines.Add($"{source.Name} -> {sign}{target.Name}");
        }

        foreach (BlockElement block in diagram.Elements.OfType<BlockElement>().Where(block => block.Value is not null))
        {
            lines.Add($"{block.Name} = {block.Value}");
        }

        foreach ((string name, string expression) in diagram.Values.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            lines.Add($"{name} = {expression}");
        }

        foreach (DiagramExpectation expectation in diagram.Expectations)
        {
            lines.Add($"oczekiwane {expectation.OutputName}/{expectation.InputName} = {expectation.Expression}");
        }

        return string.Join('\n', lines);

        void AddDeclaration(string keyword, IEnumerable<string> names)
        {
            string[] declared = [.. names];
            if (declared.Length > 0)
            {
                lines.Add($"{keyword}: {string.Join(", ", declared)}");
            }
        }
    }
}
