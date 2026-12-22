// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Stylesheets.Palette;

namespace Content.Client.Stylesheets;

/// <summary>
///     Colours of the device style: worn dark metal, ashen text, dim phosphor and amber lamps.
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
    public static readonly Color Text = Color.FromHex("#B4AEA2");
    public static readonly Color TextDim = Color.FromHex("#918C82");
    public static readonly Color TextFaint = Color.FromHex("#5E5A52");
    /// <summary>Labels of keys that are up in a row where one is latched, like tabs.</summary>
    public static readonly Color TextSoft = Color.FromHex("#A8A296");
    public static readonly Color Amber = Color.FromHex("#B98F4F");
    public static readonly Color AmberDim = Color.FromHex("#6B5530");
    public static readonly Color Phosphor = Color.FromHex("#86A77C");
    public static readonly Color PhosphorDim = Color.FromHex("#3F5440");
    /// <summary>Secondary text on a screen. <see cref="PhosphorDim"/> is too dark to read, it is for lines and fills.</summary>
    public static readonly Color PhosphorSoft = Color.FromHex("#64805F");
    public static readonly Color Rust = Color.FromHex("#B05A4E");
    public static readonly Color Selection = Color.FromHex("#3A1A17");

    /// <summary>
    ///     Grey keys. Element colours are the colour of the key face.
    /// </summary>
    public static readonly ColorPalette Key = Palette("#3C3B37", "#47463F", "#36352F", "#222220", Text, TextDim);

    /// <summary>
    ///     Window bodies and panels.
    /// </summary>
    public static readonly ColorPalette Body = Palette("#2C2E31", "#34373A", "#232527", "#1A1B1D", Text, TextDim);

    public static readonly ColorPalette Good = Palette("#34483A", "#3D5544", "#2F4134", "#1E2620", Phosphor, PhosphorDim);
    public static readonly ColorPalette Bad = Palette("#5E2623", "#6E2D29", "#54211F", "#2A1615", Rust, Color.FromHex("#6E3A33"));
    public static readonly ColorPalette Lamp = Palette("#6B5530", "#7A6237", "#5E4A2A", "#2E271C", Amber, AmberDim);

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
