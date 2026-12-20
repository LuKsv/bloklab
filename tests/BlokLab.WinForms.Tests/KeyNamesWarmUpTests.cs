using System.ComponentModel;

namespace BlokLab.WinForms.Tests;

/// <summary>Names of shortcuts made on many threads at once give the same text and no error (NAP-068).</summary>
public sealed class KeyNamesWarmUpTests
{
    [Fact]
    public void ShortcutTexts_OnParallelThreads_AreTheSame()
    {
        string expected = TypeDescriptor.GetConverter(typeof(Keys)).ConvertToString(Keys.Control | Keys.S)!;

        string[] texts = new string[64];
        Parallel.For(0, texts.Length, i =>
        {
            using var item = new ToolStripMenuItem("x") { ShortcutKeys = Keys.Control | Keys.S, ShowShortcutKeys = true };
            texts[i] = TypeDescriptor.GetConverter(typeof(Keys)).ConvertToString(item.ShortcutKeys)!;
        });

        Assert.All(texts, text => Assert.Equal(expected, text));
    }
}
