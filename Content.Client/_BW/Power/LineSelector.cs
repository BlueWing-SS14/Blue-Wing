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
///     A handle that throws the output over from one line to another. A pin holds it while the machine runs.
/// </summary>
public sealed class LineSelector : BaseButton
{
    private const float First = 15;
    private const float Travel = 32;

    private readonly Texture _track;
    private readonly Texture _grip;
    private readonly Texture _gripHover;
    private readonly Texture _pin;
    private readonly Font _font;

    public List<string> Positions = new();
    public int Selected;

    /// <summary>The pin is in. Goes with <see cref="BaseButton.Disabled"/>.</summary>
    public bool Pinned;

    public LineSelector()
    {
        var cache = IoCManager.Resolve<IResourceCache>();
        _track = cache.GetTexture(DeviceStylesheet.DeviceRoot / "slide_track.png");
        _grip = cache.GetTexture(DeviceStylesheet.DeviceRoot / "slide_grip.png");
        _gripHover = cache.GetTexture(DeviceStylesheet.DeviceRoot / "slide_grip_hover.png");
        _pin = cache.GetTexture(DeviceStylesheet.DeviceRoot / "pin.png");
        _font = cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        MouseFilter = MouseFilterMode.Stop;
        MuteSounds = true;
        HorizontalAlignment = HAlignment.Center;
        VerticalAlignment = VAlignment.Center;
        OnPressed += _ => UserInterfaceManager.GetUIController<DeviceSoundUIController>().Play(DeviceSound.Breaker);
    }

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        return DevicePen.Fit(62, 32, UIScale);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = DevicePen.Whole(handle, UIScale);
        var last = Math.Max(1, Positions.Count - 1);
        for (var i = 0; i < Positions.Count; i++)
        {
            var x = First + Travel * i / last;
            var color = i == Selected ? DevicePalettes.Accent : DevicePalettes.TextDim;
            pen.Text(_font, Positions[i], x, 4, color);
            pen.Rect(MathF.Round(x), 9, 1, 2, color);
        }

        var at = MathF.Round(First + Travel * Selected / last);
        pen.Texture(_track, 0, 12);
        pen.Texture(IsHovered && !Disabled ? _gripHover : _grip, at - 8, 10);

        // The pin goes through the slot right beside the handle.
        if (Pinned)
            pen.Texture(_pin, Selected == 0 ? at + 9 : at - 15, 11);
    }
}
