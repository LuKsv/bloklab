using System.Collections.Immutable;
using BlokLab.Algebra;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Inverse;
using BlokLab.Engine.Laplace.Notation;
using BlokLab.Engine.Laplace.Time;
using BlokLab.Engine.Numeric;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// All the methods on every model task (LWZ-006): an equation by the transform, by the classical method and by the RK45
/// simulation, with the substitution into the equation and the initial conditions; a system by the substitution into every
/// equation and its conditions; an original by every method that can be used (residues, simple fractions with the table)
/// and back by the transform; a forward transform back by the inverse; a convolution by the integral and by the transform.
/// A difference is reported with the task and the values of the methods.
/// </summary>
public sealed class LaplaceMethodsAgreementTests
{
    private static string Folder => RepositoryFiles.PathOf("examples/laplace");

    public static TheoryData<string> Files() => LaplaceExampleFilesTests.Files();

    private static bool Same(TimeExpr left, TimeExpr right) => LaplaceExampleFilesTests.TransformIsZero(left - right);

    private static bool Same(IEnumerable<ParamTimeTerm> left, IEnumerable<ParamTimeTerm> right) =>
        TimeCalculus.Combine(left.Concat(right.Select(term => term.WithCoefficient(-term.Coefficient)))).All(term => Surds.Reduce(term.Coefficient).IsZero);

    [Theory]
    [MemberData(nameof(Files))]
    public void EveryModelTask_AllMethodsAgree(string name)
    {
        Assert.True(TaskFileFormat.TryRead(File.ReadAllText(Path.Combine(Folder, name)), out TaskFile? file, out ParseError? error), error?.Message);
        var problems = new List<string>();

        foreach (FileTask task in file.Tasks)
        {
            string where = $"{name}, zadanie {task.Task.Number} ({task.Task.Text})";
            problems.AddRange(task.Task.Classification.Kind switch
            {
                LaplaceTaskKind.DifferentialEquation => Equation(task.Task.Text, where),
                LaplaceTaskKind.EquationSystem => System(task.Task.Text, where),
                LaplaceTaskKind.Inverse => Original(task.Task.Text, where),
                LaplaceTaskKind.Forward => Forward(task.Task.Text, where),
                LaplaceTaskKind.Convolution => Convolved(task.Task.Text, where),
                _ => [$"{where}: nieznany rodzaj zadania."],
            });
        }

        Assert.True(problems.Count == 0, string.Join('\n', problems));
    }

    // The transform, the classical method, the simulation, the substitution and the conditions.
    internal static IEnumerable<string> Equation(string text, string where)
    {
        Assert.True(OdeParser.TryParse(text, out OdeTask? task, out ParseError? error), $"{where}: {error?.Message}");
        LinearOde ode = task.Equation;
        ImmutableArray<RationalFunction> conditions = task.ConditionsOrZero();
        // A delay, an integral or a derivative of the input: the solution checks itself (no step may disagree).
        if (!ode.Shifted.IsEmpty || !ode.Integral.IsZero || !ode.Inputs.IsEmpty || task.Instant == ConditionInstant.BeforeStart)
        {
            SolvedSetTask solved = SetTaskSolver.Solve(new SetTask(1, text, 0, text.Length, null, TaskClassifier.Classify(text)));
            if (solved.Solution is null)
            {
                yield return $"{where}: {solved.Error}";
            }
            else if (solved.Solution.Steps.Any(step => step.Verdict?.StartsWith("niezgodne", StringComparison.Ordinal) == true) || solved.Solution.VerifiedBy.IsEmpty)
            {
                yield return $"{where}: sprawdzenie niezgodne albo brak sprawdzeń ({string.Join(", ", solved.Solution.VerifiedBy)})";
            }

            yield break;
        }

        if (!OdeSolver.TrySolve(ode, conditions, out OdeSolution? operational, out string? message))
        {
            yield return $"{where}: metoda operatorowa: {message}";
            yield break;
        }

        ImmutableArray<ParamTimeTerm> result = operational.Result;
        if (!OdeClassical.TrySolve(ode, conditions, 1, out ImmutableArray<ParamTimeTerm> classical, out _, out string? classicalError))
        {
            yield return $"{where}: metoda klasyczna: {classicalError}";
        }
        else if (!Same(classical, result))
        {
            yield return $"{where}: klasyczna {TimeExpr.From(classical)}, operatorowa {TimeExpr.From(result)}";
        }

        if (OdeRk45.Agrees(ode, conditions, result) != true)
        {
            yield return $"{where}: symulacja RK45 niezgodna (różnica {OdeRk45.MaxRelativeDifference(ode, conditions, result)})";
        }

        if (!OdeSubstitution.Holds(ode, result))
        {
            yield return $"{where}: podstawienie do równania: reszta {TimeExpr.From(OdeSubstitution.Residual(ode, result))}";
        }

        ImmutableArray<ImmutableArray<ParamTimeTerm>> derivatives = TimeCalculus.Derivatives(result, Math.Max(0, ode.Order - 1));
        for (int k = 0; k < ode.Order; k++)
        {
            if (TimeCalculus.ValueAtZero(derivatives[k]) != conditions[k])
            {
                yield return $"{where}: warunek x⁽{k}⁾(0⁺) = {conditions[k]}, z wyniku {TimeCalculus.ValueAtZero(derivatives[k])}";
            }
        }
    }

    // The solution of the system put into every equation, and its initial conditions.
    private static IEnumerable<string> System(string text, string where)
    {
        Assert.True(OdeParser.TryParseSystem(text, out OdeSystem? system, out ParseError? error), $"{where}: {error?.Message}");
        if (!OdeSystemSolver.TrySolve(system, out _, out var originals, out string? message))
        {
            yield return $"{where}: {message}";
            yield break;
        }

        var terms = new Dictionary<string, ImmutableArray<ParamTimeTerm>>(StringComparer.Ordinal);
        foreach ((string unknown, TimeExpr original) in originals)
        {
            ImmutableArray<ParamTimeTerm>? plain = original.ToTerms();
            Assert.True(plain is not null, $"{where}: {unknown}(t) = {original} nie jest sumą zwykłych wyrazów.");
            terms[unknown] = plain.Value;
        }

        for (int e = 0; e < system.Equations.Length; e++)
        {
            OdeSystemEquation equation = system.Equations[e];
            var residual = new List<ParamTimeTerm>();
            foreach ((string unknown, ImmutableArray<RationalFunction> coefficients) in equation.Coefficients)
            {
                ImmutableArray<ImmutableArray<ParamTimeTerm>> derivatives = TimeCalculus.Derivatives(terms[unknown], coefficients.Length - 1);
                for (int k = 0; k < coefficients.Length; k++)
                {
                    residual.AddRange(derivatives[k].Select(term => term.WithCoefficient(term.Coefficient * coefficients[k])));
                }
            }

            residual.AddRange(equation.Forcing.Select(term => term.WithCoefficient(-term.Coefficient)));
            if (!TimeCalculus.Combine(residual).All(term => Surds.Reduce(term.Coefficient).IsZero))
            {
                yield return $"{where}: równanie {e + 1} po podstawieniu: reszta {TimeExpr.From(TimeCalculus.Combine(residual))}";
            }
        }

        foreach ((string unknown, ImmutableSortedDictionary<int, RationalFunction> given) in system.Conditions)
        {
            foreach ((int k, RationalFunction value) in given)
            {
                RationalFunction fromResult = TimeCalculus.ValueAtZero(TimeCalculus.Derivative(terms[unknown], k));
                if (fromResult != value)
                {
                    yield return $"{where}: warunek {unknown}⁽{k}⁾(0) = {value}, z wyniku {fromResult}";
                }
            }
        }
    }

    // Every method of the inverse that can be used gives the same original, and its transform is F(s) again.
    internal static IEnumerable<string> Original(string text, string where)
    {
        Assert.True(TaskSFunctionParser.TryParse(text, out SFunctionTask? task, out ParseError? error), $"{where}: {error?.Message}");
        if (!task.Delay.IsZero)
        {
            if (!DelayedInverse.TrySolve([new DelayedImage(task.Function, task.Delay)], out TimeExpr? delayed, out string? message))
            {
                yield return $"{where}: opóźnienie: {message}";
            }
            else if (!SameImages(ImagesOf(delayed), [new DelayedImage(task.Function, task.Delay)]))
            {
                yield return $"{where}: transformata wyniku {delayed} nie daje F(s)";
            }

            yield break;
        }

        var results = new List<(string Method, TimeExpr Original)>();
        if (ResidueInverse.TrySolve(task.Function, out _, out _, out TimeExpr? residues, out _))
        {
            results.Add(("residua", residues));
        }

        if (CompletingSquare.TrySolve(task.Function, out TimeExpr? fractions))
        {
            results.Add(("ułamki proste i tablica", fractions));
        }

        if (results.Count == 0)
        {
            yield return $"{where}: żadna metoda nie dała oryginału";
            yield break;
        }

        foreach ((string method, TimeExpr original) in results.Skip(1))
        {
            if (!Same(original, results[0].Original))
            {
                yield return $"{where}: {method} {original}, {results[0].Method} {results[0].Original}";
            }
        }

        if (!SameImages(ImagesOf(results[0].Original), [new DelayedImage(task.Function, BigRational.Zero)]))
        {
            yield return $"{where}: transformata wyniku {results[0].Original} nie daje F(s)";
        }
    }

    // The transform term by term, then back by the inverse: the same function of time.
    private static IEnumerable<string> Forward(string text, string where)
    {
        Assert.True(TimeExprParser.TryParse(text, out TimeExpr? function, out _, out ParseError? error), $"{where}: {error?.Message}");
        List<DelayedImage> images = ImagesOf(function);
        List<DelayedImage> grouped = [.. images.GroupBy(image => image.Delay).OrderBy(group => group.Key)
            .Select(group => new DelayedImage(Surds.Reduce(group.Aggregate(RationalFunction.Zero, (sum, image) => sum + image.Function)), group.Key))
            .Where(image => !image.Function.IsZero)];
        if (!DelayedInverse.TrySolve(grouped, out TimeExpr? back, out string? message))
        {
            yield return $"{where}: odwrotna transformata obrazu: {message}";
        }
        else if (!Same(back, function))
        {
            yield return $"{where}: ℒ⁻¹ obrazu daje {back}, a funkcja to {function}";
        }
    }

    // The convolution integral and the transform (W9).
    private static IEnumerable<string> Convolved(string text, string where)
    {
        string[] factors = text[(text.IndexOf('=', StringComparison.Ordinal) + 1)..].Split('∗');
        Assert.True(TimeExprParser.TryParse(factors[0].Trim(), out TimeExpr? f, out ParseError? error), $"{where}: {error?.Message}");
        Assert.True(TimeExprParser.TryParse(factors[1].Trim(), out TimeExpr? g, out error), $"{where}: {error?.Message}");
        TimeExpr? integral = Convolution.TryOf(f, g);
        if (integral is null || !Convolution.TryByTransform(f, g, out TimeExpr? byTransform))
        {
            yield return $"{where}: jedna z dróg splotu się nie udała";
        }
        else if (!Same(integral, byTransform))
        {
            yield return $"{where}: z całki {integral}, przez transformatę {byTransform}";
        }
    }

    private static List<DelayedImage> ImagesOf(TimeExpr function)
    {
        var images = new List<DelayedImage>();
        foreach (TimeExprTerm term in function.Terms)
        {
            Assert.True(PropertyTransform.TryTransform(term, out TermTransform? transform), $"brak transformaty składnika {term}");
            images.Add(transform.Image);
        }

        return images;
    }

    private static bool SameImages(IEnumerable<DelayedImage> left, IEnumerable<DelayedImage> right)
    {
        var sums = new SortedDictionary<BigRational, RationalFunction>();
        foreach ((DelayedImage image, bool add) in left.Select(image => (image, true)).Concat(right.Select(image => (image, false))))
        {
            RationalFunction value = add ? image.Function : -image.Function;
            sums[image.Delay] = sums.TryGetValue(image.Delay, out RationalFunction? sum) ? sum + value : value;
        }

        return sums.Values.All(sum => Surds.Reduce(sum).IsZero);
    }
}
