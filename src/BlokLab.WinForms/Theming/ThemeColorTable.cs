// Przestrzeń nazw motywów.
namespace BlokLab.WinForms.Theming;

/// <summary>Colours of menus and tool bars: flat surfaces in the theme colours, without gradients.</summary>
// Kolory menu i pasków z palety; dziedziczy po ProfessionalColorTable i nadpisuje jego kolory.
internal sealed class ThemeColorTable(ThemePalette p) : ProfessionalColorTable
{
    // Menu: początek gradientu.
    public override Color MenuStripGradientBegin => p.Surface;
    // Menu: koniec gradientu.
    public override Color MenuStripGradientEnd => p.Surface;
    // Pasek narzędzi: początek.
    public override Color ToolStripGradientBegin => p.Surface;
    // Pasek narzędzi: środek.
    public override Color ToolStripGradientMiddle => p.Surface;
    // Pasek narzędzi: koniec.
    public override Color ToolStripGradientEnd => p.Surface;
    // Pasek stanu: początek.
    public override Color StatusStripGradientBegin => p.Surface;
    // Pasek stanu: koniec.
    public override Color StatusStripGradientEnd => p.Surface;
    // Ramka paska stanu.
    public override Color StatusStripBorder => p.Border;
    // Ramka paska narzędzi.
    public override Color ToolStripBorder => p.Border;
    // Tło rozwijanego menu.
    public override Color ToolStripDropDownBackground => p.Surface;
    // Margines ikon: początek.
    public override Color ImageMarginGradientBegin => p.Surface;
    // Margines ikon: środek.
    public override Color ImageMarginGradientMiddle => p.Surface;
    // Margines ikon: koniec.
    public override Color ImageMarginGradientEnd => p.Surface;
    // Ramka menu.
    public override Color MenuBorder => p.Border;

    // Hover and open menu: the window background, like links in the top bar of the website.
    public override Color MenuItemBorder => p.Border;
    // Wybrana pozycja.
    public override Color MenuItemSelected => p.Bg;
    // Wybrana: początek.
    public override Color MenuItemSelectedGradientBegin => p.Bg;
    // Wybrana: koniec.
    public override Color MenuItemSelectedGradientEnd => p.Bg;
    // Wciśnięta: początek.
    public override Color MenuItemPressedGradientBegin => p.Bg;
    // Wciśnięta: środek.
    public override Color MenuItemPressedGradientMiddle => p.Bg;
    // Wciśnięta: koniec.
    public override Color MenuItemPressedGradientEnd => p.Bg;
    // Ramka wybranego przycisku.
    public override Color ButtonSelectedBorder => p.Border;
    // Podświetlenie przycisku.
    public override Color ButtonSelectedHighlight => p.Bg;
    // Wybrany przycisk: początek.
    public override Color ButtonSelectedGradientBegin => p.Bg;
    // Wybrany przycisk: środek.
    public override Color ButtonSelectedGradientMiddle => p.Bg;
    // Wybrany przycisk: koniec.
    public override Color ButtonSelectedGradientEnd => p.Bg;
    // Wciśnięty przycisk: początek.
    public override Color ButtonPressedGradientBegin => p.Bg;
    // Wciśnięty przycisk: środek.
    public override Color ButtonPressedGradientMiddle => p.Bg;
    // Wciśnięty przycisk: koniec.
    public override Color ButtonPressedGradientEnd => p.Bg;
    // Zaznaczony przycisk: początek.
    public override Color ButtonCheckedGradientBegin => p.Bg;
    // Zaznaczony przycisk: środek.
    public override Color ButtonCheckedGradientMiddle => p.Bg;
    // Zaznaczony przycisk: koniec.
    public override Color ButtonCheckedGradientEnd => p.Bg;
    // Tło znacznika.
    public override Color CheckBackground => p.Surface;
    // Tło wybranego znacznika.
    public override Color CheckSelectedBackground => p.Bg;
    // Tło wciśniętego znacznika.
    public override Color CheckPressedBackground => p.Bg;
    // Ciemna część separatora.
    public override Color SeparatorDark => p.Border;
    // Jasna część separatora.
    public override Color SeparatorLight => p.Surface;
    // Ciemna część uchwytu.
    public override Color GripDark => p.Border;
    // Jasna część uchwytu.
    public override Color GripLight => p.Surface;
}
