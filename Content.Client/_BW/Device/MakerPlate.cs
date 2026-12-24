// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Stylesheets;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Device;

/// <summary>
///     The plate of the maker on a machine, with engraved lines: the model, the rating, the number.
/// </summary>
public sealed class MakerPlate : PanelContainer
{
    private readonly BoxContainer _lines;

    public MakerPlate()
    {
        StyleClasses.Add(DeviceClass.MakerPlate);
        HorizontalAlignment = HAlignment.Center;
        VerticalAlignment = VAlignment.Center;
        AddChild(_lines = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, VerticalAlignment = VAlignment.Center });
    }

    /// <summary>
    ///     Replaces the text. Cheap to call with the same lines on every update.
    /// </summary>
    public void SetLines(params string[] lines)
    {
        while (_lines.ChildCount < lines.Length)
        {
            _lines.AddChild(new Label { StyleClasses = { DeviceClass.Engraving }, Align = Label.AlignMode.Center });
        }

        for (var i = 0; i < _lines.ChildCount; i++)
        {
            var label = (Label) _lines.GetChild(i);
            label.Visible = i < lines.Length;
            if (i < lines.Length)
                label.Text = lines[i];
        }
    }

    /// <summary>
    ///     The number of a machine. The same for everyone, and it lasts as long as the machine does.
    /// </summary>
    public static string Serial(IEntityManager entities, EntityUid uid)
    {
        return Loc.GetString("bw-device-serial", ("number", Math.Abs(entities.GetNetEntity(uid).Id).ToString("D6")));
    }
}
