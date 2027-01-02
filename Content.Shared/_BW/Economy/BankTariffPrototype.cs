using Robust.Shared.Prototypes;

namespace Content.Shared._BW.Economy;

[Prototype]
public sealed partial class BankTariffPrototype : IPrototype
{
    public static readonly ProtoId<BankTariffPrototype> Default = "Default";

    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// Part of every salary which the corporation keeps for the worker's own good.
    /// </summary>
    [DataField(required: true)]
    public int UpkeepPercent;

    [DataField(required: true)]
    public int TaxFree;

    [DataField(required: true)]
    public int TaxPercent;

    [DataField(required: true)]
    public int TransferPercent;

    [DataField(required: true)]
    public int WarTransferPercent;

    [DataField(required: true)]
    public int WithdrawPercent;

    [DataField(required: true)]
    public int WarSoldOutPercent;

    [DataField(required: true)]
    public List<BankDeduction> Deductions = new();

    public int GetTax(int balance, int salary)
    {
        var upkeep = (long) salary * UpkeepPercent / 100;
        var savings = Math.Max(0, (long) balance - TaxFree) * TaxPercent / 100;
        return (int) Math.Min(salary, upkeep + savings);
    }

    public int GetFee(BankOperation operation, int amount, bool war = false)
    {
        return (int) (((long) amount * GetFeePercent(operation, war) + 99) / 100);
    }

    public int GetMaxAmount(BankOperation operation, int balance, bool war = false)
    {
        return (int) ((long) balance * 100 / (100 + GetFeePercent(operation, war)));
    }

    private int GetFeePercent(BankOperation operation, bool war)
    {
        return operation switch
        {
            BankOperation.Transfer => war ? WarTransferPercent : TransferPercent,
            BankOperation.Withdraw => WithdrawPercent,
            _ => 0,
        };
    }
}

[DataDefinition]
public sealed partial class BankDeduction
{
    [DataField(required: true)]
    public LocId Name;

    [DataField(required: true)]
    public int Weight;
}
