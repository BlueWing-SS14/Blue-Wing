// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Clickable;
using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Configuration;
using Robust.Shared.Graphics.RSI;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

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

    /// <summary>Small things are enlarged up to this, a pill should not look as big as a crate.</summary>
    public float MaxScale { get; set; } = 1.4f;

    /// <summary>
    ///     Draws the picture as a green see-through figure, outline first, instead of showing it. The colours are lost,
    ///     so only for a picture that has a usual one next to it.
    /// </summary>
    public bool Drawn { get; set; }

    /// <summary>How long it takes to draw a picture, in seconds.</summary>
    private const float DrawTime = 0.9f;

    private EntProtoId? _prototype;
    private float _drawing;

    private IReadOnlyList<PictureLayer> _layers = [];
    private ShaderInstance[]? _shaders;
    private Vector2 _shaderSize;

    /// <summary>A picture of one layer.</summary>
    public IRsiStateLike? Icon
    {
        get => _layers.Count > 0 ? _layers[0].Icon : null;
        set
        {
            _prototype = null;
            SetLayers(value == null ? [] : [new PictureLayer(value, Color.White)]);
        }
    }

    /// <summary>Shows an entity with every layer of its sprite.</summary>
    public void SetPrototype(EntProtoId? prototype)
    {
        // Asked for again on every update of the machine, it must not start over each time.
        if (prototype == _prototype && _layers.Count > 0)
            return;

        _prototype = prototype;
        SetLayers(prototype is { } id
            ? IoCManager.Resolve<IEntityManager>().System<PrototypePictureSystem>().GetLayers(id)
            : []);
    }

    private void SetLayers(IReadOnlyList<PictureLayer> layers)
    {
        _layers = layers;
        _shaders = null;
        _drawing = 0;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        if (!Drawn || _drawing >= 1)
            return;

        // The first frame after a hitch should not skip the whole drawing.
        _drawing = Math.Min(1, _drawing + Math.Min(args.DeltaSeconds, 0.05f) / DrawTime);
        if (_shaders == null)
            return;

        foreach (var shader in _shaders)
        {
            shader.SetParameter("drawing", GetDrawing());
        }
    }

    private float GetDrawing()
    {
        if (!Drawn)
            return -1;

        return IoCManager.Resolve<IConfigurationManager>().GetCVar(CCVars.ReducedMotion) ? 1 : _drawing;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        if (_layers.Count == 0)
            return;

        // Made here and not earlier: a catalogue has hundreds of rows and shows a dozen.
        if (_shaders == null || _shaderSize != PixelSize)
            _shaders = CreateShaders();

        for (var i = 0; i < _layers.Count; i++)
        {
            handle.UseShader(_shaders[i]);
            handle.DrawTextureRect(_layers[i].Icon.Default, PixelSizeBox);
        }

        handle.UseShader(null);
    }

    private ShaderInstance[] CreateShaders()
    {
        // All layers are cut the same way, or they would come apart.
        var bounds = GetBounds(_layers[0].Icon, _layers[0].Icon.Default);
        for (var i = 1; i < _layers.Count; i++)
        {
            var other = GetBounds(_layers[i].Icon, _layers[i].Icon.Default);
            bounds = new UIBox2i(
                Math.Min(bounds.Left, other.Left),
                Math.Min(bounds.Top, other.Top),
                Math.Max(bounds.Right, other.Right),
                Math.Max(bounds.Bottom, other.Bottom));
        }

        _shaderSize = PixelSize;
        var shaders = new ShaderInstance[_layers.Count];
        for (var i = 0; i < shaders.Length; i++)
        {
            shaders[i] = CreateShader(_layers[i], bounds, i > 0);
        }

        return shaders;
    }

    private ShaderInstance CreateShader(PictureLayer layer, UIBox2i bounds, bool overlay)
    {
        var texture = layer.Icon.Default;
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
        shader.SetParameter("tint", new Vector4(layer.Tint.R, layer.Tint.G, layer.Tint.B, layer.Tint.A));
        shader.SetParameter("overlay", overlay ? 1f : 0f);
        shader.SetParameter("drawing", GetDrawing());
        shader.SetParameter("pen", 1.5f * UIScale);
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
