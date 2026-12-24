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
    private readonly Font _font;

    public List<string> Positions = new();
    public int Position;

    /// <summary>The pin is in. Goes with <see cref="BaseButton.Disabled"/>.</summary>
    public bool Pinned;

    public LineSelector()
    {
        _font = IoCManager.Resolve<IResourceCache>().GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        MouseFilter = MouseFilterMode.Stop;
        MuteSounds = true;
        SetSize = new Vector2(124, 56);
        HorizontalAlignment = HAlignment.Center;
        OnPressed += _ => UserInterfaceManager.GetUIController<DeviceSoundUIController>().Play(DeviceSound.Breaker);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var last = Math.Max(1, Positions.Count - 1);
        for (var i = 0; i < Positions.Count; i++)
        {
            var x = 13 + 36f * i / last;
            pen.Text(_font, Positions[i], x, 4, i == Position ? DevicePalettes.Accent : DevicePalettes.TextDim);
            pen.Rect(MathF.Round(x), 9, 1, 2, i == Position ? DevicePalettes.Accent : DevicePalettes.TextDim);
        }

        pen.Part(4, 12, 54, 14, DevicePalettes.Bakelite, DevicePalettes.SteelDark);
        pen.Rect(10, 18, 42, 3, DevicePalettes.Outline);
        pen.Rect(10, 20, 42, 1, DevicePalettes.SteelDark);

        // The paint is worn between the ends, where the handle goes to and fro.
        pen.Rect(26, 14, 6, 1, DevicePalettes.SteelDark);
        pen.Rect(29, 24, 9, 1, DevicePalettes.SteelDark);

        var at = MathF.Round(13 + 36f * Position / last);
        var red = IsHovered && !Disabled ? DevicePalettes.HandleRedLight : DevicePalettes.HandleRed;
        pen.Part(at - 6, 10, 13, 18, red, DevicePalettes.HandleRedLight);
        for (var i = 0; i < 3; i++)
        {
            pen.Rect(at - 3 + i * 3, 14, 1, 10, DevicePalettes.Outline);
        }

        if (!Pinned)
            return;

        // The pin goes through the slot right beside the handle.
        var side = Position == 0 ? at + 8 : at - 13;
        pen.Part(side, 9, 6, 17, DevicePalettes.Steel, DevicePalettes.Paper);
        pen.Rect(side + 2, 13, 2, 9, DevicePalettes.SteelDark);
    }
}
