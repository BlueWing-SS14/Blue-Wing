using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server._BW.Economy;
using Content.Server.Database;
using Content.Shared._BW.Economy;
using Robust.Shared.Localization;

namespace Content.IntegrationTests.Tests._BW.Economy;

[TestFixture]
public sealed class BankTariffTest : GameTest
{
    [Test]
    public async Task TariffsAreValid()
    {
        await Server.WaitAssertion(() =>
        {
            var loc = Server.ResolveDependency<ILocalizationManager>();

            Assert.Multiple(() =>
            {
                foreach (var tariff in SProtoMan.EnumeratePrototypes<BankTariffPrototype>())
                {
                    Assert.That(tariff.UpkeepPercent, Is.InRange(0, 99));
                    Assert.That(tariff.TaxFree, Is.InRange(0, BankLimits.MaxBalance));
                    Assert.That(tariff.TaxPercent, Is.InRange(0, 100));
                    Assert.That(tariff.TransferPercent, Is.InRange(0, 100));
                    Assert.That(tariff.WarTransferPercent, Is.InRange(tariff.TransferPercent, 100));
                    Assert.That(tariff.WithdrawPercent, Is.InRange(0, 100));
                    Assert.That(tariff.WarSoldOutPercent, Is.InRange(0, 100));
                    Assert.That(tariff.Deductions, Is.Not.Empty);

                    foreach (var deduction in tariff.Deductions)
                    {
                        Assert.That(deduction.Weight, Is.GreaterThan(0), deduction.Name.Id);
                        Assert.That(loc.HasString(deduction.Name), Is.True, deduction.Name.Id);
                    }
                }
            });
        });
    }

    [Test]
    public async Task FeesAndTaxAreRoundedSafely([Values] bool war)
    {
        await Server.WaitAssertion(() =>
        {
            var tariff = SProtoMan.Index(BankTariffPrototype.Default);

            Assert.Multiple(() =>
            {
                foreach (var operation in Enum.GetValues<BankOperation>())
                {
                    foreach (var balance in new[] { 0, 1, 2, 9, 10, 11, 21, 99, 105, 110, 999, 12345, BankLimits.MaxBalance })
                    {
                        var amount = tariff.GetMaxAmount(operation, balance, war);
                        Assert.That(amount + tariff.GetFee(operation, amount, war), Is.LessThanOrEqualTo(balance), $"{operation} {balance}");
                        Assert.That(amount + 1 + tariff.GetFee(operation, amount + 1, war), Is.GreaterThan(balance), $"{operation} {balance}");
                    }
                }

                Assert.That(tariff.GetFee(BankOperation.Deposit, 1000, war), Is.Zero);
                Assert.That(tariff.GetFee(BankOperation.Transfer, 1, war), Is.EqualTo(1));
                Assert.That(tariff.GetFee(BankOperation.Transfer, 1000, war), Is.EqualTo(war ? 220 : 100));
                Assert.That(tariff.GetFee(BankOperation.Withdraw, 1000, war), Is.EqualTo(50));

                Assert.That(tariff.GetTax(0, 1), Is.Zero);
                Assert.That(tariff.GetTax(1000, 1100), Is.EqualTo(220));
                Assert.That(tariff.GetTax(8750, 1100), Is.EqualTo(995));
                Assert.That(tariff.GetTax(BankLimits.MaxBalance, 1100), Is.EqualTo(1100));
            });
        });
    }

    [Test]
    [TestCase(1, 0, 7)]
    [TestCase(775, 0, 7)]
    [TestCase(0, 0, 3)]
    [TestCase(0, 25, 4)]
    [TestCase(775, 25, 8)]
    public async Task PayslipAddsUp(int tax, int advance, int maxLines)
    {
        await Server.WaitAssertion(() =>
        {
            var payslip = Server.System<BankSystem>().GetPayslip(1100, 1, new BankSalaryResult(9075, tax), advance);
            var lines = payslip.Split('\n');
            var amounts = lines.Skip(1)
                .Select(l => int.Parse(string.Concat(l[l.LastIndexOf('.', l.Length - 5)..].Where(c => char.IsAsciiDigit(c) || c == '-'))))
                .ToArray();

            Assert.Multiple(() =>
            {
                Assert.That(lines, Has.Length.LessThanOrEqualTo(maxLines + 1));
                Assert.That(amounts[0], Is.EqualTo(1100));
                Assert.That(amounts[^1], Is.EqualTo(9075));
                Assert.That(-amounts.Where(a => a < 0).Sum(), Is.EqualTo(tax + advance));

                if (tax + advance > 0)
                    Assert.That(amounts[^2], Is.EqualTo(1100 - tax - advance));
            });
        });
    }
}
