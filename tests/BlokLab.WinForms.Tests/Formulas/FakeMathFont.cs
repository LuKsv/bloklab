using System.Globalization;
using BlokLab.WinForms.Formulas;

namespace BlokLab.WinForms.Tests.Formulas;

/// <summary>A predictable font for layout tests: every character (text element) is half an em wide.</summary>
internal sealed class FakeMathFont : IMathFont
{
    public const float CharWidthEm = 0.5F;

    public float Width(string text, float size) => new StringInfo(text).LengthInTextElements * CharWidthEm * size;
}
