// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Screen;

/// <summary>
///     A pressure as a row of blocks with two marks under it: the least that will do, and what it is meant to work at.
/// </summary>
public sealed class PressureScale : Control
{
    private const int Block = 4;
    private const int Gap = 1;
    private const int BlockHeight = 6;

    private readonly Font _font;

    public float Pressure { get; set; }
    public float Least { get; set; } = 1;
    public float Working { get; set; } = 2;

    /// <summary>The right end of the scale.</summary>
    public float Limit => Working * 1.5f;

    public PressureScale()
    {
        _font = IoCManager.Resolve<IResourceCache>().GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        HorizontalExpand = true;
        SetHeight = 34;
        MouseFilter = MouseFilterMode.Ignore;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var count = (int) ((Width / DevicePen.Cell + Gap) / (Block + Gap));
        var width = count * (Block + Gap) - Gap;
        var enough = Pressure > Least;
        for (var i = 0; i < count; i++)
        {
            // A block is lit when the pressure has reached its middle, the first one with any gas at all.
            var on = Pressure >= Limit * (i + 0.5f) / count || i == 0 && Pressure > 0.1f;
            pen.Rect(i * (Block + Gap), 0, Block, BlockHeight,
                on ? enough ? DevicePalettes.Phosphor : DevicePalettes.Rust : DevicePalettes.PhosphorDim.WithAlpha(0.35f));
        }

        Mark(pen, width * Least / Limit, Loc.GetString("bw-device-cryo-least", ("pressure", $"{Least:0}")), enough);
        Mark(pen, width * Working / Limit, Loc.GetString("bw-device-cryo-working", ("pressure", $"{Working:0}")), Pressure >= Working);
    }

    private void Mark(DevicePen pen, float at, string text, bool reached)
    {
        var x = MathF.Round(at);
        var color = reached ? DevicePalettes.Phosphor : DevicePalettes.PhosphorSoft;
        pen.Rect(x - 1, 0, 1, BlockHeight + 2, DevicePalettes.Screen);
        pen.Rect(x, 0, 1, BlockHeight + 3, color);
        pen.Text(_font, text, x, BlockHeight + 7, color);
    }
}
