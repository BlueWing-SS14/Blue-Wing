// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Screen;

/// <summary>
///     A pass as it is going to look, drawn on a screen in the proportions of a real one: the icon in the place of a
///     photograph, the name and the job under it.
/// </summary>
public sealed class CardPreview : Control
{
    private readonly TextureRect _icon;
    private readonly Label _name;
    private readonly Label _job;

    public string? CardName
    {
        set
        {
            _name.Text = value;
            _name.ToolTip = value;
        }
    }

    public string? Job
    {
        set
        {
            _job.Text = value;
            _job.ToolTip = value;
        }
    }

    /// <summary>Null leaves an empty place for it.</summary>
    public Texture? Icon
    {
        set => _icon.Texture = value;
    }

    public CardPreview()
    {
        SetSize = new Vector2(190, 270);
        MouseFilter = MouseFilterMode.Ignore;
        HorizontalAlignment = HAlignment.Center;
        VerticalAlignment = VAlignment.Center;
        AddChild(new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 2,
            Margin = new Thickness(12, 42, 12, 10),
            Children =
            {
                (_icon = new TextureRect
                {
                    SetSize = new Vector2(96, 96),
                    Stretch = TextureRect.StretchMode.KeepAspectCentered,
                    HorizontalAlignment = HAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 14),
                }),
                new Label { Text = Loc.GetString("agent-id-ui-input-name"), StyleClasses = { DeviceClass.Marking } },
                (_name = new Label { StyleClasses = { DeviceClass.ReadoutGreen }, ClipText = true, MouseFilter = MouseFilterMode.Pass }),
                new Label { Text = Loc.GetString("agent-id-ui-input-job"), StyleClasses = { DeviceClass.Marking }, Margin = new Thickness(0, 4, 0, 0) },
                (_job = new Label { StyleClasses = { DeviceClass.ReadoutGreen }, ClipText = true, MouseFilter = MouseFilterMode.Pass }),
            },
        });
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = MathF.Floor(Width / DevicePen.Cell);
        var height = MathF.Floor(Height / DevicePen.Cell);
        ScreenFrame.Draw(pen, 0, 0, width, height, DevicePalettes.Phosphor, false);

        // The hole for a clip and the strip under it.
        ScreenFrame.Draw(pen, width / 2 - 8, 4, 16, 5, DevicePalettes.Phosphor, false);
        pen.Rect(1, 13, width - 2, 3, DevicePalettes.PhosphorDim);

        ScreenFrame.Draw(pen, width / 2 - 26, 19, 52, 52, _icon.Texture == null ? DevicePalettes.PhosphorSoft : DevicePalettes.PhosphorDim, _icon.Texture == null);
    }
}
