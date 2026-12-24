// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Power;

/// <summary>
///     A knife switch in the middle of a busbar. Pressed means closed. An open one leaves a gap one can see.
/// </summary>
public sealed class BusKnife : BaseButton
{
    /// <summary>Where the bus comes to the switch, in squares from its top.</summary>
    public const float BusY = 27;

    public bool Live;

    public BusKnife()
    {
        ToggleMode = true;
        MuteSounds = true;
        MouseFilter = MouseFilterMode.Stop;
        SetSize = new Vector2(104, 78);
        OnPressed += _ => UserInterfaceManager.GetUIController<DeviceSoundUIController>().Play(DeviceSound.Breaker);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var (copper, light) = Live
            ? (DevicePalettes.Copper, DevicePalettes.CopperLight)
            : (DevicePalettes.CopperDark, DevicePalettes.Copper);

        // The base and the marks of where the handle stands.
        pen.Part(0, BusY - 10, 52, 21, DevicePalettes.Bakelite, DevicePalettes.SteelDark);

        // The jaw on the left, the hinge on the right.
        pen.Part(2, BusY - 8, 9, 16, copper, light);
        pen.Rect(4, BusY - 3, 7, 6, DevicePalettes.Outline);
        pen.Part(41, BusY - 8, 9, 16, copper, light);

        var hinge = new Vector2(45, BusY);
        var tip = Pressed ? new Vector2(6, BusY) : new Vector2(19, 6);
        var way = Vector2.Normalize(tip - hinge);
        pen.Line(hinge, tip, 7, DevicePalettes.Outline);
        pen.Line(hinge, tip, 5, DevicePalettes.Copper);
        pen.Line(hinge - Vector2.UnitY, tip - Vector2.UnitY, 1, DevicePalettes.CopperLight);
        pen.Rect(hinge.X - 1, hinge.Y - 1, 2, 2, DevicePalettes.Outline);

        // The handle stands on the blade near its end.
        var grip = hinge + way * 27;
        var red = IsHovered && !Disabled ? DevicePalettes.HandleRedLight : DevicePalettes.HandleRed;
        pen.Part(MathF.Round(grip.X) - 6, MathF.Round(grip.Y) - 5, 12, 11, red, DevicePalettes.HandleRedLight);
    }
}
