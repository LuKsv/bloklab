using System.Diagnostics;
using BlokLab.Algebra.Parsing;
using BlokLab.Engine.Laplace.Equations;
using BlokLab.Engine.Laplace.Notation;

namespace BlokLab.Engine.Tests.Laplace;

/// <summary>
/// Random texts for the task parsers (LWE-014): strings from the alphabet of tasks and random mutations of correct tasks.
/// The parsers never throw, always give a model or a Polish message with a range inside the text, and take less than 10 ms
/// per task on average. A failure names the seed, the case and the smallest text that still fails.
/// </summary>
public sealed class TaskParserFuzzTests
{
    private const int Seed = 14_2026;

    private const int Cases = 10_000;

    private static readonly string[] Pieces =
    [
        "0", "1", "2", "3", "1/2", "0,5", "x", "y", "z", "v", "t", "s", "a", "R", "+", "-", "−", "*", "/", "^", "(", ")", "=", ",", ";",
        "'", "′", "″", "e", "e^", "exp", "sin", "cos", "sinh", "sqrt", "δ(t)", "1(t)", "d/dt", "dx/dt", "d^2x/dt^2", "0+", "0⁺", "0-",
        "²", "½", " ", " ", "\n", "x(0)", "F(s)", "f(t)", "[", "]", "ℒ", "#", "splot", "∗", "...",
    ];

    private static readonly string[] Correct =
    [
        "F(s) = 2/(s^2(3s+1))",
        "Y(s) = 2/((s+2)(s-3)^2)",
        "1/2(dz/dt + z) = e^(-t), z(0+) = 2",
        "3x' + e^(-t) + x = 4, x(0+) = 1",
        "v'' + 4v' + 4v = 0, v(0+) = 2, v'(0+) = 4",
        "y'' + 4y' + 13y = 0, y(0+) = 1, y'(0+) = 0",
        "f(t) = 3te^(-2t)sin(3t)",
        "x' = -x + y\ny' = -y, x(0) = 1, y(0) = 0",
        "d^2x/dt^2 + x = 1(t - 2), x(0-) = 1, dx/dt(0-) = 0",
        "e^(-2s)/(s(s+1))",
    ];

    private static string RandomText(Random random)
    {
        int count = random.Next(1, 25);
        return string.Concat(Enumerable.Range(0, count).Select(_ => Pieces[random.Next(Pieces.Length)]));
    }

    private static string Mutation(Random random)
    {
        string text = Correct[random.Next(Correct.Length)];
        for (int n = random.Next(1, 4); n > 0; n--)
        {
            int at = random.Next(text.Length + 1);
            text = random.Next(4) switch
            {
                0 when text.Length > 0 => text.Remove(Math.Min(at, text.Length - 1), 1),
                1 => text.Insert(at, Pieces[random.Next(Pieces.Length)]),
                2 when at < text.Length => text[..at] + text[at..].Replace(text[at].ToString(), Pieces[random.Next(Pieces.Length)], StringComparison.Ordinal),
                _ => text[..at] + text[(at / 2)..],
            };
        }

        return text;
    }

    private static string? Failure(string text)
    {
        try
        {
            TaskClassification classification = TaskClassifier.Classify(text);
            if (classification.IsRecognized)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(classification.Message))
            {
                return "brak komunikatu";
            }

            TaskProblem problem = TaskDiagnostics.Explain(text, classification.Error ?? new ParseError(0, "?"));
            if (problem.Start < 0 || problem.Length < 0 || problem.Start + problem.Length > text.Length)
            {
                return $"zakres {problem.Start}+{problem.Length} poza tekstem długości {text.Length}";
            }

            if (problem.Message.Length == 0 || problem.Suggestion.Length == 0)
            {
                return "pusty opis albo propozycja";
            }

            string all = problem.Text.ToLowerInvariant();
            if (all.Contains("exception", StringComparison.Ordinal) || all.Contains("parse error", StringComparison.Ordinal) || all.Contains("null", StringComparison.Ordinal))
            {
                return $"komunikat techniczny: {problem.Text}";
            }

            _ = OdeParser.TryParseSystem(text, out _, out _);
            return null;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return $"wyjątek {exception.GetType().Name}: {exception.Message}";
        }
    }

    private static string Smallest(string text)
    {
        bool smaller = true;
        while (smaller)
        {
            smaller = false;
            for (int i = 0; i < text.Length; i++)
            {
                string candidate = text.Remove(i, 1);
                if (Failure(candidate) is not null)
                {
                    (text, smaller) = (candidate, true);
                    break;
                }
            }
        }

        return text;
    }

    [Fact]
    public void RandomTexts_NeverBreakTheParsers_AndGetAPolishMessageInsideTheText()
    {
        var random = new Random(Seed);
        var clock = Stopwatch.StartNew();
        TimeSpan slowest = TimeSpan.Zero;
        string slowestText = "";
        for (int i = 0; i < Cases; i++)
        {
            string text = i % 2 == 0 ? RandomText(random) : Mutation(random);
            TimeSpan before = clock.Elapsed;
            if (Failure(text) is { } why)
            {
                string smallest = Smallest(text);
                Assert.Fail($"Ziarno {Seed}, przypadek {i}: „{text}”: {why}\nNajmniejszy przypadek: „{smallest}”: {Failure(smallest)}");
            }

            TimeSpan spent = clock.Elapsed - before;
            if (spent > slowest)
            {
                (slowest, slowestText) = (spent, text);
            }
        }

        double average = clock.Elapsed.TotalMilliseconds / Cases;
        Assert.True(average < 10, $"Średnio {average:F2} ms na zadanie (najwolniej {slowest.TotalMilliseconds:F0} ms: „{slowestText}”).");
    }
}
