// SPDX-FileCopyrightText: 2026 Space Station 14 Contributors
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using System.Runtime.InteropServices;
using Robust.Client.Graphics;
using Robust.Shared.Enums;

namespace Content.Trauma.Client.GhostTrail;

/// <summary>
/// Draws <see cref="GhostTrailComponent"/> trails as ribbons that taper toward the tail.
/// </summary>
public sealed class GhostTrailOverlay : Overlay
{
    public override OverlaySpace Space => OverlaySpace.WorldSpaceEntities;

    private readonly IEntityManager _entMan;
    private readonly IStarlightShaderManager _shaderMan;
    private readonly List<Vector2> _verts = [];
    private readonly List<Vector2> _ribbon = [];

    public GhostTrailOverlay(IEntityManager entMan, IStarlightShaderManager shaderMan)
    {
        _entMan = entMan;
        _shaderMan = shaderMan;
        ZIndex = (int) Content.Shared.DrawDepth.DrawDepth.Effects;
    }

    public bool Enabled { get; set; } = true;

    private const int MaxTrails = 10;

    protected override void Draw(in OverlayDrawArgs args)
    {
        if (!Enabled)
            return;

        var handle = args.WorldHandle;
        handle.SetTransform(Matrix3x2.Identity);

        var drawn = 0;
        var query = _entMan.EntityQueryEnumerator<GhostTrailComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var comp, out var xform))
        {
            if (comp.Points.Count < 2 ||
                xform.MapID != args.MapId ||
                _entMan.TryGetComponent(uid, out SpriteComponent? sprite) && !sprite.Visible)
            {
                continue;
            }

            DrawTrail(handle, comp, args);

            if (++drawn >= MaxTrails)
                break;
        }
    }

    private void DrawTrail(DrawingHandleWorld handle, GhostTrailComponent comp, in OverlayDrawArgs args)
    {
        var points = comp.Points;
        var halfWidth = comp.LineWidth * 0.5f;

        var totalLen = 0f;
        for (var j = 0; j < points.Count - 1; j++)
        {
            totalLen += (points[j + 1] - points[j]).Length();
        }

        var shader = _shaderMan.GetShader(comp.Shader);
        if (shader != null)
        {
            var viewport = args.Viewport;
            var size = viewport.Size;

            var tailLocal = viewport.WorldToLocal(points[0]);
            var headLocal = viewport.WorldToLocal(points[points.Count - 1]);
            var tailUV = new Vector2(tailLocal.X / size.X, 1f - tailLocal.Y / size.Y);
            var headUV = new Vector2(headLocal.X / size.X, 1f - headLocal.Y / size.Y);

            shader.SetParameter("totalLength", totalLen);
            shader.SetParameter("headPos", headUV);
            shader.SetParameter("tailPos", tailUV);

            handle.UseShader(shader);
        }

        // Left/right vertex pairs along the trail, the width grows toward the head.
        _ribbon.Clear();
        _ribbon.EnsureCapacity(points.Count * 2);

        for (var i = 0; i < points.Count; i++)
        {
            var dir = i == 0
                ? points[1] - points[0]
                : i == points.Count - 1
                    ? points[i] - points[i - 1]
                    : points[i + 1] - points[i - 1];

            var len = dir.Length();
            var perp = len > 0.001f ? new Vector2(-dir.Y, dir.X) / len : Vector2.UnitX;

            var t = (float) i / (points.Count - 1);
            var w = halfWidth * t;

            _ribbon.Add(points[i] + perp * w);
            _ribbon.Add(points[i] - perp * w);
        }

        _verts.Clear();

        for (var i = 0; i < _ribbon.Count - 3; i += 2)
        {
            _verts.Add(_ribbon[i]);
            _verts.Add(_ribbon[i + 1]);
            _verts.Add(_ribbon[i + 2]);

            _verts.Add(_ribbon[i + 1]);
            _verts.Add(_ribbon[i + 3]);
            _verts.Add(_ribbon[i + 2]);
        }

        // Semicircle cap at the head.
        var head = points[points.Count - 1];
        var radius = MathF.Min(halfWidth, totalLen);
        if (radius > 0.01f)
        {
            var lastDir = head - points[points.Count - 2];
            var lastLen = lastDir.Length();
            var fwd = lastLen > 0.001f ? lastDir / lastLen : Vector2.UnitX;

            const int capSegs = 8;
            var startAngle = MathF.Atan2(fwd.Y, fwd.X) - MathF.PI * 0.5f;
            for (var s = 0; s < capSegs; s++)
            {
                var a0 = startAngle + s / (float) capSegs * MathF.PI;
                var a1 = startAngle + (s + 1) / (float) capSegs * MathF.PI;
                _verts.Add(head);
                _verts.Add(head + new Vector2(MathF.Cos(a0), MathF.Sin(a0)) * radius);
                _verts.Add(head + new Vector2(MathF.Cos(a1), MathF.Sin(a1)) * radius);
            }
        }

        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleList, CollectionsMarshal.AsSpan(_verts), comp.TrailColor);

        if (shader != null)
            handle.UseShader(null);
    }
}
