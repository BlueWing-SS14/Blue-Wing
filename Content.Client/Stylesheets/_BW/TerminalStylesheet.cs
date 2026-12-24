// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Client.Resources;
using JetBrains.Annotations;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;

namespace Content.Client.Stylesheets;

/// <summary>
///     Station consoles: an old text-mode monitor in a metal case. Everything inside is drawn on the glass, in one
///     phosphor colour and one VGA font. A window opts in with <c>Stylesheet="Terminal"</c>.
/// </summary>
/// <remarks>
///     Takes every device rule, moves its fonts and text colours over to the terminal, then adds
///     <see cref="TerminalSheetletAttribute"/> sheetlets on top.
/// </remarks>
public sealed class TerminalStylesheet : DeviceStylesheet
{
    public const string Name = "Terminal";

    public override string StylesheetName => Name;

    private const string PropertyFont = "font";
    private const string PropertyFontColor = "font-color";

    /// <summary>
    ///     The VGA font is a 16 px grid, so only sizes 12 (16 px) and 24 (32 px) stay sharp.
    /// </summary>
    public Font GetTerminalFont(int size) => CreateFont(ResCache, size);

    /// <summary>
    ///     The same font for controls that draw their text by hand.
    /// </summary>
    public static Font CreateFont(IResourceCache cache, int size)
    {
        return new TerminalFont(cache.GetFont([
            "/Fonts/_BW/FlexiIbmVga/Flexi_IBM_VGA_False.ttf",
            "/Fonts/NotoSans/NotoSans-Regular.ttf",
            "/Fonts/NotoSans/NotoSansSymbols-Regular.ttf",
            "/Fonts/NotoSans/NotoSansSymbols2-Regular.ttf",
        ], size));
    }

    public TerminalStylesheet(object config, StylesheetManager man) : base(config, man)
    {
        var small = GetTerminalFont(12);
        var big = GetTerminalFont(24);

        Stylesheet = new Stylesheet(Stylesheet.Rules
            .Select(rule => Convert(rule, small, big))
            .Concat(GetAllSheetletRules<TerminalStylesheet, TerminalSheetletAttribute>(man))
            .ToArray());
    }

    private static StyleRule Convert(StyleRule rule, Font small, Font big)
    {
        if (!rule.Properties.Any(p => p.Name is PropertyFont or PropertyFontColor))
            return rule;

        var properties = rule.Properties.Select(p => p switch
        {
            { Name: PropertyFont, Value: Font font } => new StyleProperty(p.Name, IsBig(font) ? big : small),
            { Name: PropertyFontColor, Value: Color color } => new StyleProperty(p.Name, Convert(color)),
            _ => p,
        });
        return new StyleRule(rule.Selector, properties.ToArray());
    }

    private static bool IsBig(Font font)
    {
        var size = font switch
        {
            VectorFont vector => vector.Size,
            StackedFont { _main: VectorFont main } => main.Size,
            _ => 12,
        };
        return size >= 20;
    }

    private static Color Convert(Color color)
    {
        if (color == DevicePalettes.Text || color == DevicePalettes.TextSoft || color == DevicePalettes.Phosphor)
            return TerminalPalette.Text;
        if (color == DevicePalettes.TextDim || color == DevicePalettes.PhosphorSoft)
            return TerminalPalette.Dim;
        if (color == DevicePalettes.TextFaint || color == DevicePalettes.PhosphorDim)
            return TerminalPalette.Faint;
        return color == DevicePalettes.Accent ? TerminalPalette.Bright : color;
    }
}

/// <summary>
///     Colours of a console screen: one phosphor in five strengths, plus amber and red for things that need attention.
/// </summary>
public static class TerminalPalette
{
    /// <summary>The unlit screen, also the text colour on lit blocks.</summary>
    public static readonly Color Glass = Color.FromHex("#080B09");
    public static readonly Color GlassHover = Color.FromHex("#17241A");
    /// <summary>Input fields.</summary>
    public static readonly Color GlassField = Color.FromHex("#101912");
    /// <summary>Frames and rules.</summary>
    public static readonly Color Line = Color.FromHex("#36503A");
    /// <summary>Unavailable things only, too dark to read comfortably.</summary>
    public static readonly Color Faint = Color.FromHex("#46614A");
    /// <summary>Field names and hints.</summary>
    public static readonly Color Dim = Color.FromHex("#6F9069");
    public static readonly Color Text = Color.FromHex("#93B889");
    /// <summary>Titles and values.</summary>
    public static readonly Color Bright = Color.FromHex("#C3DFB6");
    public static readonly Color Amber = Color.FromHex("#D0A052");
    public static readonly Color Red = Color.FromHex("#D0604F");

    /// <summary>
    ///     Lifts a colour picked for something else, like an alert level or a department, until it reads on the glass.
    /// </summary>
    public static Color Readable(Color color)
    {
        var hsl = Color.ToHsl(color);
        hsl.Z = Math.Max(hsl.Z, 0.62f);
        hsl.Y = Math.Min(hsl.Y, 0.65f);
        return Color.FromHsl(hsl);
    }

    /// <summary>
    ///     Closest screen colour for one that existing markup asks for: red and orange keep their meaning, green and
    ///     white are plain bright text, grey is dim.
    /// </summary>
    public static Color FromMarkup(Color color)
    {
        var hsl = Color.ToHsl(color);
        if (hsl.Y < 0.15f)
            return hsl.Z > 0.8f ? Bright : Dim;

        return (hsl.X * 360) switch
        {
            < 20 or > 330 => Red,
            < 65 => Amber,
            < 190 => Bright,
            _ => Readable(color),
        };
    }
}

/// <summary>
///     Marks a sheetlet that only <see cref="TerminalStylesheet"/> loads, after all device ones.
/// </summary>
[PublicAPI]
[MeansImplicitUse]
[AttributeUsage(AttributeTargets.Class)]
public sealed class TerminalSheetletAttribute : Attribute;
