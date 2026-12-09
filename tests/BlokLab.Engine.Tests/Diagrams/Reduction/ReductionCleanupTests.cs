using BlokLab.Algebra;
using BlokLab.Engine.Diagrams;
using BlokLab.Engine.Diagrams.Layout;
using BlokLab.Engine.Diagrams.Reduction;
using BlokLab.Engine.Diagrams.Script;
using BlokLab.Engine.Diagrams.SignalFlow;

namespace BlokLab.Engine.Tests.Diagrams.Reduction;

public class ReductionCleanupTests
{
    private static Diagram Parse(string script) => BlokScriptParser.Parse(script);

    // Transfer function of every input -> output pair, with block values put in.
    private static Dictionary<string, RationalFunction?> Transfers(Diagram diagram)
    {
        Dictionary<string, RationalFunction?> result = [];
        foreach (InputElement input in diagram.Elements.OfType<InputElement>())
        {
            foreach (OutputElement output in diagram.Elements.OfType<OutputElement>())
            {
                MasonResult mason = MasonSolver.Solve(diagram, input.Name, output.Name);
                result[$"{input.Name}->{output.Name}"] = mason.ValueSubstitutedResult ?? mason.Result;
            }
        }

        return result;
    }

    private static void AssertSameTransfers(Diagram before, Diagram after) => Assert.Equal(Transfers(before), Transfers(after));

    private static BlockElement NewBlock(string id, int x) => new(id, id, new GridPoint(x, 0), null, Orientation.Right);

    [Fact]
    public void SumWithOnePlusInput_IsRemoved()
    {
        Diagram diagram = Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> Y\nG1 = 2\n");

        CleanupResult result = ReductionCleanup.Run(ReductionState.Start(diagram));

        Assert.DoesNotContain(result.State.Diagram.Elements, e => e is SumElement);
        CleanupAction action = Assert.Single(result.Actions);
        Assert.Equal("single-plus-sum", action.Kind);
        Assert.Contains("S1", action.Description, StringComparison.Ordinal);
        Assert.Single(result.Removed);
        AssertSameTransfers(diagram, result.State.Diagram);
    }

    [Fact]
    public void BlockWithTransferOne_IsRemoved()
    {
        Diagram diagram = Parse("wejścia: U\nwyjścia: Y\nU -> G1 -> G2 -> Y\nG1 = 1\nG2 = 3\n");
        ReductionState state = ReductionState.Start(diagram).WithTransfer(diagram.FindByName("G1")!.Id, RationalFunction.One);

        CleanupResult result = ReductionCleanup.Run(state);

        Assert.Equal(["G2"], result.State.Diagram.Elements.OfType<BlockElement>().Select(b => b.Name));
        Assert.Equal("unit-block", Assert.Single(result.Actions).Kind);
        Assert.False(result.State.Transfers.ContainsKey(diagram.FindByName("G1")!.Id));
        AssertSameTransfers(diagram, result.State.Diagram);
    }

    [Fact]
    public void BranchWithOneWayOut_IsRemoved()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("u", "U", default)).AddElement(new BranchElement("p", "P1", new GridPoint(4, 0)))
            .AddElement(NewBlock("g", 6)).AddElement(new OutputElement("y", "Y", new GridPoint(14, 0)))
            .Connect(PortRef.Out("u"), PortRef.In("p")).Connect(PortRef.Out("p"), PortRef.In("g")).Connect(PortRef.Out("g"), PortRef.In("y"));

        CleanupResult result = ReductionCleanup.Run(ReductionState.Start(diagram));

        Assert.DoesNotContain(result.State.Diagram.Elements, e => e is BranchElement);
        Assert.Equal("single-output-branch", Assert.Single(result.Actions).Kind);
        Assert.Single(result.State.Diagram.Wires, w => w.From.ElementId == "u" && w.To.ElementId == "g");
    }

    [Fact]
    public void NeighbouringBranches_AreMerged_AndTheOutputsKeepTheirSignal()
    {
        Diagram diagram = Diagram.Empty
            .AddElement(new InputElement("u", "U", default))
            .AddElement(new BranchElement("p1", "P1", new GridPoint(4, 0))).AddElement(new BranchElement("p2", "P2", new GridPoint(6, 0)))
            .AddElement(new OutputElement("y1", "Y1", new GridPoint(10, 0))).AddElement(new OutputElement("y2", "Y2", new GridPoint(10, 4)))
            .AddElement(new OutputElement("y3", "Y3", new GridPoint(10, 8)))
            .Connect(PortRef.Out("u"), PortRef.In("p1")).Connect(PortRef.Out("p1"), PortRef.In("p2"))
            .Connect(PortRef.Out("p1"), PortRef.In("y3"))
            .Connect(PortRef.Out("p2"), PortRef.In("y1")).Connect(PortRef.Out("p2"), PortRef.In("y2"));

        CleanupResult result = ReductionCleanup.Run(ReductionState.Start(diagram));

        BranchElement only = Assert.Single(result.State.Diagram.Elements.OfType<BranchElement>());
        Assert.Equal("p1", only.Id);
        Assert.Equal("merged-branches", Assert.Single(result.Actions).Kind);
        Assert.Equal(3, result.State.Diagram.Wires.Count(w => w.From.ElementId == "p1"));
        AssertSameTransfers(diagram, result.State.Diagram);
    }

    [Fact]
    public void SumWithOneMinusInput_ThroughBlocksToAnotherSum_MovesTheSign()
    {
        Diagram diagram = Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> -S2\nS2 -> H1 -> S1\nG1 = 2\nH1 = 3\n");
        SumElement s1Before = (SumElement)diagram.FindByName("S1")!;
        Assert.Equal([Sign.Plus, Sign.Plus], s1Before.Inputs.Select(i => i.Sign));

        CleanupResult result = ReductionCleanup.Run(ReductionState.Start(diagram));

        Assert.Null(result.State.Diagram.FindByName("S2"));
        SumElement s1 = (SumElement)result.State.Diagram.FindByName("S1")!;
        Assert.Equal([Sign.Plus, Sign.Minus], s1.Inputs.Select(i => i.Sign));
        Assert.Equal("sign-moved", Assert.Single(result.Actions).Kind);
        Assert.Equal([s1.Id], result.Changed);
        AssertSameTransfers(diagram, result.State.Diagram);
        Assert.Equal(diagram.Elements.OfType<BlockElement>().Count(), result.State.Diagram.Elements.OfType<BlockElement>().Count());
    }

    [Fact]
    public void SumWithOneMinusInput_ElsewhereBecomesABlockMinusOne()
    {
        Diagram diagram = Parse("wejścia: U\nwyjścia: Y\nU -> -S1\nS1 -> G1 -> Y\nG1 = 2\n");

        CleanupResult result = ReductionCleanup.Run(ReductionState.Start(diagram));

        BlockElement minusOne = result.State.Diagram.Elements.OfType<BlockElement>().Single(b => b.Name == "G_z1");
        Assert.Equal("-1", minusOne.Value);
        Assert.Equal(RationalFunction.Constant(-1), result.State.TransferOf(minusOne.Id));
        Assert.Equal(1, result.State.SubstituteCount);
        Assert.Equal("minus-one-block", Assert.Single(result.Actions).Kind);
        Assert.Equal([minusOne.Id], result.Added);
        Assert.DoesNotContain(result.State.Diagram.Elements, e => e is SumElement);
        AssertSameTransfers(diagram, result.State.Diagram);
    }

    [Fact]
    public void SeveralCleanups_HappenInOneRun()
    {
        Diagram diagram = Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> S2 -> G1 -> Y\nG1 = 2\n");

        CleanupResult result = ReductionCleanup.Run(ReductionState.Start(diagram));

        Assert.Equal(2, result.Actions.Length);
        Assert.DoesNotContain(result.State.Diagram.Elements, e => e is SumElement);
        AssertSameTransfers(diagram, result.State.Diagram);
    }

    [Fact]
    public void NothingToTidy_ReturnsTheSameState_AndRunIsIdempotent()
    {
        Diagram diagram = Parse("wejścia: U\nwyjścia: Y\nU -> S1 -> G1 -> P1 -> Y\nP1 -> H1 -> -S1\nG1 = 2\nH1 = 3\n");
        ReductionState state = ReductionState.Start(diagram);

        CleanupResult result = ReductionCleanup.Run(state);

        Assert.Same(state, result.State);
        Assert.Empty(result.Actions);
        Assert.Empty(result.Added);
        Assert.Empty(result.Removed);
        Assert.Empty(result.Changed);
    }

    [Fact]
    public void Examples_AreAlreadyTidy_OrKeepTheirTransferFunctions()
    {
        string dir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples");
        foreach (string file in Directory.EnumerateFiles(dir, "*.blok"))
        {
            Diagram diagram = Parse(File.ReadAllText(file));

            CleanupResult result = ReductionCleanup.Run(ReductionState.Start(diagram));

            Assert.True(Transfers(diagram).SequenceEqual(Transfers(result.State.Diagram)), Path.GetFileName(file));
            Assert.Same(result.State, ReductionCleanup.Run(result.State).State);
        }
    }

    [Fact]
    public void SumWithoutAnOutputOrInput_IsLeftAlone()
    {
        Diagram diagram = Diagram.Empty.AddElement(new SumElement("s", "S1", default, [new SumInput(Sign.Minus, Side.Left)], Orientation.Right));
        ReductionState state = ReductionState.Start(diagram);

        Assert.Same(state, ReductionCleanup.Run(state).State);
    }
}
