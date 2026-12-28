// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Screen;

/// <summary>
///     Four corners around a dot, the sign of the chosen target on a map and in its list.
/// </summary>
public sealed class TargetMark : Control
{
    public TargetMark()
    {
        SetSize = new Vector2(22, 22);
        VerticalAlignment = VAlignment.Center;
        MouseFilter = MouseFilterMode.Ignore;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        ScreenFrame.Corners(pen, 0, 0, 11, 3, DevicePalettes.Accent);
        pen.Rect(4, 4, 3, 3, DevicePalettes.Phosphor);
    }
}
