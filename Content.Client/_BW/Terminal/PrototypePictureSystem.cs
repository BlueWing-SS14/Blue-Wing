// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Client._BW.Terminal;

/// <summary>
///     One layer of a <see cref="TerminalPicture"/>.
/// </summary>
public readonly record struct PictureLayer(IRsiStateLike Icon, Color Tint);

/// <summary>
///     Looks up what an entity is drawn with. The usual prototype icon is a single layer without its colour, so painted
///     clothes would all come out grey.
/// </summary>
public sealed partial class PrototypePictureSystem : EntitySystem
{
    [Dependency] private AppearanceSystem _appearance = default!;
    [Dependency] private SpriteSystem _sprite = default!;

    private readonly Dictionary<EntProtoId, List<PictureLayer>> _cache = new();

    [SubscribeLocalEvent]
    private void OnPrototypesReloaded(PrototypesReloadedEventArgs args)
    {
        if (args.WasModified<EntityPrototype>())
            _cache.Clear();
    }

    public IReadOnlyList<PictureLayer> GetLayers(EntProtoId prototype)
    {
        if (!_cache.TryGetValue(prototype, out var layers))
            _cache[prototype] = layers = ReadLayers(prototype);

        return layers;
    }

    private List<PictureLayer> ReadLayers(EntProtoId prototype)
    {
        var layers = new List<PictureLayer>();

        // Layers and their colours are only known to a spawned entity.
        var dummy = Spawn(prototype, MapCoordinates.Nullspace);
        if (TryComp<SpriteComponent>(dummy, out var sprite))
        {
            _appearance.OnChangeData(dummy, sprite);
            foreach (var layer in sprite.AllLayers)
            {
                if (!layer.Visible || GetIcon(layer) is not { } icon)
                    continue;

                // Layers of another size would need their own place, and it is always a small overlay.
                if (layers.Count == 0 || layers[0].Icon.Default.Size == icon.Default.Size)
                    layers.Add(new PictureLayer(icon, layer.Color * sprite.Color));
            }
        }

        Del(dummy);

        if (layers.Count == 0)
            layers.Add(new PictureLayer(_sprite.GetPrototypeIcon(prototype), Color.White));

        return layers;
    }

    private static IRsiStateLike? GetIcon(ISpriteLayer layer)
    {
        if (layer.Texture != null)
            return layer.Texture;

        return layer.ActualRsi != null && layer.ActualRsi.TryGetState(layer.RsiState, out var state) ? state : null;
    }
}
