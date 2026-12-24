// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Screen;

/// <summary>
///     A choice on a digital screen. The chosen one is shown in reverse, dark on light, so it can be told without colour.
/// </summary>
public sealed class ScreenKey : BaseButton
{
    private readonly Label _label;
    private bool _active;
    private bool _danger;
    private bool _line;

    public string? Text
    {
        get => _label.Text;
        set => _label.Text = value;
    }

    /// <summary>This is what is on now.</summary>
    public bool Active
    {
        get => _active;
        set
        {
            _active = value;
            Recolor();
        }
    }

    /// <summary>For things that cannot be taken back.</summary>
    public bool Danger
    {
        get => _danger;
        set
        {
            _danger = value;
            Recolor();
        }
    }

    /// <summary>A line of text without a frame, to the left. For lists where nothing is pressed.</summary>
    public bool Line
    {
        get => _line;
        set
        {
            _line = value;
            _label.HorizontalAlignment = value ? HAlignment.Left : HAlignment.Center;
        }
    }

    /// <summary>For long names: takes the width there is and cuts the rest off. Give it a tooltip.</summary>
    public bool Clip
    {
        set
        {
            _label.ClipText = value;
            _label.HorizontalAlignment = value ? HAlignment.Stretch : HAlignment.Center;
        }
    }

    public ScreenKey()
    {
        MouseFilter = MouseFilterMode.Stop;
        MinHeight = 24;
        AddChild(_label = new Label
        {
            StyleClasses = { DeviceClass.ReadoutGreen },
            HorizontalAlignment = HAlignment.Center,
            VerticalAlignment = VAlignment.Center,
            Margin = new Thickness(8, 2),
        });
        Recolor();
    }

    // What is on stays bright even when it cannot be pressed now.
    private Color Ink => Disabled && !_active ? DevicePalettes.PhosphorDim : _danger ? DevicePalettes.Rust : DevicePalettes.Phosphor;

    protected override void DrawModeChanged()
    {
        base.DrawModeChanged();
        Recolor();
    }

    private void Recolor()
    {
        // The base class calls this before the label is there.
        if (_label != null)
            _label.FontColorOverride = _active ? DevicePalettes.Screen : Ink;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = Width / DevicePen.Cell;
        var height = Height / DevicePen.Cell;
        if (_active)
        {
            pen.Rect(0, 0, width, height, Ink);
            return;
        }

        if (_line)
        {
            if (IsHovered && !Disabled && MouseFilter != MouseFilterMode.Ignore)
                pen.Rect(0, 0, width, height, DevicePalettes.PhosphorDim.WithAlpha(0.5f));
            return;
        }

        var frame = IsHovered && !Disabled ? Ink : DevicePalettes.PhosphorDim;
        pen.Rect(0, 0, width, 1, frame);
        pen.Rect(0, height - 1, width, 1, frame);
        pen.Rect(0, 0, 1, height, frame);
        pen.Rect(width - 1, 0, 1, height, frame);
    }
}
