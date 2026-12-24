// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Device;

/// <summary>
///     An engraved bracket that ties the rows beside it together: they show the same thing.
/// </summary>
public sealed class DeviceBracket : Control
{
    public DeviceBracket()
    {
        SetWidth = 12;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var height = MathF.Floor(Height / DevicePen.Cell);
        pen.Rect(0, 0, 1, height, DevicePalettes.TextDim);
        pen.Rect(0, 0, 5, 1, DevicePalettes.TextDim);
        pen.Rect(0, height - 1, 5, 1, DevicePalettes.TextDim);
    }
}
