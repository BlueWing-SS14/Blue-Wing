// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Jukebox;

/// <summary>
///     The ruled lines of an insert that nothing is typed on yet.
/// </summary>
public sealed class LinedInsert : Control
{
    private const int Step = 10;

    public LinedInsert()
    {
        MouseFilter = MouseFilterMode.Ignore;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = Width / DevicePen.Cell;
        for (var y = Step; y < Height / DevicePen.Cell; y += Step)
        {
            pen.Rect(0, y, width, 1, DevicePalettes.InkDim.WithAlpha(0.35f));
        }

        // The margin.
        pen.Rect(12, 0, 1, Height / DevicePen.Cell, DevicePalettes.InkRed.WithAlpha(0.45f));
    }
}
