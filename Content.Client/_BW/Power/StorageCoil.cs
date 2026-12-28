// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Power;

/// <summary>
///     The coil of a magnetic storage in section, with a lamp for every turn and marks of the quarters.
/// </summary>
public sealed class StorageCoil : Control
{
    private const int Turns = 20;
    private const float TurnHeight = 7;
    private const float Top = 9;

    /// <summary>Energy that one winding holds. A bigger storage has a second one around the first.</summary>
    private const float WindingCapacity = 16_000_000;

    private readonly Texture _turnLive;
    private readonly Texture _turnDead;
    private readonly Texture _sectionLive;
    private readonly Texture _sectionDead;
    private readonly Texture _flangeTop;
    private readonly Texture _flangeBottom;
    private readonly Texture _lampOn;
    private readonly Texture _lampLow;
    private readonly Texture _lampOff;
    private readonly Font _font;

    public float Level;
    public float Capacity;

    private bool Doubled => Capacity > WindingCapacity * 1.5f;

    public StorageCoil()
    {
        var cache = IoCManager.Resolve<IResourceCache>();
        _turnLive = cache.GetTexture(DeviceStylesheet.DeviceRoot / "coil_turn_live.png");
        _turnDead = cache.GetTexture(DeviceStylesheet.DeviceRoot / "coil_turn_dead.png");
        _sectionLive = cache.GetTexture(DeviceStylesheet.DeviceRoot / "coil_section_live.png");
        _sectionDead = cache.GetTexture(DeviceStylesheet.DeviceRoot / "coil_section_dead.png");
        _flangeTop = cache.GetTexture(DeviceStylesheet.DeviceRoot / "coil_flange_top.png");
        _flangeBottom = cache.GetTexture(DeviceStylesheet.DeviceRoot / "coil_flange_bottom.png");
        _lampOn = cache.GetTexture(DeviceStylesheet.DeviceRoot / "led_on.png");
        _lampLow = cache.GetTexture(DeviceStylesheet.DeviceRoot / "led_red.png");
        _lampOff = cache.GetTexture(DeviceStylesheet.DeviceRoot / "led_off.png");
        HorizontalAlignment = HAlignment.Center;
        VerticalAlignment = VAlignment.Center;
        _font = cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
    }

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        return DevicePen.Fit(132, Turns * TurnHeight + Top * 2, UIScale);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = DevicePen.Whole(handle, UIScale);
        var bottom = Top + Turns * TurnHeight;

        pen.Texture(_flangeTop, 2, 0);
        pen.Texture(_flangeBottom, 2, bottom);

        // Turns that hold charge are bright. Anything above zero lights the lowest one.
        var lit = Level <= 0 ? 0 : Math.Max(1, (int) MathF.Floor(Level * Turns + 0.001f));
        for (var i = 0; i < Turns; i++)
        {
            var y = bottom - (i + 1) * TurnHeight;
            pen.Texture(i < lit ? _turnLive : _turnDead, 15, y);
            if (Doubled)
            {
                // The outer winding is cut open, only the ends of its turns are seen.
                var section = i < lit ? _sectionLive : _sectionDead;
                pen.Texture(section, 6, y);
                pen.Texture(section, 84, y);
            }

            // Every fifth turn has a lamp, those are the quarters.
            if (i % 5 != 4)
                continue;

            var mark = y;
            pen.Rect(98, mark, 3, 1, DevicePalettes.Text);
            pen.Texture(i < lit ? Level <= 0.2f ? _lampLow : _lampOn : _lampOff, 102, mark - 5);
            pen.Text(_font, (i / 5) switch { 0 => "1/4", 1 => "1/2", 2 => "3/4", _ => "1" }, 121, mark, DevicePalettes.ShellInk);
        }
    }
}
