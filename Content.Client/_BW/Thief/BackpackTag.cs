// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Thief;

/// <summary>
///     A paper tag tied to the edge of a backpack, one for every set that may be taken. Tells which one it went to.
/// </summary>
public sealed class BackpackTag : Control
{
    private readonly Label _label;

    public BackpackTag()
    {
        SetHeight = 40;
        HorizontalExpand = true;
        MouseFilter = MouseFilterMode.Pass;
        AddChild(_label = new Label
        {
            Margin = new Thickness(32, 0, 8, 0),
            ClipText = true,
            Align = Label.AlignMode.Center,
        });
    }

    /// <param name="extra">One more than may be taken.</param>
    public void SetName(string? name, bool extra)
    {
        _label.Text = name ?? Loc.GetString("bw-device-thief-blank");
        _label.FontColorOverride = name == null ? DevicePalettes.TextFaint : extra ? DevicePalettes.InkRed : DevicePalettes.Ink;
        ToolTip = name;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = MathF.Floor(Width / DevicePen.Cell);
        var height = MathF.Floor(Height / DevicePen.Cell);

        // Cut corners at the end with the hole.
        for (var i = 0; i < 5; i++)
        {
            var top = 5 - i;
            pen.Rect(i, top, 1, height - 2 * top, DevicePalettes.Outline);
            if (i > 0)
                pen.Rect(i, top + 1, 1, height - 2 * top - 2, DevicePalettes.Paper);
        }

        pen.Rect(5, 0, width - 5, height, DevicePalettes.Outline);
        pen.Rect(5, 1, width - 6, height - 2, DevicePalettes.Paper);
        pen.Rect(5, height - 2, width - 6, 1, DevicePalettes.TextDim);

        // The ring in the hole and the string.
        pen.Disc(8, height / 2, 3, DevicePalettes.Copper);
        pen.Disc(8, height / 2, 1, DevicePalettes.Outline);
        pen.Line(new Vector2(8, height / 2), new Vector2(3, -4), 1, DevicePalettes.Thread);
    }
}
