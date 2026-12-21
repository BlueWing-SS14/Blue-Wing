// SPDX-FileCopyrightText: 2022 Acruid <shatter66@gmail.com>
// SPDX-FileCopyrightText: 2022 Javier Guardia Fernández <DrSmugleaf@users.noreply.github.com>
// SPDX-FileCopyrightText: 2022 Moony <moonheart08@users.noreply.github.com>
// SPDX-FileCopyrightText: 2022 github-actions <github-actions@users.noreply.github.com>
// SPDX-FileCopyrightText: 2022 metalgearsloth <comedian_vs_clown@hotmail.com>
// SPDX-FileCopyrightText: 2022 mirrorcult <lunarautomaton6@gmail.com>
// SPDX-FileCopyrightText: 2022 wrexbe <81056464+wrexbe@users.noreply.github.com>
// SPDX-FileCopyrightText: 2023 DrSmugleaf <DrSmugleaf@users.noreply.github.com>
// SPDX-FileCopyrightText: 2023 Pieter-Jan Briers <pieterjan.briers@gmail.com>
// SPDX-FileCopyrightText: 2023 metalgearsloth <31366439+metalgearsloth@users.noreply.github.com>
// SPDX-FileCopyrightText: 2024 0x6273 <0x40@keemail.me>
// SPDX-FileCopyrightText: 2024 Pieter-Jan Briers <pieterjan.briers+git@gmail.com>
// SPDX-FileCopyrightText: 2025 Aiden <28298836+Aidenkrz@users.noreply.github.com>
//
// SPDX-License-Identifier: MIT

using System;
using System.Collections.Generic;
using Robust.Client.Graphics;
using Robust.Shared.ContentPack;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Timing;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Advanced;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using static Robust.UnitTesting.RobustIntegrationTest;

namespace Content.MapRenderer.Painters
{
    public sealed class TilePainter : IDisposable // BW: cache images and copy pixels
    {
        public const int TileImageSize = EyeManager.PixelsPerMeter;

        private readonly ITileDefinitionManager _sTileDefinitionManager;
        private readonly Dictionary<(int Type, int Size, byte Variant, byte Rotation), Image<Rgba32>> _tiles = new();
        private readonly IResourceManager _resManager;

        public TilePainter(ClientIntegrationInstance client, ServerIntegrationInstance server)
        {
            _sTileDefinitionManager = server.ResolveDependency<ITileDefinitionManager>();
            _resManager = client.ResolveDependency<IResourceManager>();
        }

        public void Run(Image<Rgba32> canvas, EntityUid grid, List<TileRef> tiles, int minX, int minY, int size)
        {
            var stopwatch = RStopwatch.StartNew();
            var count = 0;
            foreach (var tile in tiles)
            {
                var image = GetTile(tile.Tile, size);
                if (image == null)
                    continue;

                // Tiles are painted first and don't overlap, so there is nothing to blend with.
                var x = (tile.X - minX) * size;
                var y = (tile.Y - minY) * size;
                for (var row = 0; row < size; row++)
                {
                    image.DangerousGetPixelRowMemory(row).Span.CopyTo(
                        canvas.DangerousGetPixelRowMemory(y + row).Span.Slice(x, size));
                }

                count++;
            }

            Console.WriteLine($"{nameof(TilePainter)} painted {count} tiles on grid {grid} in {(int) stopwatch.Elapsed.TotalMilliseconds} ms");
        }

        private Image<Rgba32>? GetTile(Tile tile, int size)
        {
            var key = (tile.TypeId, size, tile.Variant, tile.RotationMirroring);
            if (_tiles.TryGetValue(key, out var image))
                return image;

            var definition = _sTileDefinitionManager[tile.TypeId];
            if (definition.Sprite is not { } path || string.IsNullOrWhiteSpace(path.ToString()))
                return null;

            var original = (tile.TypeId, size, tile.Variant, (byte)0);
            if (!_tiles.TryGetValue(original, out image))
            {
                using var stream = _resManager.ContentFileRead(path);
                using var sheet = Image.Load<Rgba32>(stream);
                if (sheet.Width != size * definition.Variants || sheet.Height != size || tile.Variant >= definition.Variants)
                    throw new NotSupportedException($"Invalid tile sheet or variant for {path}, expected {definition.Variants} tiles of size {size}.");

                sheet.Mutate(o => o.Flip(FlipMode.Vertical));
                for (var i = 0; i < definition.Variants; i++)
                {
                    _tiles.Add((tile.TypeId, size, (byte)i, 0), sheet.CopyFrame(new Rectangle(i * size, 0, size, size)));
                }

                image = _tiles[original];
            }

            if (tile.RotationMirroring == 0)
                return image;

            var oriented = image.Clone(o =>
            {
                o.Rotate(90f * (tile.RotationMirroring % 4));
                if (tile.RotationMirroring > 3)
                    o.Flip(FlipMode.Horizontal);
            });
            _tiles.Add(key, oriented);
            return oriented;
        }

        public void Dispose()
        {
            foreach (var image in _tiles.Values)
            {
                image.Dispose();
            }
        }
    }
}
