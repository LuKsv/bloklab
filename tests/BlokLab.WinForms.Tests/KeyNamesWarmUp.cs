using System.Globalization;

[assembly: AssemblyFixture(typeof(BlokLab.WinForms.Tests.KeyNamesWarmUp))]

namespace BlokLab.WinForms.Tests;

/// <summary>
/// Fills the names of the keys of Windows Forms once, before any test: <see cref="KeysConverter"/> fills its shared list on
/// first use without a lock, so windows with shortcuts made at the same time on parallel test threads could break it.
/// </summary>
public sealed class KeyNamesWarmUp
{
    /// <summary>Converts one shortcut in the culture of the tests and in the invariant one.</summary>
    public KeyNamesWarmUp()
    {
        var converter = new KeysConverter();
        foreach (CultureInfo culture in new[] { CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture, CultureInfo.InvariantCulture })
        {
            _ = converter.ConvertToString(null, culture, Keys.Control | Keys.Shift | Keys.Z);
        }
    }
}
