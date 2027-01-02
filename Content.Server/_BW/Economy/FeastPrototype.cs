using Content.Server.Holiday;
using Content.Shared.VendingMachines;
using Robust.Shared.Prototypes;

namespace Content.Server._BW.Economy;

/// <summary>
/// Goods which vending machines get only on official holidays.
/// </summary>
[Prototype]
public sealed partial class FeastPrototype : IPrototype
{
    public static readonly ProtoId<FeastPrototype> Default = "Default";

    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public HashSet<ProtoId<HolidayPrototype>> Holidays = new();

    /// <summary>
    /// Chance of a corporate holiday on any other day.
    /// </summary>
    [DataField(required: true)]
    public float Chance;

    [DataField(required: true)]
    public Dictionary<ProtoId<VendingMachineInventoryPrototype>, Dictionary<EntProtoId, uint>> Stock = new();
}
