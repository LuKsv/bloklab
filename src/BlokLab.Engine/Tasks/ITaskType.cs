// Przestrzeń nazw typów zadań.
namespace BlokLab.Engine.Tasks;

/// <summary>
/// One kind of control systems task (block diagram, stability, steady-state error…). The window, the solution panel, the
/// formulas, the export and the sharing are common; a type only says what it is called and how its input becomes solutions.
/// </summary>
// Interfejs typu zadania: każdy typ ma nazwę, przykład i metodę Solve (polimorfizm).
public interface ITaskType
{
    /// <summary>A short stable identifier written in files and links, in lower case without spaces (e.g. <c>schemat</c>).</summary>
    // Identyfikator typu.
    string Id { get; }

    /// <summary>The name shown to the student (Polish).</summary>
    // Nazwa typu.
    string Name { get; }

    /// <summary>One sentence about what the type solves (Polish).</summary>
    // Opis typu.
    string Description { get; }

    /// <summary>The name of the icon (a file of the icon set without the extension).</summary>
    // Nazwa ikony.
    string IconName { get; }

    /// <summary>The route of the type's page, starting with a slash.</summary>
    // Adres strony.
    string Route { get; }

    /// <summary>A sample input in the type's own text format, shown in the window and used by the example button.</summary>
    // Przykładowe dane.
    string Example { get; }

    /// <summary>Solves the task written in the type's own text format; mistakes in the text come back as messages, not as exceptions.</summary>
    // Rozwiązuje zadanie z tekstu.
    TaskResult Solve(string input);
}
