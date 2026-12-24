// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Device;

/// <summary>
///     A key that can be told by touch: it has grooves at both ends. One that latches opens a light strip above itself
///     when it is down.
/// </summary>
public sealed class DeviceKey : Button
{
    public int Notches { get; set; }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        // The colour of the key is for the key alone.
        handle.Modulate = Color.White;
        var pen = new DevicePen(handle, UIScale);
        var width = MathF.Floor(Width / DevicePen.Cell);
        var height = MathF.Floor(Height / DevicePen.Cell);
        var down = DrawMode == DrawModeEnum.Pressed || Pressed;
        var top = down ? 4 : 3;
        for (var i = 0; i < Notches; i++)
        {
            Groove(3 + i * 2);
            Groove(width - 5 - i * 2);
        }

        if (ToggleMode && Pressed)
            {
            pen.Rect(2, 0, width - 4, 2, DevicePalettes.Outline);
            pen.Rect(3, 0, width - 6, 1, DevicePalettes.Paper);
        }

        return;

        void Groove(float x)
        {
            pen.Rect(x, top, 1, height - 8, DevicePalettes.Outline);
            pen.Rect(x + 1, top, 1, height - 8, DevicePalettes.SteelDark);
        }
    }
}
