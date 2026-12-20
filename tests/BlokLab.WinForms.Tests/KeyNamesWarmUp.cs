using System.Globalization;

[assembly: AssemblyFixture(typeof(BlokLab.WinForms.Tests.KeyNamesWarmUp))]

namespace BlokLab.WinForms.Tests;

/// <summary>
/// Fills the names of the keys of Windows Forms once, before any test: <see cref="KeysConverter"/> fills its shared list on
/// first use without a lock, so windows with shortcuts made at the same time on parallel test threads could break it. Menus do not
/// use a new converter but the shared one of <see cref="System.ComponentModel.TypeDescriptor"/> (each converter has its own list),
/// so both are filled.
/// </summary>
public sealed class KeyNamesWarmUp
{
    /// <summary>Converts one shortcut in the culture of the tests and in the invariant one.</summary>
    public KeyNamesWarmUp()
    {
        foreach (System.ComponentModel.TypeConverter converter in new[] { new KeysConverter(), System.ComponentModel.TypeDescriptor.GetConverter(typeof(Keys)) })
        {
            foreach (CultureInfo culture in new[] { CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture, CultureInfo.InvariantCulture })
            {
                _ = converter.ConvertToString(null, culture, Keys.Control | Keys.Shift | Keys.Z);
                _ = converter.ConvertFromString(null, culture, "Ctrl+Z");
            }
        }
    }
}
