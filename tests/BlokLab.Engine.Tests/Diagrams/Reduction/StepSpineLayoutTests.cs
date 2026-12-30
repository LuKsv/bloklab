using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

/// <summary>
/// The pictures of the steps, as the program shows them, are built on one fixed main path: the input and the output do
/// not move, the main path is one straight row, an element of it that stays keeps its column, and no wire lies on another.
/// </summary>
public class StepSpineLayoutTests
{
    public static TheoryData<string> Files() => ExampleReductionTests.Files();

    private static readonly ReductionOptions Shown = new() { ClearerLayout = true };

    private static Diagram Load(string file) =>
        AutoLayout.Arrange(BlokScriptParser.Parse(File.ReadAllText(Path.Combine(RepositoryFiles.PathOf("examples"), file))));

    private static IEnumerable<(string Pair, ReductionResult Result, string[] Ends)> Solved(string file)
    {
        Diagram diagram = Load(file);
        foreach (DiagramExpectation pair in diagram.Expectations)
        {
            yield return ($"{file} {pair.OutputName}/{pair.InputName}", ReductionEngine.Solve(diagram, pair.InputName, pair.OutputName, Shown), [pair.InputName, pair.OutputName]);
        }
    }

    private static int CenterY(Element element) => element.Position.Y + (new ElementGeometry(element).Bounds.Height / 2);

    [Theory]
    [MemberData(nameof(Files))]
    public void TheInputAndTheOutput_StayInPlace_InEveryStep(string file)
    {
        foreach ((string pair, ReductionResult result, string[] ends) in Solved(file))
        {
            Diagram[] pictures = [.. result.Steps.SelectMany(step => new[] { step.Before.Diagram, step.After.Diagram })];
            foreach (Diagram picture in pictures)
            {
                foreach (Element end in picture.Elements.Where(e => e is InputElement or OutputElement && ends.Contains(e.Name)))
                {
                    Element first = pictures[0].Elements.Single(e => e.Id == end.Id);
                    Assert.True(first.Position == end.Position, $"{pair}: {end.Name} {first.Position} → {end.Position}");
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void TheMainPath_IsOneStraightRow_AndKeepsItsColumns(string file)
    {
        foreach ((string pair, ReductionResult result, string[] ends) in Solved(file))
        {
            int number = 0;
            foreach (ReductionStep step in result.Steps)
            {
                number++;
                Diagram before = step.Before.Diagram;
                Diagram after = step.After.Diagram;
                Element input = after.FindByName(ends[0])!;
                int row = CenterY(input);
                Assert.Equal(row, CenterY(before.Elements.Single(e => e.Id == input.Id)));
                Assert.Equal(row, CenterY(after.FindByName(ends[1])!));

                // An element of the main row that is still there after the step stands in the same column and row.
                foreach (Element was in before.Elements.Where(e => CenterY(e) == row && e is not BranchElement))
                {
                    if (after.Elements.FirstOrDefault(e => e.Id == was.Id) is { } still && CenterY(still) == row)
                    {
                        Assert.True(was.Position.X == still.Position.X, $"{pair} krok {number} {step.RuleId}: {was.Name} {was.Position.X} → {still.Position.X}");
                    }
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void EveryShownStep_HasNoWireOnAnotherWire_NorThroughAnElement(string file)
    {
        List<string> problems = [];
        foreach ((string pair, ReductionResult result, _) in Solved(file))
        {
            int number = 0;
            foreach (ReductionStep step in result.Steps)
            {
                number++;
                problems.AddRange(StepWireOverlapTests.Problems(step.Before.Diagram, edges: true).Concat(StepWireOverlapTests.Problems(step.After.Diagram, edges: true))
                    .Distinct().Select(problem => $"{pair} krok {number} {step.RuleId}: {problem}"));
                Assert.True(ReferenceEquals(step.After.Diagram, Tidy.Resolve(step.After.Diagram)), $"{pair} krok {number}: elementy na sobie");
            }
        }

        Assert.Empty(problems);
    }

    [Theory]
    [MemberData(nameof(Files))]
    public void EveryLoop_FitsUnderTheStretchOfTheMainPathBetweenItsEnds_AndNoWireGoesPastTheOutput(string file)
    {
        List<string> problems = [];
        foreach ((string pair, ReductionResult result, string[] ends) in Solved(file))
        {
            int number = 0;
            foreach (ReductionStep step in result.Steps)
            {
                number++;
                Diagram picture = step.After.Diagram;
                problems.AddRange(LoopsOutsideTheirStretch(picture).Select(problem => $"{pair} krok {number} {step.RuleId}: {problem}"));
                int output = new ElementGeometry(picture.FindByName(ends[1])!).Bounds.X;
                problems.AddRange(WireRouter.RouteAll(picture)
                    .Where(route => route.Value.Any(point => point.X > output))
                    .Select(route => $"{pair} krok {number} {step.RuleId}: {route.Key} past the output"));
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    // The groups of elements off the main row, each with the elements of the main row it is wired to: a group wired to two
    // or more of them (a loop or a parallel branch, without inputs or outputs of its own) lies within the stretch between
    // the leftmost and the rightmost.
    private static IEnumerable<string> LoopsOutsideTheirStretch(Diagram diagram)
    {
        Dictionary<string, Element> byId = diagram.Elements.ToDictionary(element => element.Id, StringComparer.Ordinal);
        HashSet<string> off = [.. diagram.Elements.Where(element => !StepSpineLayout.OnMainRow(element)).Select(element => element.Id)];
        HashSet<string> seen = new(StringComparer.Ordinal);
        foreach (string first in off.Order(StringComparer.Ordinal))
        {
            if (!seen.Add(first))
            {
                continue;
            }

            List<string> group = [first];
            HashSet<string> anchors = new(StringComparer.Ordinal);
            for (int index = 0; index < group.Count; index++)
            {
                foreach (Wire wire in diagram.Wires.Where(wire => wire.From.ElementId == group[index] || wire.To.ElementId == group[index]))
                {
                    string other = wire.From.ElementId == group[index] ? wire.To.ElementId : wire.From.ElementId;
                    if (!off.Contains(other))
                    {
                        anchors.Add(other);
                    }
                    else if (seen.Add(other))
                    {
                        group.Add(other);
                    }
                }
            }

            // Only loops and branches: a group with an input or output of its own is the rest of a larger diagram.
            if (anchors.Count < 2 || group.Any(id => byId[id] is InputElement or OutputElement))
            {
                continue;
            }

            int left = anchors.Min(id => new ElementGeometry(byId[id]).Center.X);
            int right = anchors.Max(id => new ElementGeometry(byId[id]).Center.X);
            foreach (BlockElement block in group.Select(id => byId[id]).OfType<BlockElement>())
            {
                GridRectangle bounds = new ElementGeometry(block).Bounds;
                if (bounds.X < left || bounds.Right > right)
                {
                    yield return $"{block.Name} [{bounds.X}, {bounds.Right}] outside [{left}, {right}]";
                }
            }
        }
    }

    [Fact]
    public void ANewBlock_TakesTheColumnOfTheFirstElementItReplaces()
    {
        Diagram diagram = AutoLayout.Arrange(BlokScriptParser.Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> G3 -> Y\n"));
        ReductionResult result = ReductionEngine.Solve(diagram, "U", "Y", Shown);

        ReductionStep first = result.Steps[0];
        int g1 = first.Before.Diagram.FindByName("G1")!.Position.X;
        Element merged = first.After.Diagram.Elements.OfType<BlockElement>().First(block => first.Highlights.Added.Contains(block.Id));
        Assert.Equal(g1, merged.Position.X);
        Assert.Equal(first.Before.Diagram.FindByName("Y")!.Position, first.After.Diagram.FindByName("Y")!.Position);
    }

    [Fact]
    public void TheSteps_AreTheSame_WhenTwentyCopiesAreSolvedAtOnce()
    {
        Diagram diagram = Load("22-kolokwium-b-sumator-w-sprzezeniu.blok");
        DiagramExpectation pair = diagram.Expectations[0];
        string[] steps = new string[20];

        Parallel.For(0, steps.Length, new ParallelOptions { MaxDegreeOfParallelism = 2 }, index => steps[index] = string.Join('\n', ReductionEngine.Solve(diagram, pair.InputName, pair.OutputName, Shown).Steps
            .Select(step => step.RuleId + ": " + BlokScriptPrinter.Print(step.After.Diagram))));

        Assert.Single(steps.Distinct(StringComparer.Ordinal));
    }
}
