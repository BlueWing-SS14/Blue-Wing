// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Anomaly;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._BW.Anomaly;

/// <summary>
///     What a scanner has read from an anomaly, so that its window may lay it out as a table. Null is what could not be
///     read.
/// </summary>
[Serializable, NetSerializable]
public sealed class AnomalyReading
{
    public float? Severity;
    public AnomalyStabilityVisuals? Stability;
    public int? Points;

    /// <summary>In the order of <see cref="AnomalyReaction"/>.</summary>
    public AnomalousParticleType?[] Particles = new AnomalousParticleType?[4];

    /// <summary>What an ordinary scanner would not read. Only filled for those that see it all the same.</summary>
    public List<AnomalyReaction> SecretParticles = new();
    public bool SecretSeverity;
    public bool SecretStability;
    public bool SecretPoints;

    public FormattedMessage Behaviour = new();
}

[Serializable, NetSerializable]
public enum AnomalyReaction : byte
{
    Danger,
    Unstable,
    Containment,
    Transformation,
}
