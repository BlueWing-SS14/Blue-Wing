// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Terminal;

/// <summary>
///     One line of a readout: a name, dots up to the right edge, a value. Children stand in for the value, for controls
///     that a window fills in itself.
/// </summary>
public sealed class TerminalField : BoxContainer
{
    private readonly Label _key = new() { StyleClasses = { TerminalClass.Key }, VerticalAlignment = VAlignment.Center };
    private readonly Label _value = new() { StyleClasses = { TerminalClass.Value }, VerticalAlignment = VAlignment.Center };

    public string? Key
    {
        get => _key.Text;
        // Upstream names of fields come with a colon, the dots replace it.
        set => _key.Text = value?.TrimEnd(' ', ':');
    }

    public string? Value
    {
        get => _value.Text;
        set => _value.Text = value;
    }

    public TerminalField()
    {
        Orientation = LayoutOrientation.Horizontal;
        HorizontalExpand = true;
        SeparationOverride = 6;
        AddChild(_key);
        AddChild(new Leader());
        var slot = new BoxContainer { VerticalAlignment = VAlignment.Center, Children = { _value } };
        AddChild(slot);
        XamlChildren = slot.Children;
    }

    private sealed class Leader : Control
    {
        /// <summary>One dot per character of the VGA font.</summary>
        private const float Step = 9;

        public Leader()
        {
            HorizontalExpand = true;
            MinSize = new Vector2(Step * 2, 16);
            VerticalAlignment = VAlignment.Center;
        }

        protected override void Draw(DrawingHandleScreen handle)
        {
            var size = Math.Max(1, MathF.Round(UIScale));
            var step = Step * UIScale;
            var y = MathF.Round(PixelHeight * 0.72f);
            // Counted from the right, so dots of neighbouring lines stand in columns.
            for (var x = PixelWidth - step; x >= 0; x -= step)
            {
                var left = MathF.Round(x);
                handle.DrawRect(new UIBox2(left, y, left + size, y + size), TerminalPalette.Faint);
            }
        }
    }
}
