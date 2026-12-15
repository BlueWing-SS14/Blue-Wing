using System.Numerics;
using Content.Shared.Camera;
using Content.Shared.CCVar;
using Robust.Shared.Configuration;

namespace Content.Client.Camera;

public sealed partial class CameraRecoilSystem : SharedCameraRecoilSystem
{
    [Dependency] private IConfigurationManager _configManager = default!;

    private float _intensity;
    private float _explosionIntensity = 1f; // BW: per-source screen shake

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<CameraKickEvent>(OnCameraKick);

        Subs.CVar(_configManager, CCVars.ScreenShakeIntensity, OnCvarChanged, true);
        Subs.CVar(_configManager, CCVars.ExplosionScreenShakeIntensity, OnExplosionCvarChanged, true); // BW: per-source screen shake
    }

    private void OnCvarChanged(float value)
    {
        _intensity = value;
    }

    // BW start
    private void OnExplosionCvarChanged(float value)
    {
        _explosionIntensity = value;
    }

    private float GetSourceIntensity(CameraShakeSource source)
        => source switch
        {
            CameraShakeSource.Explosion => _explosionIntensity,
            _ => _intensity,
        };
    // BW end

    private void OnCameraKick(CameraKickEvent ev)
    {
        KickCamera(GetEntity(ev.NetEntity), ev.Recoil, source: ev.Source); // BW: keep the shake source
    }

    public override void KickCamera(EntityUid uid, Vector2 recoil, CameraRecoilComponent? component = null,
        CameraShakeSource source = CameraShakeSource.General) // BW: source param
    {
        var intensity = GetSourceIntensity(source); // BW: per-source screen shake
        if (intensity <= 0f)
            return;

        if (!Resolve(uid, ref component, false))
            return;

        recoil *= intensity;

        // Use really bad math to "dampen" kicks when we're already kicked.
        var existing = component.CurrentKick.Length();
        var dampen = existing / KickMagnitudeMax;
        component.CurrentKick += recoil * (1 - dampen);

        if (component.CurrentKick.Length() > KickMagnitudeMax)
            component.CurrentKick = component.CurrentKick.Normalized() * KickMagnitudeMax;

        component.LastKickTime = 0;
    }
}
