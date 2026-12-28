// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Anomaly.Components;
using Content.Shared._BW.Anomaly;
using Content.Shared.Anomaly;
using Content.Shared.Anomaly.Components;
using Robust.Shared.Utility;

namespace Content.Server.Anomaly;

public sealed partial class AnomalySystem
{
    /// <summary>
    ///     The same as <see cref="GetScannerMessage"/>, but value by value. Null when nothing is scanned.
    /// </summary>
    public AnomalyReading? GetScannerReading(AnomalyScannerComponent scanner)
    {
        if (scanner.ScannedAnomaly is not { } uid || !TryComp<AnomalyComponent>(uid, out var anomaly))
            return null;

        var secret = CompOrNull<SecretDataAnomalyComponent>(uid)?.Secret;
        var reading = new AnomalyReading
        {
            SecretSeverity = Marked(AnomalySecretData.Severity),
            SecretStability = Marked(AnomalySecretData.Stability),
            SecretPoints = Marked(AnomalySecretData.OutputPoint),
        };

        if (!Hidden(AnomalySecretData.Severity))
            reading.Severity = anomaly.Severity;
        if (!Hidden(AnomalySecretData.Stability))
        {
            reading.Stability = anomaly.Stability < anomaly.DecayThreshold ? AnomalyStabilityVisuals.Decaying
                : anomaly.Stability > anomaly.GrowthThreshold ? AnomalyStabilityVisuals.Growing
                : AnomalyStabilityVisuals.Stable;
        }

        if (!Hidden(AnomalySecretData.OutputPoint))
            reading.Points = GetAnomalyPointValue(uid, anomaly);

        Particle(AnomalyReaction.Danger, AnomalySecretData.ParticleDanger, anomaly.SeverityParticleType);
        Particle(AnomalyReaction.Unstable, AnomalySecretData.ParticleUnstable, anomaly.DestabilizingParticleType);
        Particle(AnomalyReaction.Containment, AnomalySecretData.ParticleContainment, anomaly.WeakeningParticleType);
        Particle(AnomalyReaction.Transformation, AnomalySecretData.ParticleTransformation, anomaly.TransformationParticleType);

        var text = new FormattedMessage();
        text.AddMarkupOrThrow(Loc.GetString("anomaly-behavior-title"));
        if (Marked(AnomalySecretData.Behavior))
            text.AddMarkupOrThrow(" " + Loc.GetString("anomaly-secret-admin"));
        text.PushNewline();
        if (Hidden(AnomalySecretData.Behavior))
        {
            text.AddMarkupOrThrow(Loc.GetString("anomaly-behavior-unknown"));
        }
        else if (anomaly.CurrentBehavior is { } id)
        {
            var behaviour = ProtoMan.Index(id);
            text.AddMarkupOrThrow(Loc.GetString(behaviour.Description));
            text.PushNewline();
            text.AddMarkupOrThrow(Loc.GetString("anomaly-behavior-point", ("mod", Math.Floor(behaviour.EarnPointModifier * 100))));
        }
        else
        {
            text.AddMarkupOrThrow(Loc.GetString("anomaly-behavior-balanced"));
        }

        reading.Behaviour = text;
        return reading;

        bool Hidden(AnomalySecretData data) => !scanner.IgnoreSecret && secret?.Contains(data) == true;
        bool Marked(AnomalySecretData data) => scanner.IgnoreSecret && secret?.Contains(data) == true;

        void Particle(AnomalyReaction reaction, AnomalySecretData data, AnomalousParticleType type)
        {
            if (!Hidden(data))
                reading.Particles[(int) reaction] = type;
            if (Marked(data))
                reading.SecretParticles.Add(reaction);
        }
    }
}
