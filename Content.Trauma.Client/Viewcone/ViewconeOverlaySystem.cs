// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Eye;
using Content.Goobstation.Shared.SpaceWhale;
using Content.Shared.CCVar;
using Content.Shared.MouseRotator;
using Content.Shared.Movement.Pulling.Components;
using Content.Shared.Movement.Pulling.Events;
using Content.Trauma.Client.Sprite;
using Content.Trauma.Client.Viewcone.Overlays;
using Content.Trauma.Common.CCVar;
using Content.Trauma.Common.Popups;
using Content.Trauma.Shared.Viewcone;
using Content.Trauma.Shared.Viewcone.Components;
using Robust.Client.Input;
using Robust.Client.Player;
using Robust.Shared.Configuration;
using Robust.Shared.Map;
using Robust.Shared.Player;

namespace Content.Trauma.Client.Viewcone;

/// <summary>
/// Handles adding and removing the viewcone overlays, as well as ferrying data between them
/// Also handles calculating desired view angle for active viewcones so overlays can use it
/// </summary>
public sealed partial class ViewconeOverlaySystem : EntitySystem
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IEyeManager _eye = default!;
    // BW commented: [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IInputManager _input = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IOverlayManager _overlay = default!;
    [Dependency] private SharedTransformSystem _xform = default!;
    [Dependency] private ViewconeAngleSystem _angle = default!;
    [Dependency] private SpriteVisibilitySystem _spriteVis = default!;
    [Dependency] private EntityQuery<EyeComponent> _eyeQuery = default!; // BW: eye query
    [Dependency] private EntityQuery<MouseRotatorComponent> _rotatorQuery = default!;

    private ViewconeConeOverlay _coneOverlay = default!;
    private ViewconeSetAlphaOverlay _setAlphaOverlay = default!;

    private const float LerpHalfLife = 0.065f;

    // raw grain scale ignoring reduced motion setting
    // reduced motion locks it to 0
    private float _grainScale;
    private bool _reducedMotion;
    private bool _active;
    private bool _disabled;

    public bool Active => _active && !_disabled; // BW: active state

    public override void Initialize()
    {
        base.Initialize();

        _coneOverlay = new();
        _setAlphaOverlay = new();

        Subs.CVar(_cfg, TraumaCVars.VisionGrainScale, SetGrainScale, true);
        Subs.CVar(_cfg, BWCVars.VisionDarknessScale, SetDarknessScale, true); // BW: darkness scale cvar
        Subs.CVar(_cfg, TraumaCVars.DisableVisionCones, SetConesDisabled, true);
        Subs.CVar(_cfg, CCVars.ReducedMotion, SetReducedMotion, true);
    }

    // BW start: remove overlays on shutdown
    public override void Shutdown()
    {
        base.Shutdown();
        _overlay.RemoveOverlay<ViewconeConeOverlay>();
        _overlay.RemoveOverlay<ViewconeSetAlphaOverlay>();
    }
    // BW end

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        // BW start: inactive frame update
        if (!Active)
            return;
        // BW end

        // the reason we use lerpingeye here in the query first is to
        // specifically check for eyes that we are actually rendering (lerpingeye already handles this sort of
        // its like jank as fuck in that system but whatever thats like not my problem )
        var enumerator = AllEntityQuery<LerpingEyeComponent, EyeComponent, ViewconeComponent, TransformComponent>();
        while (enumerator.MoveNext(out var uid, out _, out var eye, out var viewcone, out var xform))
        {
            // cached for overlays and popups to use
            viewcone.CurrentConeAngle = _angle.GetAngle((uid, viewcone));

            var eyeAngle = eye.Rotation;
            var (position, rotation) = _xform.GetWorldPositionRotation(xform);
            var playerAngle = rotation;
            var desiredWasNull = viewcone.DesiredViewAngle == null;

            if (_rotatorQuery.HasComp(uid))
            {
                var mousePos = _eye.PixelToMap(_input.MouseScreenPosition);
                if (mousePos.MapId != MapId.Nullspace)
                    playerAngle = (mousePos.Position - _xform.GetMapCoordinates(xform).Position).ToAngle() + Angle.FromDegrees(90);

                viewcone.LastMouseRotationAngle = playerAngle;
            }
            else if (viewcone.LastMouseRotationAngle != 0f)
            {
                // if last frame we had a mouse rotation angle, but now we dont,
                // that means it was disabled
                // but, we should keep the old mouse angle for viewcone, at least until the real angle actually changes
                // or they move
                if (MathHelper.CloseToPercent(viewcone.LastWorldRotationAngle, playerAngle, .001d)
                    && viewcone.LastWorldPos == position)
                {
                    playerAngle = viewcone.LastMouseRotationAngle;
                }
                else
                {
                    viewcone.LastMouseRotationAngle = 0f;
                }
            }

            viewcone.LastWorldPos = position;
            viewcone.LastWorldRotationAngle = rotation;
            viewcone.DesiredViewAngle = playerAngle + eyeAngle;

            // if desired angle was null before we set it
            // then just set viewangle to it immediately
            // (assume it was first frame)
            if (desiredWasNull)
            {
                viewcone.ViewAngle = viewcone.DesiredViewAngle.Value;
                continue;
            }

            // framerate-independent lerp
            // https://twitter.com/FreyaHolmer/status/1757836988495847568
            // convert to angle first so we lerp thru shortestdistance
            viewcone.ViewAngle = Angle.Lerp(viewcone.ViewAngle, viewcone.DesiredViewAngle.Value, 1f - MathF.Pow(2f, -(frameTime / LerpHalfLife)));
        }
    }

    private void SetGrainScale(float scale)
    {
        _grainScale = scale;
        if (!_reducedMotion)
            _coneOverlay.GrainScale = scale;
    }

    // BW start: darkness scale setter
    private void SetDarknessScale(float scale)
    {
        _coneOverlay.DarknessScale = Math.Clamp(scale, 0f, 1f);
    }
    // BW end

    private void SetConesDisabled(bool disabled)
    {
        _disabled = disabled;
        if (!_active)
            return;

        if (_disabled)
            RemoveOverlays(setActive: false); // remove unless and until cvar is reenabled
        else
            AddOverlays(); // add them back
    }

    private void SetReducedMotion(bool on)
    {
        _reducedMotion = on;
        _coneOverlay.GrainScale = on
            ? 0f
            : _grainScale;
    }

    /// <summary>
    /// Returns true if a point is inside the vision cone, using world positions.
    /// </summary>
    public bool IsVisible(Entity<ViewconeComponent> ent, Vector2 eyePos, Vector2 pos, EyeComponent? eye = null) // BW: eye param
    {
        // BW start: full vision shortcut
        if (ent.Comp.CurrentConeAngle >= 360f)
            return true;
        // BW end

        var dist = pos - eyePos;
        var r = ent.Comp.ConeIgnoreRadius;
        var r2 = r * r;
        if (dist.LengthSquared() < r2)
            return true; // within cone ignore radius so always visible regardless of angle

        var eyeRot = ent.Comp.ViewAngle;
        // BW start: adjust eye rotation
        if (_eyeQuery.Resolve(ent, ref eye, false))
            eyeRot -= eye.Rotation;
        // BW end

        var angleDist = Math.Abs(Angle.ShortestDistance(dist.ToWorldAngle(), eyeRot).Theta);
        return angleDist < MathHelper.DegreesToRadians(ent.Comp.CurrentConeAngle) * 0.5f;
    }

    [SubscribeLocalEvent]
    private void OnPullableOverride(Entity<PullableComponent> ent, ref ViewconeOverrideEvent args)
    {
        if (ent.Comp.Puller != _player.LocalEntity)
            return;

        args.Override = true;
    }

    [SubscribeLocalEvent]
    private void OnTailedOverride(Entity<TailedEntitySegmentComponent> ent, ref ViewconeOverrideEvent args)
    {
        if (ent.Comp.Head != _player.LocalEntity)
            return;

        args.Override = true;
    }

    [SubscribeLocalEvent]
    private void OnPlayerAttached(Entity<ViewconeComponent> ent, ref LocalPlayerAttachedEvent args)
    {
        AddOverlays();
    }

    [SubscribeLocalEvent]
    private void OnPlayerDetached(Entity<ViewconeComponent> ent, ref LocalPlayerDetachedEvent args)
    {
        RemoveOverlays();
    }

    [SubscribeLocalEvent]
    private void OnInit(Entity<ViewconeComponent> ent, ref ComponentInit args)
    {
        if (ent.Owner == _player.LocalEntity)
            AddOverlays();
    }

    [SubscribeLocalEvent]
    private void OnShowPopupAttempt(Entity<ViewconeComponent> ent, ref ShowPopupAttemptEvent args)
    {
        // BW start: skip popup inactive
        if (!Active)
            return;
        // BW end

        args.Cancelled |= !IsVisible(ent, args.ViewerPos, args.WorldPos);
    }

    [SubscribeLocalEvent]
    private void OnShutdown(Entity<ViewconeComponent> ent, ref ComponentShutdown args)
    {
        if (ent.Owner == _player.LocalEntity)
            RemoveOverlays();
    }

    private void AddOverlays()
    {
        _active = true; // BW: set active earlier

        if (_disabled)
            return;

        _overlay.AddOverlay(_coneOverlay);
        _overlay.AddOverlay(_setAlphaOverlay);
    }

    private void RemoveOverlays(bool setActive = true)
    {
        if (setActive) // keep its value if cvar is changed live
            _active = false;

        _overlay.RemoveOverlay(_coneOverlay);
        _overlay.RemoveOverlay(_setAlphaOverlay);

        // BW start: extract reset occludables
        _setAlphaOverlay.ResetState();
        ResetOccludables();
    }

    public void ResetOccludables()
    {
        // BW end
        // hide memories and reset everythings opacity
        var query = EntityQueryEnumerator<ViewconeOccludableComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (comp.Memory is { } memory && !TerminatingOrDeleted(memory))
                SetAlpha(memory, 0f);

            SetAlpha(uid, comp.Inverted ? 0f : 1f); // BW: respect inverted alpha
            RemCompDeferred<ViewconeOccludedComponent>(uid);
        }
    }

    [SubscribeLocalEvent]
    private void OnOccludableInit(Entity<ViewconeOccludableComponent> ent, ref ComponentInit args)
    {
        if (ent.Comp.Inverted)
            SetAlpha(ent, 0f); // wait for overlay to maybe show effects next frame
    }

    [SubscribeLocalEvent]
    private void OnOccludableShutdown(Entity<ViewconeOccludableComponent> ent, ref ComponentShutdown args)
    {
        if (ent.Comp.Memory is { } memory && !TerminatingOrDeleted(memory))
            Del(memory);
    }

    [SubscribeLocalEvent]
    private void OnOccludableParentChanged(Entity<ViewconeOccludableComponent> ent, ref EntParentChangedMessage args)
    {
        if (ent.Comp.Memory is not { } memory ||
            args.OldMapId == args.Transform.MapUid)
            return;

        // if the map changes for any reason, hide the memory
        // this may happen from leaving PVS or FTLing, etc
        SetAlpha(memory, 0f);
    }

    public void SetAlpha(EntityUid uid, float alpha)
    {
        _spriteVis.UpdateVisibilityModifiers(uid, nameof(ViewconeOccludedComponent), alpha);
    }

    public bool IgnoresViewcone(EntityUid uid)
    {
        if (!Exists(uid)) // BW: ignore deleted entities
            return false;

        var ev = new ViewconeOverrideEvent();
        RaiseLocalEvent(uid, ref ev);
        return ev.Override;
    }
}
