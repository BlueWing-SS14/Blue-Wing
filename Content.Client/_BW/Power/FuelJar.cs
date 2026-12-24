// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Power;

/// <summary>
///     The bay of an antimatter engine with its fuel jar: a glass vessel held between two magnets, with the level behind
///     the bars of a cage. Without a jar the clamps hang over an empty seat.
/// </summary>
public sealed class FuelJar : Control
{
    /// <summary>From 0 to 1.</summary>
    public float Level;

    /// <summary>Whether there is a jar in the bay.</summary>
    public bool Inserted;

    /// <summary>The bay is latched while the engine takes fuel from the jar.</summary>
    public bool Latched;

    public FuelJar()
    {
        SetSize = new Vector2(120, 172);
        HorizontalAlignment = HAlignment.Center;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        pen.Rect(0, 0, 60, 86, DevicePalettes.Outline);
        pen.Rect(1, 1, 58, 84, DevicePalettes.Well);
        pen.Rect(0, 85, 60, 1, DevicePalettes.SteelDark);

        // The magnets, wound with copper.
        Magnet(pen, 2);
        Magnet(pen, 72);

        if (Inserted)
        {
            pen.Part(15, 16, 30, 6, DevicePalettes.SteelDark, DevicePalettes.Steel);
            pen.Part(15, 64, 30, 6, DevicePalettes.SteelDark, DevicePalettes.Steel);
            pen.Rect(18, 22, 24, 42, DevicePalettes.Outline);
            pen.Rect(19, 22, 22, 42, DevicePalettes.Bakelite);

            // It hangs in the field and never touches the glass.
            var filled = MathF.Round(Math.Clamp(Level, 0, 1) * 38);
            if (Level > 0)
                filled = Math.Max(1, filled);
            pen.Rect(21, 62 - filled, 18, filled, DevicePalettes.AccentDim);
            pen.Rect(21, 62 - filled, 18, Math.Min(filled, 1), DevicePalettes.Accent);
            pen.Rect(20, 23, 1, 40, DevicePalettes.Paper.WithAlpha(0.18f));

            // The cage.
            for (var y = 32; y < 60; y += 10)
            {
                pen.Rect(16, y, 28, 2, DevicePalettes.Outline);
                pen.Rect(16, y, 28, 1, DevicePalettes.SteelDark);
            }
        }
        else
        {
            // The contacts of the seat.
            pen.Rect(20, 68, 4, 2, DevicePalettes.Copper);
            pen.Rect(28, 68, 4, 2, DevicePalettes.Copper);
            pen.Rect(36, 68, 4, 2, DevicePalettes.Copper);
        }

        // The latch over the lid of the jar.
        var latch = Latched ? 12 : 3;
        pen.Part(latch, 15, 10, 8, DevicePalettes.HandleRed, DevicePalettes.HandleRedLight);

        for (var i = 0; i <= 4; i++)
        {
            pen.Rect(50, 24 + MathF.Round(i * 9.5f), i % 2 == 0 ? 6 : 3, 1, DevicePalettes.TextDim);
        }
    }

    private static void Magnet(DevicePen pen, float y)
    {
        pen.Part(8, y, 44, 12, DevicePalettes.SteelDark, DevicePalettes.Steel);
        for (var x = 13; x < 46; x += 4)
        {
            pen.Rect(x, y + 2, 3, 8, DevicePalettes.Copper);
            pen.Rect(x, y + 2, 1, 8, DevicePalettes.CopperLight);
        }
    }
}
