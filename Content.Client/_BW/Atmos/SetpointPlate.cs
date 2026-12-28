// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Atmos;

/// <summary>
///     A steel plate screwed to the panel that keeps together the counters of one value.
/// </summary>
public sealed class SetpointPlate : PanelContainer
{
    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = MathF.Floor(Width / DevicePen.Cell);
        var height = MathF.Floor(Height / DevicePen.Cell);
        pen.Part(0, 0, width, height, DevicePalettes.Key.HoveredElement, DevicePalettes.Steel);
        pen.Rect(1, height - 2, width - 2, 1, DevicePalettes.Key.PressedElement);
        foreach (var x in new[] { 3, width - 6 })
        {
            foreach (var y in new[] { 3, height - 6 })
            {
                pen.Rect(x, y, 3, 3, DevicePalettes.Outline);
                pen.Rect(x, y, 2, 2, DevicePalettes.Steel);
            }
        }
    }
}

/// <summary>
///     The rim round a counter: ribbed for fingers when it can be turned, smooth when it only follows another one.
/// </summary>
public sealed class DrumBezel : PanelContainer
{
    public bool Ribbed { get; set; }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = MathF.Floor(Width / DevicePen.Cell);
        var height = MathF.Floor(Height / DevicePen.Cell);
        if (!Ribbed)
        {
            pen.Part(0, 0, width, height, DevicePalettes.SteelDark, DevicePalettes.Steel);
            return;
        }

        pen.Part(0, 0, width, height, DevicePalettes.Bakelite, DevicePalettes.SteelDark);
        for (var y = 3f; y < height - 3; y += 3)
        {
            foreach (var x in new[] { 1, width - 5 })
            {
                pen.Rect(x, y, 4, 1, DevicePalettes.Steel);
                pen.Rect(x, y + 1, 4, 1, DevicePalettes.Outline);
            }
        }
    }
}
