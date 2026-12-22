// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Clickable;
using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Configuration;
using Robust.Shared.Graphics.RSI;
using Robust.Shared.Prototypes;

namespace Content.Client._BW.Terminal;

/// <summary>
///     A small bulging screen that shows a picture. Whatever empty space the sprite has around it is cut off, so things
///     of different sizes end up in the middle and about equally large. For goods and other illustrations, not for
///     status icons.
/// </summary>
public sealed class TerminalPicture : Control
{
    private static readonly ProtoId<ShaderPrototype> Shader = "BWTerminalPicture";

    /// <summary>Part of the screen that the picture may take up, the rest is left for the curve of the glass.</summary>
    private const float Fill = 0.76f;

    /// <summary>Small things are enlarged, but a pill should not look as big as a crate.</summary>
    private const float MaxScale = 1.4f;

    private IRsiStateLike? _icon;
    private ShaderInstance? _shader;
    private Vector2 _shaderSize;

    public IRsiStateLike? Icon
    {
        get => _icon;
        set
        {
            _icon = value;
            _shader = null;
        }
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        if (_icon?.Default is not { } texture)
            return;

        // Made here and not earlier: a catalogue has hundreds of rows and shows a dozen.
        if (_shader == null || _shaderSize != PixelSize)
            _shader = CreateShader(_icon, texture);

        handle.UseShader(_shader);
        handle.DrawTextureRect(texture, PixelSizeBox);
        handle.UseShader(null);
    }

    private ShaderInstance CreateShader(IRsiStateLike icon, Texture texture)
    {
        var bounds = GetBounds(icon, texture);
        var scale = Math.Min(MaxScale, Fill * Math.Min(Width / bounds.Width, Height / bounds.Height));

        // Texture coordinates go up, pixels of a sprite go down.
        var (sheet, offset) = texture is AtlasTexture atlas
            ? (atlas.SourceTexture.Size, atlas.SubRegion.TopLeft)
            : (texture.Size, Vector2.Zero);
        var area = new Vector4(
            (offset.X + bounds.Left) / sheet.X,
            1 - (offset.Y + bounds.Bottom) / sheet.Y,
            (float) bounds.Width / sheet.X,
            (float) bounds.Height / sheet.Y);

        var still = IoCManager.Resolve<IConfigurationManager>().GetCVar(CCVars.ReducedMotion);
        var shader = IoCManager.Resolve<IPrototypeManager>().Index(Shader).InstanceUnique();
        shader.SetParameter("area", area);
        shader.SetParameter("fit", new Vector2(bounds.Width * scale / Width, bounds.Height * scale / Height));
        shader.SetParameter("pixels", (Vector2) PixelSize);
        shader.SetParameter("motion", still ? 0f : 1f);
        _shaderSize = PixelSize;
        return shader;
    }

    /// <summary>
    ///     The part of a sprite that has something on it. Found through click maps, textures are on the video card and
    ///     slow to read back.
    /// </summary>
    private static UIBox2i GetBounds(IRsiStateLike icon, Texture texture)
    {
        var full = UIBox2i.FromDimensions(Vector2i.Zero, texture.Size);
        if (icon is not RSI.State state)
            return full;

        var maps = IoCManager.Resolve<IClickMapManager>();
        var (left, top, right, bottom) = (full.Right, full.Bottom, 0, 0);
        for (var x = 0; x < full.Width; x++)
        {
            for (var y = 0; y < full.Height; y++)
            {
                if (!maps.IsOccluding(state.RSI, state.StateId, RsiDirection.South, 0, (x, y)))
                    continue;

                left = Math.Min(left, x);
                top = Math.Min(top, y);
                right = Math.Max(right, x + 1);
                bottom = Math.Max(bottom, y + 1);
            }
        }

        if (right <= left || bottom <= top)
            return full;

        // Click maps are two pixels generous on every side.
        return new UIBox2i(
            left > 0 ? left + 2 : left,
            top > 0 ? top + 2 : top,
            right < full.Right ? right - 2 : right,
            bottom < full.Bottom ? bottom - 2 : bottom);
    }
}
