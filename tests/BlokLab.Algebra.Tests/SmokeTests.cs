using System.Reflection;

namespace BlokLab.Algebra.Tests;

public class SmokeTests
{
    [Fact]
    public void Load_AlgebraAssembly_IsReferencedByTests()
    {
        Assembly assembly = Assembly.Load("BlokLab.Algebra");

        Assert.Equal("BlokLab.Algebra", assembly.GetName().Name);
    }
}
