using Robust.Shared.Prototypes;

namespace Content.Shared._BW.Economy;

[Prototype]
public sealed partial class VendingPricesPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public int Default;

    [DataField]
    public Dictionary<EntProtoId, int> Prices = new();
}
