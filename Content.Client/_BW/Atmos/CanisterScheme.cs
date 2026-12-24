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
///     the room when there is none. A vane shows which of the two it is now, a pipe goes up to the bay of the tank, and the
///     way to the room ends in a grille.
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
        SetSize = new Vector2(428, 68);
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
        ToTank(pen);
        ToRoom(pen);
        pen.RoundPart(133, Middle, 6, DevicePalettes.SteelDark, DevicePalettes.Steel);
        pen.Line(new Vector2(133, Middle), new Vector2(144, Tank ? 8 : 26), 3, DevicePalettes.Outline);
        pen.Line(new Vector2(133, Middle), new Vector2(144, Tank ? 8 : 26), 2, DevicePalettes.CopperLight);
    }

    private void ToTank(DevicePen pen)
    {
        // Up to the bay over the scheme. Without a tank the end is plugged.
        const float x = 200;
        pen.Rect(190, 4, 14, 6, DevicePalettes.Outline);
        pen.Rect(190, 5, 13, 4, DevicePalettes.SteelDark);
        pen.Rect(190, 5, 13, 1, DevicePalettes.Steel);
        pen.Rect(x - 4, -13, 8, 22, DevicePalettes.Outline);
        pen.Rect(x - 3, -13, 6, 21, DevicePalettes.SteelDark);
        pen.Rect(x - 3, -13, 1, 21, DevicePalettes.Steel);
        pen.Part(x - 6, -3, 12, 5, DevicePalettes.SteelDark, DevicePalettes.Steel);
        if (Tank)
        {
            // A union nut.
            pen.Part(x - 7, -14, 14, 7, DevicePalettes.Copper, DevicePalettes.CopperLight);
            for (var i = 0; i < 4; i++)
            {
                pen.Rect(x - 5 + i * 3, -12, 1, 4, DevicePalettes.CopperDark);
            }
        }
        else
        {
            pen.Part(x - 6, -12, 12, 4, DevicePalettes.HandleRed, DevicePalettes.HandleRedLight);
        }

        Tablet(pen, 145, 7, 48, Tank, _toTank);
    }

    private void ToRoom(DevicePen pen)
    {
        // A flared mouth with holes in it.
        for (var i = 0; i < 6; i++)
        {
            pen.Rect(196 + i, 24 - i, 1, 6 + i * 2, DevicePalettes.Outline);
            pen.Rect(196 + i, 25 - i, 1, 4 + i * 2, i == 0 ? DevicePalettes.Steel : DevicePalettes.SteelDark);
        }

        pen.Part(201, 17, 12, 20, DevicePalettes.SteelDark, DevicePalettes.Steel);
        for (var y = 0; y < 8; y++)
        {
            for (var x = y % 2; x < 5; x++)
            {
                pen.Rect(203 + x * 2 - y % 2, 19 + y * 2, 1, 1, DevicePalettes.Outline);
            }
        }

        Tablet(pen, 145, 27, 52, !Tank, _toRoom);
    }

    private void Tablet(DevicePen pen, float x, float y, float width, bool chosen, string text)
    {
        pen.Part(x, y - 7, width, 14, chosen ? DevicePalettes.Paper : DevicePalettes.Bakelite, chosen ? DevicePalettes.Paper : DevicePalettes.SteelDark);
        pen.Text(_font, text, x + width / 2, y, chosen ? DevicePalettes.Outline : DevicePalettes.TextFaint);
    }

    private static void Arrow(DevicePen pen, float x)
    {
        for (var i = 0; i < 2; i++)
        {
            pen.Rect(x + i, Middle - 2 + i, 2, 4 - i * 2, DevicePalettes.Outline);
        }
    }
}
