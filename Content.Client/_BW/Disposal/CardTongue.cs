// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Disposal;

/// <summary>
///     A red tongue that catches the chosen card of a rack by its edge.
/// </summary>
public sealed class CardTongue : Control
{
    public CardTongue()
    {
        SetSize = new Vector2(20, 22);
        VerticalAlignment = VAlignment.Center;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        for (var i = 0; i < 10; i++)
        {
            var half = MathF.Round(i * 0.55f);
            pen.Rect(i, 5 - half, 1, half * 2 + 1, DevicePalettes.Outline);
            if (half < 1 || i == 9)
                continue;

            pen.Rect(i, 6 - half, 1, half * 2 - 1, DevicePalettes.HandleRed);
            pen.Rect(i, 6 - half, 1, 1, DevicePalettes.HandleRedLight);
        }
    }
}
