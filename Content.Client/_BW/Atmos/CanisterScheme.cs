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

    private readonly IResourceCache _cache;
    private readonly Font _font;
    private readonly string _canister = Loc.GetString("bw-device-canister");
    private readonly string _reducer = Loc.GetString("bw-device-reducer");
    private readonly string _toTank = Loc.GetString("bw-device-to-tank");
    private readonly string _toRoom = Loc.GetString("bw-device-to-room");

    public bool Tank;
    public bool Open;

    public CanisterScheme()
    {
        _cache = IoCManager.Resolve<IResourceCache>();
        _font = _cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        HorizontalAlignment = HAlignment.Center;
    }

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        return DevicePen.Fit(214, 34, UIScale);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = DevicePen.Whole(handle, UIScale);
        pen.Stretch(Get("pipe"), 34, Middle - 4, 90, 8);

        pen.Texture(Get("tank_box"), 0, Middle - 11);
        pen.Text(_font, _canister, 20, Middle, DevicePalettes.Paper);
        pen.Texture(Get("reducer"), 45, Middle - 9);
        pen.Text(_font, _reducer, 68, Middle, DevicePalettes.Paper);

        // The wheel of the valve, turned by a quarter of the way between its spokes when it is open.
        pen.Texture(Get(Open ? "handwheel_open" : "handwheel"), 96, Middle - 12);

        // Two ways out and the valve that chooses between them.
        ToTank(pen);
        ToRoom(pen);
        pen.Texture(Get(Tank ? "selector_up" : "selector_down"), 121, Middle - 15);
    }

    private Texture Get(string name)
    {
        return _cache.GetTexture(DeviceStylesheet.DeviceRoot / $"{name}.png");
    }

    private void ToTank(DevicePen pen)
    {
        // Up to the bay over the scheme. Without a tank the end is plugged.
        const float x = 201;
        var top = -pen.Cells(26);
        pen.Stretch(Get("pipe_up"), x - 4, top, 8, 3 - top);
        pen.Texture(Get("elbow"), x - 7, 0);
        if (Tank)
            pen.Texture(Get("union_nut"), x - 8, top - 1);
        else
            pen.Texture(Get("pipe_plug"), x - 7, top + 1);

        Tablet(pen, 147, 7, 48, Tank, _toTank);
    }

    private void ToRoom(DevicePen pen)
    {
        pen.Texture(Get("diffuser"), 197, 16);
        Tablet(pen, 147, 27, 52, !Tank, _toRoom);
    }

    private void Tablet(DevicePen pen, float x, float y, float width, bool chosen, string text)
    {
        pen.Part(x, y - 7, width, 14, chosen ? DevicePalettes.Paper : DevicePalettes.Bakelite, chosen ? DevicePalettes.Paper : DevicePalettes.SteelDark);
        pen.Text(_font, text, x + width / 2, y, chosen ? DevicePalettes.Outline : DevicePalettes.TextFaint);
    }
}
