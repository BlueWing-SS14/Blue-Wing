// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Jukebox;

/// <summary>
///     The metal tongue that comes out from behind the chosen card and stays out while the choice does.
/// </summary>
public sealed class JukeboxTab : Control
{
    public bool Out { get; set; }

    public JukeboxTab()
    {
        SetSize = new Vector2(16, 24);
        VerticalAlignment = VAlignment.Center;
        MouseFilter = MouseFilterMode.Ignore;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        // The slot is there always.
        var pen = new DevicePen(handle, UIScale);
        pen.Rect(6, 0, 2, 12, DevicePalettes.Outline);
        if (!Out)
            return;

        pen.Rect(0, 1, 7, 10, DevicePalettes.Outline);
        pen.Rect(1, 2, 6, 8, DevicePalettes.TextDim);
        pen.Rect(1, 2, 6, 1, DevicePalettes.Text);
        pen.Rect(1, 9, 6, 1, DevicePalettes.SteelDark);
        pen.Rect(3, 4, 1, 4, DevicePalettes.SteelDark);
    }
}
