using System.Collections.Immutable;
using BlokLab.Editing.Circuits;
using BlokLab.Editing.Mechanics;
using BlokLab.Engine.Mechanical;

namespace BlokLab.Editing.Tests.Mechanics;

/// <summary>
/// The drawing of a mechanical system (MEC-010): the points in a row, masses and plates, parts between them on lanes, walls and
/// the floor, the arrows; for every example no part lies on another one or passes through a point.
/// </summary>
public sealed class MechanicalLayoutTests
{
    private static string Directory => RepositoryFiles.PathOf("examples/mechanika");

    public static TheoryData<string> Texts
    {
        get
        {
            TheoryData<string> data = [];
            foreach (string file in System.IO.Directory.EnumerateFiles(Directory, "*.mech").Order(StringComparer.Ordinal))
            {
                data.Add(File.ReadAllText(file));
            }

            data.Add("k1 x h1\nk2 h1 h2\nk3 h2 0\nb h1 0\nm1 h1\nm2 h2\nwejście: x\nwyjście: h2\n");
            data.Add("k x y\nk2 y z\nb z 0\nk3 x z\nwejście: x\nwyjście: z\n");
            data.Add("k1 h1 0\nb1 h2 0\nk2 h3 0\nk h1 h2\nb h2 h3\nm1 h1\nm2 h2\nm3 h3\nwejście: F(h2)\nwyjście: h3\n");
            return data;
        }
    }

    private static MechanicalLayout Layout(string text)
    {
        MechanicalTask? task = MechanicalScript.Parse(text, out ImmutableArray<MechanicalScriptError> errors);
        Assert.True(task is not null, string.Join("\n", errors.Select(error => $"{error.Line}: {error.Message}")));
        return MechanicalLayout.Of(task.System);
    }

    private static bool Overlap(MechanicalLink first, MechanicalLink second)
    {
        (int x1, int x2, int y1, int y2) = (Math.Min(first.Start.X, first.End.X), Math.Max(first.Start.X, first.End.X), Math.Min(first.Start.Y, first.End.Y), Math.Max(first.Start.Y, first.End.Y));
        (int u1, int u2, int v1, int v2) = (Math.Min(second.Start.X, second.End.X), Math.Max(second.Start.X, second.End.X), Math.Min(second.Start.Y, second.End.Y), Math.Max(second.Start.Y, second.End.Y));
        return x1 <= u2 && u1 <= x2 && y1 <= v2 && v1 <= y2;
    }

    private static IEnumerable<LayoutPoint> Inside(MechanicalLink link)
    {
        for (int step = 1; step < 20; step++)
        {
            yield return new LayoutPoint(link.Start.X + ((link.End.X - link.Start.X) * step / 20), link.Start.Y + ((link.End.Y - link.Start.Y) * step / 20));
        }
    }

    [Fact]
    public void Task18_HasAPlate_AMass_AndTheWallOnTheRight()
    {
        MechanicalLayout layout = Layout("k1 h1 h2 k\nk2 h2 0 k\nm h2\nwejście: h1\nwyjście: h2\n");

        Assert.Equal(["h1", "h2"], layout.Boxes.Select(box => box.Point));
        Assert.False(layout.Boxes[0].IsMass);
        Assert.True(layout.Boxes[1].IsMass);
        Assert.Equal("m", layout.Boxes[1].Label);
        MechanicalLink k1 = layout.Links.Single(link => link.Name == "k1");
        MechanicalLink k2 = layout.Links.Single(link => link.Name == "k2");
        Assert.Equal(layout.Boxes[0].Right, k1.Start.X);
        Assert.Equal(layout.Boxes[1].TopLeft.X, k1.End.X);
        Assert.Equal(layout.Boxes[1].Right, k2.Start.X);
        Assert.Equal(k2.End.X, Assert.Single(layout.Walls).Start.X);
        Assert.Equal(["h₁", "h₂"], layout.Arrows.Select(arrow => arrow.Label));
        Assert.True(layout.Arrows[0].IsInput);
    }

    [Fact]
    public void ParallelParts_AreOneAboveTheOther()
    {
        MechanicalLayout layout = Layout("k h 0\nb1 h 0 b\nb2 h 0 2*b\nm h\nwejście: F(h)\nwyjście: h\n");

        Assert.Equal(3, layout.Links.Select(link => link.Start.Y).Distinct().Count());
        Assert.Equal(["k", "b", "2b"], layout.Links.Select(link => link.Label));
        Assert.Contains(layout.Arrows, arrow => arrow.IsInput && arrow.Label == "F(t)");
        Assert.All(layout.Links, link => Assert.True(link.Start.Y >= layout.Boxes[0].TopLeft.Y && link.Start.Y <= layout.Boxes[0].Bottom));
    }

    [Fact]
    public void APointInTheMiddle_StandsOnTheFloor()
    {
        MechanicalLayout layout = Layout("k1 h1 0\nb1 h2 0\nk2 h3 0\nk h1 h2\nb h2 h3\nm1 h1\nm2 h2\nm3 h3\nwejście: F(h2)\nwyjście: h3\n");

        MechanicalLink floor = layout.Links.Single(link => link.Name == "b1");
        Assert.False(floor.IsHorizontal);
        Assert.Equal(layout.Boxes[1].Bottom, floor.Start.Y);
        Assert.Contains(layout.Walls, wall => wall.HatchY == 1);
        Assert.Equal(3, layout.Walls.Length);
    }

    [Theory]
    [MemberData(nameof(Texts))]
    public void NoPart_LiesOnAnother_OrPassesThroughAPoint(string text)
    {
        MechanicalLayout layout = Layout(text);

        for (int first = 0; first < layout.Links.Length; first++)
        {
            for (int second = first + 1; second < layout.Links.Length; second++)
            {
                Assert.False(Overlap(layout.Links[first], layout.Links[second]), $"{layout.Links[first].Name} i {layout.Links[second].Name}");
            }

            Assert.DoesNotContain(layout.Boxes, box => Inside(layout.Links[first]).Any(box.Contains));
        }

        Assert.All(layout.Links, link => Assert.True(link.Start.X >= 0 && link.End.X <= layout.Width && link.End.Y <= layout.Height));
    }

    [Theory]
    [MemberData(nameof(Texts))]
    public void EveryPart_EndsAtAPointOrAWall(string text)
    {
        MechanicalLayout layout = Layout(text);

        bool Touches(LayoutPoint end) =>
            layout.Boxes.Any(box => (end.X == box.TopLeft.X || end.X == box.Right) && end.Y >= box.TopLeft.Y && end.Y <= box.Bottom || end.Y == box.Bottom && end.X >= box.TopLeft.X && end.X <= box.Right)
            || layout.Walls.Any(wall => (wall.Start.X == wall.End.X && end.X == wall.Start.X && end.Y >= wall.Start.Y && end.Y <= wall.End.Y) || (wall.Start.Y == wall.End.Y && end.Y == wall.Start.Y && end.X >= wall.Start.X && end.X <= wall.End.X));

        Assert.All(layout.Links, link => Assert.True(Touches(link.Start) && Touches(link.End), link.Name));
    }
}
