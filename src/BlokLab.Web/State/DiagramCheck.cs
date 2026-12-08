using BlokLab.Editing;
using System.Collections.Immutable;
using BlokLab.Engine.Diagrams;

namespace BlokLab.Web.State;

/// <summary>Validation of the edited diagram for the canvas, the status bar and the solve button.</summary>
/// <param name="Issues">Errors first, then warnings; empty for an empty diagram.</param>
/// <param name="UnconnectedPorts">Ports without a wire.</param>
/// <param name="IsEmpty">Whether the diagram has no elements.</param>
public sealed record DiagramCheck(ImmutableArray<Issue> Issues, ImmutableHashSet<PortRef> UnconnectedPorts, bool IsEmpty)
{
    /// <summary>Validates <paramref name="diagram"/>.</summary>
    public static DiagramCheck Of(Diagram diagram)
    {
        ArgumentNullException.ThrowIfNull(diagram);
        if (diagram.Elements.IsEmpty)
        {
            return new DiagramCheck([], [], IsEmpty: true);
        }

        ImmutableArray<Issue> issues = [.. DiagramValidator.Validate(diagram)
            .Select((issue, index) => (issue, index))
            .OrderBy(item => item.issue.Severity == IssueSeverity.Error ? 0 : 1)
            .ThenBy(item => item.index)
            .Select(item => item.issue)];
        ImmutableHashSet<PortRef> unconnected = [.. diagram.Elements
            .SelectMany(element => element.Ports())
            .Select(port => port.Reference)
            .Where(port => port.Direction == PortDirection.Input
                ? diagram.IncomingWire(port) is null
                : diagram.OutgoingWires(port).IsEmpty)];
        return new DiagramCheck(issues, unconnected, IsEmpty: false);
    }

    /// <summary>Number of errors (warnings do not block solving).</summary>
    public int ErrorCount => Issues.Count(issue => issue.Severity == IssueSeverity.Error);

    /// <summary>Whether the diagram can be solved.</summary>
    public bool CanSolve => !IsEmpty && ErrorCount == 0;

    /// <summary>Why solving is not possible, or null when it is.</summary>
    public string? SolveBlockedReason => IsEmpty
        ? Ui.EditorSolveNeedsDiagram
        : ErrorCount > 0
            ? string.Format(Ui.EditorSolveBlocked, ErrorCount, Issues.First(issue => issue.Severity == IssueSeverity.Error).Message)
            : null;
}
