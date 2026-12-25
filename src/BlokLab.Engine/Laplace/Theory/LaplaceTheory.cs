// Biblioteki: kolekcje niezmienne, wzory i tablice transformat.
using System.Collections.Immutable;
using BlokLab.Algebra.Display;
using BlokLab.Engine.Laplace.Time;

// Przestrzeń nazw teorii transformaty Laplace’a.
namespace BlokLab.Engine.Laplace.Theory;

/// <summary>
/// The compendium of the Laplace transform (LTR-028) as data, consistent with docs/MATH.md §12: the definition, originals and
/// transforms, 1(t) and δ(t), the table T1…T20, the properties W1…W12 with derivations, the value theorems, the convolution, the
/// inverse by residues, partial fractions, completing the square and the operator method of solving equations (docs/STYL.md §2).
/// The numbers T and W come from <see cref="LaplaceTable"/> and <see cref="LaplaceProperties"/>.
/// </summary>
// Kompendium teorii transformaty Laplace’a: rozdziały jako dane.
public static class LaplaceTheory
{
    /// <summary>The chapters in the order of reading.</summary>
    // Rozdziały w kolejności czytania.
    public static ImmutableArray<TheorySection> Sections { get; } =
    [
        // Definicja.
        Definition(),
        // Oryginał i transformata.
        Original(),
        // Skok i impuls.
        StepAndImpulse(),
        // Tablica T1…T20.
        Table(),
        // Własności W1…W12.
        Properties(),
        // Transformata pochodnej.
        Derivative(),
        // Twierdzenia o wartości początkowej i końcowej.
        ValueTheorems(),
        // Splot.
        Convolution(),
        // Residua.
        Residues(),
        // Ułamki proste.
        PartialFractions(),
        // Dopełnienie do kwadratu.
        CompletingSquare(),
        // Metoda operatorowa.
        OperatorMethod(),
    ];

    /// <summary>The chapter with the given key, e.g. <c>derivative</c>.</summary>
    // Rozdział o danym kluczu.
    public static TheorySection Section(string id)
    {
        // Klucz musi być podany.
        ArgumentNullException.ThrowIfNull(id);
        // Szukamy rozdziału; brak to błąd wywołania.
        return Sections.FirstOrDefault(section => section.Id == id) ?? throw new ArgumentException($"Nie ma rozdziału „{id}”.", nameof(id));
    }

    /// <summary>The entry of the table as a formula: <c>T5: ℒ[e^(at)] = 1/(s − a)</c>.</summary>
    // Pozycja tablicy jako wzór z etykietą.
    public static MathNode TableFormula(int number)
    {
        // Pozycja.
        LaplaceTableEntry entry = LaplaceTable.Entry(number);
        // T5: ℒ[e^(at)] = 1/(s − a).
        return MathNode.RowOf(new MathNode.Text($"{entry.Label}:"), Equation($"ℒ[{entry.Original}]", entry.Transform));
    }

    /// <summary>The property as a formula: <c>W2 (przesunięcie w s): ℒ[e^(at)·f(t)] = F(s − a)</c>.</summary>
    // Własność jako wzór z etykietą i nazwą.
    public static MathNode PropertyFormula(int number)
    {
        // Własność.
        LaplacePropertyEntry entry = LaplaceProperties.Entry(number);
        // W2 (nazwa): wzór.
        return MathNode.RowOf(new MathNode.Text($"{entry.Label} ({entry.Name}):"), new MathNode.Text(entry.Formula));
    }

    // Rozdział: definicja i warunki istnienia.
    private static TheorySection Definition() => new(
        "definition",
        "Definicja transformaty Laplace’a",
        "Transformata zamienia funkcję czasu f(t) na funkcję zmiennej zespolonej s. Dolna granica 0⁻ obejmuje impuls δ(t) w zerze. "
            + "Całka istnieje, gdy f(t) jest rzędu wykładniczego: |f(t)| ≤ M·e^(at) dla dużych t; wtedy transformata jest określona dla Re s > a. "
            + "W zadaniach z automatyki zakładamy, że s leży w tym obszarze.",
        [Equation("F(s) = ℒ[f(t)]", "∫₀⁻^∞ f(t)·e^(−st) dt"), Equation("|f(t)| ≤ M·e^(at)", "warunek istnienia (rząd wykładniczy), Re s > a")],
        [],
        null);

    // Rozdział: oryginał i transformata.
    private static TheorySection Original() => new(
        "original",
        "Oryginał i transformata",
        "Oryginał jest równy 0 dla t < 0, więc f(t) znaczy f(t)·1(t); wynik zapisujemy dla t ≥ 0. Wielkie litery to transformaty małych: "
            + "F(s) ↔ f(t), X(s) ↔ x(t). ℒ i ℒ⁻¹ są liniowe i jednoznaczne: dwie różne funkcje ciągłe na t ≥ 0 mają różne transformaty.",
        [Equation("f(t)", "f(t)·1(t)"), Equation("ℒ⁻¹[F(s)]", "f(t)"), Equation("ℒ[αf + βg]", "αF(s) + βG(s)")],
        [],
        null);

    // Rozdział: skok jednostkowy i impuls Diraca.
    private static TheorySection StepAndImpulse() => new(
        "step-impulse",
        "Skok jednostkowy 1(t) i impuls δ(t)",
        "Skok 1(t) jest równy 0 dla t < 0 i 1 dla t ≥ 0. Impuls δ(t) to pochodna skoku: jest zerem poza t = 0, a jego całka jest równa 1. "
            + "Całka z δ(t) razy funkcja ciągła daje wartość tej funkcji w zerze.",
        [TableFormula(1), TableFormula(2), Equation("δ(t)", "d/dt 1(t)"), Equation("∫ δ(t)·g(t) dt", "g(0)")],
        [
            // T2 z definicji.
            Derive("T2", "ℒ[1(t)]", "∫₀^∞ e^(−st) dt", "[−e^(−st)/s]₀^∞", "0 − (−1/s)", "1/s"),
            // T1 z własności impulsu.
            Derive("T1", "ℒ[δ(t)]", "∫₀⁻^∞ δ(t)·e^(−st) dt", "e^(−s·0)", "1"),
        ],
        null);

    // Rozdział: tablica transformat T1…T20 z wyprowadzeniami kilku pozycji.
    private static TheorySection Table() => new(
        "table",
        "Tablica transformat T1…T20",
        "Numery pozycji są stałe: te same w rozwiązaniach, w kodzie i w testach. Parametry a, b, ω, τ są rzeczywiste, τ ≥ 0, n = 0, 1, 2, … "
            + "Pozycje T5, T6, T9, T10, T15, T16, T18, T19 wynikają z pozycji bazowych przez przesunięcie w s (W2) i w czasie (W3).",
        [.. LaplaceTable.Entries.Select(entry => TableFormula(entry.Number))],
        [
            // T5 z definicji.
            Derive("T5", "ℒ[e^(at)]", "∫₀^∞ e^(at)·e^(−st) dt", "∫₀^∞ e^(−(s − a)t) dt", "[−e^(−(s − a)t)/(s − a)]₀^∞", "1/(s − a)"),
            // T3 z T2 i mnożenia przez t.
            Derive("T3", "ℒ[t]", "ℒ[t·1(t)]", "−d/ds (1/s) (T2, W7)", "1/s²"),
            // T6 z T4 i przesunięcia w s.
            Derive("T6", "ℒ[tⁿ·e^(at)]", "F(s − a), gdzie F(s) = n!/sⁿ⁺¹ (T4, W2)", "n!/(s − a)ⁿ⁺¹"),
            // T9 z T7 i przesunięcia w s.
            Derive("T9", "ℒ[e^(at)·sin ωt]", "F(s − a), gdzie F(s) = ω/(s² + ω²) (T7, W2)", "ω/((s − a)² + ω²)"),
            // T10 z T8 i przesunięcia w s.
            Derive("T10", "ℒ[e^(at)·cos ωt]", "F(s − a), gdzie F(s) = s/(s² + ω²) (T8, W2)", "(s − a)/((s − a)² + ω²)"),
        ],
        new TheoryExample("Odczyt z tablicy z wyciągnięciem stałej: 3/(s + 2) to 3·T5 z a = −2.", [Equation("ℒ⁻¹[3/(s + 2)]", "3·ℒ⁻¹[1/(s − (−2))]", "3e^(−2t)")]));

    // Rozdział: własności W1…W12.
    private static TheorySection Properties() => new(
        "properties",
        "Własności transformaty W1…W12",
        "Własności pozwalają liczyć transformaty bez całkowania: z prostszej funkcji i znanej pozycji tablicy. "
            + "Twierdzenia W10 i W11 mają założenia, które trzeba sprawdzić przed użyciem.",
        [.. LaplaceProperties.Entries.Select(entry => PropertyFormula(entry.Number))],
        [
            // W2 z definicji.
            Derive("W2", "ℒ[e^(at)·f(t)]", "∫₀^∞ f(t)·e^(−(s − a)t) dt", "F(s − a)"),
            // W6 z W5 dla g(t) = ∫₀ᵗ f(u)du: g′ = f, g(0⁺) = 0.
            Derive("W6", "ℒ[∫₀ᵗ f(u)du]", "G(s)", "(ℒ[g′(t)] + g(0⁺))/s", "(F(s) + 0)/s", "F(s)/s"),
        ],
        new TheoryExample("Przesunięcie w s (W2) z pozycją T7 daje T9.", [Equation("ℒ[e^(−2t)·sin 3t]", "3/((s + 2)² + 3²)")]));

    // Rozdział: transformata pochodnej (W5) z wyprowadzeniem przez całkowanie przez części.
    private static TheorySection Derivative() => new(
        "derivative",
        "Transformata pochodnej",
        "Wzór wynika z całkowania przez części: ∫u′v = [uv] − ∫uv′ z u = f(t), v = e^(−st). Wyraz e^(−st)f(t) znika w nieskończoności (rząd wykładniczy), "
            + "a w zerze daje f(0⁺). Warunki początkowe z zadania są w 0⁺. Druga pochodna to dwukrotne użycie wzoru.",
        [
            // Pierwsza pochodna.
            Equation("ℒ[f′(t)]", "sF(s) − f(0⁺)"),
            // Druga pochodna.
            Equation("ℒ[f″(t)]", "s²F(s) − s·f(0⁺) − f′(0⁺)"),
            // Pochodna rzędu n.
            PropertyFormula(5),
        ],
        [
            // Pierwsza pochodna przez części.
            Derive("W5", "ℒ[f′(t)]", "∫₀^∞ f′(t)·e^(−st) dt", "[f(t)·e^(−st)]₀^∞ + s·∫₀^∞ f(t)·e^(−st) dt", "−f(0⁺) + sF(s)", "sF(s) − f(0⁺)"),
            // Druga pochodna przez dwukrotne użycie.
            Derive("W5", "ℒ[f″(t)]", "s·ℒ[f′(t)] − f′(0⁺)", "s(sF(s) − f(0⁺)) − f′(0⁺)", "s²F(s) − s·f(0⁺) − f′(0⁺)"),
        ],
        new TheoryExample("Zadanie 5: v(0⁺) = 2, v′(0⁺) = 4.", [Equation("ℒ[v″]", "s²V(s) − 2s − 4"), Equation("ℒ[v′]", "sV(s) − 2")]));

    // Rozdział: twierdzenia o wartości początkowej i końcowej z warunkami.
    private static TheorySection ValueTheorems() => new(
        "value-theorems",
        "Twierdzenia o wartości początkowej i końcowej",
        "W10: f(0⁺) z transformaty, gdy granica istnieje; dla F(s) właściwej (stopień licznika < stopień mianownika) sF(s) ma granicę skończoną. "
            + "W11: wartość końcowa tylko wtedy, gdy wszystkie bieguny sF(s) mają Re < 0. Dla sin ωt: sF(s) = ωs/(s² + ω²) → 0, a granica f(t) nie istnieje, więc W11 nie wolno użyć.",
        [PropertyFormula(10), PropertyFormula(11)],
        [],
        new TheoryExample("Zadanie 1: F(s) = 2/(s²(3s + 1)), wynik f(t) = 2t − 6 + 6e^(−t/3).", [Equation("f(0⁺)", "−6 + 6", "0"), Equation("lim_(s→∞) sF(s)", "lim_(s→∞) 2/(s(3s + 1))", "0")]));

    // Rozdział: splot (twierdzenie Borela).
    private static TheorySection Convolution() => new(
        "convolution",
        "Splot (twierdzenie Borela)",
        "Iloczyn transformat to transformata splotu. Splot pozwala odwrócić iloczyn dwóch znanych transformat bez rozkładu na ułamki.",
        [PropertyFormula(9), Equation("(f∗g)(t)", "∫₀ᵗ f(u)·g(t − u) du", "(g∗f)(t)")],
        [],
        new TheoryExample("1/(s(s + 1)) = (1/s)·(1/(s + 1)), więc oryginał to splot 1(t) i e^(−t).", [Equation("ℒ⁻¹[1/(s(s + 1))]", "∫₀ᵗ 1·e^(−u) du", "1 − e^(−t)")]));

    // Rozdział: transformata odwrotna przez residua.
    private static TheorySection Residues() => new(
        "residues",
        "Transformata odwrotna przez residua",
        "Dla F(s) właściwej oryginał to suma residuów F(s)·e^(st) we wszystkich biegunach sₖ (krotności nₖ). Przy biegunie pojedynczym czynnik (s − sₖ) skracamy z mianownikiem. "
            + "Przy biegunie n-krotnym liczymy pochodną rzędu n − 1; d/ds e^(st) = t·e^(st), bo zmienną jest s. Czynnik liniowy sprowadzamy do postaci (s − sₖ): 3s + 1 = 3(s + ⅓).",
        [
            // Suma residuów.
            Equation("f(t)", "Σₖ Res_(s=sₖ) [F(s)·e^(st)]"),
            // Biegun pojedynczy.
            Equation("Res_(s=sₖ) (n = 1)", "lim_(s→sₖ) (s − sₖ)·F(s)·e^(st)"),
            // Biegun n-krotny.
            Equation("Res_(s=sₖ) (n-krotny)", "1/(n − 1)! · lim_(s→sₖ) dⁿ⁻¹/dsⁿ⁻¹ [(s − sₖ)ⁿ·F(s)·e^(st)]"),
            // Para zespolona.
            Equation("Res_(σ+jω) + Res_(σ−jω)", "2·Re[Res_(s=σ+jω) F(s)·e^(st)]", "e^(σt)(A cos ωt + B sin ωt)"),
        ],
        [],
        new TheoryExample(
            "Zadanie 1: F(s) = 2/(s²(3s + 1)) = (2/3)·1/(s²(s + ⅓)); s₁ = 0 (n₁ = 2), s₂ = −⅓ (n₂ = 1).",
            [
                // Biegun podwójny.
                Equation("Res_(s=0)", "d/ds [(2/3)·e^(st)/(s + ⅓)]|ₛ₌₀", "2t − 6"),
                // Biegun pojedynczy.
                Equation("Res_(s=−⅓)", "(2/3)·e^(−t/3)/(−⅓)²", "6e^(−t/3)"),
                // Wynik.
                Equation("f(t)", "2t − 6 + 6e^(−t/3)", "6(⅓t − 1 + e^(−t/3))"),
            ]));

    // Rozdział: ułamki proste i ich związek z residuami.
    private static TheorySection PartialFractions() => new(
        "partial-fractions",
        "Ułamki proste i residua",
        "F(s) właściwą rozkładamy na ułamki proste; biegun k-krotny daje k ułamków. Współczynnik przy 1/(s − sₖ) bieguna pojedynczego to residuum F(s) w sₖ, "
            + "więc obie metody dają ten sam oryginał; każdy ułamek odwracamy z tablicy (T5, T6). Stałe można też znaleźć porównaniem współczynników liczników.",
        [
            // Postać rozkładu.
            Equation("F(s)", "Σₖ Σⱼ Aₖⱼ/(s − sₖ)ʲ"),
            // Współczynnik.
            Equation("Aₖⱼ", "1/(nₖ − j)! · lim_(s→sₖ) d^(nₖ−j)/ds^(nₖ−j) [(s − sₖ)^(nₖ)·F(s)]"),
            // Biegun pojedynczy: residuum.
            Equation("Aₖ (n = 1)", "lim_(s→sₖ) (s − sₖ)·F(s)", "Res_(s=sₖ) F(s)"),
        ],
        [],
        new TheoryExample("Zadanie 5: licznik przepisany pod mianownik.", [Equation("(2s + 12)/(s + 2)²", "(2(s + 2) + 8)/(s + 2)²", "2/(s + 2) + 8/(s + 2)²")]));

    // Rozdział: dopełnienie do kwadratu.
    private static TheorySection CompletingSquare() => new(
        "completing-square",
        "Dopełnienie do kwadratu",
        "Trójmian bez pierwiastków rzeczywistych (Δ < 0) zapisujemy jako (s + p/2)² + ω². Licznik As + B rozpisujemy tak, żeby pojawiło się s + p/2; "
            + "potem pozycje T10 i T9 (cosinus i sinus z tłumieniem, W2).",
        [
            // Trójmian.
            Equation("s² + ps + q", "(s + p/2)² + ω²", "ω² = q − p²/4"),
            // Licznik.
            Equation("As + B", "A(s + p/2) + (B − Ap/2)"),
            // Pozycje T10 i T9.
            TableFormula(10),
            // Sinus z tłumieniem.
            TableFormula(9),
        ],
        [],
        new TheoryExample(
            "Zadanie 6: (s + 4)/(s² + 4s + 13).",
            [Equation("(s + 4)/(s² + 4s + 13)", "(s + 2)/((s + 2)² + 3²) + ⅔ · 3/((s + 2)² + 3²)"), Equation("ℒ⁻¹[(s + 4)/(s² + 4s + 13)]", "e^(−2t)(cos 3t + ⅔ sin 3t)")]));

    // Rozdział: metoda operatorowa rozwiązywania równań różniczkowych.
    private static TheorySection OperatorMethod() => new(
        "operator-method",
        "Metoda operatorowa rozwiązywania równań różniczkowych",
        "1. Zapisujemy równanie i warunki początkowe w 0⁺. 2. Rozpisujemy transformatę każdego składnika po kolei (W5 dla pochodnych, tablica dla wymuszenia). "
            + "3. Przenosimy wyrazy z warunkami początkowymi i wyłączamy X(s) przed nawias: X(s)·M(s) = P(s). 4. X(s) = P(s)/M(s) odwracamy (residua, ułamki proste, dopełnienie do kwadratu). "
            + "5. Sprawdzamy warunki początkowe i podstawiamy wynik do równania.",
        [Equation("X(s)·M(s)", "P(s)"), Equation("X(s)", "P(s)/M(s)"), Equation("x(t)", "ℒ⁻¹[X(s)]")],
        [],
        new TheoryExample(
            "Zadanie 5: v″ + 4v′ + 4v = 0, v(0⁺) = 2, v′(0⁺) = 4.",
            [
                // Równanie w dziedzinie s.
                Equation("s²V(s) − 2s − 4 + 4(sV(s) − 2) + 4V(s)", "0"),
                // V(s).
                Equation("V(s)(s² + 4s + 4)", "2s + 12"),
                // Wynik.
                Equation("v(t)", "2e^(−2t) + 8te^(−2t)", "2e^(−2t)(1 + 4t)"),
            ]));

    // Równanie z napisów: strony oddzielone znakiem =.
    private static MathNode Equation(params string[] sides) => MathNode.EquationOf(sides.Select(side => (MathNode)new MathNode.Text(side)));

    // Wyprowadzenie w jednej linii: kolejne równe sobie wyrażenia, ostatnie to wzór z tablicy albo własności.
    private static TheoryDerivation Derive(string reference, params string[] chain) => new(reference, [Equation(chain)], chain[^1]);
}
