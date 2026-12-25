// Biblioteka niezmiennych tablic.
using System.Collections.Immutable;

// Przestrzeń nazw typów zadań.
namespace BlokLab.Engine.Tasks;

/// <summary>The list of task types the program knows, in the order of showing; a new type is added by listing it in <see cref="Default"/>.</summary>
// Rejestr typów zadań (lista obiektów ITaskType).
public sealed class TaskTypeRegistry
{
    /// <summary>A registry of the given types.</summary>
    /// <exception cref="ArgumentException">Two types share an identifier, or an identifier is empty or has capitals or spaces.</exception>
    // Tworzy rejestr i sprawdza identyfikatory.
    public TaskTypeRegistry(IEnumerable<ITaskType> types)
    {
        // Typy muszą być podane.
        ArgumentNullException.ThrowIfNull(types);
        // Kopia listy.
        Types = [.. types];
        // Widziane identyfikatory.
        HashSet<string> seen = [];
        // Każdy typ.
        foreach (ITaskType type in Types)
        {
            // Identyfikator: niepusty, małe litery, bez spacji.
            if (string.IsNullOrEmpty(type.Id) || type.Id.Any(c => char.IsWhiteSpace(c) || char.IsUpper(c)))
            {
                // Błąd programu.
                throw new ArgumentException($"Identyfikator typu zadania „{type.Id}” musi być niepusty, małymi literami i bez spacji.", nameof(types));
            }

            // Identyfikator powtórzony.
            if (!seen.Add(type.Id))
            {
                // Błąd programu.
                throw new ArgumentException($"Typ zadania „{type.Id}” jest zarejestrowany dwa razy.", nameof(types));
            }
        }
    }

    /// <summary>The types the program ships with (block diagram, stability, steady-state error, time response, partial fractions, frequency characteristics).</summary>
    // Rejestr ze wszystkimi typami.
    public static TaskTypeRegistry Default { get; } = new([new BlockDiagramTaskType(), new StabilityTaskType(), new SteadyStateTaskType(), new ResponseTaskType(), new PartialFractionsTaskType(), new FrequencyTaskType(), new StateSpaceTaskType(), new CircuitTaskType(), new ElectricalCircuitTaskType()]);

    /// <summary>All types in the order of registration.</summary>
    // Typy.
    public ImmutableArray<ITaskType> Types { get; }

    /// <summary>The type with this identifier, or null.</summary>
    // Typ o identyfikatorze.
    public ITaskType? Find(string id) => Types.FirstOrDefault(type => type.Id == id);
}
