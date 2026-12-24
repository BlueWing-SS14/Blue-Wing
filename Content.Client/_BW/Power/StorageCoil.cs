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

    private readonly Texture _turn;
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
        _turn = cache.GetTexture(DeviceStylesheet.DeviceRoot / "coil_turn.png");
        _lampOn = cache.GetTexture(DeviceStylesheet.DeviceRoot / "led_on.png");
        _lampLow = cache.GetTexture(DeviceStylesheet.DeviceRoot / "led_red.png");
        _lampOff = cache.GetTexture(DeviceStylesheet.DeviceRoot / "led_off.png");
        _font = cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        SetSize = new Vector2(264, (Turns * TurnHeight + Top * 2) * DevicePen.Cell);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var bottom = Top + Turns * TurnHeight;

        // The core between two clamped flanges.
        pen.Rect(37, Top, 24, Turns * TurnHeight, DevicePalettes.Outline);
        pen.Rect(39, Top, 20, Turns * TurnHeight, DevicePalettes.SteelDark);
        pen.Rect(41, Top, 4, Turns * TurnHeight, DevicePalettes.Steel);
        Flange(pen, 2);
        Flange(pen, bottom + 1);

        // Turns that hold charge are bright. Anything above zero lights the lowest one.
        var lit = Level <= 0 ? 0 : Math.Max(1, (int) MathF.Floor(Level * Turns + 0.001f));
        for (var i = 0; i < Turns; i++)
        {
            var y = bottom - (i + 1) * TurnHeight;
            var light = i < lit ? Color.White : new Color(0.3f, 0.32f, 0.36f);
            pen.Texture(_turn, 17, y, light);
            if (Doubled)
            {
                // The outer winding is cut open, only the ends of its turns are seen.
                foreach (var x in new[] { 8, 82 })
                {
                    pen.Part(x, y, 8, TurnHeight, i < lit ? DevicePalettes.Copper : DevicePalettes.CopperDark, i < lit ? DevicePalettes.CopperLight : DevicePalettes.SteelDark);
                    pen.Rect(x + 3, y + 3, 2, 2, DevicePalettes.Outline);
                }
            }

            // Every fifth turn has a lamp, those are the quarters.
            if (i % 5 != 4)
                continue;

            var mark = y;
            pen.Rect(94, mark, 6, 1, DevicePalettes.Text);
            pen.Texture(i < lit ? Level <= 0.2f ? _lampLow : _lampOn : _lampOff, 102, mark - 5);
            pen.Text(_font, (i / 5) switch { 0 => "1/4", 1 => "1/2", 2 => "3/4", _ => "1" }, 121, mark, DevicePalettes.ShellInk);
        }
    }

    private static void Flange(DevicePen pen, float y)
    {
        pen.Part(5, y, 88, 6, DevicePalettes.SteelDark, DevicePalettes.Steel);
        foreach (var x in new[] { 9, 47, 85 })
        {
            pen.Rect(x, y + 2, 3, 2, DevicePalettes.Outline);
        }
    }
}
