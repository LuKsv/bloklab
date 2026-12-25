// Biblioteki: funkcje wymierne, wzory i rozwiązania.
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw obwodów.
namespace BlokLab.Engine.Circuits;

/// <summary>
/// Explains the transfer function of a voltage divider <c>U_wy/U_we = Z₂/(Z₁ + Z₂)</c>, where Z₁ is the series arm and Z₂ the shunt arm
/// (the output voltage is taken across Z₂). Each arm may be built of resistors, inductors and capacitors in series and in parallel.
/// The result is checked a second way, through admittances: <c>Y₁/(Y₁ + Y₂)</c> with <c>Y = 1/Z</c>.
/// </summary>
// Tłumaczy dzielnik napięcia krok po kroku: impedancje, ramiona i U_wy/U_we.
public static class VoltageDividerExplainer
{
    /// <summary>The solution with the impedances of the elements, of both arms, and the divider formula.</summary>
    /// <exception cref="ArgumentException">Two elements share a name, an impedance is not defined, or <c>Z₁ + Z₂</c> is zero. The message is in Polish.</exception>
    // Rozwiązanie dla ramienia szeregowego i poprzecznego.
    public static Solution Explain(CircuitElement series, CircuitElement shunt)
    {
        // Ramię szeregowe musi być podane.
        ArgumentNullException.ThrowIfNull(series);
        // Ramię poprzeczne musi być podane.
        ArgumentNullException.ThrowIfNull(shunt);
        // Pojedyncze elementy.
        List<CircuitElement> leaves = [];
        // Z ramienia szeregowego.
        Collect(series, leaves);
        // Z ramienia poprzecznego.
        Collect(shunt, leaves);
        // Ich nazwy.
        string[] names = [.. leaves.Select(LeafName)];
        // Powtórzona nazwa.
        string? duplicate = names.GroupBy(name => name, StringComparer.Ordinal).FirstOrDefault(group => group.Count() > 1)?.Key;
        // Jest powtórzenie.
        if (duplicate is not null)
        {
            // Komunikat.
            throw new ArgumentException($"Dwa elementy mają nazwę „{duplicate}”. Nadaj każdemu elementowi inną nazwę.");
        }

        // Z₁.
        RationalFunction z1 = series.Impedance;
        // Z₂.
        RationalFunction z2 = shunt.Impedance;
        // Z₁ + Z₂.
        RationalFunction total = z1 + z2;
        // Suma zero.
        if (total.IsZero)
        {
            // Komunikat.
            throw new ArgumentException("Impedancje obu ramion sumują się do zera, więc dzielnik nie jest określony. Sprawdź połączenia i wartości.");
        }

        // Transmitancja Z₂/(Z₁ + Z₂).
        RationalFunction transfer = z2 / total;
        // Kroki.
        List<SolutionStep> steps = [];

        // Krok: impedancje elementów.
        steps.Add(new SolutionStep(steps.Count + 1, "Impedancje elementów", "rlc.elements",
            new RichTextBuilder().AddText("W obwodzie operatorowym rezystor ma impedancję R, cewka sL, a kondensator 1/(sC).").Build(),
            [.. leaves.Select(LeafEquation)]));

        // Krok: ramię szeregowe.
        steps.Add(new SolutionStep(steps.Count + 1, "Impedancja ramienia szeregowego Z₁", "rlc.series-arm",
            new RichTextBuilder().AddText("Impedancje elementów połączonych szeregowo dodajemy, a równoległych łączymy wzorem Z₁·Z₂/(Z₁ + Z₂). Liczymy od wnętrza nawiasów.").Build(),
            ArmFormulas(series, "Z", "1")));

        // Krok: ramię poprzeczne.
        steps.Add(new SolutionStep(steps.Count + 1, "Impedancja ramienia poprzecznego Z₂", "rlc.shunt-arm",
            new RichTextBuilder().AddText("To samo dla ramienia, na którym mierzymy napięcie wyjściowe.").Build(),
            ArmFormulas(shunt, "Z", "2")));

        // Z₁ jako wzór.
        MathNode z1Node = Wrap(DisplayBuilder.FromRational(z1));
        // Z₂ jako wzór.
        MathNode z2Node = Wrap(DisplayBuilder.FromRational(z2));
        // U_wy/U_we.
        MathNode ratio = new MathNode.Fraction(new MathNode.Symbol("U", "wy"), new MathNode.Symbol("U", "we"));
        // Wzór ogólny.
        MathNode pattern = new MathNode.Fraction(new MathNode.Symbol("Z", "2"), MathNode.SumOf(MathNode.Plus(new MathNode.Symbol("Z", "1")), MathNode.Plus(new MathNode.Symbol("Z", "2"))));
        // Wzór z podstawieniem.
        MathNode substituted = new MathNode.Fraction(DisplayBuilder.FromRational(z2), MathNode.SumOf(MathNode.Plus(z1Node), MathNode.Plus(z2Node)));
        // Wynik.
        MathNode result = MathNode.EquationOf(ratio, DisplayBuilder.FromRational(transfer));
        // Krok: dzielnik.
        steps.Add(new SolutionStep(steps.Count + 1, "Dzielnik napięcia", "rlc.divider",
            new RichTextBuilder().AddText("Przez oba ramiona płynie ten sam prąd I = U_we/(Z₁ + Z₂), a napięcie wyjściowe to U_wy = I·Z₂. Stąd transmitancja dzielnika.").Build(),
            [MathNode.EquationOf(ratio, pattern), MathNode.EquationOf(ratio, substituted), result]));

        // Metody sprawdzenia.
        List<string> verified = [];
        // Ostrzeżenia.
        List<string> warnings = [];
        // Y₁.
        RationalFunction y1 = series.Admittance;
        // Y₂.
        RationalFunction y2 = shunt.Admittance;
        // Sprawdzenie admitancjami.
        if (y1 / (y1 + y2) == transfer)
        {
            // Zapisujemy metodę.
            verified.Add("metoda admitancji: Y₁/(Y₁ + Y₂), gdzie Y = 1/Z");
        }
        // Niezgodne.
        else
        {
            // Ostrzeżenie o błędzie programu.
            warnings.Add("Wynik metody admitancji różni się od wyniku dzielnika impedancji. To błąd programu: zgłoś go razem z obwodem.");
        }

        // Rozwiązanie.
        return new Solution($"Dzielnik napięcia: {series.Describe()} oraz {shunt.Describe()}", "Impedancje operatorowe", steps, result, warnings, verified);
    }

    // Nazwa pojedynczego elementu.
    private static string LeafName(CircuitElement leaf) => leaf switch
    {
        // Rezystor.
        Resistor resistor => resistor.Name,
        // Cewka.
        Inductor inductor => inductor.Name,
        // Kondensator.
        Capacitor capacitor => capacitor.Name,
        // Inny.
        _ => leaf.Describe(),
    };

    // Zbiera pojedyncze elementy z połączeń.
    private static void Collect(CircuitElement element, List<CircuitElement> leaves)
    {
        // Zależnie od rodzaju.
        switch (element)
        {
            // Szeregowe.
            case SeriesConnection series:
                // Lewa część.
                Collect(series.Left, leaves);
                // Prawa część.
                Collect(series.Right, leaves);
                // Koniec przypadku.
                break;
            // Równoległe.
            case ParallelConnection parallel:
                // Lewa część.
                Collect(parallel.Left, leaves);
                // Prawa część.
                Collect(parallel.Right, leaves);
                // Koniec przypadku.
                break;
            // Pojedynczy.
            default:
                // Dodajemy.
                leaves.Add(element);
                // Koniec przypadku.
                break;
        }
    }

    // Z_name = general formula = value.
    private static MathNode LeafEquation(CircuitElement leaf)
    {
        // Symbol s.
        MathNode s = new MathNode.Symbol("s");
        // Nazwa.
        string name = LeafName(leaf);
        // Symbol nazwy.
        MathNode symbol = new MathNode.Symbol(name);
        // Wartość impedancji.
        MathNode value = leaf switch
        {
            // R.
            Resistor resistor => DisplayBuilder.FromRational(resistor.Value),
            // sL.
            Inductor inductor => MathNode.ProductOf(s, Wrap(DisplayBuilder.FromRational(inductor.Value))),
            // 1/(sC).
            Capacitor capacitor => new MathNode.Fraction(new MathNode.Number(BigRational.One), MathNode.ProductOf(s, Wrap(DisplayBuilder.FromRational(capacitor.Value)))),
            // Inny.
            _ => DisplayBuilder.FromRational(leaf.Impedance),
        };
        // Wzór ogólny.
        MathNode general = leaf switch
        {
            // R.
            Resistor => symbol,
            // sL.
            Inductor => MathNode.ProductOf(s, symbol),
            // 1/(sC).
            _ => new MathNode.Fraction(new MathNode.Number(BigRational.One), MathNode.ProductOf(s, symbol)),
        };
        // Równanie: Z = wzór = wartość = wynik.
        return MathNode.EquationOf(new MathNode.Symbol("Z", name), general, value, DisplayBuilder.FromRational(leaf.Impedance));
    }

    // One equation per connection, from the inside out; the last one is the arm itself.
    private static List<MathNode> ArmFormulas(CircuitElement arm, string letter, string index)
    {
        // Wzory.
        List<MathNode> formulas = [];
        // Pojedynczy element.
        if (arm is not (SeriesConnection or ParallelConnection))
        {
            // Jeden wzór.
            formulas.Add(MathNode.EquationOf(new MathNode.Symbol(letter, index), DisplayBuilder.FromRational(arm.Impedance)));
            // Wzory.
            return formulas;
        }

        // Rozpisujemy połączenia.
        Walk(arm, formulas, isRoot: true, letter, index);
        // Wzory.
        return formulas;
    }

    // Wzory połączeń od środka na zewnątrz.
    private static void Walk(CircuitElement element, List<MathNode> formulas, bool isRoot, string letter, string index)
    {
        // Części połączenia.
        (CircuitElement Left, CircuitElement Right)? children = element switch
        {
            // Szeregowe.
            SeriesConnection series => (series.Left, series.Right),
            // Równoległe.
            ParallelConnection parallel => (parallel.Left, parallel.Right),
            // Pojedynczy.
            _ => null,
        };
        // Bez części.
        if (children is null)
        {
            // Koniec.
            return;
        }

        // Lewa część.
        Walk(children.Value.Left, formulas, false, letter, index);
        // Prawa część.
        Walk(children.Value.Right, formulas, false, letter, index);
        // Impedancja lewej.
        MathNode left = Wrap(DisplayBuilder.FromRational(children.Value.Left.Impedance));
        // Impedancja prawej.
        MathNode right = Wrap(DisplayBuilder.FromRational(children.Value.Right.Impedance));
        // Wzór: suma albo iloczyn przez sumę.
        MathNode formula = element is SeriesConnection
            ? MathNode.SumOf(MathNode.Plus(left), MathNode.Plus(right))
            : new MathNode.Fraction(MathNode.ProductOf(left, right), MathNode.SumOf(MathNode.Plus(left), MathNode.Plus(right)));
        // Nazwa: Z₁/Z₂ albo opis.
        MathNode name = isRoot ? new MathNode.Symbol(letter, index) : new MathNode.Text($"Z({element.Describe()})");
        // Równanie.
        formulas.Add(MathNode.EquationOf(name, formula, DisplayBuilder.FromRational(element.Impedance)));
    }

    // Nawias wokół złożonego wzoru.
    private static MathNode Wrap(MathNode node) => node is MathNode.Number or MathNode.Symbol ? node : new MathNode.Group(node);
}
