// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Trauma.Shared.GhostTrail;

/// <summary>
/// Configures a motion trail left behind an entity.
/// </summary>
[DataDefinition, Serializable, NetSerializable]
public sealed partial class TrailSettings
{
    [DataField]
    public Color Color = Color.White;

    [DataField]
    public int MaxPoints = 64;

    [DataField]
    public float LineWidth = 0.65f;

    [DataField]
    public float MinDistance = 0.12f;

    /// <summary>Seconds before an idle trail starts decaying.</summary>
    [DataField]
    public float DecayDelay = 0.2f;

    /// <summary>Seconds between each point removal during decay.</summary>
    [DataField]
    public float DecayInterval = 0.03f;

    /// <summary>Optional shader prototype applied to the trail geometry.</summary>
    [DataField]
    public string? Shader;
}
