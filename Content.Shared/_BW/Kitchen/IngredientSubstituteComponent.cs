using Robust.Shared.Prototypes;

namespace Content.Shared._BW.Kitchen;

/// <summary>
/// Lets a fake ingredient be used in microwave recipes instead of the real one.
/// </summary>
[RegisterComponent]
public sealed partial class IngredientSubstituteComponent : Component
{
    [DataField(required: true)]
    public EntProtoId Replaces;
}
