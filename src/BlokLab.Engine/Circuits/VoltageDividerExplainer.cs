using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

namespace BlokLab.Engine.Circuits;

/// <summary>
/// Explains the transfer function of a voltage divider <c>U_wy/U_we = Z₂/(Z₁ + Z₂)</c>, where Z₁ is the series arm and Z₂ the shunt arm
/// (the output voltage is taken across Z₂). Each arm may be built of resistors, inductors and capacitors in series and in parallel.
/// The result is checked a second way, through admittances: <c>Y₁/(Y₁ + Y₂)</c> with <c>Y = 1/Z</c>.
/// </summary>
public static class VoltageDividerExplainer
{
    /// <summary>The solution with the impedances of the elements, of both arms, and the divider formula.</summary>
    /// <exception cref="ArgumentException">Two elements share a name, an impedance is not defined, or <c>Z₁ + Z₂</c> is zero. The message is in Polish.</exception>
    public static Solution Explain(CircuitElement series, CircuitElement shunt)
    {
        ArgumentNullException.ThrowIfNull(series);
        ArgumentNullException.ThrowIfNull(shunt);
        List<CircuitElement> leaves = [];
        Collect(series, leaves);
        Collect(shunt, leaves);
        string[] names = [.. leaves.Select(LeafName)];
        string? duplicate = names.GroupBy(name => name, StringComparer.Ordinal).FirstOrDefault(group => group.Count() > 1)?.Key;
        if (duplicate is not null)
        {
            throw new ArgumentException($"Dwa elementy mają nazwę „{duplicate}”. Nadaj każdemu elementowi inną nazwę.");
        }

        RationalFunction z1 = series.Impedance;
        RationalFunction z2 = shunt.Impedance;
        RationalFunction total = z1 + z2;
        if (total.IsZero)
        {
            throw new ArgumentException("Impedancje obu ramion sumują się do zera, więc dzielnik nie jest określony. Sprawdź połączenia i wartości.");
        }

        RationalFunction transfer = z2 / total;
        List<SolutionStep> steps = [];

        steps.Add(new SolutionStep(steps.Count + 1, "Impedancje elementów", "rlc.elements",
            new RichTextBuilder().AddText("W obwodzie operatorowym rezystor ma impedancję R, cewka sL, a kondensator 1/(sC).").Build(),
            [.. leaves.Select(LeafEquation)]));

        steps.Add(new SolutionStep(steps.Count + 1, "Impedancja ramienia szeregowego Z₁", "rlc.series-arm",
            new RichTextBuilder().AddText("Impedancje elementów połączonych szeregowo dodajemy, a równoległych łączymy wzorem Z₁·Z₂/(Z₁ + Z₂). Liczymy od wnętrza nawiasów.").Build(),
            ArmFormulas(series, "Z", "1")));

        steps.Add(new SolutionStep(steps.Count + 1, "Impedancja ramienia poprzecznego Z₂", "rlc.shunt-arm",
            new RichTextBuilder().AddText("To samo dla ramienia, na którym mierzymy napięcie wyjściowe.").Build(),
            ArmFormulas(shunt, "Z", "2")));

        MathNode z1Node = Wrap(DisplayBuilder.FromRational(z1));
        MathNode z2Node = Wrap(DisplayBuilder.FromRational(z2));
        MathNode ratio = new MathNode.Fraction(new MathNode.Symbol("U", "wy"), new MathNode.Symbol("U", "we"));
        MathNode pattern = new MathNode.Fraction(new MathNode.Symbol("Z", "2"), MathNode.SumOf(MathNode.Plus(new MathNode.Symbol("Z", "1")), MathNode.Plus(new MathNode.Symbol("Z", "2"))));
        MathNode substituted = new MathNode.Fraction(DisplayBuilder.FromRational(z2), MathNode.SumOf(MathNode.Plus(z1Node), MathNode.Plus(z2Node)));
        MathNode result = MathNode.EquationOf(ratio, DisplayBuilder.FromRational(transfer));
        steps.Add(new SolutionStep(steps.Count + 1, "Dzielnik napięcia", "rlc.divider",
            new RichTextBuilder().AddText("Przez oba ramiona płynie ten sam prąd I = U_we/(Z₁ + Z₂), a napięcie wyjściowe to U_wy = I·Z₂. Stąd transmitancja dzielnika.").Build(),
            [MathNode.EquationOf(ratio, pattern), MathNode.EquationOf(ratio, substituted), result]));

        List<string> verified = [];
        List<string> warnings = [];
        RationalFunction y1 = series.Admittance;
        RationalFunction y2 = shunt.Admittance;
        if (y1 / (y1 + y2) == transfer)
        {
            verified.Add("metoda admitancji: Y₁/(Y₁ + Y₂), gdzie Y = 1/Z");
        }
        else
        {
            warnings.Add("Wynik metody admitancji różni się od wyniku dzielnika impedancji. To błąd programu: zgłoś go razem z obwodem.");
        }

        return new Solution($"Dzielnik napięcia: {series.Describe()} oraz {shunt.Describe()}", "Impedancje operatorowe", steps, result, warnings, verified);
    }

    private static string LeafName(CircuitElement leaf) => leaf switch
    {
        Resistor resistor => resistor.Name,
        Inductor inductor => inductor.Name,
        Capacitor capacitor => capacitor.Name,
        _ => leaf.Describe(),
    };

    private static void Collect(CircuitElement element, List<CircuitElement> leaves)
    {
        switch (element)
        {
            case SeriesConnection series:
                Collect(series.Left, leaves);
                Collect(series.Right, leaves);
                break;
            case ParallelConnection parallel:
                Collect(parallel.Left, leaves);
                Collect(parallel.Right, leaves);
                break;
            default:
                leaves.Add(element);
                break;
        }
    }

    // Z_name = general formula = value.
    private static MathNode LeafEquation(CircuitElement leaf)
    {
        MathNode s = new MathNode.Symbol("s");
        string name = LeafName(leaf);
        MathNode symbol = new MathNode.Symbol(name);
        MathNode value = leaf switch
        {
            Resistor resistor => DisplayBuilder.FromRational(resistor.Value),
            Inductor inductor => MathNode.ProductOf(s, Wrap(DisplayBuilder.FromRational(inductor.Value))),
            Capacitor capacitor => new MathNode.Fraction(new MathNode.Number(BigRational.One), MathNode.ProductOf(s, Wrap(DisplayBuilder.FromRational(capacitor.Value)))),
            _ => DisplayBuilder.FromRational(leaf.Impedance),
        };
        MathNode general = leaf switch
        {
            Resistor => symbol,
            Inductor => MathNode.ProductOf(s, symbol),
            _ => new MathNode.Fraction(new MathNode.Number(BigRational.One), MathNode.ProductOf(s, symbol)),
        };
        return MathNode.EquationOf(new MathNode.Symbol("Z", name), general, value, DisplayBuilder.FromRational(leaf.Impedance));
    }

    // One equation per connection, from the inside out; the last one is the arm itself.
    private static List<MathNode> ArmFormulas(CircuitElement arm, string letter, string index)
    {
        List<MathNode> formulas = [];
        if (arm is not (SeriesConnection or ParallelConnection))
        {
            formulas.Add(MathNode.EquationOf(new MathNode.Symbol(letter, index), DisplayBuilder.FromRational(arm.Impedance)));
            return formulas;
        }

        Walk(arm, formulas, isRoot: true, letter, index);
        return formulas;
    }

    private static void Walk(CircuitElement element, List<MathNode> formulas, bool isRoot, string letter, string index)
    {
        (CircuitElement Left, CircuitElement Right)? children = element switch
        {
            SeriesConnection series => (series.Left, series.Right),
            ParallelConnection parallel => (parallel.Left, parallel.Right),
            _ => null,
        };
        if (children is null)
        {
            return;
        }

        Walk(children.Value.Left, formulas, false, letter, index);
        Walk(children.Value.Right, formulas, false, letter, index);
        MathNode left = Wrap(DisplayBuilder.FromRational(children.Value.Left.Impedance));
        MathNode right = Wrap(DisplayBuilder.FromRational(children.Value.Right.Impedance));
        MathNode formula = element is SeriesConnection
            ? MathNode.SumOf(MathNode.Plus(left), MathNode.Plus(right))
            : new MathNode.Fraction(MathNode.ProductOf(left, right), MathNode.SumOf(MathNode.Plus(left), MathNode.Plus(right)));
        MathNode name = isRoot ? new MathNode.Symbol(letter, index) : new MathNode.Text($"Z({element.Describe()})");
        formulas.Add(MathNode.EquationOf(name, formula, DisplayBuilder.FromRational(element.Impedance)));
    }

    private static MathNode Wrap(MathNode node) => node is MathNode.Number or MathNode.Symbol ? node : new MathNode.Group(node);
}
