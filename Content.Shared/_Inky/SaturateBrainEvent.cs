using Content.Shared.Atmos;

namespace Content.Shared._Inky;

[ByRefEvent]
public record struct SaturateBrainEvent(GasMixture Gas, EntityUid Lung);
