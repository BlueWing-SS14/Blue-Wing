// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Projectiles;
using Content.Shared.Shuttles.BUIStates;
using Content.Shared.Shuttles.Components;
using Content.Trauma.Common.Radar;
using Content.Trauma.Shared.FireControl;
using Content.Trauma.Shared.Radar;
using Robust.Server.Player;
using Robust.Shared.Enums;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Trauma.Server.Radar;

public sealed partial class RadarBlipSystem : EntitySystem
{
    [Dependency] private SharedTransformSystem _xform = default!;
    // BW start: Request limits
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;

    // Clients ask every 250 ms, this leaves some room for jitter.
    private static readonly TimeSpan MinRequestInterval = TimeSpan.FromMilliseconds(100);
    private const int MaxReportEntries = 1024;

    private static readonly Enum[] RadarUiKeys =
    [
        RadarConsoleUiKey.Key,
        ShuttleConsoleUiKey.Key,
        FireControlConsoleUiKey.Key,
    ];

    private readonly Dictionary<ICommonSession, TimeSpan> _nextRequest = new();
    // BW end

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<RequestBlipsEvent>(OnBlipsRequested);
        _player.PlayerStatusChanged += OnPlayerStatusChanged; // BW
    }

    // BW start: Request limits
    public override void Shutdown()
    {
        base.Shutdown();
        _player.PlayerStatusChanged -= OnPlayerStatusChanged;
    }

    private void OnPlayerStatusChanged(object? sender, SessionStatusEventArgs args)
    {
        if (args.NewStatus == SessionStatus.Disconnected)
            _nextRequest.Remove(args.Session);
    }

    private bool IsViewingRadar(EntityUid user, EntityUid radar)
    {
        foreach (var key in RadarUiKeys)
        {
            if (_ui.IsUiOpen(radar, key, user))
                return true;
        }

        return false;
    }
    // BW end

    private void OnBlipsRequested(RequestBlipsEvent ev, EntitySessionEventArgs args)
    {
        if (!TryGetEntity(ev.Radar, out var radarUid))
            return;

        if (!TryComp<RadarConsoleComponent>(radarUid, out var radar))
            return;

        // BW start: Only report to players looking at this radar
        if (args.SenderSession.AttachedEntity is not { } user || !IsViewingRadar(user, radarUid.Value))
            return;

        var now = _timing.CurTime;
        if (_nextRequest.TryGetValue(args.SenderSession, out var next) && now < next)
            return;

        _nextRequest[args.SenderSession] = now + MinRequestInterval;
        // BW end

        var blips = AssembleBlipsReport((EntityUid) radarUid, radar);
        var hitscans = AssembleHitscanReport((EntityUid) radarUid, radar);

        // Combine the blips and hitscan lines
        var giveEv = new GiveBlipsEvent(blips, hitscans);
        RaiseNetworkEvent(giveEv, args.SenderSession);
    }

    private List<(NetEntity? Grid, Vector2 Position, float Scale, Color Color, RadarBlipShape Shape)> AssembleBlipsReport(EntityUid uid, RadarConsoleComponent? component = null)
    {
        var blips = new List<(NetEntity? Grid, Vector2 Position, float Scale, Color Color, RadarBlipShape Shape)>();

        if (Resolve(uid, ref component))
        {
            var radarXform = Transform(uid);
            var radarPosition = _xform.GetWorldPosition(uid);
            var radarGrid = _xform.GetGrid(uid);
            var radarMapId = radarXform.MapID;

            var blipQuery = EntityQueryEnumerator<RadarBlipComponent, TransformComponent>();

            while (blips.Count < MaxReportEntries && blipQuery.MoveNext(out var blipUid, out var blip, out var blipXform))
            {
                if (!blip.Enabled)
                    continue;

                // Don't show radar blips for projectiles on different maps than the one they were fired from
                if (TryComp<ProjectileComponent>(blipUid, out var projectile))
                {
                    // If the projectile is on a different map than the radar, don't show it
                    if (blipXform.MapID != radarMapId)
                        continue;

                    // If we can determine the shooter and they're on a different map, don't show the blip
                    if (projectile.Shooter != null &&
                        TryComp<TransformComponent>(projectile.Shooter, out var shooterXform) &&
                        shooterXform.MapID != blipXform.MapID)
                        continue;
                }

                // This prevents blips from showing on radars that are on different maps
                if (blipXform.MapID != radarMapId)
                    continue;

                var blipGrid = _xform.GetGrid(blipUid);

                var blipPosition = _xform.GetWorldPosition(blipUid);
                var distance = (blipPosition - radarPosition).Length();
                if (distance > component.MaxRange)
                    continue;

                if (blip.RequireNoGrid)
                {
                    if (blipGrid != null)
                        continue;

                    // For free-floating blips without a grid, use world position with null grid
                    blips.Add((null, blipPosition, blip.Scale, blip.RadarColor, blip.Shape));
                }
                else if (blip.VisibleFromOtherGrids)
                {
                    // For blips that should be visible from other grids, add them regardless of grid
                    // If on a grid, use grid-relative coordinates
                    if (blipGrid != null)
                    {
                        // Local position relative to grid
                        var gridMatrix = _xform.GetWorldMatrix(blipGrid.Value);
                        Matrix3x2.Invert(gridMatrix, out var invGridMatrix);
                        var localPos = Vector2.Transform(blipPosition, invGridMatrix);

                        // Add grid-relative blip with grid entity ID
                        blips.Add((GetNetEntity(blipGrid.Value), localPos, blip.Scale, blip.RadarColor, blip.Shape));
                    }
                    else
                    {
                        // Fallback to world position with null grid
                        blips.Add((null, blipPosition, blip.Scale, blip.RadarColor, blip.Shape));
                    }
                }
                else
                {
                    // If we're requiring grid, make sure they're on the same grid
                    if (blipGrid != radarGrid)
                        continue;

                    // For grid-aligned blips, store grid NetEntity and grid-local position
                    if (blipGrid != null)
                    {
                        // Local position relative to grid
                        var gridMatrix = _xform.GetWorldMatrix(blipGrid.Value);
                        Matrix3x2.Invert(gridMatrix, out var invGridMatrix);
                        var localPos = Vector2.Transform(blipPosition, invGridMatrix);

                        // Add grid-relative blip with grid entity ID
                        blips.Add((GetNetEntity(blipGrid.Value), localPos, blip.Scale, blip.RadarColor, blip.Shape));
                    }
                    else
                    {
                        // Fallback to world position with null grid
                        blips.Add((null, blipPosition, blip.Scale, blip.RadarColor, blip.Shape));
                    }
                }
            }
        }

        return blips;
    }

    /// <summary>
    /// Assembles trajectory information for hitscan projectiles to be displayed on radar
    /// </summary>
    private List<(NetEntity? Grid, Vector2 Start, Vector2 End, float Thickness, Color Color)> AssembleHitscanReport(EntityUid uid, RadarConsoleComponent? component = null)
    {
        var hitscans = new List<(NetEntity? Grid, Vector2 Start, Vector2 End, float Thickness, Color Color)>();

        if (!Resolve(uid, ref component))
            return hitscans;

        var radarPosition = _xform.GetWorldPosition(uid);

        var hitscanQuery = EntityQueryEnumerator<HitscanRadarComponent>();

        while (hitscans.Count < MaxReportEntries && hitscanQuery.MoveNext(out var hitscan))
        {
            if (!hitscan.Enabled)
                continue;

            // Check if either the start or end point is within radar range
            var startDistance = (hitscan.StartPosition - radarPosition).Length();
            var endDistance = (hitscan.EndPosition - radarPosition).Length();

            if (startDistance > component.MaxRange && endDistance > component.MaxRange)
                continue;

            // If there's an origin grid, use that for coordinate system
            if (hitscan.OriginGrid != null && hitscan.OriginGrid.Value.IsValid())
            {
                var gridUid = hitscan.OriginGrid.Value;

                // Convert world positions to grid-local coordinates
                var gridMatrix = _xform.GetWorldMatrix(gridUid);
                Matrix3x2.Invert(gridMatrix, out var invGridMatrix);

                var localStart = Vector2.Transform(hitscan.StartPosition, invGridMatrix);
                var localEnd = Vector2.Transform(hitscan.EndPosition, invGridMatrix);

                hitscans.Add((GetNetEntity(gridUid), localStart, localEnd, hitscan.LineThickness, hitscan.RadarColor));
            }
            else
            {
                // Use world coordinates with null grid
                hitscans.Add((null, hitscan.StartPosition, hitscan.EndPosition, hitscan.LineThickness, hitscan.RadarColor));
            }
        }

        return hitscans;
    }
}
