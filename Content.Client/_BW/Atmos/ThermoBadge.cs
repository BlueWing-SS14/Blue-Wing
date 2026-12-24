// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Atmos;

/// <summary>
///     The cast badge of a machine that changes the temperature: a heating element or a snowflake.
/// </summary>
public sealed class ThermoBadge : Control
{
    public bool Heater;

    public ThermoBadge()
    {
        SetSize = new Vector2(68, 68);
        HorizontalAlignment = HAlignment.Center;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        const float c = 17;
        pen.RoundPart(c, 16, 16, DevicePalettes.SteelDark, DevicePalettes.Steel);
        pen.Disc(c, 16, 12, DevicePalettes.Bakelite);

        if (Heater)
        {
            // A wire bent into a snake, with both its ends below.
            var last = new Vector2(c - 9, 23);
            foreach (var (x, y) in new[] { (-9, 11), (-5, 11), (-5, 20), (-1, 20), (-1, 9), (2, 9), (2, 20), (6, 20), (6, 11), (9, 11), (9, 23) })
            {
                var next = new Vector2(c + x, y);
                pen.Line(last, next, 2, DevicePalettes.HandleRedLight);
                last = next;
            }

            return;
        }

        var middle = new Vector2(c, 16);
        for (var i = 0; i < 6; i++)
        {
            var angle = i * MathF.Tau / 6 + MathF.PI / 2;
            var way = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            pen.Line(middle, middle + way * 10, 1, DevicePalettes.Accent);
            foreach (var side in new[] { -0.9f, 0.9f })
            {
                var twig = new Vector2(MathF.Cos(angle + side), MathF.Sin(angle + side));
                pen.Line(middle + way * 6, middle + way * 6 + twig * 3.5f, 1, DevicePalettes.Accent);
            }
        }
    }
}
