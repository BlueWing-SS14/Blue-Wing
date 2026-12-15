using System.Numerics;
using Content.Shared.Camera;

namespace Content.Server.Camera;

public sealed partial class CameraRecoilSystem : SharedCameraRecoilSystem
{
    public override void KickCamera(EntityUid euid, Vector2 kickback, CameraRecoilComponent? component = null,
        CameraShakeSource source = CameraShakeSource.General) // BW: per-source screen shake
    {
        if (!Resolve(euid, ref component, false))
            return;

        RaiseNetworkEvent(new CameraKickEvent(GetNetEntity(euid), kickback, source), euid); // BW: keep the shake source
    }
}
