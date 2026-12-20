namespace BlokLab.Editing.Tests;

/// <summary>
/// Paths in the repository, found by walking up to <c>BlokLab.slnx</c> from the test binaries, or from this source file when the
/// binaries are built outside the repository (<c>-p:BaseOutputPath=...</c>), so they never depend on the output folder.
/// </summary>
internal static class RepositoryFiles
{
    /// <summary>The repository root (the directory with <c>BlokLab.slnx</c>).</summary>
    public static string Root { get; } = FindRoot();

    /// <summary>The full path of a file or folder given relative to the root, with '/' separators.</summary>
    public static string PathOf(string relative) => Path.Combine([Root, .. relative.Split('/')]);

    private static string FindRoot() =>
        FindRootAbove(AppContext.BaseDirectory) ?? FindRootAbove(SourceDirectory())
        ?? throw new InvalidOperationException("BlokLab.slnx not found above the test directory.");

    private static string? FindRootAbove(string? start)
    {
        for (DirectoryInfo? dir = start is null ? null : new(start); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "BlokLab.slnx")))
            {
                return dir.FullName;
            }
        }

        return null;
    }

    private static string? SourceDirectory([System.Runtime.CompilerServices.CallerFilePath] string file = "") => Path.GetDirectoryName(file);
}
