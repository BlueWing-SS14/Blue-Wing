using System.Globalization;
using Content.Shared.Stacks;
using Robust.Shared.Prototypes;

namespace Content.Shared._BW.Economy;

public static class BankCurrency
{
    public static readonly ProtoId<StackPrototype> Stack = "BWCrown";

    private static readonly NumberFormatInfo NumberFormat = new() { NumberGroupSeparator = " " };

    public static string Format(int amount)
    {
        return Loc.GetString("bank-ui-credits", ("amount", amount.ToString("#,0", NumberFormat)));
    }
}
