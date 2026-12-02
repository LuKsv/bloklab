using System.Reflection;

namespace BlokLab.Engine.Tests;

public class SmokeTests
{
    [Fact]
    public void Load_EngineAssembly_IsReferencedByTests()
    {
        Assembly assembly = Assembly.Load("BlokLab.Engine");

        Assert.Equal("BlokLab.Engine", assembly.GetName().Name);
    }
}
