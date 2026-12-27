namespace Content.Shared._BW.Economy;

public static class BankLimits
{
    public const int MaxBalance = 1_000_000_000;

    public static bool IsValidAmount(int amount)
    {
        return amount is > 0 and <= MaxBalance;
    }
}
