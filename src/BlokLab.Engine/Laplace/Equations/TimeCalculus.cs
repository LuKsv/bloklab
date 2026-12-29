// Kolekcje niezmienne; potem przestrzeń nazw algebry.
using System.Collections.Immutable;
using BlokLab.Algebra;

// Przestrzeń nazw równań różniczkowych.
namespace BlokLab.Engine.Laplace.Equations;

/// <summary>Exact calculus on sums of table entries <see cref="ParamTimeTerm"/>: derivative, value at 0, like terms.</summary>
// Działania na funkcjach czasu: pochodna, wartość w 0, iloczyn; klasa statyczna.
public static class TimeCalculus
{
    /// <summary>The derivative with respect to t (like terms combined, zeros dropped).</summary>
    // Pochodna sumy wyrazów.
    public static ImmutableArray<ParamTimeTerm> Derivative(IEnumerable<ParamTimeTerm> terms) =>
        // Rozpisana reguła iloczynu, potem uproszczona suma.
        Combine(ProductRule(terms));

    /// <summary>
    /// The derivative written out by the product rule, before like terms are added:
    /// (c tⁿ e^(pt))′ = c n tⁿ⁻¹ e^(pt) + c p tⁿ e^(pt), and the same for sine and cosine (LRR-007).
    /// </summary>
    // Pochodna rozpisana regułą iloczynu (bez łączenia wyrazów).
    public static ImmutableArray<ParamTimeTerm> ProductRule(IEnumerable<ParamTimeTerm> terms)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(terms);
        // Wynik.
        var result = new List<ParamTimeTerm>();
        // Dla każdego wyrazu…
        foreach (ParamTimeTerm term in terms)
        {
            // …współczynnik…
            RationalFunction c = term.Coefficient;
            // …według kształtu…
            switch (term.Shape)
            {
                // …zwykły…
                case TimeShape.Plain:
                    // (c tⁿ e^(pt))′ = c n tⁿ⁻¹ e^(pt) + c p tⁿ e^(pt).
                    if (term.Power > 0)
                    {
                        // …n·tⁿ⁻¹…
                        result.Add(new ParamTimeTerm(c * term.Power, term.Power - 1, term.Rate));
                    }

                    // …p·tⁿ…
                    result.Add(new ParamTimeTerm(c * term.Rate, term.Power, term.Rate));
                    // …dalej.
                    break;
                // …sinus…
                case TimeShape.Sine:
                    // (c tⁿe^(pt) sin ωt)′ = c n tⁿ⁻¹e^(pt) sin ωt + c p tⁿe^(pt) sin ωt + c ω tⁿe^(pt) cos ωt.
                    if (term.Power > 0)
                    {
                        // …n·tⁿ⁻¹…
                        result.Add(new ParamTimeTerm(c * term.Power, term.Power - 1, term.Rate, TimeShape.Sine, term.Frequency));
                    }

                    // …p·tⁿ…
                    result.Add(new ParamTimeTerm(c * term.Rate, term.Power, term.Rate, TimeShape.Sine, term.Frequency));
                    // …ω·cos…
                    result.Add(new ParamTimeTerm(c * term.Frequency, term.Power, term.Rate, TimeShape.Cosine, term.Frequency));
                    // …dalej.
                    break;
                // …cosinus…
                default:
                    // (c tⁿe^(pt) cos ωt)′ = c n tⁿ⁻¹e^(pt) cos ωt + c p tⁿe^(pt) cos ωt − c ω tⁿe^(pt) sin ωt.
                    if (term.Power > 0)
                    {
                        // …n·tⁿ⁻¹…
                        result.Add(new ParamTimeTerm(c * term.Power, term.Power - 1, term.Rate, TimeShape.Cosine, term.Frequency));
                    }

                    // …p·tⁿ…
                    result.Add(new ParamTimeTerm(c * term.Rate, term.Power, term.Rate, TimeShape.Cosine, term.Frequency));
                    // …−ω·sin…
                    result.Add(new ParamTimeTerm(-(c * term.Frequency), term.Power, term.Rate, TimeShape.Sine, term.Frequency));
                    // …dalej.
                    break;
            }
        }

        // Bez wyrazów zerowych, w kolejności reguły.
        return [.. result.Where(term => !term.Coefficient.IsZero)];
    }

    /// <summary>The derivative of the given order (0 gives the terms combined).</summary>
    // Pochodna danego rzędu.
    public static ImmutableArray<ParamTimeTerm> Derivative(IEnumerable<ParamTimeTerm> terms, int order)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(terms);
        // Rząd nieujemny.
        ArgumentOutOfRangeException.ThrowIfNegative(order);
        // Start.
        ImmutableArray<ParamTimeTerm> result = Combine(terms);
        // Tyle razy…
        for (int i = 0; i < order; i++)
        {
            // …pochodna.
            result = Derivative(result);
        }

        // Wynik.
        return result;
    }

    /// <summary>The derivatives of orders 0 … <paramref name="order"/>, each from the one before (LRR-022: not from the start every time).</summary>
    // Pochodne rzędu 0…order, każda z poprzedniej.
    public static ImmutableArray<ImmutableArray<ParamTimeTerm>> Derivatives(IEnumerable<ParamTimeTerm> terms, int order)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(terms);
        // Rząd nieujemny.
        ArgumentOutOfRangeException.ThrowIfNegative(order);
        // Zaczynamy od wyrazów zebranych.
        var result = ImmutableArray.CreateBuilder<ImmutableArray<ParamTimeTerm>>(order + 1);
        // Rząd 0.
        result.Add(Combine(terms));
        // Każdy następny…
        for (int i = 1; i <= order; i++)
        {
            // …pochodna poprzedniego.
            result.Add(Derivative(result[i - 1]));
        }

        // Wynik.
        return result.MoveToImmutable();
    }

    /// <summary>The value at t = 0⁺: the coefficients of the terms without t, sines give 0.</summary>
    // Wartość w t = 0⁺.
    public static RationalFunction ValueAtZero(IEnumerable<ParamTimeTerm> terms)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(terms);
        // Tylko wyrazy bez t i bez sinusa.
        return Surds.Reduce(terms.Where(t => t.Power == 0 && t.Shape != TimeShape.Sine).Aggregate(RationalFunction.Zero, (sum, t) => sum + t.Coefficient));
    }

    /// <summary>Like terms (same power, rate, shape and frequency) added, zero terms dropped; the first occurrence keeps its place.</summary>
    // Łączy wyrazy podobne (stała kolejność pierwszego wystąpienia).
    public static ImmutableArray<ParamTimeTerm> Combine(IEnumerable<ParamTimeTerm> terms)
    {
        // Nie null.
        ArgumentNullException.ThrowIfNull(terms);
        // Kolejność.
        var order = new List<(int Power, RationalFunction Rate, TimeShape Shape, RationalFunction Frequency)>();
        // Sumy.
        var sums = new Dictionary<(int, RationalFunction, TimeShape, RationalFunction), RationalFunction>();
        // Dla każdego wyrazu…
        foreach (ParamTimeTerm term in terms)
        {
            // …klucz…
            var key = (term.Power, term.Rate, term.Shape, term.Frequency);
            // …już jest…
            if (sums.TryGetValue(key, out RationalFunction? sum))
            {
                // …dodajemy…
                sums[key] = Surds.Reduce(sum + term.Coefficient);
            }
            // …albo…
            else
            {
                // …nowy…
                sums[key] = term.Coefficient;
                // …do kolejności.
                order.Add(key);
            }
        }

        // Niezerowe w kolejności.
        return [.. order.Where(key => !sums[key].IsZero).Select(key => new ParamTimeTerm(sums[key], key.Power, key.Rate, key.Shape, key.Frequency))];
    }

    /// <summary>
    /// The product of two table entries as a sum of entries: one entry (<c>t · sin ωt</c>, <c>e^(at) · cos ωt</c>), or for
    /// two sines and cosines the product-to-sum formulas: sin α·cos β = ½[sin(α + β) + sin(α − β)],
    /// sin α·sin β = ½[cos(α − β) − cos(α + β)], cos α·cos β = ½[cos(α − β) + cos(α + β)] (so sin² t = ½ − ½ cos 2t).
    /// </summary>
    // Iloczyn dwóch wyrazów (sin·cos zamieniany na sumę).
    public static ImmutableArray<ParamTimeTerm> Product(ParamTimeTerm left, ParamTimeTerm right)
    {
        // Lewy nie null.
        ArgumentNullException.ThrowIfNull(left);
        // Prawy nie null.
        ArgumentNullException.ThrowIfNull(right);
        // Prosty iloczyn…
        if (Multiply(left, right) is { } single)
        {
            // …jeden wyraz.
            return [single];
        }

        // Połowa iloczynu współczynników.
        RationalFunction half = left.Coefficient * right.Coefficient * ParamValue.Of(new BigRational(1, 2));
        // Potęga t.
        int power = left.Power + right.Power;
        // Wykładnik e.
        RationalFunction rate = left.Rate + right.Rate;
        // Różnica ω.
        RationalFunction difference = left.Frequency - right.Frequency;
        // Suma ω.
        RationalFunction sum = left.Frequency + right.Frequency;
        // Wyrazy.
        var terms = new List<ParamTimeTerm>();
        // Funkcja lokalna: dodaje sin albo cos.
        void Add(TimeShape shape, RationalFunction coefficient, RationalFunction frequency)
        {
            // ω = 0…
            if (frequency.IsZero)
            {
                // cos 0 = 1, sin 0 = 0.
                if (shape == TimeShape.Cosine)
                {
                    // …stała…
                    terms.Add(new ParamTimeTerm(coefficient, power, rate));
                }

                // …koniec.
                return;
            }

            // Ujemne ω…
            bool negative = ParamValue.IsNegative(frequency);
            // …znak dla sinusa…
            RationalFunction sign = negative && shape == TimeShape.Sine ? -coefficient : coefficient;
            // …wyraz.
            terms.Add(new ParamTimeTerm(sign, power, rate, shape, negative ? -frequency : frequency));
        }

        // Według kształtów…
        switch (left.Shape, right.Shape)
        {
            // …sin·sin…
            case (TimeShape.Sine, TimeShape.Sine):
                // …cos różnicy…
                Add(TimeShape.Cosine, half, difference);
                // …minus cos sumy…
                Add(TimeShape.Cosine, -half, sum);
                // …dalej.
                break;
            // …cos·cos…
            case (TimeShape.Cosine, TimeShape.Cosine):
                // …cos różnicy…
                Add(TimeShape.Cosine, half, difference);
                // …cos sumy…
                Add(TimeShape.Cosine, half, sum);
                // …dalej.
                break;
            // …sin·cos…
            case (TimeShape.Sine, _):
                // …sin sumy…
                Add(TimeShape.Sine, half, sum);
                // …sin różnicy…
                Add(TimeShape.Sine, half, difference);
                // …dalej.
                break;
            // …cos·sin…
            default:
                // …sin sumy…
                Add(TimeShape.Sine, half, sum);
                // …minus sin różnicy…
                Add(TimeShape.Sine, -half, difference);
                // …dalej.
                break;
        }

        // Wynik.
        return Combine(terms);
    }

    /// <summary>The product of two table entries when it is again one (<c>tⁿe^(at) · tᵐe^(bt)</c>, <c>t · e^(bt) sin ωt</c>), otherwise null.</summary>
    // Iloczyn, gdy co najwyżej jeden jest trygonometryczny; inaczej null.
    public static ParamTimeTerm? Multiply(ParamTimeTerm left, ParamTimeTerm right)
    {
        // Lewy nie null.
        ArgumentNullException.ThrowIfNull(left);
        // Prawy nie null.
        ArgumentNullException.ThrowIfNull(right);
        // Dwa trygonometryczne…
        if (left.Shape != TimeShape.Plain && right.Shape != TimeShape.Plain)
        {
            // …null.
            return null;
        }

        // Zwykły i drugi.
        (ParamTimeTerm plain, ParamTimeTerm other) = left.Shape == TimeShape.Plain ? (left, right) : (right, left);
        // Iloczyn.
        return new ParamTimeTerm(left.Coefficient * right.Coefficient, plain.Power + other.Power, plain.Rate + other.Rate, other.Shape, other.Frequency);
    }
}
