// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Atmos;

/// <summary>
///     The way of the gas out of a canister: through the reducer and the valve into the tank that is connected, and into
///     the room when there is none. A vane shows which of the two it is now.
/// </summary>
public sealed class CanisterScheme : Control
{
    private const float Middle = 17;

    private readonly Font _font;
    private readonly string _canister = Loc.GetString("bw-device-canister");
    private readonly string _reducer = Loc.GetString("bw-device-reducer");
    private readonly string _toTank = Loc.GetString("bw-device-to-tank");
    private readonly string _toRoom = Loc.GetString("bw-device-to-room");

    public bool Tank;
    public bool Open;

    public CanisterScheme()
    {
        _font = IoCManager.Resolve<IResourceCache>().GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        SetSize = new Vector2(420, 68);
        HorizontalAlignment = HAlignment.Center;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        pen.Rect(34, Middle - 3, 100, 6, DevicePalettes.Outline);
        pen.Rect(34, Middle - 2, 100, 4, DevicePalettes.SteelDark);
        pen.Rect(34, Middle - 2, 100, 1, DevicePalettes.Steel);
        Arrow(pen, 41);
        Arrow(pen, 89);

        pen.Part(0, Middle - 10, 36, 20, DevicePalettes.SteelDark, DevicePalettes.Steel);
        pen.Text(_font, _canister, 18, Middle, DevicePalettes.Text);
        pen.Part(48, Middle - 8, 38, 16, DevicePalettes.Copper, DevicePalettes.CopperLight);
        pen.Text(_font, _reducer, 67, Middle, DevicePalettes.Outline);

        // The wheel of the valve, turned by a quarter of the way between its spokes when it is open.
        pen.RoundPart(107, Middle, 10, DevicePalettes.HandleRed, DevicePalettes.HandleRedLight);
        pen.Disc(107, Middle, 6, DevicePalettes.Bakelite);
        for (var i = 0; i < 4; i++)
        {
            var angle = i * MathF.PI / 2 + (Open ? MathF.PI / 4 : 0);
            pen.Line(new Vector2(107, Middle), new Vector2(107, Middle) + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * 7, 2, DevicePalettes.HandleRedLight);
        }

        // Two ways out and the vane between them.
        Way(pen, 7, Tank, _toTank);
        Way(pen, 27, !Tank, _toRoom);
        pen.RoundPart(133, Middle, 6, DevicePalettes.SteelDark, DevicePalettes.Steel);
        pen.Line(new Vector2(133, Middle), new Vector2(144, Tank ? 8 : 26), 3, DevicePalettes.Outline);
        pen.Line(new Vector2(133, Middle), new Vector2(144, Tank ? 8 : 26), 2, DevicePalettes.CopperLight);
    }

    private void Way(DevicePen pen, float y, bool chosen, string text)
    {
        pen.Part(145, y - 7, 62, 14, chosen ? DevicePalettes.Paper : DevicePalettes.Bakelite, chosen ? DevicePalettes.Paper : DevicePalettes.SteelDark);
        pen.Text(_font, text, 176, y, chosen ? DevicePalettes.Outline : DevicePalettes.TextFaint);
    }

    private static void Arrow(DevicePen pen, float x)
    {
        for (var i = 0; i < 2; i++)
        {
            pen.Rect(x + i, Middle - 2 + i, 2, 4 - i * 2, DevicePalettes.Outline);
        }
    }
}
