// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Stylesheets.Palette;

namespace Content.Client.Stylesheets;

/// <summary>
///     Colours of the device style: worn dark metal, cold ashen text, dim phosphor and pale steel markings.
///     Surface colours must match Tools/_BW/device_ui.py, which bakes them into the textures.
/// </summary>
public static class DevicePalettes
{
    // Surfaces.
    public static readonly Color Housing = Color.FromHex("#25272A");
    public static readonly Color Plate = Color.FromHex("#1D1F21");
    public static readonly Color Header = Color.FromHex("#151617");
    public static readonly Color Well = Color.FromHex("#0C0D0D");
    public static readonly Color Screen = Color.FromHex("#0B0F0C");

    // Text and lamps.
    public static readonly Color Text = Color.FromHex("#AAB1B5");
    public static readonly Color TextDim = Color.FromHex("#868E93");
    public static readonly Color TextFaint = Color.FromHex("#555C61");
    /// <summary>Labels of keys that are up in a row where one is latched, like tabs.</summary>
    public static readonly Color TextSoft = Color.FromHex("#9CA4A8");
    /// <summary>Markings printed on the light shells of devices, where <see cref="TextDim"/> is lost.</summary>
    public static readonly Color ShellInk = Color.FromHex("#BAC1C5");
    /// <summary>Headings, readouts and labels of latched keys.</summary>
    public static readonly Color Accent = Color.FromHex("#88AEBB");
    public static readonly Color AccentDim = Color.FromHex("#456270");
    public static readonly Color Phosphor = Color.FromHex("#86A77C");
    public static readonly Color PhosphorDim = Color.FromHex("#3F5440");
    /// <summary>Secondary text on a screen. <see cref="PhosphorDim"/> is too dark to read, it is for lines and fills.</summary>
    public static readonly Color PhosphorSoft = Color.FromHex("#64805F");
    public static readonly Color Rust = Color.FromHex("#B05A4E");
    public static readonly Color Selection = Color.FromHex("#1B2E37");

    // Printed scales and paper.
    public static readonly Color DialInk = Color.FromHex("#16191B");
    public static readonly Color DialDanger = Color.FromHex("#7C2A21");
    /// <summary>Office paper under station lights. Tints every sheet, so that none of them glares.</summary>
    public static readonly Color Paper = Color.FromHex("#C4C7C4");
    public static readonly Color Ink = Color.FromHex("#16191C");
    public static readonly Color InkDim = Color.FromHex("#33393E");
    public static readonly Color InkRed = Color.FromHex("#6A1F19");

    // Metal and what is seen through the inspection glass. Keep in sync with device_ui.py.
    public static readonly Color Outline = Color.FromHex("#08090A");
    public static readonly Color Copper = Color.FromHex("#8A5F3C");
    public static readonly Color CopperLight = Color.FromHex("#C48A57");
    public static readonly Color CopperDark = Color.FromHex("#4A3524");
    public static readonly Color Steel = Color.FromHex("#8A9092");
    public static readonly Color SteelDark = Color.FromHex("#4B5053");
    // Marks stencilled on castings, PAINT in device_parts.py.
    public static readonly Color Stencil = Color.FromHex("#8F7B3C");
    public static readonly Color Bakelite = Color.FromHex("#111315");
    public static readonly Color Thread = Color.FromHex("#8C8468");
    public static readonly Color Strap = Color.FromHex("#1D1E19");
    public static readonly Color StrapLight = Color.FromHex("#34362D");
    public static readonly Color HandleRed = Color.FromHex("#6A2A25");
    public static readonly Color HandleRedLight = Color.FromHex("#9A463D");
    public static readonly Color Fuel = Color.FromHex("#8F6A2E");
    public static readonly Color FuelLight = Color.FromHex("#B58D48");

    // Department paint, faded.
    public static readonly Color BandEngineering = Color.FromHex("#7D6130");
    public static readonly Color BandAtmos = Color.FromHex("#3C6466");
    public static readonly Color BandMedical = Color.FromHex("#58707C");
    public static readonly Color BandScience = Color.FromHex("#614C6E");
    public static readonly Color BandService = Color.FromHex("#55683C");

    /// <summary>
    ///     Grey keys. Element colours are the colour of the key face.
    /// </summary>
    public static readonly ColorPalette Key = Palette("#363A3E", "#41464B", "#303438", "#1F2123", Text, TextDim);

    /// <summary>
    ///     Window bodies and panels.
    /// </summary>
    public static readonly ColorPalette Body = Palette("#2C2E31", "#34373A", "#232527", "#1A1B1D", Text, TextDim);

    public static readonly ColorPalette Good = Palette("#34483A", "#3D5544", "#2F4134", "#1E2620", Phosphor, PhosphorDim);
    public static readonly ColorPalette Bad = Palette("#5E2623", "#6E2D29", "#54211F", "#2A1615", Rust, Color.FromHex("#6E3A33"));
    public static readonly ColorPalette Highlight = Palette("#456270", "#50707F", "#3A5360", "#1E2A30", Accent, AccentDim);

    private static ColorPalette Palette(string element, string hovered, string pressed, string disabled, Color text, Color textDark)
    {
        return ColorPalette.FromHexBase(element, element: Color.FromHex(element)) with
        {
            HoveredElement = Color.FromHex(hovered),
            PressedElement = Color.FromHex(pressed),
            DisabledElement = Color.FromHex(disabled),
            Background = Housing,
            BackgroundLight = Plate,
            BackgroundDark = Well,
            Text = text,
            TextDark = textDark,
        };
    }
}
