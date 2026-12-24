// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client.Stylesheets;

/// <summary>
///     The engine draws colour sliders with a hardcoded Nano texture that has a cut corner and no style property.
///     This makes them plain rectangles, so they fit the recess the stylesheet draws around them.
/// </summary>
public static class DeviceColorSliders
{
    public static void Square(ColorSelectorSliders selector)
    {
        SquareChildren(selector);
    }

    private static void SquareChildren(Control control)
    {
        foreach (var child in control.Children)
        {
            if (child is ColorableSlider { BackgroundStyleBoxOverride: StyleBoxTexture box })
            {
                box.Texture = Texture.White;
                box.SetPatchMargin(StyleBox.Margin.All, 0);
                continue;
            }

            SquareChildren(child);
        }
    }
}
