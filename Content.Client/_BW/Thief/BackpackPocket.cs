// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Thief;

/// <summary>
///     A pocket sewn to the inside of a backpack: tools held by a strap and a card that says what they are. The strap of
///     a chosen one is buttoned up over the card, the strap of any other hangs open.
/// </summary>
public sealed class BackpackPocket : ContainerButton
{
    private const int StrapWidth = 14;

    private readonly StyleBoxTexture _cloth;

    public BackpackPocket(string title, string text, Texture icon)
    {
        _cloth = new StyleBoxTexture
        {
            Texture = IoCManager.Resolve<IResourceCache>().GetTexture(DeviceStylesheet.DeviceRoot / "pocket.png"),
            Mode = StyleBoxTexture.StretchMode.Tile,
        };

        HorizontalExpand = true;
        VerticalExpand = true;

        var name = new RichTextLabel();
        name.SetMessage(title, defaultColor: DevicePalettes.InkRed);
        var description = new RichTextLabel { VerticalAlignment = VAlignment.Top };
        description.SetMessage(text.Replace('\n', ' '), defaultColor: DevicePalettes.Ink);

        AddChild(new BoxContainer
        {
            SeparationOverride = 12,
            Margin = new Thickness(18, 18, 16, 16),
            Children =
            {
                new TextureRect
                {
                    Texture = icon,
                    SetSize = new Vector2(80, 80),
                    Stretch = TextureRect.StretchMode.KeepAspectCentered,
                    VerticalAlignment = VAlignment.Center,
                },
                new PanelContainer
                {
                    StyleClasses = { DeviceClass.Tag },
                    HorizontalExpand = true,
                    Children =
                    {
                        new BoxContainer
                        {
                            Orientation = BoxContainer.LayoutOrientation.Vertical,
                            SeparationOverride = 4,
                            Margin = new Thickness(6, 4),
                            Children = { name, description },
                        },
                    },
                },
            },
        });
        AddChild(new Strap(this));
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        _cloth.Draw(handle, PixelSizeBox, UIScale);

        var pen = new DevicePen(handle, UIScale);
        var width = MathF.Floor(Width / DevicePen.Cell);
        var height = MathF.Floor(Height / DevicePen.Cell);

        // The mouth of the pocket is doubled over, the other sides are sewn on.
        pen.Rect(0, 0, width, 1, DevicePalettes.Outline);
        pen.Rect(0, 1, width, 1, DevicePalettes.Thread.WithAlpha(IsHovered ? 0.7f : 0.25f));
        pen.Rect(0, height - 1, width, 1, DevicePalettes.Outline);
        pen.Rect(0, 0, 1, height, DevicePalettes.Outline);
        pen.Rect(width - 1, 0, 1, height, DevicePalettes.Outline);
        for (var x = 4; x < width - 6; x += 6)
        {
            pen.Rect(x, 4, 3, 1, DevicePalettes.Thread);
            pen.Rect(x, height - 4, 3, 1, DevicePalettes.Thread);
        }

        for (var y = 7; y < height - 8; y += 6)
        {
            pen.Rect(3, y, 1, 3, DevicePalettes.Thread);
            pen.Rect(width - 4, y, 1, 3, DevicePalettes.Thread);
        }
    }

    /// <summary>
    ///     Lies over what is in the pocket.
    /// </summary>
    private sealed class Strap : Robust.Client.UserInterface.Control
    {
        private readonly BackpackPocket _pocket;

        public Strap(BackpackPocket pocket)
        {
            _pocket = pocket;
            MouseFilter = MouseFilterMode.Ignore;
        }

        protected override void Draw(DrawingHandleScreen handle)
        {
            base.Draw(handle);

            var pen = new DevicePen(handle, UIScale);
            var height = MathF.Floor(Height / DevicePen.Cell);
            // Across the tools and never over the text.
            const int left = 22;
            var closed = _pocket.Pressed;
            var length = closed ? height - 8 : MathF.Floor(height * 0.3f);

            // The stud it is buttoned on stays on the pocket.
            pen.RoundPart(left + StrapWidth / 2, height - 14, 4, DevicePalettes.SteelDark, DevicePalettes.Steel);

            pen.Rect(left + 1, 1, StrapWidth, length + 1, DevicePalettes.Outline.WithAlpha(0.5f));
            pen.Rect(left, 0, StrapWidth, length, DevicePalettes.Outline);
            pen.Rect(left + 1, 0, StrapWidth - 2, length - 1, DevicePalettes.Strap);
            pen.Rect(left + 1, 0, 1, length - 1, DevicePalettes.StrapLight);
            for (var y = 2; y < length - 4; y += 6)
            {
                pen.Rect(left + 3, y, 1, 3, DevicePalettes.Thread.WithAlpha(0.6f));
                pen.Rect(left + StrapWidth - 4, y, 1, 3, DevicePalettes.Thread.WithAlpha(0.6f));
            }

            var button = closed ? height - 14 : length - 7;
            pen.RoundPart(left + StrapWidth / 2, button, 5, closed ? DevicePalettes.Copper : DevicePalettes.CopperDark, closed ? DevicePalettes.CopperLight : DevicePalettes.Copper);
        }
    }
}
