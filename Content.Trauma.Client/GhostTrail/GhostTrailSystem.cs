// SPDX-FileCopyrightText: 2026 Space Station 14 Contributors
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Shared.Configuration;

namespace Content.Trauma.Client.GhostTrail;

/// <summary>
/// Records the positions of entities with <see cref="GhostTrailComponent"/> and fades their trails when idle.
/// </summary>
public sealed partial class GhostTrailSystem : EntitySystem
{
    [Dependency] private IOverlayManager _overlayMan = default!;
    [Dependency] private IStarlightShaderManager _shaderMan = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private SharedTransformSystem _xform = default!;

    private GhostTrailOverlay _overlay = default!;
    private bool _enabled = true;

    private const float TeleportThreshold = 3f;

    public override void Initialize()
    {
        base.Initialize();
        _overlay = new GhostTrailOverlay(EntityManager, _shaderMan);
        _overlayMan.AddOverlay(_overlay);

        Subs.CVar(_cfg, BWCVars.GraphicsGhostTrails, v =>
        {
            _enabled = v;
            _overlay.Enabled = v;
        }, true);
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _overlayMan.RemoveOverlay(_overlay);
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        if (!_enabled)
            return;

        var query = EntityQueryEnumerator<GhostTrailComponent, TransformComponent>();
        while (query.MoveNext(out _, out var trail, out var xform))
        {
            var worldPos = _xform.GetWorldPosition(xform);
            var points = trail.Points;

            if (points.Capacity != trail.MaxPoints)
                points.Resize(Math.Max(2, trail.MaxPoints));

            if (points.Count == 0)
            {
                points.PushBack(worldPos);
                trail.IdleTimer = 0f;
                continue;
            }

            var dist = (worldPos - points[points.Count - 1]).Length();
            if (dist > TeleportThreshold)
            {
                points.Clear();
                points.PushBack(worldPos);
                trail.IdleTimer = 0f;
                continue;
            }

            if (dist >= trail.MinDistance)
            {
                points.PushBack(worldPos);
                trail.IdleTimer = 0f;
                continue;
            }

            if (points.Count <= 1)
                continue;

            trail.IdleTimer += frameTime;
            if (trail.IdleTimer > trail.DecayDelay)
            {
                trail.IdleTimer -= trail.DecayInterval;
                points.PopFront();
            }
        }
    }
}
