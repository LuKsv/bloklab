namespace BlokLab.Web.Tests;

/// <summary>Source files of the repository, for tests that check the sources themselves.</summary>
internal static class RepositoryFiles
{
    /// <summary>The repository root (the directory with <c>BlokLab.slnx</c>).</summary>
    public static string Root { get; } = FindRoot();

    /// <summary>The full path of a file given relative to the root, with '/' separators.</summary>
    public static string PathOf(string relative) => Path.Combine([Root, .. relative.Split('/')]);

    private static string FindRoot()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "BlokLab.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("BlokLab.slnx not found above the test directory.");
    }
}
