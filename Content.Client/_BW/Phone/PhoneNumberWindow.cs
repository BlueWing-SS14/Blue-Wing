// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Phone;

/// <summary>
///     The number that has been dialled, one little wheel for a digit. The wheels that were not used show their blank side.
/// </summary>
public sealed class PhoneNumberWindow : Control
{
    public const int Digits = 5;
    private const float Wheel = 14;

    private readonly Font _font;

    public string Number = string.Empty;

    public PhoneNumberWindow()
    {
        _font = IoCManager.Resolve<IResourceCache>().GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 24);
        SetSize = new Vector2((Digits * Wheel + 5) * DevicePen.Cell, 40);
        HorizontalAlignment = HAlignment.Center;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        pen.Rect(0, 0, Digits * Wheel + 5, 20, DevicePalettes.Outline);
        pen.Rect(0, 19, Digits * Wheel + 5, 1, DevicePalettes.SteelDark);
        for (var i = 0; i < Digits; i++)
        {
            var x = 3 + i * Wheel;
            pen.Rect(x, 2, Wheel - 1, 16, i < Number.Length ? DevicePalettes.Paper : DevicePalettes.SteelDark);
            pen.Rect(x, 2, Wheel - 1, 2, DevicePalettes.TextFaint);
            pen.Rect(x, 16, Wheel - 1, 2, DevicePalettes.TextFaint);
            if (i < Number.Length)
                pen.Text(_font, Number[i].ToString(), x + 6.5f, 11, DevicePalettes.Ink);
        }
    }
}
