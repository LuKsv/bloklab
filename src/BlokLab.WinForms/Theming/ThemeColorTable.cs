namespace BlokLab.WinForms.Theming;

/// <summary>Colours of menus and tool bars: flat surfaces in the theme colours, without gradients.</summary>
internal sealed class ThemeColorTable(ThemePalette p) : ProfessionalColorTable
{
    public override Color MenuStripGradientBegin => p.Surface;
    public override Color MenuStripGradientEnd => p.Surface;
    public override Color ToolStripGradientBegin => p.Surface;
    public override Color ToolStripGradientMiddle => p.Surface;
    public override Color ToolStripGradientEnd => p.Surface;
    public override Color StatusStripGradientBegin => p.Surface;
    public override Color StatusStripGradientEnd => p.Surface;
    public override Color StatusStripBorder => p.Border;
    public override Color ToolStripBorder => p.Border;
    public override Color ToolStripDropDownBackground => p.Surface;
    public override Color ImageMarginGradientBegin => p.Surface;
    public override Color ImageMarginGradientMiddle => p.Surface;
    public override Color ImageMarginGradientEnd => p.Surface;
    public override Color MenuBorder => p.Border;

    // Hover and open menu: the window background, like links in the top bar of the website.
    public override Color MenuItemBorder => p.Border;
    public override Color MenuItemSelected => p.Bg;
    public override Color MenuItemSelectedGradientBegin => p.Bg;
    public override Color MenuItemSelectedGradientEnd => p.Bg;
    public override Color MenuItemPressedGradientBegin => p.Bg;
    public override Color MenuItemPressedGradientMiddle => p.Bg;
    public override Color MenuItemPressedGradientEnd => p.Bg;
    public override Color ButtonSelectedBorder => p.Border;
    public override Color ButtonSelectedHighlight => p.Bg;
    public override Color ButtonSelectedGradientBegin => p.Bg;
    public override Color ButtonSelectedGradientMiddle => p.Bg;
    public override Color ButtonSelectedGradientEnd => p.Bg;
    public override Color ButtonPressedGradientBegin => p.Bg;
    public override Color ButtonPressedGradientMiddle => p.Bg;
    public override Color ButtonPressedGradientEnd => p.Bg;
    public override Color ButtonCheckedGradientBegin => p.Bg;
    public override Color ButtonCheckedGradientMiddle => p.Bg;
    public override Color ButtonCheckedGradientEnd => p.Bg;
    public override Color CheckBackground => p.Surface;
    public override Color CheckSelectedBackground => p.Bg;
    public override Color CheckPressedBackground => p.Bg;
    public override Color SeparatorDark => p.Border;
    public override Color SeparatorLight => p.Surface;
    public override Color GripDark => p.Border;
    public override Color GripLight => p.Surface;
}
