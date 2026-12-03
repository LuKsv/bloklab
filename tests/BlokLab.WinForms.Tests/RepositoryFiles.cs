namespace BlokLab.WinForms.Tests;

/// <summary>Paths in the repository, found from the test binaries by walking up to <c>BlokLab.slnx</c>.</summary>
internal static class RepositoryFiles
{
    public static string Root { get; } = FindRoot();

    public static string PathOf(string relative) => Path.Combine(Root, relative.Replace('/', Path.DirectorySeparatorChar));

    private static string FindRoot()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "BlokLab.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("Repository root (BlokLab.slnx) not found.");
    }
}
