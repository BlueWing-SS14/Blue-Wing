// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Client.Resources;
using Content.Client.Stylesheets.Palette;
using Content.Client.Stylesheets.SheetletConfigs;
using Content.Client.Stylesheets.Stylesheets;
using JetBrains.Annotations;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Utility;

namespace Content.Client.Stylesheets;

/// <summary>
///     The default Blue Wing stylesheet: every window is a worn piece of equipment. Buttons are keys that sink when
///     pressed, inputs and lists are displays set into the panel, checkboxes are lamps.
/// </summary>
/// <remarks>
///     Inherits <see cref="NanotrasenStylesheet"/> so every common and Nanotrasen sheetlet still applies;
///     <see cref="DeviceSheetletAttribute"/> sheetlets are appended last and win over them.
///     Textures come from Tools/_BW/device_ui.py.
/// </remarks>
[Virtual]
public class DeviceStylesheet : NanotrasenStylesheet, IButtonConfig
{
    public static readonly ResPath DeviceRoot = new("/Textures/_BW/Interface/Device");

    /// <summary>
    ///     Key textures are grey with the face at this level, so a key is tinted with its colour divided by it.
    /// </summary>
    public const float KeyFace = 0.78f;

    public override string StylesheetName => "Device";

    public override ColorPalette PrimaryPalette => DevicePalettes.Key;
    public override ColorPalette SecondaryPalette => DevicePalettes.Body;
    public override ColorPalette PositivePalette => DevicePalettes.Good;
    public override ColorPalette NegativePalette => DevicePalettes.Bad;
    public override ColorPalette HighlightPalette => DevicePalettes.Highlight;

    // The common config makes pressed buttons green; a pressed key keeps its colour and sinks instead.
    ColorPalette IButtonConfig.ButtonPalette => PrimaryPalette;
    ColorPalette IButtonConfig.PositiveButtonPalette => PositivePalette;
    ColorPalette IButtonConfig.NegativeButtonPalette => NegativePalette;

    /// <summary>
    ///     Pixel font for markings: titles, headings, big keys. Body text stays Noto for readability.
    ///     Pixellari is drawn on a 16 px grid, so only sizes 12 (16 px) and 24 (32 px) stay sharp.
    /// </summary>
    public Font MarkingFont(int size)
    {
        return ResCache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf", "/Fonts/NotoSans/NotoSans-Regular.ttf"], size);
    }

    public Texture DeviceTexture(string name)
    {
        return ResCache.GetTexture(DeviceRoot / name);
    }

    public DeviceStylesheet(object config, StylesheetManager man) : base(config, man)
    {
        Stylesheet = new Stylesheet(Stylesheet.Rules
            .Concat(GetAllSheetletRules<DeviceStylesheet, DeviceSheetletAttribute>(man))
            .ToArray());
    }
}

/// <summary>
///     Marks a sheetlet that only <see cref="DeviceStylesheet"/> loads, after all common ones.
/// </summary>
[PublicAPI]
[MeansImplicitUse]
[AttributeUsage(AttributeTargets.Class)]
public sealed class DeviceSheetletAttribute : Attribute;
