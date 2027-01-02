// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Trauma.Shared._BW.Felinid;

/// <summary>
/// Added for as long as a <see cref="FelinidHairballComponent"/> owner is coughing. The server spawns the hairball at the end.
/// </summary>
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class CoughingUpHairballComponent : Component
{
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan EndTime;
}
