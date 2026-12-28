// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Screen;

/// <summary>
///     A line across the screen between two different things.
/// </summary>
public sealed class ScreenRule : Control
{
    public ScreenRule()
    {
        HorizontalExpand = true;
        SetHeight = 3 * DevicePen.Cell;
        MouseFilter = MouseFilterMode.Ignore;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);
        new DevicePen(handle, UIScale).Rect(0, 1, Width / DevicePen.Cell, 1, DevicePalettes.PhosphorDim);
    }
}
