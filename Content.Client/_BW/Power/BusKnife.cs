// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Power;

/// <summary>
///     A knife switch in the middle of a busbar. Pressed means closed. An open one leaves a gap one can see.
/// </summary>
public sealed class BusKnife : BaseButton
{
    /// <summary>How far the grip sits from the hinge.</summary>
    private const float GripDistance = 26;

    /// <summary>Where the bus comes to the switch, in squares from its top.</summary>
    public const float BusY = 36;

    private readonly Font _font;

    public bool Live;

    public BusKnife()
    {
        ToggleMode = true;
        MuteSounds = true;
        MouseFilter = MouseFilterMode.Stop;
        SetSize = new Vector2(104, 96);
        _font = IoCManager.Resolve<IResourceCache>().GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        OnPressed += _ => UserInterfaceManager.GetUIController<DeviceSoundUIController>().Play(DeviceSound.Breaker);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var (copper, light) = Live
            ? (DevicePalettes.Copper, DevicePalettes.CopperLight)
            : (DevicePalettes.CopperDark, DevicePalettes.Copper);

        var hinge = new Vector2(44, BusY);
        var closed = new Vector2(5, BusY);
        var open = new Vector2(19, 7);

        // Where the grip is on its way from the closed end to the open one.
        Vector2 At(float way) => hinge + Vector2.Normalize(Vector2.Lerp(closed, open, way) - hinge) * GripDistance;

        // The side plate that guides the handle, rubbed bright along its way.
        pen.Part(1, 0, 40, 28, DevicePalettes.Key.PressedElement, DevicePalettes.SteelDark);
        var last = At(0);
        for (var i = 1; i <= 8; i++)
        {
            pen.Line(last, At(i / 8f), 9, DevicePalettes.Outline);
            last = At(i / 8f);
        }

        last = At(0);
        for (var i = 1; i <= 8; i++)
        {
            var next = At(i / 8f);
            pen.Line(last, next, 5, DevicePalettes.Bakelite);
            pen.Line(last + new Vector2(3, 1), next + new Vector2(3, 1), 1, DevicePalettes.SteelDark);
            pen.Line(last - new Vector2(4, 0), next - new Vector2(4, 0), 1, DevicePalettes.Steel);
            last = next;
        }

        pen.Text(_font, "I", 6, 22, Pressed ? DevicePalettes.Text : DevicePalettes.TextDim);
        pen.Text(_font, "O", 10, 8, Pressed ? DevicePalettes.TextDim : DevicePalettes.Text);

        // The base with the jaw on the left and the hinge on the right.
        pen.Part(0, BusY - 10, 52, 21, DevicePalettes.Bakelite, DevicePalettes.SteelDark);
        pen.Part(2, BusY - 8, 9, 16, copper, light);
        pen.Rect(4, BusY - 3, 7, 6, DevicePalettes.Outline);
        pen.Rect(3, BusY - 4, 8, 1, DevicePalettes.Paper);
        pen.Rect(3, BusY + 3, 8, 1, DevicePalettes.Steel);
        pen.Part(40, BusY - 8, 10, 16, copper, light);

        // The blade is steel, so that it is not taken for the bus.
        var tip = Pressed ? closed : open;
        var way = Vector2.Normalize(tip - hinge);
        pen.Line(hinge, tip, 7, DevicePalettes.Outline);
        pen.Line(hinge, tip, 5, DevicePalettes.SteelDark);
        pen.Line(hinge - Vector2.UnitY, tip - Vector2.UnitY, 2, DevicePalettes.Steel);
        pen.Part(hinge.X - 3, hinge.Y - 3, 6, 6, DevicePalettes.Steel, DevicePalettes.Paper);

        // A thick grip across the blade, with ribs for the fingers and a dark side turned away from the light.
        var grip = hinge + way * GripDistance;
        var x = MathF.Round(grip.X) - 8;
        var y = MathF.Round(grip.Y) - 8;
        var bright = IsHovered && !Disabled;
        var face = bright ? DevicePalettes.HandleRedLight : DevicePalettes.HandleRed;
        var edge = bright ? DevicePalettes.CopperLight : DevicePalettes.HandleRedLight;
        pen.Rect(x + 1, y + 15, 16, 2, DevicePalettes.Outline.WithAlpha(0.6f));
        pen.Part(x, y, 16, 16, face, edge);
        pen.Rect(x + 1, y + 11, 14, 4, DevicePalettes.DialDanger.WithAlpha(0.35f));
        pen.Rect(x + 1, y + 13, 14, 2, DevicePalettes.Outline.WithAlpha(0.45f));
        for (var i = 0; i < 4; i++)
        {
            pen.Rect(x + 3 + i * 3, y + 3, 1, 9, DevicePalettes.Outline);
            pen.Rect(x + 4 + i * 3, y + 3, 1, 8, edge);
        }
    }
}
