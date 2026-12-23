using Content.Shared.Materials;
using Content.Shared.Stacks;
using Robust.Shared.Prototypes;

namespace Content.Server._BW.Gulag.Components;

/// <summary>
/// Marks a material storage that converts inserted ore into sentence reduction.
/// </summary>
[RegisterComponent, Access(typeof(GulagSystem))]
public sealed partial class GulagOreProcessorComponent : Component
{
    /// <summary>
    /// Fixed sentence reduction in seconds per inserted ore unit (<see cref="StackComponent.Count"/> or 1),
    /// keyed by material prototype.
    /// </summary>
    [DataField]
    public Dictionary<ProtoId<MaterialPrototype>, double> MaterialTimeReductions = new();
}
