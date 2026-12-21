using System;
using System.Collections.Generic;
using System.Numerics;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Shared.ContentPack;
using Robust.Shared.GameObjects;
using Robust.Shared.Timing;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using static Robust.UnitTesting.RobustIntegrationTest;

namespace Content.MapRenderer.Painters;

public sealed class EntityPainter : IDisposable // BW: cache images
{
    private readonly IResourceManager _resManager;

    private readonly ImageCache<(RSI? Rsi, RSI.StateId State)> _sheets = new(16 * 1024 * 1024);
    private readonly ImageCache<(RSI? Rsi, RSI.StateId State, int Directions, int Direction, Color Tint, float Rotation)>
        _frames = new(32 * 1024 * 1024);

    private readonly IEntityManager _sEntityManager;
    private readonly SpriteSystem _sprite;

    public EntityPainter(ClientIntegrationInstance client, ServerIntegrationInstance server)
    {
        _resManager = client.ResolveDependency<IResourceManager>();

        _sEntityManager = server.ResolveDependency<IEntityManager>();
        _sprite = client.ResolveDependency<IEntityManager>().System<SpriteSystem>();
    }

    public void Dispose()
    {
        _frames.Dispose();
        _sheets.Dispose();
    }

    public void Run(Image canvas, List<EntityData> entities, Vector2 customOffset = default)
    {
        var stopwatch = new Stopwatch();
        stopwatch.Start();

        entities.Sort(Comparer<EntityData>.Create((x, y) => x.Sprite.DrawDepth.CompareTo(y.Sprite.DrawDepth)));
        var xformSystem = _sEntityManager.System<SharedTransformSystem>();

        foreach (var entity in entities)
        {
            Run(canvas, entity, xformSystem, customOffset);
        }

        Console.WriteLine($"{nameof(EntityPainter)} painted {entities.Count} entities in {(int)stopwatch.Elapsed.TotalMilliseconds} ms");
    }

    public void Run(Image canvas, EntityData entity, SharedTransformSystem xformSystem, Vector2 customOffset = default)
    {
        if (!entity.Sprite.Visible || entity.Sprite.ContainerOccluded)
        {
            return;
        }

        var worldRotation = xformSystem.GetWorldRotation(entity.Owner);
        foreach (var layer in entity.Sprite.AllLayers)
        {
            if (!layer.Visible)
            {
                continue;
            }

            if (!layer.RsiState.IsValid)
            {
                continue;
            }

            var rsi = layer.ActualRsi;
            var stateId = layer.RsiState;
            if (rsi == null || !rsi.TryGetState(stateId, out _))
            {
                rsi = null;
                stateId = default;
            }

            var directions = rsi == null ? 1 : Math.Max(1, (int)_sprite.LayerGetDirectionCount((SpriteComponent.Layer)layer));
            var direction = directions == 1 ? 0 : (int)layer.EffectiveDirection(worldRotation);
            var rotation = !entity.Sprite.NoRotation && !entity.Sprite.SnapCardinals && directions == 1
                ? (float) worldRotation.Degrees
                : 0f;
            var mix = entity.Sprite.Color * layer.Color;
            var tint = Color.FromRgba(mix.RByte, mix.GByte, mix.BByte, mix.AByte);
            var key = (rsi, stateId, directions, direction, tint, rotation);
            var (width, height) = rsi?.Size ?? (EyeManager.PixelsPerMeter, EyeManager.PixelsPerMeter);

            if (!_frames.TryGet(key, out var image))
            {
                if (!_sheets.TryGet((rsi, stateId), out var sheet))
                {
                    var path = rsi == null ? "/Textures/error.rsi/error.png" : $"{rsi.Path}/{stateId}.png";
                    using var stream = _resManager.ContentFileRead(path);
                    sheet = Image.Load<Rgba32>(stream);
                    _sheets.Add((rsi, stateId), sheet);
                }

                var columns = sheet.Width / width;
                var frames = columns * (sheet.Height / height) / directions;
                if (frames == 0 || direction < 0 || direction >= directions)
                {
                    Console.WriteLine($"Invalid layer {rsi?.Path}/{stateId}.png for {_sEntityManager.ToPrettyString(entity.Owner)}");
                    continue;
                }

                var index = direction * frames;
                var rect = new Rectangle(index % columns * width, index / columns * height, width, height);
                image = sheet.CopyFrame(rect);
                image.Tint(tint);
                image.Mutate(o => o.Flip(FlipMode.Vertical).Rotate(rotation));
                _frames.Add(key, image);
            }

            var offset = (entity.Sprite.Offset + customOffset) * EyeManager.PixelsPerMeter;
            var x = (int)entity.X + (int)offset.X - width / 2;
            var y = (int)entity.Y + (int)offset.Y - height / 2;
            canvas.Mutate(o => o.DrawImage(image, new Point(x, y), 1));
        }
    }
}
