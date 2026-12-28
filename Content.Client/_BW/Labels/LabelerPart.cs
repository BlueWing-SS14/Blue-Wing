// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Labels;

/// <summary>
///     What stands on both sides of the tape in a hand labeler: the roll it comes from and the knife that cuts it off.
/// </summary>
public sealed class LabelerPart : Control
{
    public bool Knife { get; set; }

    public LabelerPart()
    {
        SetSize = new Vector2(64, 64);
        VerticalAlignment = VAlignment.Center;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        if (!Knife)
        {
            pen.RoundPart(16, 16, 15, DevicePalettes.SteelDark, DevicePalettes.Steel);
            for (var radius = 13; radius > 5; radius -= 2)
            {
                pen.Disc(16, 16, radius, DevicePalettes.Steel);
                pen.Disc(16, 16, radius - 1, DevicePalettes.Paper);
            }

            pen.RoundPart(16, 16, 5, DevicePalettes.HandleRed, DevicePalettes.HandleRedLight);
            return;
        }

        // The teeth stand right at the end of the tape.
        pen.Part(3, 1, 16, 30, DevicePalettes.SteelDark, DevicePalettes.Steel);
        for (var y = 4; y < 28; y += 4)
        {
            pen.Rect(1, y, 2, 2, DevicePalettes.Paper);
            pen.Rect(0, y, 1, 1, DevicePalettes.Paper);
        }

        pen.Part(8, 9, 22, 14, DevicePalettes.HandleRed, DevicePalettes.HandleRedLight);
        for (var x = 13; x < 27; x += 3)
        {
            pen.Rect(x, 12, 1, 8, DevicePalettes.Outline);
        }
    }
}
