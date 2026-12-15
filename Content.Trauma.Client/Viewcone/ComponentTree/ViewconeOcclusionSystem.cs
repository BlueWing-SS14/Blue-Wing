// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Trauma.Shared.Viewcone.Components;
using Robust.Shared.ComponentTrees;
using Robust.Shared.Physics;

namespace Content.Trauma.Client.Viewcone.ComponentTree;

/// <summary>
/// Handles gathering sprites to modify alpha in the viewcone overlays
/// </summary>
public sealed partial class ViewconeOcclusionSystem : ComponentTreeSystem<ViewconeOccludableTreeComponent, ViewconeOccludableComponent>
{
    [Dependency] private SpriteSystem _sprite = default!;
    [Dependency] private ViewconeOverlaySystem _viewcone = default!; // BW: viewcone activity
    [Dependency] private EntityQuery<SpriteComponent> _spriteQuery = default!;

    protected override bool DoFrameUpdate => true;
    protected override bool DoTickUpdate => false;
    protected override bool Recursive => false;

    // BW start
    public override void FrameUpdate(float frameTime)
    {
        if (!_viewcone.Active)
            return;

        base.FrameUpdate(frameTime);
    }
    // BW end

    protected override Box2 ExtractAabb(in ComponentTreeEntry<ViewconeOccludableComponent> entry, Vector2 pos, Angle rot)
    {
        // BW start: safe sprite bounds
        return _spriteQuery.TryComp(entry.Uid, out var sprite)
            ? _sprite.CalculateBounds((entry.Uid, sprite), pos, rot, default).CalcBoundingBox()
            : Box2.UnitCentered.Translated(pos);
        // BW end
    }
}
