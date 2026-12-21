using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Content.Shared.Decals;
using Robust.Client.Graphics;
using Robust.Client.Utility;
using Robust.Shared.ContentPack;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
using Robust.Shared.Utility;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using static Robust.UnitTesting.RobustIntegrationTest;

namespace Content.MapRenderer.Painters;

public sealed class DecalPainter : IDisposable // BW: cache images
{
    private readonly IResourceManager _resManager;

    private readonly IPrototypeManager _sPrototypeManager;

    private readonly ImageCache<(string Id, float Angle, Color Tint)> _images = new(8 * 1024 * 1024);

    public DecalPainter(ClientIntegrationInstance client, ServerIntegrationInstance server)
    {
        _resManager = client.ResolveDependency<IResourceManager>();
        _sPrototypeManager = server.ResolveDependency<IPrototypeManager>();
    }

    public void Dispose()
    {
        _images.Dispose();
    }

    public void Run(Image canvas, Span<DecalData> decals, Vector2 customOffset = default)
    {
        var stopwatch = new Stopwatch();
        stopwatch.Start();

        decals.Sort(Comparer<DecalData>.Create((x, y) => x.Decal.ZIndex.CompareTo(y.Decal.ZIndex)));

        foreach (var decal in decals)
        {
            Run(canvas, decal, customOffset);
        }

        Console.WriteLine($"{nameof(DecalPainter)} painted {decals.Length} decals in {(int) stopwatch.Elapsed.TotalMilliseconds} ms");
    }

    private void Run(Image canvas, DecalData data, Vector2 customOffset = default)
    {
        var decal = data.Decal;
        var tint = decal.Color?.WithAlpha(byte.MaxValue).ConvertImgSharp() ?? Color.White; // remove the encoded color alpha here
        var alpha = decal.Color?.A ?? 1; // get the alpha separately so we can use it in DrawImage
        var angle = (float) -decal.Angle.Degrees;
        var key = (decal.Id, angle, tint);

        if (!_images.TryGet(key, out var image))
        {
            if (!_sPrototypeManager.TryIndex<DecalPrototype>(decal.Id, out var prototype))
            {
                Console.WriteLine($"Decal {decal.Id} did not have an associated prototype.");
                return;
            }

            using var stream = OpenTexture(prototype.Sprite);
            if (stream == null)
                return;

            image = Image.Load<Rgba32>(stream);
            image.Mutate(o => o.Rotate(angle));
            image.Tint(tint);
            image.Mutate(o => o.Flip(FlipMode.Vertical));
            _images.Add(key, image);
        }

        var pointX = (int) data.X + (int) (customOffset.X * EyeManager.PixelsPerMeter);
        var pointY = (int) data.Y + (int) (customOffset.Y * EyeManager.PixelsPerMeter);

        // Woohoo!
        canvas.Mutate(o => o.DrawImage(image, new Point(pointX, pointY), alpha));
    }

    private Stream? OpenTexture(SpriteSpecifier sprite)
    {
        if (sprite is SpriteSpecifier.Texture texture)
            return _resManager.ContentFileRead(texture.TexturePath);

        if (sprite is not SpriteSpecifier.Rsi rsi)
            return null;

        var path = $"{rsi.RsiPath}/{rsi.RsiState}.png";
        return _resManager.ContentFileRead(path.StartsWith("/Textures") ? path : $"/Textures/{path}");
    }
}
