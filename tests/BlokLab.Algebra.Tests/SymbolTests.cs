namespace BlokLab.Algebra.Tests;

public class SymbolTests
{
    [Theory]
    [InlineData("G1", 'G', 1, null)]
    [InlineData("H12", 'H', 12, null)]
    [InlineData("K", 'K', null, null)]
    [InlineData("G_c", 'G', null, "c")]
    [InlineData("K_p", 'K', null, "p")]
    [InlineData("ω_n", 'ω', null, "n")]
    [InlineData("G_z1", 'G', null, "z1")]
    [InlineData("G1_a2", 'G', 1, "a2")]
    [InlineData("T", 'T', null, null)]
    [InlineData("s", 's', null, null)]
    [InlineData("Ω", 'Ω', null, null)]
    [InlineData("G007", 'G', 7, null)]
    [InlineData("K_ωn", 'K', null, "ωn")]
    public void Constructor_ValidName_SplitsIntoParts(string name, char letter, int? number, string? subscript)
    {
        var symbol = new Symbol(name);

        Assert.Equal(name, symbol.Name);
        Assert.Equal(letter, symbol.Letter);
        Assert.Equal(number, symbol.Number);
        Assert.Equal(subscript, symbol.Subscript);
        Assert.Equal(name, symbol.ToString());
    }

    [Theory]
    [InlineData("Gp", "G_p")]
    [InlineData("1G", "zaczynać się literą")]
    [InlineData("G_", "musi stać indeks")]
    [InlineData("", "nie może być pusta")]
    [InlineData("   ", "nie może być pusta")]
    [InlineData("G1p", "G1_p")]
    [InlineData("G-1", "niedozwolony znak „-”")]
    [InlineData("G 1", "niedozwolony znak „ ”")]
    [InlineData("G_p-", "tylko litery i cyfry")]
    [InlineData("G__p", "tylko litery i cyfry")]
    [InlineData("ąb", "zaczynać się literą")]
    [InlineData("_G", "zaczynać się literą")]
    [InlineData("G1234567890", "za długi")]
    [InlineData("G٣", "niedozwolony znak")]
    public void TryCreate_InvalidName_ReturnsPolishMessage(string name, string expectedFragment)
    {
        Assert.False(Symbol.TryCreate(name, out Symbol? symbol, out string? error));

        Assert.Null(symbol);
        Assert.Contains(expectedFragment, error);
    }

    [Fact]
    public void TryCreate_Null_ReturnsMessage()
    {
        Assert.False(Symbol.TryCreate(null, out _, out string? error));
        Assert.Contains("nie może być pusta", error);
    }

    [Fact]
    public void Constructor_InvalidName_ThrowsWithSameMessage()
    {
        Symbol.TryCreate("Gp", out _, out string? expected);

        var exception = Assert.Throws<ArgumentException>(() => new Symbol("Gp"));

        Assert.StartsWith(expected!, exception.Message);
        Assert.Equal("name", exception.ParamName);
    }

    [Fact]
    public void TryCreate_ValidName_ReturnsSymbol()
    {
        Assert.True(Symbol.TryCreate("K_p", out Symbol? symbol, out string? error));

        Assert.Equal(new Symbol("K_p"), symbol);
        Assert.Null(error);
    }

    [Fact]
    public void LaplaceSymbol_IsNamedS()
    {
        Assert.Equal("s", Symbol.S.Name);
        Assert.Equal(new Symbol("s"), Symbol.S);
    }

    [Fact]
    public void Equality_SameName_EqualWithEqualHash()
    {
        Assert.Equal(new Symbol("G1"), new Symbol("G1"));
        Assert.Equal(new Symbol("G1").GetHashCode(), new Symbol("G1").GetHashCode());
        Assert.NotEqual(new Symbol("G1"), new Symbol("G01"));
        Assert.NotEqual(new Symbol("K"), new Symbol("k"));
    }

    [Fact]
    public void Order_ExampleFromPlan_SortsAsInMath()
    {
        List<Symbol> symbols = Symbols("s", "H1", "G10", "K_p", "G2", "K", "ω_n", "A");

        symbols.Sort(SymbolOrder.Comparer);

        Assert.Equal(Symbols("G2", "G10", "H1", "A", "K", "K_p", "ω_n", "s"), symbols);
    }

    [Theory]
    [InlineData("G9", "H1")]
    [InlineData("H99", "A")]
    [InlineData("A", "B")]
    [InlineData("Z", "α")]
    [InlineData("α", "ω")]
    [InlineData("ω_n", "s")]
    [InlineData("ζ", "s")]
    [InlineData("G2", "G10")]
    [InlineData("K", "K1")]
    [InlineData("K", "K_p")]
    [InlineData("K1", "K_p")]
    [InlineData("K9", "K_a")]
    [InlineData("G_z2", "G_z10")]
    [InlineData("G_a", "G_b")]
    [InlineData("K_p", "K_p1")]
    [InlineData("G", "g")]
    [InlineData("g", "H")]
    [InlineData("T", "t")]
    [InlineData("Ω", "ω")]
    [InlineData("G01", "G1")]
    [InlineData("G_z01", "G_z1")]
    public void Order_PairsFromRules_FirstComesBeforeSecond(string first, string second)
    {
        var a = new Symbol(first);
        var b = new Symbol(second);

        Assert.True(SymbolOrder.Comparer.Compare(a, b) < 0, $"{first} should come before {second}");
        Assert.True(SymbolOrder.Comparer.Compare(b, a) > 0, $"{second} should come after {first}");
    }

    [Fact]
    public void Order_RandomNames_IsTotalAndConsistent()
    {
        Property.ForAll(20261205, 500, r => (A: RandomSymbol(r), B: RandomSymbol(r), C: RandomSymbol(r)), c => c.A.Name.Length + c.B.Name.Length + c.C.Name.Length, c =>
        {
            IComparer<Symbol> order = SymbolOrder.Comparer;
            int ab = Math.Sign(order.Compare(c.A, c.B));

            // Antisymmetric, and zero only for equal symbols (a total order on names).
            Assert.Equal(-ab, Math.Sign(order.Compare(c.B, c.A)));
            Assert.Equal(c.A == c.B, ab == 0);

            // Transitive.
            if (ab <= 0 && order.Compare(c.B, c.C) <= 0)
            {
                Assert.True(order.Compare(c.A, c.C) <= 0, $"{c.A} <= {c.B} <= {c.C} but not {c.A} <= {c.C}");
            }
        });
    }

    [Fact]
    public void Order_SortingShuffledList_IsDeterministic()
    {
        List<Symbol> expected = Symbols("G1", "G2", "G10", "G_z1", "G_z2", "H1", "H2", "K", "K_p", "T", "ω_n", "s");
        var random = new Random(7);

        for (int i = 0; i < 20; i++)
        {
            List<Symbol> shuffled = [.. expected.OrderBy(_ => random.Next())];
            shuffled.Sort(SymbolOrder.Comparer);
            Assert.Equal(expected, shuffled);
        }
    }

    private static List<Symbol> Symbols(params string[] names) => [.. names.Select(n => new Symbol(n))];

    private static Symbol RandomSymbol(Random random)
    {
        const string Letters = "GHKTabgshαωΩ";
        string name = Letters[random.Next(Letters.Length)].ToString();
        if (random.Next(2) == 0)
        {
            name += random.Next(0, 12).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        if (random.Next(3) == 0)
        {
            name += "_" + "zpn"[random.Next(3)] + (random.Next(2) == 0 ? random.Next(0, 12).ToString(System.Globalization.CultureInfo.InvariantCulture) : "");
        }

        return new Symbol(name);
    }
}
