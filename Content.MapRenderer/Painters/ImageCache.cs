using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Advanced;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace Content.MapRenderer.Painters;

/// <summary>
/// Caches images up to a total size, then disposes the oldest ones.
/// Don't hold on to an image after adding another one.
/// </summary>
internal sealed class ImageCache<TKey>(int maxBytes) : IDisposable where TKey : notnull
{
    private readonly Dictionary<TKey, Image<Rgba32>> _images = new();
    private readonly Queue<TKey> _order = new();
    private long _bytes;

    public bool TryGet(TKey key, [NotNullWhen(true)] out Image<Rgba32>? image)
        => _images.TryGetValue(key, out image);

    public void Add(TKey key, Image<Rgba32> image)
    {
        _bytes += 4L * image.Width * image.Height;
        while (_bytes > maxBytes && _order.TryDequeue(out var oldest))
        {
            if (!_images.Remove(oldest, out var removed))
                continue;

            _bytes -= 4L * removed.Width * removed.Height;
            removed.Dispose();
        }

        _images.Add(key, image);
        _order.Enqueue(key);
    }

    public void Dispose()
    {
        foreach (var image in _images.Values)
        {
            image.Dispose();
        }
    }
}

internal static class ImageOperations
{
    public static Image<Rgba32> CopyFrame(this Image<Rgba32> sheet, Rectangle rect)
    {
        var frame = new Image<Rgba32>(rect.Width, rect.Height);
        for (var y = 0; y < rect.Height; y++)
        {
            sheet.DangerousGetPixelRowMemory(rect.Y + y).Span.Slice(rect.X, rect.Width)
                .CopyTo(frame.DangerousGetPixelRowMemory(y).Span);
        }

        return frame;
    }

    public static void Tint(this Image<Rgba32> image, Color color)
    {
        if (color == Color.White)
            return;

        using var tint = new Image<Rgba32>(image.Width, image.Height, color.ToPixel<Rgba32>());
        image.Mutate(o => o.DrawImage(tint, PixelColorBlendingMode.Multiply, PixelAlphaCompositionMode.SrcAtop, 1));
    }
}
