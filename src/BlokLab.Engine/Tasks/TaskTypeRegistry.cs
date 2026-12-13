using System.Collections.Immutable;

namespace BlokLab.Engine.Tasks;

/// <summary>The list of task types the program knows, in the order of showing; a new type is added by listing it in <see cref="Default"/>.</summary>
public sealed class TaskTypeRegistry
{
    /// <summary>A registry of the given types.</summary>
    /// <exception cref="ArgumentException">Two types share an identifier, or an identifier is empty or has capitals or spaces.</exception>
    public TaskTypeRegistry(IEnumerable<ITaskType> types)
    {
        ArgumentNullException.ThrowIfNull(types);
        Types = [.. types];
        HashSet<string> seen = [];
        foreach (ITaskType type in Types)
        {
            if (string.IsNullOrEmpty(type.Id) || type.Id.Any(c => char.IsWhiteSpace(c) || char.IsUpper(c)))
            {
                throw new ArgumentException($"Identyfikator typu zadania „{type.Id}” musi być niepusty, małymi literami i bez spacji.", nameof(types));
            }

            if (!seen.Add(type.Id))
            {
                throw new ArgumentException($"Typ zadania „{type.Id}” jest zarejestrowany dwa razy.", nameof(types));
            }
        }
    }

    /// <summary>The types the program ships with (block diagram, stability, steady-state error, time response, partial fractions, frequency characteristics).</summary>
    public static TaskTypeRegistry Default { get; } = new([new BlockDiagramTaskType(), new StabilityTaskType(), new SteadyStateTaskType(), new ResponseTaskType(), new PartialFractionsTaskType(), new FrequencyTaskType(), new StateSpaceTaskType(), new CircuitTaskType()]);

    /// <summary>All types in the order of registration.</summary>
    public ImmutableArray<ITaskType> Types { get; }

    /// <summary>The type with this identifier, or null.</summary>
    public ITaskType? Find(string id) => Types.FirstOrDefault(type => type.Id == id);
}
