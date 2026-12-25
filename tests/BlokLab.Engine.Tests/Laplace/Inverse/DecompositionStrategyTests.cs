using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Numeric;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Tests.Laplace.Inverse;

/// <summary>The choice of the method of the inverse transform as in the classes (docs/MATH.md §12.8, docs/STYL.md, LTR-022).</summary>
public sealed class DecompositionStrategyTests
{
    private static RationalFunction R(string text) => BlockValues.Parse(text);

    // Typical functions of „znajdź oryginał”: the method, the rule of docs/MATH.md §12.8 and the table entry.
    public static TheoryData<string, InverseMethod, int, int?> Typical() => new()
    {
        { "1/(s+3)", InverseMethod.Table, 1, 5 },
        { "5/(s+2)^2", InverseMethod.Table, 1, 6 },
        { "4/s", InverseMethod.Table, 1, 2 },
        { "2/s^2", InverseMethod.Table, 1, 3 },
        { "6/s^4", InverseMethod.Table, 1, 4 },
        { "3/(2*s+1)", InverseMethod.Table, 1, 5 },
        { "2/(s^2+4)", InverseMethod.Table, 1, 7 },
        { "3*s/(s^2+9)", InverseMethod.Table, 1, 8 },
        { "(s+4)/(s^2+4*s+13)", InverseMethod.CompletingSquare, 2, null },
        { "(s+2)/(s^2+4*s+13)", InverseMethod.CompletingSquare, 2, null },
        { "(2*s+3)/(s^2+4)", InverseMethod.CompletingSquare, 2, null },
        { "1/((s+1)*(s+2))", InverseMethod.Residues, 3, null },
        { "(2*s+12)/(s+2)^2", InverseMethod.Residues, 3, null },
        { "1/(s^2*(s+1)^3)", InverseMethod.Residues, 3, null },
        { "1/(s^2-2)", InverseMethod.Residues, 3, null },
        { "(s^2+2)/(s*(s+1))", InverseMethod.Residues, 3, null },
        { "(s^3+2)/(s*(s+1))", InverseMethod.Residues, 3, null },
        { "1/(s*(s^2+4*s+13))", InverseMethod.Residues, 5, null },
        { "1/((s+1)*(s^2+1))", InverseMethod.Residues, 5, null },
        { "1/(s^2+1)^2", InverseMethod.CompletingSquare, 5, null },
        { "1/(s^3+s+1)", InverseMethod.Approximate, 6, null },
    };

    [Theory]
    [MemberData(nameof(Typical))]
    public void TypicalFunctions_GetTheMethodOfTheClasses(string function, InverseMethod method, int rule, int? entry)
    {
        DecompositionChoice choice = DecompositionStrategy.Choose(R(function));
        Assert.Equal(method, choice.Method);
        Assert.Equal(rule, choice.Rule);
        Assert.Equal(entry, choice.TableEntry);
        Assert.True(char.IsUpper(choice.Reason[0]), choice.Reason);
        Assert.DoesNotContain(choice.Method, choice.Alternatives);
    }

    [Theory]
    [MemberData(nameof(Typical))]
    public void TheChosenMethodAndEveryAlternative_Work(string function, InverseMethod method, int rule, int? entry)
    {
        _ = (method, rule, entry);
        DecompositionChoice choice = DecompositionStrategy.Choose(R(function));
        foreach (InverseMethod each in choice.Alternatives.Prepend(choice.Method))
        {
            Assert.True(Explain(each, R(function), out string? message), $"{function}, {each}: {message}");
        }
    }

    [Fact]
    public void Task1_UsesTheResidues()
    {
        DecompositionChoice choice = DecompositionStrategy.Choose(R("2/(s^2*(3*s+1))"));
        Assert.Equal((InverseMethod.Residues, 3), (choice.Method, choice.Rule));
        Assert.Contains("zadaniach 1–2", choice.Reason, StringComparison.Ordinal);
        Assert.Contains(InverseMethod.PartialFractions, choice.Alternatives);
    }

    [Fact]
    public void Task2_UsesTheResidues()
    {
        DecompositionChoice choice = DecompositionStrategy.Choose(R("2/((s+2)*(s-3)^2)"));
        Assert.Equal((InverseMethod.Residues, 3), (choice.Method, choice.Rule));
    }

    [Fact]
    public void Task3_TakesBothPartsFromTheTable()
    {
        // ½(z′ + z) = e^(−t), z(0⁺) = 2: Z(s) = 2/(s + 1) + 2/(s + 1)².
        Assert.Collection(DecompositionStrategy.ChooseParts([R("2/(s+1)"), R("2/(s+1)^2")]),
            part => Assert.Equal((InverseMethod.Table, (int?)5), (part.Method, part.TableEntry)),
            part => Assert.Equal((InverseMethod.Table, (int?)6), (part.Method, part.TableEntry)));
    }

    [Fact]
    public void Task4_InvertsEveryPartOnItsOwn()
    {
        // 3x′ + e^(−t) + x = 4, x(0⁺) = 1: X(s) = 3/(3s + 1) + 4/(s(3s + 1)) − 1/((s + 1)(3s + 1)).
        Assert.Collection(DecompositionStrategy.ChooseParts([R("3/(3*s+1)"), R("4/(s*(3*s+1))"), R("-1/((s+1)*(3*s+1))")]),
            part => Assert.Equal((InverseMethod.Table, (int?)5), (part.Method, part.TableEntry)),
            part => Assert.Equal((InverseMethod.PartialFractions, 4), (part.Method, part.Rule)),
            part => Assert.Equal((InverseMethod.PartialFractions, 4), (part.Method, part.Rule)));
    }

    [Fact]
    public void Task5_RewritesTheNumeratorUnderTheDenominator()
    {
        // v″ + 4v′ + 4v = 0, v(0⁺) = 2, v′(0⁺) = 4: V(s) = (2s + 12)/(s + 2)² = 2/(s + 2) + 8/(s + 2)².
        DecompositionChoice choice = DecompositionStrategy.Choose(R("(2*s+12)/(s+2)^2"), LaplaceTaskKind.DifferentialEquation);
        Assert.Equal((InverseMethod.PartialFractions, 4), (choice.Method, choice.Rule));
        Assert.Contains("licznik przepisujemy pod mianownik", choice.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Task6_CompletesTheSquare()
    {
        // y″ + 4y′ + 13y = 0, y(0⁺) = 1, y′(0⁺) = 0: Y(s) = (s + 4)/(s² + 4s + 13).
        DecompositionChoice choice = DecompositionStrategy.Choose(R("(s+4)/(s^2+4*s+13)"), LaplaceTaskKind.DifferentialEquation);
        Assert.Equal((InverseMethod.CompletingSquare, 2), (choice.Method, choice.Rule));
        Assert.Contains("Δ < 0", choice.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void InAnEquation_ComplexPairsOfAHigherDegree_GoThroughQuadraticFactors()
    {
        DecompositionChoice choice = DecompositionStrategy.Choose(R("1/(s*(s^2+4*s+13))"), LaplaceTaskKind.DifferentialEquation);
        Assert.Equal((InverseMethod.CompletingSquare, 5), (choice.Method, choice.Rule));
        Assert.Contains(InverseMethod.Residues, choice.Alternatives);
    }

    [Fact]
    public void AnImproperFunction_SaysThatItIsDividedFirst()
    {
        Assert.StartsWith("Stopień licznika nie jest mniejszy", DecompositionStrategy.Choose(R("(s^2+2)/(s*(s+1))")).Reason, StringComparison.Ordinal);
        Assert.Equal((InverseMethod.Table, (int?)1), (DecompositionStrategy.Choose(R("s^2+1")).Method, DecompositionStrategy.Choose(R("s^2+1")).TableEntry));
    }

    [Fact]
    public void Parameters_InTheNumeratorOnly_AreAConstant()
    {
        Assert.Equal((InverseMethod.Table, (int?)5), (DecompositionStrategy.Choose(R("K/(s+2)")).Method, DecompositionStrategy.Choose(R("K/(s+2)")).TableEntry));
        DecompositionChoice poles = DecompositionStrategy.Choose(R("1/(s+a)"));
        Assert.Equal(InverseMethod.PartialFractions, poles.Method);
        Assert.Contains("parametrów", poles.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void TheRules_AreTheListOfTheDocument()
    {
        string math = File.ReadAllText(RepositoryFiles.PathOf("docs/MATH.md")).Replace("\r\n", "\n", StringComparison.Ordinal);
        int start = math.IndexOf("### 12.8", StringComparison.Ordinal);
        int end = math.IndexOf("### 12.9", start, StringComparison.Ordinal);
        string[] rules = [.. math[start..end].Split('\n').Where(line => line.Length > 2 && char.IsDigit(line[0]) && line[1] == '.')];
        Assert.Equal(DecompositionStrategy.RuleNames.Length, rules.Length);
        for (int i = 0; i < rules.Length; i++)
        {
            Assert.StartsWith($"{i + 1}. ", rules[i], StringComparison.Ordinal);
            Assert.Contains(DecompositionStrategy.RuleNames[i], rules[i], StringComparison.Ordinal);
        }

        Assert.Contains("DecompositionStrategy", math[start..end], StringComparison.Ordinal);
    }

    private static bool Explain(InverseMethod method, RationalFunction function, out string? message)
    {
        Solution? solution;
        bool done = method switch
        {
            InverseMethod.Residues => ResidueInverse.TryExplain(function, out solution, out message),
            InverseMethod.Approximate => ApproximateInverse.TryExplain(function, out solution, out message),
            _ => CompletingSquare.TryExplain(function, out solution, out message),
        };
        return done && solution is not null;
    }
}
