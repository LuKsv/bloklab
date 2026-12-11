namespace BlokLab.Engine.Tasks;

/// <summary>
/// One kind of control systems task (block diagram, stability, steady-state error…). The window, the solution panel, the
/// formulas, the export and the sharing are common; a type only says what it is called and how its input becomes solutions.
/// </summary>
public interface ITaskType
{
    /// <summary>A short stable identifier written in files and links, in lower case without spaces (e.g. <c>schemat</c>).</summary>
    string Id { get; }

    /// <summary>The name shown to the student (Polish).</summary>
    string Name { get; }

    /// <summary>One sentence about what the type solves (Polish).</summary>
    string Description { get; }

    /// <summary>The name of the icon (a file of the icon set without the extension).</summary>
    string IconName { get; }

    /// <summary>The route of the type's page, starting with a slash.</summary>
    string Route { get; }

    /// <summary>A sample input in the type's own text format, shown in the window and used by the example button.</summary>
    string Example { get; }

    /// <summary>Solves the task written in the type's own text format; mistakes in the text come back as messages, not as exceptions.</summary>
    TaskResult Solve(string input);
}
