// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Radio;

/// <summary>
///     Round holes punched in the front of an intercom: a circle of them for the loudspeaker with a dark mesh behind, and
///     a short row for the microphone below.
/// </summary>
public sealed class SpeakerGrille : Control
{
    private const int Radius = 5;
    private const int Pitch = 7;
    private const int MicrophoneHoles = 5;

    public SpeakerGrille()
    {
        SetSize = new Vector2((2 * Radius + 1) * Pitch + 5, (2 * Radius + 1) * Pitch + 23) * DevicePen.Cell;
        MouseFilter = MouseFilterMode.Ignore;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = Width / DevicePen.Cell;
        var side = (2 * Radius + 1) * Pitch + 5;

        // A steel sheet, held by a screw in every corner.
        pen.Part(0, 0, side, side, DevicePalettes.Key.PressedElement, DevicePalettes.TextFaint);
        foreach (var (x, y) in new[] { (3, 3), (side - 7, 3), (3, side - 7), (side - 7, side - 7) })
        {
            pen.RoundPart(x + 2, y + 2, 2, DevicePalettes.SteelDark, DevicePalettes.Steel);
        }

        var middle = side / 2f;
        for (var row = -Radius; row <= Radius; row++)
        {
            for (var column = -Radius; column <= Radius; column++)
            {
                if (row * row + column * column > Radius * Radius + 2)
                    continue;

                Hole(pen, MathF.Floor(middle + column * Pitch) - 2, MathF.Floor(middle + row * Pitch) - 2, true);
            }
        }

        var left = MathF.Floor((width - MicrophoneHoles * Pitch) / 2) + 1;
        for (var i = 0; i < MicrophoneHoles; i++)
        {
            Hole(pen, left + i * Pitch, side + 8, false);
        }
    }

    private static void Hole(DevicePen pen, float x, float y, bool mesh)
    {
        pen.Rect(x + 1, y, 3, 5, DevicePalettes.Outline);
        pen.Rect(x, y + 1, 5, 3, DevicePalettes.Outline);
        // The lower lip of the hole catches the light.
        pen.Rect(x + 1, y + 5, 3, 1, DevicePalettes.SteelDark);
        if (!mesh)
            return;

        pen.Rect(x + 1, y + 1, 1, 1, DevicePalettes.Housing);
        pen.Rect(x + 3, y + 1, 1, 1, DevicePalettes.Housing);
        pen.Rect(x + 2, y + 2, 1, 1, DevicePalettes.Housing);
        pen.Rect(x + 1, y + 3, 1, 1, DevicePalettes.Housing);
        pen.Rect(x + 3, y + 3, 1, 1, DevicePalettes.Housing);
    }
}
