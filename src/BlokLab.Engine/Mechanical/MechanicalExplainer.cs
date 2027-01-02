// Biblioteki: kolekcje niezmienne, algebra, wyświetlanie wzorów i rozwiązania.
using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Electrical;
using BlokLab.Engine.Solutions;

// Przestrzeń nazw działu mechanicznego.
namespace BlokLab.Engine.Mechanical;

/// <summary>
/// The equation of motion and the transfer function in the way of the notebook (MEC-005, docs/STYL.md §6): „uwalniamy od więzów”
/// (the force of every part), the equation of motion of every point (m·ḧ = ΣF, or ΣF = 0 without a mass), the forces substituted,
/// for one moving point the input-output equation (divided by m), its transform at zero initial values and G(s); for several
/// points the transforms of all the equations and Cramer's rule; at the end the check by the second method.
/// </summary>
// Równanie ruchu i transmitancja tokiem z zeszytu.
public static class MechanicalExplainer
{
    // Nazwa metody.
    private const string MethodName = "Równania ruchu (zasada d’Alemberta)";

    /// <summary>The solution, or null when the point equations have no single solution.</summary>
    // Rozwiązanie (null, gdy równania nie mają jednego rozwiązania).
    public static Solution? Explain(MechanicalSystem system)
    {
        // Układ musi być podany.
        ArgumentNullException.ThrowIfNull(system);
        // Transmitancje z równań punktów.
        if (MechanicalTransfer.Of(system) is not { } transfer || system.Input is not { } input || system.Output is not { } output)
        {
            // Brak rozwiązania.
            return null;
        }

        // Kroki.
        List<SolutionStep> steps = [];
        // Siły elementów.
        steps.Add(ForcesStep(system, steps.Count + 1));
        // Równania ruchu punktów.
        steps.Add(MotionStep(system, input, transfer, steps.Count + 1, substituted: false));
        // Siły podstawione.
        steps.Add(MotionStep(system, input, transfer, steps.Count + 1, substituted: true));
        // Wynik.
        MathNode result;
        // Jeden ruchomy punkt i wyjście w tym punkcie: równanie wejścia-wyjścia.
        if (OneEquation(transfer, input, output) is { } equation)
        {
            // Kroki równania wejścia-wyjścia.
            result = AddOneEquationSteps(system, input, output, equation, steps);
        }
        // Kilka punktów albo siła: równania w dziedzinie s i wzory Cramera.
        else
        {
            // Kroki układu równań.
            result = AddCramerSteps(transfer, input, steps);
        }

        // Pozostałe wyjścia.
        if (system.Outputs.Length > 1)
        {
            // Transmitancje pozostałych wyjść.
            steps.Add(new SolutionStep(steps.Count + 1, "Pozostałe wyjścia", "mech.outputs",
                // Opis.
                new RichTextBuilder().AddText("Transmitancje pozostałych wyjść liczymy z tych samych równań punktów: prędkość to s razy przemieszczenie, kąt pręta φ = y/l, siła sprężyny k·Δx, siła tłumika b·s·Δx.").Build(),
                // Wzory.
                system.Outputs.Skip(1).Select((other, index) => TransferFormula(other, input, transfer.Outputs[index + 1]))));
        }

        // Sprawdzenie drugą metodą.
        bool same = transfer.ByElimination().SequenceEqual(transfer.Displacements);
        // Krok sprawdzenia.
        steps.Add(new SolutionStep(steps.Count + 1, "Sprawdzenie: eliminacja kolejnych punktów", "mech.check",
            // Opis.
            new RichTextBuilder().AddText("Rozwiązujemy równania punktów drugi raz: z kolejnych równań wyznaczamy przemieszczenia i podstawiamy do pozostałych (eliminacja), a potem porównujemy z wynikiem.").Build(),
            // Wzór.
            [MathNode.EquationOf(MechanicalSignals.G, CircuitTransfer.Display(transfer.Transfer))],
            // Rodzaj i werdykt.
            kind: StepKind.Check, verdict: same ? "Wyniki obu metod są równe." : "Wyniki obu metod się różnią: sprawdź zapis układu."));
        // Rozwiązanie.
        return new Solution($"Transmitancja operatorowa G(s) = {MechanicalSignals.OutputName(output)}(s)/{MechanicalSignals.InputName(input)}(s)", MethodName, steps, result, same ? [] : ["Dwie metody dały różne wyniki."], ["eliminacja kolejnych punktów"]);
    }

    /// <summary>The input-output equation of a system with one moving point: A(s)·Y(s) = C(s)·U(s), or null.</summary>
    // Równanie wejścia-wyjścia jednego punktu (null, gdy punktów jest więcej albo wyjście to siła).
    internal static (RationalFunction Left, RationalFunction Right)? OneEquation(MechanicalTransfer transfer, MechanicalInput input, MechanicalOutput output)
    {
        // Tylko jeden punkt i wyjście w nim.
        if (transfer.Unknowns is not [{ } point] || output.Kind == MechanicalOutputKind.Force || output.Target != point)
        {
            // Brak.
            return null;
        }

        // Lewa strona według rodzaju wyjścia: X = V/s, X = l·Φ.
        RationalFunction left = output.Kind switch
        {
            // Prędkość.
            MechanicalOutputKind.Velocity => transfer.Matrix[0, 0] / MechanicalTransfer.S,
            // Kąt.
            MechanicalOutputKind.Angle => transfer.Matrix[0, 0] * output.Arm!,
            // Przemieszczenie.
            _ => transfer.Matrix[0, 0],
        };
        // Prawa strona na jednostkę wejścia.
        RationalFunction right = transfer.Right[0];
        // Usuwamy s z mianowników (mnożymy obie strony przez s).
        for (int guard = 0; guard < 4 && (HasS(left.Denominator) || HasS(right.Denominator)); guard++)
        {
            // Lewa.
            left *= MechanicalTransfer.S;
            // Prawa.
            right *= MechanicalTransfer.S;
        }

        // Równanie musi dawać tę samą transmitancję.
        return !left.IsZero && right / left == transfer.Transfer ? (left, right) : null;
    }

    // Czy wielomian ma czynnik s.
    private static bool HasS(Polynomial polynomial) =>
        // Wartość w s = 0 równa zero.
        !polynomial.IsZero && polynomial.Substitute(Symbol.S, Polynomial.Zero).IsZero;

    // Kroki równania wejścia-wyjścia.
    private static MathNode AddOneEquationSteps(MechanicalSystem system, MechanicalInput input, MechanicalOutput output, (RationalFunction Left, RationalFunction Right) equation, List<SolutionStep> steps)
    {
        // Wzory kroku.
        List<MathNode> formulas = [];
        // Opis kroku.
        RichTextBuilder text = new();
        // Pręt: y = φ·l.
        if (output.Kind == MechanicalOutputKind.Angle)
        {
            // Wzór pręta.
            formulas.Add(MathNode.EquationOf(MechanicalSignals.Dotted(output.Target), output.Arm!.Variables.Count == 0 ? MechanicalSignals.Times(output.Arm!, MechanicalSignals.Dotted("φ")) : MathNode.ProductOf(MechanicalSignals.Dotted("φ"), Coefficient(output.Arm!))));
            // Opis.
            text.AddText("Przy małych kątach punkt pręta na ramieniu l przesuwa się o y = φ·l (równowaga momentów względem osi daje to samo równanie). ");
        }
        // Prędkość: v = ḣ.
        else if (output.Kind == MechanicalOutputKind.Velocity)
        {
            // Wzór prędkości.
            formulas.Add(MathNode.EquationOf(MechanicalSignals.OutputSignal(output), MechanicalSignals.Dotted(output.Target, 1)));
            // Opis.
            text.AddText("Wyjściem jest prędkość, więc zapisujemy równanie dla prędkości. ");
        }

        // Prędkość wejścia: v = ẋ.
        if (input.Kind == MechanicalInputKind.Velocity)
        {
            // Wzór prędkości wejścia.
            formulas.Add(MathNode.EquationOf(MechanicalSignals.InputSignal(input), MechanicalSignals.Dotted(input.Point, 1)));
        }

        // Równanie wejścia-wyjścia.
        formulas.Add(MathNode.EquationOf(MechanicalSignals.Apply(equation.Left, order => MechanicalSignals.OutputSignal(output, order)), MechanicalSignals.Apply(equation.Right, order => MechanicalSignals.InputSignal(input, order))));
        // Współczynnik przy najwyższej pochodnej.
        RationalFunction leading = MechanicalSignals.Leading(equation.Left);
        // Dzielenie przez masę.
        bool divide = system.MassAt(output.Target) is not null && leading != RationalFunction.One;
        // Lewa i prawa strona po podzieleniu.
        (RationalFunction left, RationalFunction right) = divide ? (equation.Left / leading, equation.Right / leading) : equation;
        // Postać po podzieleniu.
        if (divide)
        {
            // Wzór.
            formulas.Add(MathNode.EquationOf(MechanicalSignals.Apply(left, order => MechanicalSignals.OutputSignal(output, order)), MechanicalSignals.Apply(right, order => MechanicalSignals.InputSignal(input, order))));
        }

        // Opis równania.
        text.AddText("Wyrazy z wyjściem przenosimy na lewą stronę, z wejściem na prawą: to równanie różniczkowe wejścia-wyjścia");
        // Opis dzielenia.
        text.AddText(divide ? $", które dzielimy przez {TextFormatter.Format(Coefficient(leading))}, żeby przy najwyższej pochodnej był współczynnik 1." : ".");
        // Krok.
        steps.Add(new SolutionStep(steps.Count + 1, "Równanie wejścia-wyjścia", "mech.equation", text.Build(), formulas));
        // Transformaty sygnałów.
        (MathNode ys, MathNode us) = (MechanicalSignals.Transform(MechanicalSignals.OutputName(output)), MechanicalSignals.Transform(MechanicalSignals.InputName(input)));
        // Transformata równania.
        MathNode transformed = MathNode.EquationOf(MathNode.ProductOf(ys, new MathNode.Group(CircuitLoopTransfer.SPolynomial(left))), Scaled(right, us));
        // Krok transformaty.
        steps.Add(new SolutionStep(steps.Count + 1, "Transformata Laplace’a", "mech.transform",
            // Opis.
            new RichTextBuilder().AddText("Transmitancję liczymy przy zerowych warunkach początkowych, więc pochodna przechodzi w mnożenie przez s: ℒ{ẏ} = sY(s), ℒ{ÿ} = s²Y(s). Wyjście wyłączamy przed nawias.").Build(),
            // Wzór.
            [transformed]));
        // Wynik.
        MathNode result = MathNode.EquationOf(MechanicalSignals.G, new MathNode.Fraction(ys, us), CircuitTransfer.Display(right / left));
        // Krok transmitancji.
        steps.Add(new SolutionStep(steps.Count + 1, "Transmitancja operatorowa", "mech.transfer",
            // Opis.
            new RichTextBuilder().AddText("Transmitancja to stosunek transformaty wyjścia do transformaty wejścia przy zerowych warunkach początkowych.").Build(),
            // Wzór.
            [result]));
        // Wynik.
        return result;
    }

    // Kroki układu równań w dziedzinie s.
    private static MathNode AddCramerSteps(MechanicalTransfer transfer, MechanicalInput input, List<SolutionStep> steps)
    {
        // Transformata wejścia.
        MathNode us = MechanicalSignals.Transform(MechanicalSignals.InputName(input));
        // Równania punktów w dziedzinie s.
        List<MathNode> equations = [];
        // Każdy punkt.
        for (int row = 0; row < transfer.Unknowns.Length; row++)
        {
            // Wyrazy lewej strony.
            List<MathNode.SumTerm> terms = [];
            // Każda niewiadoma.
            for (int column = 0; column < transfer.Unknowns.Length; column++)
            {
                // Współczynnik.
                RationalFunction value = transfer.Matrix[row, column];
                // Pomijamy zera.
                if (value.IsZero)
                {
                    // Następna.
                    continue;
                }

                // Transformata punktu.
                MathNode xs = MechanicalSignals.Transform(MechanicalSignals.Capital(transfer.Unknowns[column]));
                // Wielomian współczynnika.
                MathNode polynomial = CircuitLoopTransfer.SPolynomial(column == row ? value : -value);
                // Wyraz ze znakiem.
                terms.Add(new MathNode.SumTerm(column != row, value == RationalFunction.One || -value == RationalFunction.One ? xs : MathNode.ProductOf(polynomial is MathNode.Sum ? new MathNode.Group(polynomial) : polynomial, xs)));
            }

            // Prawa strona.
            RationalFunction right = transfer.Right[row];
            // Prawa strona jako wzór.
            MathNode rightNode = right.IsZero ? new MathNode.Number(BigRational.Zero) : Scaled(right, us);
            // Równanie punktu.
            equations.Add(MathNode.EquationOf(MathNode.SumOf(terms), rightNode));
        }

        // Krok transformat.
        steps.Add(new SolutionStep(steps.Count + 1, "Transformata równań punktów", "mech.transform",
            // Opis.
            new RichTextBuilder().AddText("Przy zerowych warunkach początkowych pochodne przechodzą w mnożenie przez s. Dla każdego punktu dostajemy równanie liniowe z transformatami przemieszczeń.").Build(),
            // Wzory.
            equations));
        // Wynik dla pierwszego wyjścia.
        MathNode result = TransferFormula(transfer.System.Output!, input, transfer.Transfer);
        // Wzory kroku: wyznaczniki dwóch punktów i wynik.
        List<MathNode> formulas = [];
        // Dwa punkty: wyznacznik główny jak na zajęciach.
        if (transfer.Unknowns.Length == 2)
        {
            // Nawias wielomianu.
            static MathNode Bracket(RationalFunction value) => new MathNode.Group(CircuitLoopTransfer.SPolynomial(value));
            // W = a·d − b·c.
            formulas.Add(MathNode.EquationOf(new MathNode.Symbol("W"),
                // Iloczyny.
                MathNode.SumOf(new MathNode.SumTerm(false, MathNode.ProductOf(Bracket(transfer.Matrix[0, 0]), Bracket(transfer.Matrix[1, 1]))), new MathNode.SumTerm(true, MathNode.ProductOf(Bracket(transfer.Matrix[0, 1]), Bracket(transfer.Matrix[1, 0])))),
                // Wartość.
                CircuitLoopTransfer.SPolynomial(transfer.Matrix.Determinant())));
        }

        // Wynik.
        formulas.Add(result);
        // Krok wzorów Cramera.
        steps.Add(new SolutionStep(steps.Count + 1, "Transmitancja z wzorów Cramera", "mech.transfer",
            // Opis.
            new RichTextBuilder().AddText("Układ równań rozwiązujemy wzorami Cramera: przemieszczenie punktu to wyznacznik z kolumną prawych stron przez wyznacznik główny W. Transmitancja to wyjście podzielone przez wejście.").Build(),
            // Wzory.
            formulas));
        // Wynik.
        return result;
    }

    // Wzór transmitancji wyjścia.
    private static MathNode TransferFormula(MechanicalOutput output, MechanicalInput input, RationalFunction value) =>
        // G(s) = Y(s)/U(s) = …
        MathNode.EquationOf(new MathNode.Fraction(MechanicalSignals.Transform(MechanicalSignals.OutputName(output)), MechanicalSignals.Transform(MechanicalSignals.InputName(input))), CircuitTransfer.Display(value));

    // Krok sił elementów.
    private static SolutionStep ForcesStep(MechanicalSystem system, int number)
    {
        // Siła każdego elementu.
        MathNode[] forces = [.. system.Parts.OfType<TwoPointPart>().Select(part => MathNode.EquationOf(MechanicalSignals.ForceOf(part), ForceExpression(part)))];
        // Opis.
        RichText text = new RichTextBuilder()
            // Uwolnienie od więzów.
            .AddText("Uwalniamy od więzów: każdy element zastępujemy siłą, z jaką działa na punkty. Siła sprężyny jest proporcjonalna do wydłużenia (F = k·Δx), siła tłumika do różnicy prędkości końców (F = b·Δẋ). ")
            // Zwroty.
            .AddText("Element przy ścianie działa siłą przeciwną do ruchu punktu; element między dwoma punktami ciągnie prawy punkt w stronę lewego.").Build();
        // Krok.
        return new SolutionStep(number, "Uwalniamy od więzów", "mech.forces", text, forces);
    }

    // Krok równań ruchu (z nazwami sił albo z podstawionymi wzorami).
    private static SolutionStep MotionStep(MechanicalSystem system, MechanicalInput input, MechanicalTransfer transfer, int number, bool substituted)
    {
        // Równania punktów.
        List<MathNode> equations = [];
        // Każdy ruchomy punkt.
        foreach (string point in transfer.Unknowns)
        {
            // Siły dodatnie i ujemne.
            List<MathNode> plus = [];
            // Ujemne.
            List<MathNode> minus = [];
            // Każdy element przy punkcie.
            foreach (TwoPointPart part in system.LinksOf(point))
            {
                // Siła: nazwa albo wzór.
                MathNode force = substituted ? ForceExpression(part) : MechanicalSignals.ForceOf(part);
                // Zwrot: prawy koniec elementu między punktami ciągnięty dodatnio.
                (Pulls(part, point) ? plus : minus).Add(force);
            }

            // Siła wejścia w tym punkcie.
            if (input.Kind == MechanicalInputKind.Force && input.Point == point)
            {
                // Dodatnia.
                plus.Add(MechanicalSignals.InputSignal(input));
            }

            // Masa w punkcie.
            if (system.MassAt(point) is { } mass)
            {
                // m·ḧ = ΣF.
                equations.Add(MathNode.EquationOf(MechanicalSignals.Times(mass.Value, MechanicalSignals.Dotted(point, 2)), Signed(plus, minus)));
            }
            // Bez masy: siły dodatnie = ujemne.
            else
            {
                // ΣF = 0.
                equations.Add(MathNode.EquationOf(Signed(plus, []), Signed(minus, [])));
            }
        }

        // Opis.
        RichText text = substituted
            // Po podstawieniu.
            ? new RichTextBuilder().AddText("Podstawiamy siły elementów do równań ruchu.").Build()
            // Równania ruchu.
            : new RichTextBuilder().AddText("Dla każdego punktu z masą piszemy zasadę d’Alemberta: m·ḧ = ΣF (suma sił działających na masę). Punkt bez masy jest w równowadze: ΣF = 0, czyli siły w prawo są równe siłom w lewo.").Build();
        // Krok.
        return new SolutionStep(number, substituted ? "Podstawiamy siły" : "Równania ruchu", substituted ? "mech.substitute" : "mech.motion", text, equations);
    }

    // Czy element ciągnie punkt w dodatnim kierunku.
    private static bool Pulls(TwoPointPart part, string point) =>
        // Element między punktami: dodatnio na prawy koniec.
        part.Left != MechanicalSystem.Wall && part.Right != MechanicalSystem.Wall && part.Right == point;

    // Suma sił ze znakami.
    private static MathNode Signed(List<MathNode> plus, List<MathNode> minus)
    {
        // Wyrazy.
        List<MathNode.SumTerm> terms = [.. plus.Select(node => new MathNode.SumTerm(false, node)), .. minus.Select(node => new MathNode.SumTerm(true, node))];
        // Zero, jeden wyraz albo suma.
        return terms switch
        {
            // Brak sił.
            [] => new MathNode.Number(BigRational.Zero),
            // Jeden dodatni wyraz.
            [{ Negative: false } single] => single.Node,
            // Suma.
            _ => MathNode.SumOf(terms),
        };
    }

    // Wzór siły elementu.
    internal static MathNode ForceExpression(TwoPointPart part)
    {
        // Rząd pochodnej: 0 sprężyna, 1 tłumik.
        int dots = part.Order;
        // Przy ścianie: współczynnik razy ruch punktu.
        MathNode stretch = part.Left == MechanicalSystem.Wall || part.Right == MechanicalSystem.Wall
            // Punkt przy ścianie.
            ? MechanicalSignals.Dotted(part.Left == MechanicalSystem.Wall ? part.Right : part.Left, dots)
            // Różnica lewego i prawego końca.
            : new MathNode.Group(MathNode.SumOf(new MathNode.SumTerm(false, MechanicalSignals.Dotted(part.Left, dots)), new MathNode.SumTerm(true, MechanicalSignals.Dotted(part.Right, dots))));
        // Współczynnik razy wydłużenie.
        return MechanicalSignals.Times(part.Value, stretch);
    }

    // Wielomian w s razy transformata (nawias przy sumie).
    private static MathNode Scaled(RationalFunction value, MathNode node)
    {
        // Jedynka.
        if (value == RationalFunction.One)
        {
            // Sama transformata.
            return node;
        }

        // Wielomian współczynnika.
        MathNode polynomial = CircuitLoopTransfer.SPolynomial(value);
        // Nawias przy sumie.
        return MathNode.ProductOf(polynomial is MathNode.Sum ? new MathNode.Group(polynomial) : polynomial, node);
    }

    // Wartość jako wzór.
    private static MathNode Coefficient(RationalFunction value) => CircuitTransfer.Display(value);
}
