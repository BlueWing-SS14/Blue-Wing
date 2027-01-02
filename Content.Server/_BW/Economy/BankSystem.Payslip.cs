using Content.Server.Database;
using Content.Shared._BW.Economy;
using Content.Shared.Chat;
using Robust.Shared.Player;
using Robust.Shared.Utility;

namespace Content.Server._BW.Economy;

public sealed partial class BankSystem
{
    private const int PayslipWidth = 36;

    private BankTariffPrototype Tariff => ProtoMan.Index(BankTariffPrototype.Default);

    private void SendPayslip(ICommonSession session, SalaryPayment payment, BankSalaryResult result)
    {
        var message = GetPayslip(payment.Amount, payment.Share, result, payment.Advance);
        var wrapped = Loc.GetString("bank-payslip-wrap", ("message", FormattedMessage.EscapeText(message)));
        _chat.ChatMessageToOne(ChatChannel.Server, message, wrapped, default, false, session.Channel);
    }

    public string GetPayslip(int salary, double share, BankSalaryResult result, int advance = 0)
    {
        var lines = new List<string>
        {
            Loc.GetString("bank-payslip-title"),
            FormatPayslipLine(Loc.GetString("bank-payslip-earned", ("share", (int) Math.Round(share * 100))), salary),
        };

        if (advance > 0)
            lines.Add(FormatPayslipLine(Loc.GetString("bank-payslip-advance"), -advance));

        foreach (var (name, amount) in SplitTax(result.Tax))
        {
            lines.Add(FormatPayslipLine(Loc.GetString(name), -amount));
        }

        if (advance + result.Tax > 0)
            lines.Add(FormatPayslipLine(Loc.GetString("bank-payslip-total"), salary - advance - result.Tax));

        lines.Add(FormatPayslipLine(Loc.GetString("bank-payslip-balance"), result.Balance));
        return string.Join('\n', lines);
    }

    private IEnumerable<(LocId Name, int Amount)> SplitTax(int tax)
    {
        var weight = 0;
        foreach (var deduction in Tariff.Deductions)
        {
            weight += deduction.Weight;
        }

        var left = tax;
        foreach (var deduction in Tariff.Deductions)
        {
            var amount = (int) ((long) left * deduction.Weight / weight);
            weight -= deduction.Weight;
            left -= amount;

            if (amount > 0)
                yield return (deduction.Name, amount);
        }
    }

    private static string FormatPayslipLine(string name, int amount)
    {
        var value = BankCurrency.Format(amount);
        var dots = Math.Max(2, PayslipWidth - name.Length - value.Length - 2);
        return $"{name} {new string('.', dots)} {value}";
    }
}
