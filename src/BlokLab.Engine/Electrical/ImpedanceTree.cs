// Biblioteki: kolekcje niezmienne i algebra.
using System.Collections.Immutable;
using BlokLab.Algebra;

// Przestrzeń nazw działu elektrycznego.
namespace BlokLab.Engine.Electrical;

/// <summary>
/// A two-terminal network of passive parts written as series and parallel connections (ELE-004). The tree has a direction:
/// from its first terminal to the second; a series connection lists its items in that direction.
/// </summary>
// Drzewo połączeń szeregowych i równoległych (dwójnik z kierunkiem od pierwszego zacisku do drugiego).
public abstract record ImpedanceTree
{
    // Konstruktor chroniony: tylko trzy rodzaje węzłów drzewa.
    private protected ImpedanceTree()
    {
    }

    /// <summary>The impedance of the network.</summary>
    // Impedancja dwójnika.
    public abstract RationalFunction Impedance { get; }

    /// <summary>The same network seen from the other terminal.</summary>
    // Ten sam dwójnik oglądany od drugiego zacisku.
    public abstract ImpedanceTree Flip();

    /// <summary>The parts of the network, in order.</summary>
    // Elementy dwójnika w kolejności.
    public abstract IEnumerable<PassivePart> Parts();

    /// <summary>A single part; <see cref="Reversed"/> when its plus terminal is at the second terminal of the tree.</summary>
    // Pojedynczy element; Reversed, gdy jego plus leży przy drugim zacisku drzewa.
    public sealed record Leaf(PassivePart Part, bool Reversed = false) : ImpedanceTree
    {
        /// <inheritdoc/>
        // Impedancja elementu.
        public override RationalFunction Impedance => Part.Impedance;

        /// <inheritdoc/>
        // Odwrócenie zmienia tylko kierunek elementu.
        public override ImpedanceTree Flip() => this with { Reversed = !Reversed };

        /// <inheritdoc/>
        // Sam element.
        public override IEnumerable<PassivePart> Parts() => [Part];
    }

    /// <summary>A series connection: the items from the first terminal to the second (at least two, none of them series).</summary>
    // Połączenie szeregowe: elementy od pierwszego zacisku do drugiego.
    public sealed record Series(ImmutableArray<ImpedanceTree> Items) : ImpedanceTree
    {
        /// <inheritdoc/>
        // Impedancje szeregowe się dodają.
        public override RationalFunction Impedance => Items.Aggregate(RationalFunction.Zero, (sum, item) => sum + item.Impedance);

        /// <inheritdoc/>
        // Odwrócenie: odwrotna kolejność i odwrócone elementy.
        public override ImpedanceTree Flip() => new Series([.. Items.Reverse().Select(item => item.Flip())]);

        /// <inheritdoc/>
        // Elementy wszystkich części.
        public override IEnumerable<PassivePart> Parts() => Items.SelectMany(item => item.Parts());
    }

    /// <summary>A parallel connection (at least two items, none of them parallel).</summary>
    // Połączenie równoległe.
    public sealed record Parallel(ImmutableArray<ImpedanceTree> Items) : ImpedanceTree
    {
        /// <inheritdoc/>
        // Admitancje równoległe się dodają: Z = 1/Σ(1/Zₖ).
        public override RationalFunction Impedance => Items.Aggregate(RationalFunction.Zero, (sum, item) => sum + item.Impedance.Inverse()).Inverse();

        /// <inheritdoc/>
        // Odwrócenie każdej gałęzi.
        public override ImpedanceTree Flip() => new Parallel([.. Items.Select(item => item.Flip())]);

        /// <inheritdoc/>
        // Elementy wszystkich gałęzi.
        public override IEnumerable<PassivePart> Parts() => Items.SelectMany(item => item.Parts());
    }

    /// <summary>A series connection of two networks, flattened.</summary>
    // Łączy dwa dwójniki szeregowo (bez zagnieżdżania szeregu w szeregu).
    public static ImpedanceTree InSeries(ImpedanceTree first, ImpedanceTree second) =>
        new Series([.. ItemsOf<Series>(first, tree => tree.Items), .. ItemsOf<Series>(second, tree => tree.Items)]);

    /// <summary>A parallel connection of two networks, flattened.</summary>
    // Łączy dwa dwójniki równolegle (bez zagnieżdżania).
    public static ImpedanceTree InParallel(ImpedanceTree first, ImpedanceTree second) =>
        new Parallel([.. ItemsOf<Parallel>(first, tree => tree.Items), .. ItemsOf<Parallel>(second, tree => tree.Items)]);

    // Elementy połączenia tego samego rodzaju albo sam dwójnik.
    private static IEnumerable<ImpedanceTree> ItemsOf<T>(ImpedanceTree tree, Func<T, ImmutableArray<ImpedanceTree>> items)
        where T : ImpedanceTree => tree is T same ? items(same) : [tree];
}
